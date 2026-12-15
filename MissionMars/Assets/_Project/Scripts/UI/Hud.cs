using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>Visual language for the in-game helmet HUD: dark glass, thin lines, cyan data, amber warnings.</summary>
    public static class HC
    {
        public static readonly Color Cyan = new Color(0.45f, 0.9f, 1f);
        public static readonly Color Amber = new Color(1f, 0.68f, 0.25f);
        public static readonly Color Red = new Color(1f, 0.3f, 0.28f);
        public static readonly Color Green = new Color(0.4f, 1f, 0.6f);
        public static readonly Color Glass = new Color32(6, 16, 28, 232); // (design sheet) navy glass
        public static readonly Color Line = new Color(0.31f, 0.85f, 1f, 0.38f);
        public static readonly Color Text = new Color(0.92f, 0.96f, 1f);
        public static readonly Color Dim = new Color(0.62f, 0.72f, 0.8f);
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }

    public class Waypoint { public string Label; public System.Func<Vector3> Pos; public Color Color; public RectTransform Rt; public TextMeshProUGUI Txt; public Image Icon; public bool On = true; }

    public class Hud : MonoBehaviour
    {
        public Canvas Canvas; public RectTransform Root;
        public RectTransform OnFootLayer { get; private set; }
        public RoverDash DriveHud { get; private set; }
        CanvasGroup group, vitG, hotG;
        // vitals
        class Bar { public TextMeshProUGUI Label; public RectTransform Fill; public Image FillImg; public TextMeshProUGUI Val; public Image Icon; public float Shown = 1; public Color Col; public CanvasGroup G; }
        Bar o2, water, health, rad, energy; RectTransform vitRt; TextMeshProUGUI lookHint;
        RectTransform compRt, botRt; Image compBack, promptChip; // the compass strip (kept clear of the side panels) and NOVA's message box
        // objective
        TextMeshProUGUI objTitle, objBody; CanvasGroup objGroup; RectTransform objRt;
        // top-left
        TextMeshProUGUI clockTxt, sunTxt;
        // compass
        RectTransform compassStrip; readonly List<(RectTransform rt, float deg)> compassTicks = new List<(RectTransform, float)>();
        // centre
        Image crosshair; TextMeshProUGUI prompt; CanvasGroup promptGroup; Image holdRing; TextMeshProUGUI keyCap;
        // robot
        CanvasGroup botGroup; TextMeshProUGUI botText; Coroutine botCo; Image botPortraitRing;
        // warnings
        CanvasGroup warnGroup; TextMeshProUGUI warnText; Image warnBg; float warnUntil;
        // overlays
        Image burn, glare, lowO2, damage;
        // hotbar
        RectTransform hotbar; readonly List<(Image bg, Image icon, TextMeshProUGUI key, Image sel)> slots = new List<(Image, Image, TextMeshProUGUI, Image)>();
        readonly List<TextMeshProUGUI> slotCount = new List<TextMeshProUGUI>();
        TextMeshProUGUI itemName; CanvasGroup itemNameGroup;
        // look-at labels
        CanvasGroup lookGroup; TextMeshProUGUI lookTitle, lookSub;
        // toast
        CanvasGroup toastGroup; TextMeshProUGUI toastTitle, toastSub; Image toastIcon;
        public readonly List<Waypoint> Waypoints = new List<Waypoint>();
        RectTransform wpLayer;
        public Interactor Interactor;
        public string ObjectiveId;
        public string ForcedPrompt; // shown when no object is aimed at (e.g. "near a rocket part")

        public static Hud Create()
        {
            var g = new GameObject("HUD");
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 10;
            var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            g.AddComponent<GraphicRaycaster>();
            g.AddComponent<LabelDeclutter>(); // world signs never pile on top of each other
            var h = g.AddComponent<Hud>(); h.Canvas = cv; h.Root = (RectTransform)g.transform; h.Build(); Game.Hud = h; Guide.Create(h); return h;
        }

        public static Image Glass(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, Color? c = null)
        {
            var i = UIX.Img(p, n, c ?? HC.Glass, UISprites.Round); i.rectTransform.At(anchor, pos, size); i.pixelsPerUnitMultiplier = 1.3f;
            var o = UIX.Img(i.transform, "Line", HC.Line, UISprites.RoundOutline); o.rectTransform.Fill(); o.pixelsPerUnitMultiplier = 1.3f;
            return i;
        }
        /// <summary>(design sheet) a big HUD panel: the thin line becomes the glowing cyan-to-orange edge.</summary>
        internal static void Framed(Image glass)
        {
            var l = glass.transform.Find("Line"); if (l) l.gameObject.SetActive(false);
            SK.Edge(glass.transform).pixelsPerUnitMultiplier = 1.3f;
        }

        void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;
            // ---- overlays (bottom-most) ----
            burn = UIX.Img(Root, "Burn", new Color(1f, 0.35f, 0.08f, 0), UISprites.Vignette); burn.rectTransform.Fill(-60);
            glare = UIX.Img(Root, "Glare", new Color(1f, 0.95f, 0.85f, 0), UISprites.Glow); glare.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2600, 2600));
            lowO2 = UIX.Img(Root, "LowO2", new Color(0.02f, 0.03f, 0.08f, 0), UISprites.Vignette); lowO2.rectTransform.Fill(-60);
            damage = UIX.Img(Root, "Damage", new Color(0.8f, 0.05f, 0.05f, 0), UISprites.Vignette); damage.rectTransform.Fill(-60);
            // (no helmet-visor frame: at night it looked like frost on the screen)
            OnFootLayer = UIX.Go("OnFootHUD", Root).RT(); OnFootLayer.Fill();
            wpLayer = UIX.Go("Waypoints", Root).RT(); wpLayer.Fill();

            // ---- top-left: mission clock + live sun ----
            var tl = Glass(OnFootLayer, "Clock", new Vector2(0, 1), new Vector2(40, -36), new Vector2(430, 92));
            tl.rectTransform.pivot = new Vector2(0, 1); tl.rectTransform.anchoredPosition = new Vector2(40, -36);
            Framed(tl);
            clockTxt = UIX.Text(tl.transform, "", 22, HC.Text, R.Bold); clockTxt.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(20, -12), new Vector2(-30, -20)); clockTxt.characterSpacing = 3;
            sunTxt = UIX.Text(tl.transform, "", 17, HC.Dim, R.Mono); sunTxt.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(20, -50), new Vector2(-30, -20));

            // ---- top-centre compass ----
            compBack = Glass(OnFootLayer, "CompassBack", new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(760, 48)); compBack.pixelsPerUnitMultiplier = 22f / 24f; compBack.transform.GetChild(0).GetComponent<Image>().pixelsPerUnitMultiplier = 22f / 24f;
            var comp = UIX.Img(OnFootLayer, "Compass", new Color(0, 0, 0, 0)); comp.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(760, 44)); compRt = comp.rectTransform;
            var mask = comp.gameObject.AddComponent<RectMask2D>(); mask.softness = new Vector2Int(120, 0);
            var line = UIX.Img(comp.transform, "Base", HC.Line); line.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(0, 1));
            compassStrip = UIX.Go("Strip", comp.transform).RT(); compassStrip.Fill();
            for (int d = 0; d < 360; d += 15)
            {
                bool major = d % 90 == 0, mid = d % 45 == 0;
                if (major || mid)
                {
                    string l = d == 0 ? "N" : d == 90 ? "E" : d == 180 ? "S" : d == 270 ? "W" : d == 45 ? "NE" : d == 135 ? "SE" : d == 225 ? "SW" : "NW";
                    var t = UIX.Text(compassStrip, l, major ? 22 : 15, d == 0 ? SK.Orange : major ? HC.Text : HC.Dim, R.Bold, TextAlignmentOptions.Center);
                    t.rectTransform.At(new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(60, 26)); compassTicks.Add((t.rectTransform, d));
                }
                else
                {
                    var tk = UIX.Img(compassStrip, "Tick", HC.Line * 2); tk.rectTransform.At(new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(2, 10)); compassTicks.Add((tk.rectTransform, d));
                }
            }
            var caret = UIX.Img(comp.transform, "Caret", HC.Cyan, UISprites.Diamond); caret.rectTransform.At(new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(10, 10));

            // ---- top-right objective ----
            objRt = Glass(OnFootLayer, "Objective", new Vector2(1, 1), new Vector2(-40, -36), new Vector2(560, 160)).rectTransform; objRt.pivot = new Vector2(1, 1); objRt.anchoredPosition = new Vector2(-40, -36);
            objGroup = objRt.gameObject.AddComponent<CanvasGroup>(); Framed(objRt.GetComponent<Image>());
            var oh = UIX.Text(objRt, "YOUR MISSION", 18, SK.Orange, R.Bold); oh.characterSpacing = 8; oh.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(-40, 26));
            
            objTitle = UIX.Text(objRt, "", 32, HC.Text, R.Bold); objTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -42), new Vector2(-40, 40));
            objBody = UIX.Text(objRt, "", 23, HC.Text, R.Body); objBody.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -84), new Vector2(-40, 70));
            objGroup.alpha = 0;

            // ---- bottom-left vitals ----
            var vit = Glass(Root, "Vitals", new Vector2(0, 0), new Vector2(40, 40), new Vector2(470, 200)); vit.rectTransform.pivot = Vector2.zero; vit.rectTransform.anchoredPosition = new Vector2(40, 40); vitRt = vit.rectTransform; // NOT in the on-foot layer: air, water and energy stay on screen in the rover too
            vitG = vit.gameObject.AddComponent<CanvasGroup>(); Framed(vit); // fades away while NOVA's big box is open (it would sit on top of it)
            var vh = UIX.Text(vit.transform, "MY SPACESUIT", 17, SK.Cyan, R.Bold); vh.characterSpacing = 8; vh.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(20, -12), new Vector2(-30, 20));
            // one main colour: AIR, WATER and ENERGY are always there; RADIATION and HEALTH appear only when they matter
            // (design sheet) each bar its own colour: air cyan, water blue, energy orange, radiation purple, health green
            o2 = MakeBar(vit.transform, 0, "AIR", "air", SK.Cyan);
            water = MakeBar(vit.transform, 1, "WATER", "water", new Color32(90, 160, 255, 255));
            energy = MakeBar(vit.transform, 2, "ENERGY", "food", SK.Orange);
            rad = MakeBar(vit.transform, 3, "RADIATION", "flare", new Color32(190, 120, 255, 255));
            health = MakeBar(vit.transform, 4, "HEALTH", "health", SK.Green);
            rad.G.alpha = 0; health.G.alpha = 0;

            DriveHud = RoverDash.Create(Root);

            // ---- bottom-centre hotbar ----
            hotbar = UIX.Go("Hotbar", OnFootLayer).RT(); hotbar.At(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(Survival.Slots * 84, 76));
            hotG = hotbar.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < Survival.Slots; i++)
            {
                var s = Glass(hotbar, "Slot" + i, new Vector2(0, 0.5f), new Vector2(i * 84 + 4, 0), new Vector2(76, 76)); s.rectTransform.pivot = new Vector2(0, 0.5f); s.rectTransform.anchoredPosition = new Vector2(i * 84 + 4, 0);
                var sel = UIX.Img(s.transform, "Sel", SK.Orange, UISprites.Edge3); sel.pixelsPerUnitMultiplier = 1.3f; sel.rectTransform.Fill(-2); sel.enabled = false;
                var ic = UIX.Img(s.transform, "Icon", Color.white); ic.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(44, 44)); ic.preserveAspect = true; ic.enabled = false;
                var k = UIX.Text(s.transform, (i + 1).ToString(), 15, SK.Muted, R.Bold); k.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -4), new Vector2(20, 18));
                var cnt = UIX.Text(s.transform, "", 22, Color.white, R.Bold, TextAlignmentOptions.BottomRight); cnt.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 2), new Vector2(-8, 26));
                cnt.outlineWidth = 0.25f; cnt.outlineColor = new Color32(0, 0, 0, 220);
                slots.Add((s, ic, k, sel)); slotCount.Add(cnt);
            }
            itemNameGroup = UIX.Go("ItemName", OnFootLayer).AddComponent<CanvasGroup>(); ((RectTransform)itemNameGroup.transform).At(new Vector2(0.5f, 0), new Vector2(0, 142), new Vector2(600, 30));
            itemName = UIX.Text(itemNameGroup.transform, "", 20, HC.Text, R.Bold, TextAlignmentOptions.Center); itemName.rectTransform.Fill(); itemName.characterSpacing = 4; itemNameGroup.alpha = 0;

            // ---- centre crosshair + prompt ----
            crosshair = UIX.Img(OnFootLayer, "Cross", new Color(1, 1, 1, 0.75f), UISprites.Circle); crosshair.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));
            holdRing = UIX.Img(OnFootLayer, "Hold", HC.Cyan, UISprites.Ring); holdRing.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
            holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = 2; holdRing.fillAmount = 0;
            promptGroup = UIX.Go("Prompt", OnFootLayer).AddComponent<CanvasGroup>(); var prt = (RectTransform)promptGroup.transform; prt.At(new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(700, 46));
            promptChip = Glass(prt, "Chip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 62)); promptChip.rectTransform.pivot = new Vector2(0, 0.5f); promptChip.rectTransform.anchoredPosition = new Vector2(-37, 0); Framed(promptChip);
            var kc = Glass(prt, "Key", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(42, 42), SK.KeyFill); kc.transform.GetChild(0).GetComponent<Image>().color = SK.Cyan;
            keyCap = UIX.Text(kc.transform, "E", 22, Color.white, R.Bold, TextAlignmentOptions.Center); keyCap.rectTransform.Fill();
            prompt = UIX.Text(prt, "", 28, HC.Text, R.Bold, TextAlignmentOptions.Left); prompt.characterSpacing = 2;
            prompt.rectTransform.Set(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(600, 44));
            promptGroup.alpha = 0;
            lookHint = UIX.Text(Root, "CLICK THE GAME TO LOOK AROUND", 22, HC.Text, R.Bold, TextAlignmentOptions.Center); lookHint.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(800, 34)); lookHint.characterSpacing = 4; lookHint.gameObject.SetActive(false);

            // ---- look-at label (planets) ----
            lookGroup = UIX.Go("Look", OnFootLayer).AddComponent<CanvasGroup>(); var lrt = (RectTransform)lookGroup.transform; lrt.At(new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(800, 80));
            lookTitle = UIX.Text(lrt, "", 30, HC.Text, R.Title, TextAlignmentOptions.Center); lookTitle.characterSpacing = 10; lookTitle.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 40));
            lookSub = UIX.Text(lrt, "", 19, HC.Dim, R.Body, TextAlignmentOptions.Center); lookSub.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(0, 30));
            lookGroup.alpha = 0;

            // ---- robot dialogue ----
            botGroup = UIX.Go("Bot", Root).AddComponent<CanvasGroup>(); var brt = (RectTransform)botGroup.transform; brt.At(new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(520, 70)); botRt = brt; // a small note in the MIDDLE above the bag, as big as its words: it never stops the game and needs no key
            var bbg = Glass(brt, "Bg", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 70)); bbg.rectTransform.Fill();
            var portrait = UIX.Img(brt, "Portrait", new Color(0.05f, 0.1f, 0.14f, 0.95f), UISprites.Circle); portrait.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(56, 56));
            botPortraitRing = UIX.Img(portrait.transform, "Ring", HC.Cyan, UISprites.Ring); botPortraitRing.rectTransform.Fill(-3);
            var pic = UIX.Img(portrait.transform, "Icon", HC.Cyan, Icons.Get("robot")); pic.rectTransform.Fill(14);
            var bn = UIX.Text(brt, "NOVA", 15, HC.Cyan, R.Bold); bn.characterSpacing = 6; bn.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(80, -6), new Vector2(-96, 18));
            botText = UIX.Text(brt, "", 29, HC.Text, R.Body); botText.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(80, -26), new Vector2(-98, -32)); // big enough to read at once: NOVA says important things
            botText.enableAutoSizing = false; botText.enableWordWrapping = true; // long lines shrink to fit the box, never spill out (it fades away by itself: no "press a key")
            botGroup.alpha = 0;

            // ---- warning banner ----
            warnGroup = UIX.Go("Warn", Root).AddComponent<CanvasGroup>(); var wrt = (RectTransform)warnGroup.transform; wrt.At(new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(820, 56));
            warnBg = UIX.Img(wrt, "Bg", new Color(0.35f, 0.04f, 0.02f, 0.75f), UISprites.Round); warnBg.rectTransform.Fill();
            var wi = UIX.Img(wrt, "Icon", HC.Amber, Icons.Get("warn")); wi.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(32, 32));
            warnText = UIX.Text(wrt, "", 28, HC.Text, R.Bold, TextAlignmentOptions.Center); warnText.rectTransform.Fill(); warnText.characterSpacing = 5;
            warnGroup.alpha = 0;

            // ---- toast (item picked up etc.) ----
            toastGroup = UIX.Go("Toast", Root).AddComponent<CanvasGroup>(); var trt = (RectTransform)toastGroup.transform; trt.At(new Vector2(1, 0.5f), new Vector2(-40, 60), new Vector2(500, 100)); trt.pivot = new Vector2(1, 0.5f); trt.anchoredPosition = new Vector2(-40, 60);
            var tbg = Glass(trt, "Bg", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); tbg.rectTransform.Fill(); Framed(tbg);
            toastIcon = UIX.Img(trt, "Icon", HC.Cyan); toastIcon.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(46, 46)); toastIcon.preserveAspect = true;
            toastTitle = UIX.Text(trt, "", 25, HC.Text, R.Bold); toastTitle.rectTransform.Set(new Vector2(0, 1), Vector2.one, new Vector2(0, 1), new Vector2(80, -12), new Vector2(-96, 30));
            toastTitle.enableWordWrapping = false; toastTitle.enableAutoSizing = true; toastTitle.fontSizeMin = 15; toastTitle.fontSizeMax = 25; // (Dec 15) a long title shrinks to ONE line (it ran over the line under it)
            toastSub = UIX.Text(trt, "", 20, HC.Dim, R.Body); toastSub.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(80, -44), new Vector2(-96, -20));
            toastGroup.alpha = 0;
        }

        Bar MakeBar(Transform p, int row, string label, string icon, Color c)
        {
            var b = new Bar { Col = c };
            var r = UIX.Go(label, p).RT(); r.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(20, -46 - row * 48), new Vector2(-40, 40));
            b.G = r.gameObject.AddComponent<CanvasGroup>();
            b.Icon = UIX.Img(r, "Icon", c, Icons.Get(icon)); b.Icon.rectTransform.Set(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30));
            var l = UIX.Text(r, label, 20, HC.Text, R.Bold); b.Label=l; l.characterSpacing = 4; l.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, 0), new Vector2(190, 22));
            b.Val = UIX.Text(r, "", 21, HC.Text, R.Mono, TextAlignmentOptions.Right); b.Val.rectTransform.Set(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(230, 22));
            // (design sheet) a smooth round bar on a dark round track
            var track = UIX.Img(r, "Track", new Color(1, 1, 1, 0.1f), UISprites.Round); track.pixelsPerUnitMultiplier = 22f / 5f; track.rectTransform.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(40, 1), new Vector2(-40, 10));
            b.FillImg = UIX.Img(track.transform, "Fill", c, UISprites.Round); b.FillImg.pixelsPerUnitMultiplier = 22f / 5f; b.Fill = b.FillImg.rectTransform; b.Fill.Set(Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            return b;
        }

        // ------------------------------------------------------------------ API
        public void Show(bool on, float d = 0.8f) { Tween.Fade(group, on ? 1 : 0, d); }
        public bool Visible => group.alpha > 0.5f;

        public string LastTitle, LastBody;
        public void Objective(string title, string body, string id = null)
        {
            ObjectiveId = id; LastTitle = title; LastBody = body;
            if (Guide.I) { Guide.I.Note(title, System.Text.RegularExpressions.Regex.Replace(body ?? "", "<.*?>", "")); return; } // the kid checklist shows it
            StartCoroutine(ObjCo(title, body));
        }
        IEnumerator ObjCo(string title, string body)
        {
            if (objGroup.alpha > 0) { Tween.Fade(objGroup, 0, 0.25f); yield return new WaitForSecondsRealtime(0.3f); }
            objTitle.text = Loc.T(title); objBody.text = Loc.T(body);
            objTitle.ForceMeshUpdate(); objBody.ForceMeshUpdate();
            float h = 100 + objBody.preferredHeight; objRt.sizeDelta = new Vector2(560, Mathf.Max(140, h));
            objBody.rectTransform.sizeDelta = new Vector2(objBody.rectTransform.sizeDelta.x, objBody.preferredHeight + 6);
            Sfx.Play("notify", 0.5f);
            Tween.Fade(objGroup, 1, 0.4f);
            objRt.anchoredPosition = new Vector2(20, -36);
            Tween.Run(0.5f, t => objRt.anchoredPosition = new Vector2(Mathf.Lerp(20, -40, Tween.EaseOut(t)), -36));
        }
        public void ClearObjective() { Tween.Fade(objGroup, 0, 0.3f); if (Guide.I) Guide.I.Hide(); }

        int sayId;
        public Coroutine Say(string text, float hold = 0)
        {
            sayId++;
            if (botCo != null) StopCoroutine(botCo);
            botCo = StartCoroutine(SayCo(text, hold <= 0 ? 2.2f + text.Length * 0.045f : hold)); // text only: NOVA has no spoken voice
            return botCo;
        }
        /// <summary>Say a line and wait until it is finished. If another line interrupts it, stop waiting (never hang the story).</summary>
        public IEnumerator SayWait(string text, float hold = 0) { Say(text, hold); int my = sayId; while (botCo != null && my == sayId) yield return null; }
        IEnumerator SayCo(string text, float hold)
        {
            Tween.Fade(botGroup, 1, 0.25f);
            Sfx.Play("beep", 0.35f, 1.4f);
            if (Game.Bot) Game.Bot.Talk(hold + 0.6f); // NOVA flies up to you and talks for the whole message, then goes back
            text = Loc.T(text); // translate first: the typing effect counts the letters
            {   // the box is as big as the words: short words, a small box (one line up to ~760 px, then a second line)
                const float pad = 80 + 18, maxW = 980, minW = 280;
                var one = botText.GetPreferredValues(text, 9999, 0);
                float boxW = Mathf.Clamp(one.x + pad, minW, maxW);
                var two = botText.GetPreferredValues(text, boxW - pad, 0);
                botRt.sizeDelta = new Vector2(boxW, Mathf.Max(74, two.y + 40));
            }
            botText.text = text; botText.maxVisibleCharacters = 0;
            int n = text.Length; float t = 0;
            while (botText.maxVisibleCharacters < n)
            {
                t += Time.unscaledDeltaTime * 55; botText.maxVisibleCharacters = Mathf.Min(n, (int)t);
                if (Input.GetKeyDown(KeyCode.Return)) botText.maxVisibleCharacters = n;
                yield return null;
            }
            float w = 0; while (w < hold) { w += Time.unscaledDeltaTime; if (Input.GetKeyDown(KeyCode.Return) && w > 0.3f) break; yield return null; }
            Tween.Fade(botGroup, 0, 0.35f);
            yield return new WaitForSecondsRealtime(0.3f);
            botCo = null;
        }
        public bool Talking => botCo != null;
        /// <summary>Hide NOVA's small message box at once (the big NOVA explainer takes over).</summary>
        public void StopTalk() { sayId++; if (botCo != null) StopCoroutine(botCo); botCo = null; botGroup.alpha = 0; }

        public void Warn(string s, float dur = 3.5f, bool red = true)
        {
            warnText.text = s; warnUntil = Time.unscaledTime + dur;
            warnBg.color = red ? new Color(0.4f, 0.04f, 0.02f, 0.78f) : new Color(0.3f, 0.18f, 0.02f, 0.78f);
            Sfx.Play("alarm", 0.45f);
        }

        public void Toast(string title, string sub, string icon, Color c) => Toast(title, sub, icon, c, 3.2f);
        public void Toast(string title, string sub, string icon, Color c, float hold)
        {
            if (Game.Bot && (c == HC.Green || title.EndsWith("!"))) Game.Bot.Celebrate(); // good news: NOVA does a happy loop
            StartCoroutine(ToastCo(title, sub, icon, c, hold));
        }
        IEnumerator ToastCo(string title, string sub, string icon, Color c, float hold)
        {
            toastTitle.text = title; toastSub.text = sub; toastIcon.sprite = Icons.Get(icon); toastIcon.color = c == HC.Red ? HC.Red : HC.Cyan; // one colour; red only for danger
            Sfx.Play("pickup", 0.7f);
            var rt = (RectTransform)toastGroup.transform;
            Tween.Fade(toastGroup, 1, 0.3f);
            Tween.Run(0.4f, t => rt.anchoredPosition = new Vector2(Mathf.Lerp(40, -40, Tween.EaseOut(t)), 60));
            yield return new WaitForSecondsRealtime(hold);
            Tween.Fade(toastGroup, 0, 0.5f);
        }

        public void Damage(float a) { damage.color = new Color(0.8f, 0.05f, 0.05f, Mathf.Max(damage.color.a, a)); }

        /// <summary>A marker on the screen. icon: a picture instead of the diamond (e.g. "nozzle" for the rocket engine).</summary>
        public Waypoint AddWaypoint(string label, System.Func<Vector3> pos, Color c, string icon = null)
        {
            var w = new Waypoint { Label = label, Pos = pos, Color = c };
            var rt = UIX.Go("WP_" + label, wpLayer).RT(); rt.At(new Vector2(0, 0), Vector2.zero, new Vector2(200, 60)); rt.pivot = new Vector2(0.5f, 0.5f);
            if (icon != null) { w.Icon = UIX.Img(rt, "Icon", c, Icons.Get(icon)); w.Icon.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(34, 34)); }
            else { w.Icon = UIX.Img(rt, "Diamond", c, UISprites.Diamond); w.Icon.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(18, 18)); }
            w.Txt = UIX.Text(rt, "", 16, c, R.Bold, TextAlignmentOptions.Center); w.Txt.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(240, 22)); w.Txt.characterSpacing = 3;
            w.Rt = rt; Waypoints.Add(w); return w;
        }
        public void RemoveWaypoint(Waypoint w) { if (w == null) return; Waypoints.Remove(w); if (w.Rt) Destroy(w.Rt.gameObject); }
        public void ClearWaypoints() { foreach (var w in Waypoints) if (w.Rt) Destroy(w.Rt.gameObject); Waypoints.Clear(); }

        public void RefreshHotbar(bool flash, int flashSlot = -1)
        {
            var s = Game.Suit; if (!s) return;
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                bool has = i < s.Items.Count;
                sl.icon.enabled = has;
                if (has) { sl.icon.sprite = Icons.ForItem(s.Items[i], out bool photo); sl.icon.color = photo ? Color.white : s.Items[i].Color; sl.icon.rectTransform.sizeDelta = Vector2.one * (photo ? 62 : 44); }
                sl.sel.enabled = has && i == s.Selected;
                slotCount[i].text = has && s.Items[i].Count > 1 ? "x" + s.Items[i].Count : "";
            }
            if (s.Items.Count > 0)
            {
                var it = s.Items[Mathf.Clamp(s.Selected, 0, s.Items.Count - 1)];
                itemName.text = it.Name.ToUpper() + (it.Count > 1 ? $"  x{it.Count}" : "") + (it.Heavy ? "  <size=15><color=#FFAE40>HEAVY · SLOWER</color></size>" : "");
                itemNameGroup.alpha = 1; nameT = 2.5f;
                if (flash) { var rt = slots[flashSlot >= 0 ? flashSlot : s.Items.Count - 1].bg.rectTransform; Tween.Run(0.4f, t => rt.localScale = Vector3.one * (1 + 0.25f * (1 - Tween.EaseOut(t)))); }
            }
        }
        float nameT;

        // ------------------------------------------------------------------
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // in the rover the screen stays the SAME as on foot (mission panel, arrows, markers, bag); only the battery meter is added
            bool onFoot = !MarsWorld.TheRover || !MarsWorld.TheRover.Driving;
            if (!OnFootLayer.gameObject.activeSelf) OnFootLayer.gameObject.SetActive(true);
            Layout(dt);
            { float under = NovaTalk.Open && !HudTour.Running ? 0f : 1f; vitG.alpha = Mathf.MoveTowards(vitG.alpha, under, dt * 5f); hotG.alpha = Mathf.MoveTowards(hotG.alpha, under, dt * 5f); } // NOVA talks: her box has the bottom of the screen to itself
            var s = Game.Suit; var p = Game.Player; var cam = Game.Cam;
            if (s)
            {
                if(BaseExpedition.I) o2.Label.text=s.Inside && BaseExpedition.I.CabinReady ? "CABIN AIR" : "SUIT AIR";
                bool cabin=BaseExpedition.I && BaseExpedition.I.CabinReady && s.Inside;
                Set(o2, cabin ? 1 : s.O2/100f, cabin ? "READY" : $"{s.O2:0}%", !cabin && s.O2 < 25);

                Set(water, s.Water / 100f, $"{s.Water:0}%", s.Water < 25);
                Set(energy, s.Energy / 100f, $"{s.Energy:0}%", s.Energy < 20);
                Set(health, s.Health / 100f, $"{s.Health:0}%", s.Health < 30);
                // RADIATION shows in a storm outside, HEALTH when it is low: then the panel grows, else only the 3 main bars
                bool showRad = (s.Storm > 0.05f && !s.Inside && !s.Underground) || HudTour.Shows("RADIATION"), showHp = s.Health < 70 || HudTour.Shows("HEALTH"); // (NOVA's tour shows them too)
                int row = 3;
                foreach (var (b, show) in new[] { (rad, showRad), (health, showHp) })
                {
                    b.G.alpha = Mathf.MoveTowards(b.G.alpha, show ? 1 : 0, dt * 4);
                    var brt = (RectTransform)b.G.transform; brt.anchoredPosition = new Vector2(brt.anchoredPosition.x, -46 - row * 48);
                    if (show) row++;
                }
                vitRt.sizeDelta = new Vector2(470, Mathf.Lerp(vitRt.sizeDelta.y, 58 + row * 48, dt * 6));
                float rr = Mathf.Clamp01(s.DoseMSv / 600f); // NASA career limit: 600 mSv
                Set(rad, Mathf.Max(0.02f, rr), (s.Inside ? "SHIELDED  " : "") + $"{s.DoseMSv:0} / 600 mSv", s.Storm > 0.05f && !s.Inside);
                // overlays
                float burnA = s.Inside ? 0 : s.Storm * 0.55f + Mathf.Sin(Time.time * 3) * s.Storm * 0.08f;
                burn.color = new Color(1f, 0.35f, 0.08f, Mathf.Lerp(burn.color.a, burnA, dt * 3));
                glare.color = new Color(1f, 0.95f, 0.85f, Mathf.Lerp(glare.color.a, s.SunGlare * (0.35f + s.Storm * 0.5f), dt * 5));
                if (cam && Game.Sky && s.SunGlare > 0.01f)
                {
                    var sp = cam.WorldToViewportPoint(cam.transform.position + Game.Sky.SunDir * 100);
                    glare.rectTransform.anchorMin = glare.rectTransform.anchorMax = new Vector2(sp.x, sp.y);
                }
                float low = Mathf.Clamp01((25 - s.O2) / 25f);
                lowO2.color = new Color(0.02f, 0.03f, 0.08f, Mathf.Lerp(lowO2.color.a, low * 0.85f, dt * 2));
            }
            damage.color = new Color(0.8f, 0.05f, 0.05f, Mathf.MoveTowards(damage.color.a, 0, dt * 0.8f));

            // clock
            if (Game.Story) clockTxt.text = Game.Story.ClockText();
            sunTxt.text = Game.Story ? Game.Story.SunText() : "";

            // compass
            if (cam)
            {
                float yaw = cam.transform.eulerAngles.y;
                foreach (var (rt, deg) in compassTicks)
                {
                    float d = Mathf.DeltaAngle(yaw, deg);
                    rt.anchoredPosition = new Vector2(d * 4.2f, rt.anchoredPosition.y);
                    rt.gameObject.SetActive(Mathf.Abs(d) < 95);
                }
            }

            // waypoints
            foreach (var w in Waypoints)
            {
                if (!w.Rt) continue;
                bool on = w.On && cam && p && !(s && (s.Inside || s.Underground));
                w.Rt.gameObject.SetActive(on);
                if (!on) continue;
                var wp = w.Pos();
                var v = cam.WorldToScreenPoint(wp + Vector3.up * 2);
                float dist = Vector3.Distance(p.transform.position, wp);
                var scale = Root.rect.width / Screen.width;
                Vector2 sc = new Vector2(v.x, v.y);
                bool behind = v.z < 0;
                if (behind) sc = new Vector2(Screen.width - sc.x, Screen.height - sc.y);
                Vector2 cen = new Vector2(Screen.width, Screen.height) / 2;
                Vector2 off = sc - cen;
                float mx = Screen.width / 2 - 70, my = Screen.height / 2 - 120;
                bool clamped = behind || Mathf.Abs(off.x) > mx || Mathf.Abs(off.y) > my;
                if (clamped)
                {
                    if (off.sqrMagnitude < 1) off = new Vector2(0, -1);
                    float k = Mathf.Min(mx / Mathf.Max(0.01f, Mathf.Abs(off.x)), my / Mathf.Max(0.01f, Mathf.Abs(off.y)));
                    off *= k;
                }
                w.Rt.anchoredPosition = (cen + off) * scale;
                w.Txt.text = $"{w.Label}  {dist:0}m";
                float a = dist < 6 ? Mathf.InverseLerp(2, 6, dist) : 1;
                w.Icon.color = new Color(w.Color.r, w.Color.g, w.Color.b, a); w.Txt.color = new Color(w.Color.r, w.Color.g, w.Color.b, a * 0.95f);
            }

            // interaction prompt
            var cur = Interactor ? Interactor.Current : null;
            bool forced = cur == null && !string.IsNullOrEmpty(ForcedPrompt);
            bool showPrompt = (cur || forced) && !UIState.Modal && !UIState.Cinematic && onFoot;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, showPrompt ? 1 : 0, dt * 8);
            if (showPrompt)
            {   // Russian grammar: some verb + label pairs have their own translation (the label changes its ending: "в РОЗЕТКУ", not "в РОЗЕТКА")
                string v = cur ? cur.Verb : "", l = cur ? cur.Label : "";
                if (cur && Loc.Prompt(cur.Verb, cur.Label, out var pv, out var pl)) { v = pv; l = pl; } else if (cur) { v = Loc.T(v); l = Loc.T(l); }
                prompt.text = forced ? Loc.T(ForcedPrompt) : $"{v.ToUpper()}  <color={HC.Hex(HC.Cyan)}>{l}</color>";
                if (promptChip) promptChip.rectTransform.sizeDelta = new Vector2(Mathf.Min(prompt.preferredWidth, 600) + 37 + 34 + 22, 62);
            }
            holdRing.fillAmount = Interactor ? Interactor.HoldProgress : 0;
            crosshair.color = showPrompt ? HC.Cyan : new Color(1, 1, 1, onFoot ? 0.7f : 0);
            lookHint.gameObject.SetActive(Cursor.lockState != CursorLockMode.Locked && !UIState.Modal && !UIState.Cinematic && !Game.InMenu && !Game.Paused && p && !p.Frozen && Visible);
            crosshair.rectTransform.sizeDelta = Vector2.one * (showPrompt ? 10 : 6);

            // warning
            float wa = Time.unscaledTime < warnUntil ? (0.75f + Mathf.Sin(Time.unscaledTime * 8) * 0.25f) : 0;
            warnGroup.alpha = Mathf.MoveTowards(warnGroup.alpha, wa, dt * 6);

            // hotbar name fade
            nameT -= dt; itemNameGroup.alpha = Mathf.MoveTowards(itemNameGroup.alpha, nameT > 0 ? 1 : 0, dt * 2);

            // look-at labels for sky bodies
            string lt = null, ls = null;
            if (cam && !(s && (s.Inside || s.Underground)) && !UIState.Cinematic)
            {
                var f = cam.transform.forward;
                if (MarsWorld.Earth && Vector3.Dot(f, MarsWorld.Earth.GetComponent<SkyBody>().Dir) > 0.996f) { lt = "EARTH"; ls = "Home · about 225 million km away · radio takes 3–22 min"; }
                else if (MarsWorld.Phobos && Vector3.Dot(f, MarsWorld.Phobos.GetComponent<SkyBody>().Dir) > 0.996f) { lt = "PHOBOS"; ls = "The bigger of Mars's two moons · 22 km wide"; }
                else if (Game.Sky && Vector3.Dot(f, Game.Sky.SunDir) > 0.985f && Game.Sky.Day > 0.2f) { lt = "THE SUN"; ls = "Don't stare! Mars has no magnetic shield against its radiation"; }
            }
            if (lt != null) { lookTitle.text = lt; lookSub.text = ls; }
            lookGroup.alpha = Mathf.MoveTowards(lookGroup.alpha, lt != null ? 1 : 0, dt * 4);
        }

        /// <summary>Keeps the panels from covering each other on every screen shape:
        /// the compass never reaches under the side panels, the suit panel sits above the rover pedals while driving,
        /// NOVA's box moves up when it would cover the suit panel.</summary>
        void Layout(float dt)
        {
            float rw = Root.rect.width;
            if (compRt) { compRt.sizeDelta = new Vector2(Mathf.Clamp(rw - 2 * (40 + 560 + 24), 240, 760), compRt.sizeDelta.y); if (compBack) compBack.rectTransform.sizeDelta = new Vector2(compRt.sizeDelta.x + 20, 48); }
            // (NOVA's small note sits on the right, away from the suit panel and the bag: it needs no moving)
        }

        void Set(Bar b, float v, string txt, bool warn)
        {
            if (HudTour.Demo(b.G.name, out var dv)) { v = dv; txt = $"{dv * 100:0}%"; warn = dv < 0.25f; } // NOVA's tour: a pretend value, to show what the bar does
            SetBar(b, v, txt, warn);
        }
        void SetBar(Bar b, float v, string txt, bool warn)
        {
            b.Shown = Mathf.Lerp(b.Shown, Mathf.Clamp01(v), Time.unscaledDeltaTime * 6);
            b.Fill.anchorMax = new Vector2(b.Shown, 1);
            b.Val.text = txt;
            Color c = warn ? Color.Lerp(b.Col, HC.Red, 0.5f + Mathf.Sin(Time.unscaledTime * 8) * 0.5f) : b.Col;
            b.FillImg.color = c; b.Icon.color = c;
            b.Val.color = warn ? HC.Red : HC.Text;
        }
    }
}
