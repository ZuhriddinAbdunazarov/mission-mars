using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>Kid-friendly helper for 7-12 year olds, so nobody gets lost:
    /// 1. ONE TASK AT A TIME: a big card pops up in the MIDDLE of the screen ("Go to the rover"). Press E and it closes.
    /// 2. a short goal line stays at the top right (what to do right now),
    /// 3. ONE big ARROW at the top of the screen that always points to the next place, with the distance,
    /// 4. a tall LIGHT BEAM over that place outside,
    /// 5. a MISSION COMPLETE card with a medal and the stars you earned after every mission,
    /// 6. NOVA repeats what to do (and why) when you are stuck for a while, or when you press H.</summary>
    public class Guide : MonoBehaviour
    {
        public static Guide I;
        public const int Total = 8;
        /// <summary>Test mode: the cards close by themselves.</summary>
        public static bool AutoClose;
        /// <summary>Where the door out of the current room is (set by the story). Used when the next place is outside.</summary>
        public static Func<Vector3> Exit;
        /// <summary>Where the green arrow points right now (NOVA flies ahead toward it); null when there is nowhere to go.</summary>
        public static Vector3? WayPoint;
        /// <summary>What the arrow calls that place ("EXIT DOOR").</summary>
        public static Func<string> ExitName;
        /// <summary>True when no mission card is waiting or open.</summary>
        public static bool CardClosed => !I || (!I.cardOpen && I.cards.Count == 0);
        /// <summary>A card is open or waiting, or a MISSION COMPLETE card is on its way (the rank-up banner waits for it).</summary>
        public static bool Busy => I && (I.cardOpen || I.cards.Count > 0 || I.rewardPending);
        bool rewardPending;

        // the medal for each mission (the "nomination" kids get when they finish it)
        static readonly string[] Medals = { "", "STORM SURVIVOR", "AIR & WATER ENGINEER", "ICE MINER", "MARS FARMER & CHEF", "POWER PLANNER", "ROCKET BUILDER", "HEAT SHIELD HUNTER", "HAPPY FACE EXPLORER" };
        // the REAL NASA DATA behind each mission (shown on its MISSION COMPLETE card)
        static readonly string[] NasaFacts = { "",
            "REAL NASA DATA: the solar flare came from NASA DONKI. In May 2024 NASA Curiosity measured a storm on Mars like 30 chest X-rays.",
            "REAL NASA DATA: MOXIE on NASA Perseverance really made oxygen from Mars air: 122 grams from 2021 to 2023.",
            "REAL NASA DATA: NASA ice maps (SWIM) show ice in the top metres of the ground. NASA Phoenix dug it up in 2008.",
            "REAL NASA DATA: NASA Veggie grew food on the Space Station. Mars gets only about 43% of the sunlight Earth gets.",
            "REAL NASA DATA: dust cut NASA InSight solar power from about 5,000 to 500 Wh per sol and ended the mission in 2022.",
            "REAL NASA DATA: NASA JPL Horizons shows Earth and Mars line up about every 26 months: your launch window.",
            "REAL NASA DATA: in 2012 NASA's Curiosity rover found round pebbles from an old river in Gale crater: Mars once had flowing water.",
            "REAL NASA DATA: NASA's Mars Global Surveyor photographed Galle, the 230 km wide 'Happy Face' crater." };

        // ---- state ----
        public int Num { get; private set; }
        /// <summary>The mission's name and its job list (NOVA reads them out in her big speech box).</summary>
        public string MissionTitle => title; public System.Collections.Generic.IReadOnlyList<string> Rows => rows;
        public string Key { get; private set; }
        string title; readonly List<string> rows = new List<string>(); readonly List<bool> done = new List<bool>(); int focus = -1;
        string hint;
        Func<Vector3> target, door; string targetName;
        bool urgent; string uTitle, uRow, uHint; Func<Vector3> uTarget; string uName;
        float idle, nextHelp = 35;
        int cardShownUpTo = -1; int starsAtStart;

        // ---- UI ----
        RectTransform panel; CanvasGroup panelGroup; TextMeshProUGUI head, titleTxt, stepTxt, foot; Image stepIcon;
        RectTransform arrow; Image arrowImg; TextMeshProUGUI arrowTxt; CanvasGroup arrowGroup;
        GameObject beam; Transform ring;
        bool dirty = true;
        // the big card in the middle
        CanvasGroup card; RectTransform cardRt; Image cardAccent, cardIcon; TextMeshProUGUI cHead, cTitle, cStep, cHint, cKey;
        bool cardOpen, cardModal; float cardTime, cardAutoHide;
        class CardData { public string Head, Title, Step, Hint, Icon, Key; public Color Col; public bool Modal; public int Mission = -1; }
        readonly List<CardData> cards = new List<CardData>(); // waiting cards, shown one after the other

        public static Guide Create(Hud hud)
        {
            var g = hud.gameObject.AddComponent<Guide>(); I = g; g.Build(hud.Root); return g;
        }

        void Build(RectTransform root)
        {
            // the short goal line, top right: the mission and the ONE thing to do now
            panel = Hud.Glass(Game.Hud.OnFootLayer, "Mission", new Vector2(1, 1), new Vector2(-40, -36), new Vector2(520, 158)).rectTransform;
            panel.pivot = new Vector2(1, 1); panel.anchoredPosition = new Vector2(-40, -36);
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>(); panelGroup.alpha = 0;
            var acc = UIX.Img(panel, "Acc", HC.Cyan); acc.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, -24));
            head = UIX.Text(panel, "", 18, HC.Cyan, R.Bold); head.characterSpacing = 6;
            head.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(-40, 24));
            titleTxt = UIX.Text(panel, "", 28, HC.Text, R.Kid); titleTxt.enableWordWrapping = false; titleTxt.enableAutoSizing = true; titleTxt.fontSizeMin = 17; titleTxt.fontSizeMax = 28; // one line, never on top of the step
            titleTxt.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -36), new Vector2(-40, 38));
            stepIcon = UIX.Img(panel, "Now", HC.Cyan, Icons.Get("play"));
            stepIcon.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -82), new Vector2(24, 24));
            stepTxt = UIX.Text(panel, "", 23, Color.white, R.KidBody); stepTxt.fontStyle = FontStyles.Bold;
            stepTxt.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(58, -78), new Vector2(-76, 48));
            stepTxt.enableAutoSizing = false; stepTxt.enableWordWrapping = true; // the panel GROWS to fit the step (see FitPanel), so it never runs into the help line below
            foot = UIX.Text(panel, "Stuck? Press  <b>H</b>  and NOVA helps", 16, HC.Dim, R.KidBody);
            foot.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(24, 8), new Vector2(-40, 22));

            // the big arrow, under the compass
            arrowGroup = UIX.Go("GuideArrow", Game.Hud.OnFootLayer).AddComponent<CanvasGroup>(); var ag = (RectTransform)arrowGroup.transform;
            ag.At(new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(420, 150)); ag.pivot = new Vector2(0.5f, 1); ag.anchoredPosition = new Vector2(0, -92);
            var disc = UIX.Img(ag, "Disc", new Color(0.015f, 0.03f, 0.045f, 0.55f), UISprites.Circle);
            disc.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(92, 92));
            arrowImg = UIX.Img(disc.transform, "Arrow", HC.Green, ArrowSprite());
            arrow = arrowImg.rectTransform; arrow.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70)); arrow.pivot = new Vector2(0.5f, 0.5f); arrow.anchoredPosition = Vector2.zero;
            arrowTxt = UIX.Text(ag, "", 26, HC.Text, R.Kid, TextAlignmentOptions.Center);
            arrowTxt.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(0, 40));
            arrowTxt.outlineWidth = 0.2f; arrowTxt.outlineColor = new Color32(0, 0, 0, 200);
            arrowGroup.alpha = 0;

            // the light beam over the next place (outside)
            beam = new GameObject("GuideBeam");
            var b = ProcMesh.Prim(PrimitiveType.Cylinder, "Beam", beam.transform, new Vector3(0, 40, 0), new Vector3(1.1f, 40, 1.1f), R.Holo(HC.Green, 1.3f, 0.3f, 1f), null, false);
            b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var r = ProcMesh.Prim(PrimitiveType.Cylinder, "Ring", beam.transform, new Vector3(0, 0.08f, 0), new Vector3(4.5f, 0.02f, 4.5f), R.Holo(HC.Green, 1.6f, 0.35f), null, false);
            r.AddComponent<Spin>().Speed = 60; ring = r.transform;
            beam.SetActive(false);

            // ---- the BIG CARD in the middle of the screen (one task at a time) ----
            card = UIX.Go("TaskCard", root).AddComponent<CanvasGroup>(); cardRt = (RectTransform)card.transform;
            // on the LEFT side, smaller, and it never stops the game (it slides in, then hides by itself)
            cardRt.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 70), new Vector2(520, 250));
            var cbg = Hud.Glass(cardRt, "Bg", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.035f, 0.05f, 0.88f)); cbg.rectTransform.Fill();
            cardAccent = UIX.Img(cardRt, "Side", HC.Amber); cardAccent.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(6, -20));
            cHead = UIX.Text(cardRt, "", 17, HC.Amber, R.Bold); cHead.characterSpacing = 6;
            cHead.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(26, -16), new Vector2(-46, 24));
            cTitle = UIX.Text(cardRt, "", 32, HC.Text, R.Title); cTitle.characterSpacing = 2;
            cTitle.enableAutoSizing = true; cTitle.fontSizeMin = 22; cTitle.fontSizeMax = 32;
            cTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(26, -40), new Vector2(-46, 42));
            cardIcon = UIX.Img(cardRt, "Icon", HC.Green, Icons.Get("play")); cardIcon.preserveAspect = true;
            cardIcon.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -96), new Vector2(34, 34));
            cStep = UIX.Text(cardRt, "", 26, Color.white, R.Kid);
            cStep.enableAutoSizing = true; cStep.fontSizeMin = 19; cStep.fontSizeMax = 27;
            cStep.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(72, -88), new Vector2(-92, 66));
            cHint = UIX.Text(cardRt, "", 19, HC.Dim, R.KidBody);
            cHint.enableAutoSizing = true; cHint.fontSizeMin = 14; cHint.fontSizeMax = 19;
            cHint.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(26, 40), new Vector2(-46, 64));
            var kc = Hud.Glass(cardRt, "Key", new Vector2(0, 0), new Vector2(26, 10), new Vector2(26, 26), new Color(0.9f, 0.95f, 1f, 0.95f));
            ((RectTransform)kc.transform).pivot = Vector2.zero; ((RectTransform)kc.transform).anchoredPosition = new Vector2(26, 10);
            var kt = UIX.Text(kc.transform, "↵", 16, new Color(0.05f, 0.08f, 0.1f), R.Bold, TextAlignmentOptions.Center); kt.rectTransform.Fill(); kt.text = "E";
            cKey = UIX.Text(cardRt, "", 15, HC.Green, R.Bold, TextAlignmentOptions.Left); cKey.characterSpacing = 2;
            cKey.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(60, 10), new Vector2(-80, 26));
            card.alpha = 0; card.gameObject.SetActive(false);
        }

        static Sprite arrowSprite;
        /// <summary>A fat arrow pointing up (drawn once, no image file needed).</summary>
        internal static Sprite ArrowSprite()
        {
            if (arrowSprite) return arrowSprite;
            const int N = 128, SS = 4; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / SS) / N) * 2 - 1, v = (y + (sy + 0.5f) / SS) / N;
                            bool head = v >= 0.44f && v <= 0.97f && Mathf.Abs(u) <= 0.9f * (0.97f - v) / 0.53f;
                            bool stem = v >= 0.04f && v < 0.46f && Mathf.Abs(u) <= 0.3f;
                            if (head || stem) hit++;
                        }
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * hit / (SS * SS)));
                }
            t.SetPixels32(px); t.Apply();
            return arrowSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ API used by the story
        /// <summary>Start mission number n (1..6) with its short steps. The first step is the current one.</summary>
        public void Mission(int n, string key, string missionTitle, params string[] steps)
        {
            Num = n; Key = key; title = missionTitle; rows.Clear(); done.Clear();
            foreach (var s in steps) { rows.Add(s); done.Add(false); }
            focus = 0; target = null; door = null; hint = null; urgent = false;
            cardShownUpTo = 0; starsAtStart = AstroPass.TotalStars;
            Fresh(); Sfx.Play("notify", 0.5f);
            Bump(panel);
            Card($"MISSION {n} OF {Total}", missionTitle, rows.Count > 0 ? rows[0] : "", null, "play", HC.Amber, "LET'S GO!", true, n);
        }
        /// <summary>A simple panel without a number (e.g. "LOOK AROUND").</summary>
        public void Note(string noteTitle, string line, string help = null)
        {
            Num = 0; Key = null; title = noteTitle; rows.Clear(); done.Clear();
            if (!string.IsNullOrEmpty(line)) { rows.Add(line); done.Add(false); }
            focus = rows.Count > 0 ? 0 : -1; target = null; door = null; hint = help ?? line; urgent = false;
            cardShownUpTo = 0;
            Fresh(); Sfx.Play("notify", 0.5f);
            if (!string.IsNullOrEmpty(line)) Card("YOUR JOB", noteTitle, line, null, "play", HC.Cyan, "OK!", true);
        }
        /// <summary>Tick step i as done.</summary>
        public void Done(int i) { if (i >= 0 && i < done.Count && !done[i]) { done[i] = true; Fresh(); Sfx.Play("click", 0.6f, 1.4f); } }
        /// <summary>Make step i the current one; say WHAT to do and WHY (NOVA repeats it if you get stuck).
        /// The first time a mission reaches a new step, the big card shows it in the middle of the screen.</summary>
        public void Focus(int i, string help, Func<Vector3> where = null, string whereName = null, Func<Vector3> doorTo = null, bool tickBefore = true)
        {
            if (tickBefore) for (int k = 0; k < i && k < done.Count; k++) if (!done[k]) { done[k] = true; dirty = true; }
            bool changed = focus != i || hint != help;
            focus = i; hint = help; target = where; targetName = whereName; door = doorTo;
            if (changed) { Fresh(); idle = 0; nextHelp = 35; }
            if (i > cardShownUpTo && i < rows.Count && Num > 0)
            {
                cardShownUpTo = i;
                Card($"MISSION {Num} OF {Total}  ·  STEP {i + 1} OF {rows.Count}", title, rows[i], help, "play", HC.Amber, "GO!", true, Num);
            }
        }
        /// <summary>Only change where the arrow points.</summary>
        public void Point(Func<Vector3> where, string whereName, Func<Vector3> doorTo = null) { target = where; targetName = whereName; door = doorTo; }
        public void Complete()
        {
            for (int k = 0; k < done.Count; k++) done[k] = true;
            focus = -1; target = null; hint = null; Fresh();
            if (Num > 0) { rewardPending = true; StartCoroutine(Reward(Num, title)); }
        }
        public void Hide() { Num = 0; Key = null; title = null; rows.Clear(); done.Clear(); target = null; hint = null; urgent = false; Fresh(); }
        public string Hint => urgent ? uHint : hint;

        /// <summary>A danger interrupts the mission (red). EndUrgent() goes back to the mission.</summary>
        public void Urgent(string t, string row, string help, Func<Vector3> where = null, string whereName = null)
        {
            urgent = true; uTitle = t; uRow = row; uHint = help; uTarget = where; uName = whereName; Fresh(); idle = 0; nextHelp = 25;
            Card("DANGER!", t, row, help, "warn", HC.Red, "", false); // shows for a few seconds, never stops you
        }
        public void EndUrgent() { if (!urgent) return; urgent = false; Fresh(); }

        /// <summary>MISSION COMPLETE: a medal (nomination) and the stars this mission gave you.</summary>
        System.Collections.IEnumerator Reward(int n, string missionTitle)
        {
            yield return new WaitForSeconds(1.8f); // stars given right after the last step count too
            rewardPending = false;
            int got = Mathf.Max(0, AstroPass.TotalStars - starsAtStart);
            string medal = n < Medals.Length ? Medals[n] : missionTitle;
            string stars = got > 0 ? $"<color=#FFC53D>+{got} STAR{(got > 1 ? "S" : "")}</color> for your Astronaut Pass" : "Well done, Commander!";
            string next = n < Total ? $"Next: MISSION {n + 1} OF {Total}" : "You can fly home!";
            Sfx.Play("success", 0.9f); Sfx.Play("powerup", 0.5f, 1.2f);
            string fact = n < NasaFacts.Length ? NasaFacts[n] : "";
            ovHead = $"MISSION {n} COMPLETE!"; ovTitle = "MEDAL: " + medal; ovStep = stars; ovUntil = Time.unscaledTime + 7f; dirty = true;
            Bump(panel);
            if (!string.IsNullOrEmpty(fact) && Game.Hud) { var f = Loc.T(fact); Game.Hud.Toast("REAL NASA DATA", f.Substring(f.IndexOf(':') + 1).Trim(), "science", HC.Green); } // translate the whole line, then drop its "REAL NASA DATA:" start
        }

        void Card(string h, string t, string step, string why, string icon, Color col, string key, bool modal, int mission = -1)
        {
            if (modal) { Bump(panel); Sfx.Play("notify", 0.5f); } // the top-right panel slides a little to show something is new
            return; // only ONE mission panel (top right): no extra card on the left or in the middle
#pragma warning disable CS0162
            var c = new CardData { Head = h, Title = t, Step = step, Hint = why, Icon = icon, Col = col, Key = key, Modal = modal, Mission = mission };
            if (!modal)
            {   // a danger flash: shown at once, but never over a task card
                if (cardOpen && cardModal) return;
                cards.RemoveAll(x => !x.Modal); cards.Insert(0, c); if (cardOpen) CloseCard(false);
                return;
            }
            // a newer step of the same mission replaces an older step card that is still waiting
            if (mission > 0) cards.RemoveAll(x => x.Mission == mission);
            cards.Add(c);
        }

        void OpenCard(CardData c)
        {
            cardOpen = true; cardModal = c.Modal; cardTime = 0; cardAutoHide = c.Modal ? (AutoClose ? 1.4f : 7f) : 4f; // hides by itself: the game never stops
            cHead.text = c.Head; cHead.color = c.Col; cardAccent.color = c.Col;
            cTitle.text = c.Title ?? "";
            cStep.text = c.Step ?? ""; cardIcon.sprite = Icons.Get(c.Icon); cardIcon.color = c.Col;
            cHint.text = c.Hint ?? "";
            cKey.text = c.Modal ? $"{c.Key}   (E hides this card)" : "";
            cKey.transform.parent.Find("Key").gameObject.SetActive(c.Modal);
            card.gameObject.SetActive(true);
            // (the card never stops the game: no window, you can keep walking)
            Tween.Fade(card, 1, 0.2f);
            Tween.Run(0.35f, k => cardRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, Tween.Back(k)));
            Sfx.Play("notify", 0.6f);
        }

        void CloseCard(bool sound = true)
        {
            if (!cardOpen) return;
            cardOpen = false;
            if (cardModal && !Game.Paused) Computers.ClosedFrame = Time.frameCount;
            cardModal = false;
            if (sound) Sfx.Play("click", 0.6f, 1.2f);
            Tween.Fade(card, 0, 0.2f, () => { if (!cardOpen && card) card.gameObject.SetActive(false); });
        }

        static void Bump(RectTransform rt) => Tween.Run(0.5f, t => rt.anchoredPosition = new Vector2(Mathf.Lerp(20, -40, Tween.EaseOut(t)), -36));

        void Fresh() { dirty = true; }

        string ovHead, ovTitle, ovStep; float ovUntil;
        void Redraw()
        {
            dirty = false;
            bool show = urgent || !string.IsNullOrEmpty(title);
            Tween.Fade(panelGroup, show ? 1 : 0, 0.3f);
            if (!show) return;
            if (urgent)
            {
                head.text = "DANGER!"; head.color = HC.Red; titleTxt.text = uTitle; titleTxt.color = new Color(1f, 0.75f, 0.7f);
                stepIcon.sprite = Icons.Get("warn"); stepIcon.color = HC.Red; stepTxt.text = uRow;
                return;
            }
            if (ovUntil > 0)
            {   // MISSION COMPLETE, shown on this same panel (no second panel)
                head.text = ovHead; head.color = HC.Green; titleTxt.text = ovTitle; titleTxt.color = HC.Text;
                stepIcon.sprite = Icons.Get("check"); stepIcon.color = HC.Green; stepTxt.text = ovStep;
                return;
            }
            head.text = Num > 0 ? $"MISSION {Num} OF {Total}" : "YOUR JOB"; head.color = HC.Cyan;
            titleTxt.text = title; titleTxt.color = HC.Text;
            // only the ONE thing to do now (no long to-do list)
            int now = focus >= 0 && focus < rows.Count ? focus : -1;
            if (now < 0) for (int k = 0; k < rows.Count; k++) if (!done[k]) { now = k; break; }
            bool allDone = rows.Count > 0 && now < 0;
            stepIcon.sprite = Icons.Get(allDone ? "check" : "play"); stepIcon.color = allDone ? HC.Green : HC.Cyan;
            stepTxt.text = allDone ? "DONE!" : now >= 0 ? rows[now] : "";
        }

        // ------------------------------------------------------------------
        /// <summary>The goal panel grows with its text: a step on 2 or 3 lines (Russian is longer) pushes the
        /// "Stuck? Press H" line down instead of writing over it.</summary>
        void FitPanel()
        {
            if (!panel || !stepTxt) return;
            float w = stepTxt.rectTransform.rect.width; if (w < 10) return;
            float h = string.IsNullOrEmpty(stepTxt.text) ? 28 : Mathf.Clamp(stepTxt.GetPreferredValues(stepTxt.text, w, 0).y, 28, 170);
            stepTxt.rectTransform.sizeDelta = new Vector2(stepTxt.rectTransform.sizeDelta.x, h + 4);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Max(158, 78 + h + 42));
        }

        void Update()
        {
            if (ovUntil > 0 && Time.unscaledTime > ovUntil) { ovUntil = 0; dirty = true; }
            if (dirty) Redraw();
            FitPanel();
            var p = Game.Player; var cam = Game.Cam; var hud = Game.Hud;

            // the big card: open it when the player is free (not during a film, a menu or another window)
            if (cards.Count > 0 && !cardOpen)
            {
                var c = cards[0];
                bool free = !UIState.Cinematic && !Game.InMenu && !Game.Paused && (!c.Modal || (!UIState.Modal && p && !p.Frozen));
                if (free) { cards.RemoveAt(0); OpenCard(c); }
            }
            if (cardOpen)
            {
                cardTime += Time.unscaledDeltaTime;
                bool nothingAimed = !(hud && hud.Interactor && hud.Interactor.Current);
                bool close = cardModal && cardTime > 0.35f && ((Input.GetKeyDown(KeyCode.E) && nothingAimed) || Input.GetKeyDown(KeyCode.Return));
                if (cardAutoHide > 0 && cardTime > cardAutoHide) close = true;
                if (Game.Paused || Game.InMenu) close = false;
                if (close) CloseCard();
            }

            bool play = p && cam && !UIState.Cinematic && !UIState.Modal && !Game.InMenu;

            // where the arrow points: the target, or the door that leads to it
            Func<Vector3> tgt = urgent ? uTarget : target; string name = urgent ? uName : targetName;
            Vector3 tp = Vector3.zero; bool has = play && tgt != null;
            if (has)
            {
                tp = tgt();
                bool otherSpace = Mathf.Abs(tp.y - p.transform.position.y) > 25f; // rooms are built far below the surface
                if (otherSpace)
                {
                    bool insideNow = Game.Suit && (Game.Suit.Inside || Game.Suit.Underground);
                    if (insideNow && Exit != null) { tp = Exit(); name = ExitName != null ? ExitName() : "EXIT DOOR"; }
                    else if (!insideNow && door != null) { tp = door(); }
                    else has = false;
                    if (has && Mathf.Abs(tp.y - p.transform.position.y) > 25f) has = false;
                }
            }
            float dist = has ? Vector3.Distance(Flat(p.transform.position), Flat(tp)) : 0;
            WayPoint = has ? tp : (Vector3?)null;
            arrowGroup.alpha = Mathf.MoveTowards(arrowGroup.alpha, has ? 1 : 0, Time.unscaledDeltaTime * 4);
            if (has)
            {
                var f = cam.transform.forward; f.y = 0; var d = tp - p.Head.position; d.y = 0;
                float ang = Vector3.SignedAngle(f, d, Vector3.up);
                arrow.localEulerAngles = new Vector3(0, 0, -ang);
                bool here = dist < 3.5f;
                float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 5);
                arrowImg.color = (here ? HC.Amber : Mathf.Abs(ang) < 20 ? HC.Green : Color.Lerp(HC.Green, HC.Amber, 0.4f)) * new Color(1, 1, 1, pulse);
                // "Press E" only when E really does something here (something to use is in front of you)
                bool canUse = hud && hud.Interactor && hud.Interactor.Current;
                arrowTxt.text = here ? (canUse ? $"{name}: HERE! Press <b>E</b>" : $"{name}: HERE!") : $"{name}  <color=#B8FFC8>{dist:0} m</color>"; // Russian: Loc template "{0}  … {1} m" → "… м"
            }

            // the beam over the place (only outside, not too close)
            bool beamOn = has && !(Game.Suit && (Game.Suit.Inside || Game.Suit.Underground)) && dist > 7f;
            if (beam.activeSelf != beamOn) beam.SetActive(beamOn);
            if (beamOn) beam.transform.position = new Vector3(tp.x, MarsTerrain.H(tp.x, tp.z), tp.z);

            // NOVA helps when you are stuck (or when you press H)
            if (!hud || string.IsNullOrEmpty(Hint)) return;
            bool canTalk = play && !p.Frozen && !hud.Talking;
            if (canTalk) idle += Time.deltaTime;
            if (canTalk && Input.GetKeyDown(KeyCode.H)) { hud.Say(Hint, 6); idle = 0; }
            else if (canTalk && idle > nextHelp) { hud.Say(Hint, 6); idle = 0; nextHelp = 45; }
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
