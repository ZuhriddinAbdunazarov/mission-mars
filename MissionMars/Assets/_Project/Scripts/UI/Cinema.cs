using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>Top-most overlay: fades, flashes, letterbox bars and chapter title cards.</summary>
    public class Cinema : MonoBehaviour
    {
        public static Cinema I;
        Image black, white; RectTransform barTop, barBot;
        CanvasGroup titleGroup; TextMeshProUGUI titleSmall, titleBig, titleSub;
        CanvasGroup capGroup; TextMeshProUGUI caption;
        CanvasGroup counterGroup; TextMeshProUGUI counter;
        /// <summary>A line of text at the top of the film (a date counter); null hides it.</summary>
        public void Counter(string s) { if (string.IsNullOrEmpty(s)) { counterGroup.alpha = 0; return; } counter.text = s; counterGroup.alpha = 1; }

        public static Cinema Create()
        {
            var g = new GameObject("Cinema");
            var c = g.AddComponent<Cinema>(); I = c; c.Build(); return c;
        }

        void Build()
        {
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 1000;
            var cs = gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)transform;
            barTop = UIX.Img(root, "BarTop", Color.black).rectTransform; barTop.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 130), new Vector2(0, 130));
            barBot = UIX.Img(root, "BarBot", Color.black).rectTransform; barBot.Set(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -130), new Vector2(0, 130));

            // the calendar of the film ("DAY 120  ·  9 September 2026"), inside the top black bar
            counterGroup = UIX.Go("Counter", root).AddComponent<CanvasGroup>();
            ((RectTransform)counterGroup.transform).At(new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(1200, 56));
            counter = UIX.Text(counterGroup.transform, "", 34, new Color(1f, 0.86f, 0.55f), R.Mono, TextAlignmentOptions.Center); counter.characterSpacing = 4;
            counter.rectTransform.Fill(); counterGroup.alpha = 0;

            // the caption: white words on a dark rounded plate, so it can be read over any picture
            capGroup = UIX.Go("Caption", root).AddComponent<CanvasGroup>(); capGroup.blocksRaycasts = false; capGroup.interactable = false;
            capRt = (RectTransform)capGroup.transform; capRt.At(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1500, 60));
            capBg = UIX.Img(capGroup.transform, "Plate", new Color(0.02f, 0.05f, 0.09f, 0.86f), UISprites.Round);
            capBg.type = Image.Type.Sliced; capBg.rectTransform.At(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 60));
            var edge = UIX.Img(capBg.transform, "Edge", new Color(0.45f, 0.9f, 1f, 0.35f), UISprites.RoundOutline); edge.type = Image.Type.Sliced; edge.rectTransform.Fill();
            caption = UIX.Text(capGroup.transform, "", 28, new Color(0.95f, 0.97f, 1f), R.Body, TextAlignmentOptions.Center);
            caption.rectTransform.Fill(); caption.enableWordWrapping = false; capGroup.alpha = 0;

            titleGroup = UIX.Go("Title", root).AddComponent<CanvasGroup>();
            ((RectTransform)titleGroup.transform).Fill();
            titleSmall = UIX.Text(titleGroup.transform, "", 22, Pal.Accent, R.Bold, TextAlignmentOptions.Center); titleSmall.characterSpacing = 18;
            titleSmall.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1600, 40));
            titleBig = UIX.Text(titleGroup.transform, "", 64, Pal.Text, R.Title, TextAlignmentOptions.Center); titleBig.characterSpacing = 10;
            titleBig.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1800, 90));
            titleSub = UIX.Text(titleGroup.transform, "", 24, Pal.Dim, R.Body, TextAlignmentOptions.Center);
            titleSub.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(1400, 40));
            titleGroup.alpha = 0;

            lidTop = UIX.Img(root, "LidTop", Color.black).rectTransform; lidTop.Set(new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            lidBot = UIX.Img(root, "LidBot", Color.black).rectTransform; lidBot.Set(new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            lidTop.gameObject.SetActive(false); lidBot.gameObject.SetActive(false);
            black = UIX.Img(root, "Black", new Color(0, 0, 0, 0)); black.rectTransform.Fill();
            // SKIP: hold H (or SPACE) and the circle in the top-right corner fills up; when it is full the film is skipped
            skipRoot = UIX.Go("Skip", root).RT(); skipRoot.At(new Vector2(1, 1), new Vector2(-90, -84), new Vector2(84, 84));
            var sbg = UIX.Img(skipRoot, "Bg", new Color(0.02f, 0.04f, 0.06f, 0.75f), UISprites.Circle); sbg.rectTransform.Fill();
            var strack = UIX.Img(skipRoot, "Track", new Color(1, 1, 1, 0.18f), UISprites.Ring); strack.rectTransform.Fill(4);
            skipRing = UIX.Img(skipRoot, "Ring", new Color(0.45f, 0.9f, 1f), UISprites.Ring); skipRing.rectTransform.Fill(4);
            skipRing.type = Image.Type.Filled; skipRing.fillMethod = Image.FillMethod.Radial360; skipRing.fillOrigin = 2; skipRing.fillAmount = 0;
            var sk = UIX.Text(skipRoot, "H", 30, Color.white, R.Bold, TextAlignmentOptions.Center); sk.rectTransform.Fill();
            var sl = UIX.Text(skipRoot, "HOLD TO SKIP", 15, new Color(0.85f, 0.9f, 0.95f, 0.85f), R.Bold, TextAlignmentOptions.Center); sl.characterSpacing = 3;
            sl.rectTransform.Set(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(200, 22));
            skipRoot.gameObject.SetActive(false);
            white = UIX.Img(root, "White", new Color(1, 1, 1, 0)); white.rectTransform.Fill();
        }

        RectTransform skipRoot; Image skipRing; bool fastForward; float skipHold;
        /// <summary>True once the player held H long enough: the story jumps over the intro film (other films run very fast to their end).</summary>
        public static bool SkipFilm;
        const float SkipHoldTime = 1.2f;
        void Update()
        {
            if (Game.Paused) return; // a pause keeps the film exactly where it is (also a fast-forward)
            bool film = UIState.Cinematic && !Game.InMenu;
            if (!film)
            {
                SkipFilm = false; skipHold = 0;
                if (fastForward) { Time.timeScale = 1f; fastForward = false; }
                if (skipRoot.gameObject.activeSelf) skipRoot.gameObject.SetActive(false);
                return;
            }
            if (skipRoot.gameObject.activeSelf == SkipFilm) skipRoot.gameObject.SetActive(!SkipFilm);
            if (SkipFilm) { Time.timeScale = 12f; fastForward = true; return; }
            bool key = Input.GetKey(KeyCode.H) || Input.GetKey(KeyCode.Space);
            skipHold = key ? skipHold + Time.unscaledDeltaTime : Mathf.Max(0, skipHold - Time.unscaledDeltaTime * 2f);
            skipRing.fillAmount = skipHold / SkipHoldTime;
            if (skipHold >= SkipHoldTime) { SkipFilm = true; Sfx.Play("click", 0.7f, 1.2f); }
        }
        RectTransform lidTop, lidBot;
        /// <summary>Eyelids: 0 = closed, 1 = open.</summary>
        public void Eyes(float open)
        {
            bool on = open < 0.999f; lidTop.gameObject.SetActive(on); lidBot.gameObject.SetActive(on);
            float k = Mathf.Clamp01(open);
            lidTop.anchorMin = new Vector2(0, Mathf.Lerp(0.5f, 1.02f, k)); lidBot.anchorMax = new Vector2(1, Mathf.Lerp(0.5f, -0.02f, k));
        }
        public void SetBlack(float a) => black.color = new Color(0, 0, 0, a);
        public IEnumerator ToBlack(float d = 0.8f) { yield return FadeImg(black, 1, d); }
        public IEnumerator FromBlack(float d = 1.2f) { yield return FadeImg(black, 0, d); }
        public IEnumerator Flash(float hold = 0.1f, float d = 1.5f)
        {
            white.color = new Color(1, 1, 1, 1);
            yield return new WaitForSecondsRealtime(hold);
            yield return FadeImg(white, 0, d);
        }
        public IEnumerator WhiteOut(float d) { white.color = new Color(1f,.96f,.89f,white.color.a); yield return FadeImg(white, 1, d); }
        public IEnumerator WhiteIn(float d) { yield return FadeImg(white, 0, d); }

        IEnumerator FadeImg(Image i, float to, float d)
        {
            float from = i.color.a, t = 0;
            while (t < d) { t += Time.unscaledDeltaTime; var c = i.color; c.a = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / d)); i.color = c; yield return null; }
            var cc = i.color; cc.a = to; i.color = cc;
        }

        public void Letterbox(bool on, float d = 0.8f)
        {
            float from = barTop.anchoredPosition.y, to = on ? 0 : 130;
            Tween.Run(d, t => { float y = Mathf.Lerp(from, to, Tween.EaseInOut(t)); barTop.anchoredPosition = new Vector2(0, y); barBot.anchoredPosition = new Vector2(0, -y); });
        }

        Coroutine capCo; RectTransform capRt; Image capBg;
        public void Caption(string s, float dur = 4f) { if (capCo != null) StopCoroutine(capCo); capCo = StartCoroutine(CapCo(s, dur)); }
        public void ClearCaption() { if (capCo != null) StopCoroutine(capCo); capCo = null; capGroup.alpha = 0; }
        IEnumerator CapCo(string s, float dur)
        {
            caption.text = s; PlaceCaption(true);
            for (float a = capGroup.alpha; a < 1; a += Time.unscaledDeltaTime / 0.4f) { capGroup.alpha = a; PlaceCaption(false); yield return null; }
            capGroup.alpha = 1;
            for (float t = 0; t < dur;) { if (!Game.Paused) t += Time.unscaledDeltaTime; PlaceCaption(false); yield return null; } // the pause stops its clock too
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime / 0.5f) { capGroup.alpha = a; PlaceCaption(false); yield return null; }
            capGroup.alpha = 0; capCo = null;
        }
        /// <summary>Where the caption goes: in the bottom black bar during a film, above the hotbar in the game,
        /// and at the top of the screen while NOVA talks (her box is at the bottom).</summary>
        void PlaceCaption(bool snap)
        {
            bool bars = barBot.anchoredPosition.y > -60;   // the film bars are in
            bool top = NovaTalk.Open;
            caption.enableWordWrapping = false; caption.fontSize = 28; caption.enableAutoSizing = true; caption.fontSizeMin = 18; caption.fontSizeMax = 28;
            float w = Mathf.Min(1500, caption.GetPreferredValues(caption.text, 3000, 60).x + 64);
            capBg.rectTransform.sizeDelta = new Vector2(w, 56);
            capRt.sizeDelta = new Vector2(1500 - 40, 56);
            var anchor = top ? new Vector2(0.5f, 1) : new Vector2(0.5f, 0);
            float y = top ? (bars ? -150 : -120) : (bars ? 38 : Game.Hud && Game.Hud.Talking ? 272 : 196); // above NOVA's small box when it is there
            if (capRt.anchorMin != anchor) { capRt.anchorMin = capRt.anchorMax = anchor; capRt.pivot = new Vector2(0.5f, top ? 1 : 0); snap = true; }
            var want = new Vector2(0, y);
            capRt.anchoredPosition = snap ? want : Vector2.Lerp(capRt.anchoredPosition, want, Mathf.Clamp01(Time.unscaledDeltaTime * 10f));
        }

        public IEnumerator TitleCard(string small, string big, string sub, float hold = 2.8f)
        {
            titleSmall.text = small; titleBig.text = big; titleSub.text = sub;
            titleBig.characterSpacing = 30;
            Sfx.Play("whoosh", 0.5f);
            Tween.Run(hold + 1.2f, t => titleBig.characterSpacing = Mathf.Lerp(30, 10, Tween.EaseOut(t)));
            yield return FadeGroup(titleGroup, 1, 0.8f);
            for (float t = 0; t < hold;) { if (!Game.Paused) t += Time.unscaledDeltaTime; yield return null; }
            yield return FadeGroup(titleGroup, 0, 0.8f);
        }

        IEnumerator FadeGroup(CanvasGroup g, float to, float d)
        {
            float from = g.alpha, t = 0;
            while (t < d) { t += Time.unscaledDeltaTime; g.alpha = Mathf.Lerp(from, to, t / d); yield return null; }
            g.alpha = to;
        }
    }
}
