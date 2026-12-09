using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MissionMars
{
    /// <summary>OUR Mars lander (the team's lander.glb; simple shapes when the file is missing): legs that fold and
    /// unfold, a hatch door that swings open, a heat shield that can drop off and glow, a ladder and a small cabin inside.
    /// One copy flies in the intro film, one stands on the map next to the base (Map).</summary>
    public class D_LanderRig : MonoBehaviour
    {
        public static D_LanderRig Map;
        public Transform Door, Shield, Ladder, Cabin, Top;
        public readonly Transform[] Legs = new Transform[4];
        public readonly List<Transform> Parts = new List<Transform>();
        public Vector3 HomePos; public Quaternion HomeRot;
        /// <summary>Lander space: the middle of the door, the bottom of the door, the way the door faces.</summary>
        public Vector3 DoorL, SillL, OutL;
        public bool FromModel;
        Quaternion doorShut, doorOpen;
        readonly Quaternion[] legOut = new Quaternion[4], legIn = new Quaternion[4];
        Transform shieldHome; Vector3 shieldPos; Quaternion shieldRot;
        readonly List<Renderer> shieldR = new List<Renderer>(); readonly List<Material[]> shieldMats = new List<Material[]>(), shieldGlow = new List<Material[]>();
        Material glow;
        Vector3 ladderFootL;

        public static D_LanderRig Build(Transform parent, Vector3 pos, Quaternion rot, float scale = 1f)
        {
            var root = new GameObject("Lander").transform;
            if (parent) root.SetParent(parent, true);
            root.position = pos; root.rotation = rot; root.localScale = Vector3.one * scale;
            var rig = root.gameObject.AddComponent<D_LanderRig>();
            rig.HomePos = pos; rig.HomeRot = rot;
            var prefab = C_Models.Prefab("lander");
            if (prefab)
            {
                var m = Instantiate(prefab, root); m.name = "LanderModel";
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                rig.FindParts(m.transform);
                if (rig.Door && rig.Shield && rig.Legs[3]) rig.FromModel = true;
                else { Destroy(m); rig.Door = rig.Shield = null; for (int i = 0; i < 4; i++) rig.Legs[i] = null; }
            }
            if (!rig.FromModel) rig.BuildShapes();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            rig.Calibrate();
            rig.BuildLadder();
            return rig;
        }

        void FindParts(Transform m)
        {
            int n = 0;
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                string s = t.name.ToLowerInvariant();
                if (!Door && s.Contains("hatch door")) Door = t;
                else if (!Shield && s.Contains("heat shield")) Shield = t;
                else if (s.Contains("landing leg") && n < 4 && !(n > 0 && t.IsChildOf(Legs[n - 1]))) Legs[n++] = t;
                else if (s.Contains("solar panel") && !Panels.Exists(p => t.IsChildOf(p))) { Panels.Add(t); panelScale.Add(t.localScale); }
                else if (!engines && s.Contains("descent engine")) engines = t;
                else if (s.Contains("ladder")) modelLadder = true;
            }
        }
        /// <summary>The solar wings (new lander.glb): pulled in during the flight, they slide out after the legs.</summary>
        public readonly List<Transform> Panels = new List<Transform>();
        readonly List<Vector3> panelScale = new List<Vector3>();
        Transform engines; bool modelLadder;
        /// <summary>0 = solar wings pulled in at their hinge, 1 = fully out.</summary>
        public void SetPanels(float k)
        {
            float e = Mathf.Lerp(0.04f, 1f, Mathf.Clamp01(k));
            for (int i = 0; i < Panels.Count; i++) if (Panels[i]) { var s = panelScale[i]; Panels[i].localScale = new Vector3(s.x * e, s.y, s.z); }
        }

        /// <summary>The same lander made of simple shapes (when lander.glb is not there).</summary>
        void BuildShapes()
        {
            var hullM = R.Lit(new Color(0.88f, 0.88f, 0.86f), 0.45f, 0.3f);
            var dark = R.HullDark;
            ProcMesh.Prim(PrimitiveType.Cylinder, "Crew pressure hull", transform, new Vector3(0, 2.3f, 0), new Vector3(4.2f, 1.3f, 4.2f), hullM, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Top", transform, new Vector3(0, 3.6f, 0), new Vector3(3.8f, 2.2f, 3.8f), hullM, null, false);
            Shield = ProcMesh.Prim(PrimitiveType.Cylinder, "Ablative heat shield", transform, new Vector3(0, 0.95f, 0), new Vector3(4.1f, 0.12f, 4.1f), R.Lit(new Color(0.25f, 0.18f, 0.14f), 0.2f), null, false).transform;
            var dp = new GameObject("Hatch door").transform; dp.SetParent(transform, false); dp.localPosition = new Vector3(-0.6f, 1.97f, 2.12f);
            ProcMesh.Prim(PrimitiveType.Cube, "Door", dp, new Vector3(0.6f, 0.82f, 0.02f), new Vector3(1.2f, 1.64f, 0.08f), dark, null, false);
            Door = dp;
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0, 45 + 90 * i, 0) * Vector3.forward;
                var hip = new GameObject("Landing leg " + i).transform; hip.SetParent(transform, false);
                hip.localPosition = dir * 1.9f + Vector3.up * 1.86f; hip.localRotation = Quaternion.LookRotation(dir);
                var strut = ProcMesh.Prim(PrimitiveType.Cube, "Strut", hip, new Vector3(0, -0.93f, 0.655f), new Vector3(0.14f, 0.14f, 2.27f), dark, null, false);
                strut.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -1.86f, 1.31f));
                ProcMesh.Prim(PrimitiveType.Cylinder, "Foot", hip, new Vector3(0, -1.83f, 1.31f), new Vector3(0.6f, 0.04f, 0.6f), dark, null, false);
                Legs[i] = hip;
            }
        }

        static Vector3 MeshPoint(Transform t, System.Func<Bounds, Vector3> pick)
        {
            var mf = t.GetComponentInChildren<MeshFilter>();
            if (!mf || !mf.sharedMesh) return t.position;
            return mf.transform.TransformPoint(pick(mf.sharedMesh.bounds));
        }
        Vector3 L(Vector3 w) => transform.InverseTransformPoint(w);
        static Vector3 Foot(Bounds b) => new Vector3(b.center.x, b.min.y, b.max.z - 0.1f * b.size.z);

        /// <summary>Finds which way the door opens (outward) and which way the legs fold (up along the hull), whatever axes the file uses.</summary>
        void Calibrate()
        {
            doorShut = Door.localRotation;
            DoorL = L(MeshPoint(Door, b => b.center));
            OutL = new Vector3(DoorL.x, 0, DoorL.z); OutL = OutL.sqrMagnitude > 0.01f ? OutL.normalized : Vector3.forward;
            SillL = L(MeshPoint(Door, b => new Vector3(b.center.x, b.min.y, b.center.z)));
            float best = -1e9f; doorOpen = doorShut;
            foreach (float a in new[] { -100f, 100f })
            {
                Door.localRotation = doorShut * Quaternion.Euler(0, a, 0);
                float sc = Vector3.Dot(L(MeshPoint(Door, b => b.center)) - DoorL, OutL);
                if (sc > best) { best = sc; doorOpen = Door.localRotation; }
            }
            Door.localRotation = doorShut;
            for (int i = 0; i < 4; i++)
            {
                var g = Legs[i]; if (!g) continue;
                legOut[i] = g.localRotation; legIn[i] = g.localRotation; float hi = -1e9f;
                foreach (float a in new[] { -135f, 135f })
                {
                    g.localRotation = legOut[i] * Quaternion.Euler(a, 0, 0);
                    float y = L(MeshPoint(g, Foot)).y;
                    if (y > hi) { hi = y; legIn[i] = g.localRotation; }
                }
                g.localRotation = legOut[i];
            }
            shieldHome = Shield.parent; shieldPos = Shield.localPosition; shieldRot = Shield.localRotation;
            glow = R.Emissive(new Color(0.3f, 0.1f, 0.04f), Color.black, 0.3f);
            foreach (var r in Shield.GetComponentsInChildren<Renderer>())
            {
                shieldR.Add(r); shieldMats.Add(r.sharedMaterials);
                var gm = new Material[r.sharedMaterials.Length]; for (int j = 0; j < gm.Length; j++) gm[j] = glow; shieldGlow.Add(gm);
            }
            BuildBelly();
            // the top of the hull
            float top = 0;
            foreach (var r in GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, L(r.bounds.max).y);
            Top = new GameObject("Top").transform; Top.SetParent(transform, false); Top.localPosition = Vector3.up * Mathf.Max(3f, top);
        }

        /// <summary>The 4 retro rocket nozzles under the lander (the flames come out of these).</summary>
        public readonly List<Transform> Nozzles = new List<Transform>();
        /// <summary>The bottom of the lander under the heat shield: a closed metal belly with 4 retro rocket nozzles.
        /// It hides inside the heat shield during the flight and shows when the shield drops off (no hole under the lander).</summary>
        void BuildBelly()
        {
            if (engines)
            {   // the model has its own engine bells: 4 big bells, one on each side, about 0.85 of the way out; their mouths tip
                // a little inward (measured from lander.glb). One flame comes out of each bell's mouth, the way the bell points.
                var eb = new Bounds(); bool ei = false;
                foreach (var r in engines.GetComponentsInChildren<Renderer>(true))
                    foreach (var c in Corners(r.bounds)) { var lc = L(c); if (!ei) { eb = new Bounds(lc, Vector3.zero); ei = true; } else eb.Encapsulate(lc); }
                if (ei && FindMouths(eb)) return;
                if (ei)
                {
                    float er = eb.extents.x;
                    for (int i = 0; i < 4; i++)
                    {
                        var d = Quaternion.Euler(0, 90 * i, 0) * Vector3.forward;
                        var tip = new GameObject("EngineExit").transform; tip.SetParent(transform, false);
                        tip.localPosition = new Vector3(eb.center.x, eb.min.y + er * 0.025f, eb.center.z) + d * er * 0.85f;
                        tip.localRotation = Quaternion.LookRotation(Vector3.down - d * 0.21f, d); // the flame's +Z: out of the bell
                        Nozzles.Add(tip);
                    }
                    return;
                }
            }
            var b = new Bounds(); bool init = false;
            foreach (var r in Shield.GetComponentsInChildren<Renderer>(true))
                foreach (var c in Corners(r.bounds)) { var lc = L(c); if (!init) { b = new Bounds(lc, Vector3.zero); init = true; } else b.Encapsulate(lc); }
            if (!init) return;
            float rad = Mathf.Min(b.size.x, b.size.z) * 0.5f;
            var belly = new GameObject("Belly").transform; belly.SetParent(transform, false); belly.localPosition = new Vector3(b.center.x, b.center.y, b.center.z);
            var metal = R.Lit(new Color(0.3f, 0.31f, 0.33f), 0.45f, 0.75f); var dark = R.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f, 0.5f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "BellyPlate", belly, Vector3.zero, new Vector3(rad * 1.9f, 0.05f, rad * 1.9f), metal, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "BellyRing", belly, Vector3.down * 0.04f, new Vector3(rad * 1.2f, 0.03f, rad * 1.2f), dark, null, false);
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, 45 + 90 * i, 0) * OutL;
                var nz = new GameObject("RetroNozzle" + i).transform; nz.SetParent(belly, false); nz.localPosition = d * rad * 0.55f + Vector3.down * 0.06f;
                ProcMesh.Prim(PrimitiveType.Cylinder, "Mount", nz, Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f), metal, null, false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Bell", nz, Vector3.down * 0.14f, new Vector3(0.26f, 0.12f, 0.26f), dark, null, false);
                var tip = new GameObject("Exit").transform; tip.SetParent(nz, false); tip.localPosition = Vector3.down * 0.28f;
                Nozzles.Add(tip);
            }
            foreach (var r in belly.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }
        /// <summary>The real nozzle mouths: the lowest points of the engine part, in groups (one group = one nozzle's rim).
        /// One flame from the middle of each mouth, straight down. False = could not find them (then the old guess is used).</summary>
        bool FindMouths(Bounds eb)
        {
            var pts = new List<Vector3>();
            foreach (var mf in engines.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (!m || !m.isReadable) continue;
                var tr = mf.transform; foreach (var v in m.vertices) pts.Add(L(tr.TransformPoint(v)));
            }
            if (pts.Count < 20) return false;
            float lo = float.MaxValue, hi = float.MinValue; foreach (var p in pts) { lo = Mathf.Min(lo, p.y); hi = Mathf.Max(hi, p.y); }
            float band = lo + (hi - lo) * 0.12f, join = Mathf.Max(eb.size.x, eb.size.z) * 0.12f;
            var groups = new List<(Vector3 sum, int n, float y)>();
            foreach (var p in pts)
            {
                if (p.y > band) continue;
                int at = -1;
                for (int g = 0; g < groups.Count; g++)
                {
                    var c = groups[g].sum / groups[g].n;
                    if (new Vector2(p.x - c.x, p.z - c.z).magnitude < join) { at = g; break; }
                }
                if (at < 0) groups.Add((p, 1, p.y)); else groups[at] = (groups[at].sum + p, groups[at].n + 1, Mathf.Min(groups[at].y, p.y));
            }
            int total = 0; foreach (var g in groups) total += g.n;
            groups.RemoveAll(g => g.n < total * 0.04f);
            string log = "";
            foreach (var g in groups)
            {
                var c = g.sum / g.n; var mouth = new Vector3(c.x, g.y, c.z);
                var side = new Vector3(c.x - eb.center.x, 0, c.z - eb.center.z); if (side.sqrMagnitude < 1e-6f) side = Vector3.forward;
                var tip = new GameObject("EngineExit").transform; tip.SetParent(transform, false);
                tip.localPosition = mouth; tip.localRotation = Quaternion.LookRotation(Vector3.down, side.normalized); // the flame's +Z: straight down out of the mouth
                Nozzles.Add(tip); log += $" {mouth:F2}({g.n})";
            }
            Debug.Log($"[Lander] engine mouths found: {groups.Count} —{log}");
            if (groups.Count >= 3) return true;
            foreach (var n in Nozzles) Destroy(n.gameObject);
            Nozzles.Clear(); return false;
        }
        static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (int i = 0; i < 8; i++) yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
        }

        void BuildLadder(float fitRim = -1f)
        {
            if (!Ladder) { Ladder = new GameObject("Ladder").transform; Ladder.SetParent(transform, false); }
            for (int c = Ladder.childCount - 1; c >= 0; c--) Destroy(Ladder.GetChild(c).gameObject);
            var side = Vector3.Cross(Vector3.up, OutL).normalized;
            // the ladder starts just outside the widest part of the body under the door (the round service deck), not through it
            float rim = new Vector2(SillL.x, SillL.z).magnitude + 0.3f;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var t = r.transform;
                if ((Door && t.IsChildOf(Door)) || (Shield && t.IsChildOf(Shield)) || Panels.Exists(p => t.IsChildOf(p)) || System.Array.Exists(Legs, g => g && t.IsChildOf(g))) continue;
                var lb = new Bounds(L(r.bounds.center), Vector3.zero); foreach (var c in Corners(r.bounds)) lb.Encapsulate(L(c));
                if (lb.min.y > SillL.y + 0.2f) continue; // only what is below the door
                rim = Mathf.Max(rim, Mathf.Min(Mathf.Abs(Vector3.Dot(lb.max, OutL)), Mathf.Abs(Vector3.Dot(lb.min, OutL))) + 0.12f);
            }
            if (fitRim > 0f) rim = fitRim;
            Vector3 top = OutL * rim + Vector3.up * (SillL.y - 0.04f);
            Vector3 bot = new Vector3(top.x, 0.02f, top.z) + OutL * 0.8f;
            ladderFootL = bot + OutL * 0.7f;
            Ladder.gameObject.SetActive(false);
            if (FromModel && modelLadder) return; // the model has its own ladder under the door
            var rail = R.HullDark; var rung = R.Lit(new Color(0.9f, 0.55f, 0.15f), 0.4f, 0.4f);
            foreach (float s in new[] { -0.3f, 0.3f })
            {
                Vector3 a = top + side * s, b = bot + side * s;
                var g = ProcMesh.Prim(PrimitiveType.Cube, "Rail", Ladder, (a + b) / 2, new Vector3(0.06f, 0.06f, (b - a).magnitude + 0.1f), rail, null, false);
                g.transform.localRotation = Quaternion.LookRotation(b - a);
            }
            int n = Mathf.Max(2, Mathf.RoundToInt((top.y - bot.y) / 0.32f));
            for (int i = 1; i <= n; i++)
            {
                var g = ProcMesh.Prim(PrimitiveType.Cylinder, "Rung", Ladder, Vector3.Lerp(bot, top, i / (float)n), new Vector3(0.05f, 0.3f, 0.05f), rung, null, false);
                g.transform.localRotation = Quaternion.LookRotation(OutL) * Quaternion.Euler(0, 0, 90);
            }
        }

        /// <summary>Where you stand after climbing down the ladder (on the ground).</summary>
        public Vector3 LadderFoot { get { var w = transform.TransformPoint(ladderFootL); return MarsWorld.G(w.x, w.z, 0.05f); } }
        /// <summary>The way the door faces, in the world (flat).</summary>
        public Vector3 OutW { get { var o = transform.TransformDirection(OutL); o.y = 0; return o.normalized; } }

        public void SetLegs(float k) { for (int i = 0; i < 4; i++) if (Legs[i]) Legs[i].localRotation = Quaternion.Slerp(legIn[i], legOut[i], Mathf.Clamp01(k)); }
        public void SetDoor(float k) { if (Door) Door.localRotation = Quaternion.Slerp(doorShut, doorOpen, Mathf.Clamp01(k)); doorK = Mathf.Clamp01(k); }
        float doorK;
        /// <summary>After you climb out: when you are a few metres away (or after 8 seconds) the hatch swings shut with a hiss,
        /// so the dust stays out of the capsule.</summary>
        public void CloseAfterExit(PlayerController p) { StopCoroutine(nameof(CloseWhenAway)); StartCoroutine(CloseWhenAway(p)); }
        System.Collections.IEnumerator CloseWhenAway(PlayerController p)
        {
            float t = 0;
            while (p && t < 8f && (p.transform.position - LadderFoot).sqrMagnitude < 4.5f * 4.5f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);
            if (doorK <= 0.01f) yield break;
            Sfx.Play("whoosh", 0.35f, 0.6f);
            float from = doorK;
            for (float k = 0; k < 1; k += Time.deltaTime / 1.6f) { SetDoor(Mathf.Lerp(from, 0, Tween.EaseInOut(k))); yield return null; }
            SetDoor(0); SetDaylight(0);
            Sfx.Play("thud", 0.5f, 1.2f); Sfx.Play("click", 0.5f, 0.7f);
        }

        /// <summary>0 = cold heat shield, 1 = glowing hot (entry).</summary>
        public void SetGlow(float g)
        {
            bool on = g > 0.01f;
            for (int i = 0; i < shieldR.Count; i++) if (shieldR[i]) shieldR[i].sharedMaterials = on ? shieldGlow[i] : shieldMats[i];
            if (on) glow.SetColor("_EmissionColor", new Color(1f, 0.36f, 0.08f) * (g * 7f));
        }

        public Transform DropShield() { Shield.SetParent(transform.parent, true); return Shield; }
        void ResetShield() { Shield.SetParent(shieldHome, false); Shield.localPosition = shieldPos; Shield.localRotation = shieldRot; Shield.gameObject.SetActive(true); }

        /// <summary>Flying: legs folded, heat shield on, door shut, no ladder.</summary>
        public void Flight() { SetLegs(0); SetPanels(0); SetDoor(0); ResetShield(); Shield.gameObject.SetActive(false); SetGlow(0); Ladder.gameObject.SetActive(false); }

        /// <summary>Standing on Mars: legs out, no heat shield, ladder down, back on its spot.</summary>
        public void Landed()
        {
            transform.position = HomePos; transform.rotation = HomeRot;
            SetLegs(1); SetPanels(1); SetDoor(0); SetGlow(0); ResetShield(); Shield.gameObject.SetActive(false);
            Ladder.gameObject.SetActive(true);
            foreach (var p in Parts) if (p) p.gameObject.SetActive(false);
        }

        /// <summary>Stands the lander on the ground: the root goes up until no foot is under the terrain.</summary>
        public void Plant()
        {
            SetLegs(1);
            float y = -1e9f;
            foreach (var g in Legs)
            {
                if (!g) continue;
                var f = MeshPoint(g, Foot);
                y = Mathf.Max(y, MarsTerrain.H(f.x, f.z) - (f.y - transform.position.y));
            }
            if (y > -1e8f) transform.position = new Vector3(transform.position.x, y, transform.position.z);
            HomePos = transform.position; HomeRot = transform.rotation;
        }

        /// <summary>Solid hull and legs (not the door, so the open door never blocks anyone).</summary>
        public void AddColliders()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var t = mf.transform;
                if ((Door && t.IsChildOf(Door)) || (Shield && t.IsChildOf(Shield)) || t.IsChildOf(Ladder) || (Cabin && t.IsChildOf(Cabin))) continue;
                if (mf.GetComponent<Collider>() || !mf.sharedMesh) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            FitLadder();
        }

        /// <summary>Leans the ladder ON the hull: a ray from outside finds the real skin of the lander just under the door,
        /// and the ladder top touches it (it used to stand away from the lander).</summary>
        void FitLadder()
        {
            if (FromModel && modelLadder) return;
            Physics.SyncTransforms();
            float best = -1f;
            foreach (float dy in new[] { -0.12f, -0.3f, -0.5f })
            {
                var from = transform.TransformPoint(OutL * 9f + Vector3.up * (SillL.y + dy)); var dir = transform.TransformDirection(-OutL);
                foreach (var h in Physics.RaycastAll(from, dir, 9f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var t = h.collider.transform;
                    if (!t.IsChildOf(transform) || t.IsChildOf(Ladder) || (Door && t.IsChildOf(Door)) || Panels.Exists(q => t.IsChildOf(q)) || System.Array.Exists(Legs, g => g && t.IsChildOf(g))) continue;
                    float r = Vector3.Dot(L(h.point), OutL); if (r > best) best = r;
                }
            }
            Debug.Log("LADDER fit rim " + best.ToString("F2"));
            if (best > 0.3f) { bool on = Ladder.gameObject.activeSelf; BuildLadder(best + 0.06f); Ladder.gameObject.SetActive(on); }
        }

        /// <summary>The 3 parts that tear off during the landing. They sit INSIDE the hull (hidden: nothing sticks out of the
        /// lander on the trip) and only show when they burst out during the entry.</summary>
        public void AddParts()
        {
            string[] files = { C_Models.Has("part_nozzle") ? "part_nozzle" : "part_engine", C_Models.Has("part_pump") ? "part_pump" : "part_none", "part_computer" };
            float[] ang = { 180f, 128f, 232f };
            var colors = new[] { new Color(0.35f, 0.35f, 0.38f), new Color(0.85f, 0.55f, 0.15f), new Color(0.2f, 0.45f, 0.85f) };
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0, ang[i], 0) * OutL;
                Vector3 at = dir * 1.85f + Vector3.up * 2.75f;
                var g = C_Models.Spawn(files[i], transform, transform.TransformPoint(at), 0.8f * transform.lossyScale.x);
                if (!g)
                {
                    g = new GameObject(files[i]); g.transform.SetParent(transform, false);
                    var shape = i == 0 ? PrimitiveType.Cylinder : i == 1 ? PrimitiveType.Sphere : PrimitiveType.Cube;
                    ProcMesh.Prim(shape, "Shape", g.transform, new Vector3(0, 0.3f, 0), Vector3.one * 0.55f, R.Lit(colors[i], 0.5f, 0.5f), null, false);
                }
                g.transform.localPosition = at; g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                Parts.Add(g.transform); g.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ the cabin (only seen at the start)
        /// <summary>Kept in the lander's own space, because the lander moves (the cabin is built while it is still landing).</summary>
        public Vector3 SeatL, HatchL; public float YawOut;
        public Vector3 SeatW => transform.TransformPoint(SeatL);
        public Vector3 HatchW => transform.TransformPoint(HatchL);
        Transform innerHatch, daylight; Quaternion innerShut; Material daylightMat;
        /// <summary>0..1: the glow of the open hatch.</summary>
        public void SetDaylight(float k)
        {
            if (!daylight) return;
            daylight.gameObject.SetActive(k > 0.01f);
            daylightMat.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.58f) * (Mathf.Clamp01(k) * 1.1f)); // soft Mars daylight, not a white glare
        }

        public void ShowCabin(bool on)
        {
            if (on && !Cabin) BuildCabin();
            if (Cabin) Cabin.gameObject.SetActive(on);
            if (!HasCockpit) return;
            // the cockpit is bigger than the cone-shaped hull: hide the outside of the lander while you are in it
            if (on && hidden.Count == 0)
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    if (r.enabled && !r.transform.IsChildOf(Cabin)) { r.enabled = false; hidden.Add(r); }
            if (!on) { foreach (var r in hidden) if (r) r.enabled = true; hidden.Clear(); }
        }
        readonly List<Renderer> hidden = new List<Renderer>();

        // ------------------------------------------------------------------ the COCKPIT (the team's model: Paid/Models/cockpit.glb)
        /// <summary>True when the cabin is the cockpit model: big windows in front (they look at the base), the exit door behind the pilot seat.</summary>
        public bool HasCockpit;
        /// <summary>Eye height above SeatW in the pilot seat.</summary>
        public float SeatEye = 1.12f;
        /// <summary>In the lander's own space (it moves while landing): the pilot's eye, and the middle of the exit door.</summary>
        public Vector3 EyeL, DoorMidL;
        Transform cockpitDoor; Vector3 doorShutL, doorOpenL;
        /// <summary>The pilot's eye in the world, and which way the windows look (flat).</summary>
        public Vector3 EyeW => transform.TransformPoint(EyeL);
        public Vector3 DoorMidW => transform.TransformPoint(DoorMidL);
        Vector3 winL; // which way the windows look (in the lander's space): from the exit door, over the pilot seat
        public Vector3 WindowsW { get { var d = transform.TransformDirection(winL.sqrMagnitude > 0.01f ? winL : OutL); d.y = 0; return d.normalized; } }

        bool BuildCockpit(GameObject prefab)
        {
            Cabin = new GameObject("Cabin").transform; Cabin.SetParent(transform, false);
            Cabin.localScale = Vector3.one / Mathf.Max(0.01f, transform.lossyScale.x); // the room keeps its real size (4 x 2.6 x 4.5 m)
            var m = Instantiate(prefab, Cabin); m.name = "Cockpit";
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
            foreach (var c in m.GetComponentsInChildren<Camera>(true)) Destroy(c);          // the model's own preview cameras
            foreach (var a in m.GetComponentsInChildren<AudioListener>(true)) Destroy(a);
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var a in m.GetComponentsInChildren<Animation>(true)) Destroy(a);        // we slide the door ourselves
            foreach (var a in m.GetComponentsInChildren<Animator>(true)) Destroy(a);
            Transform door = null, eye = null;
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLowerInvariant();
                if (!door && n.Contains("sliding exit door")) door = t;
                else if (!eye && n.Trim() == "pilot seat") eye = t;                         // the model's pilot camera point
            }
            if (!door) { Destroy(Cabin.gameObject); Cabin = null; return false; }
            // turn the room: the EXIT DOOR is on the hatch side of the lander (where the ladder goes down), so you walk out
            // the same side you then climb down; the windows look the other way, out of the back of the lander
            var dl = Cabin.InverseTransformPoint(door.position); dl.y = 0;
            Cabin.localRotation = Quaternion.LookRotation(OutL) * Quaternion.Inverse(Quaternion.LookRotation(dl.normalized));
            // the floor where the old cabin floor was (a little under the outer door sill)
            float minY = float.MaxValue; foreach (var r in m.GetComponentsInChildren<Renderer>()) minY = Mathf.Min(minY, L(r.bounds.min).y);
            Cabin.localPosition += Vector3.up * (SillL.y - 0.3f - minY);
            cockpitDoor = door; doorShutL = door.localPosition; doorOpenL = doorShutL + new Vector3(-1.24f, 0, 0); // slides sideways into the wall (the model's own open animation)
            var eyeW = eye ? eye.position : Cabin.TransformPoint(new Vector3(0, 1.46f, 0.45f));
            EyeL = L(eyeW);
            var floorW = transform.TransformPoint(new Vector3(EyeL.x, SillL.y - 0.3f, EyeL.z));
            SeatL = L(floorW); SeatEye = eyeW.y - floorW.y; HatchL = L(door.position + Vector3.up * 1.1f); DoorMidL = HatchL;
            winL = EyeL - HatchL; winL.y = 0; winL = winL.sqrMagnitude > 1e-4f ? winL.normalized : -OutL; // the door is behind you, the windows in front
            var wdir = WindowsW; YawOut = Mathf.Atan2(wdir.x, wdir.z) * Mathf.Rad2Deg;
            // the hull is hidden while you sit here, so the cockpit's own walls make the shade: sunlight comes in through the windows
            foreach (var r in Cabin.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            foreach (var l in Cabin.GetComponentsInChildren<Light>()) { l.shadows = LightShadows.None; l.range = Mathf.Min(l.range, 5.5f); }
            HasCockpit = true;
            return true;
        }
        /// <summary>0 = the exit door shut, 1 = slid open.</summary>
        public void SetCockpitDoor(float k) { if (cockpitDoor) cockpitDoor.localPosition = Vector3.Lerp(doorShutL, doorOpenL, Mathf.Clamp01(k)); }
        public void SetInnerHatch(float k) { if (innerHatch) innerHatch.localRotation = innerShut * Quaternion.Euler(0, 100f * Mathf.Clamp01(k), 0); }

        GameObject Box(string n, Vector3 p, Vector3 s, Material m, float yaw = 0) => ProcMesh.Prim(PrimitiveType.Cube, n, Cabin, p, s, m, new Vector3(0, yaw, 0), false);

        void BuildCabin()
        {
            var ck = C_Models.Prefab("cockpit");
            if (ck && BuildCockpit(ck)) return;
            Cabin = new GameObject("Cabin").transform; Cabin.SetParent(transform, false);
            Cabin.localRotation = Quaternion.LookRotation(OutL);
            // small enough to stay inside the cone-shaped hull
            float floor = SillL.y - 0.3f, h = 2.0f;
            float A = Mathf.Clamp(new Vector2(DoorL.x, DoorL.z).magnitude - 0.6f, 1.05f, 1.2f);
            var wall = R.Lit(new Color(0.8f, 0.82f, 0.85f), 0.35f, 0.1f);
            var trim = R.Lit(new Color(0.28f, 0.3f, 0.34f), 0.5f, 0.6f);
            var floorM = R.Lit(new Color(0.2f, 0.21f, 0.23f), 0.3f, 0.4f);
            var yellow = R.Lit(new Color(0.95f, 0.75f, 0.1f), 0.4f, 0.2f);
            float w = 2 * A * Mathf.Tan(22.5f * Mathf.Deg2Rad) + 0.05f;
            float openW = Mathf.Min(0.9f, w - 0.16f), openH = 1.42f, openB = 0.3f, zW = A + 0.04f;
            for (int i = 1; i < 8; i++)
            {
                float a = i * 45f;
                Box("Wall", Quaternion.Euler(0, a, 0) * Vector3.forward * zW + Vector3.up * (floor + h / 2), new Vector3(w, h, 0.08f), wall, a);
                // a dark stripe of handrail along every wall
                Box("Rail", Quaternion.Euler(0, a, 0) * Vector3.forward * (zW - 0.07f) + Vector3.up * (floor + 1.55f), new Vector3(w * 0.8f, 0.05f, 0.05f), trim, a);
            }
            // the hatch wall: a frame around the opening
            float sideW = (w - openW) / 2, topH = h - openB - openH;
            Box("WallL", new Vector3(-(openW + sideW) / 2, floor + h / 2, zW), new Vector3(sideW, h, 0.08f), wall);
            Box("WallR", new Vector3((openW + sideW) / 2, floor + h / 2, zW), new Vector3(sideW, h, 0.08f), wall);
            Box("WallB", new Vector3(0, floor + openB / 2, zW), new Vector3(openW, openB, 0.08f), wall);
            Box("WallT", new Vector3(0, floor + openB + openH + topH / 2, zW), new Vector3(openW, topH, 0.08f), wall);
            // yellow safety frame around the hatch
            Box("FrameL", new Vector3(-openW / 2 - 0.03f, floor + openB + openH / 2, zW - 0.05f), new Vector3(0.06f, openH + 0.12f, 0.03f), yellow);
            Box("FrameR", new Vector3(openW / 2 + 0.03f, floor + openB + openH / 2, zW - 0.05f), new Vector3(0.06f, openH + 0.12f, 0.03f), yellow);
            Box("FrameT", new Vector3(0, floor + openB + openH + 0.03f, zW - 0.05f), new Vector3(openW + 0.12f, 0.06f, 0.03f), yellow);
            // a short tunnel from the opening to the outer door
            float zD = new Vector2(DoorL.x, DoorL.z).magnitude + 0.08f, d = zD - zW;
            if (d > 0.04f)
            {
                float zc = (zW + zD) / 2;
                Box("TunnelL", new Vector3(-openW / 2 - 0.03f, floor + openB + openH / 2, zc), new Vector3(0.06f, openH + 0.1f, d), trim);
                Box("TunnelR", new Vector3(openW / 2 + 0.03f, floor + openB + openH / 2, zc), new Vector3(0.06f, openH + 0.1f, d), trim);
                Box("TunnelT", new Vector3(0, floor + openB + openH + 0.03f, zc), new Vector3(openW + 0.1f, 0.06f, d), trim);
                Box("TunnelB", new Vector3(0, floor + openB - 0.03f, zc), new Vector3(openW + 0.1f, 0.06f, d), trim);
            }
            // bright Mars daylight at the end of the tunnel (seen when both doors are open)
            daylightMat = R.Emissive(new Color(0.95f, 0.75f, 0.55f), Color.black);
            daylight = Box("Daylight", new Vector3(0, floor + openB + openH / 2, zW + 0.12f), new Vector3(openW + 0.1f, openH + 0.1f, 0.02f), daylightMat).transform;
            daylight.gameObject.SetActive(false);
            float disk = 2 * A + 0.4f;
            ProcMesh.Prim(PrimitiveType.Cylinder, "Floor", Cabin, new Vector3(0, floor - 0.02f, 0), new Vector3(disk, 0.02f, disk), floorM, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Ceiling", Cabin, new Vector3(0, floor + h + 0.02f, 0), new Vector3(disk, 0.02f, disk), wall, null, false);
            Box("CeilingLight", new Vector3(0, floor + h - 0.02f, -0.2f), new Vector3(0.9f, 0.03f, 0.28f), R.Emissive(Color.white, new Color(0.9f, 0.95f, 1f) * 2.2f));
            // consoles with glowing screens and blinking lights on both sides
            var screens = new[] { new Color(0.1f, 0.6f, 1f), new Color(0.2f, 1f, 0.55f), new Color(1f, 0.6f, 0.15f), new Color(0.1f, 0.6f, 1f) };
            float[] angs = { -90f, 90f, -135f, 135f };
            for (int i = 0; i < 4; i++)
            {
                float a = angs[i]; var q = Quaternion.Euler(0, a, 0);
                Box("Console", q * Vector3.forward * (A - 0.16f) + Vector3.up * (floor + 0.85f), new Vector3(w * 0.75f, 0.42f, 0.3f), trim, a);
                var scr = Box("Screen", q * Vector3.forward * (A - 0.02f) + Vector3.up * (floor + 1.3f), new Vector3(w * 0.62f, 0.4f, 0.02f), R.Emissive(Color.black, screens[i] * 1.5f), a);
                scr.transform.localRotation = Quaternion.Euler(0, a, 0);
                for (int j = 0; j < 4; j++)
                {
                    var led = Box("Led", q * (Vector3.forward * (A - 0.32f) + Vector3.right * ((j - 1.5f) * 0.13f)) + Vector3.up * (floor + 1.07f), Vector3.one * 0.035f, null, a);
                    var lm = R.Emissive(Color.black, Color.black); led.GetComponent<Renderer>().sharedMaterial = lm;
                    var bl = led.AddComponent<D_Blink>(); bl.M = lm; bl.On = (j % 2 == 0 ? new Color(0.2f, 1f, 0.3f) : new Color(1f, 0.25f, 0.15f)) * 3f; bl.Rate = 0.7f + 0.37f * j + i * 0.21f; bl.Phase = j * 0.31f;
                }
            }
            // two crew seats beside yours
            foreach (float sx in new[] { -0.68f, 0.68f })
            {
                var at = new Vector3(sx, floor, -0.45f);
                var chair = C_Models.Spawn("habitat_chair", Cabin, Cabin.TransformPoint(at), 0.85f, Cabin.eulerAngles.y);
                if (!chair)
                {
                    Box("Seat", at + Vector3.up * 0.45f, new Vector3(0.5f, 0.1f, 0.5f), trim);
                    Box("Back", at + new Vector3(0, 0.85f, -0.25f), new Vector3(0.5f, 0.8f, 0.08f), trim);
                }
            }
            // the inner hatch, hinged on its left side; it swings in toward you
            innerHatch = new GameObject("InnerHatch").transform; innerHatch.SetParent(Cabin, false);
            innerHatch.localPosition = new Vector3(-openW / 2, floor + openB, zW - 0.07f); innerShut = innerHatch.localRotation;
            var hatchM = R.Lit(new Color(0.62f, 0.65f, 0.7f), 0.5f, 0.6f);
            ProcMesh.Prim(PrimitiveType.Cube, "Panel", innerHatch, new Vector3(openW / 2, openH / 2, 0), new Vector3(openW - 0.02f, openH - 0.02f, 0.07f), hatchM, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Wheel", innerHatch, new Vector3(openW / 2, openH * 0.48f, -0.06f), new Vector3(0.38f, 0.025f, 0.38f), trim, new Vector3(90, 0, 0), false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Window", innerHatch, new Vector3(openW / 2, openH * 0.8f, -0.04f), new Vector3(0.24f, 0.01f, 0.24f), R.Emissive(new Color(0.4f, 0.25f, 0.18f), new Color(1f, 0.55f, 0.3f) * 1.2f), new Vector3(90, 0, 0), false);
            var lamp = Box("HatchLamp", new Vector3(openW / 2 + 0.18f, floor + openB + openH * 0.85f, zW - 0.06f), new Vector3(0.07f, 0.07f, 0.04f), null);
            var lmat = R.Emissive(Color.black, Color.black); lamp.GetComponent<Renderer>().sharedMaterial = lmat;
            var lb = lamp.AddComponent<D_Blink>(); lb.M = lmat; lb.On = new Color(0.2f, 1f, 0.35f) * 4f; lb.Rate = 1.1f;
            var label = MarsWorld.World3DText(Cabin, new Vector3(0, floor + openB + openH + 0.15f, zW - 0.07f), "HATCH", 1.4f, new Color(1f, 0.85f, 0.3f));
            label.transform.localRotation = Quaternion.identity;
            var light = new GameObject("CabinLight").AddComponent<Light>(); light.transform.SetParent(Cabin, false);
            light.transform.localPosition = new Vector3(0, floor + h - 0.35f, -0.2f); light.type = LightType.Point; light.range = 4.5f; light.intensity = 2.2f;
            light.color = new Color(0.82f, 0.9f, 1f); light.shadows = LightShadows.None;
            foreach (var r in Cabin.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            SeatL = L(Cabin.TransformPoint(new Vector3(0, floor + 0.02f, -0.45f)));
            HatchL = L(Cabin.TransformPoint(new Vector3(0, floor + openB + openH * 0.55f, zW)));
            YawOut = Cabin.eulerAngles.y;
        }
    }

    /// <summary>A small light that blinks on and off.</summary>
    public class D_Blink : MonoBehaviour
    {
        public Material M; public Color On; public float Rate = 1.5f, Phase;
        void Update() { if (M) M.SetColor("_EmissionColor", Mathf.Repeat(Time.time * Rate + Phase, 1f) < 0.5f ? On : On * 0.05f); }
    }
}
