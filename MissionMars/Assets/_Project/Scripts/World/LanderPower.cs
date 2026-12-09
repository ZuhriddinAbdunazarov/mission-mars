using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Our lander's SOLAR WINGS make its power (the new lander.glb with "Solar panel L/R").
    /// - A meter above the lander shows the power: lots at noon, less with dust, nothing at night.
    /// - A dust storm comes: the wings fold in by themselves so the wind cannot break them, and open again after it.
    /// - The storm leaves red dust on the wings: the power drops. Walk up to a wing and press E: you brush it clean.
    /// Real: NASA's InSight lander stopped working in 2022 because dust covered its solar panels.</summary>
    public class LanderPower : MonoBehaviour
    {
        public static LanderPower I;
        D_LanderRig rig;
        float k = 1f;                       // 0 = wings folded in, 1 = open
        float[] dust;                       // 0 = clean, 1 = thick red dust (one value per wing)
        readonly List<List<(Material m, string prop, Color c)>> tints = new List<List<(Material, string, Color)>>();
        readonly List<Texture2D> dustMask = new List<Texture2D>(); readonly List<List<Renderer>> dustLayers = new List<List<Renderer>>(); readonly List<float> shownDust = new List<float>();
        static readonly string[] ColorProps = { "baseColorFactor", "_BaseColor", "_Color" };
        TextMeshPro sign;
        bool stormSeen, folded, cleaning, toldPower, toldDust;
        float calmT, nearT;

        /// <summary>0..100: how much power the wings make right now.</summary>
        public int Power { get; private set; }
        public float Dust { get { float s = 0; foreach (var d in dust) s += d; return dust.Length > 0 ? s / dust.Length : 0; } }

        /// <summary>The wings are out (not folded for a storm).</summary>
        public bool Open => k > 0.9f;
        /// <summary>The LANDER POWER BOX on the ground beside the lander: the rover charger cable starts here.</summary>
        public Interactable Outlet; public Vector3 OutletPoint, PadWant;
        void BuildOutlet()
        {
            var t = rig.transform; var fwd = rig.OutW; var right = Vector3.Cross(Vector3.up, fwd);
            var dir = (Quaternion.AngleAxis(28f, Vector3.up) * fwd).normalized; // front-right: away from the ladder (front-left) and the legs
            var at = t.position + dir * 3.0f; at = MarsWorld.G(at.x, at.z);
            var box = new GameObject("LanderPowerBox").transform; box.SetParent(t.parent, true); box.position = at; box.rotation = Quaternion.LookRotation(dir);
            ProcMesh.Prim(PrimitiveType.Cube, "Box", box, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.9f, 0.45f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", box, new Vector3(0, 0.78f, 0.23f), new Vector3(0.7f, 0.08f, 0.02f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Bolt", box, new Vector3(0, 0.48f, 0.23f), new Vector3(0.2f, 0.26f, 0.02f), R.Emissive(Color.black, new Color(2.5f, 1.8f, 0.2f)), null, false);
            // a thick cable from the lander body down to the box
            var lr = new GameObject("LanderFeed").AddComponent<LineRenderer>(); lr.transform.SetParent(box, false);
            lr.material = R.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f); lr.widthMultiplier = 0.09f; lr.positionCount = 3;
            var a = t.position + dir * 1.9f + Vector3.up * 1.9f; var g0 = t.position + dir * 2.4f; g0.y = MarsTerrain.H(g0.x, g0.z) + 0.05f;
            lr.SetPosition(0, a); lr.SetPosition(1, g0); lr.SetPosition(2, box.TransformPoint(new Vector3(0, 0.3f, -0.25f)));
            OutletPoint = box.TransformPoint(new Vector3(0, 0.2f, 0.35f));
            Outlet = Interactable.Add(box.gameObject, "Connect a cable to", "the LANDER POWER BOX", null); Outlet.Range = 3.5f;
            var lb = MarsWorld.World3DText(box, new Vector3(0, 2.2f, 0), "LANDER POWER BOX\n<size=60%>rover charger cable</size>", 2.2f, new Color(1f, 0.8f, 0.3f)); lb.gameObject.AddComponent<Billboard>();
            PadWant = t.position + dir * 13f + right * 3f; // the rover charging pad: in the open, past the wing tips
        }
        public static void Attach(D_LanderRig r)
        {
            if (!r || r.Panels.Count == 0) return;
            I = r.gameObject.AddComponent<LanderPower>(); I.rig = r; I.Setup(); I.BuildOutlet();
        }

        void Setup()
        {
            dust = new float[rig.Panels.Count];
            for (int i = 0; i < rig.Panels.Count; i++)
            {
                var list = new List<(Material, string, Color)>();
                foreach (var r in rig.Panels[i].GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.materials) // own copies: only this lander's wings get dusty
                    {   // tint every colour the shader may use (glTF shaders name it baseColorFactor, URP Lit _BaseColor)
                        foreach (var p in ColorProps) if (m.HasProperty(p)) list.Add((m, p, m.GetColor(p)));
                    }
                tints.Add(list);
                // a layer of red sand lying ON the blue solar cells (a colour tint alone cannot make dark blue cells look dusty)
                var mask = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
                var dm = new Material(R.Template("DustLayer")); dm.SetTexture("_MainTex", R.Tex("red_sand_diff")); dm.SetTexture("_Mask", mask);
                var layers = new List<Renderer>();
                foreach (var r in rig.Panels[i].GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (!mf || !mf.sharedMesh || !r.sharedMaterial || !r.sharedMaterial.name.ToLowerInvariant().Contains("photovoltaic")) continue;
                    var g = new GameObject("WingDust"); g.transform.SetParent(r.transform, false); g.transform.localPosition = Vector3.up * 0.012f;
                    g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var lr = g.AddComponent<MeshRenderer>(); lr.sharedMaterial = dm; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false;
                    layers.Add(lr);
                }
                dustMask.Add(mask); dustLayers.Add(layers); shownDust.Add(-1);
                int wing = i;
                var it = Interactable.Add(rig.Panels[i].gameObject, "Brush the dust off", "the lander's SOLAR WING", () => StartCoroutine(Clean(wing)), 0, false);
                it.Range = 5f;
                it.Allowed = () => !cleaning && k > 0.95f && dust[wing] > 0.1f && !UIState.Cinematic;
                if (!rig.Panels[i].GetComponentInChildren<Collider>())
                    foreach (var mf in rig.Panels[i].GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            sign = MarsWorld.World3DText(null, Vector3.zero, "", 4.2f, new Color(0.75f, 1f, 0.8f));
            sign.gameObject.AddComponent<Billboard>();
            sign.fontStyle = FontStyles.Bold; sign.outlineWidth = 0.22f; sign.outlineColor = new Color32(10, 20, 10, 255);
        }

        void Update()
        {
            if (!rig || UIState.Cinematic) { if (sign) sign.gameObject.SetActive(false); return; } // the intro film moves the wings itself
            float dt = Time.deltaTime;
            var fx = DustStormFX.I;
            bool storm = fx && (fx.Level > 0.25f || fx.Approach > 0.55f);
            // a storm: fold in; when it has been calm for a while: open again, with the dust it left behind
            if (storm) { stormSeen = true; calmT = 0; }
            else calmT += dt;
            bool wantOpen = !storm && calmT > 3f;
            if (!wantOpen && !folded && k > 0.99f) { folded = true; Sfx.At("whoosh", rig.transform.position, 0.6f, 0.6f); }
            if (wantOpen && folded)
            {
                folded = false; Sfx.At("whoosh", rig.transform.position, 0.6f, 0.8f);
                if (stormSeen) { stormSeen = false; for (int i = 0; i < dust.Length; i++) dust[i] = Mathf.Max(dust[i], 0.8f); StartCoroutine(TellDust()); }
            }
            k = Mathf.MoveTowards(k, wantOpen ? 1 : 0, dt / 2.5f);
            if (!cleaning) rig.SetPanels(k);
            // red dust on the wings
            if (Dust > 0.02f) PanelDust.SetLight();
            for (int i = 0; i < tints.Count; i++)
            {
                foreach (var (m, p, c) in tints[i]) if (m) m.SetColor(p, Color.Lerp(c, new Color(0.62f, 0.33f, 0.2f, c.a), dust[i] * 0.5f));
                if (Mathf.Abs(shownDust[i] - dust[i]) > 0.01f)
                {   // the sand layer: as thick as the dust (only redrawn when it changes)
                    shownDust[i] = dust[i]; var px = new Color[16]; for (int j = 0; j < 16; j++) px[j] = new Color(dust[i] * 0.9f, dust[i] * 0.9f, dust[i] * 0.9f, 1);
                    dustMask[i].SetPixels(px); dustMask[i].Apply(false);
                    foreach (var lr in dustLayers[i]) if (lr) lr.enabled = dust[i] > 0.02f;
                }
            }
            // power = sunlight x open wings x clean glass (thick dust lets through only about a third)
            float day = Game.Sky ? Game.Sky.Day : 1f;
            Power = Mathf.RoundToInt(100f * Mathf.Clamp01(day) * k * (1f - 0.7f * Dust));
            // the meter above the lander (only when you are near)
            var pl = Game.Player;
            float dist = pl ? Vector3.Distance(pl.transform.position, rig.transform.position) : 999f;
            bool show = dist < 32f && dist > 7f && !(Game.Suit && (Game.Suit.Inside || Game.Suit.Underground));
            sign.gameObject.SetActive(show);
            if (show)
            {
                sign.transform.position = rig.Top.position + Vector3.up * 1.1f;
                string why = k < 0.95f ? "wings folded in: dust storm" : day < 0.15f ? "night: no sunlight" : Dust > 0.1f ? "dusty wings: press E at a wing to brush" : "clean wings in the sunshine";
                string col = Power > 60 ? "#7FFF9F" : Power > 25 ? "#FFD25C" : "#FF7A5C";
                sign.text = $"LANDER SOLAR POWER <color={col}>{Power}%</color>\n<size=55%>{why}</size>";
            }
            // the first time you walk up to the lander (not at the very start): NOVA explains the meter
            if (!toldPower && dist < 14f && Time.timeSinceLevelLoad > 90f && Game.Hud)
            {
                nearT += dt;
                if (nearT > 1.5f) { toldPower = true; Game.Hud.Say("Our lander gets its power from SUNLIGHT with its two solar wings: lots at noon, less when they are dusty, none at night. Look at the meter above it!", 7); }
            }
        }

        IEnumerator TellDust()
        {
            yield return new WaitForSeconds(6f);
            if (toldDust || !Game.Hud) yield break;
            toldDust = true;
            Game.Hud.Say("The storm left red dust on our lander's solar wings, so its power went down! NASA's InSight lander stopped working because of dust like this. Go to the lander and press E at a wing to brush it clean.", 9);
        }

        /// <summary>Brush one wing clean: the brush sweeps along the wing in 3 rows, the dust puffs off.</summary>
        IEnumerator Clean(int wing)
        {
            if (cleaning) yield break;
            cleaning = true;
            var pl = Game.Player; bool froze = pl && !pl.Frozen;
            if (froze) pl.Frozen = true;
            var w = rig.Panels[wing];
            // the wing in the world: from its hinge (the pivot) out to its tip
            Bounds b = default; bool any = false;
            foreach (var r in w.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            var hinge = w.position; var c = b.center;
            var along = new Vector3(c.x - hinge.x, 0, c.z - hinge.z); float half = along.magnitude; along = half > 0.01f ? along / half : w.right;
            var across = Vector3.Cross(Vector3.up, along);
            float width = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(across.x), 0, Mathf.Abs(across.z)))) * 0.8f;
            float top = b.max.y;
            var brush = MakeBrush();
            float puff = 0, scrub = 0;
            for (int row = 0; row < 3; row++)
            {
                float off = (row - 1) * width * 0.6f;
                for (float t = 0; t < 1; t += Time.deltaTime / 0.9f)
                {
                    float u = row % 2 == 0 ? t : 1 - t;
                    var at = hinge + along * Mathf.Lerp(0.3f, 2 * half - 0.2f, u) + across * off; at.y = top + 0.02f;
                    var up = pl ? ((pl.Head.position - at).normalized * 0.6f + Vector3.up * 0.4f).normalized : Vector3.up;
                    brush.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Cross(across, up), up));
                    if (pl) pl.LookAt(at);
                    dust[wing] = Mathf.Max(0, dust[wing] - Time.deltaTime / 2.7f);
                    puff -= Time.deltaTime; scrub -= Time.deltaTime;
                    if (puff <= 0) { puff = 0.15f; FX.BrushDust(at + Vector3.up * 0.05f, Vector3.up + across * 0.3f, 8); }
                    if (scrub <= 0) { scrub = 0.3f; Sfx.At("brush", at, 0.55f, Random.Range(0.85f, 1.15f)); }
                    yield return null;
                }
            }
            dust[wing] = 0;
            Destroy(brush.gameObject);
            if (froze && pl) pl.Frozen = false;
            cleaning = false;
            Sfx.Play("notify", 0.5f, 1.2f);
            if (Game.Hud) Game.Hud.Say(Dust < 0.05f ? "Both wings are clean: full power from the Sun again!" : "One wing is clean! Now the other one.", 4);
        }

        static Transform MakeBrush()
        {
            var holder = new GameObject("WingBrush").transform;
            var prefab = R.Model("P_PanelBrush");
            if (prefab)
            {
                var m = Instantiate(prefab, holder, false);
                Bounds bb = default; bool any = false;
                foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
                if (any) m.transform.localPosition -= new Vector3(bb.center.x, bb.min.y, bb.center.z);
            }
            else
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Bristles", holder, new Vector3(0, 0.025f, 0), new Vector3(0.48f, 0.05f, 0.08f), R.Lit(new Color(0.55f, 0.56f, 0.58f), 0.1f), null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Head", holder, new Vector3(0, 0.075f, 0), new Vector3(0.5f, 0.05f, 0.1f), R.Orange, null, false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Pole", holder, new Vector3(0, 0.65f, 0), new Vector3(0.04f, 0.55f, 0.04f), R.Hull, null, false);
            }
            holder.localScale = new Vector3(2.6f, 1.3f, 1.3f);
            return holder;
        }

        /// <summary>Tests: put dust on the wings / brush one wing.</summary>
        public void TestDust() { for (int i = 0; i < dust.Length; i++) dust[i] = 0.8f; }
        public void TestClean(int wing) { StartCoroutine(Clean(wing)); }
    }
}
