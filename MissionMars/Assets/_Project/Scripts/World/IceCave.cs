using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The ICE CAVE at the far end of the mine tunnel, made from the team's models (Assets/Paid/Resources/Paid/Models:
    /// IceCaveArch, IceCaveRoofHole, IceWall, IceBlock_1..3). Glassy blue ice in layers with red dust stripes,
    /// a wet shiny floor that mirrors the ice, a beam of sunlight falling through a hole in the roof, and a little mist.
    /// When the models are missing (they are not in git) nothing is built and the tunnel stays as it was.</summary>
    public static class IceCave
    {
        public const float Start = 30f;          // the tunnel model ends here (mine space, metres along +Z)
        public const float ArchLen = 10f, RoomLen = 8f;
        public static float CentreX;             // the middle of the cave (mine space)
        public static Vector3 BeamFloor;         // where the sunlight hits the floor (world space)
        public static bool Built;

        static bool Have => C_Models.Has("IceCaveArch") && C_Models.Has("IceWall") && C_Models.Has("IceCaveRoofHole");

        public static void Build(Transform mine, Transform tunnelRock)
        {
            Built = false;
            if (!Have) return;
            CentreX = MouthCentre(mine, tunnelRock, out float mouthHalf, out float mouthTop);
            var root = new GameObject("IceCave").transform; root.SetParent(mine, false); root.localPosition = new Vector3(CentreX, 0, Start);
            float zArch = ArchLen / 2f, zRoom = ArchLen + RoomLen / 2f, zEnd = ArchLen + RoomLen;

            // the ARCH: the first 10 m, a tunnel of layered ice under a lid of red soil
            Put("IceCaveArch", root, new Vector3(0, 0, zArch), 0, Vector3.one, true);
            // the ROOF-HOLE ROOM: ice walls on both sides, the roof with its hole on top
            foreach (int sd in new[] { -1, 1 })
                foreach (float z in new[] { zRoom - 2.4f, zRoom + 2.4f })
                    Put("IceWall", root, new Vector3(sd * 3.75f, 0, z), sd * 90f, new Vector3(1f, 1.2f, 1f), true);
            Put("IceCaveRoofHole", root, new Vector3(0, 5.55f, zRoom), 0, Vector3.one, true);
            // the END: a big wall of layered ice, and a second one a bit to the side for depth
            Put("IceWall", root, new Vector3(0, 0, zEnd + 0.35f), 180f, new Vector3(1.45f, 1.25f, 1f), true);
            // the MOUTH: ice around the tunnel's end, so the cave starts at the tunnel (no gaps to the dark outside)
            float side = Mathf.Max(1.6f, mouthHalf - 0.2f);
            foreach (int sd in new[] { -1, 1 }) Put("IceWall", root, new Vector3(sd * (side + 3f), 0, 0.25f), 0, new Vector3(1f, 1.25f, 1f), true);
            Put("IceWall", root, new Vector3(0, Mathf.Max(2.6f, mouthTop - 0.25f), 0.25f), 0, new Vector3(1.1f, 1f, 1f), true);

            // the WET FLOOR: dark red soil with a thin film of melt water (very smooth, so it mirrors the ice and the light)
            var wet = R.LitTex("rock_boulder_dry_diff", "rock_boulder_dry_nor", new Color(0.32f, 0.2f, 0.16f), 4f, 0.88f, 0f);
            var floor = ProcMesh.Prim(PrimitiveType.Cube, "WetFloor", root, new Vector3(0, -0.06f, zEnd / 2f), new Vector3(8.6f, 0.1f, zEnd + 1.2f), wet, null, true);
            // ICE BLOCKS that broke off, lying on the floor along the walls (the icicles hang round the roof hole)
            string[] blocks = { "IceBlock_1", "IceBlock_2", "IceBlock_3" };
            var spots = new (Vector3 p, float yaw, float s)[] {
                (new Vector3(-2.6f, 0, 3.2f), 20, 1f), (new Vector3(2.7f, 0, 5.5f), 140, 1f), (new Vector3(-2.4f, 0, 8.2f), 75, 1.2f),
                (new Vector3(2.5f, 0, 11.5f), 200, 1f), (new Vector3(-2.2f, 0, 13.8f), 300, 0.9f), (new Vector3(1.6f, 0, zEnd - 1.1f), 30, 1.3f),
                (new Vector3(-1.4f, 0, zEnd - 1.3f), 260, 1f), (new Vector3(0.2f, 0, zEnd - 0.9f), 110, 0.8f), (new Vector3(2.9f, 0, 15.6f), 60, 1.1f) };
            for (int i = 0; i < spots.Length; i++)
                if (C_Models.Has(blocks[i % 3])) Put(blocks[i % 3], root, spots[i].p, spots[i].yaw, Vector3.one * spots[i].s, i % 3 != 0);
            // the SUNLIGHT through the roof hole: a real spot light (it throws the hole's shadow) and a soft beam you can see
            var top = root.TransformPoint(new Vector3(0, 11f, zRoom));
            BeamFloor = root.TransformPoint(new Vector3(0.6f, 0, zRoom + 0.4f));
            var sun = new GameObject("RoofSun").AddComponent<Light>(); sun.transform.SetParent(root, false);
            sun.transform.position = top; sun.transform.rotation = Quaternion.LookRotation(BeamFloor - top);
            sun.type = LightType.Spot; sun.spotAngle = 30f; sun.innerSpotAngle = 12f; sun.range = 18f; sun.intensity = 6f;
            sun.color = new Color(1f, 0.9f, 0.78f); sun.shadows = LightShadows.Soft;
            Beam(root, new Vector3(0, 5.6f, zRoom), BeamFloor, 0.95f, 1.6f);
            // the sky glow seen through the hole
            ProcMesh.Prim(PrimitiveType.Cylinder, "SkyGlow", root, new Vector3(0, 8.2f, zRoom), new Vector3(4.5f, 0.02f, 4.5f), R.Unlit(new Color(0.95f, 0.7f, 0.52f)), null, false);
            // cold blue light bouncing inside the ice
            foreach (var (p, c, i, r) in new[] {
                (new Vector3(-2.2f, 2.2f, 4f), new Color(0.45f, 0.75f, 1f), 1.6f, 7f), (new Vector3(2.2f, 2.4f, 8.5f), new Color(0.45f, 0.75f, 1f), 1.6f, 7f),
                (new Vector3(0, 1.2f, zEnd - 1.5f), new Color(0.5f, 0.8f, 1f), 2.2f, 7f), (new Vector3(0, 3.5f, 1.5f), new Color(1f, 0.86f, 0.7f), 2.4f, 8f) })
            {
                var l = new GameObject("IceGlow").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = p;
                l.type = LightType.Point; l.color = c; l.intensity = i; l.range = r; l.shadows = LightShadows.None;
            }
            // dust slowly drifting in the sunbeam, and cold mist over the wet floor
            FX.Make("BeamDust", BeamFloor + Vector3.up * 2.5f, root, FX.Add, ps =>
            {
                var m = ps.main; m.startLifetime = 8; m.startSpeed = 0; m.maxParticles = 250; m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
                m.startColor = new Color(1f, 0.9f, 0.75f, 0.55f);
                var e = ps.emission; e.rateOverTime = 28;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(2.4f, 4.8f, 2.4f);
                var n = ps.noise; n.enabled = true; n.strength = 0.12f; n.frequency = 0.25f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.25f), (new Color(1, 1, 1, 1), 0.75f), (new Color(1, 1, 1, 0), 1));
            });
            FX.Make("ColdMist", root.TransformPoint(new Vector3(0, 0.35f, zEnd / 2f)), root, FX.Alpha, ps =>
            {
                var m = ps.main; m.startLifetime = 14; m.startSpeed = 0; m.maxParticles = 60; m.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = new Color(0.8f, 0.9f, 1f, 0.035f);
                var e = ps.emission; e.rateOverTime = 4;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(6f, 0.3f, zEnd - 1f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); v.y = new ParticleSystem.MinMaxCurve(0f, 0.02f); v.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.3f), (new Color(1, 1, 1, 1), 0.7f), (new Color(1, 1, 1, 0), 1));
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            });
            // a reflection probe, so the wet floor and the glassy ice mirror the cave (drawn once, when you come down)
            var probe = new GameObject("CaveReflections").AddComponent<ReflectionProbe>(); probe.transform.SetParent(root, false);
            probe.transform.localPosition = new Vector3(0, 2.2f, zEnd / 2f);
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(9f, 7f, zEnd + 2f); probe.boxProjection = true; probe.resolution = 256; probe.intensity = 1.1f;
            probe.gameObject.AddComponent<ProbeOnEnable>();
            root.gameObject.AddComponent<CaveHello>();
            Built = true;
            Debug.Log($"[IceCave] built: centre x {CentreX:F2}, mouth half-width {mouthHalf:F2}, top {mouthTop:F2}");
        }

        /// <summary>The middle, half-width and height of the tunnel's open end, measured with rays from the tunnel's middle line
        /// (the rock has its colliders by now).</summary>
        static float MouthCentre(Transform mine, Transform rock, out float half, out float top)
        {
            half = 2.1f; top = 3.2f;
            float cx = IceTunnelX(Start - 0.5f);
            Physics.SyncTransforms();
            float L = -1e9f, Rr = 1e9f, T = 0; int got = 0;
            foreach (float z in new[] { Start - 0.9f, Start - 0.5f, Start - 0.15f })
            {
                var o = mine.TransformPoint(new Vector3(cx, 1.2f, z));
                if (Physics.Raycast(o, -mine.right, out var hl, 6f, ~0, QueryTriggerInteraction.Ignore)) { L = Mathf.Max(L, mine.InverseTransformPoint(hl.point).x); got++; }
                if (Physics.Raycast(o, mine.right, out var hr, 6f, ~0, QueryTriggerInteraction.Ignore)) { Rr = Mathf.Min(Rr, mine.InverseTransformPoint(hr.point).x); got++; }
                if (Physics.Raycast(o, mine.up, out var hu, 6f, ~0, QueryTriggerInteraction.Ignore)) T = Mathf.Max(T, mine.InverseTransformPoint(hu.point).y);
            }
            if (got < 4 || Rr - L < 2f || Rr - L > 7f) { Debug.Log($"[IceCave] mouth rays failed ({got}): middle line used"); return cx; }
            half = (Rr - L) / 2f; if (T > 2f) top = T;
            return (L + Rr) / 2f;
        }
        static float IceTunnelX(float z) => MarsWorld.IceTunnelCentre(z);

        /// <summary>A small piece of the team's glassy ice (IceBlock_1..3), its biggest side 'size' metres; null when the models are missing.</summary>
        public static GameObject Chunk(Transform parent, Vector3 worldPos, float size, int variant)
        {
            string n = "IceBlock_" + (1 + Mathf.Abs(variant) % 3); var prefab = C_Models.Prefab(n); if (!prefab) return null;
            var g = Object.Instantiate(prefab, parent, false); g.name = "IceChunk";
            var b = Util.Bounds(g); float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            g.transform.localScale *= size / Mathf.Max(0.001f, big); g.transform.position = worldPos;
            return g;
        }

        static GameObject Put(string model, Transform root, Vector3 lpos, float yaw, Vector3 scale, bool collider)
        {
            var prefab = C_Models.Prefab(model); if (!prefab) return null;
            var g = Object.Instantiate(prefab, root, false); g.name = model;
            g.transform.localPosition = lpos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = scale;
            foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            if (collider) foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            return g;
        }

        /// <summary>A soft cone of light from 'from' (the hole) down to 'to' (the floor).</summary>
        static void Beam(Transform root, Vector3 lfrom, Vector3 worldTo, float r0, float r1)
        {
            var from = root.TransformPoint(lfrom);
            var g = new GameObject("SunBeam"); g.transform.SetParent(root, false); g.transform.position = worldTo;
            var up = from - worldTo; g.transform.rotation = Quaternion.FromToRotation(Vector3.up, up.normalized);
            const int seg = 28; float h = up.magnitude;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts.Add(d * r1); verts.Add(d * r0 + Vector3.up * h);
                norms.Add(d); norms.Add(d);
                uvs.Add(new Vector2(i / (float)seg, 0)); uvs.Add(new Vector2(i / (float)seg, 1));
                if (i < seg) { int b = i * 2; tris.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }); }
            }
            var mesh = new Mesh { name = "SunBeam" }; mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = new Material(R.Template("LightShaft"));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }
    }

    /// <summary>NOVA says one short line the first time you walk into the ice cave.</summary>
    public class CaveHello : MonoBehaviour
    {
        static bool told;
        void Update()
        {
            if (told || !Game.Player || !Game.Hud || UIState.Cinematic) return;
            var p = transform.InverseTransformPoint(Game.Player.transform.position);
            if (p.z < 1.5f || p.z > IceCave.ArchLen + IceCave.RoomLen || Mathf.Abs(p.x) > 4.5f || Mathf.Abs(p.y) > 4f) return;
            told = true; Game.Hud.Say("Wow, an ICE CAVE! Mars hides lots of ice underground.", 5);
        }
    }

    /// <summary>Draws a realtime reflection probe once each time its place becomes active (the mine is switched on when you go down).</summary>
    public class ProbeOnEnable : MonoBehaviour
    {
        ReflectionProbe p; int wait;
        void OnEnable() { p = GetComponent<ReflectionProbe>(); wait = 3; }
        void Update() { if (wait > 0 && --wait == 0 && p) p.RenderProbe(); }
    }
}
