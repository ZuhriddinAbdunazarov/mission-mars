using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>MARS SAMPLES (missions 7 and 8): 3 rocks in the CANYON and 3 in the HAPPY FACE crater, half-buried at the foot of the walls.
    /// 1. FIND it: walk into the search ring; your METAL-DETECTOR-style scanner (the team's SampleScanner on a long pole with a
    ///    search coil) sweeps the ground and beeps faster the closer you get. Over the rock: FOUND, it is dug free.
    /// 2. DRILL it yourself: kneel, HOLD the mouse with the HAND DRILL, let go before the heat gauge goes red.
    /// 3. SEAL it: the core goes into a glowing SampleTube and into your bag.
    /// There is no lab: the samples fly home to Earth with us, and NOVA tells why each one matters.</summary>
    public partial class Story
    {
        class MarsSample
        {
            public string Id, Model, Name, Fact, Why; public bool Canyon; public Color Core;
            public GameObject G, AreaMark; public Transform Rock; public bool Found, Taken, Collecting;
            public Vector3 Stand, Area; // Stand: an open spot beside it; Area: the middle of its search ring
        }
        readonly List<MarsSample> samples = new List<MarsSample>();
        /// <summary>Tests: the drill holds and lets go by itself.</summary>
        public static bool AutoDrill;
        const float AreaR = 6f;

        static readonly Color CanyonCol = new Color(1f, 0.72f, 0.35f), CraterCol = new Color(0.45f, 0.85f, 1f);

        /// <summary>A spot on the canyon floor right at the foot of the cliff: walk out from the middle until the floor ends.</summary>
        static Vector2 CanyonWallSpot(float s, int side, out Vector2 stand)
        {
            float last = 0;
            for (float off = 0; off < 16f; off += 0.25f)
            {
                var q = MarsTerrain.CanyonSide(s, off * side);
                MarsTerrain.CanyonShape(q.x, q.y, out float w);
                if (w < 0.98f) break;
                last = off;
            }
            float o = Mathf.Max(0, last - 1.1f);
            stand = MarsTerrain.CanyonSide(s, Mathf.Max(0, o - 3.5f) * side);
            return MarsTerrain.CanyonSide(s, o * side);
        }
        /// <summary>A spot on the crater floor at the foot of its inner wall (angle 0 = east, 90 = north).</summary>
        static Vector2 CraterWallSpot(float deg, out Vector2 stand)
        {
            var H = MarsTerrain.HappyC; float R = MarsTerrain.HappyR; var d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            stand = H + d * R * 0.58f;
            return H + d * R * 0.67f;
        }

        /// <summary>Puts the 6 sample rocks on Mars, half-buried by the walls.</summary>
        void BuildSamples()
        {
            samples.Clear();
            var parent = new GameObject("MarsSamples").transform; parent.SetParent(MarsWorld.Root.transform, false);
            var list = new (string id, string model, string name, string fact, string why, bool canyon, Color core)[]
            {
                ("layered", "Rock_Layered", "LAYERED ROCK", "Layer on layer, like the pages of a book.", "Each layer is a page of Mars history!", true, new Color(0.78f, 0.52f, 0.36f)),
                ("salt", "Rock_SaltVein", "SALT-VEIN ROCK", "White veins of salt fill its cracks.", "White veins mean water once flowed through the cracks!", true, new Color(0.88f, 0.84f, 0.78f)),
                ("clay", "Rock_Clay", "CLAY", "Soft clay: it forms in water.", "Clay forms in water. Tiny life might have liked it!", true, new Color(0.64f, 0.44f, 0.33f)),
                ("basalt", "Rock_Basalt", "BASALT", "Dark rock full of little gas holes.", "Basalt is old lava: Mars once had giant volcanoes!", false, new Color(0.2f, 0.2f, 0.22f)),
                ("impact", "Rock_Impact", "IMPACT ROCK", "Broken bits, melted together.", "A space rock hit so hard it melted rocks together!", false, new Color(0.45f, 0.38f, 0.35f)),
                ("sand", "Rock_DuneSand", "DUNE SAND", "Fine sand in little waves.", "The wind carried this sand here, grain by grain.", false, new Color(0.82f, 0.56f, 0.36f)),
            };
            // where: canyon (0..1 along it, which wall), crater (angle on the inner wall; away from the west way in, the eyes and the smile)
            var spots = new Vector2[6]; var stands = new Vector2[6];
            spots[0] = CanyonWallSpot(0.47f, -1, out stands[0]);
            spots[1] = CanyonWallSpot(0.535f, 1, out stands[1]);
            spots[2] = CanyonWallSpot(0.6f, -1, out stands[2]);
            spots[3] = CraterWallSpot(62f, out stands[3]);
            spots[4] = CraterWallSpot(-18f, out stands[4]);
            spots[5] = CraterWallSpot(-118f, out stands[5]);
            for (int i = 0; i < list.Length; i++)
            {
                var d = list[i];
                var s = new MarsSample { Id = d.id, Model = d.model, Name = d.name, Fact = d.fact, Why = d.why, Canyon = d.canyon, Core = d.core };
                s.Stand = XZ(stands[i]);
                var toOpen = (stands[i] - spots[i]).normalized;
                s.Area = XZ(spots[i] + toOpen * 2.5f + new Vector2(toOpen.y, -toOpen.x) * 1.5f); // the sample is inside the ring, not in its middle
                PlaceSample(s, XZ(spots[i]), parent); samples.Add(s);
            }
        }

        int SamplesTaken(bool canyon) { int n = 0; foreach (var s in samples) if (s.Canyon == canyon && s.Taken) n++; return n; }
        /// <summary>The sample to go for next: one already found (drill it!), else the nearest one still hidden.</summary>
        MarsSample NextSample(bool canyon)
        {
            MarsSample best = null; float bd = 1e9f;
            foreach (var s in samples) if (s.Canyon == canyon && s.Found && !s.Taken) return s;
            foreach (var s in samples) if (s.Canyon == canyon && !s.Taken && s.G) { float d = Dist(s.Area); if (d < bd) { bd = d; best = s; } }
            return best;
        }

        /// <summary>CONTINUE: samples from a trip you already finished are in your bag, not on the ground.</summary>
        void RestoreSamples(int cp)
        {
            foreach (var s in samples)
                if ((s.Canyon && cp >= 8) || (!s.Canyon && cp >= 9)) { s.Taken = s.Found = true; if (s.G) s.G.SetActive(false); if (s.AreaMark) s.AreaMark.SetActive(false); }
        }
        static Item SampleItem(int n) => new Item("SAMPLES", "Mars samples", "rock", new Color(0.55f, 0.9f, 1f), false, n, true);

        void PlaceSample(MarsSample s, Vector3 at, Transform parent)
        {
            var g = new GameObject("Sample_" + s.Id); g.transform.SetParent(parent, true); g.transform.position = at;
            g.transform.rotation = Quaternion.Euler(0, (s.Id.GetHashCode() & 255) * 1.4f, 0);
            Transform rock;
            var prefab = C_Models.Prefab(s.Model);
            if (prefab)
            {
                var m = Object.Instantiate(prefab, g.transform, false); m.name = "Rock";
                m.transform.localScale = Vector3.one * (s.Id == "sand" ? 1.2f : 1.05f);
                m.transform.localRotation = Quaternion.Euler(4f, 0, -5f);
                rock = m.transform;
            }
            else rock = ProcMesh.Prim(PrimitiveType.Sphere, "Rock", g.transform, new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.45f, 0.7f), R.Rock, null, false).transform;
            // half-buried in the dust: you find it with the detector, then it is dug free
            float hgt = Util.Bounds(rock.gameObject).size.y;
            rock.localPosition = Vector3.down * (s.Id == "sand" ? 0.25f : 0.5f) * hgt;
            var col = s.Canyon ? CanyonCol : CraterCol;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 1.1f, 0);
            l.type = LightType.Point; l.range = 4; l.intensity = 2f; l.color = col; l.shadows = LightShadows.None; l.enabled = false;
            var lb = MarsWorld.World3DText(g.transform, new Vector3(0, 2.2f, 0), "SAMPLE: " + s.Name + "\n<size=60%>hold E to drill</size>", 1.4f, new Color(0.75f, 0.95f, 1f));
            lb.gameObject.AddComponent<Billboard>(); lb.gameObject.SetActive(false);
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(2.0f, 1.2f, 2.0f); bc.isTrigger = true;
            var it = Interactable.Add(g, "HOLD E: drill the", "SAMPLE: " + s.Name, null, 0.4f, false); it.Range = 3.5f; it.enabled = false;
            it.OnUse = () => { if (s.Found && !s.Taken && !busy && !InRover) StartCoroutine(CollectSample(s)); };
            s.G = g; s.Rock = rock;
            // the SEARCH RING on the ground, with a light beam in its middle you can see from the rover
            var area = new GameObject("SearchArea_" + s.Id); area.transform.SetParent(parent, true); area.transform.position = s.Area;
            var ring = ProcMesh.Prim(PrimitiveType.Cylinder, "Ring", area.transform, new Vector3(0, 0.08f, 0), new Vector3(AreaR * 2, 0.02f, AreaR * 2), R.Holo(col, 0.9f, 0.06f, 0f), null, false);
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", area.transform, new Vector3(0, 25, 0), new Vector3(0.35f, 25, 0.35f), R.Holo(col, 1.0f, 0.2f, 1f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var at2 = MarsWorld.World3DText(area.transform, new Vector3(0, 3.2f, 0), "SEARCH HERE\n<size=60%>with your detector</size>", 2.2f, new Color(0.75f, 0.95f, 1f));
            at2.gameObject.AddComponent<Billboard>();
            s.AreaMark = area;
        }

        // ------------------------------------------------------------------ 1. FIND: the metal-detector scanner
        Transform detector, detShaft, detCoil; Light detLed; GameObject detUI; Image detBar; TMPro.TextMeshProUGUI detTitle;
        float detBeep, detT;

        /// <summary>Runs during a sample trip: the detector comes out in a search ring and goes away outside it.</summary>
        IEnumerator DetectorLoop(bool canyon)
        {
            while (SamplesTaken(canyon) < 3)
            {
                MarsSample s = null; float best = 1e9f;
                foreach (var x in samples) if (x.Canyon == canyon && !x.Found && !x.Taken) { float d = Dist(x.Area); if (d < best) { best = d; s = x; } }
                bool want = s != null && best < AreaR + 6f && !InRover && !busy && !UIState.Cinematic && player && !player.Frozen;
                if (want && !detector) DetectorOn();
                if (!want && detector) DetectorOff();
                if (detector) DetectorTick(s);
                yield return null;
            }
            if (detector) DetectorOff();
        }

        void DetectorOn()
        {
            detector = new GameObject("Detector").transform;
            var white = R.Lit(new Color(0.9f, 0.91f, 0.93f), 0.5f, 0.2f); var dark = R.Lit(new Color(0.12f, 0.12f, 0.14f), 0.3f, 0.4f);
            detShaft = ProcMesh.Prim(PrimitiveType.Cylinder, "Shaft", detector, Vector3.zero, Vector3.one, R.Lit(new Color(0.7f, 0.72f, 0.75f), 0.6f, 0.9f), null, false).transform;
            var sp = C_Models.Prefab("SampleScanner");
            if (sp) { var box = Object.Instantiate(sp, detShaft, false); box.name = "ScannerBox"; }
            detCoil = new GameObject("Coil").transform; detCoil.SetParent(detector, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Disc", detCoil, Vector3.zero, new Vector3(0.46f, 0.018f, 0.46f), dark, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Rim", detCoil, new Vector3(0, 0.004f, 0), new Vector3(0.5f, 0.012f, 0.5f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Top", detCoil, new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.01f, 0.36f), white, null, false);
            var led = ProcMesh.Prim(PrimitiveType.Sphere, "Led", detCoil, new Vector3(0, 0.035f, 0), Vector3.one * 0.05f, R.Emissive(Color.black, new Color(0.3f, 2.5f, 3f)), null, false);
            detLed = new GameObject("LedLight").AddComponent<Light>(); detLed.transform.SetParent(detCoil, false); detLed.transform.localPosition = Vector3.up * 0.15f;
            detLed.type = LightType.Point; detLed.range = 1.6f; detLed.color = new Color(0.4f, 0.95f, 1f); detLed.intensity = 0; detLed.shadows = LightShadows.None;
            foreach (var r in detector.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the meter: the same place as the drill gauge (left middle)
            detUI = ToolPanel("DETECTOR ON", "Beeps get faster near a sample!", out detTitle, out var panel);
            detBar = ToolBar(panel, "SIGNAL", 30, new Color(0.45f, 0.9f, 1f), out _);
            Sfx.Play("powerup", 0.35f, 1.6f);
            { var rig = AstroRig.OnPlayer(); if (rig) rig.HoldOut = true; } // the back view: the astronaut holds the detector out
            // look down at the coil once, so you see it sweep
            var f = Flat(player.Cam.transform.forward); player.LookAt(player.transform.position + f * 3.2f);
            detT = 0; detBeep = 0.3f;
        }

        void DetectorOff()
        {
            if (detector) Object.Destroy(detector.gameObject);
            if (detUI) Object.Destroy(detUI);
            { var rig = AstroRig.OnPlayer(); if (rig) rig.HoldOut = false; }
            detector = null;
        }

        void DetectorTick(MarsSample s)
        {
            detT += Time.deltaTime;
            var cam = player.Cam.transform; var fwd = Flat(cam.forward); var right = Vector3.Cross(Vector3.up, fwd);
            var feet = player.transform.position;
            var hand = cam.position + right * 0.22f - Vector3.up * 0.55f + fwd * 0.25f;
            if (PlayerController.ThirdPerson) { var rig = AstroRig.OnPlayer(); var hb = rig ? rig.HandBone(1) : null; if (hb) hand = hb.position; } // the back view: the pole starts in the astronaut's glove (not at the camera)
            var c = feet + fwd * 1.45f + right * (Mathf.Sin(detT * 1.7f) * 0.35f); // a calm sweep, left and right in front of you
            c = MarsWorld.G(c.x, c.z, 0.07f);
            detCoil.position = c; detCoil.rotation = Quaternion.LookRotation(fwd);
            var top = c + Vector3.up * 0.03f; var dir = top - hand; float len = dir.magnitude; dir /= Mathf.Max(0.01f, len);
            detShaft.position = (hand + top) * 0.5f; detShaft.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            detShaft.localScale = new Vector3(0.03f, len * 0.5f, 0.03f);
            var box = detShaft.Find("ScannerBox");
            if (box)
            {   // the scanner box sits on the pole near your hand, screen up (scale undone: the pole is stretched)
                box.position = hand + dir * 0.28f + Vector3.up * 0.06f;
                box.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, -90, 0);
                var ls = detShaft.localScale; box.localScale = new Vector3(0.9f / ls.x, 0.9f / ls.y, 0.9f / ls.z);
            }
            if (s == null) return;
            var rp = s.G.transform.position;
            float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(rp.x, rp.z));
            float dFeet = Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(rp.x, rp.z));
            float sig = 1f - Mathf.Clamp01((d - 0.4f) / 9f);
            detBar.fillAmount = Mathf.Lerp(detBar.fillAmount, sig, Time.deltaTime * 8f);
            detBar.color = Color.Lerp(new Color(0.45f, 0.9f, 1f), Pal.Good, sig * sig);
            detBeep -= Time.deltaTime;
            if (detBeep <= 0)
            {
                Sfx.Play("beep", 0.18f + 0.3f * sig, 0.75f + 0.9f * sig);
                detBeep = Mathf.Lerp(1.2f, 0.07f, sig * sig); if (detLed) detLed.intensity = 3f;
            }
            if (detLed) detLed.intensity = Mathf.MoveTowards(detLed.intensity, 0, Time.deltaTime * 12f);
            detTitle.text = Loc.T(sig > 0.8f ? "VERY CLOSE!" : sig > 0.5f ? "GETTING CLOSER…" : "DETECTOR ON");
            if (d < 0.9f || dFeet < 1.4f) StartCoroutine(FoundSample(s));
        }

        /// <summary>FOUND: the detector sings, the rock is dug free and lights up: now drill it.</summary>
        IEnumerator FoundSample(MarsSample s)
        {
            if (s.Found) yield break;
            s.Found = true; DetectorOff();
            Sfx.Play("success", 0.6f, 1.2f);
            if (s.AreaMark) s.AreaMark.SetActive(false);
            var g = s.G; var rk = s.Rock; var from = rk.localPosition; var to = Vector3.up * 0.02f;
            FX.DustBlast(g.transform.position + Vector3.up * 0.2f, 0.06f);
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { rk.localPosition = Vector3.Lerp(from, to, Tween.EaseOut(t / 0.7f)); yield return null; }
            rk.localPosition = to;
            var l = g.transform.Find("Light"); if (l) l.GetComponent<Light>().enabled = true;
            var lb = g.GetComponentInChildren<TMPro.TextMeshPro>(true); if (lb) lb.gameObject.SetActive(true);
            var it = g.GetComponent<Interactable>(); if (it) it.enabled = true;
            hud.Toast("FOUND: " + s.Name, s.Fact, "science", HC.Cyan);
        }

        // ------------------------------------------------------------------ 2. DRILL (by hand) and 3. SEAL
        IEnumerator CollectSample(MarsSample s)
        {
            if (s.Taken || s.Collecting) yield break; // never twice (a second E or a test call while it is already being drilled)
            s.Collecting = true;
            Debug.Log("[Samples] collecting " + s.Id + " (taken so far: " + SamplesTaken(s.Canyon) + ")");
            busy = true; player.Frozen = true; PlayerController.NoOrbit = true;
            var g = s.G;
            var lbl = g.GetComponentInChildren<TMPro.TextMeshPro>(); if (lbl) lbl.gameObject.SetActive(false);
            var itc = g.GetComponent<Interactable>(); if (itc) itc.enabled = false;
            // the core comes from the TOP of the rock: kneel beside it, your eyes half a metre from that spot, and look at it
            var b = Util.Bounds(s.Rock.gameObject);
            var contact = new Vector3(b.center.x, b.max.y - 0.03f * b.size.y, b.center.z);
            var rp = g.transform.position; var away = Flat(player.transform.position - rp);
            // the drill is held LOW and small in your hands; its tip touches the rock a little below the middle of your view
            var tipL = new Vector3(0.04f, -0.14f, 0.43f);                             // where the rock top is, seen from your eyes
            float Reach = tipL.magnitude, k45 = Reach * 0.7071f;                     // your eyes are this far from it, 45 degrees up from it
            var feet = MarsWorld.G(contact.x + away.x * k45, contact.z + away.z * k45, 0.02f);
            float yaw = Quaternion.LookRotation(-away).eulerAngles.y, h0 = player.HeadHeight;
            float kneelH = Mathf.Clamp(contact.y + k45 - feet.y, 0.35f, 1.4f);
            player.Teleport(feet, yaw, 40);
            for (float t = 0; t < 0.45f; t += Time.deltaTime) { player.HeadHeight = Mathf.Lerp(h0, kneelH, Tween.EaseInOut(t / 0.45f)); player.LookAt(contact); yield return null; }
            player.HeadHeight = kneelH; yield return null; player.LookAt(contact); yield return null;
            var cam = player.Cam.transform;
            {   // look a little ABOVE and to the left of the spot, so it sits right at the drill's tip
                var d = contact - cam.position; float yaw0 = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch0 = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg;
                float yawOff = Mathf.Atan2(tipL.x, tipL.z) * Mathf.Rad2Deg, pitchOff = Mathf.Atan2(-tipL.y, new Vector2(tipL.x, tipL.z).magnitude) * Mathf.Rad2Deg;
                player.LookAt(cam.position + Quaternion.Euler(pitch0 - pitchOff, yaw0 - yawOff, 0) * Vector3.forward * 2f); yield return null;
            }

            // the HAND ICE DRILL from the ice mine (the same corer you dug the ice with) comes up into your hands, its bit on the rock
            var drill = DigTool.BuildModel(out var bit);
            foreach (var r in drill.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drill.SetParent(cam, false); drill.localScale = Vector3.one * 0.45f;           // smaller than in the mine: you kneel right at the rock
            var holdL = new Vector3(0.14f, -0.24f, 0.26f); var aimL = (tipL - holdL).normalized; // low in your hands, the tip (0.22 m ahead) on the rock
            drill.localRotation = Quaternion.LookRotation(aimL, Vector3.up);
            for (float t = 0; t < 0.35f; t += Time.deltaTime) { drill.localPosition = holdL - Vector3.up * 0.25f * (1 - Tween.EaseOut(t / 0.35f)) - aimL * 0.08f * (1 - t / 0.35f); yield return null; }
            drill.localPosition = holdL;
            yield return DrillGame(s, contact, drill, bit, holdL, aimL);

            // pull out: the CORE comes out on the bit, then goes into the SAMPLE TUBE
            var core = ProcMesh.Prim(PrimitiveType.Cylinder, "Core", bit, new Vector3(0, 0, 0.25f), new Vector3(0.04f, 0.06f, 0.04f), R.Lit(s.Core, 0.25f), new Vector3(90, 0, 0), false);
            var hole = ProcMesh.Prim(PrimitiveType.Cylinder, "DrillHole", g.transform, Vector3.zero, new Vector3(0.035f, 0.004f, 0.035f), R.Lit(new Color(0.06f, 0.04f, 0.03f), 0.1f), null, false);
            hole.transform.position = contact + Vector3.up * 0.004f;
            Sfx.Play("pickup", 0.5f, 0.8f);
            var p0 = drill.localPosition;
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { drill.localPosition = p0 - aimL * 0.18f * Tween.EaseOut(t / 0.5f); yield return null; }
            var corePos = core.transform.position; core.transform.SetParent(null, true);
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { drill.localPosition = Vector3.Lerp(drill.localPosition, holdL - Vector3.up * 0.35f, t / 0.3f); yield return null; }
            Object.Destroy(drill.gameObject);
            GameObject tube = null; var tp = C_Models.Prefab("SampleTube");
            var show = cam.position + cam.forward * 0.55f;
            if (tp)
            {
                tube = Object.Instantiate(tp, null, false); tube.name = "SampleTube"; tube.transform.localScale = Vector3.one * 1.6f;
                var tl = new GameObject("Glow").AddComponent<Light>(); tl.transform.SetParent(tube.transform, false); tl.type = LightType.Point; tl.range = 1.5f; tl.intensity = 2f; tl.color = new Color(0.4f, 0.9f, 1f); tl.shadows = LightShadows.None;
                Sfx.Play("powerup", 0.5f, 1.5f);
                for (float t = 0; t < 1.0f; t += Time.deltaTime)
                {
                    float k = Tween.EaseOut(t / 1.0f);
                    tube.transform.position = Vector3.Lerp(contact + Vector3.up * 0.2f, show, k);
                    tube.transform.rotation = Quaternion.LookRotation(cam.right, cam.up) * Quaternion.Euler(0, 0, 90f * (1 - k));
                    core.transform.position = Vector3.Lerp(corePos, tube.transform.position, Mathf.Clamp01(t * 1.6f));
                    core.transform.localScale = Vector3.Lerp(new Vector3(0.03f, 0.05f, 0.03f), Vector3.zero, Mathf.Clamp01(t * 1.6f - 0.6f));
                    yield return null;
                }
            }
            Object.Destroy(core);
            Sfx.Play("success", 0.7f);
            Cinema.I.Caption("SAMPLE SECURED: " + s.Name, 2.2f);
            if (!AutoDrill) yield return new WaitForSeconds(0.8f);
            if (tube) yield return FX.FlyToBag(tube.transform, 0.7f);
            if (tube) Object.Destroy(tube);
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { player.HeadHeight = Mathf.Lerp(kneelH, h0, Tween.EaseInOut(t / 0.4f)); yield return null; }
            player.HeadHeight = h0;
            var lt = g.transform.Find("Light"); if (lt) lt.gameObject.SetActive(false);
            s.Taken = true; s.Collecting = false;
            suit.Add(SampleItem(1)); Debug.Log("[Samples] got " + s.Id + ", in the bag: " + suit.CountOf("SAMPLES"));
            AstroPass.Award("sample_" + s.Id, "Collected a sample: " + s.Name, 1);
            player.Frozen = false; busy = false; PlayerController.NoOrbit = false;
            hud.Say(s.Why, 5);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward; }

        /// <summary>A small tool panel on the left middle of the screen (the arrow at the top, NOVA's box and the rock stay free).</summary>
        static GameObject ToolPanel(string title, string hint, out TMPro.TextMeshProUGUI titleT, out RectTransform panelT)
        {
            var cg = new GameObject("ToolPanel"); var cv = cg.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 40;
            var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            var panel = UIX.Panel((RectTransform)cg.transform, "Panel", new Color(0.03f, 0.05f, 0.08f, 0.88f));
            panel.rectTransform.At(new Vector2(0, 0.5f), new Vector2(40, 10), new Vector2(620, 200));
            titleT = UIX.Text(panel.transform, title, 34, HC.Cyan, R.Title, TMPro.TextAlignmentOptions.Center); titleT.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(590, 44));
            var h = UIX.Text(panel.transform, hint, 24, Pal.Dim, R.Body, TMPro.TextAlignmentOptions.Center); h.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(590, 34));
            panelT = panel.rectTransform; return cg;
        }
        static Image ToolBar(RectTransform panel, string label, float y, Color c, out Image back)
        {
            var t = UIX.Text(panel.transform, label, 22, Pal.Text, R.Bold, TMPro.TextAlignmentOptions.Left); t.rectTransform.At(new Vector2(0, 0), new Vector2(40, y - 3), new Vector2(140, 30));
            back = UIX.Img(panel.transform, label + "Back", new Color(1, 1, 1, 0.1f), UISprites.Round); back.rectTransform.At(new Vector2(0, 0), new Vector2(170, y), new Vector2(410, 24));
            var f = UIX.Img(back.transform, label + "Fill", c, UISprites.Round); f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 0;
            f.rectTransform.Fill(); return f;
        }

        /// <summary>The drill game: HOLD the mouse (or E) and the bit spins into the rock and gets hot; let go and it cools.
        /// In the red it stops until it has cooled down. 5 seconds of drilling make a core.</summary>
        IEnumerator DrillGame(MarsSample s, Vector3 contact, Transform drill, Transform bit, Vector3 holdL, Vector3 aimL)
        {
            var cg = ToolPanel("HOLD THE MOUSE TO DRILL", "Let go before the heat gets RED!", out var title, out var panel);
            var depth = ToolBar(panel, "DEPTH", 66, new Color(0.45f, 0.9f, 1f), out _);
            var heat = ToolBar(panel, "HEAT", 26, Pal.Good, out var heatBack);
            var red = UIX.Img(heatBack.transform, "RedZone", new Color(1f, 0.25f, 0.2f, 0.35f), UISprites.Round); red.rectTransform.Set(new Vector2(0.85f, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ParticleSystem sparks = FX.Sparks(contact, null, 0.001f); var em = sparks.emission; // (rate 0 would mean bursts every 2.5 s)
            float prog = 0, h = 0, spin = 0, dustT = 0; bool hot = false; float hum = 0; bool autoHold = true;
            while (prog < 1f)
            {
                bool hold;
                if (AutoDrill) { if (autoHold && h > 0.75f) autoHold = false; if (!autoHold && h < 0.3f) autoHold = true; hold = autoHold; }
                else hold = (Input.GetMouseButton(0) || Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) && !Game.Paused;
                bool drilling = hold && !hot && !Game.Paused;
                if (drilling) { prog += Time.deltaTime / 5f; h += Time.deltaTime / 2.2f; }
                else h -= Time.deltaTime / 1.5f;
                h = Mathf.Clamp01(h);
                if (h >= 1f && !hot) { hot = true; Sfx.Play("error", 0.6f); }
                if (hot && h < 0.4f) { hot = false; Sfx.Play("beep", 0.4f, 1.4f); }
                depth.fillAmount = prog; heat.fillAmount = h;
                heat.color = h < 0.6f ? Pal.Good : h < 0.85f ? Pal.Warn : Pal.Bad;
                title.text = Loc.T(hot ? "TOO HOT! LET GO" : drilling ? "DRILLING…" : "HOLD THE MOUSE TO DRILL");
                title.color = hot ? Pal.Bad : HC.Cyan;
                // the ice drill in your hands: its bit on the top of the rock, pushing in as the core grows; it shakes and spins while drilling
                drill.localPosition = holdL + aimL * (0.07f * prog) + (drilling ? Random.insideUnitSphere * 0.003f : Vector3.zero);
                spin += Time.deltaTime * (drilling ? 1400f : 0f); bit.localRotation = Quaternion.Euler(0, 0, spin);
                if (drilling) player.Shake(0.012f, 0.06f);
                                em.rateOverTime = drilling ? 45 : 0;
                dustT -= Time.deltaTime; if (drilling && dustT <= 0) { FX.BurstSparks(contact + Vector3.up * 0.03f, s.Core, 6); dustT = 0.12f; } // rock chips in the colour of the rock
                hum -= Time.deltaTime; if (drilling && hum <= 0) { Sfx.At("drill", contact, 0.5f, 0.85f + prog * 0.35f); hum = 0.24f; }
                yield return null;
            }
            em.rateOverTime = 0; Object.Destroy(sparks.gameObject, 1.2f);
            title.text = Loc.T("CORE DRILLED!"); title.color = Pal.Good; depth.fillAmount = 1;
            yield return new WaitForSeconds(0.5f);
            Object.Destroy(cg);
        }
    }
}
