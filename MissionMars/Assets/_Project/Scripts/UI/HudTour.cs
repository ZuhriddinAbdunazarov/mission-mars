using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>NOVA'S TOUR OF THE SCREEN. NOVA (the real 3D robot) flies next to each part of the screen, turns to it and
    /// explains it, one value at a time. A dotted arrow flows from her to the part, the other parts go dark, and every part
    /// shows what it does with a little animation: the AIR, WATER and ENERGY bars run low and fill up again, stars fly into
    /// the astronaut pass, a card flies into the album, the view turns so the compass turns, the bag slots light up.</summary>
    public static class HudTour
    {
        enum Fx { None, Pulse, Stars, Card, Compass, Bar, Storm, Bag }
        struct Step
        {
            public string Panel, Find, Text; public NovaMood.Kind Mood; public Vector2 Nova, Box; public Fx Fx;
            public Step(string panel, string find, NovaMood.Kind mood, Vector2 nova, Vector2 box, Fx fx, string text)
            { Panel = panel; Find = find; Mood = mood; Nova = nova; Box = box; Fx = fx; Text = text; }
        }

        static readonly Vector2 TopBox = new Vector2(0, 70), LeftLowBox = new Vector2(330, 300), BagBox = new Vector2(-300, 190);
        static readonly Vector2 NovaTL = new Vector2(0.42f, 0.6f), NovaLow = new Vector2(0.36f, 0.33f);
        static readonly Step[] Steps =
        {
            new Step(null, null, NovaMood.Kind.Happy, new Vector2(0.5f, 0.5f), TopBox, Fx.None,
                "This is your SCREEN, Commander! Every part of it helps you stay safe and finish the mission. Let me show you, one by one!"),
            new Step("Clock", "Clock#top", NovaMood.Kind.Talk, NovaTL, TopBox, Fx.Pulse,
                "SOL 1 means our FIRST day on Mars. A Mars day is called a SOL: 24 hours and 39 minutes, a bit longer than a day on Earth. Then: the time on Mars, and the date on Earth."),
            new Step("Clock", "Clock#bot", NovaMood.Kind.Wow, NovaTL, TopBox, Fx.Pulse,
                "This line is REAL! The temperature measured by NASA's InSight lander on Mars, and how the real Sun is doing today. An angry Sun sends SOLAR STORMS!"),
            new Step("AstroPass", "AstroPass", NovaMood.Kind.Happy, NovaTL, TopBox, Fx.Stars,
                "Your ASTRONAUT PASS. Every job you finish gives you STARS. Collect them to go from CADET up to COMMANDER and unlock prizes!"),
            new Step("Cards", "Cards", NovaMood.Kind.Wow, NovaTL, TopBox, Fx.Card,
                "Your CARD ALBUM. Find the glowing golden NASA cards on Mars and answer their questions: each card unlocks an UPGRADE. Press C to open it!"),
            new Step("Compass", "Compass", NovaMood.Kind.Talk, new Vector2(0.5f, 0.6f), TopBox, Fx.Compass,
                "The COMPASS shows where you are looking: N is north, E east, S south, W west. Watch: when you turn, it turns with you!"),
            new Step("Objective", "Objective", NovaMood.Kind.Brave, new Vector2(0.6f, 0.6f), TopBox, Fx.Pulse,
                "YOUR JOB: what to do RIGHT NOW. Follow the glowing arrow on the screen. Lost? Press H and I will give you a hint!"),
            new Step("Vitals", "AIR", NovaMood.Kind.Brave, NovaLow, LeftLowBox, Fx.Bar,
                "AIR. Mars air is too thin to breathe, so your suit carries air. It goes DOWN all the time. When it is low, hurry back inside to fill up!"),
            new Step("Vitals", "WATER", NovaMood.Kind.Talk, NovaLow, LeftLowBox, Fx.Bar,
                "WATER. Astronauts need to drink! When it is low, drink at the shelter. On Mars our water comes from ICE that we dig and melt."),
            new Step("Vitals", "ENERGY", NovaMood.Kind.Happy, NovaLow, LeftLowBox, Fx.Bar,
                "ENERGY: the fuel of your body. Walking and working use it up. EAT at the shelter, for example the potatoes we grow!"),
            new Step("Vitals", "Vitals", NovaMood.Kind.Wow, NovaLow, LeftLowBox, Fx.Storm,
                "In a SOLAR STORM, RADIATION shows up here: hide in the shelter fast! If you get hurt, HEALTH shows up too. Go to the shelter to get better."),
            new Step("Hotbar", "Hotbar", NovaMood.Kind.Happy, new Vector2(0.75f, 0.33f), BagBox, Fx.Bag,
                "YOUR BAG: the things you carry. Press 1, 2, 3… or turn the mouse wheel to pick one, then use it. That's all: let's explore Mars!"),
        };
        static float yawBack, pitchBack;
        static readonly string[] Panels = { "Clock", "AstroPass", "Cards", "Compass", "Objective", "Vitals", "Hotbar" };

        public static bool Running { get; private set; }
        /// <summary>The step on screen now (-1: no tour).</summary>
        public static int StepNo = -1;
        /// <summary>For the picture tests: the steps go on by themselves (uses NovaTalk.AutoNext).</summary>
        public static bool AutoNext;

        // ---- pretend values for the HUD bars (Hud asks for them)
        static string demoId; static float demoVal; static readonly HashSet<string> demoShow = new HashSet<string>();
        public static bool Demo(string id, out float v) { v = demoVal; return Running && demoId != null && demoId == id; }
        public static bool Shows(string id) => Running && demoShow.Contains(id);

        public static IEnumerator Run()
        {
            var hud = Game.Hud; if (!hud) yield break;
            Running = true; hud.StopTalk();
            var player = Game.Player; float yaw0 = player ? player.YawDeg : 0, pitch0 = player ? player.PitchDeg : 0; yawBack = yaw0; pitchBack = pitch0;

            // ---- the layer: over the HUD (canvas 10), under NOVA's box (55)
            var g = new GameObject("HudTour");
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 54;
            var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            g.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)g.transform;
            // a dark cover on every part NOVA is NOT talking about (only on the parts: NOVA flies in the open middle and stays bright)
            var covers = new Dictionary<string, Image>();
            foreach (var p in Panels) { var c = UIX.Img(root, "Cover" + p, new Color(0.01f, 0.02f, 0.04f, 0f), UISprites.Round); Corner(c.rectTransform); covers[p] = c; }
            var glow = UIX.Img(root, "Glow", new Color(0.3f, 0.85f, 1f, 0f), UISprites.Glow); Center(glow.rectTransform);
            var frame = UIX.Img(root, "Frame", new Color(0.45f, 0.92f, 1f, 0f), UISprites.RoundOutline); Center(frame.rectTransform);
            // the dotted arrow from NOVA to the part
            var dots = new Image[14];
            for (int i = 0; i < dots.Length; i++) { dots[i] = UIX.Img(root, "Dot" + i, new Color(0.5f, 0.95f, 1f, 0f), i == dots.Length - 1 ? UISprites.Diamond : UISprites.Circle); Center(dots[i].rectTransform); }
            var fxLayer = UIX.Go("Fx", root).RT(); fxLayer.Fill();
            // SKIP
            var sh = UIX.Go("Skip", root).RT(); sh.Set(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(230, 56)); // bottom-right corner: free of NOVA, her box and the arrows
            var sb = UIX.Button(sh, "SKIP TOUR", () => NovaTalk.SkipAll = true, 230, 56, 22, new Color(0.6f, 0.7f, 0.8f)); ((RectTransform)sb.transform).Fill();

            // ---- NOVA talks; this loop follows her pages
            var pages = new (NovaMood.Kind, string)[Steps.Length];
            for (int i = 0; i < Steps.Length; i++) pages[i] = (Steps[i].Mood, Steps[i].Text);
            NovaTalk.GuideSpot = Steps[0].Nova; NovaTalk.GuideBox = Steps[0].Box; NovaTalk.GuideLook = null; NovaTalk.SkipAll = false;
            bool done = false, oldAuto = NovaTalk.AutoNext;
            hud.StartCoroutine(Talk(pages, () => done = true));
            int cur = -2; float st = 0; RectTransform target = null, lit = null; Rect tr = default;
            Vector2 fc = Vector2.zero, fs = Vector2.zero; bool snap = true;
            var flying = new List<(RectTransform rt, Vector2 a, Vector2 b, float t0, float dur, float spin)>();
            while (!done)
            {
                float dt = Game.Paused ? 0 : Time.unscaledDeltaTime; st += dt;
                int page = NovaTalk.Page;
                if (page != cur && page >= 0 && page < Steps.Length)
                {   // the next part
                    EndFx(Steps, cur, hud, lit);
                    cur = page; st = 0; StepNo = page;
                    var s = Steps[page];
                    NovaTalk.GuideSpot = s.Nova; NovaTalk.GuideBox = s.Box;
                    lit = s.Panel != null ? Find(hud, s.Panel) : null;
                    target = s.Find != null ? Find(hud, s.Find.Split('#')[0]) : null;
                    if (s.Fx == Fx.Storm) { demoShow.Add("RADIATION"); demoShow.Add("HEALTH"); }
                    if (target) Sfx.Play("whoosh", 0.25f, 1.6f);
                }
                var step = cur >= 0 ? Steps[cur] : Steps[0];
                // where the part is
                if (target)
                {
                    tr = ScreenRect(target, root);
                    if (step.Find.EndsWith("#top")) tr = new Rect(tr.x, tr.y + tr.height * 0.5f, tr.width, tr.height * 0.5f);
                    if (step.Find.EndsWith("#bot")) tr = new Rect(tr.x, tr.y, tr.width, tr.height * 0.5f);
                    var sz = root.rect.size;
                    NovaTalk.GuideLook = new Vector2(tr.center.x / sz.x, tr.center.y / sz.y);
                }
                else NovaTalk.GuideLook = null;
                float k = snap ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 8f); snap = false;
                float on = target ? 1 : 0;
                fc = Vector2.Lerp(fc, tr.center, k); fs = Vector2.Lerp(fs, tr.size + new Vector2(24, 20), k);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                frame.rectTransform.anchoredPosition = fc; frame.rectTransform.sizeDelta = fs + Vector2.one * (4 + pulse * 6);
                frame.color = new Color(0.45f, 0.92f, 1f, Mathf.MoveTowards(frame.color.a, on * (0.75f + 0.25f * pulse), Time.unscaledDeltaTime * 4));
                glow.rectTransform.anchoredPosition = fc; glow.rectTransform.sizeDelta = fs * 1.2f + Vector2.one * 120;
                glow.color = new Color(0.3f, 0.85f, 1f, on * (0.08f + 0.06f * pulse));
                // the covers
                foreach (var kv in covers)
                {
                    var prt = Find(hud, kv.Key); var c = kv.Value;
                    if (!prt || !prt.gameObject.activeInHierarchy) { c.color = new Color(0.01f, 0.02f, 0.04f, 0); continue; }
                    var r = ScreenRect(prt, root); c.rectTransform.anchoredPosition = r.position - new Vector2(4, 4); c.rectTransform.sizeDelta = r.size + new Vector2(8, 8);
                    bool dark = cur > 0 && lit && prt != lit;
                    c.color = new Color(0.01f, 0.02f, 0.04f, Mathf.MoveTowards(c.color.a, dark ? 0.86f : 0, Time.unscaledDeltaTime * 3));
                }
                // the dotted arrow: from NOVA's side to the edge of the part, the dots flow toward it
                {
                    var sz = root.rect.size; var a = Vector2.Scale(NovaTalk.NovaScreen, sz);
                    var b = new Vector2(Mathf.Clamp(a.x, tr.xMin, tr.xMax), Mathf.Clamp(a.y, tr.yMin, tr.yMax));
                    var d = b - a; float len = d.magnitude; var dir = len > 1 ? d / len : Vector2.right;
                    a += dir * Mathf.Min(150, len * 0.3f); b -= dir * 22;
                    float show = target && NovaTalk.Open ? Mathf.Clamp01(st * 2 - 0.4f) : 0;
                    for (int i = 0; i < dots.Length; i++)
                    {
                        bool head = i == dots.Length - 1;
                        float u = head ? 1 : Mathf.Repeat((i + Time.unscaledTime * 2.2f) / (dots.Length - 1), 1);
                        var rt = dots[i].rectTransform; rt.anchoredPosition = Vector2.Lerp(a, b, u);
                        float s = head ? 26 : 8 + 6 * Mathf.Sin(u * Mathf.PI); rt.sizeDelta = new Vector2(s, s);
                        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45);
                        dots[i].color = new Color(0.5f, 0.95f, 1f, show * (head ? 0.95f : 0.75f * Mathf.Sin(u * Mathf.PI)));
                    }
                }
                // ---- what the part does (a little show)
                if (cur >= 0 && dt > 0) Play(step, st, dt, lit, target, tr, root, fxLayer, flying, player, yaw0, pitch0);
                for (int i = flying.Count - 1; i >= 0; i--)
                {
                    var f = flying[i]; float u = (Time.unscaledTime - f.t0) / f.dur;
                    if (!f.rt) { flying.RemoveAt(i); continue; }
                    if (u < 0) { f.rt.gameObject.SetActive(false); continue; }
                    f.rt.gameObject.SetActive(true);
                    var mid = (f.a + f.b) * 0.5f + new Vector2(0, 160);
                    float e = Tween.EaseInOut(Mathf.Clamp01(u));
                    f.rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(f.a, mid, e), Vector2.Lerp(mid, f.b, e), e); // a curve
                    f.rt.localRotation = Quaternion.Euler(0, 0, f.spin * e); f.rt.localScale = Vector3.one * (1.3f - 0.6f * e);
                    if (u >= 1) { Object.Destroy(f.rt.gameObject); flying.RemoveAt(i); Sfx.Play("notify", 0.35f, 1.5f); if (lit) Bump(lit); }
                }
                if (lit && lit.localScale.x > 1.0001f && step.Fx != Fx.Pulse) lit.localScale = Vector3.MoveTowards(lit.localScale, Vector3.one, Time.unscaledDeltaTime * 0.6f);
                yield return null;
            }
            EndFx(Steps, cur, hud, lit);
            Object.Destroy(g);
            NovaTalk.GuideSpot = null; NovaTalk.GuideBox = null; NovaTalk.GuideLook = null; NovaTalk.SkipAll = false; NovaTalk.AutoNext = oldAuto;
            Running = false; StepNo = -1;
        }

        static IEnumerator Talk((NovaMood.Kind, string)[] pages, System.Action done)
        {
            if (AutoNext) NovaTalk.AutoNext = true;
            yield return NovaTalk.Feel("YOUR SCREEN", pages);
            done();
        }

        /// <summary>The little show of each part, step time st.</summary>
        static void Play(Step s, float st, float dt, RectTransform lit, RectTransform target, Rect tr, RectTransform root, RectTransform fx,
                         List<(RectTransform rt, Vector2 a, Vector2 b, float t0, float dur, float spin)> flying, PlayerController player, float yaw0, float pitch0)
        {
            var from = Vector2.Scale(NovaTalk.NovaScreen, root.rect.size);
            switch (s.Fx)
            {
                case Fx.Pulse:
                    if (lit) lit.localScale = Vector3.one * (1 + 0.035f * Mathf.Max(0, Mathf.Sin(st * 5f)));
                    break;
                case Fx.Stars: // three stars fly from NOVA into the pass
                    if (st - dt < 0.9f && st >= 0.9f)
                        for (int i = 0; i < 3; i++)
                        {
                            var star = UIX.Img(fx, "Star", new Color(1f, 0.8f, 0.3f), Icons.Get("science")); Center(star.rectTransform); star.rectTransform.sizeDelta = new Vector2(60, 60);
                            flying.Add((star.rectTransform, from + new Vector2(i * 30 - 30, 40), tr.center + new Vector2(150, 0), Time.unscaledTime + i * 0.45f, 1.0f, 360));
                        }
                    break;
                case Fx.Card: // a golden card flies and spins into the album
                    if (st - dt < 0.9f && st >= 0.9f)
                    {
                        var card = UIX.Img(fx, "Card", new Color(1f, 0.78f, 0.25f), UISprites.Round); Center(card.rectTransform); card.rectTransform.sizeDelta = new Vector2(70, 96);
                        var q = UIX.Text(card.transform, "?", 50, new Color(0.3f, 0.15f, 0f), R.Bold, TextAlignmentOptions.Center); q.rectTransform.Fill();
                        flying.Add((card.rectTransform, from + new Vector2(0, 60), tr.center, Time.unscaledTime, 1.3f, 720));
                    }
                    break;
                case Fx.Compass: // the view turns all the way round: the compass turns with it
                    if (player)
                    {
                        float u = Mathf.Clamp01((st - 0.8f) / 3.4f);
                        player.Teleport(player.transform.position, yaw0 + 360f * Tween.EaseInOut(u), pitch0);
                    }
                    break;
                case Fx.Bar: // the bar runs low (red), then fills up again
                {
                    float c = Mathf.Repeat(st, 6.5f), v;
                    if (c < 0.8f) v = 0.8f; else if (c < 2.6f) v = Mathf.Lerp(0.8f, 0.12f, (c - 0.8f) / 1.8f);
                    else if (c < 3.6f) v = 0.12f; else if (c < 4.8f) v = Mathf.Lerp(0.12f, 1f, (c - 3.6f) / 1.2f); else v = 1f;
                    demoId = s.Find; demoVal = v;
                    if (c - dt < 3.6f && c >= 3.6f) Sfx.Play("powerup", 0.3f, 1.4f);
                    break;
                }
                case Fx.Storm: // radiation climbs, then goes away again
                {
                    float c = Mathf.Repeat(st, 7f);
                    float up = c < 1 ? 0 : c < 3.5f ? (c - 1) / 2.5f : c < 4.5f ? 1 : Mathf.Max(0, 1 - (c - 4.5f) / 1.5f);
                    demoId = "RADIATION"; demoVal = 0.05f + 0.6f * up;
                    if (c - dt < 1.2f && c >= 1.2f) Sfx.Play("error", 0.3f, 0.8f);
                    break;
                }
                case Fx.Bag: // the slots light up one after the other
                    if (lit)
                    {
                        int n = Mathf.FloorToInt(st / 0.45f) % 6, prev = Mathf.FloorToInt((st - dt) / 0.45f) % 6;
                        for (int i = 0; i < lit.childCount; i++) { var sel = lit.GetChild(i).Find("Sel"); if (sel) sel.GetComponent<Image>().enabled = i == n; }
                        if (n != prev) Sfx.Play("click", 0.3f, 1.2f + n * 0.08f);
                    }
                    break;
            }
        }

        /// <summary>A part is done: everything back to normal.</summary>
        static void EndFx(Step[] steps, int cur, Hud hud, RectTransform lit)
        {
            demoId = null; demoShow.Clear();
            if (lit) lit.localScale = Vector3.one;
            if (cur < 0 || cur >= steps.Length) return;
            if (steps[cur].Fx == Fx.Bag) hud.RefreshHotbar(false);
            if (steps[cur].Fx == Fx.Compass && Game.Player) Game.Player.Teleport(Game.Player.transform.position, yawBack, pitchBack); // the view back where it was
        }

        static void Bump(RectTransform rt) => rt.localScale = Vector3.one * 1.12f;
        static void Center(RectTransform r) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f); }
        static void Corner(RectTransform r) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = Vector2.zero; }

        /// <summary>A part of the screen by name: in the HUD first, then anywhere (the album has its own canvas).</summary>
        static RectTransform Find(Hud hud, string name) { var r = FindRt(hud.transform, name); return r ? r : FindRt(null, name); }
        static RectTransform FindRt(Transform t, string name)
        {
            if (t == null) { var go = GameObject.Find(name); return go ? go.transform as RectTransform : null; }
            if (t.name == name) return t as RectTransform;
            for (int i = 0; i < t.childCount; i++) { var r = FindRt(t.GetChild(i), name); if (r) return r; }
            return null;
        }

        static readonly Vector3[] corners = new Vector3[4];
        /// <summary>The part's rectangle in the tour canvas (bottom-left = 0,0).</summary>
        static Rect ScreenRect(RectTransform t, RectTransform root)
        {
            t.GetWorldCorners(corners); // overlay canvases: world = screen pixels
            Vector2 a = corners[0], b = corners[2];
            float s = root.rect.width / Mathf.Max(1, Screen.width);
            return new Rect(a * s, (b - a) * s);
        }
    }
}
