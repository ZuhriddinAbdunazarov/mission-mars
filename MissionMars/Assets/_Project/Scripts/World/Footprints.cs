using UnityEngine;

namespace MissionMars
{
    /// <summary>BOOT PRINTS in the Mars dust. Every step outside leaves a print on the soil. They fade slowly by
    /// themselves (a few minutes), fast in a dust storm, and a dust devil passing over wipes them away at once.
    /// Real Mars: rover tracks and boot prints stay until the wind blows fresh dust over them.
    /// One mesh for all prints (a ring of 220), so it costs almost nothing.</summary>
    public class Footprints : MonoBehaviour
    {
        const int N = 220;
        const float Life = 240f; // seconds a print stays on a calm day
        static Footprints I;

        readonly Vector3[] verts = new Vector3[N * 4];
        readonly Color32[] cols = new Color32[N * 4];
        readonly float[] health = new float[N], born = new float[N];
        readonly Vector3[] center = new Vector3[N];
        Mesh mesh; int next; bool any; float tick;

        static void Make()
        {
            if (I) return;
            var g = new GameObject("Footprints");
            I = g.AddComponent<Footprints>();
            I.Build();
        }

        void Build()
        {
            mesh = new Mesh { name = "Footprints" }; mesh.MarkDynamic();
            var uv = new Vector2[N * 4]; var tri = new int[N * 6];
            for (int i = 0; i < N; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(0, 1);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1;
                tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 3; tri[i * 6 + 5] = i * 4 + 2;
            }
            mesh.vertices = verts; mesh.uv = uv; mesh.colors32 = cols; mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            var m = new Material(R.Template("Decal")); m.mainTexture = BootTex(); // multiplies the ground: darker packed dust
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        /// <summary>A print at this spot on the ground, pointing forward (the way you walk).</summary>
        public static void Add(Vector3 at, Vector3 normal, Vector3 forward, bool left)
        {
            Make();
            I.Put(at, normal, forward, left);
        }

        /// <summary>A dust devil or strong gust passing here: prints inside the circle are blown away.</summary>
        public static void Wipe(Vector3 at, float radius, float amount = 1f)
        {
            if (!I) return;
            float r2 = radius * radius;
            for (int i = 0; i < N; i++)
            {
                if (I.health[i] <= 0) continue;
                var d = I.center[i] - at; d.y = 0;
                if (d.sqrMagnitude < r2) I.health[i] -= amount * Time.deltaTime * 2f;
            }
        }

        void Put(Vector3 at, Vector3 normal, Vector3 fwd, bool left)
        {
            int i = next; next = (next + 1) % N;
            fwd = Vector3.ProjectOnPlane(fwd, normal).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var side = Vector3.Cross(normal, fwd).normalized;
            // boots point a little outward, like real walking
            fwd = Quaternion.AngleAxis(left ? -6f : 6f, normal) * fwd; side = Vector3.Cross(normal, fwd).normalized;
            float w = 0.085f, l = 0.17f;
            var c = at + normal * 0.025f;
            if (left) side = -side; // mirror the left boot (the texture is a right boot)
            verts[i * 4] = c - side * w - fwd * l;
            verts[i * 4 + 1] = c + side * w - fwd * l;
            verts[i * 4 + 2] = c + side * w + fwd * l;
            verts[i * 4 + 3] = c - side * w + fwd * l;
            center[i] = at; health[i] = 1; born[i] = Time.time;
            mesh.vertices = verts; any = true;
            Recolor();
        }

        void Update()
        {
            if (!any) return;
            float dt = Time.deltaTime;
            // the wind blows dust over them: slowly on a calm day, very fast in a dust storm
            float storm = Game.Sky ? Game.Sky.DustStorm : 0;
            float fade = dt / Life * (1 + storm * 30f);
            for (int i = 0; i < N; i++) if (health[i] > 0) health[i] -= fade;
            tick -= dt; if (tick > 0) return;
            tick = 0.25f; Recolor();
        }

        void Recolor()
        {
            bool alive = false;
            for (int i = 0; i < N; i++)
            {
                float h = Mathf.Clamp01(health[i]);
                if (h > 0) alive = true;
                byte a = (byte)(Mathf.Clamp01(h * 1.6f) * 255);
                var col = new Color32(100, 76, 66, a); // how dark the pressed dust is (multiplies the ground colour)
                for (int k = 0; k < 4; k++) cols[i * 4 + k] = col;
            }
            mesh.colors32 = cols;
            any = alive;
        }

        /// <summary>A right boot sole seen from above: toe and heel pads with tread lines (made in code, no file).</summary>
        static Texture2D BootTex()
        {
            int W = 48, H = 96;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H; // u -1..1 across, v 0 heel .. 1 toe
                    // outline: a wide toe, a narrower arch (cut more on the inside), a round heel
                    float half = v > 0.55f ? Mathf.Lerp(0.95f, 0.55f, Mathf.Pow((v - 0.55f) / 0.45f, 2.2f))
                               : v > 0.3f ? Mathf.Lerp(0.72f, 0.95f, (v - 0.3f) / 0.25f)
                               : Mathf.Lerp(0.5f, 0.8f, Mathf.Sqrt(Mathf.Clamp01(v / 0.3f)));
                    float uu = u + (v > 0.3f && v < 0.6f ? 0.12f : 0); // the arch bends inward
                    float edge = half - Mathf.Abs(uu);
                    float a = Mathf.Clamp01(edge * 9f);
                    if (v < 0.02f || v > 0.98f) a = 0;
                    a *= Mathf.Clamp01(Mathf.Min(v, 1 - v) * 25f);
                    // tread: bars across the sole, a gap at the arch
                    float tread = Mathf.Sin(v * 70f) > -0.1f ? 1f : 0.45f;
                    if (v > 0.38f && v < 0.5f) tread *= 0.55f;
                    // a raised rim makes the outline darker, like pressed-in dust
                    float rim = edge < 0.12f ? 1.15f : 1f;
                    a *= tread * rim * Mathf.Lerp(0.8f, 1.1f, Mathf.PerlinNoise(x * 0.3f, y * 0.3f));
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }
    }
}
