using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The two parts we still need to fly HOME, lying where our landing threw them (see the intro film):
    /// the HEAT SHIELD on the floor of the CANYON (it dropped off when we came down) and the PARACHUTE pack inside
    /// the HAPPY FACE crater (it tore away in the fire of the entry and flew far north). They lie like the other
    /// rocket parts: half in the sand, scorched, with torn cables, a light beam and a little smoke. HOLD E takes one.</summary>
    public partial class Story
    {
        class FlightPart { public string Id, Name; public Color Col; public GameObject G; public bool Taken; }
        FlightPart heatShield, chutePart;

        /// <summary>Puts both parts on Mars (only the ones you have not found yet: a saved game knows by the checkpoint).</summary>
        void BuildFlightParts()
        {
            var parent = new GameObject("FlightParts").transform; parent.SetParent(MarsWorld.Root.transform, false);
            heatShield = new FlightPart { Id = "HEATSHIELD", Name = "HEAT SHIELD", Col = new Color(1f, 0.55f, 0.25f) };
            PlacePart(heatShield, XZ(MarsTerrain.CanyonSide(0.53f, 3f)), parent);           // the canyon floor, past the first S-bend
            var H = MarsTerrain.HappyC; float HR = MarsTerrain.HappyR;
            chutePart = new FlightPart { Id = "PARACHUTE", Name = "PARACHUTE", Col = new Color(1f, 0.6f, 0.3f) };
            PlacePart(chutePart, XZ(H + new Vector2(0.02f, 0.06f) * HR), parent);           // a flat spot on the crater floor
        }

        /// <summary>CONTINUE: a part you already brought home is in your bag, not on the ground.</summary>
        void RestoreFlightParts(int cp)
        {
            if (cp >= 8 && heatShield != null) { heatShield.Taken = true; if (heatShield.G) heatShield.G.SetActive(false); }
            if (cp >= 9 && chutePart != null) { chutePart.Taken = true; if (chutePart.G) chutePart.G.SetActive(false); }
        }
        static Item PartItem(string id) => id == "HEATSHIELD"
            ? new Item("HEATSHIELD", "Heat shield", "shield", new Color(1f, 0.55f, 0.25f))
            : new Item("PARACHUTE", "Parachute", "chute", new Color(1f, 0.6f, 0.3f));

        void PlacePart(FlightPart p, Vector3 at, Transform parent)
        {
            var g = new GameObject("Part_" + p.Id); g.transform.SetParent(parent, true); g.transform.position = at;
            g.transform.rotation = Quaternion.Euler(0, p.Id == "HEATSHIELD" ? 35f : 200f, 0);
            var model = new GameObject("Model").transform; model.SetParent(g.transform, false);
            if (p.Id == "HEATSHIELD") HeatShieldModel(model); else ParachuteModel(model);
            foreach (var mr in model.GetComponentsInChildren<Renderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // like the rocket parts: a tall beam of light, a glow and a thin smoke
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", g.transform, new Vector3(0, 40, 0), new Vector3(0.6f, 40, 0.6f), R.Holo(p.Col, 1.2f, 0.25f, 1f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 1.5f, 0);
            l.type = LightType.Point; l.range = 8; l.intensity = 3; l.color = p.Col; l.shadows = LightShadows.None;
            FX.Smoke(g.transform.position + Vector3.up * 0.4f, 0.45f, g.transform, 0.1f);
            var lb = MarsWorld.World3DText(g.transform, new Vector3(0, 3.2f, 0), p.Name + "\n<size=60%>hold E to take it</size>", 2.6f, new Color(1f, 0.8f, 0.45f)); lb.gameObject.AddComponent<Billboard>();
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(3.4f, 1.2f, 3.4f); bc.isTrigger = true;
            var it = Interactable.Add(g, "HOLD E: take the", p.Name, null, 0.8f); it.Range = 4.5f;
            it.OnUse = () => { if (!p.Taken && !busy) StartCoroutine(TakePart(p)); };
            p.G = g;
        }

        IEnumerator TakePart(FlightPart p)
        {
            p.Taken = true; busy = true; player.Frozen = true;
            Sfx.Play("pickup", 0.7f); Sfx.Play("powerup", 0.4f, 1.3f);
            var lbl = p.G.GetComponentInChildren<TMPro.TextMeshPro>(); if (lbl) lbl.gameObject.SetActive(false);
            var beam = p.G.transform.Find("Beacon"); if (beam) beam.gameObject.SetActive(false);
            yield return FX.FlyToBag(p.G.transform.Find("Model"), 0.8f);
            p.G.SetActive(false);
            suit.Add(PartItem(p.Id));
            if (p.Id == "HEATSHIELD")
            {
                AstroPass.Award("part_heatshield", "Found the HEAT SHIELD", 2);
                hud.Toast("HEAT SHIELD FOUND!", "It keeps the capsule safe from the fire when we fly into Earth's air.", "shield", HC.Amber);
            }
            else
            {
                AstroPass.Award("part_parachute", "Found the PARACHUTE", 2);
                hud.Toast("PARACHUTE FOUND!", "It slows the capsule down, so we land softly in the ocean.", "chute", HC.Amber);
            }
            player.Frozen = false; busy = false;
        }

        // ------------------------------------------------------------------ how they look (made in code)
        static Texture2D tpsTex;
        /// <summary>A 3 m heat shield: a wide, shallow dish of dark, burnt tiles with a metal rim, tipped on its side
        /// and half buried in the sand where it hit, with torn cables and bolts around it.</summary>
        static void HeatShieldModel(Transform t)
        {
            if (!tpsTex)
            {   // burnt heat-shield tiles: dark brown-black hexagons with lighter cracks, charred more toward the middle
                const int S = 256; tpsTex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                var px = new Color[S * S];
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S * 10f, vt = y / (float)S * 10f;
                    float row = Mathf.Floor(vt / 0.866f); float uu = u + (row % 2) * 0.5f;
                    float cx = Mathf.Repeat(uu, 1f) - 0.5f, cy = Mathf.Repeat(vt, 0.866f) - 0.433f;
                    float edge = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy) * 1.15f);
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    var c = Color.Lerp(new Color(0.09f, 0.07f, 0.06f), new Color(0.32f, 0.22f, 0.15f), n * 0.8f);
                    if (edge > 0.45f) c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.36f), 0.55f); // the gaps between tiles
                    if (Mathf.PerlinNoise(x * 0.11f + 30, y * 0.11f) > 0.72f) c *= 0.55f;         // soot
                    px[y * S + x] = c;
                }
                tpsTex.SetPixels(px); tpsTex.Apply(true);
            }
            var dish = new GameObject("Shield").transform; dish.SetParent(t, false);
            dish.localPosition = new Vector3(0, 0.55f, 0); dish.localRotation = Quaternion.Euler(-62, 0, 0); // tipped up, its lower edge dug into the sand
            // the dish: a ring of quads from the middle out to the rim (a 70-degree cone, like real Mars heat shields)
            const int seg = 40, rings = 6; float R0 = 1.5f, depth = 0.42f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= seg; s++)
                {
                    float k = r / (float)rings, a = s * Mathf.PI * 2 / seg;
                    float rr = k * R0, h = depth * (1 - k * k * 0.15f) * (1 - k); // a blunt nose, flatter at the edge
                    v.Add(new Vector3(Mathf.Cos(a) * rr, -h, Mathf.Sin(a) * rr)); uv.Add(new Vector2(Mathf.Cos(a) * k * 0.5f + 0.5f, Mathf.Sin(a) * k * 0.5f + 0.5f));
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int i = r * (seg + 1) + s, j = i + seg + 1;
                    tri.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j });
                }
            var mesh = new Mesh { name = "HeatShield" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var mat = R.Lit(Color.white, 0.18f, 0.05f); mat.mainTexture = tpsTex; mat.SetFloat("_Cull", 0); // both sides drawn by the material (doubled triangles would break the normals)
            var dg = ProcMesh.MeshObj("Tiles", mesh, mat, dish); var dc = dg.GetComponent<Collider>(); if (dc) Object.Destroy(dc);
            // the metal back ring and the struts that held it to the capsule
            var metal = R.Lit(new Color(0.62f, 0.63f, 0.66f), 0.6f, 0.85f); var dark = R.Lit(new Color(0.18f, 0.18f, 0.2f), 0.5f, 0.7f);
            for (int s = 0; s < 24; s++)
            {
                float a = s * Mathf.PI * 2 / 24;
                ProcMesh.Prim(PrimitiveType.Cube, "Rim", dish, new Vector3(Mathf.Cos(a) * R0, 0.02f, Mathf.Sin(a) * R0), new Vector3(0.42f, 0.08f, 0.06f), metal, new Vector3(0, -a * Mathf.Rad2Deg + 90, 0), false);
            }
            for (int s = 0; s < 3; s++)
            {
                float a = (s * 120 + 20) * Mathf.Deg2Rad;
                ProcMesh.Prim(PrimitiveType.Cylinder, "Strut", dish, new Vector3(Mathf.Cos(a) * 0.8f, 0.25f, Mathf.Sin(a) * 0.8f), new Vector3(0.07f, 0.28f, 0.07f), metal, new Vector3(Mathf.Sin(a) * 30, 0, -Mathf.Cos(a) * 30), false);
                ProcMesh.Prim(PrimitiveType.Cube, "Bracket", dish, new Vector3(Mathf.Cos(a) * 1.0f, 0.06f, Mathf.Sin(a) * 1.0f), new Vector3(0.16f, 0.06f, 0.16f), dark, null, false);
            }
            // a pile of sand pushed up where it hit, burnt bolts and torn cables
            var sand = R.Lit(new Color(0.5f, 0.27f, 0.15f), 0.08f);
            var pile = ProcMesh.Prim(PrimitiveType.Sphere, "SandPile", t, new Vector3(0, 0.02f, -0.7f), new Vector3(2.8f, 0.35f, 1.2f), sand, null, false);
            var pc = pile.GetComponent<Collider>(); if (pc) Object.Destroy(pc);
            Cables(t, new[] { new Vector3(0.6f, 0.9f, -0.15f), new Vector3(1.0f, 0.4f, 0.4f), new Vector3(1.6f, 0.03f, 0.7f), new Vector3(2.2f, 0.03f, 0.5f) }, new Color(0.9f, 0.45f, 0.1f));
            Cables(t, new[] { new Vector3(-0.5f, 1.0f, -0.1f), new Vector3(-1.1f, 0.5f, 0.35f), new Vector3(-1.5f, 0.03f, 0.9f), new Vector3(-2.1f, 0.03f, 1.0f) }, new Color(0.12f, 0.12f, 0.13f));
            for (int k = 0; k < 6; k++)
                ProcMesh.Prim(PrimitiveType.Cylinder, "Bolt", t, new Vector3(-1.2f + k * 0.5f, 0.02f, 1.1f + (k % 2) * 0.35f), new Vector3(0.05f, 0.02f, 0.05f), dark, new Vector3(90, k * 40, 0), false);
        }

        static Texture2D chuteTex2;
        /// <summary>A big orange-and-white parachute lying spread on the crater floor, its lines running to the torn
        /// parachute pack (a dented canister) with burnt cables hanging out of it.</summary>
        static void ParachuteModel(Transform t)
        {
            if (!chuteTex2)
            {   // the orange and white gores (slices) and rings of a real Mars parachute
                const int S = 128; chuteTex2 = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color[S * S];
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, vt = y / (float)S;
                    // long gores (slices) run toward the lines: orange and white stripes, with one white band across
                    int gore = (int)(vt * 12); bool band = u > 0.58f && u < 0.68f;
                    bool orange = !band && (gore % 3 != 1);
                    var c = orange ? new Color(0.93f, 0.4f, 0.1f) : new Color(0.95f, 0.94f, 0.9f);
                    c *= 0.82f + 0.18f * Mathf.PerlinNoise(x * 0.07f, y * 0.07f);   // Mars dust on it
                    if (Mathf.Repeat(vt * 12, 1) < 0.06f) c *= 0.7f;               // the seams
                    px[y * S + x] = Color.Lerp(c, new Color(0.62f, 0.38f, 0.25f), 0.18f);
                }
                chuteTex2.SetPixels(px); chuteTex2.Apply(true);
            }
            // the canopy: a soft cloth, wavy and bunched up, about 6 m long, lying over the stones
            const int N = 18; float w = 6f, d = 4.2f;
            var v = new Vector3[(N + 1) * (N + 1)]; var uv = new Vector2[v.Length]; var tri = new List<int>();
            for (int z = 0; z <= N; z++) for (int x = 0; x <= N; x++)
            {
                float u = x / (float)N, vv = z / (float)N;
                float fold = Mathf.Abs(Mathf.Sin(vv * Mathf.PI * 4.5f + u * 1.3f)) * 0.22f * u;                         // folds where it bunched up
                float h = 0.04f + fold + 0.35f * Mathf.PerlinNoise(u * 3.1f + 3.1f, vv * 3.1f + 1.7f) * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(vv * Mathf.PI);
                float narrow = 1f - 0.55f * (1 - u);                                                                    // narrower toward the lines
                v[z * (N + 1) + x] = new Vector3((u - 0.5f) * w, h, (vv - 0.5f) * d * narrow); uv[z * (N + 1) + x] = new Vector2(u, vv);
            }
            for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
            {
                if (x > 14 && z > 13) continue; // a torn corner
                int i = z * (N + 1) + x; tri.AddRange(new[] { i, i + N + 1, i + 1, i + 1, i + N + 1, i + N + 2 });
            }
            var mesh = new Mesh { name = "Parachute", vertices = v, uv = uv }; mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var mat = R.Lit(Color.white, 0.12f); mat.mainTexture = chuteTex2; mat.SetFloat("_Cull", 0);
            var cloth = ProcMesh.MeshObj("Canopy", mesh, mat, t); cloth.transform.localPosition = new Vector3(1.2f, 0, 0);
            var cc = cloth.GetComponent<Collider>(); if (cc) Object.Destroy(cc);
            // the suspension lines: from the canopy's edge to the pack
            var pack = new Vector3(-3.6f, 0.3f, 0.2f);
            var line = R.Lit(new Color(0.92f, 0.9f, 0.84f), 0.2f);
            for (int k = 0; k < 7; k++)
            {
                var a = new Vector3(-1.8f + 1.2f, 0.05f, (k - 3) * 0.32f);
                var mid = Vector3.Lerp(a, pack, 0.5f) + new Vector3(0, 0.01f, Mathf.Sin(k * 1.7f) * 0.25f);
                foreach (var (p0, p1) in new[] { (a, mid), (mid, pack) })
                {
                    var c = (p0 + p1) * 0.5f; float len = Vector3.Distance(p0, p1);
                    var ln = ProcMesh.Prim(PrimitiveType.Cylinder, "Line", t, c, new Vector3(0.018f, len * 0.5f, 0.018f), line, null, false);
                    ln.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p1 - p0);
                }
            }
            // the parachute pack: a dented, burnt canister, its lid torn open
            var white = R.Lit(new Color(0.85f, 0.85f, 0.83f), 0.45f, 0.4f); var soot = R.Lit(new Color(0.15f, 0.13f, 0.12f), 0.3f, 0.3f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Pack", t, pack, new Vector3(0.75f, 0.32f, 0.75f), white, new Vector3(0, 0, 78), false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Burn", t, pack + new Vector3(-0.15f, 0.12f, 0), new Vector3(0.6f, 0.2f, 0.6f), soot, new Vector3(0, 0, 78), false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Lid", t, pack + new Vector3(-0.75f, -0.18f, 0.35f), new Vector3(0.7f, 0.03f, 0.7f), white, new Vector3(8, 30, 12), false);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", t, pack + new Vector3(0, 0.02f, 0), new Vector3(0.1f, 0.62f, 0.77f), R.Orange, new Vector3(0, 0, 78), false);
            Cables(t, new[] { pack + new Vector3(-0.2f, 0.1f, 0.3f), pack + new Vector3(-0.6f, 0.0f, 0.9f), pack + new Vector3(-1.2f, -0.27f, 1.2f), pack + new Vector3(-1.7f, -0.27f, 1.0f) }, new Color(0.9f, 0.45f, 0.1f));
            Cables(t, new[] { pack + new Vector3(-0.1f, 0.2f, -0.3f), pack + new Vector3(-0.5f, 0.0f, -0.8f), pack + new Vector3(-0.9f, -0.27f, -1.4f) }, new Color(0.12f, 0.12f, 0.13f));
        }

        /// <summary>A torn cable lying on the ground: a smooth line through the points, with a frayed copper end.</summary>
        static void Cables(Transform t, Vector3[] pts, Color col)
        {
            var m = R.Lit(col, 0.35f, 0.1f);
            var pts2 = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    float s = k / 4f; var a = pts[Mathf.Max(0, i - 1)]; var b = pts[i]; var c = pts[i + 1]; var d = pts[Mathf.Min(pts.Length - 1, i + 2)];
                    pts2.Add(0.5f * ((2 * b) + (-a + c) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (-a + 3 * b - 3 * c + d) * s * s * s)); // Catmull-Rom
                }
            pts2.Add(pts[pts.Length - 1]);
            for (int i = 0; i < pts2.Count - 1; i++)
            {
                var p0 = pts2[i]; var p1 = pts2[i + 1]; float len = Vector3.Distance(p0, p1); if (len < 0.01f) continue;
                var seg = ProcMesh.Prim(PrimitiveType.Cylinder, "Cable", t, (p0 + p1) * 0.5f, new Vector3(0.045f, len * 0.5f + 0.01f, 0.045f), m, null, false);
                seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p1 - p0);
            }
            var end = pts[pts.Length - 1];
            var copper = R.Lit(new Color(0.85f, 0.5f, 0.25f), 0.7f, 0.9f);
            for (int k = 0; k < 3; k++)
                ProcMesh.Prim(PrimitiveType.Cylinder, "Wire", t, end + new Vector3(0.05f + k * 0.02f, 0, (k - 1) * 0.03f), new Vector3(0.012f, 0.06f, 0.012f), copper, new Vector3(0, k * 25 - 25, 80), false);
        }
    }
}
