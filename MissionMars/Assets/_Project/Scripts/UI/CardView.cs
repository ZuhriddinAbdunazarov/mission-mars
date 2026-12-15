using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>The NASA FACT CARD window, the card ALBUM (C key), the card counter under the Astronaut Pass and the
    /// big "UPGRADE UNLOCKED" banner. Everything is animated: the card flips in, a shine sweeps over it, a gold
    /// card gets a stamp and confetti and then flies into the counter.</summary>
    public class CardView : MonoBehaviour
    {
        public static CardView I;
        /// <summary>Test mode: answer every card right by itself.</summary>
        public static bool AutoAnswer;
        static readonly Color Gold = new Color(1f, 0.8f, 0.3f), Silver = new Color(0.78f, 0.82f, 0.88f), Ink = new Color(0.03f, 0.05f, 0.08f, 0.96f);

        RectTransform root, counterRt; TextMeshProUGUI counterTxt; CanvasGroup counterG;
        // card window
        CanvasGroup dim; RectTransform card; Image cardGlow, cardBorder, shine, stamp; TextMeshProUGUI cHead, cTitle, cFact, cQ, cFeedback, stampTxt;
        RawImage photo; readonly List<(Button b, Image bg, TextMeshProUGUI t)> answers = new List<(Button, Image, TextMeshProUGUI)>();
        Button cNext; TextMeshProUGUI cNextTxt; int chosen = -1; bool next; bool open;
        // album
        CanvasGroup album; RectTransform albumPanel; readonly List<(RectTransform rt, Image bg, Image border, RawImage pic, TextMeshProUGUI title, TextMeshProUGUI sub, TextMeshProUGUI q, Image ribbon, TextMeshProUGUI ribbonTxt)> slots = new List<(RectTransform, Image, Image, RawImage, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, Image, TextMeshProUGUI)>();
        readonly List<(Image icon, TextMeshProUGUI txt, Image node, Image ring)> ladder = new List<(Image, TextMeshProUGUI, Image, Image)>();
        Image roadFill; const float RoadW = 1420f;
        TextMeshProUGUI albumCount; bool albumOpen;
        // upgrade banner
        CanvasGroup banner; RectTransform bannerRt; TextMeshProUGUI bTitle, bInfo; Image bIcon;
        readonly Queue<(string name, string info, string icon, string nova)> unlocks = new Queue<(string, string, string, string)>();
        Waypoint finderWp;

        public static void Create() { if (I) return; var g = new GameObject("CardView"); I = g.AddComponent<CardView>(); I.Build(); }

        void Build()
        {
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 60;
            var cs = gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;

            // ---- counter under the Astronaut Pass
            var cbg = Hud.Glass(root, "Cards", new Vector2(0, 1), new Vector2(40, -238), new Vector2(290, 50)); counterRt = cbg.rectTransform; counterRt.pivot = new Vector2(0, 1); counterRt.anchoredPosition = new Vector2(40, -238);
            counterG = cbg.gameObject.AddComponent<CanvasGroup>(); counterG.alpha = 0; Hud.Framed(cbg); // (design sheet)
            // the album's key, right on the badge: kids see that C opens it (and a click opens it too)
            var ckey = Hud.Glass(counterRt, "Key", new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(34, 34), SK.KeyFill); ckey.transform.GetChild(0).GetComponent<Image>().color = SK.Cyan; ckey.rectTransform.pivot = new Vector2(1, 0.5f); ckey.rectTransform.anchoredPosition = new Vector2(-12, 0);
            var ckt = UIX.Text(ckey.transform, "C", 20, Color.white, R.Bold, TextAlignmentOptions.Center); ckt.rectTransform.Fill();
            var cAlb = UIX.Text(counterRt, "ALBUM", 16, HC.Dim, R.Bold, TextAlignmentOptions.MidlineRight); cAlb.characterSpacing = 3; cAlb.rectTransform.Set(new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(110, 0));
            cAlb.enableWordWrapping = false; cAlb.enableAutoSizing = true; cAlb.fontSizeMin = 11; cAlb.fontSizeMax = 16;
            cbg.raycastTarget = true; cbg.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!albumOpen && !Game.InMenu && !Game.Paused && !UIState.Cinematic && !UIState.Modal) ShowAlbum(true); });
            var ci = UIX.Img(counterRt, "Icon", Gold, CardSprite()); ci.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(26, 34));
            counterTxt = UIX.Text(counterRt, "", 22, HC.Text, R.Bold, TextAlignmentOptions.Left); counterTxt.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(-60, 0));

            // ---- the card window
            dim = UIX.Go("Dim", root).AddComponent<CanvasGroup>(); ((RectTransform)dim.transform).Fill();
            var dimImg = UIX.Img(dim.transform, "Bg", new Color(0, 0.01f, 0.03f, 0.78f)); dimImg.rectTransform.Fill(); dimImg.raycastTarget = true;
            dim.alpha = 0; dim.blocksRaycasts = false; dim.interactable = false;
            cardGlow = UIX.Img(dim.transform, "Glow", new Color(Gold.r, Gold.g, Gold.b, 0.35f), UISprites.Glow); cardGlow.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 1300));
            card = UIX.Go("Card", dim.transform).RT(); card.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 960));
            var face = UIX.Img(card, "Face", Ink, UISprites.Round); face.rectTransform.Fill();
            card.gameObject.AddComponent<RectMask2D>();
            cardBorder = UIX.Img(card, "Border", Gold, UISprites.RoundOutline); cardBorder.rectTransform.Fill(-2);
            cHead = UIX.Text(card, "", 18, Gold, R.Bold, TextAlignmentOptions.Center); cHead.characterSpacing = 8; cHead.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(-40, 26));
            cTitle = UIX.Text(card, "", 40, HC.Text, R.Title, TextAlignmentOptions.Center); cTitle.enableWordWrapping = false; cTitle.enableAutoSizing = true; cTitle.fontSizeMin = 22; cTitle.fontSizeMax = 40;
            cTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(-60, 52));
            var frame = UIX.Img(card, "PhotoFrame", new Color(1, 1, 1, 0.08f), UISprites.Round); frame.rectTransform.Set(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(680, 330));
            photo = new GameObject("Photo").AddComponent<RawImage>(); photo.transform.SetParent(frame.transform, false); photo.rectTransform.Fill(6);
            cFact = UIX.Text(card, "", 22, new Color(0.85f, 0.9f, 0.96f), R.KidBody, TextAlignmentOptions.TopLeft); cFact.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -456), new Vector2(-80, 120));
            cFact.enableAutoSizing = true; cFact.fontSizeMin = 15; cFact.fontSizeMax = 22;
            cQ = UIX.Text(card, "", 25, Gold, R.Kid, TextAlignmentOptions.Center); cQ.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -584), new Vector2(-70, 66));
            cQ.enableAutoSizing = true; cQ.fontSizeMin = 16; cQ.fontSizeMax = 25;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = UIX.Button(card, "", () => { if (chosen < 0) chosen = idx; }, 330, 62, 19, HC.Cyan);
                var brt = (RectTransform)b.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1); brt.pivot = new Vector2(0.5f, 1);
                brt.anchoredPosition = new Vector2((i % 2 == 0 ? -172 : 172), -660 - (i / 2) * 72);
                var t = b.GetComponentInChildren<TextMeshProUGUI>(); t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 19; t.enableWordWrapping = true;
                answers.Add((b, b.GetComponent<Image>(), t));
            }
            cFeedback = UIX.Text(card, "", 19, HC.Text, R.KidBody, TextAlignmentOptions.Center); cFeedback.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(-70, 64));
            cFeedback.enableAutoSizing = true; cFeedback.fontSizeMin = 13; cFeedback.fontSizeMax = 19;
            cNext = UIX.Button(card, "ADD TO MY ALBUM  (E)", () => next = true, 380, 58, 20, Gold);
            var nrt = (RectTransform)cNext.transform; nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0); nrt.pivot = new Vector2(0.5f, 0); nrt.anchoredPosition = new Vector2(0, 24);
            cNextTxt = cNext.GetComponentInChildren<TextMeshProUGUI>(); cNext.gameObject.SetActive(false);
            shine = UIX.Img(card, "Shine", new Color(1, 1, 1, 0.22f)); shine.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(-900, 0), new Vector2(120, 1600)); shine.rectTransform.localRotation = Quaternion.Euler(0, 0, -22);
            stamp = UIX.Img(card, "Stamp", new Color(Gold.r, Gold.g, Gold.b, 0.95f), UISprites.Round); stamp.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(140, 120), new Vector2(360, 90)); stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12);
            stampTxt = UIX.Text(stamp.transform, "GOLD CARD!", 38, Ink, R.Title, TextAlignmentOptions.Center); stampTxt.rectTransform.Fill();
            stampTxt.margin = new Vector4(18, 0, 18, 0); stampTxt.enableWordWrapping = false; stampTxt.enableAutoSizing = true; stampTxt.fontSizeMin = 16; stampTxt.fontSizeMax = 38; // Russian words are longer: one line, smaller
            stamp.gameObject.SetActive(false);

            // ---- the album: a sticker album with a 4-step "how it works" strip and an UPGRADE ROAD
            album = UIX.Go("Album", root).AddComponent<CanvasGroup>(); ((RectTransform)album.transform).Fill();
            var abg = UIX.Img(album.transform, "Bg", new Color(0, 0.01f, 0.03f, 0.84f)); abg.rectTransform.Fill(); abg.raycastTarget = true;
            album.alpha = 0; album.blocksRaycasts = false; album.interactable = false;
            albumPanel = UIX.Go("Panel", album.transform).RT(); albumPanel.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640, 990));
            var apb = Hud.Glass(albumPanel, "Bg", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, SK.NavySolid); apb.rectTransform.Fill(); Hud.Framed(apb);
            var top = UIX.Img(albumPanel, "TopGlow", new Color(Gold.r, Gold.g, Gold.b, 0.12f), UISprites.Glow); top.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1500, 260));
            var rnd = new System.Random(7);
            for (int i = 0; i < 60; i++)
            {   // a few stars on the album page
                var st = UIX.Img(albumPanel, "Star", new Color(1, 1, 1, 0.05f + (float)rnd.NextDouble() * 0.12f), UISprites.Circle);
                float sz = 2 + (float)rnd.NextDouble() * 4; st.rectTransform.At(new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble()), Vector2.zero, new Vector2(sz, sz));
            }
            var tIcon = UIX.Img(albumPanel, "TitleIcon", Gold, CardSprite()); tIcon.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -28), new Vector2(40, 52));
            var at = UIX.Text(albumPanel, "MY NASA CARD ALBUM", 46, HC.Text, R.Title, TextAlignmentOptions.Left); at.rectTransform.Set(new Vector2(0, 1), new Vector2(0.7f, 1), new Vector2(0, 1), new Vector2(104, -26), new Vector2(-104, 58));
            at.enableWordWrapping = false; at.enableAutoSizing = true; at.fontSizeMin = 24; at.fontSizeMax = 46;
            albumCount = UIX.Text(albumPanel, "", 30, Gold, R.Title, TextAlignmentOptions.Right); albumCount.rectTransform.Set(new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-130, -34), new Vector2(-150, 44));
            albumCount.enableWordWrapping = false; albumCount.enableAutoSizing = true; albumCount.fontSizeMin = 16; albumCount.fontSizeMax = 30;
            var cstar = UIX.Img(albumPanel, "CountStar", Gold, Icons.Get("science")); cstar.rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-380, -36), new Vector2(40, 40));
            var close = UIX.Button(albumPanel, "X", () => ShowAlbum(false), 64, 64, 30, HC.Cyan);
            var crt = (RectTransform)close.transform; crt.anchorMin = crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(1, 1); crt.anchoredPosition = new Vector2(-40, -24);
            var ch = UIX.Text(albumPanel, "C", 15, HC.Dim, R.Bold, TextAlignmentOptions.Center); ch.rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-72, -92), new Vector2(60, 20));
            // how it works, in 4 steps
            string[] steps = { "Find a glowing card on Mars", "Answer its question", "Right answer = GOLD card", "GOLD cards unlock UPGRADES" };
            string[] stepIcons = { "science", "data", "check", "power" };
            for (int i = 0; i < 4; i++)
            {
                var chip = Hud.Glass(albumPanel, "Step" + i, new Vector2(0, 1), Vector2.zero, new Vector2(352, 62), new Color(0.06f, 0.09f, 0.13f, 0.9f));
                chip.rectTransform.pivot = new Vector2(0, 1); chip.rectTransform.anchoredPosition = new Vector2(48 + i * 392, -104);
                var num = UIX.Img(chip.transform, "Num", i == 3 ? Gold : HC.Cyan, UISprites.Circle); num.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(42, 42));
                var nt = UIX.Text(num.transform, (i + 1).ToString(), 24, Ink, R.Title, TextAlignmentOptions.Center); nt.rectTransform.Fill();
                var sx = UIX.Text(chip.transform, steps[i], 19, HC.Text, R.Kid, TextAlignmentOptions.Left); sx.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 0.5f), new Vector2(62, 0), new Vector2(-72, -6));
                sx.enableAutoSizing = true; sx.fontSizeMin = 12; sx.fontSizeMax = 19;
                if (i < 3) { var ar = UIX.Text(albumPanel, "›", 44, Gold, R.Title, TextAlignmentOptions.Center); ar.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(48 + i * 392 + 372, -100), new Vector2(40, 60)); }
            }
            // the 8 card places (like stickers, a little crooked)
            float[] tilt = { -2.5f, 1.5f, -1f, 2.5f, 2f, -1.5f, 1f, -2f };
            for (int i = 0; i < FactCards.Count; i++)
            {
                int idx = i;
                var srt = UIX.Go("Slot" + i, albumPanel).RT(); srt.At(new Vector2(0.5f, 1), new Vector2(-510 + (i % 4) * 340, -188 - (i / 4) * 300), new Vector2(312, 280)); srt.pivot = new Vector2(0.5f, 1);
                srt.localEulerAngles = new Vector3(0, 0, tilt[i]);
                var shadow = UIX.Img(srt, "Shadow", new Color(0, 0, 0, 0.45f), UISprites.Round); shadow.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(6, -8), Vector2.zero);
                var sbg = UIX.Img(srt, "Bg", new Color(0.06f, 0.08f, 0.12f, 1f), UISprites.Round); sbg.rectTransform.Fill(); sbg.raycastTarget = true;
                var btn = sbg.gameObject.AddComponent<Button>(); btn.onClick.AddListener(() => SlotClicked(idx));
                var sbd = UIX.Img(srt, "Border", Silver, UISprites.RoundOutline); sbd.rectTransform.Fill(-3);
                var pic = new GameObject("Pic").AddComponent<RawImage>(); pic.transform.SetParent(srt, false); pic.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 160));
                var q = UIX.Text(srt, "?", 110, new Color(1, 1, 1, 0.16f), R.Title, TextAlignmentOptions.Center); q.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 160));
                var stt = UIX.Text(srt, "", 23, HC.Text, R.Title, TextAlignmentOptions.Center); stt.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 64), new Vector2(-20, 50));
                stt.enableWordWrapping = false; stt.enableAutoSizing = true; stt.fontSizeMin = 13; stt.fontSizeMax = 23;
                var ss = UIX.Text(srt, "", 17, HC.Dim, R.KidBody, TextAlignmentOptions.Center); ss.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-24, 50));
                ss.enableAutoSizing = true; ss.fontSizeMin = 11; ss.fontSizeMax = 17;
                var rib = UIX.Img(srt, "Ribbon", Gold, UISprites.Round); rib.rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-46, -10), new Vector2(150, 40)); rib.rectTransform.localEulerAngles = new Vector3(0, 0, -14);
                var rstar = UIX.Img(rib.transform, "Star", Ink, Icons.Get("science")); rstar.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(24, 24));
                var rt = UIX.Text(rib.transform, "", 18, Ink, R.Title, TextAlignmentOptions.Center); rt.rectTransform.Fill(); rt.margin = new Vector4(26, 0, 4, 0); rt.enableWordWrapping = false; rt.enableAutoSizing = true; rt.fontSizeMin = 10; rt.fontSizeMax = 18;
                slots.Add((srt, sbg, sbd, pic, stt, ss, q, rib, rt));
            }
            // the UPGRADE ROAD: a bar that fills with your gold cards, with a stop for every upgrade
            var rl = UIX.Text(albumPanel, "UPGRADE ROAD:  every GOLD card brings you closer!", 21, Gold, R.Kid, TextAlignmentOptions.Left); rl.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(60, 186), new Vector2(-120, 30));
            var track = UIX.Img(albumPanel, "Track", new Color(1, 1, 1, 0.1f), UISprites.Round); track.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(110, 140), new Vector2(RoadW, 16));
            roadFill = UIX.Img(track.transform, "Fill", Gold, UISprites.Round); roadFill.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 0));
            for (int i = 0; i < Upgrades.List.Length; i++)
            {
                var u = Upgrades.List[i]; float x = 110 + RoadW * (i + 1) / Upgrades.List.Length; // evenly spaced stops
                var node = UIX.Img(albumPanel, "Node" + i, new Color(0.1f, 0.12f, 0.16f, 1f), UISprites.Circle); node.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(x, 140), new Vector2(76, 76));
                var ring = UIX.Img(node.transform, "Ring", Silver, UISprites.Ring); ring.rectTransform.Fill(-3);
                var ic = UIX.Img(node.transform, "Icon", Silver, Icons.Get(u.icon)); ic.rectTransform.Fill(16);
                var lab = UIX.Text(albumPanel, "", 16, HC.Text, R.Bold, TextAlignmentOptions.Center); lab.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(x, 96), new Vector2(260, 84));
                lab.enableAutoSizing = true; lab.fontSizeMin = 11; lab.fontSizeMax = 16;
                ladder.Add((ic, lab, node, ring));
            }
            var zero = UIX.Text(albumPanel, "0", 18, HC.Dim, R.Bold, TextAlignmentOptions.Center); zero.rectTransform.Set(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(86, 140), new Vector2(40, 30));

            // ---- the upgrade banner
            banner = UIX.Go("Upgrade", root).AddComponent<CanvasGroup>(); bannerRt = (RectTransform)banner.transform; bannerRt.At(new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(900, 150));
            var bbg = Hud.Glass(bannerRt, "Bg", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.06f, 0.01f, 0.92f)); bbg.rectTransform.Fill();
            var bbd = UIX.Img(bannerRt, "Border", Gold, UISprites.RoundOutline); bbd.rectTransform.Fill(-2);
            bIcon = UIX.Img(bannerRt, "Icon", Gold, Icons.Get("science")); bIcon.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(84, 84));
            var bh = UIX.Text(bannerRt, "UPGRADE UNLOCKED", 18, Gold, R.Bold, TextAlignmentOptions.Left); bh.characterSpacing = 8; bh.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(140, -18), new Vector2(-170, 26));
            bTitle = UIX.Text(bannerRt, "", 40, HC.Text, R.Title, TextAlignmentOptions.Left); bTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(140, -44), new Vector2(-170, 50));
            bTitle.enableWordWrapping = false; bTitle.enableAutoSizing = true; bTitle.fontSizeMin = 22; bTitle.fontSizeMax = 40;
            bInfo = UIX.Text(bannerRt, "", 21, HC.Dim, R.KidBody, TextAlignmentOptions.Left); bInfo.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(140, -98), new Vector2(-170, 40));
            banner.alpha = 0; bannerRt.gameObject.SetActive(false);
            RefreshCounter(false);
        }

        // ------------------------------------------------------------------ the card counter
        void RefreshCounter(bool bump)
        {
            counterTxt.text = $"{FactCards.GoldCount}/{FactCards.Count}";
            if (bump) { StartCoroutine(Bump(counterRt, 1.35f)); shownUntil = Time.unscaledTime + 6f; }
        }
        float shownUntil;
        void Update()
        {
            bool hudOn = Game.Hud && Game.Hud.Visible && Game.Hud.OnFootLayer.gameObject.activeSelf && !Game.InMenu && !UIState.Cinematic;
            // a simpler screen for kids: the card counter shows only for a moment after a new card, in NOVA's screen tour, or while TAB is held
            bool want = hudOn && (Time.unscaledTime < shownUntil || HudTour.Running || Input.GetKey(KeyCode.Tab));
            counterG.alpha = Mathf.MoveTowards(counterG.alpha, want ? 1 : 0, Time.unscaledDeltaTime * 3);
            // C opens the album (not while another window, a film or the pause menu is open)
            if (Input.GetKeyDown(KeyCode.C) && !open && !Game.InMenu && !Game.Paused && !UIState.Cinematic && (albumOpen || !UIState.Modal) && Game.Player)
                ShowAlbum(!albumOpen);
            if (albumOpen && Input.GetKeyDown(KeyCode.Escape)) ShowAlbum(false);
            // CARD FINDER: a gold marker over the nearest card you still need
            if (Upgrades.Has("finder") && Game.Hud && Game.Player)
            {
                var near = FactCards.Nearest(Game.Player.transform.position);
                if (near && finderWp == null) finderWp = Game.Hud.AddWaypoint("NASA CARD", () => { var n = FactCards.Nearest(Game.Player.transform.position); return n ? n.transform.position : Game.Player.transform.position; }, Gold);
                if (!near && finderWp != null) { Game.Hud.RemoveWaypoint(finderWp); finderWp = null; }
            }
            if (unlocks.Count > 0 && !bannerRt.gameObject.activeSelf && !open && !albumOpen) bannerCo = StartCoroutine(Banner(unlocks.Dequeue()));
        }

        // ------------------------------------------------------------------ open a card
        bool wasFrozen, albumWasFrozen;
        public static bool IsOpen => I && (I.open || I.albumOpen);
        public static void Open(int i) { if (I && !I.open && !I.albumOpen) I.StartCoroutine(I.Run(i)); }

        IEnumerator Run(int i)
        {
            var def = FactCards.All[i];
            var q = def.Q.Shuffled(); // the right answer in a random place
            open = true; UIState.Push(); Sfx.Play("whoosh", 0.5f, 1.4f); wasFrozen = Game.Player && Game.Player.Frozen;
            HideBanner(); // an "UPGRADE UNLOCKED" still on screen would cover the card
            if (Game.Player) Game.Player.Frozen = true;
            cHead.text = $"NASA FACT CARD  {i + 1} / {FactCards.Count}";
            cTitle.text = def.Title; cFact.text = def.Fact; cQ.text = q.Q;
            var tex = R.Tex(def.Photo.Replace("Tex/", "")); if (!tex) tex = Resources.Load<Texture2D>(def.Photo);
            photo.texture = tex; photo.color = tex ? Color.white : new Color(1, 1, 1, 0);
            if (tex) FitPhoto(photo, tex, 668, 318);
            for (int k = 0; k < 4; k++) { answers[k].t.text = $"<color=#7FE3FF>{k + 1}</color>  " + Loc.T(q.A[k]); answers[k].b.interactable = true; answers[k].bg.color = new Color(0.06f, 0.08f, 0.11f, 0.85f); }
            cFeedback.text = ""; cNext.gameObject.SetActive(false); stamp.gameObject.SetActive(false);
            cardBorder.color = Gold; cardGlow.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
            dim.blocksRaycasts = true; dim.interactable = true;
            // flip in: the card turns from its edge to face you, a little bounce at the end
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.55f)
            {
                float k = BackOut(Mathf.Clamp01(t));
                dim.alpha = Mathf.Clamp01(t * 2.5f);
                card.localEulerAngles = new Vector3(0, Mathf.Lerp(90, 0, k), 0); card.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, k);
                yield return null;
            }
            card.localEulerAngles = Vector3.zero; card.localScale = Vector3.one; dim.alpha = 1;
            StartCoroutine(Shine());
            StartCoroutine(GlowPulse());
            if (AutoAnswer) StartCoroutine(Auto(q));
            // answer: 1-4 keys or a click
            chosen = -1;
            while (chosen < 0)
            {
                for (int k = 0; k < 4; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) chosen = k;
                yield return null;
            }
            bool right = chosen == q.Correct;
            foreach (var a in answers) a.b.interactable = false;
            if (right)
            {
                answers[chosen].bg.color = new Color(0.1f, 0.42f, 0.2f, 0.95f);
                FactCards.Gold[i] = true; FactCards.Silver[i] = false;
                cFeedback.text = $"<color={HC.Hex(HC.Green)}><b>CORRECT!</b></color>  {q.Explain}";
                Sfx.Play("success", 0.9f); Sfx.Play("powerup", 0.5f, 1.5f);
                StartCoroutine(Stamp("GOLD CARD!", Gold)); StartCoroutine(Confetti()); StartCoroutine(Shine());
                cNextTxt.text = "ADD TO MY ALBUM  (E)";
            }
            else
            {
                answers[chosen].bg.color = new Color(0.45f, 0.08f, 0.06f, 0.95f); answers[q.Correct].bg.color = new Color(0.1f, 0.3f, 0.18f, 0.9f);
                if (!FactCards.Gold[i]) FactCards.Silver[i] = true;
                cFeedback.text = $"<color={HC.Hex(HC.Amber)}><b>Not this time!</b></color>  {q.Explain}  <color=#9FB6D6>(Try again later from your album: press C.)</color>";
                Sfx.Play("error", 0.6f);
                cardBorder.color = Silver; cardGlow.color = new Color(Silver.r, Silver.g, Silver.b, 0.25f);
                StartCoroutine(Shake(card)); StartCoroutine(Stamp("SILVER CARD", Silver));
                cNextTxt.text = "KEEP IT AS SILVER  (E)";
            }
            cNext.gameObject.SetActive(true); next = false;
            if (AutoAnswer) StartCoroutine(AutoNext());
            while (!next) { if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) next = true; yield return null; }
            // the card shrinks and flies into the counter under the Astronaut Pass
            if (FactCards.Spots[i]) { FX.BurstSparks(FactCards.Spots[i].transform.position + Vector3.up * 1.3f, Gold, 40); FactCards.Spots[i].SetActive(false); }
            Vector2 from = card.anchoredPosition; var cRect = root.rect;
            Vector2 to = new Vector2(-cRect.width / 2 + 145, cRect.height / 2 - 263);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.5f)
            {
                float k = Tween.EaseInOut(t);
                card.anchoredPosition = Vector2.Lerp(from, to, k); card.localScale = Vector3.one * Mathf.Lerp(1f, 0.08f, k);
                card.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(0, 20, k)); dim.alpha = 1 - k;
                yield return null;
            }
            dim.alpha = 0; dim.blocksRaycasts = false; dim.interactable = false; card.anchoredPosition = from; card.localScale = Vector3.one; card.localEulerAngles = Vector3.zero;
            Sfx.Play("pickup", 0.8f, 1.3f);
            RefreshCounter(true);
            UIState.Pop(); Computers.ClosedFrame = Time.frameCount; if (Game.Player) Game.Player.Frozen = wasFrozen; // in the rover or a film: stay as before
            open = false;
            if (right) { AstroPass.Award("card_" + def.Id, "NASA card: " + def.Title, 1); Upgrades.Apply(true); }
            FactCards.Changed?.Invoke();
        }

        IEnumerator Auto(Puzzle q) { yield return new WaitForSecondsRealtime(1.2f); chosen = q.Correct; }
        IEnumerator AutoNext() { yield return new WaitForSecondsRealtime(1.5f); next = true; }

        static void FitPhoto(RawImage img, Texture tex, float w, float h)
        {   // fill the frame, cut the edges (like "cover")
            float a = (float)tex.width / tex.height, fa = w / h;
            img.uvRect = a > fa ? new Rect((1 - fa / a) / 2, 0, fa / a, 1) : new Rect(0, (1 - a / fa) / 2, 1, a / fa);
        }
        static float BackOut(float t) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }

        IEnumerator Shine()
        {
            var rt = shine.rectTransform;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.7f) { rt.anchoredPosition = new Vector2(Mathf.Lerp(-900, 900, Tween.EaseInOut(t)), 0); yield return null; }
            rt.anchoredPosition = new Vector2(-900, 0);
        }
        IEnumerator GlowPulse()
        {
            var baseCol = cardGlow.color; float t = 0;
            while (open) { t += Time.unscaledDeltaTime; var c = cardGlow.color; c.a = baseCol.a * (0.75f + Mathf.Sin(t * 3f) * 0.25f); cardGlow.color = c; cardGlow.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(t * 1.5f) * 0.03f); yield return null; }
        }
        IEnumerator Stamp(string text, Color c)
        {
            stamp.gameObject.SetActive(true); stamp.color = new Color(c.r, c.g, c.b, 0.95f); stampTxt.text = text;
            var rt = stamp.rectTransform;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.35f) { float k = Mathf.Clamp01(t); rt.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, Tween.EaseOut(k)); stamp.color = new Color(c.r, c.g, c.b, 0.95f * k); yield return null; }
            rt.localScale = Vector3.one; Sfx.Play("thud", 0.5f, 1.4f);
        }
        IEnumerator Shake(RectTransform rt)
        {
            var p0 = rt.anchoredPosition;
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime) { rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 60) * 18 * (1 - t / 0.45f), 0); yield return null; }
            rt.anchoredPosition = p0;
        }
        IEnumerator Confetti()
        {
            var bits = new List<(RectTransform rt, Vector2 v, float spin)>();
            Color[] cols = { Gold, HC.Cyan, new Color(1f, 0.5f, 0.35f), HC.Green, Color.white };
            for (int i = 0; i < 46; i++)
            {
                var im = UIX.Img(dim.transform, "Bit", cols[i % cols.Length], i % 2 == 0 ? UISprites.Round : UISprites.Diamond);
                im.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-60f, 60f), 120), new Vector2(Random.Range(10f, 18f), Random.Range(14f, 26f)));
                bits.Add((im.rectTransform, new Vector2(Random.Range(-900f, 900f), Random.Range(500f, 1300f)), Random.Range(-720f, 720f)));
            }
            for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < bits.Count; i++)
                {
                    var b = bits[i]; b.v += new Vector2(0, -1900f) * dt; b.rt.anchoredPosition += b.v * dt; b.rt.Rotate(0, 0, b.spin * dt); bits[i] = b;
                }
                yield return null;
            }
            foreach (var b in bits) if (b.rt) Destroy(b.rt.gameObject);
        }
        static IEnumerator Bump(RectTransform rt, float s)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.4f) { rt.localScale = Vector3.one * Mathf.Lerp(s, 1f, Tween.EaseOut(t)); yield return null; }
            rt.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ the album
        public void ShowAlbum(bool on)
        {
            if (on == albumOpen) return;
            albumOpen = on;
            if (on) { HideBanner(); UIState.Push(); albumWasFrozen = Game.Player && Game.Player.Frozen; if (Game.Player) Game.Player.Frozen = true; Sfx.Play("whoosh", 0.5f, 1.2f); RefreshAlbum(); StartCoroutine(AlbumIn()); }
            else { album.alpha = 0; album.blocksRaycasts = false; album.interactable = false; UIState.Pop(); Computers.ClosedFrame = Time.frameCount; if (Game.Player) Game.Player.Frozen = albumWasFrozen; Sfx.Play("click", 0.5f, 0.9f); }
        }
        void RefreshAlbum()
        {
            int gold = FactCards.GoldCount;
            albumCount.text = $"{gold} / {FactCards.Count} GOLD";
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i]; var def = FactCards.All[i];
                bool isGold = FactCards.Gold[i], silver = FactCards.Silver[i];
                var tex = (isGold || silver) ? R.Tex(def.Photo.Replace("Tex/", "")) : null;
                s.pic.texture = tex; s.pic.color = tex ? (isGold ? Color.white : new Color(0.5f, 0.53f, 0.58f)) : new Color(1, 1, 1, 0);
                if (tex) FitPhoto(s.pic, tex, 284, 160);
                s.q.gameObject.SetActive(!isGold && !silver);
                s.border.color = isGold ? Gold : silver ? Silver : new Color(1, 1, 1, 0.14f);
                s.bg.color = isGold ? new Color(0.13f, 0.1f, 0.04f, 1f) : new Color(0.06f, 0.08f, 0.12f, 1f);
                s.title.text = isGold || silver ? def.Title : "? ? ?";
                s.title.color = isGold ? Gold : silver ? Silver : new Color(1, 1, 1, 0.45f);
                s.sub.text = isGold ? "" : silver ? "Click me to try again!" : "Look " + def.Where;
                s.ribbon.gameObject.SetActive(isGold || silver);
                s.ribbon.color = isGold ? Gold : Silver; s.ribbonTxt.text = isGold ? "GOLD" : "TRY AGAIN";
            }
            for (int i = 0; i < ladder.Count; i++)
            {
                var u = Upgrades.List[i]; bool has = gold >= u.need;
                ladder[i].icon.color = has ? Ink : new Color(1, 1, 1, 0.35f);
                ladder[i].node.color = has ? Gold : new Color(0.1f, 0.12f, 0.16f, 1f);
                ladder[i].ring.color = has ? Color.white : new Color(1, 1, 1, 0.25f);
                ladder[i].txt.text = has ? $"<color=#FFCC55>{u.name}</color>\n<size=85%>{u.info}</size>" : $"{u.name}\n<size=85%><color=#9FB6D6>{u.need} gold cards</color></size>";
            }
        }
        /// <summary>How far along the road (0..1) you are: the stops are evenly spaced, so fill between the stop before and after.</summary>
        static float RoadPos(int gold)
        {
            int n = Upgrades.List.Length; int prevNeed = 0;
            for (int i = 0; i < n; i++)
            {
                int need = Upgrades.List[i].need;
                if (gold < need) return (i + (gold - prevNeed) / (float)(need - prevNeed)) / n;
                prevNeed = need;
            }
            return 1f;
        }
        IEnumerator AlbumIn()
        {
            album.blocksRaycasts = true; album.interactable = true;
            for (int i = 0; i < slots.Count; i++) slots[i].rt.localScale = Vector3.zero;
            foreach (var l in ladder) l.node.rectTransform.localScale = Vector3.zero;
            roadFill.rectTransform.sizeDelta = new Vector2(0, 0);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.35f)
            {
                float k = Tween.EaseOut(t); album.alpha = k; albumPanel.anchoredPosition = new Vector2(0, Mathf.Lerp(-260, 0, k)); yield return null;
            }
            album.alpha = 1; albumPanel.anchoredPosition = Vector2.zero;
            for (int i = 0; i < slots.Count; i++) { StartCoroutine(Pop(slots[i].rt)); Sfx.Play("click", 0.25f, 1.2f + i * 0.08f); yield return new WaitForSecondsRealtime(0.06f); }
            // the road fills up to your gold cards, and every stop you passed pops up
            float target = RoadW * RoadPos(FactCards.GoldCount);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f) { roadFill.rectTransform.sizeDelta = new Vector2(target * Tween.EaseInOut(t), 0); yield return null; }
            roadFill.rectTransform.sizeDelta = new Vector2(target, 0);
            for (int i = 0; i < ladder.Count; i++) { StartCoroutine(Pop(ladder[i].node.rectTransform)); yield return new WaitForSecondsRealtime(0.05f); }
        }
        static IEnumerator Pop(RectTransform rt)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.3f) { rt.localScale = Vector3.one * BackOut(Mathf.Clamp01(t)); yield return null; }
            rt.localScale = Vector3.one;
        }
        void SlotClicked(int i)
        {   // a SILVER card: try its question again
            if (!FactCards.Silver[i] || FactCards.Gold[i]) return;
            ShowAlbum(false); Open(i);
        }

        // ------------------------------------------------------------------ the upgrade banner
        Coroutine bannerCo;
        void HideBanner()
        {
            if (bannerCo != null) { StopCoroutine(bannerCo); bannerCo = null; }
            banner.alpha = 0; bannerRt.gameObject.SetActive(false);
        }
        public static void Unlocked(string name, string info, string icon, string nova) { if (I) I.unlocks.Enqueue((name, info, icon, nova)); }
        IEnumerator Banner((string name, string info, string icon, string nova) u)
        {
            bannerRt.gameObject.SetActive(true); bTitle.text = u.name; bInfo.text = u.info; bIcon.sprite = Icons.Get(u.icon);
            Sfx.Play("success", 0.9f); Sfx.Play("powerup", 0.7f, 1.2f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.45f) { float k = BackOut(Mathf.Clamp01(t)); banner.alpha = Mathf.Clamp01(t * 2); bannerRt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, k); yield return null; }
            banner.alpha = 1; bannerRt.localScale = Vector3.one;
            if (Game.Hud) Game.Hud.Say(u.nova, 5);
            for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { bIcon.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 4) * 8); yield return null; }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.4f) { banner.alpha = 1 - t; yield return null; }
            banner.alpha = 0; bannerRt.gameObject.SetActive(false);
        }

        static Sprite cardSprite;
        static Sprite CardSprite()
        {   // a small card icon (rounded rectangle with a star)
            if (cardSprite) return cardSprite;
            int w = 52, h = 68; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x - w / 2f + 0.5f) - (w / 2f - 8)), dy = Mathf.Max(0, Mathf.Abs(y - h / 2f + 0.5f) - (h / 2f - 8));
                    bool inCard = dx * dx + dy * dy <= 49;
                    bool edge = inCard && (x < 4 || x > w - 5 || y < 4 || y > h - 5 || dx * dx + dy * dy > 16);
                    float sx = (x - w / 2f) / 12f, sy = (y - h / 2f - 4) / 12f; float ang = Mathf.Atan2(sy, sx), r = Mathf.Sqrt(sx * sx + sy * sy);
                    bool star = r < 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(ang * 2.5f));
                    byte a = (byte)(edge || star ? 255 : inCard ? 70 : 0);
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px); tex.Apply();
            return cardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * 0.5f);
        }
    }
}
