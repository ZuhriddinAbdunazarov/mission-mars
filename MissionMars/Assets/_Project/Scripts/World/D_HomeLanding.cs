using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The trip HOME, filmed like the Mars landing and with NOVA explaining every step: one lap around EARTH with the
    /// LANDING SITE lighting up, the solar wings fold in, the service stage drops away, the capsule glows red-hot in Earth's air,
    /// then THREE PARACHUTES open (Earth's air is thick: on Mars it was too thin, so we needed rockets), the last seconds from the
    /// pilot seat, and just before touchdown small SOFT-LANDING ROCKETS fire, like the real Soyuz capsule landing on land.</summary>
    public static class D_HomeLanding
    {
        static readonly Vector3 Sun = new Vector3(1, 0.25f, 0.35f).normalized;
        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        static void Say(NovaMood.Kind mood, string text) => NovaTalk.FilmSay(mood, text);
        static bool Talking => NovaTalk.Reading;

        /// <summary>A soft glowing spot that always faces the camera (the landing site seen from space).</summary>
        static ParticleSystem Glow(Transform parent, Vector3 pos, float size, Color col)
        {
            return FX.Make("Glow", pos, parent, FX.AddPuff, p =>
            {
                var m = p.main; m.loop = true; m.duration = 1; m.startLifetime = 100000f; m.startSpeed = 0; m.startSize = size; m.startColor = col;
                m.maxParticles = 1; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var e = p.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 1) });
                var sh = p.shape; sh.enabled = false;
            });
        }
        static void SetGlow(ParticleSystem p, float size, Color col)
        {
            var parts = new ParticleSystem.Particle[1]; int n = p.GetParticles(parts);
            if (n > 0) { parts[0].startSize = size; parts[0].startColor = col; p.SetParticles(parts, n); }
        }
        /// <summary>Grass and dry soil of a wide, flat steppe (seen from the air).</summary>
        static Texture2D Steppe()
        {
            const int N = 128; var tx = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var grass = new Color(0.42f, 0.5f, 0.26f); var dry = new Color(0.62f, 0.58f, 0.38f); var soil = new Color(0.45f, 0.38f, 0.27f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float a = Mathf.PerlinNoise(x * 0.06f, y * 0.06f), b = Mathf.PerlinNoise(x * 0.23f + 9, y * 0.23f + 3);
                    var c = Color.Lerp(grass, dry, Mathf.SmoothStep(0, 1, a)); c = Color.Lerp(c, soil, Mathf.Clamp01((b - 0.62f) * 3f));
                    c *= 0.9f + 0.2f * Mathf.PerlinNoise(x * 0.7f, y * 0.7f); c.a = 1; tx.SetPixel(x, y, c);
                }
            tx.Apply(); return tx;
        }

        public static IEnumerator Run(SpaceSet s)
        {
            var tmp = new GameObject("D_HomeSpace").transform; tmp.SetParent(s.transform, true);
            var cam = s.Cam; var ct = cam.transform;
            var clear0 = cam.clearFlags; var bg0 = cam.backgroundColor; float far0 = cam.farClipPlane, fov0 = cam.fieldOfView;
            bool fog0 = RenderSettings.fog; var fogC0 = RenderSettings.fogColor; var fogM0 = RenderSettings.fogMode; float fs0 = RenderSettings.fogStartDistance, fe0 = RenderSettings.fogEndDistance;
            var ship = D_LanderRig.Build(tmp, Vector3.zero, Quaternion.identity, 1f);
            ship.Flight(); ship.SetPanels(1);
            foreach (var r in ship.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 c = s.transform.position;
            NovaTalk.FilmBegin(cam);
            cam.fieldOfView = 50;

            // ---- 1. ONE LAP AROUND EARTH: chase the ship, then far back to see the whole planet and the LANDING SITE
            const float ER = 1500f;
            Vector3 E = c + new Vector3(0, 0, -40000);
            s.Earth.position = E; s.Earth.localScale = Vector3.one * ER * 2; s.Earth.localRotation = Quaternion.Euler(-15, 200, 23);
            if (s.EarthHalo) s.EarthHalo.gameObject.SetActive(false);
            Vector3 w = (Sun + Vector3.up * 0.3f).normalized; var wSide = Vector3.Cross(Vector3.up, w).normalized;
            Vector3 u0 = (w + Vector3.up * 0.22f + wSide * 0.12f).normalized;
            Vector3 nrm = Vector3.Cross(u0, Vector3.up).normalized; if (Vector3.Dot(nrm, w) < 0) nrm = -nrm;
            Vector3 v0 = Vector3.Cross(nrm, u0).normalized; float R0 = ER + 230;
            Vector3 P(float th) => E + (Mathf.Cos(th) * u0 + Mathf.Sin(th) * v0) * R0;
            var site = (w + Vector3.up * 0.25f).normalized;
            var mk = new GameObject("LandingSite").transform; mk.SetParent(tmp, false);
            mk.position = E + site * ER; mk.rotation = Quaternion.FromToRotation(Vector3.up, site);
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beam", mk, Vector3.up * 150, new Vector3(16, 150, 16), R.Emissive(Color.black, new Color(0.3f, 0.95f, 1f) * 3f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var glow = Glow(mk, mk.position, 160, new Color(0.4f, 0.95f, 1f, 0.9f));
            var siteName = MarsWorld.World3DText(tmp, Vector3.zero, "LANDING SITE", 200, new Color(0.5f, 0.95f, 1f)); siteName.transform.localScale = Vector3.one * 7f;
            mk.gameObject.SetActive(false); siteName.gameObject.SetActive(false);
            var trail = ship.gameObject.AddComponent<TrailRenderer>(); trail.time = 9f; trail.minVertexDistance = 6f; trail.sharedMaterial = FX.Add; trail.widthMultiplier = 5f;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 1) }, new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = gr; trail.emitting = false;
            Cinema.I.Caption("EARTH ORBIT  ·  ONE LAP AROUND OUR HOME PLANET", 4f);
            Sfx.Play("whoosh", 0.6f, 0.7f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.6f));
            Say(NovaMood.Kind.Happy, "We're back at EARTH! One lap, then we go down.");
            float t = 0, dur = 9f; bool told = false, shown = false;
            const float th0 = -Mathf.PI * 2 - 0.55f, th1 = -0.3f;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime; float k = Mathf.Min(1f, t / dur);
                float th = Mathf.Lerp(th0, th1, k);
                var p = P(th); var tang = (P(th + 0.001f) - p).normalized; var radial = (p - E).normalized;
                ship.transform.position = p; ship.transform.rotation = Quaternion.LookRotation(tang, radial);
                ship.SetPanels(1f - Smooth(6.0f, 8.4f, t)); // the wings fold in before the hot entry
                if (t > 0.3f) trail.emitting = true;
                if (!shown && t > 4.2f)
                {
                    shown = true; mk.gameObject.SetActive(true); siteName.gameObject.SetActive(true); glow.Clear(); glow.Play(); Sfx.Play("notify", 0.6f, 1.1f);
                    Cinema.I.Caption("OUR LANDING SITE  ·  A WIDE, FLAT FIELD", 4f);
                    Say(NovaMood.Kind.Wow, "The blue light is our LANDING SITE: a wide, flat field!");
                }
                if (shown) { SetGlow(glow, 220 * (0.75f + 0.25f * Mathf.Sin(t * 6f)), new Color(0.4f, 0.95f, 1f, 0.9f)); siteName.transform.position = mk.position + ct.up * 330f; siteName.transform.rotation = ct.rotation; }
                if (!told && t > 6.2f)
                {
                    told = true; Cinema.I.Caption("THE SOLAR WINGS FOLD AWAY  ·  GET READY FOR THE HOT ENTRY", 3.2f); Sfx.Play("whoosh", 0.5f, 0.6f);
                    Say(NovaMood.Kind.Talk, "We fold our solar wings so they won't burn.");
                }
                float pb = Smooth(2.5f, 5.0f, t) * (1f - Smooth(6.4f, 8.4f, t)); // out to see the whole Earth, then back in
                var chase = p - tang * 16f + radial * 9f; var wide = E + w * (ER * 3.1f);
                var cp = Vector3.Lerp(chase, wide, pb); ct.position = cp;
                var look = Vector3.Lerp(p + tang * 20f - radial * 14f, Vector3.Lerp(E, mk.position, 0.55f), pb);
                ct.rotation = Quaternion.LookRotation(look - cp, Vector3.Lerp(radial, Vector3.up, pb));
                yield return null;
            }
            trail.emitting = false;
            mk.gameObject.SetActive(false); siteName.gameObject.SetActive(false);

            // ---- 2. the service stage drops away: the wings and the big engines are not needed for the last part of the trip
            var dropped = new GameObject("ServiceStage").transform; dropped.SetParent(tmp, false); dropped.SetPositionAndRotation(ship.transform.position, ship.transform.rotation);
            foreach (var pnl in ship.Panels) if (pnl) pnl.SetParent(dropped, true);
            foreach (var tr in ship.GetComponentsInChildren<Transform>()) if (tr.name.StartsWith("Descent engines") || tr.name.StartsWith("Service module")) { tr.SetParent(dropped, true); }
            Cinema.I.Caption("SERVICE STAGE AWAY  ·  ONLY THE CREW CAPSULE GOES DOWN", 3f);
            Sfx.Play("click", 0.9f, 0.6f); Sfx.Play("thud", 0.6f, 1.3f);
            Say(NovaMood.Kind.Talk, "Bye, SERVICE STAGE! Only our capsule goes down.");
            t = 0; dur = 3.2f; var sp = ship.transform.position; var sdir = -ship.transform.forward; var sUp = ship.transform.up;
            while ((t < dur || Talking) && t < 20f)
            {
                t += Time.deltaTime;
                ship.transform.position = sp + ship.transform.forward * (6f * t);
                dropped.position += (sdir * 2.5f - sUp * 1.2f) * Time.deltaTime * 2f;
                dropped.Rotate(new Vector3(14, 8, 20) * Time.deltaTime, Space.Self);
                var cp = sp + Vector3.Cross(ship.transform.forward, sUp) * 18f + sUp * 5f - ship.transform.forward * 4f + ship.transform.forward * (3f * t);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(Vector3.Lerp(ship.transform.position, dropped.position, 0.5f) - cp, sUp);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
            dropped.gameObject.SetActive(false);

            // ---- 3. ENTRY: the air around the capsule glows red-hot, the heat shield glows, the camera shakes
            var along = Vector3.Cross(Vector3.Cross(site, Vector3.up).normalized, site).normalized;
            Vector3 A = E + (site - along * 0.22f).normalized * (ER + 170), B = E + (site - along * 0.06f).normalized * (ER + 45);
            var vdir = (B - A).normalized;
            Object.Destroy(trail);
            cam.fieldOfView = 55;
            var plasmaHolder = new GameObject("PlasmaHolder").transform; plasmaHolder.SetParent(ship.transform, false);
            var plasma = FX.Plasma(plasmaHolder, 1.0f); var sheath = FX.Plasma(plasmaHolder, 1.9f);
            var heat = new GameObject("HeatLight").AddComponent<Light>(); heat.transform.SetParent(ship.transform, false);
            heat.type = LightType.Point; heat.range = 40; heat.intensity = 0; heat.color = new Color(1f, 0.5f, 0.2f); heat.transform.localPosition = new Vector3(0, -1.5f, 0);
            Cinema.I.Caption("ENTERING EARTH'S AIR  ·  THE HEAT SHIELD KEEPS US SAFE!", 4f);
            Sfx.Play("whoosh", 0.9f, 0.6f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.4f));
            Say(NovaMood.Kind.Brave, "Hold on! The air gets RED-HOT, but our HEAT SHIELD protects us!");
            t = 0; dur = 6.5f; bool thick = false;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime; float k = Mathf.Min(1f, t / dur);
                var p = Vector3.Lerp(A, B, k); ship.transform.position = p;
                var radial = (p - E).normalized;
                ship.transform.rotation = Quaternion.LookRotation(radial, -vdir) * Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4f, t * 30f, Mathf.Sin(t * 1.7f) * 4f);
                plasmaHolder.rotation = Quaternion.LookRotation(vdir);
                float g = Smooth(0, 2.2f, t); ship.SetGlow(g * (0.85f + 0.15f * Mathf.Sin(t * 23f))); heat.intensity = 6f * g;
                if (!thick && t > 3.4f) { thick = true; Say(NovaMood.Kind.Wow, "Earth's air is THICK: it slows us down a lot!"); }
                var cp = p + Vector3.Cross(vdir, radial).normalized * 13f - vdir * 4f + radial * 2.5f + Random.insideUnitSphere * (0.15f + k * 0.5f);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(p + vdir * 5f - radial * 1.5f - cp, radial);
                yield return null;
            }
            yield return Cinema.I.WhiteOut(0.35f);
            plasma.Stop(); sheath.Stop(); heat.enabled = false; ship.SetGlow(0);

            // ---- 4. PARACHUTES over the wide green steppe (blue sky, a few clouds, the landing site glowing below)
            s.Earth.gameObject.SetActive(false); s.Mars.gameObject.SetActive(false);
            var land = c + new Vector3(90000, 0, 0);
            var sky = new Color(0.55f, 0.75f, 0.95f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky; cam.farClipPlane = 9000; cam.fieldOfView = 50;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.68f, 0.8f, 0.92f); RenderSettings.fogStartDistance = 400; RenderSettings.fogEndDistance = 6000;
            var gm = R.Lit(Color.white, 0.12f); gm.mainTexture = Steppe(); gm.mainTextureScale = new Vector2(300, 300);
            var ground = ProcMesh.Prim(PrimitiveType.Plane, "Steppe", tmp, Vector3.zero, new Vector3(2000, 1, 2000), gm, null, false);
            ground.transform.position = land;
            var cloudM = R.Emissive(new Color(0.95f, 0.96f, 0.98f), new Color(0.78f, 0.8f, 0.84f), 0f); // glowing a little: lit from behind they went black
            var rnd = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {   // puffy clouds we fall past (some above, some below the capsule)
                var cc = land + new Vector3(((float)rnd.NextDouble() - 0.5f) * 900f, 180f + (float)rnd.NextDouble() * 320f, ((float)rnd.NextDouble() - 0.5f) * 900f);
                for (int j = 0; j < 3; j++)
                {
                    var pf = ProcMesh.Prim(PrimitiveType.Sphere, "Cloud", tmp, Vector3.zero, new Vector3(60, 22, 45) * (0.7f + 0.5f * (float)rnd.NextDouble()), cloudM, null, false);
                    pf.transform.position = cc + new Vector3((j - 1) * 30f, (float)rnd.NextDouble() * 8f, ((float)rnd.NextDouble() - 0.5f) * 20f);
                    pf.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            // the landing site on the ground: a glowing blue ring
            var ring = ProcMesh.Prim(PrimitiveType.Cylinder, "SiteRing", tmp, Vector3.zero, new Vector3(14, 0.03f, 14), R.Holo(new Color(0.4f, 0.95f, 1f), 0.6f, 0.02f, 0f), null, false);
            ring.transform.position = land + Vector3.up * 0.1f; ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var capsule = ship.transform; capsule.rotation = Quaternion.identity;
            // three big orange-and-white parachutes on long lines
            var chutes = new GameObject("Parachutes").transform; chutes.SetParent(capsule, false);
            var orange = R.Lit(new Color(1f, 0.45f, 0.1f), 0.3f); var whiteM = R.Lit(new Color(0.95f, 0.95f, 0.95f), 0.3f);
            var lineM = R.Lit(new Color(0.85f, 0.85f, 0.85f), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f; var off = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7f;
                var dome = ProcMesh.MeshObj("Chute", ProcMesh.Dome(24, 8, 0), i == 1 ? whiteM : orange, chutes);
                dome.transform.localPosition = Vector3.up * 26f + off; dome.transform.localScale = new Vector3(8f, 4.5f, 8f);
                dome.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 26f + off).normalized);
                for (int j = 0; j < 6; j++)
                {
                    var lr = new GameObject("Line").AddComponent<LineRenderer>(); lr.transform.SetParent(chutes, false); lr.useWorldSpace = false;
                    lr.widthMultiplier = 0.05f; lr.sharedMaterial = lineM; lr.positionCount = 2; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    float b = j * Mathf.PI / 3f; var rim = dome.transform.localPosition + dome.transform.localRotation * (new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 3.9f);
                    lr.SetPosition(0, Vector3.up * 4.6f); lr.SetPosition(1, rim);
                }
            }
            chutes.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            Cinema.I.Caption("PARACHUTES OPEN!  ·  EARTH'S THICK AIR SLOWS US DOWN", 4f);
            Cinema.I.StartCoroutine(Cinema.I.WhiteIn(0.6f));
            Sfx.Play("whoosh", 0.8f, 0.5f); Sfx.Play("thud", 0.7f, 0.7f);
            Say(NovaMood.Kind.Wow, "PARACHUTES! Earth's thick air catches them. On Mars it was too thin!");
            var side = new Vector3(1, 0, 0.4f).normalized; var back = Vector3.Cross(Vector3.up, side);
            t = 0; dur = 9f; float alt = 0; bool legsSaid = false;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime; float k = Mathf.Min(1f, t / dur);
                alt = 620f - 560f * (0.55f * k + 0.45f * (2 * k - k * k)); // fast at first, then slower (ends at 60 m)
                capsule.position = land + Vector3.up * alt;
                capsule.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3f, t * 5f, Mathf.Sin(t * 0.9f) * 2.5f);
                chutes.localScale = Vector3.one * Mathf.Lerp(0.05f, 1f, Smooth(0.2f, 1.8f, t));
                ship.SetLegs(Smooth(4.5f, 6.2f, t));
                if (!legsSaid && t > 4.5f && !Talking) { legsSaid = true; Say(NovaMood.Kind.Talk, "LANDING LEGS out! The same as on Mars."); }
                // camera: under the capsule looking up at the three parachutes, then above it looking down at the landing site
                float kc = Smooth(2.5f, 7.5f, t);
                var cp = capsule.position + Vector3.Lerp(side * 26f + back * 10f - Vector3.up * 12f, side * 22f + back * 14f + Vector3.up * 30f, kc);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(Vector3.Lerp(capsule.position + Vector3.up * 16f, capsule.position - Vector3.up * 6f, kc) - cp);
                yield return null;
            }

            // ---- 5. the last metres: from the PILOT SEAT, then SOFT-LANDING ROCKETS fire a moment before touchdown
            Cinema.I.Caption("ALMOST HOME  ·  THE GROUND COMES UP", 3f);
            Say(NovaMood.Kind.Talk, "Slower... slower... the ground is coming!");
            var flames = new List<ParticleSystem>(); Light retro = null; ParticleSystem dust = null;
            bool inside = false, outAgain = false, fired = false, down = false; float tDown = 0;
            const float tLand = 6.0f, alt0 = 60f, tInside = 0.6f, tOut = 4.2f, tFire = 4.9f;
            var camBase = land + side * 30f + back * 16f + Vector3.up * 2.2f;
            t = 0; dur = 11f;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / tLand);
                alt = alt0 * (1 - u) * (1 - u * 0.55f); // the rockets take the last bit of speed away
                if (t > tFire && !down) alt = Mathf.Min(alt, Mathf.Lerp(alt, 0, Smooth(tFire, tLand, t)));
                float bounce = 0;
                if (!fired && t > tFire)
                {   // the SOFT-LANDING ROCKETS under the heat shield: one short, loud puff of fire and dust
                    fired = true;
                    for (int i = 0; i < 4; i++)
                    {
                        var f = FX.Flame(capsule, 0.28f); float a = i * Mathf.PI * 0.5f + 0.4f;
                        f.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.9f, -0.3f, Mathf.Sin(a) * 0.9f); f.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        flames.Add(f);
                    }
                    retro = new GameObject("RetroLight").AddComponent<Light>(); retro.transform.SetParent(capsule, false); retro.transform.localPosition = Vector3.down * 1.2f;
                    retro.type = LightType.Point; retro.range = 20; retro.intensity = 4f; retro.color = new Color(1f, 0.6f, 0.3f);
                    dust = FX.DustBlast(land, 0.35f, false); dust.transform.SetParent(tmp, true);
                    Sfx.Play("explosion", 0.45f, 1.3f); Sfx.Play("thud", 0.8f, 0.8f);
                    Cinema.I.Caption("SOFT-LANDING ROCKETS  ·  LIKE THE REAL SOYUZ CAPSULE", 3f);
                    Say(NovaMood.Kind.Wow, "NOW! Small ROCKETS fire for a SOFT touchdown!");
                }
                if (u >= 1)
                {
                    if (!down)
                    {
                        down = true; tDown = t; Sfx.Play("thud", 1f, 0.7f); Sfx.Play("thud", 0.6f, 0.5f);
                        Cinema.I.Caption("TOUCHDOWN!  ·  6 MARS SAMPLES ARE HOME!", 5f);
                        Say(NovaMood.Kind.Happy, "TOUCHDOWN! We're HOME, with 6 Mars samples! Well done, commander!");
                    }
                    float e = t - tDown; bounce = -0.12f * Mathf.Exp(-5f * e) * Mathf.Sin(14f * e);
                    if (e > 0.25f) foreach (var f in flames) if (f && f.isPlaying) f.Stop();
                    if (retro) retro.intensity = Mathf.Lerp(retro.intensity, 0, Time.deltaTime * 6f);
                    // the parachutes sink down beside the capsule
                    chutes.localPosition = Vector3.Lerp(chutes.localPosition, side * 14f - Vector3.up * 2f, Time.deltaTime * 0.8f);
                    chutes.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, Smooth(0.2f, 3f, e));
                    chutes.localRotation = Quaternion.Slerp(chutes.localRotation, Quaternion.Euler(0, 0, -70), Time.deltaTime * 0.8f);
                }
                capsule.position = land + Vector3.up * (alt + bounce);
                if (!down) capsule.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2f * (1 - u), (9f + t) * 5f, Mathf.Sin(t * 0.9f) * 1.5f * (1 - u));
                // the first seconds from the PILOT SEAT (the team's cockpit model): the steppe comes up in the big windows
                if (!inside && t > tInside)
                {
                    inside = true; ship.ShowCabin(true);
                    if (!ship.HasCockpit) ship.ShowCabin(false);
                    else { cam.fieldOfView = 64; Cinema.I.Caption("IN THE COCKPIT  ·  THE GROUND COMES UP FAST", 2.4f); }
                }
                if (inside && ship.HasCockpit && !outAgain && t > tOut) { outAgain = true; ship.ShowCabin(false); cam.fieldOfView = 46; }
                if (inside && ship.HasCockpit && !outAgain)
                {
                    float rumble = 0.012f;
                    ct.position = ship.EyeW + Random.insideUnitSphere * rumble;
                    ct.rotation = Quaternion.Euler(Mathf.Lerp(22f, 14f, Smooth(tInside, tOut, t)), ship.YawOut, Random.Range(-1f, 1f) * rumble * 6f);
                    yield return null; continue;
                }
                float shake = down ? Mathf.Max(0, 0.35f - (t - tDown) * 0.4f) : fired ? 0.12f : 0.03f;
                var cp = camBase + Random.insideUnitSphere * shake;
                ct.position = cp; ct.rotation = Quaternion.LookRotation(capsule.position + Vector3.up * 2.2f - cp);
                cam.fieldOfView = Mathf.Lerp(46f, 38f, Smooth(tOut, tLand, t));
                yield return null;
            }
            NovaTalk.FilmEnd();
            yield return Cinema.I.ToBlack(0.8f);
            // put everything back for the end screen
            cam.clearFlags = clear0; cam.backgroundColor = bg0; cam.farClipPlane = far0; cam.fieldOfView = fov0;
            RenderSettings.fog = fog0; RenderSettings.fogColor = fogC0; RenderSettings.fogMode = fogM0; RenderSettings.fogStartDistance = fs0; RenderSettings.fogEndDistance = fe0;
            s.Earth.gameObject.SetActive(true); s.Mars.gameObject.SetActive(true); if (s.EarthHalo) s.EarthHalo.gameObject.SetActive(true);
            Object.Destroy(tmp.gameObject);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.8f));
        }
    }
}
