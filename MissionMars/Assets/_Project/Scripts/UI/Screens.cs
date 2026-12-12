using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MissionMars
{
    public class Puzzle
    {
        public string Q, Explain, Hint; public string[] A; public int Correct; public string Fact;
        public Puzzle(string q, string[] a, int c, string hint, string explain) { Q = q; A = a; Correct = c; Hint = hint; Explain = explain; }
    }

    public static class Puzzles
    {
        // Easy questions, two per rocket detail. Every answer is in the Junior Astronaut Handbook (the book).
        public static readonly Puzzle[][] Sets =
        {
            new[] { // Engine Nozzle (book: "Parts of a Rocket" + "How to Build a Rocket")
                new Puzzle("What does the ENGINE NOZZLE do?", new[]{ "Pushes gas DOWN, rocket goes UP", "Keeps the astronauts warm", "Stores food", "Talks to Earth" }, 0,
                    "Look at the bottom of a rocket during launch: fire comes out!", "Hot gas shoots DOWN out of the nozzle. Push down, go up!"),
                new Puzzle("Where do the ENGINES go on a rocket?", new[]{ "On the top", "At the bottom", "In the middle", "On the side door" }, 1,
                    "Fire comes out of the engines. Where does the fire come out?", "Engines always go at the BOTTOM. That's step 1!"),
                new Puzzle("A rocket flies like a balloon when you let it go. Why?", new[]{ "Air rushes out the back and pushes it forward", "Balloons are magic", "The wind blows it", "It is very light" }, 0,
                    "Look at page 6 of the book: Push Down, Go Up!", "Gas goes one way, the rocket goes the other: Newton's Third Law!"),
                new Puzzle("Rockets are built…", new[]{ "From the top down", "From the bottom up", "Lying on the side", "In any order" }, 1,
                    "Like a tower of blocks!", "Bottom up: engines first, then fuel, then the computer on top."),
            },
            new[] { // Fuel Pump
                new Puzzle("What does the FUEL PUMP of a rocket engine do?", new[]{ "Turns on the lights", "Pushes LOTS of fuel into the engine, very fast", "Makes oxygen", "Steers the rocket" }, 1,
                    "A big engine is very thirsty!", "The pump pushes TONNES of fuel into the engine every second!"),
                new Puzzle("Which machine makes OXYGEN from Mars air?", new[]{ "MOXIE", "The fuel tank", "The radio", "The parachute" }, 0,
                    "It's the machine you carried into the bunker!", "MOXIE turns Mars air into oxygen. NASA tested it on Mars!"),
                new Puzzle("What is Mars air mostly made of?", new[]{ "Oxygen", "Carbon dioxide", "Helium", "Water" }, 1,
                    "It is the gas we breathe OUT.", "Mars air is 95% carbon dioxide. We can't breathe it!"),
                new Puzzle("Where can astronauts find water on Mars?", new[]{ "In rivers", "From rain", "Ice under the ground", "In the oceans" }, 2,
                    "NASA's orbiters found it with radar.", "Mars has ice under the ground. We melt it into water."),
            },
            new[] { // Flight Computer
                new Puzzle("The FLIGHT COMPUTER is like the rocket's…", new[]{ "Legs", "Lunchbox", "Brain", "Wheels" }, 2,
                    "Which part of YOU thinks and decides?", "The flight computer is the rocket's BRAIN. It steers the rocket."),
                new Puzzle("How often do Earth and Mars line up for the trip home?", new[]{ "Every day", "Every week", "About every 2 years", "Never" }, 2,
                    "Look at the timer on top of the bunker!", "Earth and Mars line up about every 26 months."),
                new Puzzle("What do we call one day on Mars?", new[]{ "A moon", "A sol", "An orbit", "A week" }, 1,
                    "It sounds like the Latin word for Sun.", "A sol is 24 hours 39 minutes: a bit longer than ours."),
                new Puzzle("How long does a radio message take from Mars to Earth?", new[]{ "1 second", "3 to 22 minutes", "1 whole day", "1 year" }, 1,
                    "Mars is VERY far away. Look at page 4.", "Mars is SO far: a radio message takes 3 to 22 minutes."),
            },
        };
    }

    /// <summary>All full-screen menus: title, pause, puzzle, NASA data, ending.</summary>
    public class Screens : MonoBehaviour
    {
        public static Screens I;
        RectTransform root;
        CanvasGroup title, pause, puzzle, data, ending, controls;
        // puzzle
        TextMeshProUGUI pzHeader, pzTitle, pzQ, pzFeedback, pzCounter; readonly List<(Button b, Image bg, TextMeshProUGUI t)> pzBtns = new List<(Button, Image, TextMeshProUGUI)>();
        Button pzNext; int pzChosen = -1; bool pzContinue;
        public int FirstTry, Total;
        // ending
        TextMeshProUGUI endStats;
        public Action OnPlay, OnQuit, OnRestart;
        bool dataFromPause;

        public static Screens Create()
        {
            var g = new GameObject("Screens");
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50;
            var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            g.AddComponent<GraphicRaycaster>();
            var s = g.AddComponent<Screens>(); I = s; s.root = (RectTransform)g.transform; s.Build(); return s;
        }

        CanvasGroup Layer(string n, bool dim)
        {
            var g = UIX.Go(n, root).AddComponent<CanvasGroup>(); ((RectTransform)g.transform).Fill();
            if (dim)
            {
                var d = UIX.Img(g.transform, "Dim", new Color(0.0f, 0.01f, 0.02f, 0.78f), null, true); d.rectTransform.Fill();
                var v = UIX.Img(g.transform, "Vig", new Color(0, 0, 0, 0.6f), UISprites.Vignette); v.rectTransform.Fill(-40);
            }
            g.alpha = 0; g.blocksRaycasts = false; g.interactable = false; g.gameObject.SetActive(false);
            return g;
        }

        static Image Card(Transform p, Vector2 size, Color accent)
        {
            var c = UIX.Img(p, "Card", new Color(0.02f, 0.035f, 0.05f, 0.94f), UISprites.Round, true); c.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var o = UIX.Img(c.transform, "Line", new Color(accent.r, accent.g, accent.b, 0.35f), UISprites.RoundOutline); o.rectTransform.Fill();
            var top = UIX.Img(c.transform, "Top", new Color(accent.r, accent.g, accent.b, 0.1f), UISprites.HGradient); top.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -2), new Vector2(-4, 100));
            UIX.Corners(c.transform, accent, 20);
            return c;
        }

        static Button Btn(Transform p, string label, Action a, Vector2 pos, float w = 380, float h = 64, Color? accent = null, Vector2? anchor = null)
        {
            var b = UIX.Button(p, label, a, w, h, 24, accent ?? HC.Cyan);
            var rt = (RectTransform)b.transform; rt.At(anchor ?? new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            return b;
        }

        void Build()
        {
            // ---------------- TITLE ----------------
            // Like a real game's start screen: one big picture (the astronaut waving on Mars, the base, the rover and the rocket),
            // the name at the top left, ONE menu column under it (the chosen line glows orange; W/S or the mouse moves it),
            // the keys at the bottom right, sound + language at the top right, and the real 3D NOVA floating next to the astronaut.
            title = Layer("Title", false);
            var bgTex = Resources.Load<Texture2D>("Tex/TitleBg");
            RectTransform picture = (RectTransform)title.transform;
            if (bgTex)
            {
                var bg = new GameObject("Picture").AddComponent<RawImage>(); bg.transform.SetParent(title.transform, false);
                bg.texture = bgTex; bg.raycastTarget = false;
                bg.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = bgTex.width / (float)bgTex.height;
                picture = bg.rectTransform;
            }
            // dark on the left (the menu reads well on the bright sky) and a little dark along the bottom
            var shadeL = UIX.Img(title.transform, "ShadeLeft", new Color(0.015f, 0.02f, 0.035f, 0.94f), UISprites.HGradient);
            shadeL.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(1250, 0));
            var shadeB = UIX.Img(title.transform, "ShadeBottom", new Color(0.015f, 0.02f, 0.035f, 0.7f), UISprites.VGradient);
            shadeB.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 200));

            // the real NOVA, floating in the sky between the astronaut and the rocket (it moves with the picture on any screen shape)
            BuildTitleNova(picture);

            // the name: MISSION (white) over MARS (orange), with a soft shadow, then THE 2-YEAR WINDOW between two lines
            var tp = UIX.Go("Head", title.transform).RT(); tp.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -60), new Vector2(640, 330));
            titleHead = tp; tp.gameObject.AddComponent<CanvasGroup>();
            for (int sh = 0; sh < 2; sh++)
            {
                Vector2 o = sh == 0 ? new Vector2(5, -6) : Vector2.zero;
                var m1 = UIX.Text(tp, "MISSION", 150, sh == 0 ? new Color(0, 0, 0, 0.55f) : Color.white, R.Title, TextAlignmentOptions.Left);
                m1.enableWordWrapping = false; m1.enableAutoSizing = true; m1.fontSizeMin = 60; m1.fontSizeMax = 150; m1.characterSpacing = 4; m1.fontStyle = FontStyles.Bold;
                m1.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), o, new Vector2(0, 150));
                var m2 = UIX.Text(tp, "MARS", 168, sh == 0 ? new Color(0.2f, 0.04f, 0, 0.6f) : Color.white, R.Title, TextAlignmentOptions.Left);
                m2.enableWordWrapping = false; m2.enableAutoSizing = true; m2.fontSizeMin = 60; m2.fontSizeMax = 168; m2.characterSpacing = 6; m2.fontStyle = FontStyles.Bold;
                m2.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), o + new Vector2(0, -128), new Vector2(0, 170));
                if (sh == 1)
                {
                    m1.enableVertexGradient = true; m1.colorGradient = new VertexGradient(Color.white, Color.white, new Color(0.93f, 0.87f, 0.78f), new Color(0.93f, 0.87f, 0.78f));
                    var top = new Color(1f, 0.66f, 0.28f); var bot = new Color(0.93f, 0.3f, 0.07f);
                    m2.enableVertexGradient = true; m2.colorGradient = new VertexGradient(top, top, bot, bot);
                }
            }
            var t2 = UIX.Text(tp, "THE 2-YEAR WINDOW", 28, new Color(0.92f, 0.9f, 0.86f), R.Bold, TextAlignmentOptions.Center); t2.characterSpacing = 12;
            t2.enableWordWrapping = false; t2.enableAutoSizing = true; t2.fontSizeMin = 16; t2.fontSizeMax = 28;
            t2.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(300, -298), new Vector2(420, 36));
            for (int s = -1; s <= 1; s += 2)
            {
                var ln = UIX.Img(tp, "Line", new Color(1, 1, 1, 0.45f));
                ln.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(300 + s * 215, -316), new Vector2(84, 2));
            }

            // the menu: one column of big lines. START MISSION is chosen first.
            var mp = UIX.Go("Menu", title.transform).RT(); mp.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(100, -440), new Vector2(MenuW, 600));
            titlePanel = mp;
            menuLine = UIX.Img(mp, "Rail", new Color(1, 1, 1, 0.16f)).rectTransform;
            startItem = AddItem("START MISSION", "play", () => OnPlay?.Invoke());
            AddItem("NASA DATA", "data", () => OpenData(false));
            AddItem("HOW TO PLAY", "question", () => Show(controls, true));
            AddItem("HANDBOOK", "book", () => Application.OpenURL(BookUrl));
            AddItem("SETTINGS", "gear", () => OpenSettings());
            if (Application.platform != RuntimePlatform.WebGLPlayer) AddItem("QUIT", "exit", () => { if (OnQuit != null) OnQuit(); else Application.Quit(); });
            LayoutMenu(); SelectItem(0, false);

            // top right: GitHub, sound on/off, language
            titleSound = CornerBtn(new Vector2(-140, -56), "sound", null, () => { AudioManager.MusicOn = !AudioManager.MusicOn; RefreshSettings(); });
            titleMute = UIX.Img(titleSound.transform, "Off", new Color(1f, 0.35f, 0.3f)); titleMute.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 5)); titleMute.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var langCorner = CornerBtn(new Vector2(-56, -56), null, "EN", () => { Loc.Set(!Loc.RU); RefreshSettings(); });
            titleLang = langCorner.GetComponentInChildren<TextMeshProUGUI>();
            CornerBtn(new Vector2(-224, -56), "github", null, () => Application.OpenURL(GithubUrl));

            // bottom left: what this is, and where everything comes from
            var made = UIX.Text(title.transform, "NASA SPACE APPS 2026  ·  MADE WITH REAL NASA DATA", 20, new Color(1, 1, 1, 0.86f), R.Bold, TextAlignmentOptions.BottomLeft); made.characterSpacing = 3;
            made.enableWordWrapping = false; made.enableAutoSizing = true; made.fontSizeMin = 12; made.fontSizeMax = 20;
            made.rectTransform.Set(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(104, 70), new Vector2(900, 28));
            var crd = UIX.Text(title.transform, "Astronaut and ice cave models: Jungle Jim (CC-BY)  ·  Mars model: JanesBT (CC-BY)  ·  Sounds: Kenney (CC0)  ·  Music: OpenGameArt (CC0)  ·  Not an official NASA product", 14, new Color(1, 1, 1, 0.55f), R.Body, TextAlignmentOptions.BottomLeft);
            crd.enableWordWrapping = false; crd.enableAutoSizing = true; crd.fontSizeMin = 9; crd.fontSizeMax = 14;
            crd.rectTransform.Set(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(104, 40), new Vector2(1000, 22));

            // bottom right: the keys
            var keys = UIX.Img(title.transform, "Keys", new Color(0.02f, 0.03f, 0.05f, 0.62f), UISprites.Round);
            keys.rectTransform.Set(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 40), new Vector2(10, 58));
            var kOut = UIX.Img(keys.transform, "Edge", new Color(1, 1, 1, 0.18f), UISprites.RoundOutline); kOut.rectTransform.Fill();
            kOut.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var hl = keys.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.padding = new RectOffset(16, 20, 10, 10); hl.spacing = 10; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            keys.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach (var (key, word) in new[] { ("ENTER", "Select"), ("W / S", "Move"), ("ESC", "Back") })
            {
                var cap = UIX.Img(keys.transform, "Key", new Color(1, 1, 1, 0.1f), UISprites.Round);
                var ce = UIX.Img(cap.transform, "Edge", new Color(1, 1, 1, 0.55f), UISprites.RoundOutline); ce.rectTransform.Fill(); ce.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var cl = cap.gameObject.AddComponent<HorizontalLayoutGroup>(); cl.padding = new RectOffset(10, 10, 4, 4); cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandWidth = false;
                var kt = UIX.Text(cap.transform, key, 17, Color.white, R.Bold, TextAlignmentOptions.Center); kt.enableWordWrapping = false; kt.characterSpacing = 2;
                var wt = UIX.Text(keys.transform, word, 22, new Color(1, 1, 1, 0.9f), R.Body, TextAlignmentOptions.MidlineLeft); wt.enableWordWrapping = false;
                wt.gameObject.AddComponent<LayoutElement>().minWidth = 10; wt.margin = new Vector4(0, 0, 10, 0);
            }



            // ---------------- CONTROLS ----------------
            controls = Layer("Controls", true);
            string[,] rows = { { "W A S D", "Walk" }, { "MOUSE", "Look around (arrow keys turn too)" }, { "SHIFT", "Tap: run (tap again: walk)" }, { "SPACE", "Jump: 2 seconds in the air (Mars gravity is 38%)" }, { "E", "Use / pick up / close a card" }, { "V", "See your astronaut (back view)" }, { "HOLD RIGHT MOUSE", "Look all around you (360°)" }, { "WHEEL", "Zoom in the back view" }, { "1 – 6", "Choose an item in your bag" }, { "F / RIGHT CLICK", "Eat the food in your bag" }, { "C", "Open your NASA card album" }, { "H", "Stuck? NOVA helps" }, { "ENTER", "Skip NOVA's message" }, { "HOLD SPACE", "Skip a film" }, { "ESC", "Pause" } };
            int nRows = rows.GetLength(0); const float RowH = 50;
            var cc = Card(controls.transform, new Vector2(1060, 130 + nRows * RowH + 110), HC.Cyan);
            cc.color = new Color(0.02f, 0.035f, 0.05f, 1f); // solid: the pause menu never shows through
            var ch = UIX.Text(cc.transform, "CONTROLS", 34, HC.Text, R.Title, TextAlignmentOptions.Center); ch.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(0, 50));
            for (int i = 0; i < nRows; i++)
            {   // one line per row: long words (Russian) shrink a little instead of running into the next row
                if (i % 2 == 0) { var band = UIX.Img(cc.transform, "Band" + i, new Color(1, 1, 1, 0.035f), UISprites.Round); band.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -106 - i * RowH), new Vector2(-60, RowH - 4)); }
                var k = UIX.Text(cc.transform, rows[i, 0], 24, HC.Cyan, R.Bold, TextAlignmentOptions.MidlineRight); k.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -106 - i * RowH), new Vector2(330, RowH - 4));
                k.enableWordWrapping = false; k.enableAutoSizing = true; k.fontSizeMin = 13; k.fontSizeMax = 24;
                var v = UIX.Text(cc.transform, rows[i, 1], 24, HC.Text, R.Body, TextAlignmentOptions.MidlineLeft); v.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(400, -106 - i * RowH), new Vector2(620, RowH - 4));
                v.enableWordWrapping = false; v.enableAutoSizing = true; v.fontSizeMin = 14; v.fontSizeMax = 24;
            }
            Btn(cc.transform, "BACK", () => Show(controls, false), new Vector2(0, 44), 260, 56, HC.Cyan, new Vector2(0.5f, 0));

            // ---------------- PAUSE ----------------
            // the same look as the start menu: a big title, then one column of wide buttons with icons
            pause = Layer("Pause", true);
            var pglow = UIX.Img(pause.transform, "Glow", new Color(1f, 0.45f, 0.15f, 0.08f), UISprites.Glow);
            pglow.rectTransform.Set(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 1100));
            for (int sh = 0; sh < 2; sh++)
            {
                var pt = UIX.Text(pause.transform, "PAUSED", 104, sh == 0 ? new Color(0.25f, 0.06f, 0.02f, 0.85f) : Color.white, R.Title, TextAlignmentOptions.Center); pt.characterSpacing = 16;
                pt.enableWordWrapping = false; pt.enableAutoSizing = true; pt.fontSizeMin = 50; pt.fontSizeMax = 104;
                pt.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(sh == 0 ? 6 : 0, sh == 0 ? -118 : -110), new Vector2(1200, 130));
            }
            var psub = UIX.Text(pause.transform, "Take a break, astronaut! Mars will wait for you.", 24, HC.Amber, R.Bold, TextAlignmentOptions.Center);
            psub.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(1000, 34));
            {
                const float PW = 640, PG = 12; float phalf = (PW - PG) / 2, py = 0;
                var col = UIX.Go("Column", pause.transform).RT(); col.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -306), new Vector2(PW, 600));
                Color fill = new Color(0.1f, 0.12f, 0.16f, 0.9f);
                RectTransform Box(Vector2 pos, Vector2 size) { var h = UIX.Go("Box", col).RT(); h.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, size); return h; }
                void Row(string l1, Action a1, string i1, Color c1, string l2 = null, Action a2 = null, string i2 = null, Color c2 = default)
                {
                    if (l2 == null) TitleBtn(Box(new Vector2(0, py), new Vector2(PW, 66)), l1, a1, PW, 66, fill, c1, 24, i1);
                    else
                    {
                        TitleBtn(Box(new Vector2(-(phalf + PG) / 2, py), new Vector2(phalf, 66)), l1, a1, phalf, 66, fill, c1, 24, i1);
                        TitleBtn(Box(new Vector2((phalf + PG) / 2, py), new Vector2(phalf, 66)), l2, a2, phalf, 66, fill, c2, 24, i2);
                    }
                    py -= 66 + PG;
                }
                TitleBtn(Box(new Vector2(0, py), new Vector2(PW, 80)), "RESUME", () => TogglePause(false), PW, 80, new Color(0.9f, 0.38f, 0.1f, 0.97f), HC.Amber, 32, "play");
                py -= 80 + PG + 2;
                Row("NASA DATA", () => OpenData(true), "data", HC.Cyan, "CONTROLS", () => Show(controls, true), "mouse", HC.Cyan);
                Row("SETTINGS", () => OpenSettings(), "gear", HC.Cyan, "RESTART MISSION", () => { TogglePause(false); OnRestart?.Invoke(); }, "restart", HC.Amber);
                Row("HANDBOOK", () => Application.OpenURL(BookUrl), "book", HC.Green, "GITHUB", () => Application.OpenURL(GithubUrl), "github", HC.Green);
                if (Application.platform != RuntimePlatform.WebGLPlayer) Row("QUIT GAME", () => Application.Quit(), "exit", HC.Cyan);
                var hint = UIX.Text(col, "Press ESC to go back to the game", 18, new Color(1, 1, 1, 0.55f), R.Body, TextAlignmentOptions.Center);
                hint.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, py - 10), new Vector2(PW, 26));
            }

            // ---------------- SETTINGS ----------------
            settings = Layer("Settings", true);
            var sc = Card(settings.transform, new Vector2(760, 560), HC.Cyan);
            var sth = UIX.Text(sc.transform, "SETTINGS", 40, HC.Text, R.Title, TextAlignmentOptions.Center); sth.characterSpacing = 10;
            sth.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(0, 56));
            string[] setNames = { "MUSIC & SOUND", "LANGUAGE", "MOUSE SPEED" };
            string[] setIcons = { "sound", "globe", "mouse" };
            for (int i = 0; i < 3; i++)
            {
                float ry = -130 - i * 104;
                var rowBg = UIX.Img(sc.transform, "Row" + i, new Color(1, 1, 1, 0.05f), UISprites.Round); rowBg.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, ry), new Vector2(-80, 88));
                var ic = UIX.Img(rowBg.transform, "Icon", HC.Cyan, Icons.Get(setIcons[i])); ic.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(36, 36));
                var lb = UIX.Text(rowBg.transform, setNames[i], 26, HC.Text, R.Bold, TextAlignmentOptions.Left); lb.characterSpacing = 4;
                lb.rectTransform.Set(new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(78, 0), new Vector2(-78, 0));
            }
            RectTransform SBox(int i, float x, float w) { var h = UIX.Go("Box", sc.transform).RT(); h.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(x, -130 - i * 104 - 44), new Vector2(w, 60)); return h; }
            musicBtn = TitleBtn(SBox(0, -56, 240), "ON", () => { AudioManager.MusicOn = !AudioManager.MusicOn; RefreshSettings(); }, 240, 60, new Color(0.12f, 0.55f, 0.28f, 0.97f), HC.Green, 24, null);
            langBtn = TitleBtn(SBox(1, -56, 240), "ENGLISH", () => { Loc.Set(!Loc.RU); RefreshSettings(); }, 240, 60, new Color(0.1f, 0.12f, 0.16f, 0.95f), HC.Cyan, 24, null);
            TitleBtn(SBox(2, -236, 60), "-", () => { SetMouse(-0.25f); }, 60, 60, new Color(0.1f, 0.12f, 0.16f, 0.95f), HC.Cyan, 30, null);
            TitleBtn(SBox(2, -56, 60), "+", () => { SetMouse(+0.25f); }, 60, 60, new Color(0.1f, 0.12f, 0.16f, 0.95f), HC.Cyan, 30, null);
            mouseVal = UIX.Text(SBox(2, -122, 108), "", 28, Color.white, R.Bold, TextAlignmentOptions.Center); mouseVal.rectTransform.Fill();
            Btn(sc.transform, "BACK", () => Show(settings, false), new Vector2(0, 40), 260, 58, HC.Cyan, new Vector2(0.5f, 0));
            PlayerController.Sensitivity = PlayerPrefs.GetFloat("mm_mouse", PlayerController.Sensitivity);
            AudioManager.ApplyAll(); // the sound switch counts from the very first frame
            RefreshSettings();

            // ---------------- PUZZLE ----------------
            puzzle = Layer("Puzzle", true);
            var pc = Card(puzzle.transform, new Vector2(1180, 700), HC.Amber);
            var pzHow = UIX.Text(pc.transform, "Click an answer, or press 1, 2, 3 or 4 on the keyboard.   Tip: every answer is in your Junior Astronaut Handbook!", 18, HC.Dim, R.Body); pzHow.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -232), new Vector2(-112, 26));
            pzHeader = UIX.Text(pc.transform, "LOCKED PART  ·  SOLVE TO UNLOCK", 16, HC.Amber, R.Bold); pzHeader.characterSpacing = 8;
            pzHeader.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -34), new Vector2(-112, 24));
            pzCounter = UIX.Text(pc.transform, "", 18, HC.Dim, R.Mono, TextAlignmentOptions.TopRight); pzCounter.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -36), new Vector2(-112, 24));
            pzTitle = UIX.Text(pc.transform, "", 34, HC.Text, R.Title); pzTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -64), new Vector2(-112, 48));
            pzQ = UIX.Text(pc.transform, "", 36, HC.Text, R.Bold); pzQ.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -140), new Vector2(-112, 100));
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = UIX.Button(pc.transform, "", () => PzChoose(idx), 528, 86, 26, HC.Cyan);
                var rt = (RectTransform)b.transform; rt.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i % 2 == 0 ? -1 : 1) * 274, -272 - (i / 2) * 102), new Vector2(528, 88));
                var label = b.GetComponentInChildren<TextMeshProUGUI>(); label.alignment = TextAlignmentOptions.Center; label.characterSpacing = 0; label.font = R.Bold; label.fontSize = label.fontSizeMax = 27;
                pzBtns.Add((b, b.GetComponent<Image>(), label));
            }
            pzFeedback = UIX.Text(pc.transform, "", 24, HC.Text, R.Body, TextAlignmentOptions.Center); pzFeedback.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(-140, 80));
            pzNext = Btn(pc.transform, "CONTINUE", () => pzContinue = true, new Vector2(0, 50), 320, 58, HC.Green, new Vector2(0.5f, 0));

            // ---------------- DATA ----------------
            // Made for kids 7-12: six big tiles (one big number + a few simple words each) and three big NASA photos.
            data = Layer("Data", true);
            var dc = Card(data.transform, new Vector2(1500, 990), HC.Cyan);
            dc.color = new Color(0.02f, 0.035f, 0.05f, 1f); // solid: nothing from the game shows through
            var topBand = dc.transform.Find("Top"); if (topBand) ((RectTransform)topBand).sizeDelta = new Vector2(-4, 150); // the light top band holds the title AND the line under it
            var dh = UIX.Text(dc.transform, "REAL NASA DATA", 46, HC.Text, R.Title); dh.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(60, -34), new Vector2(-260, 60));
            var dsub = UIX.Text(dc.transform, "These numbers come from NASA. Many are from TODAY!", 26, HC.Dim, R.KidBody); dsub.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(62, -98), new Vector2(-260, 36));
            dataStatus = UIX.Text(dc.transform, "", 1, Color.clear); dataStatus.gameObject.SetActive(false);
            string[] tileIcons = { "data", "clock", "sun", "dot", "flare", "rocket" };
            Color[] tileCols = { HC.Cyan, HC.Cyan, HC.Amber, HC.Green, HC.Amber, HC.Green };
            for (int i = 0; i < tileVal.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var tile = UIX.Img(dc.transform, "Tile" + i, new Color(1, 1, 1, 0.055f), UISprites.Round);
                tile.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60 + col * 470, -176 - row * 204), new Vector2(440, 186));
                var ic = UIX.Img(tile.transform, "Icon", tileCols[i], Icons.Get(tileIcons[i])); ic.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -22), new Vector2(46, 46));
                tileTag[i] = UIX.Text(tile.transform, "", 16, HC.Green, R.Bold, TextAlignmentOptions.Right); tileTag[i].characterSpacing = 4;
                tileTag[i].rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -16), new Vector2(200, 22));
                tileVal[i] = UIX.Text(tile.transform, "", 46, Color.white, R.Kid); tileVal[i].enableAutoSizing = true; tileVal[i].fontSizeMin = 28; tileVal[i].fontSizeMax = 48;
                tileVal[i].rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(82, -14), new Vector2(-100, 62));
                tileLbl[i] = UIX.Text(tile.transform, "", 24, HC.Text, R.KidBody); tileLbl[i].rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -86), new Vector2(-44, 90));
            }
            var ph = UIX.Text(dc.transform, "REAL PHOTOS FROM NASA", 20, HC.Cyan, R.Bold); ph.characterSpacing = 8; ph.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(60, -592), new Vector2(-120, 26));
            for (int k = 0; k < livePhotos.Length; k++)
            {
                livePhotos[k] = new GameObject("Photo" + k).AddComponent<RawImage>(); livePhotos[k].transform.SetParent(dc.transform, false);
                livePhotos[k].rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60 + k * 470, -624), new Vector2(440, 206));
                livePhotos[k].color = new Color(1, 1, 1, 0.06f);
            }
            liveText = UIX.Text(dc.transform, "", 17, HC.Dim, R.Body, TextAlignmentOptions.Center); liveText.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(-120, 26));
            // (no HANDBOOK button here: the book is on the website's home page)
            Btn(dc.transform, "MARS & MOON EXPLORER", () => Application.OpenURL(NasaLive.ExplorerUrl), new Vector2(-470, 36), 440, 58, HC.Amber, new Vector2(0.5f, 0));
            // NAVIGATION: the Earth & Mars orbit computer, open any time (also from the title menu)
            Btn(dc.transform, "NAVIGATION", () => OpenNavigation(), new Vector2(-64, 36), 320, 58, HC.Cyan, new Vector2(0.5f, 0));
            Btn(dc.transform, "GITHUB", () => Application.OpenURL(GithubUrl), new Vector2(256, 36), 270, 58, HC.Green, new Vector2(0.5f, 0));
            Btn(dc.transform, "CLOSE", () => CloseData(), new Vector2(550, 36), 270, 58, HC.Cyan, new Vector2(0.5f, 0));
            GithubQr(dc.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -14), 100);

            // ---------------- ENDING ----------------
            ending = Layer("Ending", false);
            var eg = UIX.Img(ending.transform, "Shade", new Color(0, 0, 0, 0.55f), null, true); eg.rectTransform.Fill();
            var e1 = UIX.Text(ending.transform, "MISSION COMPLETE", 22, HC.Amber, R.Bold, TextAlignmentOptions.Center); e1.characterSpacing = 16; e1.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1200, 34));
            var e2 = UIX.Text(ending.transform, "WELCOME HOME", 104, HC.Text, R.Title, TextAlignmentOptions.Center); e2.characterSpacing = 10; e2.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1600, 120));
            endStats = UIX.Text(ending.transform, "", 26, HC.Dim, R.Body, TextAlignmentOptions.Center); endStats.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1200, 200));
            Btn(ending.transform, "PLAY AGAIN", () => { OnRestart?.Invoke(); }, new Vector2(-200, -170), 360, 66, HC.Amber);
            Btn(ending.transform, "NASA DATA", () => OpenData(false), new Vector2(200, -170), 360, 66);
            Btn(ending.transform, "READ THE HANDBOOK", () => Application.OpenURL(BookUrl), new Vector2(-200, -256), 360, 60, HC.Green);
            Btn(ending.transform, "SEE US ON GITHUB", () => Application.OpenURL(GithubUrl), new Vector2(200, -256), 360, 60, HC.Green);
            GithubQr(ending.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(560, -200), 150);
            BuildHold();
        }
        TextMeshProUGUI dataStatus, liveText; readonly RawImage[] livePhotos = new RawImage[3]; bool liveHooked;
        readonly TextMeshProUGUI[] tileVal = new TextMeshProUGUI[6], tileLbl = new TextMeshProUGUI[6], tileTag = new TextMeshProUGUI[6];

        void Tile(int i, string value, string label, bool live)
        {
            tileVal[i].text = value; tileLbl[i].text = label;
            tileTag[i].text = live ? "● LIVE" : "● SAVED";
            tileTag[i].color = live ? HC.Green : HC.Amber;
        }

        /// <summary>Fills the six big tiles and the photos with the real NASA numbers we have right now.</summary>
        void RefreshLive()
        {
            var nl = NasaLive.I; var api = NasaApi.I; if (!nl || !liveText) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            Mars24.Now(out double ls, out _, out _);
            Tile(0, $"{nl.DistanceKm / 1e6:0} million km", "Earth is this far away from Mars today.", nl.DistanceLive);
            Tile(1, $"{nl.LightMinutes:0} minutes", "A radio message needs this long to reach Earth.", nl.DistanceLive);
            if (api) { var w = api.LastSol; Tile(2, $"{w.tempMinC:0} to {w.tempMaxC:0} °C", "Mars is freezing! Night and day, measured by NASA InSight.", api.WeatherLive); }
            string season = Mars24.Season(ls); season = char.ToUpper(season[0]) + season.Substring(1);
            Tile(3, season, "It is this season on Mars right now (north).", true);
            if (api && api.CmeCount30d >= 0) Tile(4, api.CmeCount30d.ToString(inv), "Clouds of hot gas the Sun shot into space this month.", api.CmeLive);
            else Tile(4, "X9.0", "The biggest solar flare of 2024. It makes the storm in the game.", false);
            if (NasaLive.NextClosest(out var when, out var km)) Tile(5, when.ToString("MMM yyyy", inv), $"Next time Earth and Mars come close: {km / 1e6:0} million km.", true);
            liveText.text = "Sources: NASA/JPL Horizons · NASA InSight · NASA DONKI · NASA GISS Mars24 · NASA Image Library";
            // photos: real pictures taken on Mars by NASA rovers (NASA Image Library, saved in the game)
            int slot = 0;
            for (int k = 0; slot < livePhotos.Length && k < nl.Photos.Length; k++)
                if (nl.Photos[k]) { livePhotos[slot].texture = nl.Photos[k]; livePhotos[slot].color = Color.white; slot++; }
        }
        const string BookUrl = "https://spacefrontier01.netlify.app/book/"; // the book as a web page (GitHub cannot preview the PDF)
        const string GithubUrl = "https://github.com/ZuhriddinAbdunazarov/mission-mars";

        /// <summary>QR code (Resources/Tex/QR_GitHub.png) that opens the GitHub repo, with a caption under it.</summary>
        static void GithubQr(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, float size)
        {
            var t = Resources.Load<Texture2D>("Tex/QR_GitHub");
            if (!t) return;
            var back = UIX.Img(parent, "QR", Color.white, Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f));
            back.rectTransform.Set(anchor, anchor, pivot, pos, new Vector2(size, size));
            var cap = UIX.Text(back.transform, "SCAN: GITHUB", 15, HC.Dim, R.Bold, TextAlignmentOptions.Center);
            cap.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(40, 22));
        }

        // ---------------- info card (how a machine works + link to the book) ----------------
        CanvasGroup info; TextMeshProUGUI infoTitle, infoBody, infoBook; Image infoIcon; bool infoOk;
        void BuildInfo()
        {
            info = Layer("Info", true);
            var c = Card(info.transform, new Vector2(1100, 640), HC.Cyan);
            infoIcon = UIX.Img(c.transform, "Icon", HC.Cyan); infoIcon.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -40), new Vector2(64, 64)); infoIcon.preserveAspect = true;
            var k = UIX.Text(c.transform, "NEW EQUIPMENT  ·  HOW IT WORKS", 16, HC.Cyan, R.Bold); k.characterSpacing = 8; k.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(140, -40), new Vector2(-200, 24));
            infoTitle = UIX.Text(c.transform, "", 38, HC.Text, R.Title); infoTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(140, -66), new Vector2(-200, 50));
            infoBody = UIX.Text(c.transform, "", 25, HC.Text, R.Body); infoBody.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -150), new Vector2(-112, 340)); infoBody.lineSpacing = 8;
            var bb = UIX.Img(c.transform, "BookBox", new Color(1f, 0.68f, 0.25f, 0.14f), UISprites.Round); bb.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(-112, 56));
            infoBook = UIX.Text(bb.transform, "", 22, HC.Amber, R.Bold, TextAlignmentOptions.Center); infoBook.rectTransform.Fill();
            Btn(c.transform, "GOT IT!  (E)", () => infoOk = true, new Vector2(0, 40), 320, 60, HC.Green, new Vector2(0.5f, 0));
        }

        void CloseInfoForTour() { infoOk = true; }
        public IEnumerator ShowInfo(string title, string icon, Color col, string body, string book)
        {
            if (!info) BuildInfo();
            infoTitle.text = title; infoBody.text = body; infoBook.text = "BOOK:  " + book; infoIcon.sprite = Icons.Get(icon); infoIcon.color = col;
            UIState.Push(); Show(info, true); infoOk = false;
            Sfx.Play("notify", 0.6f);
            yield return new WaitForSecondsRealtime(0.4f);
            while (!infoOk) { if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) infoOk = true; yield return null; }
            Show(info, false); UIState.Pop();
        }

        void Show(CanvasGroup g, bool on)
        {
            if (on) { g.gameObject.SetActive(true); g.transform.SetAsLastSibling(); }
            g.blocksRaycasts = on; g.interactable = on;
            Tween.Fade(g, on ? 1 : 0, 0.3f, () => { if (!on && g) g.gameObject.SetActive(false); });
        }

        CanvasGroup settings; Button musicBtn, langBtn; TextMeshProUGUI mouseVal;
        void TestPause() { Show(settings, false); Show(title, false); Show(pause, true); } // -menushot only
        public void ShowControls(bool on) => Show(controls, on);
        public void OpenSettings() { RefreshSettings(); Show(settings, true); }
        void SetMouse(float d)
        {
            PlayerController.Sensitivity = Mathf.Clamp(Mathf.Round((PlayerController.Sensitivity + d) * 4f) / 4f, 0.5f, 5f);
            PlayerPrefs.SetFloat("mm_mouse", PlayerController.Sensitivity); PlayerPrefs.Save(); RefreshSettings();
        }
        void RefreshSettings()
        {
            bool on = PlayerPrefs.GetInt("mm_music", 1) == 1;
            if (musicBtn)
            {
                musicBtn.GetComponentInChildren<TextMeshProUGUI>().text = on ? "ON" : "OFF";
                var c = on ? new Color(0.12f, 0.55f, 0.28f, 0.97f) : new Color(0.35f, 0.12f, 0.1f, 0.95f);
                musicBtn.GetComponent<Image>().color = c; var fx = musicBtn.GetComponent<UIButtonFx>(); if (fx) fx.SetBase(c);
            }
            if (langBtn) langBtn.GetComponentInChildren<TextMeshProUGUI>().text = Loc.RU ? "РУССКИЙ" : "ENGLISH";
            if (mouseVal) mouseVal.text = PlayerController.Sensitivity.ToString("0.00");
            if (titleMute) titleMute.gameObject.SetActive(!on); // the title's round sound button: a red line through it = OFF
            if (titleLang) titleLang.text = Loc.RU ? "RU" : "EN";
        }

        public void ShowTitle(bool on) { Show(title, on); if (on) { if (popCo != null) StopCoroutine(popCo); popCo = StartCoroutine(PopIn()); } }

        // ---------------- the title menu ----------------
        const float MenuW = 540, ItemH = 74, ItemGap = 8;
        static readonly Color MenuOrange = new Color(1f, 0.5f, 0.16f);
        class TitleItem { public RectTransform Holder; public CanvasGroup G; public Image Glow, Bar, Icon; public TextMeshProUGUI Label, Sub; public Action Act; public float K, In = 1; }
        readonly List<TitleItem> items = new List<TitleItem>();
        TitleItem startItem; int sel; float menuBlock;
        RectTransform titlePanel, titleHead, menuLine; Coroutine popCo;
        Image titleSound, titleMute; TextMeshProUGUI titleLang;

        /// <summary>One line of the title menu: an icon and a big word. Chosen = an orange bar on the left and an orange glow behind.</summary>
        TitleItem AddItem(string label, string icon, Action a, int at = -1)
        {
            var h = UIX.Go("Item", titlePanel).RT(); h.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(MenuW, ItemH));
            var it = new TitleItem { Holder = h, Act = a, G = h.gameObject.AddComponent<CanvasGroup>() };
            var hit = UIX.Img(h, "Hit", new Color(0, 0, 0, 0), null, true); hit.rectTransform.Fill();
            it.Glow = UIX.Img(h, "Glow", new Color(MenuOrange.r, MenuOrange.g, MenuOrange.b, 0), UISprites.HGradient); it.Glow.rectTransform.Fill();
            it.Bar = UIX.Img(h, "Bar", MenuOrange); it.Bar.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 0));
            it.Icon = UIX.Img(h, "Icon", Color.white, Icons.Get(icon)); it.Icon.preserveAspect = true;
            it.Icon.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46, 0), new Vector2(32, 32));
            it.Label = UIX.Text(h, label, 36, Color.white, R.Bold, TextAlignmentOptions.MidlineLeft); it.Label.characterSpacing = 3;
            it.Label.enableWordWrapping = false; it.Label.enableAutoSizing = true; it.Label.fontSizeMin = 20; it.Label.fontSizeMax = 36;
            it.Label.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(84, 0), new Vector2(-100, -16));
            var b = h.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = hit; b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => UseItem(it));
            h.gameObject.AddComponent<UIHover>().Enter = () => SelectItem(items.IndexOf(it), true);
            if (at < 0) items.Add(it); else items.Insert(at, it);
            return it;
        }
        void LayoutMenu()
        {
            for (int i = 0; i < items.Count; i++) items[i].Holder.anchoredPosition = new Vector2(items[i].Holder.anchoredPosition.x, -i * (ItemH + ItemGap) - ItemH / 2);
            menuBlock = items.Count * (ItemH + ItemGap) - ItemGap;
            menuLine.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(2, menuBlock));
        }
        void SelectItem(int i, bool sound)
        {
            if (i < 0 || i >= items.Count) return;
            if (sound && i != sel) Sfx.Play("click", 0.25f);
            sel = i;
        }
        void UseItem(TitleItem it)
        {
            if (!TitleFree()) return;
            SelectItem(items.IndexOf(it), false);
            Sfx.Play("click"); it.Act?.Invoke();
        }
        /// <summary>The title menu is on screen and nothing is open over it.</summary>
        bool TitleFree() => title && title.blocksRaycasts && title.alpha > 0.5f && !holdOn && !(settings && settings.blocksRaycasts) && !controls.blocksRaycasts && !data.blocksRaycasts && !(Computers.I && Computers.I.IsOpen);

        /// <summary>A round button in the top right corner (an icon or 2 letters).</summary>
        Image CornerBtn(Vector2 pos, string icon, string letters, Action a)
        {
            var c = UIX.Img(title.transform, "Corner", new Color(0.02f, 0.03f, 0.05f, 0.45f), UISprites.Circle, true);
            c.rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), pos, new Vector2(66, 66));
            var ring = UIX.Img(c.transform, "Ring", new Color(1, 1, 1, 0.55f), UISprites.Ring); ring.rectTransform.Fill();
            if (icon != null) { var ic = UIX.Img(c.transform, "Icon", Color.white, Icons.Get(icon)); ic.preserveAspect = true; ic.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30)); }
            else { var tx = UIX.Text(c.transform, letters, 22, Color.white, R.Bold, TextAlignmentOptions.Center); tx.rectTransform.Fill(); tx.characterSpacing = 2; }
            var b = c.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => { Sfx.Play("click"); a(); });
            var hv = c.gameObject.AddComponent<UIHover>(); var rt = c.rectTransform;
            hv.Enter = () => { rt.localScale = Vector3.one * 1.1f; ring.color = MenuOrange; };
            hv.Exit = () => { rt.localScale = Vector3.one; ring.color = new Color(1, 1, 1, 0.55f); };
            return c;
        }

        /// <summary>Every frame on the title: keys move the orange line, the lines slide to their look, NOVA floats.</summary>
        void TitleTick()
        {
            if (!title || !title.gameObject.activeSelf) return;
            if (TitleFree() && items.Count > 0)
            {
                int d = 0;
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) d = -1;
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) d = 1;
                if (d != 0) SelectItem((sel + d + items.Count) % items.Count, true);
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) UseItem(items[sel]);
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                it.K = Mathf.MoveTowards(it.K, i == sel ? 1 : 0, dt * 6f); float k = Mathf.SmoothStep(0, 1, it.K);
                it.Glow.color = new Color(MenuOrange.r, MenuOrange.g, MenuOrange.b, 0.4f * k);
                it.Bar.color = new Color(MenuOrange.r, MenuOrange.g, MenuOrange.b, k);
                it.Label.color = Color.Lerp(new Color(1, 1, 1, 0.8f), Color.white, k);
                it.Icon.color = Color.Lerp(new Color(1, 1, 1, 0.75f), MenuOrange, k);
                it.Label.rectTransform.anchoredPosition = new Vector2(84 + 12 * k, it.Sub ? 12 : 0);
                it.Icon.rectTransform.anchoredPosition = new Vector2(46 + 12 * k, 0);
                if (it.Sub) it.Sub.rectTransform.anchoredPosition = new Vector2(86 + 12 * k, -20);
                var p = it.Holder.anchoredPosition; it.Holder.anchoredPosition = new Vector2(-70 * (1 - Tween.EaseOut(it.In)), p.y); it.G.alpha = it.In;
            }
            NovaTick();
        }

        /// <summary>The title comes in: the name fades in and grows a little, then the menu lines slide in one after the other.</summary>
        IEnumerator PopIn()
        {
            var hg = titleHead ? titleHead.GetComponent<CanvasGroup>() : null;
            foreach (var it in items) it.In = 0;
            for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                float h = Mathf.Clamp01(t / 0.6f);
                if (hg) hg.alpha = h;
                if (titleHead) titleHead.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Tween.EaseOut(h));
                for (int i = 0; i < items.Count; i++) items[i].In = Mathf.Clamp01((t - 0.35f - i * 0.07f) / 0.35f);
                yield return null;
            }
            if (hg) hg.alpha = 1; if (titleHead) titleHead.localScale = Vector3.one;
            foreach (var it in items) it.In = 1;
            popCo = null;
        }
        /// <summary>A saved game exists: CONTINUE goes on top (chosen first, with where you are under it), START MISSION becomes NEW GAME.</summary>
        public void SetContinue(int mission, int stars, Action onContinue)
        {
            if (startItem != null) startItem.Label.text = "NEW GAME";
            var c = AddItem("CONTINUE", "play", () => onContinue?.Invoke(), 0);
            if (startItem != null) startItem.Icon.sprite = Icons.Get("plus");
            c.Sub = UIX.Text(c.Holder, $"Saved game: MISSION {Mathf.Min(mission, Guide.Total)} OF {Guide.Total}  ·  {stars} stars", 17, new Color(1f, 0.78f, 0.45f), R.Bold, TextAlignmentOptions.MidlineLeft);
            c.Sub.enableWordWrapping = false; c.Sub.enableAutoSizing = true; c.Sub.fontSizeMin = 11; c.Sub.fontSizeMax = 17;
            c.Sub.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(86, -20), new Vector2(-100, 22));
            c.Label.rectTransform.offsetMin = new Vector2(c.Label.rectTransform.offsetMin.x, 8); c.Label.fontSizeMax = 32;
            LayoutMenu(); SelectItem(0, false);
        }
        public void TestSelect(int i) => SelectItem(i, false); // -titleshot only

        // ---------------- the real NOVA on the title (a small studio far away, filmed into a picture) ----------------
        const int NovaLayer = 29;
        static readonly Vector3 NovaStudio = new Vector3(0, 3600, 0);
        Camera novaCam; RenderTexture novaRT; Transform novaBody, novaEye; RawImage novaImg; Image novaJet; float novaBlink = 2f;
        void BuildTitleNova(RectTransform picture)
        {
            try
            {
                var st = new GameObject("TitleNovaStudio"); st.transform.position = NovaStudio;
                novaRT = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "TitleNova" };
                var camGo = new GameObject("TitleNovaCam"); camGo.transform.SetParent(st.transform, false);
                camGo.transform.localPosition = new Vector3(0, 0.02f, 3.4f); camGo.transform.localRotation = Quaternion.Euler(0, 180, 0);
                novaCam = camGo.AddComponent<Camera>(); novaCam.cullingMask = 1 << NovaLayer; novaCam.clearFlags = CameraClearFlags.SolidColor; novaCam.backgroundColor = new Color(0, 0, 0, 0);
                novaCam.fieldOfView = 21; novaCam.nearClipPlane = 0.5f; novaCam.farClipPlane = 8; novaCam.targetTexture = novaRT; novaCam.depth = -60; novaCam.allowHDR = false; novaCam.allowMSAA = true;
                var cd = novaCam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = false; cd.renderShadows = false;
                novaBody = new GameObject("NOVA").transform; novaBody.SetParent(st.transform, false);
                Robot.Drone(novaBody, out _, out _, out _, out novaEye, out _);
                foreach (var t in novaBody.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = NovaLayer;
                foreach (var c in novaBody.GetComponentsInChildren<Collider>(true)) Destroy(c);
                // light like the picture: warm low sun from the left, a cool sky light from the right and behind
                foreach (var (pos, inten, col) in new[] { (new Vector3(2.4f, 1.0f, 2.2f), 7f, new Color(1f, 0.82f, 0.6f)), (new Vector3(-2.2f, 1.4f, 1.2f), 4f, new Color(0.55f, 0.75f, 1f)), (new Vector3(0, 2.2f, -1.6f), 3f, new Color(0.7f, 0.85f, 1f)) })
                {
                    var l = new GameObject("NovaLight").AddComponent<Light>(); l.transform.SetParent(st.transform, false); l.transform.localPosition = pos;
                    l.type = LightType.Point; l.range = 6f; l.intensity = inten; l.color = col; l.shadows = LightShadows.None; l.cullingMask = 1 << NovaLayer;
                }
                // her jets glow on the picture under her
                novaJet = UIX.Img(picture, "NovaJet", new Color(0.45f, 0.9f, 1f, 0.5f), UISprites.Glow);
                novaJet.rectTransform.Set(new Vector2(0.775f, 0.6f), new Vector2(0.775f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 80));
                novaImg = new GameObject("NOVA").AddComponent<RawImage>(); novaImg.transform.SetParent(picture, false); novaImg.texture = novaRT; novaImg.raycastTarget = false;
                novaImg.rectTransform.Set(new Vector2(0.775f, 0.665f), new Vector2(0.775f, 0.665f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(350, 350));
            }
            catch (Exception e) { Debug.LogWarning("[Title] no 3D NOVA: " + e.Message); }
        }
        void NovaTick()
        {
            if (!novaBody) return;
            bool on = title.alpha > 0.01f; if (novaCam.enabled != on) novaCam.enabled = on; if (!on) return;
            float t = Time.unscaledTime;
            novaBody.localPosition = new Vector3(0, Mathf.Sin(t * 1.6f) * 0.05f, 0);
            novaBody.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 4f, 24f + Mathf.Sin(t * 0.5f) * 10f, Mathf.Sin(t * 1.1f) * 3f);
            novaImg.rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(t * 1.6f) * 6f);
            if (novaJet) { var c = novaJet.color; c.a = 0.38f + 0.12f * Mathf.PerlinNoise(t * 6f, 0.3f); novaJet.color = c; novaJet.rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(t * 1.6f) * 6f); }
            novaBlink -= Time.unscaledDeltaTime; // she blinks now and then
            if (novaEye) { float s = novaBlink < 0.12f ? 0.15f : 1f; novaEye.localScale = new Vector3(0.2f, 0.09f * s, 0.04f); if (novaBlink < 0) novaBlink = UnityEngine.Random.Range(2f, 4.5f); }
        }
        static Button TitleBtn(RectTransform holder, string label, Action a, float w, float h, Color fill, Color accent, float font, string icon = null)
        {
            var b = UIX.Button(holder, label, a, w, h, font, accent);
            ((RectTransform)b.transform).Fill();
            var img = b.GetComponent<Image>(); img.color = fill; var fx = b.GetComponent<UIButtonFx>(); if (fx) { fx.SetBase(fill); fx.Danger = label.StartsWith("QUIT"); } // QUIT turns red under the mouse
            var tx = b.GetComponentInChildren<TextMeshProUGUI>(); tx.enableAutoSizing = true; tx.fontSizeMin = 14; tx.fontSizeMax = font; tx.margin = new Vector4(icon != null ? 52 : 16, 0, 16, 0);
            var line = UIX.Img(b.transform, "Edge", new Color(accent.r, accent.g, accent.b, 0.35f), UISprites.RoundOutline); line.rectTransform.Fill(); line.raycastTarget = false;
            if (icon != null)
            {
                var ic = UIX.Img(b.transform, "Icon", accent, Icons.Get(icon)); ic.raycastTarget = false;
                ic.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(h * 0.46f, h * 0.46f));
            }
            return b;
        }
        public bool PauseOpen => pause.blocksRaycasts;

        public void TogglePause(bool on)
        {
            if (on == PauseOpen) return;
            Show(pause, on);
            if (on) { UIState.Push(); Time.timeScale = 0; Game.Paused = true; AudioListener.pause = true; } // paused: total silence
            else { UIState.Pop(); Time.timeScale = 1; Game.Paused = false; AudioListener.pause = false; ResumeFrame = Time.frameCount; }
        }

        public void OpenData(bool fromPause)
        {
            dataFromPause = fromPause;
            bool live; string sun = NasaData.SunStatus(out live);
            var api = NasaApi.I;
            var recent = NasaData.FlarePool(); string list = ""; for (int i = 0; i < Mathf.Min(4, recent.Count); i++) list += (i > 0 ? ",  " : "") + $"{recent[i].Class} ({recent[i].Date})";
            dataStatus.text = (live ? "● LIVE  " : "● ARCHIVED  ") + sun + "   ·   Real flares used: " + list + (api != null && api.CmeCount30d >= 0 ? $"   ·   {api.CmeCount30d} solar plasma clouds (CMEs) in 30 days" : "");
            dataStatus.color = live ? HC.Green : HC.Amber;
            if (!Game.InMenu && !fromPause && !PauseOpen) UIState.Push();
            RefreshLive();
            if (NasaLive.I && !liveHooked) { liveHooked = true; NasaLive.I.Updated += RefreshLive; }
            Show(data, true);
        }
        /// <summary>NASA DATA → NAVIGATION: close this screen (and the pause menu) and open the orbit computer.</summary>
        void OpenNavigation()
        {
            if (!Computers.I) { Sfx.Play("error", 0.5f); return; }
            if (Game.InMenu) { Computers.I.OpenOrbit(); return; } // title menu: the orbit computer opens on top; closing it shows this window again
            bool fromPause = dataFromPause;
            CloseData();
            if (fromPause || PauseOpen) TogglePause(false);
            Computers.I.OpenOrbit();
        }

        void CloseData()
        {
            Show(data, false);
            if (!Game.InMenu && !dataFromPause && !PauseOpen) UIState.Pop();
        }

        // ---------------- the quick pause: the window lost focus (or ESC in a film / while NOVA talks) ----------------
        // It sits on its own canvas above everything (films, NOVA), stops the time, the sound, NOVA's words and the captions.
        CanvasGroup hold; float holdScale = 1; bool holdOn; static bool? noFocusPause;
        /// <summary>The frame the game came back from a pause: a click on CONTINUE must not also click NOVA's NEXT.</summary>
        public static int ResumeFrame = -10;
        public bool HoldOpen => holdOn;
        public void TestHold(bool on) => Hold(on); // pictures only
        void BuildHold()
        {
            var g = UIX.Go("QuickPause", root).gameObject; ((RectTransform)g.transform).Fill(); // its own canvas, over the films and NOVA
            var cv = g.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = 3000;
            g.AddComponent<GraphicRaycaster>();
            hold = UIX.Go("Hold", g.transform).AddComponent<CanvasGroup>(); ((RectTransform)hold.transform).Fill();
            var d = UIX.Img(hold.transform, "Dim", new Color(0.0f, 0.01f, 0.02f, 0.8f), null, true); d.rectTransform.Fill();
            var v = UIX.Img(hold.transform, "Vig", new Color(0, 0, 0, 0.6f), UISprites.Vignette); v.rectTransform.Fill(-40);
            var glow = UIX.Img(hold.transform, "Glow", new Color(1f, 0.45f, 0.15f, 0.08f), UISprites.Glow); glow.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 1100));
            var t = UIX.Text(hold.transform, "PAUSED", 104, Color.white, R.Title, TextAlignmentOptions.Center); t.characterSpacing = 16;
            t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 50; t.fontSizeMax = 104;
            t.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1200, 130));
            var sub = UIX.Text(hold.transform, "The game waits for you. Press CONTINUE when you are back!", 26, HC.Amber, R.Bold, TextAlignmentOptions.Center);
            sub.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1200, 40));
            var h = UIX.Go("Box", hold.transform).RT(); h.At(new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(520, 84));
            TitleBtn(h, "CONTINUE", () => Hold(false), 520, 84, new Color(0.9f, 0.38f, 0.1f, 0.97f), HC.Amber, 34, "play");
            hold.alpha = 0; hold.blocksRaycasts = false; hold.interactable = false; hold.gameObject.SetActive(false);
        }
        void Hold(bool on)
        {
            if (on == holdOn || !hold) return;
            holdOn = on;
            if (on)
            {
                holdScale = Time.timeScale; Time.timeScale = 0; Game.Paused = true; AudioListener.pause = true;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                Show(hold, true);
            }
            else
            {
                Show(hold, false); ResumeFrame = Time.frameCount;
                Game.Paused = false; AudioListener.pause = false; Time.timeScale = holdScale;
            }
        }
        /// <summary>The player went to another window: stop everything and wait for CONTINUE.</summary>
        void FocusPause()
        {
            if (noFocusPause == null)
            {   // the picture tests run in the background: no pause for them
                noFocusPause = false;
                foreach (var a in Environment.GetCommandLineArgs()) if (a.StartsWith("-") && (a.EndsWith("shot") || a.EndsWith("test") || a.StartsWith("-shots"))) noFocusPause = true;
            }
            if (noFocusPause == true || Game.InMenu || PauseOpen || holdOn || Game.Paused) return;
            if (!UIState.Cinematic && !UIState.Modal && !(Computers.I && Computers.I.IsOpen)) TogglePause(true); // in the game: the normal pause menu (RESUME)
            else Hold(true);                                                                                       // in a film, NOVA talking, a computer: the quick pause
        }
        void OnApplicationFocus(bool focus) { if (!focus) FocusPause(); }
        void OnApplicationPause(bool paused) { if (paused) FocusPause(); }

        void Update()
        {
            if (holdOn) { if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)) Hold(false); return; }
            // ESC in a film or while NOVA talks: the quick pause (the big pause menu is only for the game itself)
            if (Input.GetKeyDown(KeyCode.Escape) && !Game.InMenu && !Game.Paused && (UIState.Cinematic || NovaTalk.Open) && !(Computers.I && Computers.I.IsOpen)) { Hold(true); return; }
            if (Input.GetKeyDown(KeyCode.Escape) && !(Computers.I && Computers.I.IsOpen) && Time.frameCount != Computers.ClosedFrame)
            {
                if (settings && settings.blocksRaycasts) { Show(settings, false); return; }
                if (controls.blocksRaycasts) { Show(controls, false); return; }
                if (data.blocksRaycasts) { CloseData(); return; }
                if (!Game.InMenu && !UIState.Cinematic && (!UIState.Modal || PauseOpen) && Time.frameCount != Computers.ClosedFrame && !puzzle.blocksRaycasts && !ending.blocksRaycasts) TogglePause(!PauseOpen);
            }
        }

        // ---------------- puzzle flow ----------------
        public IEnumerator RunPuzzle(RocketPart part, Action<bool> done)
        {
            var pool = new List<Puzzle>(Puzzles.Sets[part.Puzzle]);
            for (int i = pool.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            var set = pool.GetRange(0, Mathf.Min(2, pool.Count)); // 2 random questions each game
            UIState.Push(); Show(puzzle, true);
            pzTitle.text = part.Name.ToUpper();
            pzTitle.color = part.Color;
            for (int qi = 0; qi < set.Count; qi++)
            {
                var pz = set[qi]; curPz = pz;
                pzCounter.text = $"LOCK {qi + 1} / {set.Count}";
                pzQ.text = Loc.T(pz.Q);
                pzFeedback.text = ""; pzNext.gameObject.SetActive(false);
                for (int i = 0; i < 4; i++) { pzBtns[i].t.text = $"<color=#7FE3FF>{i + 1}</color>   " + Loc.T(pz.A[i]); pzBtns[i].b.interactable = true; pzBtns[i].bg.color = new Color(0.06f, 0.08f, 0.11f, 0.75f); pzBtns[i].bg.GetComponent<UIButtonFx>().SetBase(pzBtns[i].bg.color); pzBtns[i].bg.GetComponent<UIButtonFx>().Locked = false; }
                bool first = true;
                while (true)
                {
                    pzChosen = -1;
                    while (pzChosen < 0) yield return null;
                    var btn = pzBtns[pzChosen];
                    if (pzChosen == pz.Correct)
                    {
                        Total++; if (first) FirstTry++;
                        var good = new Color(0.1f, 0.4f, 0.2f, 0.95f); btn.bg.color = good; btn.bg.GetComponent<UIButtonFx>().SetBase(good);
                        foreach (var b in pzBtns) { b.b.interactable = false; b.bg.GetComponent<UIButtonFx>().Locked = true; }
                        pzFeedback.text = $"<color={HC.Hex(HC.Green)}><b>CORRECT!</b></color>  {Loc.T(pz.Explain)}";
                        Sfx.Play("success", 0.8f);
                        pzNext.gameObject.SetActive(true); pzContinue = false;
                        while (!pzContinue) yield return null;
                        break;
                    }
                    else
                    {
                        first = false;
                        var bad = new Color(0.45f, 0.08f, 0.06f, 0.95f); btn.bg.color = bad; btn.bg.GetComponent<UIButtonFx>().SetBase(bad);
                        btn.b.interactable = false; btn.bg.GetComponent<UIButtonFx>().Locked = true;
                        pzFeedback.text = $"<color={HC.Hex(HC.Amber)}><b>Not quite — try again!</b></color>  Hint: {Loc.T(pz.Hint)}";
                        Sfx.Play("error", 0.6f);
                    }
                }
            }
            Show(puzzle, false); UIState.Pop();
            done?.Invoke(true);
        }
        /// <summary>A one-question HANDBOOK QUIZ that pops up when you touch something in the world. done(true) = right on the first try.</summary>
        public IEnumerator RunQuiz(string topic, Puzzle pz, Action<bool> done, string header = null)
        {
            UIState.Push(); Show(puzzle, true);
            pzHeader.text = header ?? "HANDBOOK QUIZ  ·  RIGHT FIRST TIME = BONUS STAR";
            pzTitle.text = Loc.T(topic).ToUpper(); pzTitle.color = HC.Amber;
            pzCounter.text = "QUIZ"; curPz = pz;
            pzQ.text = Loc.T(pz.Q); pzFeedback.text = ""; pzNext.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++) { pzBtns[i].t.text = $"<color=#7FE3FF>{i + 1}</color>   " + Loc.T(pz.A[i]); pzBtns[i].b.interactable = true; pzBtns[i].bg.color = new Color(0.06f, 0.08f, 0.11f, 0.75f); pzBtns[i].bg.GetComponent<UIButtonFx>().SetBase(pzBtns[i].bg.color); pzBtns[i].bg.GetComponent<UIButtonFx>().Locked = false; }
            bool first = true;
            while (true)
            {
                pzChosen = -1;
                while (pzChosen < 0) yield return null;
                var btn = pzBtns[pzChosen];
                if (pzChosen == pz.Correct)
                {
                    var good = new Color(0.1f, 0.4f, 0.2f, 0.95f); btn.bg.color = good; btn.bg.GetComponent<UIButtonFx>().SetBase(good);
                    foreach (var b in pzBtns) { b.b.interactable = false; b.bg.GetComponent<UIButtonFx>().Locked = true; }
                    pzFeedback.text = $"<color={HC.Hex(HC.Green)}><b>CORRECT!</b></color>  {Loc.T(pz.Explain)}";
                    Sfx.Play("success", 0.8f);
                    pzNext.gameObject.SetActive(true); pzContinue = false;
                    while (!pzContinue) { if (Input.GetKeyDown(KeyCode.E)) pzContinue = true; yield return null; }
                    break;
                }
                first = false;
                var bad = new Color(0.45f, 0.08f, 0.06f, 0.95f); btn.bg.color = bad; btn.bg.GetComponent<UIButtonFx>().SetBase(bad);
                btn.b.interactable = false; btn.bg.GetComponent<UIButtonFx>().Locked = true;
                pzFeedback.text = $"<color={HC.Hex(HC.Amber)}><b>Not quite — try again!</b></color>  Hint: {Loc.T(pz.Hint)}";
                Sfx.Play("error", 0.6f);
            }
            Show(puzzle, false); UIState.Pop(); Computers.ClosedFrame = Time.frameCount;
            pzHeader.text = "LOCKED PART  ·  SOLVE TO UNLOCK";
            done?.Invoke(first);
        }

        void PzChoose(int i) { if (pzChosen < 0 && pzBtns[i].b.interactable) pzChosen = i; }
        Puzzle curPz;
        public void TourAnswer() { if (curPz != null) PzChoose(curPz.Correct); }
        public void TourContinue() { pzContinue = true; }
        void LateUpdate()
        {
            TitleTick();
            if (!puzzle.blocksRaycasts) return;
            for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) PzChoose(i);
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) && pzNext.gameObject.activeSelf) pzContinue = true;
        }

        public void ShowEnding(string stats)
        {
            endStats.text = stats;
            Game.InMenu = true; UIState.Refresh();
            Show(ending, true);
        }
        public void HideAll()
        {
            foreach (var g in new[] { title, pause, puzzle, data, ending, controls, settings }) { g.alpha = 0; g.blocksRaycasts = false; g.interactable = false; g.gameObject.SetActive(false); }
        }
    }
}

namespace MissionMars
{
    /// <summary>Tells when the mouse comes onto (and leaves) a menu line or a corner button.</summary>
    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Enter, Exit;
        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    }
}
