using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>The big LAUNCH WINDOW screen next to the rocket tower (made from the team's picture, Dec 13 2026):
    /// the countdown on top, a live map of the Sun, Earth and Mars in the middle (the planets sit where they really are
    /// on the game's date, and a dashed line shows the trip home), and the TIME TO LAUNCH bar at the bottom.
    /// A post under the screen opens the NAVIGATION computer (press E).</summary>
    public class TowerScreen : MonoBehaviour
    {
        public static TowerScreen I;
        const float W = 800, H = 660, ER = 100, MR = 152, BarW = 640; // Mars is 1.52 times farther from the Sun than Earth
        static readonly Vector2 C = new Vector2(0, -52); // the Sun (map centre), in canvas units from the middle
        static readonly Color Glowy = new Color(0.55f, 0.95f, 1f), EarthC = new Color(0.32f, 0.62f, 1f), MarsC = new Color(1f, 0.45f, 0.22f), Path = new Color(1f, 0.58f, 0.25f);
        RectTransform root, earth, mars, rocket, barFill; TextMeshProUGUI days, sub, earthLbl, marsLbl;
        readonly RectTransform[] dash = new RectTransform[18];
        static Sprite ring;

        /// <summary>Puts the screen's picture on the glass of the tower screen (local space: X right, Y up, the glass at Z = 0, seen from -Z).</summary>
        public static TowerScreen Build(Transform scr, Vector2 glassSize)
        {
            var g = new GameObject("ScreenCanvas", typeof(RectTransform));
            g.transform.SetParent(scr, false); g.transform.localPosition = new Vector3(0, 0, -0.07f);
            g.transform.localScale = new Vector3(glassSize.x / W, glassSize.y / H, 1);
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace;
            var t = g.AddComponent<TowerScreen>(); I = t; t.root = (RectTransform)g.transform; t.root.sizeDelta = new Vector2(W, H);
            t.Make();
            return t;
        }

        Image Img(string n, Color c, Sprite s, Vector2 pos, Vector2 size)
        {
            var i = UIX.Img(root, n, c, s); i.rectTransform.At(new Vector2(0.5f, 0.5f), pos, size); return i;
        }
        TextMeshProUGUI Txt(string s, float size, Color c, TMP_FontAsset f, Vector2 pos, Vector2 box)
        {
            var t = UIX.Text(root, s, size, c, f, TextAlignmentOptions.Center); t.rectTransform.At(new Vector2(0.5f, 0.5f), pos, box);
            t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = size * 0.5f; t.fontSizeMax = size;
            return t;
        }

        /// <summary>A thin circle line (one picture, drawn once).</summary>
        static Sprite Ring()
        {
            if (ring) return ring;
            const int N = 512; const float R0 = 250, Wd = 4f; var tx = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1 - Mathf.Abs(d - R0) / Wd)));
                }
            tx.SetPixels32(px); tx.Apply();
            return ring = Sprite.Create(tx, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }
        Image Circle(float r, Color c) => Img("Orbit", c, Ring(), C, Vector2.one * r * 2 * (256f / 250f));

        void Make()
        {
            // the faint grid behind everything (rings and a cross, like a radar)
            foreach (float r in new[] { 210f, 280f, 350f }) Circle(r, new Color(Glowy.r, Glowy.g, Glowy.b, 0.13f));
            Img("GridH", new Color(Glowy.r, Glowy.g, Glowy.b, 0.1f), null, new Vector2(0, C.y), new Vector2(W - 30, 2));
            Img("GridV", new Color(Glowy.r, Glowy.g, Glowy.b, 0.1f), null, new Vector2(0, 0), new Vector2(2, H - 30));
            var edge = UIX.Img(root, "Edge", new Color(Glowy.r, Glowy.g, Glowy.b, 0.45f), UISprites.RoundOutline); edge.rectTransform.Fill(10);
            // the countdown
            Txt("LAUNCH WINDOW TO EARTH", 40, Glowy, R.Title, new Vector2(0, 288), new Vector2(W - 60, 48)).characterSpacing = 4;
            days = Txt("", 92, new Color(0.88f, 1f, 1f), R.Title, new Vector2(0, 216), new Vector2(W - 60, 96)); days.fontStyle = FontStyles.Bold;
            sub = Txt("", 32, Glowy, R.Bold, new Vector2(0, 150), new Vector2(W - 60, 36));
            // the map: orbits, the Sun, the planets
            Circle(ER, new Color(EarthC.r, EarthC.g, EarthC.b, 0.95f));
            Circle(MR, new Color(MarsC.r, MarsC.g, MarsC.b, 0.95f));
            Img("SunGlow", new Color(1f, 0.72f, 0.2f, 0.6f), UISprites.Glow, C, new Vector2(150, 150));
            Img("SunRays", new Color(1f, 0.8f, 0.3f), Icons.Get("sun"), C, new Vector2(80, 80));
            Img("Sun", new Color(1f, 0.9f, 0.45f), UISprites.Circle, C, new Vector2(44, 44));
            for (int i = 0; i < dash.Length; i++) dash[i] = Img("Dash", Path, null, C, new Vector2(11, 4.5f)).rectTransform;
            rocket = Img("Rocket", Color.white, Icons.Get("rocket"), C, new Vector2(40, 40)).rectTransform;
            earth = Planet("Earth", EarthC, 36); mars = Planet("Mars", MarsC, 32);
            earthLbl = Txt("EARTH", 32, EarthC + new Color(0.2f, 0.2f, 0.1f), R.Bold, C, new Vector2(140, 28));
            marsLbl = Txt("MARS", 32, MarsC + new Color(0.1f, 0.15f, 0.1f), R.Bold, C, new Vector2(140, 28));
            // TIME TO LAUNCH: Mars (red) on the left, Earth (blue) on the right
            Txt("TIME TO LAUNCH", 28, new Color(0.45f, 1f, 0.6f), R.Bold, new Vector2(0, -236), new Vector2(400, 32)).characterSpacing = 3;
            var track = Img("BarTrack", new Color(0.15f, 0.24f, 0.32f, 0.95f), UISprites.Round, new Vector2(0, -268), new Vector2(BarW, 16)); track.pixelsPerUnitMultiplier = 22f / 8f;
            var fill = UIX.Img(track.transform, "Fill", new Color(0.42f, 1f, 0.6f), UISprites.Round); fill.pixelsPerUnitMultiplier = 22f / 8f;
            barFill = fill.rectTransform; barFill.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 0));
            foreach (var (x, c) in new[] { (-BarW / 2 - 4, new Color(1f, 0.3f, 0.25f)), (BarW / 2 + 4, new Color(0.3f, 0.65f, 1f)) })
            {
                Img("EndGlow", new Color(c.r, c.g, c.b, 0.55f), UISprites.Glow, new Vector2(x, -268), new Vector2(60, 60));
                Img("End", c, UISprites.Circle, new Vector2(x, -268), new Vector2(24, 24));
            }
            Txt("PRESS E AT THE SCREEN: NAVIGATION", 20, new Color(Glowy.r, Glowy.g, Glowy.b, 0.75f), R.Bold, new Vector2(0, -304), new Vector2(W - 80, 26)).characterSpacing = 3;
        }

        RectTransform Planet(string n, Color c, float size)
        {
            var glow = UIX.Img(root, n + "Glow", new Color(c.r, c.g, c.b, 0.55f), UISprites.Glow); glow.rectTransform.At(new Vector2(0.5f, 0.5f), C, Vector2.one * size * 2.6f);
            var p = UIX.Img(glow.transform, n, c, UISprites.Circle); p.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
            var shine = UIX.Img(p.transform, "Shine", new Color(1, 1, 1, 0.35f), UISprites.Circle); shine.rectTransform.At(new Vector2(0.35f, 0.65f), Vector2.zero, Vector2.one * size * 0.35f);
            return glow.rectTransform;
        }

        /// <summary>Updates the screen. days &gt; 0: the countdown; 0: the window is open. progress: 0..1 of the wait.</summary>
        public void Set(int daysLeft, string dateText, DateTime today, float progress)
        {
            if (daysLeft > 0)
            {
                days.text = string.Format("{0} DAYS", daysLeft); days.color = new Color(0.88f, 1f, 1f);
                sub.text = string.Format("{0}  ·  {1} MONTHS", dateText, (daysLeft / 30.4f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            else { days.text = "WINDOW OPEN!"; days.color = new Color(0.5f, 1f, 0.62f); sub.text = "GO TO THE LAUNCH CONSOLE"; }
            barFill.sizeDelta = new Vector2(Mathf.Clamp01(progress) * BarW, 0);

            // where the planets are on this date (simple round orbits, the same sums as the NAVIGATION computer)
            double d = (today - new DateTime(2000, 1, 1, 12, 0, 0)).TotalDays;
            double le = (100.464 + 0.98560910 * d) * Mathf.Deg2Rad, lm = (355.433 + 0.52403840 * d) * Mathf.Deg2Rad;
            Vector2 pe = C + new Vector2((float)Math.Cos(le), (float)Math.Sin(le)) * ER, pm = C + new Vector2((float)Math.Cos(lm), (float)Math.Sin(lm)) * MR;
            earth.anchoredPosition = pe; mars.anchoredPosition = pm;
            earthLbl.rectTransform.anchoredPosition = pe + (pe - C).normalized * 44; marsLbl.rectTransform.anchoredPosition = pm + (pm - C).normalized * 46;
            // the trip home: a dashed curve from Mars to Earth that bends away from the Sun
            var mid = (pe + pm) / 2; var off = mid - C; // (labels: 40 units out from the Sun side)
            if (off.magnitude < 30) off = Vector2.Perpendicular(pe - pm);
            var ctrl = mid + off.normalized * 46;
            Vector2 Bez(float t) => (1 - t) * (1 - t) * pm + 2 * (1 - t) * t * ctrl + t * t * pe;
            for (int i = 0; i < dash.Length; i++)
            {
                float t = (i + 0.5f) / dash.Length * 0.88f + 0.06f;
                var a = Bez(t); var tan = Bez(t + 0.01f) - a;
                dash[i].anchoredPosition = a; dash[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg);
            }
            { var a = Bez(0.6f); var tan = Bez(0.61f) - a; rocket.anchoredPosition = a; rocket.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90); }
        }
    }
}
