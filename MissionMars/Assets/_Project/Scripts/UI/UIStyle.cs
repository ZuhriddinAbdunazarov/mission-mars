using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>The look from the team's UI design sheet (Dec 12 2026): dark navy glass panels with a thin glowing
    /// edge that fades from cyan (top left) to orange (bottom right), light glass buttons with a cyan edge,
    /// orange buttons for the main action, green for OK, red for "clear / stop".</summary>
    public static class SK
    {
        public static readonly Color Navy = new Color32(6, 16, 28, 236);
        public static readonly Color NavySolid = new Color32(6, 16, 28, 255);
        public static readonly Color Cyan = new Color32(79, 216, 255, 255);
        public static readonly Color Orange = new Color32(255, 122, 42, 255);
        public static readonly Color Green = new Color32(61, 220, 132, 255);
        public static readonly Color Red = new Color32(255, 95, 95, 255);
        public static readonly Color Gold = new Color32(255, 212, 102, 255);
        public static readonly Color Muted = new Color32(157, 178, 201, 255);
        public static readonly Color BtnFill = new Color32(24, 36, 50, 235);
        public static readonly Color BtnLine = new Color(79 / 255f, 216 / 255f, 1f, 0.45f);
        public static readonly Color Row = new Color32(17, 31, 48, 215);
        public static readonly Color KeyFill = new Color32(19, 37, 58, 255);
        public static readonly Color KeyBottom = new Color32(43, 122, 148, 255);
        public static readonly Color SwitchOff = new Color32(38, 56, 77, 255);

        public enum Kind { Outline, Orange, Green, Red, Warn }

        /// <summary>The glowing edge, cyan at the top left to orange at the bottom right, on top of a panel.</summary>
        public static Image Edge(Transform panel, float alpha = 1f)
        {
            var e = UIX.Img(panel, "Edge", new Color(1, 1, 1, alpha), UISprites.Edge3); e.rectTransform.Fill();
            var g = e.gameObject.AddComponent<UIGradient>(); g.A = Cyan; g.B = Orange; g.Angle = -35f;
            return e;
        }

        /// <summary>A soft dark shadow under a panel (put it in the same parent, BEFORE the panel).</summary>
        public static Image Shadow(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float alpha = 0.6f)
        {
            var s = UIX.Img(parent, "Shadow", new Color(0, 0, 0, alpha), UISprites.Shadow);
            s.rectTransform.At(anchor, pos + new Vector2(0, -12), size + new Vector2(68, 68));
            return s;
        }

        /// <summary>A design-sheet panel: shadow + navy glass + the cyan-to-orange edge.</summary>
        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, bool solid = false, bool shadow = true)
        {
            if (shadow) Shadow(parent, anchor, pos, size);
            var c = UIX.Img(parent, name, solid ? NavySolid : Navy, UISprites.Round, true);
            c.rectTransform.At(anchor, pos, size);
            Edge(c.transform);
            return c;
        }

        /// <summary>A big white panel title, spaced out like on the sheet.</summary>
        public static TextMeshProUGUI Title(Transform p, string text, float size, float y, float spacing = 10)
        {
            var t = UIX.Text(p, text, size, Color.white, R.Title, TextAlignmentOptions.Center);
            t.characterSpacing = spacing; t.fontStyle = FontStyles.Bold; t.enableWordWrapping = false;
            t.enableAutoSizing = true; t.fontSizeMin = size * 0.55f; t.fontSizeMax = size;
            t.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(-60, size * 1.35f));
            return t;
        }

        /// <summary>A small spaced-out label (e.g. "NEW EQUIPMENT · HOW IT WORKS").</summary>
        public static TextMeshProUGUI Kicker(Transform p, string text, float size, Color c, float y)
        {
            var t = UIX.Text(p, text, size, c, R.Bold, TextAlignmentOptions.Center);
            t.characterSpacing = 8; t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
            t.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(-60, size * 1.4f));
            return t;
        }

        /// <summary>Gives a button one of the sheet's looks.</summary>
        public static Button Style(Button b, Kind k)
        {
            var img = b.GetComponent<Image>(); var fx = b.GetComponent<UIButtonFx>();
            var lbl = b.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            var line = b.transform.Find("Outline")?.GetComponent<Image>();
            var grad = b.GetComponent<UIGradient>();
            Color top, bot, edge, text;
            switch (k)
            {
                case Kind.Orange: top = new Color32(255, 143, 71, 255); bot = new Color32(255, 106, 26, 255); edge = new Color32(255, 176, 124, 255); text = Color.white; break;
                case Kind.Green: top = new Color32(75, 232, 146, 255); bot = new Color32(46, 194, 112, 255); edge = new Color32(127, 242, 178, 255); text = new Color32(4, 28, 14, 255); break;
                case Kind.Red: top = new Color32(255, 95, 95, 255); bot = new Color32(217, 54, 54, 255); edge = new Color32(255, 148, 148, 255); text = Color.white; break;
                case Kind.Warn: // a light button with an ORANGE edge and orange words (QUIT, BOOK)
                    top = bot = BtnFill; edge = new Color(1f, 0.48f, 0.16f, 0.7f); text = Orange; break;
                default: top = bot = BtnFill; edge = BtnLine; text = Pal.Text; break;
            }
            bool filled = k == Kind.Orange || k == Kind.Green || k == Kind.Red;
            if (filled) { if (!grad) grad = b.gameObject.AddComponent<UIGradient>(); grad.enabled = true; grad.A = top; grad.B = bot; grad.Angle = -90f; img.color = Color.white; }
            else { if (grad) grad.enabled = false; img.color = top; }
            img.SetVerticesDirty();
            if (line) line.color = edge;
            if (lbl) { lbl.color = text; if (filled) lbl.fontStyle = FontStyles.Bold; }
            if (fx) { fx.Filled = filled; fx.LabelBase = text; fx.SetBase(img.color); fx.SetAccent(filled ? Color.white : k == Kind.Warn ? Orange : Cyan); }
            return b;
        }

        /// <summary>A keyboard key cap: dark blue, cyan edge, a deeper bottom edge. Put it in a layout row:
        /// it grows with its word (a longer Russian word makes a wider key).</summary>
        public static RectTransform Keycap(Transform p, string key, float h, float fontSize)
        {
            var bottom = UIX.Img(p, "Key_" + key, KeyBottom, UISprites.Round); bottom.pixelsPerUnitMultiplier = 2.4f;
            bottom.rectTransform.sizeDelta = new Vector2(h, h);
            var hl = bottom.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.padding = new RectOffset(13, 13, 0, 4); hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            var le = bottom.gameObject.AddComponent<LayoutElement>(); le.minWidth = h; le.minHeight = h; le.preferredHeight = h; le.flexibleWidth = 0;
            var cap = UIX.Img(bottom.transform, "Cap", KeyFill, UISprites.Round); cap.pixelsPerUnitMultiplier = 2.4f;
            cap.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; cap.rectTransform.Fill(); cap.rectTransform.offsetMin = new Vector2(0, 4);
            var e = UIX.Img(cap.transform, "Edge", Cyan, UISprites.RoundOutline); e.pixelsPerUnitMultiplier = 2.4f; e.rectTransform.Fill();
            var t = UIX.Text(bottom.transform, key, fontSize, Color.white, R.Bold, TextAlignmentOptions.Center); t.enableWordWrapping = false; t.characterSpacing = 2;
            return bottom.rectTransform;
        }

        /// <summary>A round on/off switch (green = on). Call SetSwitch to change it.</summary>
        public static Image Switch(Transform p, Vector2 anchor, Vector2 pos, float h, out Image knob)
        {
            var track = UIX.Img(p, "Switch", Green, UISprites.Round, true); track.rectTransform.At(anchor, pos, new Vector2(h * 1.9f, h));
            track.pixelsPerUnitMultiplier = 22f / (h * 0.5f); // fully round ends
            knob = UIX.Img(track.transform, "Knob", Color.white, UISprites.Circle); knob.rectTransform.Set(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-h * 0.14f, 0), new Vector2(h * 0.72f, h * 0.72f));
            return track;
        }
        public static void SetSwitch(Image track, Image knob, bool on)
        {
            if (!track) return;
            track.color = on ? Green : SwitchOff;
            float h = track.rectTransform.sizeDelta.y;
            var a = on ? new Vector2(1, 0.5f) : new Vector2(0, 0.5f);
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = a;
            knob.rectTransform.anchoredPosition = new Vector2(on ? -h * 0.14f : h * 0.14f, 0);
            knob.color = on ? Color.white : new Color32(143, 166, 191, 255);
        }

        /// <summary>A light rounded row (the settings lines, the data tiles).</summary>
        public static Image RowBox(Transform p, string name, Color? edge = null)
        {
            var r = UIX.Img(p, name, Row, UISprites.Round); r.pixelsPerUnitMultiplier = 1.6f;
            if (edge.HasValue) { var e = UIX.Img(r.transform, "Edge", edge.Value, UISprites.RoundOutline); e.pixelsPerUnitMultiplier = 1.6f; e.rectTransform.Fill(); }
            return r;
        }
    }

    /// <summary>Colours a UI picture with a straight colour fade from A to B (angle in degrees: 0 = left to right,
    /// -90 = top to bottom). The fade multiplies the picture's own colour.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIGradient : BaseMeshEffect
    {
        public Color A = Color.white, B = Color.white;
        public float Angle;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var r = ((RectTransform)transform).rect;
            var d = new Vector2(Mathf.Cos(Angle * Mathf.Deg2Rad), Mathf.Sin(Angle * Mathf.Deg2Rad));
            float mn = float.MaxValue, mx = float.MinValue;
            foreach (var c in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax) })
            { float p = Vector2.Dot(c, d); mn = Mathf.Min(mn, p); mx = Mathf.Max(mx, p); }
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = Mathf.InverseLerp(mn, mx, Vector2.Dot(v.position, d));
                Color own = v.color; v.color = own * Color.Lerp(A, B, t);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
