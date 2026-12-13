using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>NOVA EXPLAINS, like in kids' games: the whole game STOPS, NOVA flies in big at the right side of the screen,
    /// waves, and explains something important in a big speech box, one page at a time
    /// (NEXT: E, Enter, Space, a click or the NEXT button). Then she flies away and the game goes on.
    /// NOVA is drawn in 3D by a second camera laid over the game camera (URP camera stack), so she is a real, moving
    /// robot on top of the frozen world. If that camera cannot be made, the speech box still works.</summary>
    public static class NovaTalk
    {
        /// <summary>True while NOVA is explaining (the game is stopped).</summary>
        public static bool Open { get; private set; }
        /// <summary>Test mode: the pages turn by themselves.</summary>
        public static bool AutoNext;
        /// <summary>Test mode: how long a page stays before it turns by itself.</summary>
        public static float AutoNextDelay = 0.8f;
        const int Layer = 30;
        static readonly Vector3 Studio = new Vector3(0, 3200, 0); // far above the world: nothing else is there

        /// <summary>The page NOVA is on now (-1 when she is not talking): a film can move its camera with her words.</summary>
        public static int Page = -1;
        /// <summary>Ends a film talk at once (the film was skipped).</summary>
        public static bool Abort;

        // ---------------- a GUIDED talk (the screen tour): NOVA flies next to what she explains and looks at it
        /// <summary>Where NOVA floats (screen 0..1, from the bottom-left); null = her usual place at the right.</summary>
        public static Vector2? GuideSpot;
        /// <summary>The screen point (0..1) NOVA turns to look at; null = she looks at you.</summary>
        public static Vector2? GuideLook;
        /// <summary>Where her speech box goes (1920x1080 units, from the bottom centre); null = the usual place.</summary>
        public static Vector2? GuideBox;
        /// <summary>Her size in a guided talk (she flies around the screen, so a bit smaller).</summary>
        public static float GuideScale = 0.55f;
        /// <summary>Ends any talk at once (SKIP TOUR).</summary>
        public static bool SkipAll;
        /// <summary>NOVA's place on the screen now (0..1), for arrows that start at her.</summary>
        public static Vector2 NovaScreen;

        public static IEnumerator Explain(params string[] pages) => Explain(null, pages);

        /// <summary>topic: a small title over the box ("THE LAUNCH WINDOW"), or null.</summary>
        public static IEnumerator Explain(string topic, params string[] pages) => Run(topic, pages, null, null);
        // (pages/moods are lists so a live film talk can add lines while NOVA is talking)

        /// <summary>NOVA talks IN A FILM: the film keeps playing (nothing stops), the pages turn by themselves after
        /// reading time (E or a click turns them sooner), the box is drawn over the film's black bars, and each page has
        /// a feeling that shows on NOVA's face. Holding H (skip the film) closes her at once.</summary>
        public static IEnumerator Film(Camera filmCam, string topic, params (NovaMood.Kind mood, string text)[] pages)
        {
            var txt = new string[pages.Length]; var moods = new NovaMood.Kind[pages.Length];
            for (int i = 0; i < pages.Length; i++) { txt[i] = pages[i].text; moods[i] = pages[i].mood; }
            return Run(topic, txt, moods, filmCam);
        }

        /// <summary>Like Explain (the game stops), but each page has a feeling that shows on NOVA's face.</summary>
        public static IEnumerator Feel(string topic, params (NovaMood.Kind mood, string text)[] pages)
        {
            var txt = new string[pages.Length]; var moods = new NovaMood.Kind[pages.Length];
            for (int i = 0; i < pages.Length; i++) { txt[i] = pages[i].text; moods[i] = pages[i].mood; }
            return Run(topic, txt, moods, null);
        }

        // ---------------- a LIVE film talk: the film adds a line whenever something happens (liftoff, boosters away...)
        static List<string> livePages; static List<NovaMood.Kind> liveMoods; static bool liveKeep;
        /// <summary>True while NOVA still has words to say (typing or reading time): the film waits or goes slowly.</summary>
        public static bool Reading;
        /// <summary>How slow the film plays while NOVA explains (slow motion, so the action waits for her words).</summary>
        public static float LiveSlow = 1f; // the film keeps its normal speed while NOVA talks (kids must not wait)
        /// <summary>Opens NOVA for a whole film. Lines come with FilmSay; she flies away when it is quiet and comes back.</summary>
        public static void FilmBegin(Camera filmCam)
        {
            livePages = new List<string>(); liveMoods = new List<NovaMood.Kind>(); liveKeep = true;
            Cinema.I.StartCoroutine(Run(null, livePages, liveMoods, filmCam, true));
        }
        public static void FilmSay(NovaMood.Kind mood, string text)
        {
            if (livePages == null || !liveKeep) return;
            livePages.Add(text); liveMoods.Add(mood); Reading = true;
        }
        /// <summary>The film is over: NOVA finishes and flies away.</summary>
        public static void FilmEnd() { liveKeep = false; }

        /// <summary>Before the world is built (the intro film) there is no NOVA robot yet: make her body from the model.</summary>
        static Transform LooseBody()
        {
            if (!Robot.UseModel) { var drone = new GameObject("Body").transform; Robot.Drone(drone, out _, out _, out _, out _, out _); return drone; } // the original NOVA drone
            var pf = C_Models.Prefab("orbit_guide"); if (!pf) return null;
            var body = new GameObject("Body").transform;
            var m = Object.Instantiate(pf, body); m.name = "NOVA model";
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Caption")) t.gameObject.SetActive(false);
            var b = Util.Bounds(m);
            m.transform.localScale = Vector3.one * (0.9f / Mathf.Max(0.05f, b.size.y));
            b = Util.Bounds(m); m.transform.position += body.position - b.center;
            m.AddComponent<NovaRig>();
            return body;
        }

        static IEnumerator Run(string topic, IList<string> pages, IList<NovaMood.Kind> moods, Camera filmCam, bool live = false)
        {
            if (pages == null || (pages.Count == 0 && !live)) yield break;
            bool film = filmCam;
            while (Open) yield return null; // one explanation at a time
            Open = true; Abort = false; Page = 0;
            if (Game.Hud) Game.Hud.StopTalk();
            if (!film) UIState.Push();

            // ---------------- the speech box (screen overlay)
            var g = new GameObject("NovaTalk");
            var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = film ? 1001 : 55; // in a film: over the black bars
            var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            g.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)g.transform;
            var grp = g.AddComponent<CanvasGroup>(); grp.alpha = 0;
            var box = UIX.Img(root, "Box", SK.Navy, UISprites.Round, true); // (design sheet) navy glass, glowing cyan-to-orange edge, an orange name tab and NEXT
            var brt = box.rectTransform; brt.Set(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 70), new Vector2(1180, 240));
            if (GuideBox.HasValue) brt.sizeDelta = new Vector2(960, 230); // the tour: a narrower box, it moves out of the way of what NOVA shows
            var glow = UIX.Img(brt, "Glow", new Color(0.3f, 0.85f, 1f, 0.07f), UISprites.Glow); glow.rectTransform.Fill(-40); glow.transform.SetAsFirstSibling();
            var edge = SK.Edge(brt);
            // the name tab on top of the box
            var tab = UIX.Img(brt, "Tab", Color.white, UISprites.Round); { var tg = tab.gameObject.AddComponent<UIGradient>(); tg.A = new Color32(255, 143, 71, 255); tg.B = new Color32(255, 106, 26, 255); tg.Angle = -90; } tab.rectTransform.Set(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(26, -6), new Vector2(190, 54));
            var tabEdge = UIX.Img(tab.transform, "Edge", new Color32(255, 176, 124, 255), UISprites.RoundOutline); tabEdge.rectTransform.Fill();
            var name = UIX.Text(tab.transform, "NOVA", 32, Color.white, R.Bold, TextAlignmentOptions.Center); name.rectTransform.Fill(); name.characterSpacing = 6;
            TextMeshProUGUI topicTxt = null;
            if (!string.IsNullOrEmpty(topic))
            {
                topicTxt = UIX.Text(brt, Loc.T(topic), 22, HC.Amber, R.Bold, TextAlignmentOptions.BottomLeft); topicTxt.characterSpacing = 8;
                topicTxt.rectTransform.Set(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(236, 6), new Vector2(-260, 34));
            }
            var text = UIX.Text(brt, "", 36, Color.white, R.KidBody); text.enableWordWrapping = true;
            text.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(44, -48), new Vector2(-300, -76));
            text.enableAutoSizing = true; text.fontSizeMin = 22; text.fontSizeMax = 36;
            // NEXT button
            var nb = UIX.Img(brt, "Next", Color.white, UISprites.Round); { var ng = nb.gameObject.AddComponent<UIGradient>(); ng.A = new Color32(255, 143, 71, 255); ng.B = new Color32(255, 106, 26, 255); ng.Angle = -90; }
            nb.rectTransform.Set(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-26, 24), new Vector2(210, 64));
            var nbEdge = UIX.Img(nb.transform, "Edge", new Color32(255, 176, 124, 255), UISprites.RoundOutline); nbEdge.rectTransform.Fill();
            var nbTxt = UIX.Text(nb.transform, Loc.T("NEXT"), 30, Color.white, R.Bold, TextAlignmentOptions.Center); nbTxt.rectTransform.Fill(); nbTxt.characterSpacing = 4;
            var dots = UIX.Text(brt, "", 22, SK.Muted, R.Bold, TextAlignmentOptions.Right);
            dots.rectTransform.Set(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 36), new Vector2(200, 40));
            if (GuideBox.HasValue) dots.rectTransform.anchoredPosition = new Vector2(-26, 98); // the tour's narrow box: the page count goes above NEXT
            var hint = UIX.Text(root, Loc.T("E / ENTER / CLICK"), 17, new Color(0.7f, 0.85f, 1f, 0.7f), R.Bold, TextAlignmentOptions.Center);
            hint.rectTransform.Set(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 30), new Vector2(600, 28)); hint.characterSpacing = 5;
            if (film) { nb.gameObject.SetActive(false); hint.gameObject.SetActive(false); } // a film goes on by itself: no NEXT button, no "press a key"

            // ---------------- NOVA in 3D, on a camera laid over the game camera
            var baseCam = film ? filmCam : Game.Cam ? Game.Cam : Camera.main;
            GameObject studio = null; Camera cam = null; Transform nova = null, eye = null, handL = null, handR = null; Vector3 handL0 = default, handR0 = default; NovaRig rig = null;
            Material dimMat = null; Mesh dimMesh = null; int oldMask = 0; NovaMood mood = null; Transform loose = null;
            try
            {
                var src = Game.Bot ? Game.Bot.Body : null;
                if (!src && film) src = loose = LooseBody();
                if (baseCam && src)
                {
                    studio = new GameObject("NovaTalkStudio"); studio.transform.position = Studio;
                    var camGo = new GameObject("NovaTalkCam"); camGo.transform.SetParent(studio.transform, false);
                    cam = camGo.AddComponent<Camera>(); cam.cullingMask = 1 << Layer; cam.fieldOfView = 30; cam.nearClipPlane = 0.1f; cam.farClipPlane = 40;
                    var data = cam.GetUniversalAdditionalCameraData(); data.renderType = CameraRenderType.Overlay; data.renderPostProcessing = false; data.renderShadows = false;
                    var bd = baseCam.GetUniversalAdditionalCameraData();
                    if (bd.renderType != CameraRenderType.Base) throw new System.Exception("the game camera is not a base camera");
                    bd.cameraStack.Add(cam);
                    oldMask = baseCam.cullingMask; baseCam.cullingMask &= ~(1 << Layer);
                    // the frozen world gets a little darker behind NOVA and the box (darker at the bottom)
                    dimMesh = new Mesh { name = "NovaDim" };
                    dimMesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
                    dimMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                    var lo = new Color32(2, 6, 14, 0); var hi = new Color32(2, 6, 14, 0);
                    dimMesh.colors32 = new[] { lo, lo, hi, hi }; dimMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 }; dimMesh.RecalculateBounds();
                    var dim = new GameObject("Dim") { layer = Layer }; dim.transform.SetParent(camGo.transform, false); dim.transform.localPosition = new Vector3(0, 0, 30);
                    float hh = 30 * Mathf.Tan(15 * Mathf.Deg2Rad) * 1.05f; dim.transform.localScale = new Vector3(hh * 2.6f, hh, 1);
                    dim.AddComponent<MeshFilter>().sharedMesh = dimMesh;
                    var white = Texture2D.whiteTexture;
                    dimMat = new Material(R.Template("Decal")) { mainTexture = white };
                    var dmr = dim.AddComponent<MeshRenderer>(); dmr.sharedMaterial = dimMat; dmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // a copy of NOVA's body (no lights)
                    nova = Object.Instantiate(src.gameObject, studio.transform).transform; nova.name = "NOVA (talk)";
                    foreach (var l in nova.GetComponentsInChildren<Light>(true)) Object.Destroy(l.gameObject);
                    foreach (var c in nova.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                    foreach (var t in nova.GetComponentsInChildren<Transform>(true))
                    {
                        t.gameObject.layer = Layer;
                        if (t.name == "Eye") eye = t;
                        else if (t.name == "Hand") { if (t.localPosition.x < 0) handL = t; else handR = t; }
                    }
                    if (handL) handL0 = handL.localPosition; if (handR) handR0 = handR.localPosition;
                    rig = nova.GetComponentInChildren<NovaRig>(true);
                    if (moods != null) { mood = nova.gameObject.AddComponent<NovaMood>(); eye = null; } // the mood moves her eyes now
                    if (rig) { rig.Unscaled = true; rig.Once("Wave"); }
                    nova.localScale = Vector3.one * (rig ? 0.78f : 0.72f); // the original drone is round and wide: smaller, so all of her shows
                    // her own lights (only near her: the studio is far from everything)
                    foreach (var (pos, inten, col) in new[] { (new Vector3(1.2f, 1.4f, 1.6f), 4f, new Color(1f, 0.97f, 0.92f)), (new Vector3(-1.6f, 0.6f, 4.5f), 3f, new Color(0.45f, 0.85f, 1f)) })
                    {
                        var l = new GameObject("NovaLight").AddComponent<Light>(); l.transform.SetParent(studio.transform, false); l.transform.localPosition = pos;
                        l.type = LightType.Point; l.range = 7f; l.intensity = inten; l.color = col; l.shadows = LightShadows.None;
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[NovaTalk] no 3D NOVA: " + e.Message); if (studio) Object.Destroy(studio); studio = null; nova = null; }
            if (loose) Object.Destroy(loose.gameObject);

            // where NOVA floats: at the right of the box, low on the screen (works on any screen shape)
            const float dist = 3.2f;
            Vector3 Spot(float vx, float vy) => cam ? cam.ViewportToWorldPoint(new Vector3(vx, vy, dist)) : Vector3.zero;
            float novaIn = 0, talkPulse = 0, wave = 0, nod = 0, moodPitch = 0, t0 = Time.unscaledTime;
            Vector2 guideV = GuideSpot ?? new Vector2(0.83f, 0.33f); Vector3 guideLook = Vector3.zero;
            void Animate(float dt, float target)
            {
                if (!nova || !cam) return;
                novaIn = Mathf.MoveTowards(novaIn, target, dt / 0.65f);
                float k = target > 0.5f ? Tween.Back(novaIn) : Tween.EaseInOut(novaIn);
                float t = Time.unscaledTime - t0;
                float vx = Mathf.LerpUnclamped(1.25f, rig ? 0.83f : 0.84f, k), vy = (rig ? 0.33f : 0.36f) + Mathf.Sin(t * 2.2f) * 0.012f;
                if (GuideSpot.HasValue)
                {   // the tour: she flies smoothly from part to part, a bit smaller
                    guideV = Vector2.Lerp(guideV, GuideSpot.Value, 1 - Mathf.Exp(-dt * 4f));
                    vx = Mathf.LerpUnclamped(1.25f, guideV.x, k); vy = guideV.y + Mathf.Sin(t * 2.2f) * 0.012f;
                    nova.localScale = Vector3.Lerp(nova.localScale, Vector3.one * GuideScale, 1 - Mathf.Exp(-dt * 4f));
                }
                NovaScreen = new Vector2(vx, vy);
                nova.position = Spot(vx, vy);
                float spin = (1 - Mathf.Clamp01(novaIn)) * 300f;                   // she spins in as she flies in
                var face = (Studio - nova.position - cam.transform.right * 0.9f).normalized;
                if (GuideLook.HasValue) { var at = (Spot(GuideLook.Value.x, GuideLook.Value.y) - nova.position).normalized; guideLook = Vector3.Slerp(guideLook == Vector3.zero ? face : guideLook, Vector3.Slerp(face, at, 0.42f), 1 - Mathf.Exp(-dt * 5f)); face = guideLook; } // she turns to what she shows
                nova.rotation = Quaternion.LookRotation(face) * Quaternion.Euler(-6 + nod * 12f + moodPitch, spin, Mathf.Sin(t * 1.3f) * 5f);
                moodPitch = Mathf.MoveTowards(moodPitch, mood ? (mood.Mood == NovaMood.Kind.Sad ? 18f : mood.Mood == NovaMood.Kind.Wow ? -10f : mood.Mood == NovaMood.Kind.Brave ? -6f : 0f) : 0f, dt * 40f);
                nod = Mathf.MoveTowards(nod, 0, dt * 2.5f);
                if (eye) eye.localScale = new Vector3(0.2f, 0.09f * (talkPulse > 0 ? 0.55f + Mathf.Abs(Mathf.Sin(t * 14)) * 0.6f : (Mathf.Repeat(t, 3.5f) < 0.12f ? 0.15f : 1f)), 0.04f);
                // the hands: a little float, and a wave hello (the right hand goes up and down)
                wave = Mathf.MoveTowards(wave, 0, dt);
                if (handR) handR.localPosition = handR0 + new Vector3(0, Mathf.Sin(t * 3f) * 0.015f + (wave > 0 ? 0.12f + Mathf.Sin(t * 16f) * 0.06f : 0), 0);
                if (handL) handL.localPosition = handL0 + new Vector3(0, Mathf.Sin(t * 3f + 1.5f) * 0.015f, 0);
                talkPulse = Mathf.Max(0, talkPulse - dt);
                if (rig) rig.Loop(talkPulse > 0 ? "Explain" : "Listen");
                if (mood)
                {
                    mood.CamRight = cam.transform.right;
                    if (mood.Mood == NovaMood.Kind.Happy) nova.position += cam.transform.up * Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.05f; // a happy bounce
                    if (mood.Mood == NovaMood.Kind.Sad) nova.position -= cam.transform.up * 0.06f;                                  // a sad little sink
                }
                if (dimMesh)
                {   // the dim comes and goes with her
                    float a = Mathf.Clamp01(novaIn) * (target > 0.5f ? 1 : Mathf.Clamp01(novaIn));
                    var lo = new Color32(2, 6, 14, (byte)(170 * a)); var hi = new Color32(2, 6, 14, (byte)(60 * a));
                    dimMesh.colors32 = new[] { lo, lo, hi, hi };
                }
            }

            // ---------------- stop the world
            bool stopped = false; float resume = Time.timeScale > 0 ? Time.timeScale : 1;
            void Freeze() { if (!film && !Game.Paused && Time.timeScale != 0) { Time.timeScale = 0; stopped = true; } }
            bool Skip() => (film && (Abort || Cinema.SkipFilm)) || SkipAll;
            Freeze();
            Sfx.Play("whoosh", 0.35f, 1.5f); Sfx.Play("beep", 0.5f, 1.5f);
            wave = 1.6f;
            if (!live) for (float a = 0; a < 1; a += Time.unscaledDeltaTime / 0.3f) { grp.alpha = a; brt.anchoredPosition = new Vector2(-150, Mathf.Lerp(-40, 70, Tween.EaseOut(a))); Animate(Time.unscaledDeltaTime, 1); yield return null; }
            grp.alpha = live ? 0 : 1; brt.anchoredPosition = new Vector2(-150, 70);

            void SlowTick(bool reading)
            {   // a live film plays in slow motion while NOVA talks
                if (!live || Skip() || Game.Paused) return;
                Time.timeScale = Mathf.MoveTowards(Time.timeScale, reading ? LiveSlow : 1f, Time.unscaledDeltaTime * 1.5f);
            }
            for (int i = 0; !Skip(); i++)
            {
                if (i >= pages.Count)
                {
                    if (!live) break;
                    // waiting for the film's next line: the last words stay a moment, then NOVA flies away until the next one
                    Reading = false; float idle = i == 0 ? 99f : 0f;
                    while (i >= pages.Count && liveKeep && !Skip())
                    {
                        float dt = Game.Paused ? 0 : Time.unscaledDeltaTime; idle += dt; bool away = idle > 2.0f; // the pause stops NOVA too
                        grp.alpha = Mathf.MoveTowards(grp.alpha, away ? 0 : 1, dt / 0.35f);
                        Animate(dt, away ? 0 : 1); SlowTick(false);
                        yield return null;
                    }
                    if (i >= pages.Count || Skip()) break;
                    if (grp.alpha < 0.5f) { Sfx.Play("whoosh", 0.3f, 1.5f); wave = 1.2f; }
                }
                Page = i; Reading = true;
                Debug.Log($"[NovaTalk] page {i} at {Time.realtimeSinceStartup:F1}: {pages[i].Substring(0, Mathf.Min(40, pages[i].Length))}");
                int total = pages.Count;
                var line = Loc.T(pages[i]);
                if (mood && moods != null)
                {
                    mood.Mood = moods[i];
                    switch (moods[i])
                    {
                        case NovaMood.Kind.Happy: if (rig) rig.Once("Wave"); else wave = 1.2f; Sfx.Play("beep", 0.35f, 1.7f); break;
                        case NovaMood.Kind.Wow: if (rig) rig.Once("React_Surprised"); Sfx.Play("notify", 0.4f, 1.3f); break;
                        case NovaMood.Kind.Sad: Sfx.Play("beep", 0.3f, 0.75f); break;
                        case NovaMood.Kind.Brave: if (rig) rig.Once("Mars_Briefing"); Sfx.Play("beep", 0.35f, 1.25f); break;
                    }
                }
                if (film)
                {   // a film line is short: the box is as big as its words (no NEXT button on the right)
                    text.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(44, -48), new Vector2(-88, -76));
                    float one = text.GetPreferredValues(line, 9999, 0).x, bw = Mathf.Clamp(one + 100, 420, 1180);
                    float th = text.GetPreferredValues(line, bw - 88, 0).y;
                    brt.sizeDelta = new Vector2(bw, Mathf.Clamp(th + 96, 132, 240));
                }
                text.text = line; text.maxVisibleCharacters = 0; text.ForceMeshUpdate();
                int n = text.textInfo.characterCount; float typed = 0, shown = 0;
                dots.text = live ? "" : total > 1 ? $"{i + 1} / {total}" : "";
                nbTxt.text = Loc.T(live || i < total - 1 ? "NEXT" : "GOT IT!");
                nod = 1; Sfx.Play("beep", 0.35f, 1.3f + (i % 3) * 0.1f);
                float blip = 0;
                while (true)
                {
                    float dt = Game.Paused ? 0 : Time.unscaledDeltaTime; shown += dt; Freeze(); SlowTick(true); // paused: no typing, no going on
                    if (Skip()) break;
                    if (grp.alpha < 1) grp.alpha = Mathf.MoveTowards(grp.alpha, 1, dt / 0.3f);
                    bool press = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)
                                 || Input.GetMouseButtonDown(0); // a click anywhere (or on NEXT)
                    if (Game.Paused || Time.frameCount <= Screens.ResumeFrame + 1) press = false; // the click on CONTINUE is not a NEXT
                    if (text.maxVisibleCharacters < n)
                    {
                        typed += dt * 48f; text.maxVisibleCharacters = Mathf.Min(n, (int)typed); talkPulse = 0.2f;
                        blip -= dt; if (blip <= 0) { blip = 0.075f; Sfx.Play("type", 0.12f, 1.6f + Random.value * 0.3f); }
                        if (press && shown > 0.15f) { text.maxVisibleCharacters = n; press = false; }
                    }
                    if (AutoNext && shown > AutoNextDelay) press = true;
                    if (film && text.maxVisibleCharacters >= n && shown > Mathf.Max(2.4f, n / 18f + 1.2f)) press = true; // a film goes on by itself
                    if (press && shown > 0.3f && text.maxVisibleCharacters >= n) { Debug.Log($"[NovaTalk] next after {shown:F1}s (auto {AutoNext}, key/click {Input.anyKeyDown})"); break; }
                    nbEdge.color = text.maxVisibleCharacters >= n ? Color.Lerp(new Color32(255, 176, 124, 255), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)) : new Color32(255, 176, 124, 150);
                    Animate(dt, 1);
                    if (GuideBox.HasValue) { brt.anchoredPosition = Vector2.Lerp(brt.anchoredPosition, GuideBox.Value, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 6f)); hint.rectTransform.anchoredPosition = brt.anchoredPosition + new Vector2(0, -40); }
                    yield return null;
                }
                Sfx.Play("click", 0.5f, 1.2f);
            }

            // ---------------- NOVA flies away, the game goes on
            Reading = false;
            for (float a = grp.alpha; a > 0; a -= Time.unscaledDeltaTime / (Skip() ? 0.1f : 0.35f)) { grp.alpha = a; Animate(Time.unscaledDeltaTime, 0); SlowTick(false); yield return null; }
            if (live) { livePages = null; liveMoods = null; if (!Cinema.SkipFilm && !Game.Paused) Time.timeScale = 1f; }
            if (cam && baseCam) { var bd = baseCam.GetUniversalAdditionalCameraData(); bd.cameraStack.Remove(cam); baseCam.cullingMask = oldMask; }
            if (studio) Object.Destroy(studio);
            if (dimMat) Object.Destroy(dimMat); if (dimMesh) Object.Destroy(dimMesh);
            Object.Destroy(g);
            if (stopped && !Game.Paused) Time.timeScale = resume;
            if (!film) UIState.Pop();
            Open = false; Page = -1;
        }
    }
}
