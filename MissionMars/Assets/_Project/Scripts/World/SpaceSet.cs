using System.Collections;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Space environment for the title screen, the intro film and the flight home.
    /// Real NASA textures (Mars, Earth, Phobos) and NASA 3D models.</summary>
    public class SpaceSet : MonoBehaviour
    {
        public static SpaceSet I;
        public Transform Mars, MarsHalo, Earth, EarthHalo, Ship, Astronaut, Phobos, Orbiter;
        public Camera Cam;
        public const float MarsR = 1200f;
        public static readonly Vector3 Origin = new Vector3(0, 12000, 0);
        ParticleSystem plasma, exhaust; Light engLight; const bool NoseFlip = false;
        Vector3 sunDir = new Vector3(1, 0.25f, 0.35f).normalized;
        Vector3 earthHome = new Vector3(-9000, 1500, 14000); float earthHomeScale = 160;

        public static SpaceSet Create()
        {
            var g = new GameObject("SpaceSet"); g.transform.position = Origin;
            var s = g.AddComponent<SpaceSet>(); I = s; s.Build(); return s;
        }

        Material PlanetMat(string tex, Color atmo, float strength)
        {
            var m = new Material(R.Template("Planet")); m.SetTexture("_MainTex", R.Tex(tex));
            m.SetColor("_AtmoColor", atmo); m.SetFloat("_AtmoStrength", strength); m.SetVector("_SunDirW", sunDir); return m;
        }

        Transform Halo(Transform parent, Color c, float scale)
        {
            var halo = new Material(R.Template("Halo")); halo.SetColor("_Color", c); halo.SetVector("_SunDirW", sunDir); halo.SetFloat("_Power", 5); halo.SetFloat("_Intensity", 1.3f);
            var h = ProcMesh.Prim(PrimitiveType.Sphere, "Halo", parent, Vector3.zero, Vector3.one * scale, halo, null, false).transform;
            h.GetComponent<MeshFilter>().sharedMesh = ProcMesh.HiSphere; return h;
        }

        void Build()
        {
            Mars = ProcMesh.Prim(PrimitiveType.Sphere, "Mars", transform, Vector3.zero, Vector3.one * MarsR * 2, PlanetMat("Mars", new Color(1f, 0.55f, 0.35f), 0.9f), null, false).transform;
            MarsHalo = Halo(transform, new Color(1f, 0.5f, 0.3f), MarsR * 2.12f);
            // the detailed 3D Mars ("Mars" by JanesBT, Sketchfab, CC-BY 4.0): replaces the plain textured ball when the file is there
            var marsModel = R.Model("SF_Mars");
            if (marsModel)
            {
                var mg = Instantiate(marsModel, Mars); mg.name = "MarsModel";
                foreach (var c in mg.GetComponentsInChildren<Collider>()) Destroy(c);
                mg.transform.localRotation = Quaternion.identity; mg.transform.localPosition = Vector3.zero; mg.transform.localScale = Vector3.one;
                var bb = Util.Bounds(mg); float r = Mathf.Max(bb.extents.x, bb.extents.y, bb.extents.z);
                mg.transform.localScale = Vector3.one * (MarsR / Mathf.Max(0.001f, r));   // the same size as the ball (r = its radius now, in the world)
                bb = Util.Bounds(mg); mg.transform.position += Mars.position - bb.center;                // centred on it
                Mars.GetComponent<Renderer>().enabled = false;
                foreach (var rr in mg.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Phobos = ProcMesh.Prim(PrimitiveType.Sphere, "Phobos", transform, new Vector3(-2600, 600, 1400), new Vector3(46, 36, 40), PlanetMat("Mars___Phobos", Color.black, 0), null, false).transform;
            Earth = ProcMesh.Prim(PrimitiveType.Sphere, "Earth", transform, earthHome, Vector3.one * earthHomeScale, PlanetMat(R.Tex("Earth_HD") ? "Earth_HD" : "Earth__A_", new Color(0.4f, 0.65f, 1f), 0.9f), null, false).transform;
            EarthHalo = Halo(Earth, new Color(0.35f, 0.6f, 1f), 1.06f);
            foreach (var tr in new[] { Mars, Earth }) tr.GetComponent<MeshFilter>().sharedMesh = ProcMesh.HiSphere;

            // the title astronaut stands UPRIGHT (the game's own astronaut model); it does not float or fly
            // the black suit with the gold visor (SF_Astronaut), standing straight up; the game's own astronaut if that file is missing
            sfModel = R.Model("SF_Astronaut");
            standing = AstroRig.HasModel;
            if (standing) Astronaut = AstroRig.Spawn(transform.position, 0, 1.9f, transform).transform;
            else Astronaut = Util.PlaceModel(sfModel ? "SF_Astronaut" : "Astronaut", transform.position, 1.9f, 0, transform, true).transform;
            Orbiter = Util.PlaceModel("Mars_Reconnaissance_Orbiter__MRO___A_", transform.position, 14, 0, transform).transform;
            Ship = BuildShip(); Ship.SetParent(transform, true);
            BuildLander(); Lander.SetParent(transform, true); Lander.gameObject.SetActive(false);
            Ship.gameObject.SetActive(false); Astronaut.gameObject.SetActive(false); Orbiter.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public Transform Lander; ParticleSystem landerFlame, landerPlasma; Light landerLight;
        /// <summary>Our own spaceship (the same rocket we later rebuild on Mars), nose pointing +Z.</summary>
        void BuildLander()
        {
            Lander = new GameObject("Lander").transform;
            var body = Util.PlaceUpright(MarsWorld.RocketModel, Vector3.zero, 34, Lander);
            Object.Destroy(body.GetComponent<BoxCollider>());
            var b = Util.Bounds(body); body.transform.position -= b.center;
            body.transform.SetParent(Lander, true);
            Lander.rotation = Quaternion.Euler(90, 0, 0); // +Y (nose) -> +Z
            var holder = new GameObject("LanderRoot").transform; holder.position = Vector3.zero;
            Lander.SetParent(holder, true); Lander = holder;
            var eng = new GameObject("Engine").transform; eng.SetParent(Lander, false); eng.localPosition = new Vector3(0, 0, -17.5f);
            landerFlame = FX.Flame(eng, 1.2f); landerFlame.transform.localRotation = Quaternion.Euler(180, 0, 0); landerFlame.transform.localPosition = Vector3.zero;
            landerLight = new GameObject("EngLight").AddComponent<Light>(); landerLight.transform.SetParent(eng, false); landerLight.transform.localPosition = new Vector3(0, 0, -3);
            landerLight.type = LightType.Point; landerLight.range = 50; landerLight.intensity = 9; landerLight.color = new Color(1f, 0.6f, 0.25f);
            landerPlasma = FX.Plasma(Lander, 3.5f); landerPlasma.Stop();
        }

        GameObject artemis;
        Transform BuildShip()
        {
            var root = new GameObject("Ship").transform;
            // NASA Artemis II (SLS + Orion) when the bought model is there (it is not in git); Saturn V otherwise
            artemis = R.Model("P_ArtemisII");
            var body = Util.PlaceModel(artemis ? "P_ArtemisII" : "Saturn_V", Vector3.zero, 34, 0, root);
            var bb = Util.Bounds(body);
            if (bb.size.y >= bb.size.x && bb.size.y >= bb.size.z) body.transform.localRotation = Quaternion.Euler(90, 0, 0);
            else if (bb.size.x >= bb.size.z) body.transform.localRotation = Quaternion.Euler(0, NoseFlip ? 90 : -90, 0);
            var b = Util.Bounds(body); body.transform.position -= b.center;
            var eng = new GameObject("Engine").transform; eng.SetParent(root, false); eng.localPosition = new Vector3(0, 0, -17.5f);
            exhaust = FX.Flame(eng, 1f); exhaust.transform.localRotation = Quaternion.Euler(180, 0, 0); exhaust.transform.localPosition = Vector3.zero;
            var main = exhaust.main; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            engLight = new GameObject("EngLight").AddComponent<Light>(); engLight.transform.SetParent(eng, false); engLight.transform.localPosition = new Vector3(0, 0, -3);
            engLight.type = LightType.Point; engLight.range = 50; engLight.intensity = 9; engLight.color = new Color(1f, 0.6f, 0.25f);
            plasma = FX.Plasma(root, 3.5f); plasma.Stop();
            return root;
        }

        public void Enter(Camera cam)
        {
            Cam = cam; gameObject.SetActive(true);
            MarsWorld.SetSurface(false);
            if (MarsWorld.Interior) MarsWorld.Interior.SetActive(false);
            Game.Sky.Mode = SkyMode.Space; Game.Sky.SpaceSunDir = sunDir; Game.Sky.Apply();
            cam.farClipPlane = 60000; cam.nearClipPlane = 0.3f;
        }

        public void Exit(Camera cam)
        {
            gameObject.SetActive(false);
            MarsWorld.SetSurface(true);
            Game.Sky.Mode = SkyMode.Surface; Game.Sky.Apply();
            cam.farClipPlane = 6000; cam.nearClipPlane = 0.05f;
        }

        public void ResetEarth() { Earth.localPosition = earthHome; Earth.localScale = Vector3.one * earthHomeScale; Earth.localRotation = Quaternion.identity; }

        void Update()
        {
            Mars.Rotate(0, 0.6f * Time.deltaTime, 0, Space.Self);
            Earth.Rotate(0, 2f * Time.deltaTime, 0, Space.Self);
        }

        // ------------------------------------------------------------------ title backdrop
        public void MenuPose()
        {
            ResetEarth();
            Ship.gameObject.SetActive(false);
            Orbiter.gameObject.SetActive(true); Astronaut.gameObject.SetActive(true);
            Vector3 c = transform.position;
            Cam.fieldOfView = 50;
            Cam.transform.position = c + new Vector3(1560, 260, -1720);
            Cam.transform.rotation = Quaternion.LookRotation(Vector3.forward + Vector3.right * 0.04f);
            Earth.position = Cam.transform.position + Cam.transform.rotation * new Vector3(-0.18f, 0.39f, 1f) * 15000f; Earth.localScale = Vector3.one * 340;
            // the astronaut floats on the right and FACES the player (model front = +Z), slightly turned toward the menu
            // right next to the buttons: his waist level with the GITHUB row, his feet level with the MADE WITH REAL NASA DATA box
            astroHome = Cam.transform.position + Cam.transform.forward * 5.0f + Cam.transform.right * 2.46f + Cam.transform.up * -1.22f;
            if (standing)
            {   // standing straight up on the screen (feet down, head up), facing the player, a little turned toward the menu
                astroHome -= Cam.transform.up * 0.27f; // the model's origin is at its feet (feet level with the credits box, waist with the GITHUB row)
                // he looks straight at YOU (at the camera), not to the side
                var toCam = Vector3.ProjectOnPlane(Cam.transform.position - astroHome, Cam.transform.up);
                astroRot = Quaternion.LookRotation(toCam, Cam.transform.up);
                Astronaut.position = astroHome; Astronaut.rotation = astroRot;
            }
            else if (sfModel)
            {
                // this model's head is its local +Z and its visor its local -Y (measured in the title screenshot), so:
                // head -> screen UP (it stands, it does not lie or float), visor -> toward the player, a little turned to the menu
                astroRot = Quaternion.AngleAxis(-20, Cam.transform.up) * Quaternion.LookRotation(Cam.transform.up, Cam.transform.forward);
                Astronaut.position = astroHome; Astronaut.rotation = astroRot; Astronaut.localScale = Vector3.one;
            }
            else
            {
                astroRot = Quaternion.LookRotation(-Cam.transform.right, Cam.transform.forward);
                Astronaut.position = astroHome; Astronaut.rotation = astroRot; Astronaut.localScale = Vector3.one;
            }
            Orbiter.position = Cam.transform.position + Cam.transform.forward * 150 + Cam.transform.right * 72 + Cam.transform.up * 40;
            // OUR rocket (the one you rebuild on Mars to fly home) stands straight up on the right side. It does not move.
            Lander.gameObject.SetActive(false);
            // the astronaut is a STILL picture: no breathing, no idle animation, nothing moves
            // he waves hello: the arm up at his side, the forearm swaying slowly from the elbow (made in code, see AstroRig)
            var rig = Astronaut.GetComponent<AstroRig>(); if (rig) { rig.Waving = false; if (rig.HasWave) rig.WaveAnim = true; else rig.Freeze(); }
            // a soft light from the front, so you can see his suit and visor (the Sun is behind him)
            if (!menuFill) { menuFill = new GameObject("MenuFill").AddComponent<Light>(); menuFill.transform.SetParent(transform, true); menuFill.type = LightType.Point; menuFill.shadows = LightShadows.None; }
            menuFill.gameObject.SetActive(true); menuFill.range = 14; menuFill.intensity = 6f; menuFill.color = new Color(1f, 0.93f, 0.85f);
            menuFill.transform.position = Cam.transform.position + Cam.transform.forward * 1.5f + Cam.transform.right * 1.6f + Cam.transform.up * 1.4f;
            Astronaut.position = astroHome; Astronaut.rotation = astroRot;
        }
        Light menuFill;
        Vector3 astroHome, rocketHome; Quaternion astroRot; bool standing; GameObject sfModel;

        public void MenuTick()
        {
            // the menu is a still picture: the astronaut stands fixed under the "Hello" sign, the camera does not drift
            if (Astronaut) { Astronaut.position = astroHome; Astronaut.rotation = astroRot; }
        }

        /// <summary>The top of the astronaut's helmet (the "Hello, Junior Astronaut!" sign sits right above it).</summary>
        public Vector3 AstroTop
        {
            get
            {
                var b = new Bounds(Astronaut.position, Vector3.zero); bool any = false;
                foreach (var r in Astronaut.GetComponentsInChildren<Renderer>()) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                return new Vector3(b.center.x, b.max.y, b.center.z);
            }
        }

        /// <summary>The title astronaut turns and flies off into space (when the player starts or quits).</summary>
        public IEnumerator FlyAway(float dur = 1.6f)
        {
            if (Lander && Lander.gameObject.activeSelf && (!Astronaut || !Astronaut.gameObject.activeSelf))
            {
                landerFlame.Play(); if (landerLight) landerLight.enabled = true; Sfx.Play("rocket", 0.7f, 0.8f);
                Vector3 liftFrom = Lander.position, upw = Lander.forward;
                for (float k = 0; k < 1; k += Time.deltaTime / dur)
                {
                    Lander.position = liftFrom + upw * (k * k * 60f) + Random.insideUnitSphere * 0.15f * (1 - k);
                    yield return null;
                }
                yield break;
            }
            if (!Astronaut || !Astronaut.gameObject.activeSelf) yield break;
            if (Astronaut.gameObject.activeSelf) { yield return new WaitForSeconds(Mathf.Min(dur, 0.5f)); yield break; } // he stays where he is
            if (sfModel)
            {   // no flying and no turning: he just stays standing while the screen fades out
                yield return new WaitForSeconds(Mathf.Min(dur, 0.6f));
                yield break;
            }
            if (standing)
            {   // no flying: the astronaut turns and walks off to start the mission
                var rig = Astronaut.GetComponent<AstroRig>(); if (rig) rig.Walk = 1;
                Quaternion q0 = Astronaut.rotation, q1 = Quaternion.LookRotation(Cam.transform.forward + Cam.transform.right * 0.6f, Cam.transform.up);
                Vector3 p0 = Astronaut.position;
                for (float k = 0; k < 1; k += Time.deltaTime / dur)
                {
                    Astronaut.rotation = Quaternion.Slerp(q0, q1, Mathf.Clamp01(k * 3f));
                    Astronaut.position = p0 + Astronaut.forward * k * 2.2f;
                    yield return null;
                }
                if (rig) rig.Walk = 0;
                Astronaut.gameObject.SetActive(false);
                yield break;
            }
            Vector3 from = Astronaut.position; Quaternion r0 = Astronaut.rotation;
            Vector3 to = from + Cam.transform.forward * 90f + Cam.transform.up * 28f + Cam.transform.right * 30f;
            Quaternion r1 = Quaternion.FromToRotation(r0 * Vector3.left, (to - from).normalized) * r0; // superhero pose: head (local -X) first
            for (float k = 0; k < 1; k += Time.deltaTime / dur)
            {
                float e = k * k * (3 - 2 * k);
                Astronaut.position = Vector3.LerpUnclamped(from, to, e * e);
                Astronaut.rotation = Quaternion.Slerp(r0, r1, Mathf.Min(1, k * 2.5f));
                Astronaut.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, e);
                yield return null;
            }
            Astronaut.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ intro
        /// <summary>The player skipped the intro film: stop its sounds and effects at once.</summary>
        public void StopIntro()
        {
            D_Intro.Stop(this);
            if (plasma) plasma.Stop(); if (exhaust) exhaust.Stop(); if (engLight) engLight.enabled = false;
            if (Ship) Ship.gameObject.SetActive(false);
            ResetEarth();
        }

        /// <summary>The opening film (see D_Intro): solar system, launch, cruise, a SOFT landing next to the base.</summary>
        public IEnumerator Intro()
        {
            Orbiter.gameObject.SetActive(false); Astronaut.gameObject.SetActive(false);
            Lander.gameObject.SetActive(false); Ship.gameObject.SetActive(false);
            if (menuFill) menuFill.gameObject.SetActive(false);
            yield return D_Intro.Run(this);
        }

        // ------------------------------------------------------------------ flight home
        public IEnumerator Ending()
        {
            Sfx.Play("whoosh", 0.7f, 0.8f); // flying home: a soft whoosh (no music, no engine drone)
            Ship.gameObject.SetActive(false); Ship = Lander; exhaust = landerFlame; plasma = landerPlasma; if (landerLight) landerLight.enabled = true; // fly home in the rocket we built
            Orbiter.gameObject.SetActive(false); Astronaut.gameObject.SetActive(false);
            Ship.gameObject.SetActive(true); exhaust.Play(); plasma.Stop();
            ResetEarth();
            Vector3 c = transform.position; var cam = Cam.transform;
            Cam.fieldOfView = 50;
            // ---- 1. LIFT-OFF seen from space: the rocket climbs up from the red surface into orbit
            const float MR = MarsR, R0 = MarsR + 260f;
            Vector3 w = (D_Intro.Sun + Vector3.up * 0.3f).normalized; var wSide = Vector3.Cross(Vector3.up, w).normalized;
            Vector3 u0 = (w + Vector3.up * 0.22f + wSide * 0.12f).normalized;          // the base: on the sunny side
            Vector3 nrm = Vector3.Cross(u0, Vector3.up).normalized; if (Vector3.Dot(nrm, w) < 0) nrm = -nrm;
            Vector3 v0 = Vector3.Cross(nrm, u0).normalized;
            Vector3 P(float th, float r) => c + (Mathf.Cos(th) * u0 + Mathf.Sin(th) * v0) * r;
            Vector3 Tan(float th) => (-Mathf.Sin(th) * u0 + Mathf.Cos(th) * v0).normalized;
            var glint = D_Intro.Glow(Ship, Ship.position, 1, new Color(1f, 0.95f, 0.85f, 0f)); // a bright spark: only in the far shots
            var trail = Ship.gameObject.GetComponent<TrailRenderer>(); if (!trail) trail = Ship.gameObject.AddComponent<TrailRenderer>();
            trail.time = 7f; trail.minVertexDistance = 8f; trail.sharedMaterial = FX.Add; trail.widthMultiplier = 9f; trail.Clear();
            trail.colorGradient = D_Intro.Gradient2(new Color(1f, 0.9f, 0.7f, 0.9f), new Color(1f, 0.6f, 0.3f, 0f)); trail.emitting = false;
            const float thUp0 = -0.42f;
            Vector3 camLift = P(thUp0 + 0.05f, MR + 70f) + nrm * 160f;
            Cinema.I.Caption("LIFT-OFF!  ·  LEAVING MARS", 3.5f);
            Sfx.Play("rocket", 0.8f, 0.8f);
            yield return Cinema.I.FromBlack(0.8f);
            float t = 0, dur = 4.5f;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur, e = k * k * (3 - 2 * k);
                float th = Mathf.Lerp(thUp0, 0f, e), r = Mathf.Lerp(MR + 20f, R0, Mathf.Pow(k, 0.8f));
                var pos = P(th, r); var radial = (pos - c).normalized;
                var dir = Vector3.Slerp(radial, Tan(th), Mathf.SmoothStep(0, 1, k)); // straight up, then it tips over into orbit
                Ship.position = pos; Ship.rotation = Quaternion.LookRotation(dir, nrm);
                if (t > 0.4f) trail.emitting = true;
                float kc = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1f, k)); // ends exactly where the lap's chase camera starts
                cam.position = Vector3.Lerp(camLift, pos - dir * 90f + radial * 32f, kc);
                cam.rotation = Quaternion.LookRotation(Vector3.Lerp(pos, pos + dir * 40f - radial * 10f, kc) - cam.position, radial);
                yield return null;
            }
            // ---- 2. ONE LAP AROUND MARS: chase the rocket, then far back to see it circle the whole planet, then close again
            if (exhaust) exhaust.Stop();
            Cinema.I.Caption("ONE LAP AROUND MARS  ·  GOODBYE, MARS!", 4f);
            t = 0; dur = 12f;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur;
                float th = Mathf.PI * 2f * k;
                var pos = P(th, R0); var tang = Tan(th); var radial = (pos - c).normalized;
                Ship.position = pos; Ship.rotation = Quaternion.LookRotation(tang, nrm);
                float pb = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.18f, 0.38f, k)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 0.92f, k)));
                var chase = pos - tang * 90f + radial * 32f;
                var wide = c + (nrm * 0.85f + w * 0.35f).normalized * (MR * 3.4f);     // above the orbit: you see the whole circle
                var cp = Vector3.Lerp(chase, wide, pb); cam.position = cp;
                var look = Vector3.Lerp(pos + tang * 40f - radial * 10f, c, pb);
                cam.rotation = Quaternion.LookRotation(look - cp, Vector3.Lerp(radial, v0, pb));
                D_Intro.SetGlow(glint, Mathf.Lerp(1f, 95f, pb), new Color(1f, 0.95f, 0.85f, 0.9f * pb));
                trail.time = Mathf.Lerp(7f, 11f, pb); trail.widthMultiplier = Mathf.Lerp(9f, 26f, pb);
                yield return null;
            }
            // ---- 3. THE BURN FOR EARTH: the engine fires and the rocket leaves Mars; the camera stays with it
            ResetEarth();
            Vector3 sp = Ship.position, tang0 = Tan(0), toEarth = (Earth.position - sp).normalized;
            var outDir = Vector3.Slerp(tang0, toEarth, 0.5f).normalized;
            if (exhaust) exhaust.Play();
            if (landerLight) landerLight.enabled = true;
            Sfx.Play("rocket", 0.9f, 0.7f);
            Cinema.I.Caption("ENGINE BURN  ·  NEXT STOP: EARTH!", 4f);
            var sideV = Vector3.Cross(outDir, nrm).normalized;
            t = 0; dur = 7.5f; float dist = 0, spd = 40f;
            Vector3 camHold = Vector3.zero;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur;
                spd += Time.deltaTime * 85f; dist += spd * Time.deltaTime;
                var dir = Vector3.Slerp(tang0, outDir, Mathf.SmoothStep(0, 1, Mathf.Min(1, t / 2.5f)));
                Ship.position = sp + Vector3.Slerp(tang0, outDir, Mathf.Min(1, t / 2.5f)) * dist;
                Ship.rotation = Quaternion.LookRotation(dir, nrm);
                { float g = Mathf.InverseLerp(0.6f, 1f, k); D_Intro.SetGlow(glint, Mathf.Lerp(1f, 70f, g), new Color(1f, 0.9f, 0.75f, 0.95f * g)); }
                if (k < 0.6f)
                {   // riding along beside it: the flame, Mars behind
                    var cp = Ship.position - dir * Mathf.Lerp(80f, 150f, k / 0.6f) + sideV * 45f + nrm * 25f;
                    cam.position = cp; cam.rotation = Quaternion.LookRotation(Ship.position + dir * 30f - cp, nrm);
                    camHold = cp;
                }
                else
                {   // the camera stops: the rocket flies away, smaller and smaller, a bright spark heading for Earth
                    cam.position = camHold; cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(Ship.position - camHold, nrm), Time.deltaTime * 4f);
                }
                yield return null;
            }
            Destroy(trail); if (glint) Destroy(glint.gameObject);
            // ---- 4. HOME: 7 months later the rocket comes to the sunny side of EARTH and dives into its air. The game ends there.
            yield return Cinema.I.ToBlack(0.8f);
            if (exhaust) exhaust.Stop();
            Mars.gameObject.SetActive(false); if (MarsHalo) MarsHalo.gameObject.SetActive(false);
            float ER = 2600;
            Vector3 earthC = c + new Vector3(0, -ER * 0.4f, 7000);
            Earth.position = earthC; Earth.localScale = Vector3.one * ER * 2; Earth.localRotation = Quaternion.Euler(-20, 160, 0);
            Vector3 sunW = (D_Intro.Sun + Vector3.up * 0.3f).normalized, eSide = Vector3.Cross(Vector3.up, sunW).normalized;
            Vector3 camDir = (sunW * 0.85f + eSide * 0.45f + Vector3.up * 0.2f).normalized;        // we look at the day side
            Vector3 camP = earthC + camDir * ER * 2.3f;
            Vector3 site = (sunW + eSide * 0.1f + Vector3.up * 0.3f).normalized;                     // where we go in
            Vector3 entryP = earthC + site * (ER + 40f);
            Vector3 shipFrom = camP + (earthC - camP).normalized * 160f - eSide * 25f - Vector3.up * 10f;
            var hot = D_Intro.Glow(Ship, Ship.position, 1, new Color(1f, 0.55f, 0.2f, 0f));
            Cinema.I.Caption("7 MONTHS LATER  ·  HOME!", 4);
            yield return Cinema.I.FromBlack(1.0f);
            t = 0; dur = 7f; Vector3 shipP = shipFrom;
            while (t < dur)
            {
                t += Time.deltaTime; float k = Tween.EaseInOut(t / dur);
                shipP = Vector3.Lerp(shipFrom, entryP, k * 0.75f);
                Ship.position = shipP; Ship.rotation = Quaternion.LookRotation(entryP - shipP);
                cam.position = camP + (earthC - camP).normalized * k * 500f;
                cam.rotation = Quaternion.LookRotation(Vector3.Lerp(Ship.position, earthC, 0.25f + k * 0.45f) - cam.position);
                D_Intro.SetGlow(hot, Mathf.Lerp(1f, 40f, k), new Color(1f, 0.95f, 0.85f, 0.8f * k)); // far away: a bright spark
                yield return null;
            }
            // into Earth's air: the heat glow, the camera right behind, then everything goes white
            Cinema.I.Caption("ENTERING EARTH'S AIR  ·  WELCOME HOME!", 5);
            Sfx.Play("whoosh", 0.9f, 0.6f);
            if (plasma) plasma.Play();
            Vector3 p0 = shipP, dive = earthC + site * (ER - 300f);
            var vdir = (dive - p0).normalized;
            var upV = Vector3.Cross(vdir, eSide).normalized; if (Vector3.Dot(upV, site) < 0) upV = -upV;
            t = 0; dur = 6f; bool white = false;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur;
                Ship.position = Vector3.Lerp(p0, dive, k * k);
                Ship.rotation = Quaternion.LookRotation(vdir, upV) * Quaternion.Euler(0, 0, t * 25f);
                float heat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.6f, k));
                D_Intro.SetGlow(hot, Mathf.Lerp(20f, 90f, heat) * (0.9f + 0.1f * Mathf.Sin(t * 20f)), new Color(1f, Mathf.Lerp(0.9f, 0.5f, heat), Mathf.Lerp(0.8f, 0.2f, heat), 0.9f));
                var cp = Ship.position - vdir * Mathf.Lerp(160f, 110f, k) + upV * 40f + FX.Sway(heat * 0.6f, 1.4f);
                cam.position = cp; cam.rotation = Quaternion.LookRotation(Ship.position + vdir * 60f - cp, upV);
                if (!white && k > 0.72f) { white = true; Cinema.I.StartCoroutine(Cinema.I.WhiteOut(1.4f)); }
                yield return null;
            }
            Cinema.I.Caption("YOU MADE IT HOME, COMMANDER!", 3.5f);
            yield return new WaitForSeconds(1.2f);
            yield return Cinema.I.ToBlack(0.8f);
            Cinema.I.StartCoroutine(Cinema.I.WhiteIn(0.1f));
            if (plasma) plasma.Stop(); if (hot) Destroy(hot.gameObject);
            Ship.gameObject.SetActive(false);
            Mars.gameObject.SetActive(true); if (MarsHalo) MarsHalo.gameObject.SetActive(true);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.8f)); // the end screen fades in
            ResetEarth();
        }
    }
}
