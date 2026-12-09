using System.Collections;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Cleaning the solar panels: walk up to a dusty panel, HOLD E and move the mouse over it, like sweeping with a broom.
    /// The brush goes where you look; the red dust comes off where the bristles touch and slides off the low edge.
    /// A sign over the panel shows the dust going down and the power going up.</summary>
    public partial class Story
    {
        bool brushMode, brushTaught;
        /// <summary>Tests: act as if E is held down.</summary>
        public static bool FakeBrush;
        Transform brushT; TextMeshPro brushSign;

        void StartBrushing(GameObject p)
        {
            if (!p || cleanSet.Contains(p)) return;
            if (Quiz.AutoAnswer) { StartCoroutine(AutoBrush(p)); return; } // automatic tests: a quick zig-zag
            if (!brushMode) StartCoroutine(BrushMode());
        }

        Transform MakeBrush()
        {
            var holder = new GameObject("PanelBrush").transform;
            var prefab = R.Model("P_PanelBrush");
            if (prefab)
            {   // the soft-bristle EVA brush on a 1.2 m pole: bristles at the bottom, pole going up
                var m = Object.Instantiate(prefab, holder, false);
                Bounds bb = default; bool any = false;
                foreach (var r in m.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
                if (any) m.transform.localPosition -= new Vector3(bb.center.x, bb.min.y, bb.center.z);
            }
            else
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Bristles", holder, new Vector3(0, 0.025f, 0), new Vector3(0.48f, 0.05f, 0.08f), R.Lit(new Color(0.55f, 0.56f, 0.58f), 0.1f), null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Head", holder, new Vector3(0, 0.075f, 0), new Vector3(0.5f, 0.05f, 0.1f), R.Orange, null, false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Pole", holder, new Vector3(0, 0.65f, 0), new Vector3(0.04f, 0.55f, 0.04f), R.Hull, null, false);
            }
            holder.localScale = new Vector3(1.3f * 3f, 1.3f, 1.3f); // easy to see from where you stand; a WIDE broom head (3x) so a panel is clean in about 2 s
            holder.gameObject.SetActive(false);
            return holder;
        }

        void PoseBrush(PanelDust d, Vector3 at, float wiggle)
        {
            var n = d.Normal; var toCam = (player.Cam.transform.position - at).normalized;
            var up = (toCam * 0.7f + n * 0.3f).normalized;                       // the pole leans back toward your hands
            var right = (d.Across - up * Vector3.Dot(d.Across, up)).normalized;  // the brush head lies across the panel
            brushT.SetPositionAndRotation(at + d.UpSlope * wiggle + n * 0.01f, Quaternion.LookRotation(Vector3.Cross(right, up), up));
            brushT.gameObject.SetActive(true);
        }

        IEnumerator BrushMode()
        {
            brushMode = true;
            if (!brushT) brushT = MakeBrush();
            if (!brushSign)
            {
                brushSign = MarsWorld.World3DText(null, Vector3.zero, "", 2.2f, new Color(1f, 0.9f, 0.7f)); brushSign.gameObject.AddComponent<Billboard>();
                brushSign.fontStyle = FontStyles.Bold; brushSign.outlineWidth = 0.22f; brushSign.outlineColor = new Color32(20, 10, 5, 255);
            }
            if (!brushTaught)
            {
                brushTaught = true;
                hud.Say("HOLD the MOUSE BUTTON (or E) and move the mouse over the panel, like sweeping with a broom. Brush the dust DOWN: it slides off the low edge!", 7);
            }
            float t = 0, lastSign = 1, puff = 0; PanelDust last = null;
            while (!panelsClean)
            {
                // stop when you walk away from the solar panels
                PanelDust near = null; float nd = 1e9f;
                foreach (var p in MarsWorld.SolarField) { var d = PanelDust.Get(p); if (!d || cleanSet.Contains(p)) continue; float dd = Dist(p.transform.position); if (dd < nd) { nd = dd; near = d; } }
                if (!near || nd > 9f || inside) break;

                // which dusty panel is the crosshair on?
                var ray = player.Cam.ViewportPointToRay(new Vector3(0.5f, 0.5f));
                // the back view (V): the camera is behind you, so the reach is counted from your helmet, not from the camera
                PanelDust on = null; Vector3 hit = default; Vector2 uv = default; float best = 4.8f + Vector3.Distance(ray.origin, player.Head.position);
                foreach (var p in MarsWorld.SolarField)
                {
                    var d = PanelDust.Get(p); if (!d || cleanSet.Contains(p)) continue;
                    if (d.Raycast(ray, best, out var h, out var u)) { on = d; hit = h; uv = u; best = Vector3.Distance(ray.origin, h); }
                }
                bool pressing = (Input.GetKey(KeyCode.E) || Input.GetMouseButton(0) || FakeBrush) && !UIState.Modal;
                if (on)
                {
                    last = on;
                    float wig = pressing ? Mathf.Sin(t * 10f) * 0.13f : 0f; // short scrubbing strokes up and down the slope
                    uv.x = Mathf.Clamp01(uv.x); uv.y = Mathf.Clamp01(uv.y);
                    PoseBrush(on, on.PointAt(uv), wig);
                    if (pressing)
                    {
                        t += Time.deltaTime;
                        var bu = uv + new Vector2(0, wig / on.LengthM);
                        float took = on.BrushAt(bu, Time.deltaTime);
                        float s = Mathf.Sign(Mathf.Cos(t * 10f));
                        if (s != lastSign) { lastSign = s; Sfx.At("brush", hit, 0.55f, Random.Range(0.85f, 1.15f)); }
                        puff -= Time.deltaTime;
                        if (took > 0.01f && puff <= 0)
                        {   // dust lifts off the bristles and pours off the low edge of the panel
                            puff = 0.16f;
                            FX.BrushDust(on.PointAt(bu) + on.Normal * 0.06f, on.Normal + Vector3.up * 0.3f, 8);
                            FX.BrushDust(on.PointAt(new Vector2(bu.x, 0)) - on.UpSlope * 0.1f, -on.UpSlope - Vector3.up * 0.5f, 10);
                        }
                        suit.Work(0.02f * Time.deltaTime);
                    }
                    if (on.Coverage < 0.15f) { CleanPanel(on.Panel); last = null; } // the last thin bits blow away
                }
                else if (brushT) brushT.gameObject.SetActive(false);

                // the sign over the panel: dust down, power up
                if (last && !cleanSet.Contains(last.Panel))
                {
                    float c = Mathf.Clamp01((last.Coverage - 0.15f) / 0.7f);
                    int power = Mathf.RoundToInt(100 - 70 * c); // thick dust lets through only about a third of the sunlight
                    brushSign.transform.position = last.PointAt(new Vector2(0.5f, 1f)) + Vector3.up * 0.8f;
                    brushSign.text = $"DUST <color=#FF8A5C>{Mathf.RoundToInt(c * 100)}%</color>    POWER <color=#7FFF9F>{power}%</color>\n<size=60%>hold the mouse button + move the mouse</size>";
                    brushSign.gameObject.SetActive(true);
                }
                else brushSign.gameObject.SetActive(false);
                yield return null;
            }
            if (brushT) brushT.gameObject.SetActive(false);
            if (brushSign) brushSign.gameObject.SetActive(false);
            brushMode = false;
        }

        /// <summary>Tests: the brush sweeps the panel in rows from the top down.</summary>
        IEnumerator AutoBrush(GameObject p)
        {
            var d = PanelDust.Ensure(p);
            if (!brushT) brushT = MakeBrush();
            for (int row = 0; row < 6 && d && d.Coverage >= 0.15f; row++)
                for (float k = 0; k < 1; k += Time.deltaTime / 0.3f)
                {
                    var uv = new Vector2(row % 2 == 0 ? k : 1 - k, 0.92f - row * 0.17f);
                    PoseBrush(d, d.PointAt(uv), 0); d.BrushAt(uv, Time.deltaTime, 14f); yield return null;
                }
            if (brushT) brushT.gameObject.SetActive(false);
            CleanPanel(p);
        }
    }
}
