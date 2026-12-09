using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>A new page of the MARS ATLAS: a real NASA photo and what your find tells a scientist.
    /// It waits until you press E, Enter, Space or click.</summary>
    public static class AtlasCard
    {
        public static readonly System.Collections.Generic.List<string> Pages = new System.Collections.Generic.List<string>();

        public static IEnumerator Show(string title, string photo, Rect uv, string credit, params string[] lines)
        {
            if (!Pages.Contains(title)) Pages.Add(title);
            return Run("MARS ATLAS  ·  NEW PAGE", title, string.IsNullOrEmpty(photo) ? null : Resources.Load<Texture2D>(photo), uv, credit, lines);
        }

        /// <summary>The same card with a picture made in the game (for example a map), and its own top line. Not an atlas page.</summary>
        public static IEnumerator ShowPicture(string header, string title, Texture2D tex, string credit, params string[] lines) => Run(header, title, tex, new Rect(0, 0, 1, 1), credit, lines);

        public static IEnumerator ShowPicture(string header, string title, Texture2D tex, Rect uv, string credit, params string[] lines) => Run(header, title, tex, uv, credit, lines);

        static IEnumerator Run(string header, string title, Texture2D tex, Rect uv, string credit, string[] lines)
        {
            var g = new GameObject("AtlasCard");
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 60;
            var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            g.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)g.transform;
            var grp = g.AddComponent<CanvasGroup>(); grp.alpha = 0;
            var dim = UIX.Img(root, "Dim", new Color(0, 0, 0, 0.72f)); dim.rectTransform.Fill(-20);
            var panel = Hud.Glass(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 800), new Color(0.02f, 0.04f, 0.06f, 0.94f));
            var p = panel.transform;
            var head = UIX.Text(p, Loc.T(header), 22, HC.Amber, R.Bold); head.characterSpacing = 10;
            head.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(-80, 30));
            var t = UIX.Text(p, Loc.T(title), 50, HC.Text, R.Title); t.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(40, -62), new Vector2(-80, 64));
            // the photo (left)
            if (tex)
            {
                var frame = UIX.Img(p, "Frame", new Color(0, 0, 0, 0.55f)); frame.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(40, 90), new Vector2(620, -240));
                var img = UIX.Go("Photo", frame.transform).AddComponent<RawImage>(); img.texture = tex; img.uvRect = uv;
                var irt = img.rectTransform; irt.Fill(6);
                var fit = img.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = tex.width * uv.width / Mathf.Max(1f, tex.height * uv.height);
                var cr = UIX.Text(p, credit, 15, HC.Dim, R.Mono); cr.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 56), new Vector2(620, 26));
            }
            // the facts (right)
            var sb = new System.Text.StringBuilder();
            foreach (var l in lines) sb.Append("•  ").Append(Loc.T(l)).Append("\n\n");
            var body = UIX.Text(p, sb.ToString(), 27, HC.Text, R.Body); body.enableWordWrapping = true;
            body.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(tex ? 700 : 40, -150), new Vector2(tex ? -740 : -80, -240));
            var foot = UIX.Text(p, Loc.T("PRESS E OR CLICK TO CONTINUE"), 22, HC.Cyan, R.Bold, TextAlignmentOptions.Right); foot.characterSpacing = 6;
            foot.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 30), new Vector2(-80, 30));
            UIState.Push(); Sfx.Play("success", 0.6f);
            for (float a = 0; a < 1; a += Time.unscaledDeltaTime / 0.35f) { grp.alpha = a; yield return null; }
            grp.alpha = 1;
            yield return new WaitForSecondsRealtime(0.6f); // a short moment so a held key doesn't skip it
            if (SkipForTests && Story.TestDir != "") ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Story.TestDir, "atlas_" + Pages.Count + "_" + title.Length + ".png"));
            float shown = 0;
            while (!(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && !(SkipForTests && shown > 2.5f)) { shown += Time.unscaledDeltaTime; yield return null; }
            Sfx.Play("click");
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime / 0.25f) { grp.alpha = a; yield return null; }
            Object.Destroy(g); UIState.Pop();
        }

        /// <summary>Test mode: the card closes by itself after a short time.</summary>
        public static bool SkipForTests;
    }
}
