using UnityEngine;

namespace MissionMars
{
    /// <summary>A layer of red Mars dust lying on one solar panel (Quaternius "SolarPanel_Ground").
    /// It knows how much dust is left at every spot, so a brush can wipe it off stroke by stroke.
    /// Real: dust on Mars rovers' panels cut their power a lot; wind gusts ("cleaning events") sometimes blew it off.</summary>
    public class PanelDust : MonoBehaviour
    {
        // the tilted top face of the panel model, in model units (found from the mesh): low front edge and high back edge
        const float HalfW = 0.6f, LowY = 0.080f, LowZ = 0.887f, HighY = 1.091f, HighZ = -0.726f;
        static readonly Vector3 FaceN = new Vector3(0, 0.85f, 0.53f).normalized;
        const int W = 40, H = 64; // dust map size (across, up the slope)

        Texture2D mask; byte[] px; bool dirty; Material mat;
        public GameObject Panel { get; private set; }
        public float Coverage { get; private set; } = 1f; // 1 = all dusty, 0 = clean

        /// <summary>The panel's sizes in metres (the model is scaled up in the world).</summary>
        public float WidthM => 2 * HalfW * Panel.transform.lossyScale.x;
        public float LengthM => new Vector2(HighY - LowY, HighZ - LowZ).magnitude * Panel.transform.lossyScale.x;
        public Vector3 Normal => Panel.transform.TransformDirection(FaceN).normalized;
        public Vector3 UpSlope => Panel.transform.TransformDirection(new Vector3(0, HighY - LowY, HighZ - LowZ)).normalized;
        public Vector3 Across => Panel.transform.right;
        public Vector3 PointAt(Vector2 uv) => Panel.transform.TransformPoint(new Vector3(Mathf.Lerp(-HalfW, HalfW, uv.x), Mathf.Lerp(LowY, HighY, uv.y), Mathf.Lerp(LowZ, HighZ, uv.y)) + FaceN * 0.012f);

        public static PanelDust Get(GameObject panel) { var t = panel ? panel.transform.Find("Dust") : null; return t ? t.GetComponent<PanelDust>() : null; }
        public static PanelDust Ensure(GameObject panel)
        {
            var d = Get(panel); if (d) return d;
            var g = new GameObject("Dust"); g.transform.SetParent(panel.transform, false);
            d = g.AddComponent<PanelDust>(); d.Build(panel); return d;
        }
        public static void Remove(GameObject panel) { var d = Get(panel); if (d) Destroy(d.gameObject); }

        void Build(GameObject panel)
        {
            Panel = panel;
            var m = new Mesh { name = "DustQuad" };
            var lo = FaceN * 0.006f; // just above the glass
            m.vertices = new[] { new Vector3(-HalfW, LowY, LowZ) + lo, new Vector3(HalfW, LowY, LowZ) + lo, new Vector3(-HalfW, HighY, HighZ) + lo, new Vector3(HalfW, HighY, HighZ) + lo };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.normals = new[] { FaceN, FaceN, FaceN, FaceN };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = gameObject.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mat = new Material(R.Template("DustLayer"));
            mat.SetTexture("_MainTex", R.Tex("red_sand_diff"));
            mask = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            px = new byte[W * H * 4];
            mat.SetTexture("_Mask", mask);
            mr.sharedMaterial = mat;
            Fill();
        }

        /// <summary>A fresh coat of dust: thicker at the low edge (dust slides down), with drifts and blotches.</summary>
        public void Fill()
        {
            float seed = Panel.transform.position.x * 0.37f + Panel.transform.position.z * 0.11f;
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float u = i / (W - 1f), v = j / (H - 1f);
                    float n = Mathf.PerlinNoise(u * 3.1f + seed, v * 4.7f + seed * 0.5f), n2 = Mathf.PerlinNoise(u * 9f + 3 + seed, v * 13f + seed);
                    float a = 0.72f + 0.2f * n + 0.08f * n2 + 0.12f * (1 - v);
                    Set(i, j, a);
                }
            dirty = true; Recount();
        }

        void Set(int i, int j, float a) { int k = (j * W + i) * 4; byte b = (byte)(Mathf.Clamp01(a) * 255); px[k] = b; px[k + 1] = b; px[k + 2] = b; px[k + 3] = 255; }
        float At(int i, int j) => px[(j * W + i) * 4] / 255f;

        /// <summary>Half width (across the panel) and half length of the patch the brush cleans, in metres (was 0.45 x 0.34: about 5 s a panel).</summary>
        public static float BrushRX = 1.3f, BrushRY = 0.6f;
        /// <summary>Wipe dust under the brush head (centre at uv; the head is ~0.5 m wide across the panel).</summary>
        public float BrushAt(Vector2 uv, float dt, float strength = 9f)
        {
            float wm = WidthM, lm = LengthM, rx = BrushRX, ry = BrushRY, removed = 0; // a BIG broom: a panel is clean in about 2 seconds
            int i0 = Mathf.Max(0, Mathf.FloorToInt((uv.x - rx / wm) * (W - 1))), i1 = Mathf.Min(W - 1, Mathf.CeilToInt((uv.x + rx / wm) * (W - 1)));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((uv.y - ry / lm) * (H - 1))), j1 = Mathf.Min(H - 1, Mathf.CeilToInt((uv.y + ry / lm) * (H - 1)));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float dx = (i / (W - 1f) - uv.x) * wm / rx, dy = (j / (H - 1f) - uv.y) * lm / ry;
                    float r2 = dx * dx + dy * dy; if (r2 > 1) continue;
                    float k = 1 - r2 * r2;
                    float a = At(i, j), streak = 0.04f * Mathf.PerlinNoise(i * 0.9f, 0.3f); // brushes leave faint streaks
                    float na = Mathf.Max(streak, a - strength * k * dt);
                    if (na < a) { removed += a - na; Set(i, j, na); }
                }
            if (removed > 0) { dirty = true; Recount(); }
            return removed;
        }

        /// <summary>Where the camera looks at the panel: the point and the uv on the dust map.</summary>
        public bool Raycast(Ray ray, float maxDist, out Vector3 hit, out Vector2 uv)
        {
            hit = default; uv = default;
            var p0 = PointAt(Vector2.zero); var n = Normal;
            float den = Vector3.Dot(ray.direction, n); if (Mathf.Abs(den) < 1e-4f) return false;
            float t = Vector3.Dot(p0 - ray.origin, n) / den; if (t < 0 || t > maxDist) return false;
            hit = ray.origin + ray.direction * t;
            var d = hit - p0;
            uv = new Vector2(Vector3.Dot(d, Across) / WidthM, Vector3.Dot(d, UpSlope) / LengthM);
            return uv.x >= -0.04f && uv.x <= 1.04f && uv.y >= -0.04f && uv.y <= 1.04f;
        }

        void Recount() { long s = 0; for (int k = 0; k < px.Length; k += 4) s += px[k]; Coverage = s / (255f * W * H); }

        /// <summary>Blow the last bits away (short fade), then remove the layer.</summary>
        public System.Collections.IEnumerator FadeAway(float d)
        {
            var start = (byte[])px.Clone();
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = 1 - t / d;
                for (int q = 0; q < px.Length; q += 4) { byte b = (byte)(start[q] * k); px[q] = b; px[q + 1] = b; px[q + 2] = b; }
                dirty = true; yield return null;
            }
            Destroy(gameObject);
        }

        void LateUpdate()
        {
            if (dirty) { mask.SetPixelData(px, 0); mask.Apply(false); dirty = false; }
            SetLight();
        }

        /// <summary>Simple light for every dust layer (DustLayer shader): the same sun and sky as the rest of Mars.</summary>
        public static void SetLight()
        {
            var sky = Game.Sky;
            if (sky && sky.Sun)
            {
                Shader.SetGlobalVector("_MMSunDir", -sky.Sun.transform.forward);
                Shader.SetGlobalColor("_MMSunCol", sky.Sun.color * sky.Sun.intensity * 0.85f);
            }
            Shader.SetGlobalColor("_MMAmb", RenderSettings.ambientSkyColor * 0.55f + RenderSettings.ambientEquatorColor * 0.45f);
        }

        void OnDestroy() { if (mask) Destroy(mask); if (mat) Destroy(mat); }
    }
}
