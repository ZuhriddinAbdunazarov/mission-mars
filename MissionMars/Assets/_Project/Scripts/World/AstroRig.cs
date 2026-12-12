using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The astronaut model (Jungle Jim, CC-BY: Assets/Paid/Resources/Paid/AstronautJJ.fbx) with a human skeleton:
    /// the Blender-rigged copy (AstronautRig.fbx) if it is there, else a skeleton made in code. EVERY motion is made here in code,
    /// no motion-capture files: standing and breathing, walking, running, the 2-second Mars jump,
    /// landing, sitting down on a chair and standing up, eating and waving hello.
    /// Running keeps the boots on the ground and the arms down; only a real jump floats (Mars gravity is 38% of Earth's).</summary>
    public class AstroRig : MonoBehaviour
    {
        /// <summary>0 = standing, 1 = walking.</summary>
        public float Walk;
        /// <summary>0 = walking, 1 = running (the Mars lope).</summary>
        public float Run;
        /// <summary>0 = on the ground, 1 = in the air.</summary>
        public float Air;
        /// <summary>Set to 1 when landing: the knees bend to soak up the landing, then it fades.</summary>
        public float Land;
        /// <summary>Speed over the ground in metres per second (the steps match it, so the boots don't slide). Below 0: worked out from Walk and Run.</summary>
        public float Speed = -1;
        /// <summary>How high (metres) the Mars lope lifts the body off the ground right now (0 when standing or walking).</summary>
        public float Lift;
        /// <summary>How far (metres) the soles of the boots are above this object's origin (the ground): whoever places the body
        /// moves it down by this much, so the boots always stand ON the sand.</summary>
        public float SoleHeight;
        bool soleInit;
        void MeasureSoles()
        {
            if (!Human) return;
            float s = transform.lossyScale.y;
            float ankle = PAnkle.y * s, toe = PToes.y * s; // how high the ankle and the toe joints are above the sole
            float sole = float.MaxValue;
            foreach (int side in new[] { -1, 1 })
            {
                var ft = bones[Leg(side, 2)]; var tt = bones[Leg(side, 3)];
                if (ft) sole = Mathf.Min(sole, ft.position.y - ankle);
                if (tt) sole = Mathf.Min(sole, tt.position.y - toe);
            }
            if (sole == float.MaxValue) return;
            float h = sole - transform.position.y - Lift;
            if (Air > 0.1f && soleInit) return; // in a jump the legs tuck up: keep the standing value
            SoleHeight = soleInit ? Mathf.Lerp(SoleHeight, h, 1 - Mathf.Exp(-12f * Time.deltaTime)) : h; soleInit = true;
        }
        /// <summary>True when the body has a skeleton that moves.</summary>
        public bool Human => bones != null && rest != null && !frozen;
        /// <summary>Stops all motion: the astronaut stays like a statue.</summary>
        public void Freeze() { frozen = true; }
        bool frozen;

        const string ModelName = "P_AstronautJJ", RiggedName = "P_AstronautRig";
        public static bool HasModel => R.Model(ModelName);

        /// <summary>A standing astronaut on the ground at groundPos, facing yaw, about height metres tall.
        /// still = an empty suit (in the locker): no skeleton, nothing moves.</summary>
        public static GameObject Spawn(Vector3 groundPos, float yaw, float height, Transform parent, bool still = false)
        {
            var prefab = R.Model(ModelName);
            if (!prefab)
            {   // fallback: the NASA astronaut (no walking)
                var old = Util.PlaceUpright("Astronaut", groundPos, height, parent);
                old.transform.rotation = Quaternion.Euler(0, yaw, 0); Object.Destroy(old.GetComponent<BoxCollider>());
                return old;
            }
            var root = new GameObject("Astronaut"); if (parent) root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(groundPos, Quaternion.Euler(0, yaw, 0));
            // the same astronaut with a REAL skeleton and smooth skin weights made in Blender (Tools/blender/rig_astronaut.py), if it is there
            var rigged = still ? null : R.Model(RiggedName);
            var inst = Object.Instantiate(rigged ? rigged : prefab, root.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            var rig = root.AddComponent<AstroRig>();
            if (still) rig.frozen = true;
            else if (!(rigged && rig.UseRigged(inst.transform, prefab))) rig.BuildHuman(inst.transform);
            root.transform.localScale = Vector3.one * height; // the model is 1 unit tall, feet at 0
            if (rig.bones != null) rig.CaptureRest();
            WhiteSuit(root);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return root;
        }

        /// <summary>The spacesuit is WHITE (like real NASA suits), not the model's warm ivory: the cloth and the hard shell parts.</summary>
        static readonly Dictionary<Material, Material> whiteMats = new Dictionary<Material, Material>();
        static void WhiteSuit(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (!m) continue;
                    bool cloth = m.name.Contains("Suit -"), shell = m.name.Contains("Shell -");
                    if (!cloth && !shell) continue;
                    if (!whiteMats.TryGetValue(m, out var w) || !w)
                    {
                        w = new Material(m) { name = m.name + " (white)" };
                        var c = cloth ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.95f, 0.95f, 0.96f);
                        if (w.HasProperty("_BaseColor")) w.SetColor("_BaseColor", c);
                        if (w.HasProperty("_Color")) w.SetColor("_Color", c);
                        whiteMats[m] = w;
                    }
                    ms[i] = w; changed = true;
                }
                if (changed) r.sharedMaterials = ms;
            }
        }

        /// <summary>Mars dust on the player's suit after the dust storm (0 = clean, 1 = dusty). The player's body follows this.</summary>
        public static float PlayerDust;
        Material dustMat; float dustNow = -1;
        public float Dust
        {
            get => Mathf.Max(0, dustNow);
            set { if (!dustMat || Mathf.Approximately(value, dustNow)) return; dustNow = value; dustMat.SetFloat("_Amount", value); }
        }

        // ================================================================== the skeleton
        // model space of the file (1 unit tall, facing +Z, +X = the astronaut's right, feet at y = 0), measured from the mesh
        static readonly Vector3 PHips = new Vector3(0, 0.50f, 0.04f), PSpine = new Vector3(0, 0.57f, 0.04f), PChest = new Vector3(0, 0.66f, 0.04f),
            PNeck = new Vector3(0, 0.80f, 0.03f), PHead = new Vector3(0, 0.85f, 0.04f), PTop = new Vector3(0, 1.0f, 0.04f);
        // right side; the left side is the mirror (x -> -x)
        static readonly Vector3 PShoulder = new Vector3(0.06f, 0.74f, 0.04f), PUpperArm = new Vector3(0.19f, 0.735f, 0.045f), PElbow = new Vector3(0.245f, 0.625f, 0.075f),
            PWrist = new Vector3(0.29f, 0.52f, 0.11f), PHandTip = new Vector3(0.325f, 0.43f, 0.125f),
            PHip = new Vector3(0.085f, 0.47f, 0.04f), PKnee = new Vector3(0.10f, 0.27f, 0.06f), PAnkle = new Vector3(0.115f, 0.08f, 0.035f),
            PToes = new Vector3(0.125f, 0.02f, 0.12f), PToeTip = new Vector3(0.128f, 0.01f, 0.16f);
        static Vector3 M(Vector3 p, int side) => new Vector3(p.x * side, p.y, p.z);

        // bone order (a parent always comes before its children)
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, N = 21;
        static readonly string[] BoneNames = {
            "Hips", "Spine", "Chest", "Neck", "Head",
            "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
            "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes" };
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 2, 9, 10, 11, 0, 13, 14, 15, 0, 17, 18, 19 };
        static int Arm(int side, int k) => (side < 0 ? 5 : 9) + k;   // k: 0 shoulder, 1 upper, 2 lower, 3 hand
        static int Leg(int side, int k) => (side < 0 ? 13 : 17) + k; // k: 0 upper, 1 lower, 2 foot, 3 toes

        Transform[] bones;
        struct Seg { public int bone; public Vector3 a, b; }
        Seg[] torsoSegs; Seg[][] armSegs, legSegs; // [0] left, [1] right
        /// <summary>The hips bone (seats line the body up with the chair by it).</summary>
        public Transform HipsBone => bones != null && bones.Length > 0 ? bones[Hips] : transform.Find("Hips");

        /// <summary>A skeleton made in code, with skin weights worked out from the distance to each bone.</summary>
        void BuildHuman(Transform model)
        {
            bones = new Transform[BoneNames.Length];
            Transform B(int i, Vector3 at, Transform parent)
            {
                var t = new GameObject(BoneNames[i]).transform; t.SetParent(parent, false);
                t.position = transform.TransformPoint(at); t.rotation = transform.rotation; bones[i] = t; return t;
            }
            var hips = B(Hips, PHips, transform); var spine = B(Spine, PSpine, hips); var chest = B(Chest, PChest, spine);
            var neck = B(Neck, PNeck, chest); B(Head, PHead, neck);
            foreach (int s in new[] { -1, 1 })
            {
                var sh = B(Arm(s, 0), M(PShoulder, s), chest); var ua = B(Arm(s, 1), M(PUpperArm, s), sh);
                var la = B(Arm(s, 2), M(PElbow, s), ua); B(Arm(s, 3), M(PWrist, s), la);
                var ul = B(Leg(s, 0), M(PHip, s), hips); var ll = B(Leg(s, 1), M(PKnee, s), ul);
                var ft = B(Leg(s, 2), M(PAnkle, s), ll); B(Leg(s, 3), M(PToes, s), ft);
            }
            Seg S(int b, Vector3 a, Vector3 c) => new Seg { bone = b, a = a, b = c };
            torsoSegs = new[] { S(Hips, PHips, PSpine), S(Spine, PSpine, PChest), S(Chest, PChest, PNeck), S(Neck, PNeck, PHead), S(Head, PHead, PTop) };
            armSegs = new Seg[2][]; legSegs = new Seg[2][];
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? -1 : 1;
                armSegs[k] = new[] { S(Arm(s, 1), M(PUpperArm, s), M(PElbow, s)), S(Arm(s, 2), M(PElbow, s), M(PWrist, s)), S(Arm(s, 3), M(PWrist, s), M(PHandTip, s)) };
                legSegs[k] = new[] { S(Leg(s, 0), M(PHip, s), M(PKnee, s)), S(Leg(s, 1), M(PKnee, s), M(PAnkle, s)), S(Leg(s, 2), M(PAnkle, s), M(PToes, s)), S(Leg(s, 3), M(PToes, s), M(PToeTip, s)) };
            }
            Skin(model);
        }

        /// <summary>The Blender-rigged astronaut: same bone names and joint spots as BuildHuman, but real smooth skin weights.
        /// Scaled to 1 unit tall with the feet at 0 (like the plain model), its colours taken from the plain model. False = not usable.</summary>
        bool UseRigged(Transform model, GameObject plain)
        {
            var found = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            bones = new Transform[BoneNames.Length];
            for (int i = 0; i < BoneNames.Length; i++) if (!found.TryGetValue(BoneNames[i], out bones[i])) { Debug.LogWarning("[AstroRig] rigged model has no bone " + BoneNames[i]); bones = null; return false; }
            foreach (var an in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an); // every motion is made in code
            // 1 unit tall, feet at 0
            var b = Util.Bounds(model.gameObject); float h = Mathf.Max(0.01f, b.size.y);
            model.localScale = Vector3.one / h; b = Util.Bounds(model.gameObject);
            model.position += Vector3.up * (transform.position.y - b.min.y);
            // the colours: the plain model's materials, by name (else in order)
            if (plain)
            {
                var mats = new Dictionary<string, Material>(); var list = new List<Material>();
                foreach (var r in plain.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) { if (!mats.ContainsKey(m.name)) mats[m.name] = m; list.Add(m); }
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var ms = smr.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) { var n = ms[i] ? ms[i].name.Replace(" (Instance)", "") : ""; if (mats.TryGetValue(n, out var m)) ms[i] = m; else if (i < list.Count) ms[i] = list[i]; }
                    smr.sharedMaterials = ms; smr.updateWhenOffscreen = true; smr.quality = SkinQuality.Bone4;
                }
            }
            StiffHands(model);
            return true;
        }

        /// <summary>The gloves are SOLID: every point of a glove moves only with its hand bone. (Blender's automatic weights
        /// tied bits of the glove to the hips and thighs, which the hands hang next to, so a raised hand stretched like jelly.)
        /// Everything from just before the wrist to the fingertips is ONE piece: the bits of white sleeve inside it are painted
        /// with the glove's black rubber, and the sleeve ends cleanly at the cuff (the points on that line are doubled, so the
        /// glove can turn in the cuff without tearing the sleeve). The arm gets a short, real bend at the elbow.</summary>
        void StiffHands(Transform model)
        {
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh; if (!mesh) continue;
                if (!mesh.isReadable) { Debug.LogWarning("[AstroRig] the rigged mesh is not readable: the gloves stay soft"); continue; }
                var bs = smr.bones; var bind = mesh.bindposes; var vs = mesh.vertices; var ws = mesh.boneWeights;
                if (ws.Length != vs.Length) continue;
                int n = vs.Length;
                // which part each material is: the black rubber glove (where the white bits go) and the dark parts that stay as they are
                var mats = smr.sharedMaterials; int rubber = -1; var dark = new bool[mesh.subMeshCount];
                string names = "";
                for (int k = 0; k < mesh.subMeshCount && k < mats.Length; k++)
                {
                    string nm = mats[k] ? mats[k].name : ""; names += k + ":" + nm + " ";
                    if (nm.Contains("Rubber") || nm.StartsWith("04")) rubber = k;
                    dark[k] = nm.Contains("Rubber") || nm.Contains("Recesses") || nm.Contains("Gunmetal") || nm.Contains("Hardware") || nm.Contains("Harness")
                              || nm.StartsWith("04") || nm.StartsWith("05") || nm.StartsWith("06") || nm.StartsWith("13") || nm.StartsWith("14");
                }
                // ---- 1. every point: in a hand (from just before the wrist) or not; the arms get a real elbow
                var handOf = new int[n]; var laOf = new int[n]; var tN = new float[n]; for (int i = 0; i < n; i++) { handOf[i] = -1; laOf[i] = -1; tN[i] = -99f; }
                var keepColour = new bool[mesh.subMeshCount];
                for (int k = 0; k < mesh.subMeshCount && k < mats.Length; k++) { string nm = mats[k] ? mats[k].name : ""; keepColour[k] = nm.Contains("orange") || nm.Contains("Insignia") || nm.Contains("Badge"); }
                int clean = 0;
                foreach (int sd in new[] { -1, 1 })
                {
                    int ua = System.Array.IndexOf(bs, bones[Arm(sd, 1)]), la = System.Array.IndexOf(bs, bones[Arm(sd, 2)]), hd = System.Array.IndexOf(bs, bones[Arm(sd, 3)]);
                    if (la < 0 || hd < 0) continue;
                    Vector3 E = bind[la].inverse.GetColumn(3), W = bind[hd].inverse.GetColumn(3);
                    float L = (W - E).magnitude; if (L < 1e-5f) continue; var d = (W - E) / L;
                    Vector3 Sh = ua >= 0 ? (Vector3)bind[ua].inverse.GetColumn(3) : E - d * L; float Lu = Mathf.Max(1e-5f, (E - Sh).magnitude); var du = (E - Sh) / Lu;
                    float SegDist(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; float k = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude); return (p - (a + ab * k)).magnitude; }
                    for (int i = 0; i < n; i++)
                    {
                        var w = ws[i];
                        float armW = Wt(w, ua) + Wt(w, la) + Wt(w, hd);
                        if (armW < 0.2f) continue;                       // not this arm
                        var v = vs[i] - W; float t = Vector3.Dot(v, d), rad = (v - t * d).magnitude;
                        if (rad < 0.6f * L) tN[i] = t / L;
                        if (t > -0.2f * L && t < 1.15f * L && rad < 0.6f * L) { handOf[i] = hd; laOf[i] = la; ws[i] = new BoneWeight { boneIndex0 = hd, weight0 = 1 }; }
                        else if (t > -0.45f * L && t < 0 && rad < 0.6f * L)
                        {   // the cuff: a short soft piece between forearm and glove, so they bend as ONE (no crack at the wrist)
                            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.45f * L, -0.2f * L, t));
                            ws[i] = new BoneWeight { boneIndex0 = hd, weight0 = k, boneIndex1 = la, weight1 = 1 - k };
                            clean++;
                        }
                        else if (ua >= 0 && Vector3.Dot(vs[i] - Sh, du) > 0.4f * Lu && Mathf.Min(SegDist(vs[i], Sh, E), SegDist(vs[i], E, W)) < 0.6f * L)
                        {   // upper arm and forearm: they share a point only within a hand's width of the elbow
                            float te = Vector3.Dot(vs[i] - E, d), k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.1f * L, 0.1f * L, te));
                            ws[i] = new BoneWeight { boneIndex0 = la, weight0 = k, boneIndex1 = ua, weight1 = 1 - k };
                            clean++;
                        }
                        if (handOf[i] < 0) laOf[i] = la;
                    }
                }
                // ---- 2. every triangle: part of the glove piece (its middle is past the cuff line) or part of the sleeve
                var P = new List<Vector3>(vs); var Nn = new List<Vector3>(); mesh.GetNormals(Nn); var T4 = new List<Vector4>(); mesh.GetTangents(T4);
                var U0 = new List<Vector2>(); mesh.GetUVs(0, U0); var U1 = new List<Vector2>(); mesh.GetUVs(1, U1); var C = new List<Color>(); mesh.GetColors(C);
                var BW = new List<BoneWeight>(ws);
                var dupHand = new Dictionary<int, int>(); var dupArm = new Dictionary<int, int>();
                int Dup(int i, bool hand)
                {
                    var map = hand ? dupHand : dupArm; if (map.TryGetValue(i, out int j)) return j;
                    j = P.Count; P.Add(P[i]); if (Nn.Count > 0) Nn.Add(Nn[i]); if (T4.Count > 0) T4.Add(T4[i]); if (U0.Count > 0) U0.Add(U0[i]); if (U1.Count > 0) U1.Add(U1[i]); if (C.Count > 0) C.Add(C[i]);
                    BW.Add(hand ? new BoneWeight { boneIndex0 = handOf[i] >= 0 ? handOf[i] : 0, weight0 = 1 } : new BoneWeight { boneIndex0 = Mathf.Max(0, laOf[i]), weight0 = 1 });
                    map[i] = j; return j;
                }
                var tris = new List<int>[mesh.subMeshCount]; for (int k = 0; k < tris.Length; k++) tris[k] = new List<int>();
                int glove = 0, painted = 0;
                for (int k = 0; k < mesh.subMeshCount; k++)
                {
                    var src = mesh.GetTriangles(k);
                    for (int q = 0; q < src.Length; q += 3)
                    {
                        int a0 = src[q], a1 = src[q + 1], a2 = src[q + 2];
                        int handVotes = (handOf[a0] >= 0 ? 1 : 0) + (handOf[a1] >= 0 ? 1 : 0) + (handOf[a2] >= 0 ? 1 : 0);
                        int hb = handOf[a0] >= 0 ? handOf[a0] : handOf[a1] >= 0 ? handOf[a1] : handOf[a2];
                        if (handVotes >= 2 && hb >= 0)
                        {   // the glove piece: all three corners move with the hand (a corner on the sleeve side gets its own copy)
                            int b0 = a0, b1 = a1, b2 = a2; // shared points: the glove and the cuff stay joined (the cuff bends softly)
                            int dst = k; if (k != rubber && rubber >= 0) { dst = rubber; painted++; } // the whole wrist piece (sleeve end, metal ring) in the glove's black rubber: one black glove
                            tris[dst].Add(b0); tris[dst].Add(b1); tris[dst].Add(b2); glove++;
                        }
                        else
                        {   // the sleeve: a corner that lies in the glove piece gets its own copy that stays with the forearm
                            int Keep(int i) => i;
                            // the sleeve's end (its metal ring and the white cloth next to it) is black like the glove: a long glove cuff
                            float tc = (tN[a0] + tN[a1] + tN[a2]) / 3f; int dst = k;
                            if (rubber >= 0 && k != rubber && !keepColour[k] && tc > -0.4f) { dst = rubber; painted++; }
                            tris[dst].Add(Keep(a0)); tris[dst].Add(Keep(a1)); tris[dst].Add(Keep(a2));
                        }
                    }
                }
                if (glove + clean == 0) continue;
                var copy = Object.Instantiate(mesh); copy.name = mesh.name + " (solid gloves)"; var fmt = copy.indexFormat;
                copy.Clear(); copy.indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : fmt;
                copy.SetVertices(P); if (Nn.Count == P.Count) copy.SetNormals(Nn); if (T4.Count == P.Count) copy.SetTangents(T4);
                if (U0.Count == P.Count) copy.SetUVs(0, U0); if (U1.Count == P.Count) copy.SetUVs(1, U1); if (C.Count == P.Count) copy.SetColors(C);
                // a dust layer over the whole suit (not the visor, screens or lamps): every point knows its place on the suit at rest
                var dustTris = new List<int>();
                for (int k = 0; k < tris.Length; k++)
                {
                    string nm = k < mats.Length && mats[k] ? mats[k].name : "";
                    if (nm.Contains("Visor") || nm.Contains("Displays") || nm.Contains("lamps")) continue;
                    dustTris.AddRange(tris[k]);
                }
                var dustTpl = R.Template("SuitDust");
                bool dusty = dustTpl && dustTris.Count > 0;
                if (dusty)
                {
                    // "up" in the mesh's own space (the file may store it on another axis): from the ankles to the head
                    Vector3 upAx = Vector3.up;
                    int hi = System.Array.IndexOf(bs, bones[Head]), fl = System.Array.IndexOf(bs, bones[Leg(-1, 2)]), fr = System.Array.IndexOf(bs, bones[Leg(1, 2)]);
                    if (hi >= 0 && fl >= 0 && fr >= 0)
                    {
                        Vector3 hp = bind[hi].inverse.GetColumn(3), ap = ((Vector3)bind[fl].inverse.GetColumn(3) + (Vector3)bind[fr].inverse.GetColumn(3)) * 0.5f;
                        if ((hp - ap).sqrMagnitude > 1e-10f) upAx = (hp - ap).normalized;
                    }
                    var toUp = Quaternion.FromToRotation(upAx, Vector3.up);
                    float y0 = float.MaxValue, y1 = float.MinValue; Vector3 cen = Vector3.zero;
                    foreach (var p in P) { var q = toUp * p; y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); cen += q; }
                    cen /= P.Count; float hgt = Mathf.Max(1e-5f, y1 - y0);
                    var rest = new List<Vector3>(P.Count); foreach (var p in P) { var q = toUp * p; rest.Add(new Vector3((q.x - cen.x) / hgt, (q.y - y0) / hgt, (q.z - cen.z) / hgt)); }
                    copy.SetUVs(2, rest);
                    Debug.Log($"[AstroRig] suit dust layer: {dustTris.Count / 3} triangles, up in the file = {upAx:F2}, height {hgt:0.###}");
                }
                copy.subMeshCount = tris.Length + (dusty ? 1 : 0);
                for (int k = 0; k < tris.Length; k++) copy.SetTriangles(tris[k], k);
                if (dusty) copy.SetTriangles(dustTris, tris.Length);
                copy.boneWeights = BW.ToArray(); copy.bindposes = bind;
                copy.RecalculateBounds();
                smr.sharedMesh = copy;
                if (dusty)
                {
                    dustMat = new Material(dustTpl) { name = "Suit dust" }; dustMat.SetFloat("_Amount", 0); dustNow = 0;
                    var mm = new List<Material>(smr.sharedMaterials);
                    while (mm.Count < tris.Length) mm.Add(mm.Count > 0 ? mm[mm.Count - 1] : null);
                    if (mm.Count > tris.Length) mm.RemoveRange(tris.Length, mm.Count - tris.Length);
                    mm.Add(dustMat); smr.sharedMaterials = mm.ToArray();
                }
                Debug.Log($"[AstroRig] solid gloves: {glove} glove triangles ({painted} white bits painted black, rubber part {rubber}), {dupHand.Count + dupArm.Count} cuff points doubled, {clean} arm points with a real elbow. Parts: {names}");
            }
        }
        static float Wt(BoneWeight w, int b)
        {
            if (b < 0) return 0; float s = 0;
            if (w.boneIndex0 == b) s += w.weight0; if (w.boneIndex1 == b) s += w.weight1; if (w.boneIndex2 == b) s += w.weight2; if (w.boneIndex3 == b) s += w.weight3;
            return s;
        }

        /// <summary>Which bones move this point (up to 4, smooth at the joints): the nearest limb pieces on the same side.</summary>
        BoneWeight WeighHuman(Vector3 p)
        {
            var acc = new Dictionary<int, float>();
            float ax = Mathf.Abs(p.x); int k = p.x < 0 ? 0 : 1;
            // arms: outside the body between the hands and the shoulders (soft blend into the chest at the shoulder)
            float armEdge = Mathf.Lerp(0.215f, 0.185f, Mathf.InverseLerp(0.45f, 0.78f, p.y));
            float arm = 0;
            if (p.y > 0.38f && p.y < 0.84f) { arm = Mathf.Clamp01((ax - (armEdge - 0.03f)) / 0.04f); if (p.y > 0.72f) arm *= Mathf.Clamp01((ax - 0.15f) / 0.08f); }
            // legs: below the hips, split left / right
            float leg = p.y < 0.5f ? Mathf.Clamp01((0.5f - p.y) / 0.07f) : 0;
            if (arm > 0) Near(armSegs[k], p, arm, acc);
            if (leg > 0 && arm < 1) Near(legSegs[k], p, leg * (1 - arm), acc);
            float rest = (1 - arm) * (1 - leg);
            if (rest > 0) Near(torsoSegs, p, rest, acc);
            // the 4 strongest, adding up to 1
            var list = new List<KeyValuePair<int, float>>(acc); list.Sort((a, b) => b.Value.CompareTo(a.Value));
            var w = new BoneWeight(); float sum = 0; for (int i = 0; i < list.Count && i < 4; i++) sum += list[i].Value;
            if (sum <= 0) { w.boneIndex0 = Hips; w.weight0 = 1; return w; }
            for (int i = 0; i < list.Count && i < 4; i++)
            {
                float v = list[i].Value / sum; int b = list[i].Key;
                if (i == 0) { w.boneIndex0 = b; w.weight0 = v; } else if (i == 1) { w.boneIndex1 = b; w.weight1 = v; }
                else if (i == 2) { w.boneIndex2 = b; w.weight2 = v; } else { w.boneIndex3 = b; w.weight3 = v; }
            }
            return w;
        }
        /// <summary>The two nearest pieces of a chain share 'amount' (closer = more).</summary>
        static void Near(Seg[] segs, Vector3 p, float amount, Dictionary<int, float> acc)
        {
            int b1 = -1, b2 = -1; float d1 = 1e9f, d2 = 1e9f;
            foreach (var s in segs)
            {
                var ab = s.b - s.a; float t = Mathf.Clamp01(Vector3.Dot(p - s.a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (s.a + ab * t - p).sqrMagnitude;
                if (d < d1) { d2 = d1; b2 = b1; d1 = d; b1 = s.bone; } else if (d < d2) { d2 = d; b2 = s.bone; }
            }
            // weight ~ 1 / distance^4: one piece wins away from the joint, they share near it
            float w1 = 1f / (d1 * d1 + 1e-9f), w2 = b2 >= 0 ? 1f / (d2 * d2 + 1e-9f) : 0;
            float s12 = w1 + w2;
            void Add(int b, float v) { if (b < 0 || v <= 0) return; acc.TryGetValue(b, out var o); acc[b] = o + v; }
            Add(b1, amount * w1 / s12); Add(b2, amount * w2 / s12);
        }

        /// <summary>Turns every mesh of the model into a skinned mesh on our bones.</summary>
        void Skin(Transform model)
        {
            var toRoot = transform.worldToLocalMatrix;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh; if (!src || !src.isReadable) continue;
                var m2v = toRoot * mf.transform.localToWorldMatrix;
                var verts = src.vertices; var w = new BoneWeight[verts.Length];
                for (int i = 0; i < verts.Length; i++) w[i] = WeighHuman(m2v.MultiplyPoint3x4(verts[i]));
                var mesh = Instantiate(src); mesh.name = src.name + " (rigged)";
                mesh.boneWeights = w;
                var bind = new Matrix4x4[bones.Length];
                for (int b = 0; b < bones.Length; b++) bind[b] = bones[b].worldToLocalMatrix * mf.transform.localToWorldMatrix;
                mesh.bindposes = bind;
                var go = mf.gameObject; var mats = go.GetComponent<MeshRenderer>().sharedMaterials;
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>()); Object.DestroyImmediate(mf);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh; smr.bones = bones; smr.rootBone = bones[Hips]; smr.sharedMaterials = mats;
                smr.quality = SkinQuality.Bone4;
                smr.updateWhenOffscreen = true; // only a few astronauts: always keep their bounds right
            }
        }

        // ================================================================== the motion, made in code
        // Every bone gets a turn in the BODY's space (+X right, +Y up, +Z forward), added on top of its rest pose and passed
        // down the chain (a turned thigh carries the knee with it). Angles in degrees. Unity's X turn: + swings a hanging limb
        // BACK, so a forward swing is negative. Z turn: + moves a hanging limb to the body's right.
        Quaternion[] rest; Vector3[] restDir; Vector3 hipsRest; float L1 = 0.2f, L2 = 0.19f, restExt = 0.39f;
        readonly Vector3[] A = new Vector3[N], P = new Vector3[N];
        readonly float[] T = new float[N], PT = new float[N];
        readonly Quaternion[] D = new Quaternion[N];
        float pcL, pcR, cL, cR;           // how much each boot is on the ground (layer, final)
        float walkPh, lopePh, t0;         // gait phases (0..1) and a personal clock offset
        float sitW; bool sitOn;           // sitting: 0 standing .. 1 seated
        float eatT = -1, eatW;            // eating: seconds into the bites
        float waveW;

        void CaptureRest()
        {
            var inv = Quaternion.Inverse(transform.rotation);
            rest = new Quaternion[N]; restDir = new Vector3[N];
            for (int i = 0; i < N; i++) rest[i] = inv * bones[i].rotation;
            Vector3 L(int i) => transform.InverseTransformPoint(bones[i].position);
            hipsRest = L(Hips);
            for (int i = 0; i < N; i++) restDir[i] = Vector3.up;
            foreach (int s in new[] { -1, 1 })
            {
                for (int k = 1; k <= 2; k++) restDir[Arm(s, k)] = (L(Arm(s, k + 1)) - L(Arm(s, k))).normalized;
                restDir[Arm(s, 3)] = restDir[Arm(s, 2)]; // the hand turns around its own length (the forearm line), like a real wrist
                for (int k = 0; k <= 2; k++) restDir[Leg(s, k)] = (L(Leg(s, k + 1)) - L(Leg(s, k))).normalized;
            }
            var hip = L(Leg(1, 0)); var knee = L(Leg(1, 1)); var ank = L(Leg(1, 2));
            L1 = Mathf.Max(0.05f, (knee - hip).magnitude); L2 = Mathf.Max(0.05f, (ank - knee).magnitude); restExt = hip.y - ank.y;
            t0 = Random.value * 20f; // two astronauts never breathe exactly together
        }

        // ---- writing one layer into P / PT
        void Clear() { for (int i = 0; i < N; i++) { P[i] = Vector3.zero; PT[i] = 0; } pcL = pcR = 1; }

        // ---- a solid wrist: the hand keeps the pose it was given, but the big turn of the palm is moved up the arm
        // (the upper arm turns in the shoulder, the forearm a little at the elbow), so the wrist only bends a bit, like a real one
        float wristTau, wristE; Vector3 wristKey = new Vector3(999, 0, 0);
        static Quaternion Qr(Vector3 e, float tw, Vector3 ax) => Quaternion.Euler(e) * Quaternion.AngleAxis(tw, ax);
        static Vector3 Eul(Quaternion q) { var e = q.eulerAngles; for (int k = 0; k < 3; k++) if (e[k] > 180f) e[k] -= 360f; return e; }
        static float TwistAbout(Quaternion q, Vector3 d)
        {
            var sw = Quaternion.FromToRotation(d, q * d); var tw = Quaternion.Inverse(sw) * q;
            var r = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            return Vector3.SignedAngle(r, tw * r, d);
        }
        void SolidWrist(int s)
        {
            int u = Arm(s, 1), l = Arm(s, 2), h = Arm(s, 3);
            Vector3 du = restDir[u], dl = restDir[l];
            var Qu = Qr(P[u], PT[u], du); var Ul = Qu * Qr(P[l], PT[l], dl); var Ht = Ul * Qr(P[h], PT[h], restDir[h]);
            Vector3 f = Ul * dl; // the forearm keeps pointing where it did
            float Cost(float tau, float e, out Quaternion sE, out Quaternion W, out float tw)
            {
                var Qu2 = Qu * Quaternion.AngleAxis(tau, du);
                sE = Quaternion.FromToRotation(dl, Quaternion.Inverse(Qu2) * f);      // the elbow only bends (no wringing)...
                W = Quaternion.Inverse(Qu2 * sE * Quaternion.AngleAxis(e, dl)) * Ht;  // ...and the wrist does what is left
                tw = TwistAbout(W, dl);
                return (tau / 90f) * (tau / 90f) + (e / 40f) * (e / 40f) + (tw / 12f) * (tw / 12f);
            }
            var key = new Vector3(s, WaveHandPitch, WaveHandTwist);
            if (key != wristKey)
            {   // found once (and again if the pose changes): coarse search, then a fine one
                wristKey = key; float best = float.MaxValue;
                for (float a = -180f; a < 180f; a += 5f) for (float e = -90f; e <= 90f; e += 5f)
                { float c = Cost(a, e, out _, out _, out _); if (c < best) { best = c; wristTau = a; wristE = e; } }
                float a0 = wristTau, e0 = wristE;
                for (float a = a0 - 5f; a <= a0 + 5f; a += 0.5f) for (float e = e0 - 5f; e <= e0 + 5f; e += 0.5f)
                { float c = Cost(a, e, out _, out _, out _); if (c < best) { best = c; wristTau = a; wristE = e; } }
                Cost(wristTau, wristE, out _, out _, out float left);
                Debug.Log($"[AstroRig] solid wrist: shoulder turn {wristTau:0.#}, elbow turn {wristE:0.#}, wrist turn left {left:0.#} (was {PT[h]:0.#})");
            }
            Cost(wristTau, wristE, out var se, out var w, out _);
            PT[u] += wristTau;
            P[l] = Eul(se); PT[l] = wristE;
            P[h] = Eul(w); PT[h] = 0;
        }
        /// <summary>thigh: forward swing; knee: bend; ankle: toes up (+) or pointed (-); spread: legs apart.</summary>
        void SetLeg(int s, float thigh, float knee, float ankle, float spread = 0)
        { P[Leg(s, 0)] = new Vector3(-thigh, 0, s * spread); P[Leg(s, 1)] = new Vector3(knee, 0, 0); P[Leg(s, 2)] = new Vector3(-ankle, 0, 0); }
        /// <summary>fwd: arm forward; outw: arm out to the side (- = in toward the body); elbow: bend; yaw: a raised arm turns forward;
        /// lift: the forearm turns out / up in the body's front plane; twist: the forearm turns on its own length (+ = palm forward).</summary>
        void SetArm(int s, float fwd, float outw, float elbow, float yaw = 0, float lift = 0, float twist = 0)
        { P[Arm(s, 1)] = new Vector3(-fwd, -s * yaw, s * outw); P[Arm(s, 2)] = new Vector3(-elbow, 0, s * lift); PT[Arm(s, 2)] = s * twist; }
        void Add(float w) { if (w <= 0) return; for (int i = 0; i < N; i++) { A[i] += P[i] * w; T[i] += PT[i] * w; } cL += pcL * w; cR += pcR * w; }
        void Blend(float w, bool arms = true, bool legs = true, bool torso = true)
        {
            if (w <= 0) return;
            for (int i = 0; i < N; i++)
            {
                bool isArm = i >= 5 && i <= 12, isLeg = i >= 13;
                if (isArm ? !arms : isLeg ? !legs : !torso) continue;
                A[i] = Vector3.Lerp(A[i], P[i], w); T[i] = Mathf.Lerp(T[i], PT[i], w);
            }
            if (legs) { cL = Mathf.Lerp(cL, pcL, w); cR = Mathf.Lerp(cR, pcR, w); }
        }
        static float S01(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        /// <summary>Standing: slow breathing, the weight shifts a little, the head looks around now and then.</summary>
        void PoseIdle(float t)
        {
            Clear();
            float br = Mathf.Sin(t * 2f * Mathf.PI / 3.8f);
            P[Spine] = new Vector3(1.5f + br * 0.6f, 0, 0);
            P[Chest] = new Vector3(-br * 1.4f, 0, 0);
            P[Hips] = new Vector3(0, 0, Mathf.Sin(t * 0.45f) * 1.4f);
            float look = (Mathf.PerlinNoise(t * 0.18f, 3.1f) - 0.5f) * 34f, nod = (Mathf.PerlinNoise(5.7f, t * 0.15f) - 0.5f) * 10f;
            P[Neck] = new Vector3(nod * 0.5f, look * 0.5f, 0); P[Head] = new Vector3(nod * 0.5f, look * 0.5f, 0);
            float sw = Mathf.Sin(t * 0.45f);
            SetLeg(-1, 1f, 4f + Mathf.Max(0, sw) * 5f, -1f, 2f);
            SetLeg(1, 1f, 4f + Mathf.Max(0, -sw) * 5f, -1f, 2f);
            SetArm(-1, 5f + br, -11f, 16f + br * 2f, 0, 0, 10f);
            SetArm(1, 5f + br, -11f, 16f + br * 2f, 0, 0, 10f);
        }

        /// <summary>Walking in the suit: long, slow Mars steps; the arms swing against the legs.</summary>
        void PoseWalk(float k)
        {
            Clear();
            float pL = walkPh * 2f * Mathf.PI, amp = Mathf.Lerp(14f, 34f, k); // long, slow Moon-style strides
            foreach (int s in new[] { -1, 1 })
            {
                float p = s < 0 ? pL : pL + Mathf.PI;
                float thigh = amp * Mathf.Sin(p);
                float swing = Mathf.Pow(Mathf.Max(0, Mathf.Cos(p + 0.35f)), 1.4f);
                float knee = 7f + 55f * swing * Mathf.Lerp(0.6f, 1f, k);
                float stance = S01(0.5f - Mathf.Cos(p) * 2.5f);
                float flat = -(thigh - knee);
                float ankle = Mathf.Lerp(flat * 0.35f + 6f, flat, stance);
                SetLeg(s, thigh, knee, ankle, 1.5f);
                if (s < 0) pcL = stance; else pcR = stance;
                // the arm on this side swings with the OTHER leg
                float arm = -amp * 0.62f * Mathf.Sin(p);
                SetArm(s, 6f + arm, -9f, 18f + Mathf.Max(0, arm) * 0.7f, 0, 0, 10f);
            }
            float pelvis = 6f * Mathf.Sin(pL) * k;
            P[Hips] = new Vector3(0, pelvis, 2f * Mathf.Cos(pL) * k);
            P[Spine] = new Vector3(3f * k, 0, 0);
            walkLift = 0.045f * k * (0.5f - 0.5f * Mathf.Cos(2f * pL)); // low gravity: the body floats up a little on every step
            P[Chest] = new Vector3(Mathf.Cos(pL * 2f) * 1.2f * k, -pelvis * 1.6f, 0);
            P[Neck] = new Vector3(-2f * k, pelvis * 0.6f, 0);
        }

        /// <summary>Running on Mars (0.38 g): NOT the Moon's two-footed bunny hop. Studies of running in Mars gravity show
        /// a normal run, one foot after the other, with longer strides, a slower step rate and a longer float between
        /// steps. One lopePh cycle = two steps (left, right).</summary>
        void PoseLope()
        {
            Clear();
            float pL = lopePh * 2f * Mathf.PI;
            foreach (int s in new[] { -1, 1 })
            {
                float p = s < 0 ? pL : pL + Mathf.PI;
                float thigh = 6f + 36f * Mathf.Sin(p);
                float swing = Mathf.Pow(Mathf.Max(0, Mathf.Cos(p + 0.4f)), 1.2f);
                float knee = 14f + 78f * swing;                                // the back leg folds high on the swing
                float stance = S01(0.5f - Mathf.Cos(p) * 2.5f);
                float flat = -(thigh - knee);
                SetLeg(s, thigh, knee, Mathf.Lerp(flat * 0.35f + 8f, flat, stance), 2f);
                if (s < 0) pcL = stance; else pcR = stance;
                float arm = -26f * Mathf.Sin(p);                               // bent arms swing against the legs
                SetArm(s, 6f + arm, -10f, 50f + Mathf.Max(0, arm) * 0.6f, 0, 0, 10f);
            }
            float pelvis = 8f * Mathf.Sin(pL);
            P[Hips] = new Vector3(0, pelvis, 2.5f * Mathf.Cos(pL));
            P[Spine] = new Vector3(9f, 0, 0);                                  // leaning into the run
            P[Chest] = new Vector3(Mathf.Cos(pL * 2f) * 2f, -pelvis * 1.5f, 0);
            P[Neck] = new Vector3(-8f, pelvis * 0.5f, 0);
            lopeLift = 0.09f * (0.5f - 0.5f * Mathf.Cos(2f * pL));            // a longer float between steps (about 9 cm)
        }
        float walkLift, lopeLift;

        /// <summary>In the air (the 2-second Mars jump): knees up, the ARMS FLY UP and out for balance with a slow paddle.
        /// Back on the ground they come down again (the blend goes back to the walk / stand pose).</summary>
        void PoseAir(float t)
        {
            Clear(); pcL = pcR = 0;
            float paddle = Mathf.Sin(t * 2.2f) * 6f;
            SetLeg(-1, 30f + paddle, 52f + paddle, -16f, 5f);
            SetLeg(1, 18f - paddle, 38f - paddle, -12f, 5f);
            SetArm(-1, 22f - paddle * 0.5f, 58f + paddle, 24f, 0, 0, 10f);
            SetArm(1, 22f + paddle * 0.5f, 58f - paddle, 24f, 0, 0, 10f);
            P[Spine] = new Vector3(5f, 0, 0); P[Neck] = new Vector3(-6f, 0, 0);
        }

        /// <summary>Sitting on a chair: thighs level, shins straight down, hands resting on the thighs.</summary>
        void PoseSit(float t)
        {
            Clear();
            float br = Mathf.Sin(t * 2f * Mathf.PI / 4.2f);
            SetLeg(-1, 90f, 88f, 0f, 7f); SetLeg(1, 90f, 88f, 0f, 7f);
            SetArm(-1, 22f, -6f, 52f + br, 0, 0, 25f); SetArm(1, 22f, -6f, 52f + br, 0, 0, 25f); // hands down on the thighs (not up through the table)
            P[Spine] = new Vector3(-3f + br * 0.5f, 0, 0); P[Chest] = new Vector3(2f - br, 0, 0);
            float look = (Mathf.PerlinNoise(t * 0.16f, 9.3f) - 0.5f) * 26f;
            P[Neck] = new Vector3(3f, look * 0.5f, 0); P[Head] = new Vector3(2f, look * 0.5f, 0);
        }

        void LateUpdate()
        {
            if (Waving && !WaveAnim) WaveAnim = true;
            if (!Human) return;
            float dt = Time.deltaTime, t = Time.time + t0;
            // ---- the gait clocks follow the ground speed, so a step is as long as the distance walked
            float spd = Speed >= 0 ? Speed : Walk * Mathf.Lerp(2.8f, 4.8f, Run);
            walkPh = Mathf.Repeat(walkPh + dt * Mathf.Max(spd, Walk * 0.8f) / 2.6f, 1f);  // low gravity: long slow steps
            lopePh = Mathf.Repeat(lopePh + dt * Mathf.Max(spd, 3f * Walk) / 4.0f, 1f);   // two long Mars running steps = 4 m
            float move = Mathf.Clamp01(Walk) * (1 - sitW), run = Mathf.Clamp01(Run);

            for (int i = 0; i < N; i++) { A[i] = Vector3.zero; T[i] = 0; } cL = cR = 0;
            PoseIdle(t); Add(1 - move);
            if (move * (1 - run) > 0) { PoseWalk(move); Add(move * (1 - run)); }
            if (move * run > 0) { PoseLope(); Add(move * run); }
            Lift = move * ((1 - run) * walkLift + run * lopeLift) * (1 - S01(Air)); // the low-gravity float of every step
            // in the air
            if (Air > 0) { PoseAir(t); Blend(S01(Air)); }
            // sitting down / standing up (about 0.9 s), leaning forward on the way like a real person
            sitW = Mathf.MoveTowards(sitW, sitOn ? 1 : 0, dt / 0.9f);
            if (sitW > 0)
            {
                PoseSit(t); float k = S01(sitW); Blend(k);
                A[Spine] += new Vector3(28f * Mathf.Sin(Mathf.PI * k), 0, 0);  // lean forward half way down (and half way up)
                A[Neck] += new Vector3(-14f * Mathf.Sin(Mathf.PI * k), 0, 0);
            }
            // landing from a jump: the knees soak it up
            Land = Mathf.MoveTowards(Land, 0, dt * 2.5f);
            if (Land > 0 && sitW <= 0)
            {
                float k = Mathf.Sin(Mathf.Clamp01(Land) * Mathf.PI * 0.5f);
                foreach (int s in new[] { -1, 1 }) { A[Leg(s, 0)].x -= 24f * k; A[Leg(s, 1)].x += 46f * k; A[Leg(s, 2)].x += -22f * k; }
                A[Spine].x += 12f * k;
                foreach (int s in new[] { -1, 1 }) { A[Arm(s, 1)].z += s * 18f * k; A[Arm(s, 1)].x -= 12f * k; }
            }
            // eating (seen from behind): the right hand brings the food to the helmet, three bites
            if (eatT >= 0) { eatT += dt; if (eatT > 2.8f) eatT = -1; }
            eatW = Mathf.MoveTowards(eatW, eatT >= 0 && eatT < 2.5f ? 1 : 0, dt * 4f);
            if (eatW > 0)
            {
                float bite = 0.5f + 0.5f * Mathf.Sin(eatT * 12f); // the hand STAYS at the helmet (about 2 s): only small chewing moves
                // the right hand comes IN FRONT of the helmet's visor (the food goes to the mouth), small bites up and down
                Clear(); SetArm(1, 30f, 0f, 60f, 0, 0, EatTwist); // a rough start: EatReach() then puts the hand exactly in front of the visor
                Blend(S01(eatW), true, false, false);
                A[Neck] += new Vector3(6f * bite * eatW, 0, 0);
            }
            // waving hello (the title screen): the arm up at the side, the forearm sways slowly from the elbow
            waveW = Mathf.MoveTowards(waveW, WaveAnim ? 1 : 0, dt * 2f);
            if (waveW > 0)
            {
                int s = WaveSide < 0 ? -1 : 1;
                // a real "hello": the forearm sways from the elbow and the open hand follows a moment later from the wrist;
                // the palm turns to the front with the forearm AND the wrist (not one big twist that wrings the sleeve)
                float ph = t * 2f * Mathf.PI / 1.3f, sw = Mathf.Sin(ph), lag = Mathf.Sin(ph - 0.7f);
                Clear(); SetArm(s, 4f, 42f, 8f, 16f, 104f + sw * 12f, 30f); // the elbow lower, near the body; the forearm upright
                P[Arm(s, 3)] = new Vector3(WaveHandPitch, 0, s * lag * 10f); PT[Arm(s, 3)] = s * WaveHandTwist;
                SolidWrist(s); // same hand position, but the palm's turn comes from the shoulder and elbow: the wrist stays one piece
                Blend(S01(waveW), true, false, false);
                A[Neck] += new Vector3(0, 0, -s * 3f * waveW); // a friendly head tilt
            }
            Apply();
            EatReach();
            MeasureSoles();
        }
        /// <summary>Eating: the RIGHT hand comes in front of the helmet's visor, the elbow down and out, with small bite moves.
        /// A two-bone reach in world space, so it works whatever way the model's own bones are turned.</summary>
        /// <summary>The right arm holds a tool out in front (the sample detector), the hand low and forward.</summary>
        public bool HoldOut; float holdW;
        void EatReach()
        {
            holdW = Mathf.MoveTowards(holdW, HoldOut ? 1 : 0, Time.deltaTime * 3f);
            if ((eatW <= 0 && holdW <= 0) || bones == null) return;
            Transform up = bones[Arm(1, 1)], lo = bones[Arm(1, 2)], hd = bones[Arm(1, 3)], head = bones[Head];
            if (!up || !lo || !hd || !head) return;
            Vector3 fwd = transform.forward, right = transform.right, S = up.position, E0 = lo.position, H0 = hd.position;
            float L1 = Vector3.Distance(S, E0), L2 = Vector3.Distance(E0, H0);
            if (L1 < 0.01f || L2 < 0.01f) return;
            float bite = 0.5f + 0.5f * Mathf.Sin(eatT * 12f);
            var T = eatW > 0 ? head.position + fwd * (EatReachFwd + 0.02f * bite) - Vector3.up * (EatReachDown + 0.03f * bite) + right * 0.03f
                             : S + fwd * 0.42f - Vector3.up * 0.32f + right * 0.06f; // holding the detector: the arm reaches forward and down
            var toT = T - S; float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(L1 - L2) + 0.01f, L1 + L2 - 0.01f); var dir = toT.normalized;
            float a = (L1 * L1 - L2 * L2 + d * d) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, L1 * L1 - a * a));
            var pole = Vector3.ProjectOnPlane(-Vector3.up * 0.35f + right * 0.3f, dir); pole = pole.sqrMagnitude > 1e-6f ? pole.normalized : right;
            var E = S + dir * a + pole * h; T = S + dir * d;
            float w = eatW > 0 ? S01(eatW) : S01(holdW);
            up.rotation = Quaternion.Slerp(up.rotation, Quaternion.FromToRotation(E0 - S, E - S) * up.rotation, w);
            Vector3 E1 = lo.position, H1 = hd.position;
            lo.rotation = Quaternion.Slerp(lo.rotation, Quaternion.FromToRotation(H1 - E1, T - E1) * lo.rotation, w);
        }
        public static float EatReachFwd = 0.30f, EatReachDown = 0.08f;

        /// <summary>Turns every bone, parents first; then lowers the hips so the boots that stand on the ground stay on it.</summary>
        void Apply()
        {
            var r0 = transform.rotation;
            for (int i = 0; i < N; i++)
            {
                var q = Quaternion.Euler(A[i]); if (T[i] != 0) q *= Quaternion.AngleAxis(T[i], restDir[i]);
                D[i] = Parent[i] < 0 ? q : D[Parent[i]] * q;
                if (bones[i]) bones[i].rotation = r0 * D[i] * rest[i];
            }
            // how far below the hip each ankle hangs right now (a bent leg is shorter)
            float Ext(int s) { float th = -A[Leg(s, 0)].x * Mathf.Deg2Rad, kn = A[Leg(s, 1)].x * Mathf.Deg2Rad; return L1 * Mathf.Cos(th) + L2 * Mathf.Cos(th - kn); }
            float eL = Ext(-1), eR = Ext(1), lo = Mathf.Min(eL, eR);
            float cl = Mathf.Clamp01(cL), cr = Mathf.Clamp01(cR);
            float best = Mathf.Max(Mathf.Lerp(lo, eL, cl), Mathf.Lerp(lo, eR, cr));
            float drop = Mathf.Max(cl, cr) * Mathf.Max(0, restExt - best);
            bones[Hips].position = transform.TransformPoint(hipsRest + Vector3.down * drop);
            if (sitW > 0 && !float.IsNaN(SeatTopY))
            {   // seated: the bottom rests ON the cushion (the hip joint a hand's width above it)
                // and NEVER lower than that on the way down or up: half way, the knees are bent but the legs still try to
                // reach the floor, which pulled the whole body down through the floor for a moment (it "vanished" when you stood up)
                var hp = bones[Hips].position; hp.y = Mathf.Max(Mathf.Lerp(hp.y, SeatTopY + 0.14f, S01(sitW)), SeatTopY + 0.14f); bones[Hips].position = hp;
            }
        }
        /// <summary>The top of the chair cushion (world height), set by the chair while sitting.</summary>
        public float SeatTopY = float.NaN;

        // ================================================================== what the game asks for
        /// <summary>Plays a motion once: "Eating". False if this body cannot move.</summary>
        public bool PlayOnce(string name)
        {
            if (!Human || sitOn || name != "Eating") return false;
            eatT = 0; return true;
        }
        /// <summary>True while the astronaut sits (or is sitting down).</summary>
        public bool Seated => sitOn;
        public bool Busy => sitW > 0 || eatT >= 0;
        /// <summary>Sit down on a chair or stand up again. instant = already sitting (the back view was switched on while seated).</summary>
        public void SetSeated(bool on, bool instant = false)
        {
            if (!Human) return;
            sitOn = on; if (on) eatT = -1;
            if (instant) sitW = on ? 1 : 0;
        }
        /// <summary>The eating pose of the right arm (tuned with the -eatshot test pictures).</summary>
        public static float EatFwd = 78f, EatOut = -34f, EatElbow = 128f, EatYaw = 0f, EatTwist = 40f;
        /// <summary>The hand bone (side -1 left, 1 right), for things held in the hand (the food when eating).</summary>
        public Transform HandBone(int side) => bones != null ? bones[Arm(side, 3)] : null;
        /// <summary>The player's own astronaut body (the back view), if it is there.</summary>
        public static AstroRig OnPlayer() { var pl = Game.Player; if (!pl) return null; var r = pl.GetComponentInChildren<AstroRig>(true); return r && r.Human ? r : null; }
        /// <summary>The player's own astronaut (the back view), if it is there: e.g. PlayOnPlayer("Eating") when food is eaten.</summary>
        public static bool PlayOnPlayer(string name)
        {
            var pl = Game.Player; if (!pl) return false;
            var rig = pl.GetComponentInChildren<AstroRig>(true);
            return rig && rig.Human && rig.PlayOnce(name);
        }
        /// <summary>The title screen: a calm, friendly wave, standing in one place.</summary>
        public bool WaveAnim;
        public bool HasWave => Human;
        /// <summary>Wave hello with one arm (WaveSide -1 = left).</summary>
        public bool Waving; public int WaveSide = -1;
        /// <summary>How far the waving hand turns at the wrist, so the PALM faces you (degrees).</summary>
        public static float WaveHandPitch = 30f; // the palm tips toward the player (picked from the 9-picture wrist test)
        public static float WaveHandTwist = 200f; // palm to the front (picked from the 9-picture wrist test)
    }
}
