using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The opening film (about 2 minutes): the solar system and the launch window, Earth with NOVA showing us our home, the launch with stage
    /// separation, a lap around Earth and the engine burn, 7 months of cruise, a lap around Mars, a fiery entry where
    /// three parts tear off, the heat shield drops, small retro rockets bring us straight down next to the base (no parachute). Then the game starts
    /// inside the landed capsule: press E to open the hatch. Hold H to skip.</summary>
    public static class D_Intro
    {
        /// <summary>For the picture test: the shot that is playing now.</summary>
        public static int BeatNo = -1; public static string BeatName = ""; public static float BeatLen;
        /// <summary>Watch = play the whole film even in a quick test (-introshot). Done = the film is over.</summary>
        public static bool Watch, Done;

        static readonly Vector3 Sun = new Vector3(1, 0.25f, 0.35f).normalized; // the Sun as seen in the space scenes
        static Transform tmp, tmpSurf; static AudioSource loop;
        static D_Rocket rocket; static D_LanderRig ship;
        static readonly List<GameObject> onLander = new List<GameObject>();
        static System.DateTime launchDate; static GameObject mapLabel;

        static void Beat(int n, string name, float len) { BeatNo = n; BeatName = name; BeatLen = len; Debug.Log($"[Intro] shot {n:00} {name}"); }

        static void Loop(string name, float vol, float pitch = 1f, float fade = 0.6f)
        {
            if (loop) { var old = loop; AudioManager.I.FadeSource(old, 0, 0.5f); Object.Destroy(old.gameObject, 0.6f); }
            loop = null;
            if (name == null) return;
            loop = AudioManager.I.Loop(name, 0f); loop.pitch = pitch; AudioManager.I.FadeSource(loop, vol, fade);
        }

        static string D(System.DateTime d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

        // ================================================================== the film
        public static IEnumerator Run(SpaceSet s)
        {
            Done = false;
            launchDate = (Game.Story ? Game.Story.StartDate : System.DateTime.UtcNow.Date).AddDays(-210);
            if (Story.QuickStart && !Watch) { Finish(s); Done = true; yield break; } // the automatic tests start on the ground at once
            tmp = new GameObject("D_IntroSpace").transform; tmp.SetParent(s.transform, true);
            AudioManager.I.StopMusic(1f);
            Vector3 c = s.transform.position;

            yield return SolarSystem(s, c);
            yield return EarthClose(s, c);
            yield return Launch(s, c);
            yield return ParkingOrbit(s, c);
            yield return Cruise(s, c);
            yield return MarsOrbit(s, c);
            yield return Entry(s, c);
            yield return Descent(s);
            Finish(s);
            Done = true;
        }

        /// <summary>The film is over or skipped: clean up, and leave the map lander standing where it landed.</summary>
        public static void Stop(SpaceSet s) => Finish(s);
        static void Finish(SpaceSet s)
        {
            Loop(null, 0); NovaTalk.Abort = true; NovaTalk.FilmEnd(); // a skipped film: NOVA stops talking
            if (Cinema.I) Cinema.I.Counter(null);
            foreach (var g in onLander) if (g) Object.Destroy(g);
            onLander.Clear();
            if (tmp) Object.Destroy(tmp.gameObject);
            if (tmpSurf) Object.Destroy(tmpSurf.gameObject);
            tmp = tmpSurf = null; rocket = null; ship = null;
            if (D_LanderRig.Map) { D_LanderRig.Map.ShowCabin(false); D_LanderRig.Map.Landed(); }
            if (mapLabel) { mapLabel.SetActive(true); mapLabel = null; }
            if (s) s.ResetEarth();
            Done = true;
        }

        // ------------------------------------------------------------------ helpers
        static Material PMat(Texture tex, Color tint, Color atmo, float atmoS, float emis = 0)
        {
            var m = new Material(R.Template("Planet"));
            if (tex) m.SetTexture("_MainTex", tex);
            m.SetColor("_Tint", tint); m.SetColor("_AtmoColor", atmo); m.SetFloat("_AtmoStrength", atmoS);
            m.SetFloat("_Emission", emis); m.SetFloat("_NightLevel", 0.05f); m.SetVector("_SunDirW", Sun);
            return m;
        }
        static Transform Ball(string n, Transform parent, float r, Material m)
        {
            var g = ProcMesh.Prim(PrimitiveType.Sphere, n, parent, Vector3.zero, Vector3.one * r * 2, m, null, false);
            g.GetComponent<MeshFilter>().sharedMesh = ProcMesh.HiSphere;
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }
        /// <summary>Gas-giant stripes.</summary>
        static Texture2D Bands(Color a, Color b, int seed)
        {
            var t = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 128; y++)
            {
                float k = Mathf.PerlinNoise(seed * 7.3f, y * 0.11f) * 0.7f + Mathf.Sin(y * 0.45f) * 0.15f + 0.15f;
                var col = Color.Lerp(a, b, Mathf.Clamp01(k));
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, col);
            }
            t.Apply(); return t;
        }
        /// <summary>A soft glowing spot that always faces the camera.</summary>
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
        static LineRenderer Line(Transform parent, Material m, float width, Color col, bool loopIt)
        {
            var lr = new GameObject("Line").AddComponent<LineRenderer>(); lr.transform.SetParent(parent, false);
            lr.useWorldSpace = false; lr.loop = loopIt; lr.widthMultiplier = width; lr.sharedMaterial = m; lr.startColor = lr.endColor = col;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.numCapVertices = 2;
            return lr;
        }
        /// <summary>A glowing dotted line (for "our path to Mars"): use with LineTextureMode.Tile.</summary>
        static Material DashMat()
        {
            var tx = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 8; x++) tx.SetPixel(x, 0, new Color(1, 1, 1, x < 4 ? 1 : 0));
            tx.Apply();
            var m = new Material(FX.Add) { mainTexture = tx }; m.mainTextureScale = new Vector2(0.25f, 1); // one dot every 4 line-widths
            return m;
        }
        static TextMeshPro Label(Transform parent, string text, float size, Color col)
        {
            var t = MarsWorld.World3DText(parent, Vector3.zero, text, size, col);
            t.fontStyle = FontStyles.Bold; t.outlineWidth = 0.2f; t.outlineColor = new Color32(0, 0, 0, 200);
            return t;
        }
        static Vector3 Orbit(Vector3 center, float r, float deg) => center + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0, Mathf.Sin(deg * Mathf.Deg2Rad)) * r;
        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        /// <summary>NOVA explains what happens right now (the film goes slowly while she talks).</summary>
        static void Say(NovaMood.Kind mood, string text) => NovaTalk.FilmSay(mood, text);
        static bool Talking => NovaTalk.Reading;

        // ================================================================== 1. the solar system, the launch window
        static IEnumerator SolarSystem(SpaceSet s, Vector3 c)
        {
            var cam = s.Cam; var ct = cam.transform;
            Vector3 S = c + new Vector3(0, 0, 30000);
            var root = new GameObject("SolarSystem").transform; root.SetParent(tmp, false); root.position = S;
            Ball("Sun", root, 7f, PMat(null, new Color(1f, 0.85f, 0.5f), Color.black, 0, 2.5f));
            Glow(root, S, 70, new Color(1f, 0.78f, 0.4f, 0.9f)); Glow(root, S, 190, new Color(1f, 0.55f, 0.2f, 0.3f));
            var orbitMat = R.Unlit(new Color(0.22f, 0.27f, 0.36f));
            // name, radius, orbit, degrees per second, start angle, material
            // Earth and Mars are timed so that at T they stand in the real launch-window spot (Mars 44 degrees ahead)
            const float T = 5.5f, wE = 40f, wM = 21.3f;
            var def = new (string n, float r, float orbit, float w, float a0, Material m)[]
            {
                ("Mercury", 1.4f, 24, 95, 40, PMat(null, new Color(0.62f, 0.58f, 0.55f), Color.black, 0)),
                ("Venus", 2.3f, 38, 62, 205, PMat(null, new Color(0.95f, 0.82f, 0.55f), new Color(1f, 0.9f, 0.6f), 0.5f)),
                ("Earth", 2.6f, 56, wE, 250 - wE * T, PMat(R.Tex(R.Tex("Earth_HD") ? "Earth_HD" : "Earth__A_"), Color.white, new Color(0.4f, 0.65f, 1f), 1f)),
                ("Mars", 2.0f, 85, wM, 294 - wM * T, PMat(R.Tex("Mars"), Color.white, new Color(1f, 0.55f, 0.35f), 0.8f)),
                ("Jupiter", 7f, 135, 6, 120, PMat(Bands(new Color(0.85f, 0.7f, 0.5f), new Color(0.6f, 0.4f, 0.28f), 3), Color.white, new Color(0.9f, 0.8f, 0.6f), 0.3f)),
                ("Saturn", 5.8f, 182, 3, 300, PMat(Bands(new Color(0.92f, 0.85f, 0.62f), new Color(0.75f, 0.65f, 0.45f), 9), Color.white, new Color(0.9f, 0.85f, 0.6f), 0.3f)),
            };
            int n = def.Length; var planets = new Transform[n]; var mats = new Material[n]; float[] ang = new float[n];
            for (int i = 0; i < n; i++)
            {
                planets[i] = Ball(def[i].n, root, def[i].r, def[i].m); mats[i] = def[i].m; ang[i] = def[i].a0;
                bool hi = i == 2 || i == 3;
                var ring = Line(root, hi ? R.Unlit(i == 2 ? new Color(0.3f, 0.65f, 1f) : new Color(1f, 0.5f, 0.28f)) : orbitMat, hi ? 0.55f : 0.3f, Color.white, true);
                ring.positionCount = 128;
                for (int k = 0; k < 128; k++) ring.SetPosition(k, Orbit(Vector3.zero, def[i].orbit, k * 360f / 128));
            }
            planets[2].localRotation = Quaternion.Euler(0, 0, 23);
            // Saturn's rings
            {
                var v = new List<Vector3>(); var tr = new List<int>(); int seg = 64;
                for (int k = 0; k <= seg; k++) { float a = k * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * 0.62f); v.Add(d); }
                for (int k = 0; k < seg; k++) { int a = k * 2; tr.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
                var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals();
                var rg = ProcMesh.MeshObj("Rings", m, R.Unlit(new Color(0.78f, 0.7f, 0.52f)), planets[5]).transform;
                rg.localScale = Vector3.one * 1.1f; rg.localRotation = Quaternion.Euler(18, 0, 8); // outer edge = 2.2 x the planet's radius
                rg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var labels = new[] { (2, "EARTH", new Color(0.55f, 0.8f, 1f)), (3, "MARS", new Color(1f, 0.6f, 0.4f)) };
            var lab = new List<(TextMeshPro t, int i)>();
            foreach (var (i, txt, col) in labels) lab.Add((Label(root, txt, 60, col), i));
            var sunLab = Label(root, "THE SUN", 50, new Color(1f, 0.85f, 0.5f));
            // the trip: a dotted path from Earth to where Mars will be
            var path = Line(root, R.Unlit(new Color(1f, 0.9f, 0.55f)), 0.9f, Color.white, false); path.positionCount = 0;
            var dot = Glow(root, S, 0, new Color(1f, 0.95f, 0.8f, 1f));
            var pulse = Glow(root, S, 0, new Color(0.5f, 0.85f, 1f, 0.8f));

            cam.fieldOfView = 50;
            Beat(1, "solar_system", 10.5f);
            Cinema.I.Caption("THE SOLAR SYSTEM  ·  EARTH AND MARS GO AROUND THE SUN", 4.5f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(1.5f));
            Loop("hum", 0.12f, 0.8f, 2f);
            float t = 0, scene = 0, dur = 10.5f; bool window = false;
            float eWin = 250, semi = 0.5f * (56 + 85), ecc = (85 - 56) / (85f + 56f), transfer = 6.36f; // Hohmann half-ellipse, in scene seconds
            var pathPts = new List<Vector3>();
            while (t < dur)
            {
                float dt = Time.deltaTime; t += dt;
                float rate = t < T ? 1f : 2f;
                scene += dt * rate;
                for (int i = 0; i < n; i++)
                {
                    float deg = def[i].a0 + def[i].w * scene;
                    planets[i].localPosition = Orbit(Vector3.zero, def[i].orbit, deg);
                    planets[i].Rotate(0, 40 * dt, 0, Space.Self);
                    mats[i].SetVector("_SunDirW", (S - planets[i].position).normalized);
                }
                if (!window && scene >= T)
                {
                    window = true; Sfx.Play("notify", 0.6f, 0.9f);
                    Cinema.I.Caption("EARTH AND MARS LINE UP EVERY 26 MONTHS  ·  THE LAUNCH WINDOW", 5f);
                }
                if (window)
                {
                    // the spacecraft follows half an ellipse from Earth's orbit out to Mars's orbit
                    float k = Mathf.Clamp01((scene - T) / transfer), nu = k * Mathf.PI;
                    float rr = semi * (1 - ecc * ecc) / (1 + ecc * Mathf.Cos(nu));
                    var p = Orbit(Vector3.zero, rr, eWin + nu * Mathf.Rad2Deg);
                    dot.transform.localPosition = p; SetGlow(dot, 16, new Color(1f, 0.95f, 0.8f, 1f));
                    if (pathPts.Count == 0 || (pathPts[pathPts.Count - 1] - p).sqrMagnitude > 1f) { pathPts.Add(p); path.positionCount = pathPts.Count; path.SetPositions(pathPts.ToArray()); }
                }
                // a ring pulses around Earth at the window
                float pw = window ? Mathf.Repeat(scene - T, 1.2f) / 1.2f : 0;
                pulse.transform.position = planets[2].position;
                SetGlow(pulse, window && scene - T < 3.6f ? 6 + pw * 22 : 0, new Color(0.5f, 0.85f, 1f, 0.8f * (1 - pw)));
                // camera: a slow glide down toward the inner planets
                float kc = Tween.EaseInOut(t / dur);
                ct.position = S + Vector3.Lerp(new Vector3(-20, 250, -235), new Vector3(10, 120, -175), kc);
                ct.rotation = Quaternion.LookRotation(S + new Vector3(0, 0, Mathf.Lerp(20, 5, kc)) - ct.position);
                foreach (var (tx, i) in lab) { tx.transform.position = planets[i].position + ct.up * (def[i].r + 5f); tx.transform.rotation = ct.rotation; }
                sunLab.transform.position = S + ct.up * 14f; sunLab.transform.rotation = ct.rotation;
                sunLab.alpha = 1 - Smooth(3.5f, 5f, t);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.5f);
            root.gameObject.SetActive(false);
        }

        // ================================================================== 2. Earth, launch day: NOVA shows us our home
        /// <summary>A place on the Earth ball (its own local space) from latitude and longitude in degrees
        /// (matches the HiSphere's texture mapping: the map's left edge is 180 degrees west).</summary>
        static Vector3 GeoDir(float lat, float lon)
        {
            float a = lat * Mathf.Deg2Rad, o = lon * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(o), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(o));
        }
        static readonly (string name, float lat, float lon)[] Continents =
        {
            ("AFRICA", 6, 20), ("EUROPE", 51, 18), ("ASIA", 47, 92), ("AUSTRALIA", -25, 134),
            ("NORTH AMERICA", 46, -100), ("SOUTH AMERICA", -14, -60), ("ANTARCTICA", -78, 40),
        };

        static IEnumerator EarthClose(SpaceSet s, Vector3 c)
        {
            var cam = s.Cam; var ct = cam.transform; cam.fieldOfView = 45;
            float ER = 900; Vector3 E = c + new Vector3(-26000, 0, 4000);
            var erot = Quaternion.Euler(0, 0, 14);
            s.Earth.position = E; s.Earth.localScale = Vector3.one * ER * 2; s.Earth.rotation = erot;
            // a REAL-looking Earth: moving clouds, city lights at night, the Sun shining on the sea, an orange sunset line
            var em = s.Earth.GetComponent<Renderer>().sharedMaterial;
            var haloR = s.EarthHalo ? s.EarthHalo.GetComponent<Renderer>() : null; var hm = haloR ? haloR.sharedMaterial : null;
            Vector4 oldSun = em.GetVector("_SunDirW"), oldHaloSun = hm ? hm.GetVector("_SunDirW") : Vector4.zero;
            em.SetFloat("_Clouds", 1); em.SetFloat("_City", 4.5f); em.SetFloat("_Spec", 1); em.SetFloat("_Dusk", 1); em.SetFloat("_CloudSpin", 0.01f);
            Vector3 sunW = erot * GeoDir(-8, 5);    // midday over Africa: night has come to East Asia, its cities light up
            em.SetVector("_SunDirW", sunW); if (hm) hm.SetVector("_SunDirW", sunW);
            var moon = Ball("Moon", tmp, 245, PMat(R.Tex("Mars___Phobos"), new Color(0.82f, 0.8f, 0.78f), Color.black, 0));
            moon.GetComponent<Renderer>().sharedMaterial.SetVector("_SunDirW", sunW);
            moon.position = E + erot * GeoDir(22, -32) * 5200f;

            // the continent names: they pop up on the side of the ball that faces us
            var lg = new GameObject("ContinentNames"); lg.transform.SetParent(tmp, false);
            var lcv = lg.AddComponent<Canvas>(); lcv.renderMode = RenderMode.ScreenSpaceOverlay; lcv.sortingOrder = 990; // under the film's black fades
            var lcs = lg.AddComponent<UnityEngine.UI.CanvasScaler>(); lcs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; lcs.referenceResolution = new Vector2(1920, 1080); lcs.matchWidthOrHeight = 0.5f;
            var names = new List<(RectTransform rt, CanvasGroup g, Vector3 dir, float pop, bool seen)>();
            foreach (var (nm, lat, lon) in Continents)
            {
                var go = new GameObject(nm, typeof(RectTransform)); go.transform.SetParent(lg.transform, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = new Vector2(10, 10);
                var grp = go.AddComponent<CanvasGroup>(); grp.alpha = 0;
                var dot = UIX.Img(rt, "Dot", new Color(1f, 0.85f, 0.4f, 1f), UISprites.Circle); dot.rectTransform.sizeDelta = new Vector2(16, 16);
                var txt = UIX.Text(rt, Loc.T(nm), 34, Color.white, R.Bold, TextAlignmentOptions.Center); txt.characterSpacing = 6;
                float w = txt.preferredWidth + 40;
                var pill = UIX.Img(rt, "Pill", new Color(0.02f, 0.05f, 0.12f, 0.62f), UISprites.Round); pill.rectTransform.sizeDelta = new Vector2(w, 52); pill.rectTransform.anchoredPosition = new Vector2(0, 46);
                pill.transform.SetSiblingIndex(0);
                txt.rectTransform.sizeDelta = new Vector2(w, 52); txt.rectTransform.anchoredPosition = new Vector2(0, 46);
                names.Add((rt, grp, GeoDir(lat, lon), 0, false));
            }

            // NOVA explains, with feelings (the film keeps playing: the camera goes slowly around the Earth while she talks)
            float t = 0, endT = 0; bool novaOn = false, novaStarted = false;
            float lat0 = 18, lon0 = -8, dist = ER * 7.5f, camLat = lat0, camLon = lon0;
            Beat(2, "earth", 40f);
            Cinema.I.Counter("LAUNCH DAY  ·  " + D(launchDate));
            Cinema.I.Caption("EARTH  ·  OUR HOME", 3.2f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.8f));
            Loop("hum", 0.1f, 0.9f, 1.5f);
            while (true)
            {
                float dt = Time.deltaTime; t += dt;
                if (!novaStarted && t > 3.4f)
                {
                    novaStarted = novaOn = true;
                    Cinema.I.StartCoroutine(NovaTalk.Film(cam, "EARTH  ·  OUR HOME",
                        (NovaMood.Kind.Happy, "Hi, I'm NOVA! Look down there: that blue ball is EARTH, our HOME! Everyone we love lives there."),
                        (NovaMood.Kind.Wow, "Wow, see the big pieces of land? They are called CONTINENTS: AFRICA, EUROPE, ASIA, AUSTRALIA... seven of them!"),
                        (NovaMood.Kind.Happy, "The blue is OCEAN: it covers most of our planet. The white swirls are CLOUDS. And at night the cities shine like little stars!"),
                        (NovaMood.Kind.Sad, "Today we leave home for a long, long trip. Mars is very far away... I will miss Earth a little bit."),
                        (NovaMood.Kind.Brave, "But we are a BRAVE team! We will fix our rocket, grow food on Mars... and then we WILL come back HOME. Promise!")));
                }
                if (novaStarted && novaOn && !NovaTalk.Open) { novaOn = false; endT = t; }
                if (novaStarted && !novaOn && t > endT + 1.6f) break;
                if (t > 75f) break; // never stuck
                // where the camera wants to be, page by page (latitude, longitude, distance)
                int pg = NovaTalk.Open ? NovaTalk.Page : (novaStarted ? 5 : -1);
                float wl, wo, wd;
                switch (pg)
                {
                    case -1: wl = 18; wo = -8; wd = ER * 3.7f; break;         // Africa and Europe in the morning light
                    case 0: wl = 16; wo = 4; wd = ER * 4.1f; break;
                    case 1: wl = 12; wo = 72; wd = ER * 4.1f; break;          // sweep east: Africa, Europe, Asia
                    case 2: wl = 8; wo = 92; wd = ER * 4.0f; break;           // the Indian Ocean and clouds, the first city lights
                    case 3: wl = 28; wo = 128; wd = ER * 4.1f; break;         // the night side: East Asia's city lights
                    default: wl = 20; wo = 25; wd = ER * 4.6f; break;         // back to the sunny side: brave and bright
                }
                float a = 1 - Mathf.Exp(-dt * (pg < 0 ? 0.9f : 0.45f));
                camLat = Mathf.Lerp(camLat, wl, a); camLon = Mathf.Lerp(camLon, wo, a); dist = Mathf.Lerp(dist, wd, 1 - Mathf.Exp(-dt * 0.9f));
                camLon += dt * 1.2f; // always a little moving
                var dirW = erot * GeoDir(camLat, camLon);
                var p = E + dirW * dist; ct.position = p;
                var fw = (E - p).normalized; var rt0 = Vector3.Cross(Vector3.up, fw).normalized; var up0 = Vector3.Cross(fw, rt0);
                // the ball sits a bit left and up, so NOVA and her words have room on the right and at the bottom
                float side = novaOn ? 0.42f : 0.1f, lift = novaOn ? 0.12f : 0.02f;
                var look = E + rt0 * ER * side - up0 * ER * lift;
                ct.rotation = Quaternion.Slerp(ct.rotation, Quaternion.LookRotation(look - p, up0), t < 0.1f ? 1 : 1 - Mathf.Exp(-dt * 2.5f));
                moon.gameObject.SetActive(pg < 2); // later the Moon would only look like a dark Mars
                // the names
                bool showNames = novaStarted && pg >= 1 && pg <= 2;
                for (int i = 0; i < names.Count; i++)
                {
                    var nmi = names[i];
                    var wpos = E + (erot * nmi.dir) * ER;
                    float face = Vector3.Dot(erot * nmi.dir, (p - wpos).normalized);
                    var sp = cam.WorldToScreenPoint(wpos);
                    bool on = showNames && face > 0.3f && sp.z > 0;
                    nmi.g.alpha = Mathf.MoveTowards(nmi.g.alpha, on ? 1 : 0, dt * 2.5f);
                    if (on && !nmi.seen) { nmi.seen = true; nmi.pop = 0; Sfx.Play("beep", 0.2f, 1.6f + i * 0.08f); }
                    nmi.pop = Mathf.Min(1, nmi.pop + dt * 2.2f);
                    float sc = nmi.seen ? Tween.Back(nmi.pop) : 0;
                    nmi.rt.localScale = Vector3.one * Mathf.Max(0.01f, sc);
                    nmi.rt.anchoredPosition = new Vector2(sp.x, sp.y) / lcv.scaleFactor;
                    names[i] = nmi;
                }
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
            Object.Destroy(lg); moon.gameObject.SetActive(false);
            em.SetVector("_SunDirW", oldSun); if (hm) hm.SetVector("_SunDirW", oldHaloSun);
        }

        // ================================================================== 3. launch: boosters, escape tower, core stage
        static IEnumerator Launch(SpaceSet s, Vector3 c)
        {
            var ct = s.Cam.transform; s.Cam.fieldOfView = 52;
            const float ER = 2600;
            Vector3 up = Vector3.up, f = Vector3.back, camSide = Vector3.right;
            Vector3 P0 = c + new Vector3(0, 0, -30000);
            s.Earth.position = P0 - up * (ER + 180); s.Earth.localScale = Vector3.one * ER * 2; s.Earth.localRotation = Quaternion.Euler(-75, 20, 0);
            rocket = D_Rocket.Build(tmp); ship = rocket.Capsule;
            Beat(3, "launch", 12.5f);
            Loop("rocket", 0.95f, 0.8f, 0.4f);
            Sfx.Play("thud", 0.9f, 0.5f);
            Cinema.I.Caption("LIFTOFF!  ·  DESTINATION: MARS", 3f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.6f));
            // from here to the landing NOVA tells what happens and WHY, step by step
            NovaTalk.FilmBegin(s.Cam);
            Say(NovaMood.Kind.Wow, "LIFTOFF! The engines push fire DOWN... and that pushes our rocket UP!");
            float t = 0, dur = 14f; int step = 0;
            while ((t < dur || step < 3 || Talking) && t < dur + 12f)
            {
                t += Time.deltaTime; float uu = t / dur, u = Mathf.Min(1f, uu);
                float h = 300 * (2 * u - u * u), d = 650 * uu * uu, hv = 600 * (1 - u), dv = 1300 * u;
                var dir = (up * hv + f * dv).normalized;
                var pos = P0 + up * h + f * d;
                rocket.transform.position = pos; rocket.transform.rotation = Quaternion.LookRotation(camSide, dir);
                if (step == 0 && t > 3.5f && !Talking)
                {
                    step++; rocket.DropBoosters(); Sfx.Play("thud", 0.8f, 0.8f); Cinema.I.Caption("BOOSTERS AWAY", 2f);
                    Say(NovaMood.Kind.Talk, "The two side BOOSTERS are empty now. We drop them, so our rocket is lighter and goes faster!");
                }
                if (step == 1 && t > 6.5f && !Talking)
                {
                    step++; rocket.DropTower(); Sfx.Play("whoosh", 0.6f, 1.3f); Cinema.I.Caption("ESCAPE TOWER AWAY", 2f);
                    Say(NovaMood.Kind.Talk, "The little tower on top is the ESCAPE TOWER: it could pull us to safety if something went wrong. All is fine, so bye-bye!");
                }
                if (step == 2 && t > 9.5f && !Talking)
                {
                    step++; rocket.DropCore(); Sfx.Play("thud", 0.9f, 0.7f);
                    Cinema.I.Caption("CORE STAGE AWAY  ·  UPPER STAGE ENGINE ON", 2.8f);
                    Say(NovaMood.Kind.Brave, "The big CORE STAGE is empty too. Now the small UPPER STAGE engine pushes us the rest of the way to space!");
                    if (loop) { loop.pitch = 1.15f; AudioManager.I.FadeSource(loop, 0.3f, 0.6f); }
                }
                if (loop && step < 3) { loop.volume = Mathf.Lerp(0.95f, 0.5f, u); loop.pitch = Mathf.Lerp(0.8f, 0.68f, u); }
                // the camera CIRCLES the rocket as it climbs (almost one full turn): the curve of the Earth turns below it
                float pull = Mathf.Lerp(58, 92, Smooth(0, 9, t));
                var focus = pos + dir * Mathf.Lerp(20, 33, Smooth(6.5f, 10f, t));
                float spinA = (25f + uu * 330f) * Mathf.Deg2Rad;
                var ring = camSide * Mathf.Cos(spinA) + Vector3.Cross(dir, camSide).normalized * Mathf.Sin(spinA);
                var cp = focus + ring * pull - dir * Mathf.Lerp(10, 26, u) + up * (pull * 0.42f) + Random.insideUnitSphere * Mathf.Max(0, 1.2f - t * 0.25f);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(focus - up * 22f - cp, up);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.45f);
        }

        // ================================================================== 4. one lap around Earth, then the burn to Mars
        static IEnumerator ParkingOrbit(SpaceSet s, Vector3 c)
        {
            var ct = s.Cam.transform; s.Cam.fieldOfView = 50;
            const float ER = 700; Vector3 E = c + new Vector3(0, 0, -30000);
            s.Earth.position = E; s.Earth.localScale = Vector3.one * ER * 2; s.Earth.localRotation = Quaternion.Euler(0, 0, 23);
            Cinema.I.Counter(null);
            Vector3 camDir = (Sun + Vector3.up * 0.45f + Vector3.Cross(Vector3.up, Sun) * 0.35f).normalized;
            // the orbit is seen FACE-ON: a clean circle around Earth on the screen (no tilted, crooked path)
            var fwdC = -camDir; var rightC = Vector3.Cross(Vector3.up, fwdC).normalized; var upC = Vector3.Cross(fwdC, rightC).normalized;
            Vector3 u0 = rightC, v0 = upC; float R0 = ER * 1.25f;
            // MARS on the right of the picture, with a dotted path: the burn sends us straight along it
            float marsAng = 30f * Mathf.Deg2Rad; // up and to the right: above NOVA, never behind her
            Vector3 toMarsDir = (rightC * Mathf.Cos(marsAng) + upC * Mathf.Sin(marsAng)).normalized;
            float burnA = marsAng - Mathf.PI / 2; // the point of the orbit where we fly exactly toward Mars
            Vector3 burnPt = E + (Mathf.Cos(burnA) * u0 + Mathf.Sin(burnA) * v0) * R0;
            Vector3 marsPt = burnPt + toMarsDir * ER * 2.6f;
            var marsDot = Ball("MarsDot", tmp, ER * 0.16f, PMat(R.Tex("Mars"), Color.white, new Color(1f, 0.55f, 0.35f), 0.8f)); marsDot.position = marsPt;
            var marsName = Label(tmp, "MARS", 70, new Color(1f, 0.6f, 0.4f)); marsName.transform.position = marsPt + upC * ER * 0.3f; marsName.transform.rotation = Quaternion.LookRotation(fwdC, upC);
            var path = Line(tmp, FX.Add, 9f, new Color(1f, 0.65f, 0.35f, 0f), false); path.useWorldSpace = true; path.positionCount = 2;
            path.SetPosition(0, burnPt); path.SetPosition(1, marsPt - toMarsDir * ER * 0.2f);
            path.textureMode = LineTextureMode.Tile; path.sharedMaterial = DashMat();
            // OUR ROCKET, small and real: the upper stage with our lander on top (the big stages are gone)
            rocket.gameObject.SetActive(true);
            foreach (var st in new[] { rocket.Core, rocket.BoosterL, rocket.BoosterR, rocket.Tower }) if (st) st.gameObject.SetActive(false);
            const float RS = 18f; // bigger than real, so we can see it is a rocket from far away
            var craft = rocket.transform; craft.localScale = Vector3.one * RS;
            var um = rocket.UpperF.main; um.scalingMode = ParticleSystemScalingMode.Hierarchy;
            rocket.UpperF.Stop(); if (rocket.Glow) rocket.Glow.enabled = false;
            var nozzle = new GameObject("Nozzle").transform; nozzle.SetParent(craft, false); nozzle.localPosition = new Vector3(0, 20.5f, 0);
            var spark = Glow(nozzle, nozzle.position, 0, new Color(1f, 0.8f, 0.5f, 1f)); spark.transform.localPosition = Vector3.zero;
            var trail = nozzle.gameObject.AddComponent<TrailRenderer>(); trail.time = 4f; trail.minVertexDistance = 4f; trail.sharedMaterial = FX.Add;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0.1f); trail.widthMultiplier = 5f;
            trail.colorGradient = Gradient2(new Color(0.55f, 0.85f, 1f, 0.55f), new Color(0.3f, 0.6f, 1f, 0f));
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Beat(4, "parking_orbit", 12f);
            Loop("hum", 0.15f, 1f);
            float t = 0, lap = 8f, dur = 11f; bool burn = false; Vector3 p = Vector3.zero, tang = Vector3.zero, burnAt = Vector3.zero;
            float a0 = burnA - Mathf.PI * 2 * 0.85f, aNow = a0; // start most of a lap before the burn point
            craft.position = E + (Mathf.Cos(a0) * u0 + Mathf.Sin(a0) * v0) * R0; trail.Clear();
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.5f));
            Cinema.I.Caption("PARKING ORBIT  ·  ONE LAP AROUND EARTH", 4f);
            Say(NovaMood.Kind.Happy, "See that little rocket going around Earth? That is US! We fly once around our home and wait for the perfect moment to start.");
            float burnT = 0;
            while ((!burn || t - burnT < 3f || Talking) && t < 40f)
            {
                t += Time.deltaTime;
                float marsA = Mathf.Clamp01((t - 1.5f) / 1.5f); // Mars and its dotted path fade in
                path.startColor = path.endColor = new Color(1f, 0.65f, 0.35f, 0.75f * marsA);
                path.sharedMaterial.mainTextureOffset = new Vector2(-t * 1.5f, 0); // the dots flow toward Mars
                bool atBurnPoint = Mathf.Repeat(aNow - burnA + 0.05f, Mathf.PI * 2) < 0.12f;
                if (!burn && !(t > lap * 0.8f && !Talking && atBurnPoint))
                {
                    aNow += Time.deltaTime / lap * Mathf.PI * 2; // a real orbit: always the same speed (counter-clockwise on the screen)
                    p = E + (Mathf.Cos(aNow) * u0 + Mathf.Sin(aNow) * v0) * R0; tang = (-Mathf.Sin(aNow) * u0 + Mathf.Cos(aNow) * v0);
                }
                else
                {
                    if (!burn)
                    {
                        burn = true; burnAt = p; burnT = t; Sfx.Play("thud", 0.8f, 0.6f); tang = toMarsDir;
                        rocket.UpperF.Play(); Cinema.I.Caption("ENGINE BURN  ·  NEXT STOP: MARS", 3f);
                        Say(NovaMood.Kind.Brave, "NOW! The engine fires: a big PUSH! It throws us out of our circle around Earth... toward MARS!");
                        trail.colorGradient = Gradient2(new Color(1f, 0.75f, 0.35f, 0.9f), new Color(1f, 0.4f, 0.1f, 0f)); trail.widthMultiplier = 9f;
                    }
                    float e = t - burnT; p = burnAt + toMarsDir * Mathf.Min(ER * 2.2f, 60 * e + 110 * e * e); // straight along the dotted path, toward MARS
                    SetGlow(spark, (9 + 6 * Mathf.Clamp01(e * 3)) * (0.85f + 0.15f * Mathf.Sin(t * 40)), new Color(1f, 0.8f, 0.5f, 1f));
                }
                craft.position = p; craft.rotation = Quaternion.LookRotation(camDir, tang); // side view; the nose points exactly where it goes
                var cp = E + camDir * ER * 4.1f; ct.position = cp;
                var frame0 = E + rightC * ER * 0.9f - upC * ER * 0.4f; // Earth a bit high: the bottom of the picture is NOVA's box
                var look = burn ? Vector3.Lerp(frame0, (p + marsPt) * 0.5f - upC * ER * 0.25f, Smooth(0, 2.5f, t - burnT)) : frame0; // Earth AND Mars both in the picture
                ct.rotation = Quaternion.LookRotation(look - cp, upC);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.35f);
            Object.Destroy(nozzle.gameObject); Object.Destroy(marsDot.gameObject); Object.Destroy(marsName.gameObject); Object.Destroy(path.gameObject);
            rocket.UpperF.Stop(); um.scalingMode = ParticleSystemScalingMode.Local; craft.localScale = Vector3.one;

            // close up: the upper stage fires, then lets go of our lander
            rocket.gameObject.SetActive(true);
            foreach (var st in new[] { rocket.Core, rocket.BoosterL, rocket.BoosterR, rocket.Tower }) if (st) st.gameObject.SetActive(false);
            rocket.UpperF.Play(); if (rocket.Glow) { rocket.Glow.enabled = true; rocket.Glow.intensity = 5; }
            var fwd = Vector3.Cross(Vector3.up, Sun).normalized; var radial = Vector3.up;
            Vector3 Q = E + radial * (ER + 45);
            Beat(5, "burn_closeup", 5f);
            Loop("rocket", 0.35f, 1.2f, 0.3f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.35f));
            t = 0; dur = 4.5f; bool sep = false; float sepT = 99f;
            var camSideB = Vector3.Cross(fwd, radial).normalized;
            while ((t < dur || Talking) && t < 25f)
            {
                t += Time.deltaTime;
                rocket.transform.position = Q + fwd * (40 * t);
                rocket.transform.rotation = Quaternion.LookRotation(-camSideB, fwd); // nose straight ahead, flat in the picture
                if (!sep && t > 2.0f && !Talking)
                {
                    sep = true; sepT = t; rocket.DropUpper(); Sfx.Play("click", 0.9f, 0.6f); Sfx.Play("thud", 0.5f, 1.4f); Cinema.I.Caption("UPPER STAGE AWAY  ·  SOLAR WINGS OPEN: THE SUN POWERS OUR TRIP", 2.6f); Loop("hum", 0.15f);
                    Say(NovaMood.Kind.Happy, "The UPPER STAGE is empty, so it lets go. Now our ship opens its SOLAR WINGS: sunlight gives us electricity!");
                }
                if (sep) ship.SetPanels(Smooth(sepT + 0.3f, sepT + 1.5f, t));
                // the camera flies beside us, straight from the side: the rocket goes straight across the picture
                var focus = rocket.transform.TransformPoint(0, 32.5f, 0);
                var cp = focus + camSideB * 34f + radial * 3f;
                ct.position = cp; ct.rotation = Quaternion.LookRotation(focus - radial * 3f - cp, radial);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
        }

        static Gradient Gradient2(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(b.a, 1) });
            return g;
        }

        // ================================================================== 5. seven months of cruise
        static IEnumerator Cruise(SpaceSet s, Vector3 c)
        {
            var cam = s.Cam; var ct = cam.transform; cam.fieldOfView = 50;
            s.ResetEarth();
            ship.transform.SetParent(tmp, true); ship.transform.localScale = Vector3.one;
            ship.SetPanels(1); // the solar wings stay open for the whole trip (they fold away again before the entry)
            rocket.gameObject.SetActive(false);
            Vector3 dirM = new Vector3(0.75f, 0.25f, -0.6f).normalized;  // where we come from, seen from Mars
            Vector3 T = -dirM;
            var sideV = Vector3.ProjectOnPlane(Sun, T).normalized; var upV = Vector3.Cross(T, sideV).normalized;
            Beat(6, "cruise", 8.5f);
            Cinema.I.Caption("CRUISE TO MARS  ·  7 MONTHS ON SOLAR POWER", 4.5f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.6f));
            Say(NovaMood.Kind.Wow, "MARS is SO far away: about 480 MILLION km along our path! Even flying 100,000 km every hour, the trip takes 7 MONTHS.");
            Say(NovaMood.Kind.Talk, "See the glowing dotted line? That is our PATH. We fly straight along it, to the place where Mars WILL be when we arrive!");
            // our PATH TO MARS: a glowing dotted line from the ship's nose to Mars; the dots stream toward Mars (we are moving!)
            var path = Line(tmp, FX.Add, 0.45f, new Color(1f, 0.7f, 0.4f, 0.8f), false); path.useWorldSpace = true; path.positionCount = 2;
            path.textureMode = LineTextureMode.Tile; path.sharedMaterial = DashMat();
            float t = 0, dur = 9f;
            while ((t < dur || Talking) && t < 40f)
            {
                t += Time.deltaTime;
                float k = Tween.EaseInOut(Mathf.Min(1f, t / dur));
                float dist = 26000f * Mathf.Pow(4200f / 26000f, k);
                var p = c + dirM * dist;
                ship.transform.position = p;
                ship.transform.rotation = Quaternion.LookRotation(sideV, T); // the nose points STRAIGHT at Mars, no tilt
                path.SetPosition(0, p + T * 3.2f); path.SetPosition(1, c + dirM * 1100f);
                path.sharedMaterial.mainTextureOffset = new Vector2(-t * 6f, 0);
                int day = Mathf.Clamp(Mathf.RoundToInt(k * 210), 1, 210);
                int left = Mathf.RoundToInt(480f * (1f - k));
                Cinema.I.Counter(string.Format(CultureInfo.InvariantCulture, "DAY {0}  ·  {1}  ·  MARS: {2} MILLION KM TO GO", day, D(launchDate.AddDays(day)), left));
                // seen from the side and a little behind: the ship on the left, flying right, toward Mars on the right
                var cp = p + sideV * 14f - T * 9f + upV * 2f;
                ct.position = cp;
                ct.rotation = Quaternion.LookRotation(((p - cp).normalized + T).normalized, upV);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
            Object.Destroy(path.gameObject);
        }

        // ================================================================== 6. one lap around Mars, the landing site lights up
        static IEnumerator MarsOrbit(SpaceSet s, Vector3 c)
        {
            var cam = s.Cam; var ct = cam.transform; cam.fieldOfView = 50;
            Cinema.I.Counter(null);
            const float MR = SpaceSet.MarsR;
            Vector3 w = (Sun + Vector3.up * 0.3f).normalized;                 // the wide view at the end: the sunny side
            var wSide = Vector3.Cross(Vector3.up, w).normalized;
            Vector3 mDir = (w + Vector3.up * 0.22f + wSide * 0.12f).normalized;  // the landing site
            Vector3 nrm = Vector3.Cross(mDir, Vector3.up).normalized; if (Vector3.Dot(nrm, w) < 0) nrm = -nrm;
            Vector3 u0 = mDir, v0 = Vector3.Cross(nrm, u0).normalized;
            var mLocal = s.Mars.InverseTransformDirection(mDir);
            float R0 = MR + 230;
            // the landing-site marker: a beam of light, a glow and a name
            var mk = new GameObject("LandingSite").transform; mk.SetParent(tmp, false);
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beam", mk, Vector3.up * 150, new Vector3(16, 150, 16), R.Emissive(Color.black, new Color(0.3f, 0.95f, 1f) * 3f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var glow = Glow(mk, mk.position, 160, new Color(0.4f, 0.95f, 1f, 0.9f));
            var name = Label(tmp, "LANDING SITE", 200, new Color(0.5f, 0.95f, 1f)); name.transform.localScale = Vector3.one * 7f;
            mk.gameObject.SetActive(false); name.gameObject.SetActive(false);
            var shipGlint = Glow(ship.transform, ship.transform.position, 14, new Color(1f, 1f, 0.9f, 0f));
            var trail = ship.gameObject.AddComponent<TrailRenderer>(); trail.time = 9f; trail.minVertexDistance = 6f; trail.sharedMaterial = FX.Add; trail.widthMultiplier = 5f;
            trail.colorGradient = Gradient2(new Color(1f, 0.95f, 0.8f, 0.9f), new Color(1f, 0.8f, 0.6f, 0f)); trail.emitting = false;
            Beat(7, "mars_orbit", 8f);
            Cinema.I.Caption("MARS ORBIT  ·  THE SOLAR WINGS FOLD AWAY FOR THE HOT ENTRY", 4f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.6f));
            Say(NovaMood.Kind.Happy, "We made it to MARS! First we fly around it and fold our solar wings away: in the hot air they would burn.");
            float t = 0, dur = 8f; bool shown = false;
            const float th0 = -Mathf.PI * 2 - 0.55f, th1 = -0.3f;
            Vector3 P(float th) => c + (Mathf.Cos(th) * u0 + Mathf.Sin(th) * v0) * R0;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime;
                float th = Mathf.Lerp(th0, th1, t / dur);
                var p = P(th); var tang = (P(th + 0.001f) - p).normalized; var radial = (p - c).normalized;
                ship.transform.position = p;
                ship.transform.rotation = Quaternion.LookRotation(tang, radial);
                ship.SetPanels(1f - Smooth(0.8f, 3.0f, t)); // the wings go INSIDE: they would burn off in the entry
                if (t > 0.3f) trail.emitting = true;
                var md = s.Mars.TransformDirection(mLocal).normalized;
                mk.position = c + md * MR; mk.rotation = Quaternion.FromToRotation(Vector3.up, md);
                // chase the lander, then pull far back to see the whole planet and the landing site
                float pb = Smooth(4.0f, 6.4f, t);
                var chase = p - tang * 16f + radial * 9f;
                var wide = c + w * (MR * 3.1f);
                var cp = c + Vector3.Slerp((chase - c).normalized, w, pb) * Mathf.Exp(Mathf.Lerp(Mathf.Log((chase - c).magnitude), Mathf.Log(MR * 3.1f), pb));
                ct.position = cp;
                var look = Vector3.Lerp(p + tang * 20f - radial * 14f, Vector3.Lerp(c, mk.position, 0.55f), pb);
                ct.rotation = Quaternion.LookRotation(look - cp, Vector3.Lerp(radial, Vector3.up, pb));
                SetGlow(shipGlint, Mathf.Lerp(0, 40, pb), new Color(1f, 1f, 0.9f, pb));
                if (!shown && t > 4.6f)
                {
                    shown = true; mk.gameObject.SetActive(true); name.gameObject.SetActive(true); glow.Clear(); glow.Play(); Sfx.Play("notify", 0.6f, 1.1f);
                    Cinema.I.Caption("OUR LANDING SITE  ·  NEXT TO THE BASE, NEAR THE HAPPY FACE CRATER", 4f);
                    Say(NovaMood.Kind.Wow, "See the blue light? That is our LANDING SITE, right next to our base, near the HAPPY FACE crater!");
                }
                if (shown)
                {
                    float pl = 0.75f + 0.25f * Mathf.Sin(t * 6f);
                    SetGlow(glow, 220 * pl, new Color(0.4f, 0.95f, 1f, 0.9f));
                    name.transform.position = mk.position + ct.up * 330f; name.transform.rotation = ct.rotation;
                }
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
            Object.Destroy(trail); if (shipGlint) Object.Destroy(shipGlint.gameObject);
            mk.gameObject.SetActive(false); name.gameObject.SetActive(false);
            entrySite = mDir;
        }
        static Vector3 entrySite;

        // ================================================================== 7. entry: the heat shield glows, three parts tear off
        static IEnumerator Entry(SpaceSet s, Vector3 c)
        {
            var cam = s.Cam; var ct = cam.transform; cam.fieldOfView = 55;
            const float MR = SpaceSet.MarsR;
            Vector3 site = entrySite.sqrMagnitude > 0.5f ? entrySite : Vector3.up;
            var along = Vector3.Cross(Vector3.Cross(site, Vector3.up).normalized, site).normalized;
            Vector3 A = c + (site - along * 0.22f).normalized * (MR + 170), B = c + (site - along * 0.06f).normalized * (MR + 45);
            var vdir = (B - A).normalized;
            ship.Flight();
            var plasmaHolder = new GameObject("PlasmaHolder").transform; plasmaHolder.SetParent(ship.transform, false);
            var plasma = FX.Plasma(plasmaHolder, 1.0f); var sheath = FX.Plasma(plasmaHolder, 1.9f);
            plasma.transform.localPosition = sheath.transform.localPosition = Vector3.zero;
            var heat = new GameObject("HeatLight").AddComponent<Light>(); heat.transform.SetParent(ship.transform, false);
            heat.type = LightType.Point; heat.range = 40; heat.intensity = 0; heat.color = new Color(1f, 0.5f, 0.2f); heat.transform.localPosition = new Vector3(0, -1.5f, 0);
            Beat(8, "entry", 7f);
            Cinema.I.Caption("ENTERING THE MARS AIR  ·  THE AIR AROUND US GLOWS RED-HOT", 3f);
            Loop("wind", 0.8f, 1.6f, 1.2f);
            Sfx.Play("whoosh", 0.9f, 0.6f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.4f));
            Say(NovaMood.Kind.Brave, "Hold on! We dive into the Mars air, super fast. The air rubs on us and gets RED-HOT, but our HEAT SHIELD keeps us safe.");
            float t = 0, dur = 7f, tornT = 99f; bool torn = false;
            var rnd = new System.Random(7);
            var vel = new Vector3[3]; var spin = new Vector3[3]; var p0 = new Vector3[3];
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime; float k = Mathf.Min(1f, t / dur);
                var p = Vector3.Lerp(A, B, k);
                ship.transform.position = p;
                var radial = (p - c).normalized;
                ship.transform.rotation = Quaternion.LookRotation(radial, -vdir) * Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4f, t * 30f, Mathf.Sin(t * 1.7f) * 4f);
                plasmaHolder.rotation = Quaternion.LookRotation(vdir);
                float g = Smooth(0, 2.2f, t);
                ship.SetGlow(g * (0.85f + 0.15f * Mathf.Sin(t * 23f)));
                heat.intensity = 6f * g;
                if (!torn && t > 2.7f && !Talking)
                {
                    torn = true; tornT = t;
                    Sfx.Play("explosion", 0.55f, 1.4f); Sfx.Play("alarm", 0.6f, 1f); Sfx.Play("thud", 0.9f, 0.8f);
                    Say(NovaMood.Kind.Sad, "Oh no! Three parts broke off: the ENGINE, the FUEL PUMP and the FLIGHT COMPUTER! We will have to find them on Mars...");
                    for (int i = 0; i < ship.Parts.Count && i < 3; i++)
                    {
                        var part = ship.Parts[i]; if (!part) continue;
                        part.gameObject.SetActive(true); // it bursts out of the hull
                        p0[i] = part.localPosition;
                        var outw = new Vector3(p0[i].x, 0, p0[i].z).normalized;
                        vel[i] = outw * (1.5f + i * 0.6f) + Vector3.up * 1.5f;
                        spin[i] = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 720f;
                        FX.Fire(part.position, 0.35f, part); FX.Smoke(part.position, 0.45f, part, 0.18f);
                    }
                }
                if (torn)
                {
                    float e = t - tornT;
                    for (int i = 0; i < ship.Parts.Count && i < 3; i++)
                    {
                        var part = ship.Parts[i]; if (!part) continue;
                        // in the lander's space +Y is behind (the heat shield leads): the parts fall back and away
                        part.localPosition = p0[i] + vel[i] * e + Vector3.up * (5f * e * e);
                        part.localRotation = Quaternion.Euler(spin[i] * e);
                        if (e > 3.5f) part.gameObject.SetActive(false);
                    }
                }
                float shake = 0.15f + k * 0.5f + (torn && t - tornT < 0.9f ? 0.9f : 0);
                var cp = p + Vector3.Cross(vdir, radial).normalized * 13f - vdir * 4f + radial * 2.5f + Random.insideUnitSphere * shake;
                ct.position = cp; ct.rotation = Quaternion.LookRotation(p + vdir * 5f - radial * 1.5f - cp, radial);
                yield return null;
            }
            yield return Cinema.I.WhiteOut(0.35f);
            plasma.Stop(); sheath.Stop();
            ship.gameObject.SetActive(false);
        }

        // ================================================================== 8 + 9. powered descent, retro rockets, touchdown (on the real map)
        static IEnumerator Descent(SpaceSet s)
        {
            var cam = s.Cam; var ct = cam.transform;
            s.Exit(cam); cam.fieldOfView = 50;
            Game.Sky.TimeOfDay = 0.3f; Game.Sky.Apply();
            tmpSurf = new GameObject("D_IntroSurface").transform;
            var L = D_LanderRig.Map;
            if (!L) { yield return Cinema.I.WhiteIn(0.3f); yield break; }
            L.Flight(); L.Ladder.gameObject.SetActive(false);
            mapLabel = GameObject.Find("Label_OUR LANDER"); if (mapLabel) mapLabel.SetActive(false); // no map sign in the film
            Vector3 home = L.HomePos; Quaternion rot = L.HomeRot;
            var toBase = L.OutW; var sideH = Vector3.Cross(Vector3.up, toBase).normalized;
            Loop("wind", 0.55f, 1.1f, 0.5f);

            // ---- 8. powered descent: no parachute. The heat shield drops, the legs fold out, small retro rockets slow us down
            Beat(9, "descent", 8f);
            Cinema.I.StartCoroutine(Cinema.I.WhiteIn(0.6f));
            Transform shield = null; Vector3 shieldVel = Vector3.zero, shieldSpin = new Vector3(40, 10, 25);
            var flames = new List<ParticleSystem>(); Light retro = null;
            Say(NovaMood.Kind.Talk, "The fire is over! Our HEAT SHIELD came off and fell far away, into a canyon. We will need to find it later!");
            float t = 0, dur = 8f, alt = 0; bool legsSaid = false;
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime;
                { float sd = Mathf.Min(1f, t / dur); alt = 520f - 440f * (0.51f * sd + 0.49f * (2 * sd - sd * sd)); } // fast at first, then slower (ends at the speed the last part starts with)
                L.transform.position = home + Vector3.up * alt;
                L.transform.rotation = rot;                                       // straight down, no swinging
                if (false && !shield && t > 1.2f)
                {
                    shield = L.DropShield(); shield.SetParent(tmpSurf, true); float sdNow = t / dur, landerFall = 440f * (0.51f + 0.49f * (2f - 2f * sdNow)) / dur; // the lander's own speed (~74 m/s here)
                    shieldVel = Vector3.down * (landerFall + 30f) + sideH * 2.5f; // the heavy shield falls AWAY, faster than the lander (it used to hang beside it) Sfx.Play("click", 0.8f, 0.6f);
                    Cinema.I.Caption("LEGS OUT", 3f);
                }
                if (retro == null && t > 2.6f && !Talking)
                {
                    foreach (var nz in L.Nozzles)
                    {
                        var f = FX.Flame(L.transform, 0.2f); f.transform.position = nz.position;
                        if (nz.name == "EngineExit") f.transform.rotation = nz.rotation; else f.transform.localRotation = Quaternion.Euler(90, 0, 0); // out of the bell's mouth
                        flames.Add(f); onLander.Add(f.gameObject);
                    }
                    retro = new GameObject("RetroLight").AddComponent<Light>(); retro.transform.SetParent(L.transform, false); retro.transform.localPosition = Vector3.down * 1.5f;
                    retro.type = LightType.Point; retro.range = 22; retro.intensity = 3.5f; retro.color = new Color(1f, 0.6f, 0.3f); onLander.Add(retro.gameObject);
                    Loop("rocket", 0.7f, 1.25f, 0.3f); Sfx.Play("thud", 0.6f, 0.9f);
                    Cinema.I.Caption("RETRO ROCKETS ON  ·  NO PARACHUTE: THE ROCKETS SLOW US DOWN", 3.5f);
                    Say(NovaMood.Kind.Wow, "Mars air is too thin for a parachute to stop us. So little ROCKETS push UP against our fall and slow us down!");
                }
                if (shield && shield.gameObject.activeSelf)
                {
                    shieldVel += Vector3.down * 9f * Time.deltaTime;
                    shield.position += shieldVel * Time.deltaTime;
                    shield.Rotate(shieldSpin * Time.deltaTime, Space.Self);
                    if (shield.position.y < home.y - 5) shield.gameObject.SetActive(false);
                }
                L.SetLegs(Smooth(3.2f, 4.8f, t));
                if (!legsSaid && t > 3.2f && retro != null) { legsSaid = true; Say(NovaMood.Kind.Talk, "LANDING LEGS out! Four legs, like a table, so we stand steady on the rocky ground."); }
                // camera: under the lander looking up at its belly and rockets, then above it looking down at the base
                float kc = Smooth(1.6f, 6.5f, t);
                var lp = L.transform.position;
                var off = Vector3.Lerp(-toBase * 24f + sideH * 14f - Vector3.up * 9f, -toBase * 20f + sideH * 16f + Vector3.up * 15f, kc);
                var cp = lp + off;
                ct.position = cp; ct.rotation = Quaternion.LookRotation(lp + Vector3.up * Mathf.Lerp(2.5f, 1.5f, kc) - cp);
                yield return null;
            }

            // ---- 9. the last metres and touchdown
            Beat(10, "touchdown", 10.5f);
            Cinema.I.Caption("SLOWING DOWN  ·  STRAIGHT DOWN TO THE LANDING SITE", 3f);
            Say(NovaMood.Kind.Talk, "Slower... slower... we come STRAIGHT down, very gently, right to the landing site.");
            ParticleSystem dust = null; bool down = false, inside = false, outAgain = false; float tDown = 0;
            t = 0; dur = 10.5f; const float tLand = 5.6f, alt0 = 80f, tInside = 3.2f, tOut = 6.8f, tWings = 7.2f;
            var camBase = home - toBase * 21f + sideH * 12f;
            camBase = MarsWorld.G(camBase.x, camBase.z, 1.7f);
            while ((t < dur || Talking) && t < 30f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / tLand);
                alt = alt0 * (1 - u) * (1 - u);
                float bounce = 0;
                if (u >= 1)
                {
                    if (!down)
                    {
                        down = true; tDown = t; Sfx.Play("thud", 1f, 0.7f); Sfx.Play("thud", 0.6f, 0.5f);
                        var burst = FX.DustBlast(home, 0.3f, false); burst.transform.SetParent(tmpSurf, true);
                        Cinema.I.Caption("TOUCHDOWN!  ·  A SOFT LANDING ON MARS", 4f);
                        Say(NovaMood.Kind.Happy, "TOUCHDOWN! We landed softly on MARS! Welcome to your new home, commander!");
                        AudioManager.I.FadeSource(loop, 0, 1.2f);
                    }
                    float e = t - tDown; bounce = -0.12f * Mathf.Exp(-5f * e) * Mathf.Sin(14f * e);
                    if (e > 0.3f) foreach (var f in flames) if (f && f.isPlaying) f.Stop();
                    if (retro) retro.intensity = Mathf.Lerp(retro.intensity, 0, Time.deltaTime * 6f);
                    if (dust && e > 0.3f && dust.isEmitting) dust.Stop();
                }
                L.transform.position = home + Vector3.up * (alt + bounce);
                L.transform.rotation = rot;
                if (!dust && alt < 7f) { dust = FX.DustBlast(home, 0.35f, false); dust.transform.SetParent(tmpSurf, true); }
                float shake = down ? Mathf.Max(0, 0.35f - (t - tDown) * 0.4f) : 0.04f;
                // the last seconds from the PILOT SEAT (the team's cockpit model): the base comes up in the big windows
                if (!inside && t > tInside)
                {
                    inside = true; L.ShowCabin(true);
                    if (!L.HasCockpit) L.ShowCabin(false);
                    else { cam.fieldOfView = 64; Cinema.I.Caption("IN THE COCKPIT  ·  THE GROUND COMES UP FAST", 2.4f); }
                }
                // landed: back outside to watch the SOLAR WINGS open on the ground (power from the Sun again)
                if (inside && L.HasCockpit && !outAgain && t > tOut) { outAgain = true; L.ShowCabin(false); }
                if (t > tWings) L.SetPanels(Smooth(tWings, tWings + 2.2f, t));
                if (t > tWings && t - Time.deltaTime <= tWings) { Sfx.Play("whoosh", 0.4f, 0.7f); Cinema.I.Caption("SOLAR WINGS OPEN  ·  POWER FROM THE SUN", 3f); }
                if (inside && L.HasCockpit && !outAgain)
                {
                    float rumble = down ? shake * 0.35f : 0.015f;
                    ct.position = L.EyeW + Random.insideUnitSphere * rumble;
                    ct.rotation = Quaternion.Euler(Mathf.Lerp(16f, 9f, Smooth(tInside, tLand, t)), L.YawOut, Random.Range(-1f, 1f) * rumble * 6f);
                    yield return null; continue;
                }
                var lp = L.transform.position;
                var cp = camBase + Random.insideUnitSphere * shake;
                ct.position = cp;
                ct.rotation = Quaternion.LookRotation(Vector3.Lerp(lp + Vector3.up * 2.4f, home + Vector3.up * 2.2f, Smooth(4, 6, t)) - cp);
                cam.fieldOfView = outAgain ? 46f : Mathf.Lerp(50, 40, Smooth(0, tLand, t));
                yield return null;
            }
            NovaTalk.FilmEnd();
            yield return Cinema.I.ToBlack(1.0f);
            Loop(null, 0);
        }

        // ================================================================== 10. inside the capsule: press E, open the hatch, climb out
        /// <summary>The game starts here: you sit in the landed capsule. Press E and the hatch opens; then you stand on Mars.</summary>
        public static IEnumerator Hatch(PlayerController p)
        {
            var L = D_LanderRig.Map;
            if (!L) { Cinema.I.SetBlack(0); yield break; }
            L.Landed();
            bool quick = Story.QuickStart && !Watch;
            var foot = L.LadderFoot; var outW = L.OutW;
            float yawOut = Mathf.Atan2(outW.x, outW.z) * Mathf.Rad2Deg;
            if (!quick && !Cinema.SkipFilm)
            {
                L.ShowCabin(true);
                if (L.HasCockpit) yield return LeaveCockpit(p, L);
                else yield return OldCabin(p, L, outW);
            }
            // down the ladder: you stand on Mars, the base in front of you
            L.SetDoor(1); L.ShowCabin(false);
            p.Resting = false; p.HeadHeight = 1.62f; p.ExtraRoll = 0;
            p.Teleport(foot + outW * 0.3f, yawOut, 4);
            Sfx.Play("step", 0.7f);
            Beat(13, "on_mars", 4f);
            Cinema.I.SetBlack(1);
            L.CloseAfterExit(p); // the hatch swings shut behind you once you walk away
            yield return Cinema.I.FromBlack(0.9f);
        }

        /// <summary>The team's COCKPIT: you sit in the pilot seat and the big windows show the base. Look around with the
        /// mouse (or the arrow keys); the exit door is behind you. E: you get up, turn round, the door slides open, you walk out.</summary>
        static IEnumerator LeaveCockpit(PlayerController p, D_LanderRig L)
        {
            float eye = L.SeatEye;
            p.Frozen = true; p.Resting = true; p.HeadHeight = eye; p.ExtraRoll = 0;
            float yaw = L.YawOut, pitch = 10f;
            p.Teleport(L.SeatW, yaw, pitch);
            Cinema.I.Eyes(1);
            Sfx.Play("breath", 0.7f);
            yield return Cinema.I.FromBlack(1.0f);
            Beat(11, "cockpit", 4f);
            Cinema.I.Caption("Look around with the MOUSE  ·  The EXIT DOOR is behind you: press E", 600);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; // the film keeps the mouse free; here you steer your head
            bool test = Story.QuickStart;                                     // automatic test: the head turns by itself
            float t = 0, auto = test ? 4f : 60f; int skip = 2;
            while (t < auto && !Cinema.SkipFilm && !Input.GetKeyDown(KeyCode.E))
            {
                t += Time.deltaTime;
                if (test) yaw = L.YawOut + Smooth(1.8f, 2.8f, t) * 70f;
                else
                {
                    float turn = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                    yaw += turn * 150f * Time.deltaTime;
                    if (skip > 0) skip--; // the first frames can carry one big jump of the mouse
                    else
                    {
                        yaw += Mathf.Clamp(Input.GetAxisRaw("Mouse X") * PlayerController.Sensitivity, -25, 25);
                        pitch -= Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * PlayerController.Sensitivity, -25, 25);
                    }
                    pitch = Mathf.Clamp(pitch, -70, 75);
                }
                p.Teleport(L.SeatW, yaw, pitch);
                yield return null;
            }
            Cinema.I.ClearCaption();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
            if (Cinema.SkipFilm) yield break;
            // get up: step out beside the seat, turn round to the door
            Beat(12, "exit_door", 4.6f);
            var back = L.DoorMidW - L.EyeW; back.y = 0; back.Normalize();
            var seat = L.SeatW; var beside = seat + Vector3.Cross(Vector3.up, back) * 0.7f + back * 0.25f;
            var dm = L.DoorMidW; var toDoor = new Vector3(dm.x - beside.x, 0, dm.z - beside.z).normalized; // face the door square on
            float yawD = Mathf.Atan2(toDoor.x, toDoor.z) * Mathf.Rad2Deg;
            float y0 = yaw, p0 = pitch, dy = Mathf.DeltaAngle(y0, yawD);
            Sfx.Play("step", 0.5f, 0.9f);
            for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 1.5f)
            {
                float e = Tween.EaseInOut(k);
                p.HeadHeight = Mathf.Lerp(eye, 1.62f, Smooth(0.1f, 0.6f, k));
                p.Teleport(Vector3.Lerp(seat, beside, e), y0 + dy * e, Mathf.Lerp(p0, 4f, e));
                yield return null;
            }
            p.HeadHeight = 1.62f;
            // the striped door slides open with a hiss
            Sfx.Play("click", 0.9f, 0.8f); Sfx.Play("whoosh", 0.7f, 0.45f);
            for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 0.9f) { L.SetCockpitDoor(Tween.EaseInOut(k)); yield return null; }
            L.SetCockpitDoor(1); Sfx.Play("thud", 0.5f, 1.3f);
            // walk up to the open doorway (Mars daylight beyond it), then a soft cut to the ladder
            var to = new Vector3(dm.x, beside.y, dm.z) - toDoor * 0.75f;
            for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 1.4f)
            {
                float e = Tween.EaseInOut(k);
                p.Teleport(Vector3.Lerp(beside, to, e), yawD, 4f + Mathf.Sin(e * Mathf.PI) * 3f);
                if (k > 0.3f && k - Time.deltaTime / 1.4f <= 0.3f) Sfx.Play("step", 0.5f);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.6f); // a soft cut to the ladder
            L.SetCockpitDoor(0);
        }

        /// <summary>The simple cabin (when cockpit.glb is missing): sit, press E, the hatch opens, lean out.</summary>
        static IEnumerator OldCabin(PlayerController p, D_LanderRig L, Vector3 outW)
        {
            {
                p.Frozen = true; p.Resting = true; p.HeadHeight = 1.12f; p.ExtraRoll = 0;
                var toHatch = L.HatchW - (L.SeatW + Vector3.up * 1.12f);
                p.Teleport(L.SeatW, L.YawOut, -Mathf.Asin(Mathf.Clamp(toHatch.normalized.y, -1, 1)) * Mathf.Rad2Deg);
                Cinema.I.Eyes(1);
                Sfx.Play("breath", 0.7f);
                yield return Cinema.I.FromBlack(1.0f);
                Beat(11, "cabin", 3f);
                Cinema.I.Caption("Press E to open the hatch", 600);
                float t = 0, auto = Story.QuickStart ? 3f : 45f;
                float yaw0 = p.YawDeg, pitch0 = p.PitchDeg;
                while (t < auto && !Cinema.SkipFilm && !Input.GetKeyDown(KeyCode.E))
                {
                    t += Time.deltaTime;
                    // you look around a little while you wait
                    p.Teleport(L.SeatW, yaw0 + Mathf.Sin(t * 0.5f) * 9f, pitch0 + Mathf.Sin(t * 0.37f) * 3f);
                    yield return null;
                }
                Cinema.I.ClearCaption();
                if (!Cinema.SkipFilm)
                {
                    p.Teleport(L.SeatW, yaw0, pitch0);
                    Sfx.Play("click", 0.9f, 0.8f); Sfx.Play("whoosh", 0.7f, 0.45f); // the air hisses out
                    Beat(12, "hatch_open", 3.2f);
                    for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 1.1f) { L.SetInnerHatch(Tween.EaseInOut(k)); yield return null; }
                    L.SetInnerHatch(1);
                    Sfx.Play("thud", 0.6f, 1.3f);
                    for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 1.2f) { L.SetDoor(Tween.EaseInOut(k)); L.SetDaylight(k); yield return null; }
                    L.SetDoor(1); L.SetDaylight(1);
                    // get up and lean out of the hatch
                    var from = L.SeatW; var to = L.SeatW + outW * 0.9f;
                    for (float k = 0; k < 1 && !Cinema.SkipFilm; k += Time.deltaTime / 1.6f)
                    {
                        float e = Tween.EaseInOut(k);
                        p.HeadHeight = Mathf.Lerp(1.12f, 1.45f, e);
                        p.Teleport(Vector3.Lerp(from, to, e), yaw0, Mathf.Lerp(pitch0, 12f, e));
                        yield return null;
                    }
                    yield return Cinema.I.ToBlack(0.6f); // a soft cut to the ladder (no white flash)
                }
            }
        }
    }
}
