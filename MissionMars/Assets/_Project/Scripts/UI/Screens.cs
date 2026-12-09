using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
                    "Look at the bottom of a rocket during launch: fire comes out!", "Hot gas shoots down out of the nozzle, and that pushes the rocket up. Push down, go up!"),
                new Puzzle("Where do the ENGINES go on a rocket?", new[]{ "On the top", "At the bottom", "In the middle", "On the side door" }, 1,
                    "Fire comes out of the engines. Where does the fire come out?", "Engines always go at the BOTTOM. That's step 1 of building a rocket."),
                new Puzzle("A rocket flies like a balloon when you let it go. Why?", new[]{ "Air rushes out the back and pushes it forward", "Balloons are magic", "The wind blows it", "It is very light" }, 0,
                    "Look at page 6 of the book: Push Down, Go Up!", "Gas rushes out one way, and the rocket goes the other way. Scientists call it Newton's Third Law."),
                new Puzzle("Rockets are built…", new[]{ "From the top down", "From the bottom up", "Lying on the side", "In any order" }, 1,
                    "Like a tower of blocks!", "Rockets are built from the bottom up: engines first, then fuel, then the computer on top."),
            },
            new[] { // Fuel Pump
                new Puzzle("What does the FUEL PUMP of a rocket engine do?", new[]{ "Turns on the lights", "Pushes LOTS of fuel into the engine, very fast", "Makes oxygen", "Steers the rocket" }, 1,
                    "A big engine is very thirsty!", "A rocket turbopump pushes tonnes of fuel into the engine every second. It is spun by a small turbine, as powerful as many car engines."),
                new Puzzle("Which machine makes OXYGEN from Mars air?", new[]{ "MOXIE", "The fuel tank", "The radio", "The parachute" }, 0,
                    "It's the machine you carried into the bunker!", "MOXIE turns Mars air (carbon dioxide) into oxygen. NASA tested it on the Perseverance rover!"),
                new Puzzle("What is Mars air mostly made of?", new[]{ "Oxygen", "Carbon dioxide", "Helium", "Water" }, 1,
                    "It is the gas we breathe OUT.", "Mars air is about 95% carbon dioxide. We can't breathe it, so we need MOXIE."),
                new Puzzle("Where can astronauts find water on Mars?", new[]{ "In rivers", "From rain", "Ice under the ground", "In the oceans" }, 2,
                    "NASA's orbiters found it with radar.", "Mars has lots of ice hidden under the ground. We melt it into drinking water."),
            },
            new[] { // Flight Computer
                new Puzzle("The FLIGHT COMPUTER is like the rocket's…", new[]{ "Legs", "Lunchbox", "Brain", "Wheels" }, 2,
                    "Which part of YOU thinks and decides?", "The flight computer is the rocket's brain. It steers and decides when to turn the engines on."),
                new Puzzle("How often do Earth and Mars line up for the trip home?", new[]{ "Every day", "Every week", "About every 2 years", "Never" }, 2,
                    "Look at the timer on top of the bunker!", "Earth and Mars line up about every 26 months. That's the 2-year timer above your base."),
                new Puzzle("What do we call one day on Mars?", new[]{ "A moon", "A sol", "An orbit", "A week" }, 1,
                    "It sounds like the Latin word for Sun.", "A sol is 24 hours and 39 minutes, a little longer than an Earth day."),
                new Puzzle("How long does a radio message take from Mars to Earth?", new[]{ "1 second", "3 to 22 minutes", "1 whole day", "1 year" }, 1,
                    "Mars is VERY far away. Look at page 4.", "Radio is super fast, but Mars is so far away that a message takes 3 to 22 minutes."),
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
            // Space behind (SpaceSet): big sunlit Mars on the LEFT, a small Earth up high, the astronaut floating on the RIGHT.
            // In the middle: the big name, then one column of wide buttons, then a box with where everything comes from.
            title = Layer("Title", false);
            var mid = UIX.Img(title.transform, "MidShade", new Color(0, 0, 0, 0.35f), UISprites.Glow); // a soft dark glow behind the column
            mid.rectTransform.Set(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1300, 1250));

            var tp = UIX.Go("Head", title.transform).RT(); tp.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1400, 330));
            titleHead = tp;
            var pillBg = UIX.Img(tp, "Pill", new Color(1, 1, 1, 0.07f), UISprites.Round); pillBg.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(820, 36));
            var pill = UIX.Text(pillBg.transform, "NASA SPACE APPS 2026  ·  JUNIOR ASTRONAUT MISSION TRAINER", 17, HC.Amber, R.Bold, TextAlignmentOptions.Center); pill.characterSpacing = 5; pill.rectTransform.Fill();
            pill.enableAutoSizing = true; pill.fontSizeMin = 12; pill.fontSizeMax = 17;
            for (int sh = 0; sh < 2; sh++)
            {   // MISSION in white, MARS in Mars orange, with a deep shadow under it
                var tt = UIX.Text(tp, sh == 0 ? "MISSION <color=#3F0F04D9>MARS</color>" : "MISSION <color=#FF7A3D>MARS</color>", 150, sh == 0 ? new Color(0.25f, 0.06f, 0.02f, 0.85f) : Color.white, R.Title, TextAlignmentOptions.Center);
                tt.characterSpacing = 8; tt.enableWordWrapping = false; tt.enableAutoSizing = true; tt.fontSizeMin = 60; tt.fontSizeMax = 150; // one line in every language
                tt.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(sh == 0 ? 7 : 0, sh == 0 ? -63 : -54), new Vector2(0, 170));
            }
            var t2 = UIX.Text(tp, "THE 2-YEAR WINDOW", 32, HC.Amber, R.Bold, TextAlignmentOptions.Center); t2.characterSpacing = 22; t2.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -226), new Vector2(0, 42));
            var t3 = UIX.Text(tp, "You just landed on Mars! Find air, water and a safe place to hide. Then build a rocket and fly home.", 22, new Color(1, 1, 1, 0.85f), R.Body, TextAlignmentOptions.Center);
            t3.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -298), new Vector2(760, 56)); t3.enableAutoSizing = true; t3.fontSizeMin = 16; t3.fontSizeMax = 21;

            // "Hello, Junior Astronaut!" — a sign that sits right above the astronaut's helmet and never moves
            var bub = UIX.Img(title.transform, "HelloBubble", new Color(1f, 1f, 1f, 0.96f), UISprites.Round);
            bub.rectTransform.Set(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(560, 200), new Vector2(380, 72));
            var hi = UIX.Text(bub.transform, "<b>Hello, Junior Astronaut!</b>", 27, new Color(0.07f, 0.1f, 0.17f), R.Body, TextAlignmentOptions.Center);
            hi.rectTransform.Fill(); hi.enableAutoSizing = true; hi.fontSizeMin = 16; hi.fontSizeMax = 27; hi.margin = new Vector4(14, 0, 14, 0);
            var tail = UIX.Img(bub.transform, "Tail", new Color(1f, 1f, 1f, 0.96f), UISprites.Diamond);
            tail.rectTransform.Set(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(30, 30));
            bubble = bub.rectTransform;

            // the button column (Play wide on top, then pairs)
            const float W = 700, G = 12;
            var bp = UIX.Go("Buttons", title.transform).RT(); bp.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -424), new Vector2(W, 600));
            titlePanel = bp;
            Color btnFill = new Color(0.1f, 0.12f, 0.16f, 0.88f);
            startHolder = PopHolder(bp, new Vector2(0, 0), new Vector2(W, 80));
            startBtn = TitleBtn(startHolder, "START MISSION", () => OnPlay?.Invoke(), W, 80, new Color(0.9f, 0.38f, 0.1f, 0.97f), HC.Amber, 32, "rocket");
            float half = (W - G) / 2, y = -80 - G - 2;
            void Pair(string l1, Action a1, string i1, Color c1, string l2, Action a2, string i2, Color c2)
            {
                if (l2 == null) { TitleBtn(PopHolder(bp, new Vector2(0, y), new Vector2(W, 66)), l1, a1, W, 66, btnFill, c1, 24, i1); }
                else
                {
                    TitleBtn(PopHolder(bp, new Vector2(-(half + G) / 2, y), new Vector2(half, 66)), l1, a1, half, 66, btnFill, c1, 24, i1);
                    TitleBtn(PopHolder(bp, new Vector2((half + G) / 2, y), new Vector2(half, 66)), l2, a2, half, 66, btnFill, c2, 24, i2);
                }
                y -= 66 + G;
            }
            Pair("NASA DATA", () => OpenData(false), "data", HC.Cyan, "HOW TO PLAY", () => Show(controls, true), "question", HC.Cyan);
            Pair("HANDBOOK", () => Application.OpenURL(BookUrl), "book", HC.Green, "GITHUB", () => Application.OpenURL(GithubUrl), "github", HC.Green);
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                Pair("SETTINGS", () => OpenSettings(), "gear", HC.Cyan, "QUIT", () => { if (OnQuit != null) OnQuit(); else Application.Quit(); }, "exit", HC.Cyan);
            else Pair("SETTINGS", () => OpenSettings(), "gear", HC.Cyan, null, null, null, default);

            // where it all comes from (instead of a row of buttons: one calm box)
            var cr = UIX.Img(bp, "Credits", new Color(0.04f, 0.05f, 0.07f, 0.8f), UISprites.Round); var crt = cr.rectTransform;
            crt.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y - 8), new Vector2(W, 118)); pops.Add(crt);
            var crl = UIX.Img(cr.transform, "Line", new Color(1f, 0.55f, 0.25f, 0.45f), UISprites.RoundOutline); crl.rectTransform.Fill();
            var crh = UIX.Text(cr.transform, "MADE WITH REAL NASA DATA", 18, HC.Amber, R.Bold, TextAlignmentOptions.Center); crh.characterSpacing = 6;
            crh.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(0, 26));
            var crb = UIX.Text(cr.transform, "Mars weather, solar flares and photos: NASA open data\nAstronaut and ice cave models: Jungle Jim (CC-BY)  ·  Mars model: JanesBT (CC-BY)  ·  Sounds: Kenney (CC0)  ·  Music: OpenGameArt (CC0)\nNot an official NASA product", 15, new Color(1, 1, 1, 0.62f), R.Body, TextAlignmentOptions.Center);
            crb.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(-30, -40)); crb.enableAutoSizing = true; crb.fontSizeMin = 9; crb.fontSizeMax = 15; crb.enableWordWrapping = false;



            // ---------------- CONTROLS ----------------
            controls = Layer("Controls", true);
            string[,] rows = { { "W A S D", "Walk" }, { "MOUSE", "Look around (arrow keys turn too)" }, { "SHIFT", "Tap: run (tap again: walk)" }, { "SPACE", "Jump: 2 seconds in the air (Mars gravity is 38%)" }, { "E", "Use / pick up / close a card" }, { "V", "See your astronaut (back view)" }, { "WHEEL", "Zoom in the back view" }, { "1 – 6", "Choose an item in your bag" }, { "F / RIGHT MOUSE", "Eat the food in your bag" }, { "C", "Open your NASA card album" }, { "H", "Stuck? NOVA helps" }, { "ENTER", "Skip NOVA's message" }, { "HOLD SPACE", "Skip a film" }, { "ESC", "Pause" } };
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
        }

        public void ShowTitle(bool on) { Show(title, on); if (on) { if (popCo != null) StopCoroutine(popCo); popCo = StartCoroutine(PopIn()); } }

        Button startBtn; RectTransform titlePanel, titleHead, startHolder, bubble; Coroutine popCo;
        readonly List<RectTransform> pops = new List<RectTransform>();
        /// <summary>An empty box that holds one button; the box (not the button) is scaled when it pops in.</summary>
        RectTransform PopHolder(RectTransform p, Vector2 pos, Vector2 size)
        {
            var h = UIX.Go("Pop", p).RT(); h.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, size); pops.Add(h); return h;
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
        /// <summary>The title springs in: the big name first, then the buttons pop up one after the other.</summary>
        IEnumerator PopIn()
        {
            foreach (var h in pops) if (h) h.localScale = Vector3.zero;
            if (titleHead) titleHead.localScale = Vector3.one * 0.6f;
            for (float t = 0; t < 2f; t += Time.unscaledDeltaTime)
            {
                if (titleHead) titleHead.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Tween.Back(t / 0.55f));
                for (int i = 0; i < pops.Count; i++) if (pops[i]) { float k = (t - 0.3f - i * 0.07f) / 0.32f; pops[i].localScale = Vector3.one * (k <= 0 ? 0 : Tween.Back(k)); }
                yield return null;
            }
            if (titleHead) titleHead.localScale = Vector3.one;
            foreach (var h in pops) if (h) h.localScale = Vector3.one;
            popCo = null;
        }
        /// <summary>A saved game exists: CONTINUE (big) and NEW GAME (next to it), plus a line about the save.</summary>
        public void SetContinue(int mission, int stars, Action onContinue)
        {
            // CONTINUE (green, left) and NEW GAME (orange, right) share the top row
            const float W = 700, G = 12; float half = (W - G) / 2;
            startHolder.anchoredPosition = new Vector2((half + G) / 2, 0); startHolder.sizeDelta = new Vector2(half, 80);
            var st = startBtn.GetComponentInChildren<TextMeshProUGUI>(); if (st) st.text = "NEW GAME";
            var ch = PopHolder(titlePanel, new Vector2(-(half + G) / 2, 0), new Vector2(half, 80));
            pops.Remove(ch); pops.Insert(0, ch);
            TitleBtn(ch, "CONTINUE", () => onContinue?.Invoke(), half, 80, new Color(0.12f, 0.55f, 0.28f, 0.97f), HC.Green, 32, "play");
            var note = UIX.Text(titleHead, $"Saved game: MISSION {Mathf.Min(mission, Guide.Total)} OF {Guide.Total}  ·  {stars} stars", 19, HC.Green, R.Bold, TextAlignmentOptions.Center);
            note.rectTransform.Set(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(900, 28));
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

        void PlaceHello()
        {
            var sp = SpaceSet.I;
            if (!bubble || !title || title.alpha <= 0 || !sp || !sp.Astronaut || !sp.Astronaut.gameObject.activeInHierarchy || !sp.Cam) return;
            var scr = sp.Cam.WorldToScreenPoint(sp.AstroTop);
            if (scr.z <= 0) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)title.transform, scr, null, out var lp))
                bubble.anchoredPosition = lp + new Vector2(0, 26);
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
            PlaceHello();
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
