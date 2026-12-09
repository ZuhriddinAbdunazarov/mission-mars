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
            Vector3 start = c + new Vector3(-200, MarsR + 80, -300);
            Vector3 toEarth = (Earth.position - start).normalized;
            float t = 0, dur = 8f;
            Cinema.I.Caption("LEAVING MARS  ·  THE LAUNCH WINDOW IS OPEN", 4);
            yield return Cinema.I.FromBlack(1.2f);
            while (t < dur)
            {
                t += Time.deltaTime; float k = Tween.EaseInOut(t / dur);
                Ship.position = start + toEarth * (t * 60 + t * t * 14);
                Ship.rotation = Quaternion.LookRotation(toEarth);
                cam.position = Ship.position - toEarth * Mathf.Lerp(60, 160, k) + Vector3.Cross(toEarth, Vector3.up) * 30 + Vector3.up * Mathf.Lerp(-10, 40, k);
                cam.rotation = Quaternion.Slerp(Quaternion.LookRotation(Ship.position - cam.position), Quaternion.LookRotation(Earth.position - cam.position), k * 0.85f);
                yield return null;
            }
            // arrive: big Earth, ship heading in
            yield return Cinema.I.ToBlack(0.8f);
            float ER = 2600;
            Vector3 earthC = c + new Vector3(0, -ER * 0.4f, 7000);
            Earth.position = earthC; Earth.localScale = Vector3.one * ER * 2; Earth.localRotation = Quaternion.Euler(-20, 160, 0);
            Vector3 camP = earthC + new Vector3(-ER * 0.9f, ER * 0.7f, -ER * 1.6f);
            Cinema.I.Caption("7 MONTHS LATER  ·  HOME", 4);
            yield return Cinema.I.FromBlack(1.0f);
            t = 0; dur = 7f;
            while (t < dur)
            {
                t += Time.deltaTime; float k = Tween.EaseInOut(t / dur);
                Vector3 shipP = Vector3.Lerp(camP + (earthC - camP).normalized * 60 + Vector3.right * 10, earthC + (camP - earthC).normalized * (ER + 200), k * 0.35f);
                Ship.position = shipP; Ship.rotation = Quaternion.LookRotation(earthC - shipP);
                cam.position = camP + (earthC - camP).normalized * k * 300;
                cam.rotation = Quaternion.LookRotation(Vector3.Lerp(Ship.position, earthC, 0.3f + k * 0.5f) - cam.position);
                yield return null;
            }
            // then the same steps as the Mars landing: one lap around Earth, drop the service stage, entry, parachutes, splashdown
            yield return Cinema.I.ToBlack(0.5f);
            if (exhaust) exhaust.Stop(); Ship.gameObject.SetActive(false);
            yield return D_HomeLanding.Run(this);
            ResetEarth();
        }
    }
}
