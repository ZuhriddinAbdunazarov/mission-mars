using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>The shelter door keypad. The code (1122) is printed at the end of the Junior Astronaut Handbook,
    /// and shown on a sticky note next to the keypad so nobody gets stuck. Click the buttons or type the numbers.</summary>
    public class Keypad : MonoBehaviour
    {
        public const string Code = "1122";
        string typed = ""; int wrong; bool done;
        TextMeshProUGUI display, help;
        Image screen;

        /// <summary>Show the keypad and wait until the right code is typed.</summary>
        public static IEnumerator Ask()
        {
            var g = new GameObject("Keypad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var cv = g.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 80;
            var sc = g.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1600, 900); sc.matchWidthOrHeight = 0.5f;
            var k = g.AddComponent<Keypad>(); k.Build((RectTransform)g.transform);
            UIState.Push();
            Sfx.Play("beep", 0.5f);
            while (!k.done) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            UIState.Pop(); Computers.ClosedFrame = Time.frameCount;
            Destroy(g);
        }

        static void Put(RectTransform rt, float x, float y, float w, float h) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h); }

        static readonly Color LcdBack = new Color(0.04f, 0.15f, 0.07f), LcdText = new Color(0.42f, 1f, 0.52f);
        static Texture2D stripeTex;
        /// <summary>Yellow-and-black hazard stripes (drawn once, repeats sideways).</summary>
        static Texture2D Stripes()
        {
            if (stripeTex) return stripeTex;
            const int W = 64, H = 32; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = ((x + y) % 32) < 16 ? new Color32(240, 186, 40, 255) : new Color32(30, 28, 24, 255);
            t.SetPixels32(px); t.Apply(); return stripeTex = t;
        }

        /// <summary>A raised key: a dark shadow under it, a vertical metal fade, dark numbers (red CLEAR and green OPEN have white words).</summary>
        Button Key(RectTransform panel, string key, float x, float y)
        {
            const float W = 132, H = 80;
            var sh = UIX.Img(panel, "KeyShadow", new Color(0.08f, 0.08f, 0.09f, 0.9f), UISprites.Round); sh.pixelsPerUnitMultiplier = 1.8f; Put(sh.rectTransform, x, y - 6, W + 4, H + 2);
            string label = key == "C" ? "CLEAR" : key == "OK" ? "OPEN!" : key;
            var b = UIX.Button(panel, label, () => Press(key), W, H, key.Length > 1 || key == "C" ? 26 : 42, Color.white);
            Put((RectTransform)b.transform, x, y, W, H);
            if (key == "C") SK.Style(b, SK.Kind.Red);
            else if (key == "OK") SK.Style(b, SK.Kind.Green);
            else
            {
                SK.Style(b, SK.Kind.Green); // a filled button, then metal colours
                var g = b.GetComponent<UIGradient>(); g.A = new Color(0.9f, 0.91f, 0.92f); g.B = new Color(0.6f, 0.62f, 0.64f);
                b.transform.Find("Outline").GetComponent<Image>().color = new Color(0.32f, 0.33f, 0.35f);
            }
            var lbl = b.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            var tc = key == "C" || key == "OK" ? Color.white : new Color(0.14f, 0.15f, 0.17f);
            lbl.color = tc; lbl.font = R.Bold; b.GetComponent<UIButtonFx>().LabelBase = tc;
            if (key == "C" || key == "OK") { lbl.outlineWidth = 0.15f; lbl.outlineColor = new Color32(0, 0, 0, 120); }
            return b;
        }

        void Build(RectTransform root)
        {
            // (Dec 13, from the team's picture) an old, heavy METAL door panel: hazard stripes, screws, a green LCD, raised grey keys
            var shade = UIX.Img(root, "Shade", new Color(0.01f, 0.015f, 0.02f, 0.65f), null, true); shade.rectTransform.Fill();
            var shadow = UIX.Img(root, "PanelShadow", new Color(0, 0, 0, 0.7f), UISprites.Shadow); Put(shadow.rectTransform, -60, -14, 560 + 68, 760 + 68);
            var pimg = UIX.Img(root, "Panel", Color.white, UISprites.Round, true); var panel = pimg.rectTransform; Put(panel, -60, 0, 560, 760);
            { var pg = pimg.gameObject.AddComponent<UIGradient>(); pg.A = new Color(0.44f, 0.45f, 0.47f); pg.B = new Color(0.3f, 0.31f, 0.33f); pg.Angle = -70; }
            var rim = UIX.Img(panel, "Rim", new Color(0.18f, 0.18f, 0.2f), UISprites.Edge3); rim.rectTransform.Fill();
            var shine = UIX.Img(panel, "Shine", new Color(1, 1, 1, 0.08f), UISprites.RoundOutline); shine.rectTransform.Fill(5);
            // hazard stripes along the top
            var st = new GameObject("Stripes").AddComponent<RawImage>(); st.transform.SetParent(panel, false); st.texture = Stripes(); Put(st.rectTransform, 0, 352, 400, 24);
            st.uvRect = new Rect(0, 0, 400f / 48f, 1);
            // four screws
            foreach (var p in new[] { new Vector2(-245, 345), new Vector2(245, 345), new Vector2(-245, -345), new Vector2(245, -345) })
            {
                var sc = UIX.Img(panel, "Screw", new Color(0.22f, 0.23f, 0.25f), UISprites.Circle); Put(sc.rectTransform, p.x, p.y, 28, 28);
                var hl = UIX.Img(sc.transform, "Light", new Color(0.62f, 0.63f, 0.65f), UISprites.Circle); hl.rectTransform.Fill(4);
                var slot = UIX.Img(sc.transform, "Slot", new Color(0.18f, 0.18f, 0.2f)); slot.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 4)); slot.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);
            }
            var title = UIX.Text(panel, "SHELTER DOOR", 56, Color.white, R.Kid, TextAlignmentOptions.Center); title.fontStyle = FontStyles.Bold;
            title.enableVertexGradient = true; title.colorGradient = new VertexGradient(new Color(1f, 0.78f, 0.32f), new Color(1f, 0.78f, 0.32f), new Color(0.96f, 0.45f, 0.1f), new Color(0.96f, 0.45f, 0.1f));
            title.outlineWidth = 0.22f; title.outlineColor = new Color32(70, 30, 8, 255);
            title.enableWordWrapping = false; title.enableAutoSizing = true; title.fontSizeMin = 26; title.fontSizeMax = 56; Put(title.rectTransform, 0, 292, 500, 70);
            var sub = UIX.Text(panel, "Type the 4-number door code", 25, Color.white, R.KidBody, TextAlignmentOptions.Center); sub.fontStyle = FontStyles.Bold;
            sub.outlineWidth = 0.15f; sub.outlineColor = new Color32(20, 20, 22, 200); sub.enableAutoSizing = true; sub.fontSizeMin = 15; sub.fontSizeMax = 25; Put(sub.rectTransform, 0, 240, 500, 34);
            // the green LCD, set deep into a lighter metal frame
            var bezel = UIX.Img(panel, "Bezel", new Color(0.55f, 0.56f, 0.58f), UISprites.Round); Put(bezel.rectTransform, 0, 156, 450, 124); bezel.pixelsPerUnitMultiplier = 1.4f;
            { var be = UIX.Img(bezel.transform, "Edge", new Color(0.2f, 0.2f, 0.22f), UISprites.RoundOutline); be.pixelsPerUnitMultiplier = 1.4f; be.rectTransform.Fill(); }
            screen = UIX.Img(bezel.transform, "Screen", LcdBack, UISprites.Round); screen.rectTransform.Fill(14); screen.pixelsPerUnitMultiplier = 2f;
            { var se = UIX.Img(screen.transform, "Edge", new Color(0, 0, 0, 0.6f), UISprites.Edge3); se.pixelsPerUnitMultiplier = 2f; se.rectTransform.Fill(); }
            var lcdGlow = UIX.Img(screen.transform, "Glow", new Color(0.4f, 1f, 0.5f, 0.12f), UISprites.Glow); lcdGlow.rectTransform.Fill(-10);
            display = UIX.Text(screen.transform, "_ _ _ _", 70, LcdText, R.Bold, TextAlignmentOptions.Center); display.characterSpacing = 14; display.rectTransform.Fill();
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < keys.Length; i++) Key(panel, keys[i], -146 + (i % 3) * 146, 36 - (i / 3) * 96);
            help = UIX.Text(panel, "", 19, Color.white, R.KidBody, TextAlignmentOptions.Center); help.fontStyle = FontStyles.Bold; Put(help.rectTransform, 0, -318, 470, 40);
            help.enableAutoSizing = true; help.fontSizeMin = 13; help.fontSizeMax = 19;
            // the sticky note with the code (from the end of the Handbook), with a strip of tape
            var noteImg = UIX.Img(root, "Note", new Color(1f, 0.92f, 0.5f), UISprites.Round); noteImg.pixelsPerUnitMultiplier = 4f; var note = noteImg.rectTransform; Put(note, 400, -40, 270, 240);
            note.localRotation = Quaternion.Euler(0, 0, 7);
            var tape = UIX.Img(note, "Tape", new Color(0.95f, 0.9f, 0.7f, 0.75f)); tape.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(110, 30)); tape.rectTransform.localRotation = Quaternion.Euler(0, 0, -4);
            var nt = UIX.Text(note, "JUNIOR ASTRONAUT HANDBOOK\nend of the book:\n<size=60><b>1122</b></size>", 22, new Color(0.15f, 0.12f, 0.05f), R.Kid, TextAlignmentOptions.Center);
            nt.rectTransform.Fill(16);
        }

        void Update()
        {
            if (done) return;
            for (int d = 0; d <= 9; d++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + d) || Input.GetKeyDown(KeyCode.Keypad0 + d)) Press(d.ToString());
            if (Input.GetKeyDown(KeyCode.Backspace)) Press("C");
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Press("OK");
        }

        void Press(string key)
        {
            if (done) return;
            Sfx.Play("click", 0.6f, 1.2f);
            if (key == "C") typed = "";
            else if (key == "OK") { Check(); return; }
            else if (typed.Length < 4) typed += key;
            Show();
            if (typed.Length == 4) Check();
        }

        void Show()
        {
            var s = ""; for (int i = 0; i < 4; i++) s += (i < typed.Length ? typed[i].ToString() : "_") + (i < 3 ? " " : "");
            display.text = s;
        }

        void Check()
        {
            if (typed == Code)
            {
                done = true; display.text = "OPEN"; display.color = LcdText; screen.color = new Color(0.06f, 0.28f, 0.12f);
                Sfx.Play("success", 0.7f); help.text = "Code accepted. Welcome, Commander!";
                return;
            }
            wrong++; typed = ""; Show();
            Sfx.Play("alarm", 0.4f, 1.4f); StartCoroutine(Flash());
            help.text = wrong >= 3 ? "Look at the yellow note: the code is 1 1 2 2" : "Wrong code. Look at the end of your Handbook!";
            if (wrong == 3 && Game.Hud) Game.Hud.Say("The code is in your Handbook: 1, 1, 2, 2!", 5);
        }

        IEnumerator Flash()
        {
            for (int i = 0; i < 3; i++) { screen.color = new Color(0.35f, 0.04f, 0.03f); yield return new WaitForSecondsRealtime(0.08f); screen.color = LcdBack; yield return new WaitForSecondsRealtime(0.08f); }
        }
    }
}
