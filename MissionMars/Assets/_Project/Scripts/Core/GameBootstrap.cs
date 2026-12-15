using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MissionMars
{
    /// <summary>Single entry point: the whole game is assembled at runtime.</summary>
    public class GameBootstrap : MonoBehaviour
    {
        static Task<System.Collections.Generic.Dictionary<string, float[]>> audioTask;

        IEnumerator Start()
        {
            Game.Runner = this;
            // always English numbers and dates (187.4 not 187,4; "Feb" not "февр.") whatever the browser language is
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            QualitySettings.vSyncCount = 1;
            Loc.Init(); // English or Russian (saved choice)
            Time.timeScale = 1; Game.Paused = false; Game.InMenu = true;
            UIState.Reset(); UIState.Cinematic = false;
            var es = new GameObject("EventSystem"); var evs = es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            // W/S and Enter are game keys (walk, skip NOVA). With UI keyboard navigation on, they moved the
            // selection to hidden buttons like "Play again" and restarted the game. Buttons are mouse-only.
            evs.sendNavigationEvents = false;
            Cinema.Create().SetBlack(1);
            Cinema.I.Caption("MISSION MARS  ·  loading ...", 30);
            yield return null;

#if UNITY_WEBGL && !UNITY_EDITOR
            var task = Task.FromResult(Synth.BuildAll()); // no threads in the browser
#else
            var task = Task.Run(() => Synth.BuildAll());
#endif
            var am = new GameObject("Audio").AddComponent<AudioManager>();
            new GameObject("NasaApi").AddComponent<NasaApi>().Begin();
            new GameObject("NasaLive").AddComponent<NasaLive>().Begin(); // JPL Horizons distance, Mars24 clock, NASA photos (research site REST API)
            var sky = new GameObject("Sky").AddComponent<SkyController>(); sky.Init(); Game.Sky = sky;
            while (!task.IsCompleted) yield return null;
            am.Init(Synth.ToClips(task.Result));
            WebPage.Step(0.3f); // (the web page's loading bar: sounds made)
            yield return null;

            var cg = new GameObject("CineCam"); cg.tag = "MainCamera";
            var cine = cg.AddComponent<Camera>(); cine.fieldOfView = 50; cine.nearClipPlane = 0.3f; cine.farClipPlane = 60000;
            cg.AddComponent<AudioListener>();
            Game.Cam = cine;
            PostFX.Setup(cine);
            WebPage.Step(0.4f); yield return null; // (the page shows it before the long world build)
            MarsWorld.Build();
            WebPage.Step(0.8f);
            SpaceSet.Create();
            Hud.Create();
            var screens = Screens.Create();
            Computers.Create();
            var story = gameObject.AddComponent<Story>();
            story.Init(cine, screens);
            yield return null;
            Cinema.I.ClearCaption();
            WebPage.Step(0.95f);
            StartCoroutine(PageReady());

            string vid = Arg("-video");
            if (vid != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(VideoTour(vid)); }
            // developer preview for checking the world: .../game/?preview=colony or ?preview=shelter
            string url = Application.absoluteURL ?? "";
            if (url.Contains("preview=")) { Story.QuickStart = true; StartCoroutine(Preview(url.Contains("preview=shelter"))); }
            string bshot = Arg("-baseshot");
            if (bshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(BaseShot(bshot)); }
            string mtest = Arg("-missiontest");
            if (mtest != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(MissionTest(mtest)); }
            string dshot = Arg("-datashot");
            if (dshot != null) { Application.runInBackground = true; StartCoroutine(DataShot(dshot)); }
            string tour = Arg("-tourshot");
            if (tour != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(TourShot(tour)); }
            string cshot = Arg("-caveshot");
            if (cshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(CaveShot(cshot)); }
            string oshot = Arg("-orbitshot");
            if (oshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(OrbitShot(oshot)); }
            string skshot = Arg("-sheetshot");
            if (skshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(SheetShot(skshot)); }
            string ushot = Arg("-uishot");
            if (ushot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(UiShot(ushot)); }
            string shshot = Arg("-sheltershot");
            if (shshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(ShelterShot(shshot)); }
            string d9 = Arg("-d9shot");
            if (d9 != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(D9Shot(d9)); }
            string sit = Arg("-sitshot");
            if (sit != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(SitShot(sit)); }
            string stand = Arg("-standshot");
            if (stand != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(StandShot(stand)); }
            string fshot = Arg("-featshot");
            if (fshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(FeatShot(fshot)); }
            string rshot = Arg("-rocketshot");
            if (rshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(RocketShot(rshot)); }
            string nshot = Arg("-newshot");
            if (nshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(NewShot(nshot)); }
            string rnshot = Arg("-runshot");
            if (rnshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(RunShot(rnshot)); }
            string fxshot = Arg("-fixshot");
            if (fxshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(FixShot(fxshot)); }
            string sshot = Arg("-siteshot");
            if (sshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(SiteShot(sshot)); }
            string eshot = Arg("-eatshot");
            if (eshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(EatShot(eshot)); }
            string hshot = Arg("-homeshot");
            if (hshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(HomeShot(hshot)); }
            string wshot = Arg("-walkshot");
            if (wshot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(WalkShot(wshot)); }
            string ishot = Arg("-introshot");
            if (ishot != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(IntroShot(ishot)); }
            string tshot = Arg("-titleshot");
            if (tshot != null) { Application.runInBackground = true; StartCoroutine(TitleShot(tshot)); }
            string shots2 = Arg("-shots2");
            if (shots2 != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(Tour2(shots2)); }
            string shots = Arg("-shots");
            if (shots != null) { Application.runInBackground = true; Story.QuickStart = true; StartCoroutine(Tour(shots)); }
            string rtest2 = Arg("-rockettest");
            if (rtest2 != null)
            {   // mission 6 (Dec 2026: no part hunt): go to the pad crane, answer, the parts fly in. Pictures, then quits.
                Application.runInBackground = true; Directory.CreateDirectory(rtest2);
                Guide.AutoClose = true; Quiz.AutoAnswer = true; AtlasCard.SkipForTests = true; NovaTalk.AutoNext = true;
                SaveGame.Write(new SaveData { cp = 6, sol = 30, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 14, done = new[] { "storm", "power", "code", "moxie", "water", "ice" }, o2 = 90, health = 95 });
                Story.AutoContinue = true;
                StartCoroutine(RocketTest(rtest2));
            }
            string etest = Arg("-exptest");
            if (etest != null)
            {   // the two science trips (missions 7 and 8), played by themselves, with pictures
                Application.runInBackground = true; Directory.CreateDirectory(etest);
                Guide.AutoClose = true; Quiz.AutoAnswer = true; Story.TestExpeditions = true; Story.TestDir = etest; AtlasCard.SkipForTests = true; NovaTalk.AutoNext = true;
                SaveGame.Write(new SaveData { cp = 7, sol = 40, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 20, done = new[] { "storm", "power", "code", "moxie", "water", "ice", "base" }, o2 = 90, health = 95 });
                Story.AutoContinue = true;
                StartCoroutine(ExpTest(etest));
            }
            string ptest = Arg("-paneltest");
            if (ptest != null)
            {   // panel cleaning: a dusty panel, brushing it with the mouse, the clean panel (pictures)
                Application.runInBackground = true; Directory.CreateDirectory(ptest);
                Guide.AutoClose = true;
                SaveGame.Write(new SaveData { cp = 2, sol = 3, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 4, done = new[] { "storm" }, o2 = 90, health = 95 });
                Story.AutoContinue = true;
                StartCoroutine(PanelTest(ptest));
            }
            string mshot = Arg("-menushot");
            if (mshot != null) { Application.runInBackground = true; Directory.CreateDirectory(mshot); StartCoroutine(MenuShot(mshot)); }
            string stest = Arg("-stormtest");
            if (stest != null)
            {   // the dust storm: the wall on the horizon, the storm itself, a dust devil, after (pictures)
                Application.runInBackground = true; Directory.CreateDirectory(stest);
                Guide.AutoClose = true;
                SaveGame.Write(new SaveData { cp = 7, sol = 40, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 20, done = new[] { "storm", "power", "code", "moxie", "water", "ice", "base" }, o2 = 90, health = 95 });
                Story.AutoContinue = true;
                StartCoroutine(StormTest(stest));
            }
            string ltest = Arg("-landertest");
            if (ltest != null)
            {   // the lander's solar wings: power meter, folding in a storm, dust after it, brushing a wing clean (pictures)
                Application.runInBackground = true; Directory.CreateDirectory(ltest);
                Guide.AutoClose = true;
                SaveGame.Write(new SaveData { cp = 7, sol = 40, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 20, done = new[] { "storm", "power", "code", "moxie", "water", "ice", "base" }, o2 = 90, health = 95 });
                Story.AutoContinue = true;
                StartCoroutine(LanderTest(ltest));
            }
            string rtest = Arg("-resumetest");
            if (rtest != null)
            {   // CONTINUE test: a saved game at mission N (default 6), the story picks CONTINUE by itself
                Application.runInBackground = true;
                int cp = int.TryParse(Arg("-resumecp"), out var c) ? c : 3;
                Guide.AutoClose = true; Quiz.AutoAnswer = true;
                SaveGame.Write(new SaveData { cp = cp, sol = 20, startDate = System.DateTime.UtcNow.ToString("yyyy-MM-dd"), stars = 12, done = new[] { "storm", "power", "code", "moxie", "water", "ice", "base" }, o2 = 80, health = 90 });
                Story.AutoContinue = true;
                StartCoroutine(ResumeTest(rtest));
            }
            yield return story.Run();
        }

        IEnumerator ExpTest(string dir)
        {
            { float t = 0; while ((!Game.Player || Game.Player.Frozen) && t < 90) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(3f);
            MarsWorld.ExitDoor.OnUse?.Invoke(); // go outside
            for (float t = 0; t < 400; t += Time.unscaledDeltaTime)
            {   // (the Atlas pages take their own pictures in test mode)
                yield return null;
            }
            Application.Quit();
        }

        /// <summary>Pictures of the SETTINGS window and the PAUSE screen (shown over the title), then quits.</summary>
        IEnumerator MenuShot(string dir)
        {
            yield return new WaitForSeconds(6f);
            Screens.I.OpenSettings(); yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "settings.png")); yield return new WaitForSeconds(0.5f);
            Screens.I.SendMessage("TestPause"); yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "pause.png")); yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        IEnumerator StormTest(string dir)
        {
            { float w = 0; while ((!Game.Player || Game.Player.Frozen) && w < 90) { w += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(3f);
            for (float w = 0; w < 40 && Game.Suit && (Game.Suit.Inside || Game.Suit.Underground); w += 3) { MarsWorld.ExitDoor.OnUse?.Invoke(); yield return new WaitForSeconds(3f); }
            yield return new WaitForSeconds(5f);
            var pl = Game.Player;
            var spot = MarsWorld.G(new Vector2(70, 60), 0.1f); pl.Teleport(spot, 0);
            Game.Sky.TimeOfDay = 0.42f;
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"STORMTEST start at {spot}, inside {Game.Suit.Inside}");
            Game.Story.StartCoroutine(Game.Story.DustStorm());
            var from = -DustStormFX.WindDir;
            void Look(Vector3 p) { pl.LookAt(p); }
            Look(spot + from * 60 + Vector3.up * 10);
            void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); Debug.Log("STORMTEST shot " + n + " level " + (DustStormFX.I ? DustStormFX.I.Level : -1) + " approach " + (DustStormFX.I ? DustStormFX.I.Approach : -1)); }
            yield return new WaitForSeconds(5f); Shot("storm_1_far");
            yield return new WaitForSeconds(6.5f); Shot("storm_2_near");
            yield return new WaitForSeconds(7f); Look(spot + Vector3.Cross(Vector3.up, from) * 40 + Vector3.up * 2); yield return new WaitForSeconds(0.6f); Shot("storm_3_inside");
            yield return new WaitForSeconds(3f);
            var dv = DustStormFX.I ? DustStormFX.I.NearestDevil(pl.transform.position) : null;
            if (dv.HasValue) Look(dv.Value + Vector3.up * 6); yield return new WaitForSeconds(0.6f); Shot("storm_4_devil");
            yield return new WaitForSeconds(32f); Look(spot + from * 60 + Vector3.up * 4); yield return new WaitForSeconds(1f); Shot("storm_5_after");
            yield return new WaitForSeconds(1f);
            Debug.Log("STORMTEST done");
            Application.Quit();
        }

        IEnumerator LanderTest(string dir)
        {
            { float w = 0; while ((!Game.Player || Game.Player.Frozen) && w < 90) { w += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(3f);
            for (float w = 0; w < 40 && Game.Suit && (Game.Suit.Inside || Game.Suit.Underground); w += 3) { MarsWorld.ExitDoor.OnUse?.Invoke(); yield return new WaitForSeconds(3f); }
            yield return new WaitForSeconds(3f);
            var pl = Game.Player; var L = D_LanderRig.Map; var lp = LanderPower.I;
            Debug.Log($"LANDERTEST lander {(L ? L.name : "-")} power {(lp ? "yes" : "no")} panels {(L ? L.Panels.Count : 0)}");
            if (!L || !lp) { Application.Quit(); yield break; }
            Game.Sky.TimeOfDay = 0.42f;
            var o = L.OutW; var sd = Vector3.Cross(Vector3.up, o);
            void Stand(Vector3 off) { var p = L.transform.position + off; pl.Teleport(MarsWorld.G(p.x, p.z, 0.1f), 0); pl.LookAt(L.transform.position + Vector3.up * 2.6f); }
            void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); Debug.Log($"LANDERTEST shot {n} power {lp.Power} dust {lp.Dust:0.00}"); }
            Stand(o * 11f + sd * 6f); yield return new WaitForSeconds(1.5f); Shot("l1_open");
            var fx = DustStormFX.I ? DustStormFX.I : DustStormFX.Create();
            fx.Show = false; fx.Level = 1; fx.Approach = 1;
            yield return new WaitForSeconds(3.5f); Shot("l2_folded");
            fx.Level = 0; fx.Approach = 0;
            yield return new WaitForSeconds(7f); Shot("l3_dusty");
            var wing = L.Panels[0]; var wp = wing.position + (wing.position - L.transform.position).normalized * 1.2f + o * 2.2f;
            pl.Teleport(MarsWorld.G(wp.x, wp.z, 0.1f), 0); pl.LookAt(wing.position);
            yield return new WaitForSeconds(0.5f);
            lp.TestClean(0); yield return new WaitForSeconds(1.4f); Shot("l4_brushing");
            yield return new WaitForSeconds(2.2f);
            Stand(o * 11f + sd * 6f); yield return new WaitForSeconds(1.2f); Shot("l5_one_clean");
            Debug.Log("LANDERTEST done");
            Application.Quit();
        }

        IEnumerator PanelTest(string dir)
        {
            { float t = 0; while ((!Game.Player || Game.Player.Frozen) && t < 90) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(3f);
            MarsWorld.ExitDoor.OnUse?.Invoke();
            yield return new WaitForSeconds(4f);
            var pl = Game.Player; var panel = MarsWorld.SolarField[5]; PanelDust d = null;
            for (float w = 0; w < 60 && !(d = PanelDust.Get(panel)); w += Time.unscaledDeltaTime) yield return null; // NOVA talks first, then the dust shows
            for (float w = 0; w < 40 && Vector3.Distance(Game.Player.transform.position, MarsWorld.BunkerOutside) > 40; w += 0.5f) { MarsWorld.ExitDoor.OnUse?.Invoke(); yield return new WaitForSeconds(3f); } // really outside
            yield return new WaitForSeconds(6f);
            Debug.Log("PANELTEST dust layer: " + (d ? d.Coverage.ToString("0.00") : "MISSING"));
            if (!d) { Application.Quit(); yield break; }
            // stand in the aisle in front of the panel
            var n = d.Normal; var flat = new Vector3(n.x, 0, n.z).normalized;
            var stand = d.PointAt(new Vector2(0.5f, 0f)) + flat * 1.7f; stand.y = MarsTerrain.H(stand.x, stand.z) + 0.1f;
            pl.Teleport(stand, 0); pl.LookAt(d.PointAt(new Vector2(0.5f, 0.45f)));
            for (int fr = 0; fr < 4; fr++) { Debug.Log($"PANELTEST frame {fr} y {pl.transform.position.y:0.00}"); yield return null; }
            foreach (var hh in Physics.RaycastAll(stand + Vector3.up * 10, Vector3.down, 30)) Debug.Log($"PANELTEST ray hit {hh.collider.name} at {hh.point.y:0.00} trigger {hh.collider.isTrigger}");
            yield return new WaitForSeconds(1.2f);
            Debug.Log($"PANELTEST player {pl.transform.position} cam {pl.Cam.transform.position} enabled {pl.Cam.enabled} panel {panel.transform.position} stand {stand} fog {RenderSettings.fogDensity} gameCam {(Game.Cam ? Game.Cam.name : "-")}");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "panel_dusty.png")); yield return new WaitForSeconds(0.5f);
            panel.GetComponent<Interactable>().Use(); Story.FakeBrush = true; float brushT0 = Time.time; Debug.Log($"PANELTEST panel size {d.WidthM:0.00} x {d.LengthM:0.00} m");
            int shot = 0;
            if (Arg("-brushold") != null) { PanelDust.BrushRX = 0.45f; PanelDust.BrushRY = 0.34f; } Debug.Log($"PANELTEST brush patch {PanelDust.BrushRX} x {PanelDust.BrushRY}");
            for (int row = 0; row < 60 && Time.time - brushT0 < 40 && d && d.Coverage >= 0.15f; row++)
            {
                float stepV = 1.6f * PanelDust.BrushRY / d.LengthM; int nRows = Mathf.CeilToInt(1f / stepV); float v = 1f - PanelDust.BrushRY / d.LengthM - (row % nRows) * stepV; // like a player: one brush-height down per sweep
                for (float k = 0; k < 1 && d && d.Coverage >= 0.15f; k += Time.deltaTime / 0.9f)
                {
                    float u = row % 2 == 0 ? k : 1 - k; pl.LookAt(d.PointAt(new Vector2(0.05f + 0.9f * u, v))); yield return null;
                    if (row == 1 && k > 0.5f && shot == 0) { shot = 1; ScreenCapture.CaptureScreenshot(Path.Combine(dir, "panel_mid.png")); Debug.Log("PANELTEST mid coverage " + d.Coverage.ToString("0.00")); }
                }
            }
            Story.FakeBrush = false; Debug.Log($"PANELTEST brushing took {Time.time - brushT0:0.0} s, dust left {(d ? d.Coverage : 0):0.00}");
            yield return new WaitForSeconds(1.5f);
            pl.LookAt(panel.transform.position + Vector3.up * 1.2f); yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "panel_clean.png")); yield return new WaitForSeconds(0.5f);
            // the whole field, from the side: the aisle between the rows
            var aisle = (MarsWorld.SolarField[0].transform.position + MarsWorld.SolarField[4].transform.position) / 2; var across = panel.transform.right;
            var side = aisle - across * 7f; side.y = MarsTerrain.H(side.x, side.z) + 0.1f;
            pl.Teleport(side, 0); pl.LookAt(aisle + across * 8f + Vector3.up * 0.6f); yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "panel_field.png")); yield return new WaitForSeconds(0.5f);
            Debug.Log("PANELTEST done, panel cleaned: " + (PanelDust.Get(panel) == null));
            Application.Quit();
        }

        IEnumerator ResumeTest(string dir)
        {
            Directory.CreateDirectory(dir);
            var log = new System.Text.StringBuilder();
            void L(string s) { log.AppendLine($"{Time.unscaledTime:0.0}s  {s}"); File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString()); }
            IEnumerator Idle(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }
            IEnumerator Free(float max = 40) { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Modal || UIState.Cinematic) && t < max) { t += Time.unscaledDeltaTime; yield return null; } }
            { float t = 0; while ((!Game.Player || Game.Player.Frozen) && t < 90) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return Idle(4);
            L($"resumed: mission {(Guide.I ? Guide.I.Key : "?")}  stars {(AstroPass.I ? AstroPass.I.Stars : -1)}  sol {Game.Story.Sol}  inside={Game.Suit.Inside}  power={MarsWorld.PowerOn}  moxie={Game.Suit.MoxieOn}");
            yield return Shot(dir, "r1_continue", 0.5f);
            MarsWorld.ExitDoor.OnUse?.Invoke(); yield return Idle(2); yield return Free();
            for (int i = 0; i < 3; i++)
            {   // walk a little and see where NOVA stays
                float t = 0; while (t < 2.5f) { t += Time.deltaTime; Game.Player.Teleport(Game.Player.transform.position + Game.Player.transform.forward * 3f * Time.deltaTime, Game.Player.YawDeg); yield return null; }
                yield return Idle(2.5f);
                L($"NOVA distance {Vector3.Distance(Game.Bot.transform.position, Game.Player.transform.position):0.0} m");
                yield return Shot(dir, "r2_nova" + i, 0.3f);
            }
            // the back view (V): the astronaut from behind
            PlayerController.ThirdPerson = true; yield return Idle(1); yield return Shot(dir, "r3_backview", 0.3f); PlayerController.ThirdPerson = false;
            {   // NASA robots that move around the base: Perseverance drives, Ingenuity hops
                var percy = FindFirstObjectByType<RoverNPC>(); var heli = FindFirstObjectByType<HeliNPC>();
                Vector3 p0 = percy ? percy.transform.position : Vector3.zero, h0 = heli ? heli.transform.position : Vector3.zero;
                L($"robots start: Perseverance at {p0}, Ingenuity at {h0}, base centre {BaseLoop.Centre}, loop {BaseLoop.Get().Count} points");
                if (percy) { var pp = percy.transform.position + percy.transform.right * 7f + percy.transform.forward * 4f; pp.y = MarsTerrain.H(pp.x, pp.z) + 0.2f; Game.Player.Teleport(pp, 0); Game.Player.LookAt(percy.transform.position + Vector3.up * 1.2f); }
                yield return Shot(dir, "r4_percy_a", 0.5f);
                float pm = 0, hm = 0, hy = 0; bool shotH = false;
                for (float tt = 0; tt < 45; tt += Time.unscaledDeltaTime)
                {
                    if (percy) pm = Mathf.Max(pm, Vector3.Distance(p0, percy.transform.position));
                    if (heli) { hm = Mathf.Max(hm, Vector3.Distance(h0, heli.transform.position)); float hh = heli.transform.position.y - MarsTerrain.H(heli.transform.position.x, heli.transform.position.z); hy = Mathf.Max(hy, hh);
                        if (!shotH && hh > 6f) { shotH = true; PlayerController.ThirdPerson = false; var hp = heli.transform.position + new Vector3(16, 0, 16); hp.y = MarsTerrain.H(hp.x, hp.z) + 0.2f; Game.Player.Teleport(hp, 0); Game.Player.LookAt(heli.transform.position); yield return Shot(dir, "r4_heli_flying", 0.05f); } }
                    yield return null;
                }
                if (percy) { var pp = percy.transform.position + percy.transform.right * 7f + percy.transform.forward * 4f; pp.y = MarsTerrain.H(pp.x, pp.z) + 0.2f; Game.Player.Teleport(pp, 0); Game.Player.LookAt(percy.transform.position + Vector3.up * 1.2f); }
                yield return Shot(dir, "r4_percy_b", 0.3f);
                L($"robots in 45 s: Perseverance drove up to {pm:0.0} m, Ingenuity moved up to {hm:0.0} m and flew {hy:0.0} m high");
            }
            if (MarsWorld.Mine && MarsWorld.MineDoor && MarsWorld.MineDoor.OnUse != null)
            {   // the ICE MINE: the shaft on the surface, then under the ground
                var mo = MarsWorld.MineOutside; Game.Player.Teleport(mo, MarsWorld.MineOutsideYaw); Game.Player.LookAt(MarsWorld.MineDoor.transform.position + Vector3.up);
                yield return Shot(dir, "c1_mine_shaft", 0.8f);
                Game.Suit.Add(new Item("CHAIN", "Winch chain pieces", "power", Color.white, false, 3, true)); Game.Suit.Add(new Item("HANDDRILL", "Hand ice drill", "drill", Color.white));
                MarsWorld.MineDoor.OnUse(); yield return Idle(2.5f); yield return Free(); yield return Shot(dir, "c1b_chain_fixed", 0.5f);
                MarsWorld.MineDoor.OnUse(); yield return Idle(2); yield return Free();
                L($"in the mine: underground={Game.Suit.Underground}  lit={MarsWorld.MineLit}");
                yield return Shot(dir, "c2_mine_dark", 0.6f);
                Game.Player.LookAt(MarsWorld.MineExit.transform.position + Vector3.up); yield return Shot(dir, "c2c_exit_lit", 0.5f);
                var ice = MarsWorld.CaveIce.transform.position; Game.Player.LookAt(ice + Vector3.up * 0.8f); yield return Shot(dir, "c3_mine_ice", 0.5f);
                DigTool.DemoUntil = Time.time + 3f; yield return Shot(dir, "c4_digging", 0.6f);
                int wired = 0; foreach (var w in MarsWorld.WallIce) if (w && w.GetComponent<Interactable>()) wired++;
                var wi = MarsWorld.WallIce.Find(x => x && x.activeSelf && x.GetComponent<Interactable>());
                int before = Game.Suit.CountOf("ICEBLOCK"); if (wi) wi.GetComponent<Interactable>().OnUse();
                L($"wall ice: {MarsWorld.WallIce.Count} pieces, {wired} diggable; dug one: ice {before} -> {Game.Suit.CountOf("ICEBLOCK")}, gone={(wi ? !wi.activeSelf : false)}");
                MarsWorld.MineExit.OnUse(); yield return Idle(2); yield return Free();
                L($"out of the mine: underground={Game.Suit.Underground}");
            }
            L("DONE"); Application.Quit();
        }

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        // ---------------- automated visual QA (only with -shots <dir>) ----------------
        IEnumerator Shot(string dir, string name, float wait = 1.2f)
        {
            yield return new WaitForSecondsRealtime(wait);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null; yield return null;
        }

        /// <summary>Plays all 8 missions by itself (presses E for you) and takes a picture of the kid guide at every step.
        /// Run: MissionMars.exe -missiontest &lt;folder&gt;. Writes log.txt with OK / TIMEOUT for every mission.</summary>
        IEnumerator MissionTest(string dir)
        {
            Directory.CreateDirectory(dir);
            var log = new System.Text.StringBuilder();
            void L(string s) { log.AppendLine($"{Time.unscaledTime:0.0}s  {s}"); File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString()); }
            IEnumerator WaitKey(string key, float max = 240)
            {
                float t = 0; while ((!Guide.I || Guide.I.Key != key) && t < max) { t += Time.unscaledDeltaTime; yield return null; }
                L(Guide.I && Guide.I.Key == key ? "OK   mission " + Guide.I.Num + " " + key : "FAIL timeout waiting for mission " + key);
                t = 0; while (Guide.I && string.IsNullOrEmpty(Guide.I.Hint) && t < 60) { t += Time.unscaledDeltaTime; yield return null; }
            }
            IEnumerator Idle(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }
            IEnumerator Free(float max = 40) { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Modal || UIState.Cinematic) && t < max) { t += Time.unscaledDeltaTime; yield return null; } }
            void Use(Interactable i, string what) { if (i && i.OnUse != null) { i.OnUse(); Quiz.Used(i); L("press E: " + what); } else L("FAIL nothing to press: " + what); }
            IEnumerator Pic(string n) { Time.timeScale = 1; yield return Shot(dir, n, 1.0f); L("picture " + n + "   hint: " + (Guide.I ? Guide.I.Hint : "")); }

            IEnumerator KeepAlive() { while (true) { if (Game.Suit) { Game.Suit.O2 = Mathf.Max(Game.Suit.O2, 80); Game.Suit.Health = Mathf.Max(Game.Suit.Health, 80); } yield return null; } }
            StartCoroutine(KeepAlive()); // the test runs 4x faster, so the suit would run out of air
            Guide.AutoClose = true; Quiz.AutoAnswer = true; CardView.AutoAnswer = true; NovaTalk.AutoNext = true; // the cards and quizzes answer themselves
            Time.timeScale = 4;
            yield return Free(300); L("player can move");
            yield return Pic("00_look");
            Time.timeScale = 4;
            yield return WaitKey("storm"); yield return Pic("01_storm");
            var front = MarsWorld.BunkerDoorPanel.position + MarsWorld.BunkerDoorPanel.forward * 4f; front.y = MarsTerrain.H(front.x, front.z) + 0.1f;
            Game.Player.Teleport(MarsWorld.BunkerOutside, 0); Game.Player.LookAt(MarsWorld.BunkerDoorPanel.position + Vector3.up); yield return Pic("01b_door");
            Use(MarsWorld.BunkerDoor, "shelter door"); yield return Idle(1.5f); yield return Pic("01c_keypad");
            { var kp = FindFirstObjectByType<Keypad>(); if (kp) { foreach (var c in "1122") { if (!kp) break; kp.SendMessage("Press", c.ToString()); yield return Idle(0.2f); } L("typed door code 1122"); } else L("FAIL no keypad"); }
            yield return Free(); L("inside the shelter: " + Game.Suit.Inside);
            IEnumerator Near(Vector3 at, float back = 3f) { var p = at + new Vector3(back, 0, back); p.y = MarsTerrain.H(p.x, p.z) + 0.2f; if (Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var top, 60f, ~0, QueryTriggerInteraction.Ignore)) p.y = Mathf.Max(p.y, top.point.y + 0.2f); /* stand ON whatever is there, never inside it */ Game.Player.Teleport(p, 0); Game.Player.LookAt(at); yield return Idle(0.3f); }
            IEnumerator TakeRoll(int i) { var r = MarsWorld.CableRolls[i]; yield return Near(r.transform.position); Use(r, "cable roll " + (i + 1)); }
            IEnumerator LayCable(Interactable sock, string pic, Interactable from = null)
            {
                if (!from) from = MarsWorld.Junction;
                var jp = from.transform.position + from.transform.forward * 2f; jp.y = MarsTerrain.H(jp.x, jp.z) + 0.2f; Game.Player.Teleport(jp, 0); yield return Idle(0.3f);
                Use(from, from == MarsWorld.Junction ? "junction box" : "lander power box");
                var a = jp; var b = sock.transform.position + sock.transform.forward * 1.8f;
                for (float k = 0; k <= 1; k += 0.05f) { var q = Vector3.Lerp(a, b, k); q.y = MarsTerrain.H(q.x, q.z) + 0.2f; Game.Player.Teleport(q, 0); yield return null; yield return null; }
                Game.Player.LookAt(sock.transform.position + Vector3.up * 0.7f); yield return Idle(0.3f);
                if (pic != null) yield return Pic(pic);
                Use(sock, "plug the cable in");
            }
            // ---- MISSION 2: power up (panels, cable, battery, switch)
            Time.timeScale = 4; yield return WaitKey("power"); { float t = 0; while (MarsWorld.ExitDoor.OnUse == null && t < 60) { t += Time.unscaledDeltaTime; yield return null; } } yield return Free();
            yield return Pic("02_dark_shelter");
            Use(MarsWorld.ExitDoor, "exit shelter"); yield return Idle(1); yield return Free();
            { var sp = MarsWorld.SolarPanel.position; var p = sp + (MarsWorld.BunkerOutside - sp).normalized * 5f; p.y = MarsTerrain.H(p.x, p.z) + 0.2f; Game.Player.Teleport(p, 0); Game.Player.LookAt(sp); yield return Idle(0.5f); yield return Pic("02a_dusty_panels"); }
            for (int i = 0; i < MarsWorld.SolarField.Count; i++) { Use(MarsWorld.SolarField[i].GetComponent<Interactable>(), "clean panel " + (i + 1)); yield return Idle(0.25f); }
            yield return Free(); yield return Pic("02b_clean");
            yield return TakeRoll(0); yield return Pic("02c_roll"); yield return TakeRoll(1); yield return TakeRoll(2); yield return TakeRoll(3); if (MarsWorld.CableRolls.Count > 4) yield return TakeRoll(4);
            L("cable rolls: " + Game.Suit.CountOf("CABLE"));
            yield return LayCable(MarsWorld.ShelterSocket, "02d_cable");
            yield return LayCable(MarsWorld.FarmSocket, "02d2_farm_socket");
            yield return LayCable(MarsWorld.MineSocket, "02d3_mine_socket");
            if (MarsWorld.ChargerSocket) yield return LayCable(MarsWorld.ChargerSocket, "02d4_charger_socket", LanderPower.I ? LanderPower.I.Outlet : null);
            L("cables: rolls left " + Game.Suit.CountOf("CABLE"));
            yield return Idle(1); yield return Free();
            Use(MarsWorld.BunkerDoor, "shelter door"); yield return Idle(1); yield return Free();
            { float t = 0; while (!MarsWorld.BatteryPlug.enabled && t < 30) { t += Time.unscaledDeltaTime; yield return null; } L(MarsWorld.BatteryPlug.enabled ? "OK   mission 2: battery step" : "FAIL no battery step"); }
            yield return Pic("02e_battery");
            Use(MarsWorld.BatteryPlug, "battery"); yield return Idle(1); yield return Free(); yield return Pic("02f_switch");
            Use(MarsWorld.PowerSwitch, "main switch"); yield return Idle(2.5f); yield return Pic("02g_power_on");
            // ---- MISSION 3: air and water machines
            Time.timeScale = 4; yield return WaitKey("machines"); yield return Free();
            {   // the NASA FACT CARDS: open each one (the test answers right), pictures of the card and the album
                for (int c = 0; c < FactCards.Count; c++)
                {
                    var spot = FactCards.Spots[c]; if (spot) { yield return Near(spot.transform.position, 3f); if (c == 0) yield return Pic("03x_card_in_world"); }
                    CardView.Open(c); yield return Idle(0.25f); if (c == 0) { Time.timeScale = 1; yield return Idle(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "03y_card_flip.png")); yield return Idle(1.6f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "03z_card_gold.png")); }
                    { float t = 0; while (CardView.IsOpen && t < 20) { t += Time.unscaledDeltaTime; yield return null; } }
                    yield return Idle(0.3f);
                }
                L($"cards: gold {FactCards.GoldCount} of {FactCards.Count}; upgrades turbo={Upgrades.Has("turbo")} air={Upgrades.Has("air")} finder={Upgrades.Has("finder")} drill={Upgrades.Has("drill")} expert={Upgrades.Has("expert")}");
                yield return Idle(4); yield return Pic("03z2_upgrade_banner");
                CardView.I.ShowAlbum(true); yield return Idle(1.2f); yield return Pic("03z3_album"); CardView.I.ShowAlbum(false);
                Game.Player.Teleport(MarsWorld.BunkerOutside, 0); yield return Idle(0.5f);
            }
            Use(MarsWorld.ExitDoor, "exit shelter"); yield return Idle(1); yield return Free(); yield return Pic("03_rover");
            Game.Suit.Add(new Item("MOXIE", "MOXIE Oxygen Maker", "air", HC.Cyan, true)); MarsWorld.MoxieCrate.gameObject.SetActive(false);
            Game.Suit.Add(new Item("ICE", "Ice-to-Water Machine", "water", HC.Cyan, true)); MarsWorld.WaterCrate.gameObject.SetActive(false);
            yield return Idle(0.5f); yield return Pic("03c_back");
            Use(MarsWorld.BunkerDoor, "shelter door"); yield return Idle(1); yield return Free();
            { float t = 0; while (MarsWorld.MoxieSlot.OnUse == null && t < 60) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return Free(); yield return Pic("03d_slots");
            Use(MarsWorld.MoxieSlot, "MOXIE spot"); yield return Idle(1); Use(MarsWorld.WaterSlot, "water spot");
            // ---- MISSION 4: ice mine
            Time.timeScale = 4; yield return WaitKey("ice"); yield return Free(); yield return Pic("04_ice_card");
            Use(MarsWorld.ExitDoor, "exit shelter"); yield return Idle(1); yield return Free();
            for (int i = 0; i < MarsWorld.ChainPieces.Count; i++)
            {
                var c = MarsWorld.ChainPieces[i]; yield return Near(c.transform.position);
                if (i == 0) yield return Pic("04a_chain_piece");
                Use(c, "pick up a chain piece");
            }
            L("chain pieces: " + Game.Suit.CountOf("CHAIN"));
            Game.Player.Teleport(MarsWorld.MineOutside, MarsWorld.MineOutsideYaw); Game.Player.LookAt(MarsWorld.MineDoor.transform.position + Vector3.up);
            yield return Idle(0.5f); yield return Pic("04b_mine_broken");
            Use(MarsWorld.MineDoor, "fix the winch"); yield return Idle(2.5f); yield return Free();
            Game.Player.Teleport(MarsWorld.MineOutside, MarsWorld.MineOutsideYaw); yield return Idle(0.3f);
            Use(MarsWorld.MineDoor, "go down into the ice mine"); yield return Idle(1.5f); yield return Free(); yield return Pic("04e_mine_inside");
            if (MarsWorld.HandDrillRack) { Game.Player.LookAt(MarsWorld.HandDrillRack.transform.position + Vector3.up * 1.1f); yield return Pic("04f_tool_rack"); Use(MarsWorld.HandDrillRack, "take the hand drill"); }
            // (no tool rack any more: the AUTO DRILL does the work)
            L("hand drill in the bag: " + Game.Suit.Has("HANDDRILL"));
            if (MarsWorld.DrillUse)
            {
                var dp = MarsWorld.DrillUse.transform.position; var bp = MarsWorld.IceBin ? MarsWorld.IceBin.transform.position : dp;
                var stand = (dp + bp) * 0.5f - MarsWorld.IceDrillParts.transform.forward * 3f; stand.y = MarsWorld.IceDrillParts.transform.position.y + 0.1f;
                Game.Player.Teleport(stand, 0); Game.Player.LookAt((dp + bp) * 0.5f + Vector3.up * 0.5f); yield return Idle(0.3f);
                Use(MarsWorld.DrillUse, "switch on the automatic ice drill"); yield return Idle(1); yield return Pic("04g_auto_drill");
                Time.timeScale = 4; yield return Idle(9f); L($"ice bin after ~36 s: {(MarsWorld.IceBin ? "ok" : "none")}"); yield return Pic("04h_ice_bin");
                if (MarsWorld.IceBin) Use(MarsWorld.IceBin, "take ice from the bin");
                L("ice in the bag from the bin: " + Game.Suit.CountOf("ICEBLOCK"));
            }
            { var wi = MarsWorld.WallIce.Find(x => x && x.activeSelf && x.GetComponent<Interactable>()); if (wi) { Game.Player.LookAt(Util.Bounds(wi).center); DigTool.DemoUntil = Time.time + 3f; yield return Pic("04i_digging"); Use(wi.GetComponent<Interactable>(), "dig wall ice"); } }
            L("ice in the bag: " + Game.Suit.CountOf("ICEBLOCK"));
            Use(MarsWorld.MineExit, "ride up in the winch cage"); yield return Idle(1.5f); yield return Free();
            Use(MarsWorld.BunkerDoor, "shelter door"); yield return Idle(1); yield return Free();
            Use(MarsWorld.Tap, "water machine: put ice in"); yield return Idle(6); yield return Free();
            Use(MarsWorld.Tap, "water machine: drink");
            // ---- MISSION 5: plantation power, food, night
            Time.timeScale = 4; yield return WaitKey("food", 150); yield return Free(); yield return Pic("05_food_card");
            Use(MarsWorld.ExitDoor, "exit shelter"); yield return Idle(1); yield return Free();
            { var go = MarsWorld.GreenhouseOutside; Game.Player.Teleport(go, MarsWorld.GreenhouseOutsideYaw); yield return Idle(0.3f); }
            Use(MarsWorld.GreenhouseDoor, "plantation door"); yield return Idle(1); yield return Free(); yield return Pic("05b_inside");
            var gh = Greenhouse.I;
            gh.SendMessage("Use"); L("press E: grow lights"); yield return Idle(1.5f); yield return Free();
            gh.SendMessage("BedUse", 0); gh.SendMessage("BedUse", 1); L("press E: plant both beds"); yield return Idle(3f); yield return Pic("05c_planted");
            gh.SendMessage("Use"); L("press E: pump"); Time.timeScale = 4;
            { float t = 0; while (gh.State != 3 && t < 60) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return Free();
            for (int bed = 0; bed < 2; bed++) for (int k = 0; k < 3; k++) { gh.SendMessage("Pick", bed); yield return Idle(0.3f); }
            L($"harvest: {gh.Picks} of {gh.PicksTotal} picks, potatoes in the bag: {Game.Suit.CountOf("POTATO")}");
            Use(gh.ExitDoor, "exit plantation"); yield return Idle(1); yield return Free();
            Use(MarsWorld.BunkerDoor, "shelter door"); yield return Idle(1); yield return Free();
            Use(MarsWorld.Kitchen, "sink: wash the potatoes"); yield return Idle(0.5f); L("washed potatoes: " + Game.Suit.CountOf("WASHED"));
            Use(MarsWorld.FoodMachine, "food machine"); yield return Idle(1.5f); yield return Idle(7); yield return Free();
            Use(MarsWorld.Plate, "take the pouches"); yield return Idle(0.5f); L("potato puree in the bag: " + Game.Suit.CountOf("PUREE"));
            Game.Story.SendMessage("TryEat"); L("press F: eat"); yield return Idle(2); yield return Pic("05i_eat");
            { float t = 0; while (t < 60 && !(Guide.I && Guide.I.Hint != null && Guide.I.Hint.Contains("battery powers"))) { t += Time.unscaledDeltaTime; yield return null; } L(Guide.I.Hint != null && Guide.I.Hint.Contains("battery powers") ? "OK   night planner step" : "FAIL no night step: " + Guide.I.Hint); }
            yield return Idle(0.5f); yield return Pic("06_night");
            { var f = typeof(Computers).GetField("PowerPlanOk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); (f?.GetValue(null) as System.Action)?.Invoke(); L("night power planned"); }
            yield return Idle(1); yield return Free();
            Use(MarsWorld.Bunk, "bunk bed"); yield return Idle(3); yield return Pic("06d_lying"); yield return Idle(2);
            Time.timeScale = 4; yield return WaitKey("rocket", 120); yield return Free();
            Use(MarsWorld.ExitDoor, "exit shelter"); yield return Idle(1); yield return Free(); yield return Pic("07_rocket");
            {   // the parts are big: park the rover next to each one, load it, drive to the pad crane
                var rv = MarsWorld.TheRover; var mLoad = Game.Story.GetType().GetMethod("LoadPart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (var p in MarsWorld.Parts) { p.Found = true; p.Go.SetActive(true); var pp = p.Go.transform.position; rv.Park(MarsWorld.G(pp.x + 5f, pp.z + 1f, 0f), 0); yield return Idle(0.4f); mLoad.Invoke(Game.Story, new object[] { p }); yield return Idle(2.5f); L("loaded on the rover: " + p.Name + " " + p.Loaded + "  rover to part " + Vector3.Distance(rv.transform.position, p.Go.transform.position).ToString("0.0") + " m"); }
                var rk = MarsWorld.Rocket; var tb = MarsWorld.G(MarsWorld.BunkerXZ) - rk.position; tb.y = 0; tb.Normalize(); var park = rk.position + tb * 14f; rv.Park(MarsWorld.G(park.x, park.z, 0f), 0);
                Game.Player.Teleport(MarsWorld.G(park.x + 4f, park.z + 4f, 0.1f), 0); yield return Idle(1); yield return Pic("07b_pad");
            }
            Use(MarsWorld.RocketUse, "pad crane");
            // missions 7 + 8 (canyon, crater) drive themselves in test mode
            Story.TestExpeditions = true; Story.TripsThenGoOn = true; Story.TestDir = dir; Quiz.AutoAnswer = true; AtlasCard.SkipForTests = true; NovaTalk.AutoNext = true; L("trips 7 + 8: canyon and crater play by themselves");
            Time.timeScale = 4;
            { float w = 0; while (!(MarsWorld.LaunchConsole.enabled && MarsWorld.LaunchConsole.OnUse != null) && w < 400) { w += Time.unscaledDeltaTime;
                    if (MarsWorld.LeakValve && MarsWorld.LeakValve.enabled && MarsWorld.LeakValve.OnUse != null) { yield return Pic("07c_leak"); MarsWorld.LeakValve.OnUse(); L("hold E: patch the air leak"); }
                    yield return null; } L(MarsWorld.LaunchConsole.enabled ? "OK   launch window open" : "FAIL launch console never ready"); }
            yield return Free(); yield return Pic("08b_console");
            Use(MarsWorld.LaunchConsole, "launch console");
            Time.timeScale = 1;
            foreach (var (sec, n) in new[] { (3f, "10a_lift"), (4.5f, "10b_walk"), (3.3f, "10c_hatch"), (4.5f, "10d_arm"), (4.5f, "10e_countdown"), (4f, "10f_liftoff"), (4f, "10g_enginecam"), (3f, "10h_base") })
            { yield return Idle(sec); ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); L("picture " + n); }
            Time.timeScale = 4; yield return Idle(20); yield return Pic("09_end");
            L("DONE"); Application.Quit();
        }

        IEnumerator BaseShot(string dir)
        {
            Directory.CreateDirectory(dir);
            while (!Game.Player || Game.Player.Frozen) yield return null;
            var b = MarsWorld.MarsBase; if (!b) { Application.Quit(); yield break; }
            Vector3[] from = { b.TransformPoint(new Vector3(-30, 0, 24)), b.TransformPoint(new Vector3(36, 0, 22)), b.TransformPoint(new Vector3(10, 0, 16)) };
            for (int i = 0; i < from.Length; i++)
            {
                var p = from[i]; p.y = MarsTerrain.H(p.x, p.z) + 0.2f; if (i == 2) p.y = b.position.y + 0.05f * MarsWorld.BaseSize + 0.3f;
                for (int f = 0; f < 60; f++) { Game.Player.Teleport(p, 0); Game.Player.LookAt(b.position + Vector3.up * (i == 2 ? 6 : 8)); yield return null; }
                yield return Shot(dir, "base" + i, 0.5f);
            }
            { // walk straight at the big dome: the walls must stop us
                var cc = Game.Player.GetComponent<CharacterController>();
                var start = b.TransformPoint(new Vector3(0, 0, 30)); start.y = MarsTerrain.H(start.x, start.z) + 0.3f;
                Game.Player.Teleport(start, 0); yield return null;
                var walk = (b.position - start); walk.y = 0; walk.Normalize();
                for (int f = 0; f < 300; f++) { cc.Move(walk * 0.15f + Vector3.down * 0.1f); yield return null; }
                float left = Vector3.Distance(new Vector3(Game.Player.transform.position.x, 0, Game.Player.transform.position.z), new Vector3(b.position.x, 0, b.position.z));
                Debug.Log($"WALLTEST walked toward the dome centre, stopped {left:0.0} m from it (dome radius ~{0.18f * MarsWorld.BaseSize:0.0} m)");
                Game.Player.LookAt(b.position + Vector3.up * 6);
                yield return Shot(dir, "base_wall", 0.5f);
            }
            { // inside the PLANTATION
                var gh = Greenhouse.I;
                MarsWorld.SetSurface(false); gh.Room.SetActive(true); Game.Sky.Mode = SkyMode.Interior; Game.Sky.InteriorBright = 1.3f; Game.Sky.Apply();
                for (int f = 0; f < 20; f++) { Game.Player.Teleport(gh.Spawn, 20); yield return null; }
                yield return Shot(dir, "greenhouse_empty", 0.5f);
                gh.ShowGrown();
                for (int f = 0; f < 20; f++) { Game.Player.Teleport(gh.Spawn, 20, 12); yield return null; }
                yield return Shot(dir, "greenhouse_grown", 0.5f);
                gh.Room.SetActive(false); MarsWorld.SetSurface(true); Game.Sky.Mode = SkyMode.Surface; Game.Sky.Apply();
            }
            foreach (var (room, n) in new[] { (MarsWorld.HabitatRoom, "habitat_in"), (MarsWorld.WeatherRoom, "weather_in") })
            { // inside the habitat and the weather lab
                if (room == null) continue;
                MarsWorld.SetSurface(false); room.Room.SetActive(true); Game.Sky.Mode = SkyMode.Interior; Game.Sky.InteriorBright = 1.4f; Game.Sky.Apply();
                for (int f = 0; f < 20; f++) { Game.Player.Teleport(room.Spawn, room.SpawnYaw, 8); yield return null; }
                yield return Shot(dir, n, 0.5f);
                if (n == "habitat_in") { Computers.I.OpenOrbit(); yield return Shot(dir, "screen_orbit", 1.5f); Computers.I.Close(); }
                else { Computers.I.OpenWeather(); yield return Shot(dir, "screen_weather", 1f); Computers.I.Close(); }
                room.Room.SetActive(false); MarsWorld.SetSurface(true); Game.Sky.Mode = SkyMode.Surface; Game.Sky.Apply();
            }
            Computers.I.OpenPower(); yield return Shot(dir, "screen_power", 1f); Computers.I.Close();
            { // the habitat and weather lab from outside
                var hp = MarsWorld.HabitatOutside; var bb = MarsWorld.MarsBase;
                if (bb) { var p0 = bb.TransformPoint(new Vector3(-6, 0, 26)); p0.y = MarsTerrain.H(p0.x, p0.z) + 0.2f; for (int f = 0; f < 30; f++) { Game.Player.Teleport(p0, 0); Game.Player.LookAt(bb.TransformPoint(new Vector3(-8, 6, 0))); yield return null; } yield return Shot(dir, "outside_habitat_lab", 0.4f); }
            }
            { // the shelter entrance
                var bo = MarsWorld.BunkerOutside; var fwd = MarsWorld.Bunker.forward; fwd.y = 0; fwd.Normalize();
                var p0 = bo + fwd * 5f; p0.y = MarsTerrain.H(p0.x, p0.z) + 0.2f;
                for (int f = 0; f < 30; f++) { Game.Player.Teleport(p0, 0); Game.Player.LookAt(MarsWorld.BunkerDoorPanel.position + Vector3.up * 0.8f); yield return null; }
                yield return Shot(dir, "bunker_entrance", 0.4f);
                // behind and beside the airlock (where the old ramp pit was)
                var vt = MarsWorld.Vestibule; var look = vt.TransformPoint(new Vector3(0, 1, -4.5f));
                foreach (var (o, n) in new[] { (new Vector3(0, 0, -14), "pit_back"), (new Vector3(7, 0, -6), "pit_side"), (new Vector3(-3, 0, -9), "pit_close"), (new Vector3(3.2f, 3f, -2.5f), "pit_top"), (new Vector3(-3.5f, 2.5f, -1.5f), "pit_top2"), (new Vector3(0, 16f, -2.2f), "pit_above") })
                {
                    var p = vt.TransformPoint(o); p.y = Mathf.Max(MarsTerrain.H(p.x, p.z) + 1.2f, p.y + 1.2f);
                    for (int f = 0; f < 30; f++) { Game.Player.Teleport(p, 0); Game.Player.LookAt(look); yield return null; }
                    yield return Shot(dir, n, 0.3f);
                }
            }
            if (Game.ExploreBase)
            {
                var lander=MarsWorld.G(MarsWorld.CrashXZ);
                var p=MarsWorld.G(lander.x-10,lander.z-13,.1f);
                for(int i=0;i<16;i++){Game.Player.Teleport(p,0);Game.Player.LookAt(lander+Vector3.up*1.4f);yield return null;}
                yield return Shot(dir,"cargo_lander");
                MarsWorld.BunkerDoorPanel.GetComponent<SlideDoor>().Snap(true);
                var lockView=MarsWorld.BunkerOutside;
                for(int i=0;i<16;i++){Game.Player.Teleport(lockView,0);Game.Player.LookAt(MarsWorld.InnerHatch.transform.position);yield return null;}
                yield return Shot(dir,"lit_airlock");
                MarsWorld.BunkerDoorPanel.GetComponent<SlideDoor>().Snap(false);
            }
            { // the rover: from its front and from the side
                var rv = MarsWorld.TheRover.transform;
                foreach (var (o, n) in new[] { (new Vector3(0, 0, 9), "rover_front"), (new Vector3(8, 0, 2), "rover_side") })
                {
                    var p = rv.TransformPoint(o); p.y = MarsTerrain.H(p.x, p.z) + 0.2f;
                    for (int f = 0; f < 30; f++) { Game.Player.Teleport(p, 0); Game.Player.LookAt(rv.position + Vector3.up * 1.2f); yield return null; }
                    yield return Shot(dir, n, 0.3f);
                }
            }
            Application.Quit();
        }

        IEnumerator DataShot(string file)
        {
            yield return new WaitForSeconds(12f);
            Screens.I.OpenData(false);
            foreach (var fx in Screens.I.GetComponentsInChildren<UIButtonFx>()) if (fx.name.Contains("NAVIGATION")) fx.OnPointerEnter(null); // the hover glow in the picture
            yield return new WaitForSeconds(2f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Pictures of the weather computer and of a GOLD fact card (checks the screens in both languages), then quits.</summary>
        /// <summary>Test: NOVA's tour of the screen, one picture per part (fast: no intro film).</summary>
        IEnumerator TourShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; HudTour.AutoNext = true; // the story itself starts the tour after NOVA's welcome
            NovaTalk.AutoNextDelay = 0.8f; while (!HudTour.Running) yield return null; NovaTalk.AutoNextDelay = 4.5f; // slow pages: the animations show
            int step = -1; float tw = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - tw < 150f && (step < 0 || HudTour.Running))
            {
                if (HudTour.StepNo != step && HudTour.StepNo >= 0)
                {
                    step = HudTour.StepNo;
                    yield return new WaitForSecondsRealtime(1.5f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"tour{step:00}_a.png"));
                    yield return new WaitForSecondsRealtime(1.6f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"tour{step:00}_b.png"));
                }
                yield return null;
            }
            Application.Quit();
        }

        /// <summary>Pictures of the ICE CAVE at the end of the mine tunnel (the team's ice models).</summary>
        IEnumerator CaveShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; HudTour.AutoNext = true; NovaTalk.AutoNextDelay = 0.2f;
            { float t = 0, calm = 0; bool toured = false;
              while (t < 150 && calm < 2f) { t += Time.unscaledDeltaTime; if (HudTour.Running) toured = true; bool quiet = toured && Game.Player && !Game.Player.Frozen && !UIState.Cinematic && !NovaTalk.Open && !HudTour.Running; calm = quiet ? calm + Time.unscaledDeltaTime : 0; yield return null; } }
            Game.Story.StartCoroutine("EnterMine"); yield return new WaitForSecondsRealtime(4f);
            NovaTalk.SkipAll = true; yield return new WaitForSecondsRealtime(0.5f); NovaTalk.SkipAll = false;
            var pl = Game.Player; var mine = MarsWorld.Mine.transform; float cx = IceCave.CentreX;
            Debug.Log("[CaveShot] ice cave built: " + IceCave.Built + "  centre x " + cx.ToString("F2"));
            Vector3 M(float x, float z) { var p = mine.TransformPoint(new Vector3(x, 0, z)); return p; }
            var views = new (string n, Vector3 at, Vector3 look)[] {
                ("c1_tunnel_end", M(cx, 24f), M(cx, 40f) + Vector3.up * 1.6f),
                ("c2_mouth", M(cx, 30.5f), M(cx, 44f) + Vector3.up * 1.0f),
                ("c3_in_arch", M(cx - 1.5f, 34f), M(cx + 0.5f, 44f) + Vector3.up * 2.5f),
                ("c4_beam", M(cx + 2f, 39f), IceCave.BeamFloor + Vector3.up * 2.2f),
                ("c5_look_up", M(cx - 0.6f, 42.5f), M(cx, 44f) + Vector3.up * 8f),
                ("c6_end_wall", M(cx + 1f, 43f), M(cx - 0.5f, 48.5f) + Vector3.up * 1.6f),
                ("c7_look_back", M(cx - 1f, 46f), M(cx, 30f) + Vector3.up * 1.5f),
                ("c8_side_wall", M(cx + 1f, 35f), M(cx - 3.5f, 35.5f) + Vector3.up * 1.8f) };
            foreach (var v in views)
            {
                pl.Teleport(v.at + Vector3.up * 0.2f, 0, 0); yield return new WaitForSecondsRealtime(0.4f); pl.LookAt(v.look);
                yield return Shot(dir, v.n, 1.2f);
            }
            pl.Teleport(M(cx, 40f) + Vector3.up * 0.2f, 0, 0); yield return new WaitForSecondsRealtime(0.5f);
            PlayerController.FakeOrbit = true;
            foreach (var y in new[] { 30f, 160f, 250f }) { PlayerController.FakeOrbitYaw = y; PlayerController.FakeOrbitPitch = 18f; yield return Shot(dir, "c9_orbit" + (int)y, 0.8f); }
            PlayerController.FakeOrbit = false;
            Application.Quit();
        }

        /// <summary>Test of the 360 look (hold right mouse): the camera goes all round the astronaut outside, in the shelter and in the mine.</summary>
        IEnumerator OrbitShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; HudTour.AutoNext = true; NovaTalk.AutoNextDelay = 0.2f; // click through NOVA and the screen tour
            { float t = 0, calm = 0; bool toured = false; // wait: the screen tour ran, then 2 quiet seconds
              while (t < 150 && calm < 2f) { t += Time.unscaledDeltaTime; if (HudTour.Running) toured = true; bool quiet = toured && Game.Player && !Game.Player.Frozen && !UIState.Cinematic && !NovaTalk.Open && !HudTour.Running; calm = quiet ? calm + Time.unscaledDeltaTime : 0; yield return null; } }
            var pl = Game.Player;
            string[] spots = { "out", "mine", "shelter" };
            foreach (var s0 in spots)
            {
                var s = (name: s0, at: Vector3.zero, yaw: 0f);
                if (s0 == "out") pl.Teleport(MarsWorld.BunkerOutside, MarsWorld.BunkerOutsideYaw, 0);
                if (s0 == "mine") { Game.Story.StartCoroutine("EnterMine"); yield return new WaitForSecondsRealtime(4f); NovaTalk.SkipAll = true; yield return new WaitForSecondsRealtime(0.5f); NovaTalk.SkipAll = false; }
                if (s0 == "shelter") { MarsWorld.SetSurface(false); MarsWorld.Interior.SetActive(true); Game.Sky.Mode = SkyMode.Interior; MarsWorld.SetPower(1); Game.Sky.Apply(); pl.Teleport(MarsWorld.InteriorSpawn, MarsWorld.InteriorYaw, 0); }
                yield return new WaitForSecondsRealtime(1f);
                yield return Shot(dir, s.name + "_0_firstperson", 0.5f);
                PlayerController.FakeOrbit = true;
                float[] yaws = { 0, 90, 180, 270 };
                foreach (var y in yaws) { PlayerController.FakeOrbitYaw = y; PlayerController.FakeOrbitPitch = 15f; yield return Shot(dir, s.name + "_yaw" + (int)y, 0.6f); }
                PlayerController.FakeOrbitYaw = 180; PlayerController.FakeOrbitPitch = 65f; yield return Shot(dir, s.name + "_high", 0.6f);
                PlayerController.FakeOrbit = false; yield return Shot(dir, s.name + "_back", 0.8f);
            }
            Application.Quit();
        }

        /// <summary>Pictures of every screen made from the team's UI design sheet (Dec 12), then quits. Add -ru for Russian.</summary>
        IEnumerator SheetShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; HudTour.AutoNext = true; NovaTalk.AutoNextDelay = 0.2f;
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic || NovaTalk.Open || HudTour.Running) && t < 150) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSecondsRealtime(2f);
            if (Arg("-ru") != null) Loc.Set(true);
            var sc = Screens.I;
            sc.TogglePause(true); yield return Shot(dir, "pause", 1.2f);
            sc.OpenSettings(); yield return Shot(dir, "settings", 1.2f); sc.SendMessage("TestHideSettings");
            sc.ShowControls(true); yield return Shot(dir, "controls", 1.2f); sc.ShowControls(false);
            sc.OpenData(true); yield return Shot(dir, "data", 2f); sc.SendMessage("CloseData");
            sc.TogglePause(false); yield return new WaitForSecondsRealtime(0.5f);
            StartCoroutine(sc.ShowInfo("MOXIE", "air", HC.Cyan, "MOXIE breathes in the thin Mars air (it is mostly carbon dioxide).\nIt heats the gas to 800 °C inside a ceramic cell.\nOut comes OXYGEN: air for astronauts to breathe!", "Chapter 3 · Air on Mars"));
            yield return Shot(dir, "info", 1.4f); sc.SendMessage("CloseInfoForTour"); yield return new WaitForSecondsRealtime(0.8f);
            var pz = new Puzzle("Which machine makes OXYGEN from Mars air?", new[] { "MOXIE", "The fuel tank", "The radio", "The parachute" }, 0, "It is in the book!", "MOXIE turns Mars air into oxygen.");
            StartCoroutine(sc.RunQuiz("MOXIE", pz, null, "MACHINE CALIBRATION  ·  ANSWER TO SWITCH ON"));
            yield return Shot(dir, "quiz", 1.2f); sc.TourAnswer(); yield return Shot(dir, "quiz_right", 0.8f); sc.TourContinue(); yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot(dir, "hud", 1f);
            NovaTalk.AutoNext = false; StartCoroutine(NovaTalk.Explain("THE LAUNCH WINDOW", "Earth and Mars meet every 26 months. Let's go!", "Second page."));
            yield return Shot(dir, "nova", 2.5f); NovaTalk.AutoNext = true; yield return new WaitForSecondsRealtime(2.5f);
            AstroPass.Award("sheet_test", "TEST", 6); yield return Shot(dir, "rankup", 4.2f); yield return new WaitForSecondsRealtime(4f);
            StartCoroutine(Keypad.Ask()); yield return new WaitForSecondsRealtime(1f);
            var kp = FindObjectOfType<Keypad>(); if (kp) { kp.SendMessage("Press", "1"); kp.SendMessage("Press", "1"); }
            yield return Shot(dir, "keypad", 0.6f);
            for (int tries = 0; tries < 4 && kp; tries++) { foreach (var k in new[] { "C", "1", "1", "2", "2" }) kp.SendMessage("Press", k); yield return new WaitForSecondsRealtime(1f); Debug.Log("SHEETSHOT keypad try " + tries); }
            yield return new WaitForSecondsRealtime(2f);
            if (TowerScreen.I)
            {   // the big LAUNCH WINDOW screen with the planet map, and its NAVIGATION post
                var scr = TowerScreen.I.transform.parent; var fw = Vector3.ProjectOnPlane(scr.forward, Vector3.up).normalized;
                var p = scr.position - fw * 14f; Game.Player.Teleport(MarsWorld.G(p.x, p.z, 0.1f), 0); yield return null; Game.Player.LookAt(scr.position);
                yield return Shot(dir, "tower", 2.5f);
                var post = GameObject.Find("NavPost");
                if (post) { var q = post.transform.position - fw * 2.2f; Game.Player.Teleport(MarsWorld.G(q.x, q.z, 0.1f), 0); yield return null; Game.Player.LookAt(post.transform.position + Vector3.up * 1.1f); yield return Shot(dir, "towerpost", 1.5f); }
            }
            if (MarsWorld.BunkerDoorPanel)
            {   // the team's storm shelter (Dec 13): door shut, then open
                var lk = MarsWorld.BunkerDoorPanel.parent; var fw = Vector3.ProjectOnPlane(lk.forward, Vector3.up).normalized;
                var p = MarsWorld.BunkerDoorPanel.position + fw * 9f + Vector3.Cross(Vector3.up, fw) * 3f;
                Game.Player.Teleport(MarsWorld.G(p.x, p.z, 0.1f), 0); yield return null; Game.Player.LookAt(MarsWorld.BunkerDoorPanel.position + Vector3.up * 0.6f);
                yield return Shot(dir, "shelter", 1.5f);
                var sd = MarsWorld.BunkerDoorPanel.GetComponent<SlideDoor>(); if (sd) { sd.AutoClose = false; StartCoroutine(sd.Move(true)); }
                yield return Shot(dir, "shelter_open", 1.2f); if (sd) { StartCoroutine(sd.Move(false)); sd.AutoClose = true; }
                {   // inside the small airlock between the two doors: looking out, and looking at the inner door
                    var lp = lk.TransformPoint(new Vector3(0, 0, 1.4f)); yield return new WaitForSecondsRealtime(1f);
                    Game.Player.Teleport(lp + Vector3.up * 0.05f, 0); yield return null; Game.Player.LookAt(lk.TransformPoint(new Vector3(0, 1.5f, 5f)));
                    yield return Shot(dir, "airlock_out", 1.2f);
                    Game.Player.LookAt(lk.TransformPoint(new Vector3(0, 1.5f, -3f)));
                    yield return Shot(dir, "airlock_in", 1.2f);
                    Game.Player.LookAt(lk.TransformPoint(new Vector3(0, 0f, -0.2f)));
                    yield return Shot(dir, "airlock_floor", 1.0f);
                    Game.Player.LookAt(lk.TransformPoint(new Vector3(3f, 0.9f, 1.4f))); yield return Shot(dir, "airlock_side_a", 1.0f); // (Dec 15) no blue chair on either side
                    Game.Player.LookAt(lk.TransformPoint(new Vector3(-3f, 0.9f, 1.4f))); yield return Shot(dir, "airlock_side_b", 1.0f);
                    var ih = MarsWorld.InnerHatch;
                    if (ih) { ih.AutoClose = false; StartCoroutine(ih.Move(true)); yield return Shot(dir, "airlock_inner_open", 1.4f); ih.Snap(false); ih.AutoClose = true; }
                }
                {   // from farther away, front-left and from the side
                    foreach (var (o, n) in new[] { (new Vector3(-7f, 0, 15f), "shelter_far"), (new Vector3(13f, 0, 2f), "shelter_side") })
                    {
                        var q = lk.TransformPoint(o); Game.Player.Teleport(MarsWorld.G(q.x, q.z, 0.1f), 0); yield return null;
                        Game.Player.LookAt(lk.TransformPoint(new Vector3(0, 1.4f, 1.5f))); yield return Shot(dir, n, 1.2f);
                    }
                }
            }
            if (MarsWorld.TheRover)
            {   // the rover with its cargo trailer
                var rt = MarsWorld.TheRover.transform;
                foreach (var (o, n) in new[] { (new Vector3(9f, 0, 2f), "rover"), (new Vector3(-6f, 0, 8f), "rover_front"), (new Vector3(5f, 0, -12f), "rover_rear") })
                {   // (held in place every frame: the story must not move you away before the picture)
                    var p = rt.TransformPoint(o);
                    for (int f = 0; f < 45; f++) { Game.Player.Teleport(MarsWorld.G(p.x, p.z, 0.1f), 0); Game.Player.LookAt(rt.position + Vector3.up * 1.2f - rt.forward * 1.5f); yield return null; }
                    yield return Shot(dir, n, 0.1f);
                }
            }
            Computers.I.OpenPower(); yield return Shot(dir, "power", 2f); Computers.I.SendMessage("Close"); yield return new WaitForSecondsRealtime(1f);
            CardView.AutoAnswer = true; CardView.Open(0); yield return Shot(dir, "card", 2.6f); yield return new WaitForSecondsRealtime(6f);
            sc.ShowEnding("You survived 41 sols on Mars and flew home.\nRadiation dose: 212 mSv of the 600 mSv NASA limit  ·  Launch windows missed: 0\nPuzzles solved first try: 7 / 8", "8 / 8", "27", "COMMANDER");
            yield return Shot(dir, "ending", 1.5f);
            Application.Quit();
        }

        /// <summary>A moment after start-up (the title screen has drawn): the web page may take its loading screen away.</summary>
        IEnumerator PageReady() { for (int i = 0; i < 20; i++) yield return null; yield return new WaitForSecondsRealtime(0.5f); WebPage.Step(1f); }

        IEnumerator RocketTest(string dir)
        {
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic || MarsWorld.Parts == null || !MarsWorld.Rocket) && t < 200) { t += Time.unscaledDeltaTime; yield return null; } }
            { float t = 0; while (!System.Array.Exists(MarsWorld.Parts, p => p.Go && p.Go.activeSelf && !p.Installed) && t < 150) { t += Time.unscaledDeltaTime; yield return null; } } // the mission has begun
            yield return new WaitForSeconds(3f);
            { var hf = Game.Story.GetType().GetField("hazardTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); if (hf != null) hf.SetValue(Game.Story, 99999f); } // (test: no dust storm hides the pictures)
            {   // (test) step outside like the shelter door does: the surface on, the shelter room off
                var inF = Game.Story.GetType().GetField("inside", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); if (inF != null) inF.SetValue(Game.Story, false);
                if (MarsWorld.Interior) MarsWorld.Interior.SetActive(false); MarsWorld.SetSurface(true); Game.Sky.Mode = SkyMode.Surface; Game.Sky.Apply();
            }
            Debug.Log("ROCKETTEST at start, loaded: " + System.Array.FindAll(MarsWorld.Parts, p => p.Loaded).Length + " lying out on Mars: " + System.Array.FindAll(MarsWorld.Parts, p => p.Go && p.Go.activeSelf && !p.Loaded).Length);
            // (Dec 15) drive to each part, answer its question, it goes onto the trailer
            for (int i = 0; i < MarsWorld.Parts.Length; i++)
            {
                var p = MarsWorld.Parts[i]; if (p.Installed || p.Loaded) continue;
                var pp = p.Go.transform.position;
                if (MarsWorld.TheRover) MarsWorld.TheRover.Park(MarsWorld.G(pp.x + 6f, pp.z + 1f, 0.4f), 0f);
                var eye = MarsWorld.G(pp.x - 5f, pp.z - 7f, 0.1f);
                for (int f = 0; f < 10; f++) { Game.Player.Teleport(eye, 0); Game.Player.LookAt(pp + Vector3.up); yield return null; }
                yield return Shot(dir, "part_" + i + "_ground", 0.6f);
                Game.Story.StartCoroutine("CatchPart", p);
                yield return Shot(dir, "part_" + i + "_question", 1.0f);
                { float t = 0; while (!p.Loaded && t < 25) { t += Time.deltaTime; yield return null; } }
                yield return Shot(dir, "part_" + i + "_loaded", 0.5f);
                Debug.Log("ROCKETTEST part " + p.Id + " found " + p.Found + " loaded " + p.Loaded);
            }
            var rp = MarsWorld.Rocket.position; var at = MarsWorld.G(rp.x + 12f, rp.z + 12f, 0.1f);
            if (MarsWorld.TheRover) MarsWorld.TheRover.Park(MarsWorld.G(rp.x + 16f, rp.z - 6f, 0.4f), 90f);
            Game.Player.Teleport(at, 0); yield return null; Game.Player.LookAt(rp + Vector3.up * 3f);
            yield return Shot(dir, "rocket_before", 2f);
            Debug.Log("ROCKETTEST parts loaded: " + System.Array.FindAll(MarsWorld.Parts, p => p.Loaded).Length + " installed: " + System.Array.FindAll(MarsWorld.Parts, p => p.Installed).Length);
            Game.Story.StartCoroutine("InstallParts");
            yield return Shot(dir, "rocket_crane", 1.5f);
            for (float t = 0; t < 120 && System.Array.Exists(MarsWorld.Parts, p => !p.Installed); t += 3f) { yield return new WaitForSeconds(3f); }
            yield return Shot(dir, "rocket_after", 4f);
            Debug.Log("ROCKETTEST done, installed: " + System.Array.FindAll(MarsWorld.Parts, p => p.Installed).Length + " / " + MarsWorld.Parts.Length);
            yield return new WaitForSeconds(6f);
            yield return Shot(dir, "rocket_next", 1f);
            Application.Quit();
        }

        IEnumerator UiShot(string dir)
        {
            Directory.CreateDirectory(dir);
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(3f);
            Computers.I.OpenWeather(); yield return Shot(dir, "weather", 2.5f);
            Computers.I.SendMessage("Close"); yield return new WaitForSeconds(1f);
            CardView.AutoAnswer = true; CardView.Open(0); yield return Shot(dir, "card_gold", 2.6f);
            yield return new WaitForSeconds(3f);
            Application.Quit();
        }

        /// <summary>Test of the astronaut: back-view running (the body turns where it goes), the Mars jump, boot prints,
        /// and the shelter door (not from the roof). Pictures + log lines, then quits.</summary>
        /// <summary>Test: how far the lowest point of the back-view body is above the ground right under the player (metres),
        /// and how far the player's own feet point (the controller) is above it.</summary>
        static Transform FindDeep(Transform t, string n) { foreach (var c in t.GetComponentsInChildren<Transform>()) if (c.name == n) return c; return null; }
        static string FeetGap(PlayerController pl)
        {
            var body = pl.transform.Find("Astronaut"); if (!body) return "no body";
            float minY = float.MaxValue; var m = new Mesh(); Vector3 lowSum = Vector3.zero; int lowN = 0; var low = new System.Collections.Generic.List<Vector3>();
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(m, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                foreach (var v in m.vertices) { var w = M.MultiplyPoint3x4(v); minY = Mathf.Min(minY, w.y); low.Add(w); }
            }
            Destroy(m);
            var p = pl.transform.position; float g = MarsTerrain.H(p.x, p.z);
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) g = hit.point.y;
            foreach (var w in low) if (w.y < minY + 0.12f) { lowSum += w; lowN++; } var feet = lowN > 0 ? lowSum / lowN : p; var lf = pl.transform.InverseTransformPoint(feet); var hips = body.GetComponentInChildren<Animator>() ? body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips) : null; var lh = hips ? pl.transform.InverseTransformPoint(hips.position) : Vector3.zero;
            float bmin = float.MaxValue; foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>()) bmin = Mathf.Min(bmin, r.bounds.min.y);
            var rig = body.GetComponent<AstroRig>(); float lf2 = float.MaxValue; foreach (var bn in new[] { "LeftFoot", "RightFoot", "LeftToes", "RightToes" }) { var bt = FindDeep(body, bn); if (bt) lf2 = Mathf.Min(lf2, bt.position.y); }
            return $"BOUNDS-min {bmin - g:0.000} m  lowest foot bone {lf2 - g:0.000} m  sole {(rig ? rig.SoleHeight : 0):0.000}  boots {minY - g:0.000} m  controller {p.y - g:0.000} m  grounded {pl.Grounded}  feet-centre local x {lf.x:0.00} z {lf.z:0.00}  hips local x {lh.x:0.00} y {lh.y:0.00} z {lh.z:0.00}  bodyLocal {body.localPosition} rot {body.localEulerAngles.y:0}";
        }


        /// <summary>Test: the shelter inside with the power OFF (emergency light) and ON, looking around from the door.</summary>
        /// <summary>Pictures of the Dec 9 fixes: the bigger table (sitting), red chili sauce, the quick shelter exit, MOXIE away from
        /// the charger, no smoke from a part on the rover, the crane question, and the crane moving away from the finished rocket.</summary>
        /// <summary>Test: film sitting down and standing up from the side at a table chair and the navigation chair.</summary>
        IEnumerator SitShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; Guide.AutoClose = true; AtlasCard.SkipForTests = true;
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            var pl = Game.Player; var st = Game.Story; var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            yield return st.StartCoroutine((IEnumerator)st.GetType().GetMethod("EnterBunker", bf).Invoke(st, null)); yield return new WaitForSeconds(0.5f);
            Game.Sky.Apply(); MarsWorld.SetPower(1); Game.Sky.Apply();
            int n = 0;
            var pick = new System.Collections.Generic.List<C_Seat>();
            foreach (var want in new[] { "TABLE", "NAV" }) foreach (var se0 in FindObjectsByType<C_Seat>(FindObjectsSortMode.None)) { var l0 = se0.GetComponent<Interactable>(); if (l0 && l0.Label.Contains(want)) { pick.Add(se0); break; } }
            foreach (var se in pick)
            {
                var si = se.GetComponent<Interactable>(); n++;
                var t2 = se.transform; for (int k = 0; k < 6; k++) { pl.Teleport(t2.position + t2.forward * -1.0f, t2.eulerAngles.y); yield return null; }
                PlayerController.ThirdPerson = true; yield return new WaitForSeconds(1f);
                var cam = new GameObject("SideCam").AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 45; cam.nearClipPlane = 0.05f;
                var side = t2.right; if (Physics.Raycast(t2.position + Vector3.up * 0.8f, side, 2.6f)) side = -side;
                cam.transform.position = t2.position + side * 2.4f + t2.forward * 0.3f + Vector3.up * 1.0f; cam.transform.LookAt(t2.position + Vector3.up * 0.65f + t2.forward * 0.2f);
                si.OnUse?.Invoke();
                for (int f = 0; f < 8; f++) yield return Shot(dir, $"n{n}_down_{f}", 0.14f);
                yield return Shot(dir, $"n{n}_seated", 1.0f);
                cam.transform.position = t2.position - t2.forward * 2.2f + side * 1.2f + Vector3.up * 1.4f; cam.transform.LookAt(t2.position + Vector3.up * 0.6f);
                yield return Shot(dir, $"n{n}_seated_back", 0.3f);
                cam.transform.position = t2.position + side * 2.4f + t2.forward * 0.3f + Vector3.up * 1.0f; cam.transform.LookAt(t2.position + Vector3.up * 0.65f + t2.forward * 0.2f);
                si.OnUse?.Invoke();
                for (int f = 0; f < 11; f++) yield return Shot(dir, $"n{n}_up_{f}", 0.14f);
                Destroy(cam.gameObject); PlayerController.ThirdPerson = false; yield return new WaitForSeconds(0.8f);
            }
            Debug.Log("SIT done " + n);
        }

        /// <summary>Test: sit at each computer chair in the back view, stand up, and film the stand-up frame by frame.</summary>
        IEnumerator StandShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; Guide.AutoClose = true; AtlasCard.SkipForTests = true;
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            var pl = Game.Player; var st = Game.Story; var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            yield return st.StartCoroutine((IEnumerator)st.GetType().GetMethod("EnterBunker", bf).Invoke(st, null)); yield return new WaitForSeconds(0.5f);
            Game.Sky.Apply(); MarsWorld.SetPower(1); Game.Sky.Apply();
            {   // the AIR LEAK: the cracked pipe at eye height with the steam jet
                st.StartCoroutine(st.AirLeak()); yield return new WaitForSeconds(3.5f);
                var lp = MarsWorld.LeakPos; var room = MarsWorld.Interior.transform;
                for (int f = 0; f < 10; f++) { pl.Teleport(MarsWorld.G(0, 0) * 0 + new Vector3(lp.x - 1.2f, lp.y - 1.45f, lp.z + 3.2f), 180); pl.LookAt(lp); yield return null; }
                yield return Shot(dir, "leak_a", 0.8f);
                MarsWorld.LeakValve.Use(); yield return new WaitForSeconds(8f);
            }
            int n = 0;
            foreach (var se in FindObjectsByType<C_Seat>(FindObjectsSortMode.None))
            {
                var si = se.GetComponent<Interactable>(); if (!si) continue; n++;
                var t2 = se.transform; for (int k = 0; k < 6; k++) { pl.Teleport(t2.position + t2.forward * -1.0f, t2.eulerAngles.y); yield return null; }
                PlayerController.ThirdPerson = true; si.OnUse?.Invoke(); yield return new WaitForSeconds(2.5f);
                yield return Shot(dir, $"s{n}_seated", 0.1f);
                si.OnUse?.Invoke();
                var rg = pl.GetComponentInChildren<AstroRig>(true);
                for (int f = 0; f < 14; f++)
                {
                    var rs = rg ? rg.GetComponentsInChildren<Renderer>() : new Renderer[0]; int vis = 0; foreach (var r in rs) if (r.enabled && r.isVisible) vis++;
                    Debug.Log($"STAND {si.Label} f{f} t{f * 0.15f:F2} cur {(C_Seat.Current != null)} rigActive {(rg && rg.isActiveAndEnabled)} visRend {vis}/{rs.Length} head {pl.HeadHeight:F2} cam {Game.Cam.transform.position:F2} pl {pl.transform.position:F2}");
                    yield return Shot(dir, $"s{n}_f{f:00}", 0.15f);
                }
                PlayerController.ThirdPerson = false; yield return new WaitForSeconds(0.5f);
            }
            Debug.Log("STAND done " + n);
            yield return st.StartCoroutine((IEnumerator)st.GetType().GetMethod("ExitBunker", bf).Invoke(st, null)); yield return new WaitForSeconds(1f);
            {   // the MARS SAMPLES where they lie (canyon floor, Happy Face crater): two views each
                var fp = GameObject.Find("MarsSamples"); int k = 0;
                if (fp) foreach (Transform a in fp.transform)
                {
                    k++; var p = a.position;
                    foreach (var (dx, dz, nm) in new[] { (-6f, -4f, "a"), (4f, 7f, "b") })
                    {
                        var stand = MarsWorld.G(p.x + dx, p.z + dz, 0.1f);
                        if (MarsTerrain.CanyonCut(p.x, p.z) > 3f) { float bs = 0, bd = 1e9f; for (float q = 0; q <= 1f; q += 0.002f) { var cq = MarsTerrain.CanyonPoint(q); float dd = (cq - new Vector2(p.x, p.z)).sqrMagnitude; if (dd < bd) { bd = dd; bs = q; } } var cpt = MarsTerrain.CanyonPoint(bs + (nm == "a" ? -0.012f : 0.012f)); stand = MarsWorld.G(cpt.x, cpt.y, 0.1f); } // on the canyon floor, not in its walls
                        for (int f = 0; f < 10; f++) { pl.Teleport(stand, 0); pl.LookAt(p + Vector3.up * 0.4f); yield return null; }
                        yield return Shot(dir, "sample_" + k + nm + "_" + a.name, 1.2f);
                    }
                }
            }
            Camera Cam2(Vector3 eye, Vector3 at) { var c = new GameObject("TestCam2").AddComponent<Camera>(); c.depth = 50; c.fieldOfView = 40; c.nearClipPlane = 0.02f; c.transform.position = eye; c.transform.LookAt(at); return c; }
            if (Greenhouse.I)
            {
                st.StartCoroutine("EnterGreenhouse"); yield return new WaitForSeconds(3f);
                var mw = GameObject.Find("MeltWindow");
                Debug.Log("STAND melt window " + (mw ? mw.transform.position.ToString("F2") : "none"));
                if (mw)
                {
                    var mf = mw.transform.parent; var c0 = mw.transform.TransformPoint(new Vector3(-0.465f, -0.12f, 0.1f));
                    foreach (var r in mw.GetComponentsInChildren<Renderer>()) { c0 = r.bounds.center; break; }
                    var fwd = mf.TransformDirection(Vector3.forward).normalized;
                    pl.Teleport(c0 + fwd * 1.5f - Vector3.up * 0.9f, 0); pl.LookAt(c0);
                    var cam = Cam2(c0 + fwd * 0.75f + Vector3.up * 0.15f, c0); yield return Shot(dir, "m_melt_close", 0.8f);
                    cam.transform.position = c0 + fwd * 1.8f + mf.right * 0.8f + Vector3.up * 0.5f; cam.transform.LookAt(c0); yield return Shot(dir, "m_melt_far", 0.3f);
                    Destroy(cam.gameObject);
                }
            }
            if (MarsWorld.Mine && MarsWorld.IceBin)
            {
                st.StartCoroutine("EnterMine"); yield return new WaitForSeconds(3f);
                var bin = MarsWorld.IceBin.transform; var dr = bin.parent;
                var hitch = bin.position + dr.forward * 1.0f + Vector3.up * 0.3f;
                if (pl.HelmetLamp) { pl.HelmetLamp.intensity = 4f; pl.HelmetLamp.range = 16f; }
                pl.Teleport(hitch - dr.right * 2.5f, 0); pl.LookAt(hitch);
                var cam = Cam2(hitch - dr.right * 2.2f + dr.forward * 0.3f + Vector3.up * 0.9f, hitch);
                var lt = new GameObject("TestLight").AddComponent<Light>(); lt.type = LightType.Point; lt.range = 8; lt.intensity = 3; lt.transform.position = cam.transform.position + Vector3.up * 0.5f;
                yield return Shot(dir, "t_trailer_side", 0.8f);
                cam.transform.position = hitch - dr.forward * 2.6f + dr.right * 1.2f + Vector3.up * 1.6f; cam.transform.LookAt(hitch); yield return Shot(dir, "t_trailer_back", 0.3f);
                cam.transform.position = hitch - dr.right * 0.9f + Vector3.up * 0.5f; cam.transform.LookAt(hitch - Vector3.up * 0.05f); yield return Shot(dir, "t_trailer_hitch", 0.3f);
                Destroy(cam.gameObject);
            }
            Debug.Log("STAND all done");
        }

        IEnumerator D9Shot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; Guide.AutoClose = true; AtlasCard.SkipForTests = true; // the test clicks through NOVA's messages
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            var pl = Game.Player; var st = Game.Story; var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            // 1. MOXIE and the charger
            if (ChargePad.I && MarsWorld.MoxieCrate)
            {
                var pad = ChargePad.I.transform.position; var mx = MarsWorld.MoxieCrate.transform.position;
                Debug.Log($"D9 moxie-charger {Vector3.Distance(new Vector3(pad.x, 0, pad.z), new Vector3(mx.x, 0, mx.z)):F1} m, water-charger {(MarsWorld.WaterCrate ? Vector3.Distance(pad, MarsWorld.WaterCrate.transform.position) : -1):F1} m");
                var mid = (pad + mx) / 2; var eye = mid + (mx - pad).normalized * 4f + Vector3.Cross(Vector3.up, (mx - pad).normalized) * 16f; eye = MarsWorld.G(eye.x, eye.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(eye, 0); pl.LookAt(mid + Vector3.up * 0.8f); yield return null; }
                yield return Shot(dir, "a_moxie_charger", 0.6f);
            }
            // 2. inside: the table, then the chili in the food machine, then out through the door
            var enter = st.GetType().GetMethod("EnterBunker", bf); var exit = st.GetType().GetMethod("ExitBunker", bf);
            yield return st.StartCoroutine((IEnumerator)enter.Invoke(st, null)); yield return new WaitForSeconds(0.5f);
            Game.Sky.Apply(); MarsWorld.SetPower(1); Game.Sky.Apply();
            {
                C_Seat seat = null; foreach (var s0 in FindObjectsByType<C_Seat>(FindObjectsSortMode.None)) { var l0 = s0.GetComponent<Interactable>(); if (l0 && l0.Label.Contains("TABLE")) { seat = s0; break; } }
                if (seat)
                {
                    var sx = seat.transform; for (int k = 0; k < 10; k++) { pl.Teleport(sx.position + sx.forward * 1.3f, sx.eulerAngles.y + 180); yield return null; }
                    PlayerController.ThirdPerson = true; yield return new WaitForSeconds(0.8f); seat.GetComponent<Interactable>().OnUse?.Invoke();
                    var side = new GameObject("SideCam").AddComponent<Camera>(); side.depth = 50; side.fieldOfView = 50; side.nearClipPlane = 0.05f;
                    side.transform.position = sx.position + sx.right * 2.3f + sx.forward * 0.7f + Vector3.up * 1.1f; side.transform.LookAt(sx.position + Vector3.up * 0.6f + sx.forward * 0.3f);
                    yield return Shot(dir, "b_table_side", 2.5f);
                    side.transform.position = sx.position + sx.forward * -1.6f + sx.right * 0.8f + Vector3.up * 1.7f; side.transform.LookAt(sx.position + Vector3.up * 0.7f + sx.forward * 0.6f);
                    yield return Shot(dir, "b_table_back", 0.3f);
                    Destroy(side.gameObject); seat.GetComponent<Interactable>().OnUse?.Invoke(); yield return new WaitForSeconds(1.5f);
                    PlayerController.ThirdPerson = false;
                }
            }
            {
                var suit = Game.Suit;
                suit.Add(new Item("POTATO", "Mars potatoes", "potato", new Color(0.8f, 0.6f, 0.3f), false, 4, true));
                suit.Add(new Item("CHILI", "Mars chili peppers", "chili", Greenhouse.ChiliColor, false, 4, true));
                st.GetType().GetMethod("UseFoodMachine", bf).Invoke(st, null);
                Debug.Log($"D9 chili first: chili left {suit.CountOf("CHILI")}, potatoes {suit.CountOf("POTATO")}");
                yield return new WaitForSeconds(7.5f);
                var tray = MarsWorld.Plate.transform; var eye = tray.position + tray.forward * 1.1f + Vector3.up * 0.5f;
                var cam = new GameObject("TrayCam").AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 45; cam.nearClipPlane = 0.05f;
                cam.transform.position = eye; cam.transform.LookAt(tray.position + Vector3.up * 0.1f);
                Debug.Log($"D9 tray label '{MarsWorld.Plate.Label}' sauce {(tray.Find("Sauce") ? tray.Find("Sauce").gameObject.activeSelf : false)} food {tray.Find("Food").gameObject.activeSelf}");
                yield return Shot(dir, "c_chili_tray", 0.4f);
                Destroy(cam.gameObject);
            }
            {
                float t0 = Time.time; st.StartCoroutine((IEnumerator)exit.Invoke(st, null));
                yield return Shot(dir, "d_exit_a", 0.45f);
                float t = 0; while (pl.Frozen && t < 10) { t += Time.deltaTime; yield return null; }
                Debug.Log($"D9 exit took {Time.time - t0:F2} s, player at {pl.transform.position:F1}, outside spot {MarsWorld.BunkerOutside:F1}");
                yield return Shot(dir, "d_exit_b", 0.3f);
            }
            // 3. the parts on the rover (no smoke), then the crane: the question, the lift, and the crane moving away
            var rv = MarsWorld.TheRover; var mLoad = st.GetType().GetMethod("LoadPart", bf);
            if (rv && mLoad != null)
            {
                for (int i = 0; i < MarsWorld.Parts.Length; i++)
                {
                    var p = MarsWorld.Parts[i]; p.Found = true; p.Go.SetActive(true);
                    var pp = p.Go.transform.position; rv.Park(MarsWorld.G(pp.x + 5f, pp.z + 1f, 0f), 0); yield return null; yield return null;
                    mLoad.Invoke(st, new object[] { p }); yield return new WaitForSeconds(1.8f);
                }
                int smoke = 0; foreach (var ps in rv.GetComponentsInChildren<ParticleSystem>()) if (ps.name.Contains("Smoke")) smoke++;
                Debug.Log("D9 smoke on the rover: " + smoke);
                var rk = MarsWorld.Rocket; var toBase = MarsWorld.G(MarsWorld.BunkerXZ) - rk.position; toBase.y = 0; toBase.Normalize();
                var park = rk.position + toBase * 14f; park = MarsWorld.G(park.x, park.z, 0f);
                rv.Park(park, Quaternion.LookRotation(Vector3.Cross(Vector3.up, toBase)).eulerAngles.y); yield return null;
                var eye = park + Vector3.Cross(Vector3.up, toBase) * 2f + toBase * 9f; eye = MarsWorld.G(eye.x, eye.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(eye, 0); pl.LookAt(rv.transform.position + Vector3.up * 1.5f); yield return null; }
                yield return Shot(dir, "e_rover_loaded", 1.5f);
                var wide = rk.position + toBase * 34f + Vector3.Cross(Vector3.up, toBase) * 10f; wide = MarsWorld.G(wide.x, wide.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(wide, 0); pl.LookAt(rk.position + Vector3.up * 8f); yield return null; }
                var crane0 = MarsWorld.CraneMast ? MarsWorld.CraneMast.position : Vector3.zero;
                Quiz.AutoAnswer = true; st.StartCoroutine("InstallParts"); // (test: each question answers itself after about a second)
                yield return Shot(dir, "f_crane_question", 0.9f);
                yield return Shot(dir, "f_crane_lift", 4.5f);
                var busyF = st.GetType().GetField("busy", bf); var hzF = st.GetType().GetField("Hazard");
                float tw = 0; while (tw < 40) { tw += Time.deltaTime; int inst = 0; foreach (var p in MarsWorld.Parts) if (p.Installed) inst++; if (inst == MarsWorld.Parts.Length) break; yield return null; }
                yield return Shot(dir, "g_crane_last_lift", 3f);
                tw = 0; while (tw < 30 && (bool)busyF.GetValue(st)) { tw += Time.deltaTime; yield return null; } // the last lift, then the crane moves away (busy until it is done)
                Debug.Log($"D9 crane wait {tw:F1} s");
                for (int k = 0; k < 6; k++) { yield return Shot(dir, "g_crane_away_" + k, 1.4f); }
                Debug.Log($"D9 crane moved {Vector3.Distance(crane0, MarsWorld.CraneMast ? MarsWorld.CraneMast.position : Vector3.zero):F1} m");
                for (int f = 0; f < 10; f++) { pl.Teleport(wide, 0); pl.LookAt(rk.position + Vector3.up * 8f); yield return null; }
                yield return Shot(dir, "g_crane_end", 0.5f);
                {   // the MISSION CONTROL RADIO MAST (mission 8), built here next to you for a picture
                    var mast = new GameObject("TestMast"); var mp = wide + Vector3.Cross(Vector3.up, toBase) * 8f; mast.transform.position = MarsWorld.G(mp.x, mp.z, 0f);
                    st.GetType().GetMethod("BuildRoadSign", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { mast.transform });
                    var me = mast.transform.position + toBase * 11f + Vector3.up * 1.6f; for (int f = 0; f < 10; f++) { pl.Teleport(MarsWorld.G(me.x, me.z, 0.1f), 0); pl.LookAt(mast.transform.position + Vector3.up * 4f); yield return null; }
                    yield return Shot(dir, "h_radio_mast", 1.0f);
                }
            }
            Application.Quit();
        }

        IEnumerator ShelterShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; Guide.AutoClose = true; // the test clicks through NOVA's messages
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1f);
            var pl = Game.Player;
            MarsWorld.SetSurface(false); MarsWorld.Interior.SetActive(true);
            Game.Sky.Mode = SkyMode.Interior; MarsWorld.SetPower(0); Game.Sky.Apply();
            float[] yaws = { 0f, 40f, -40f };
            for (int i = 0; i < yaws.Length; i++) { pl.Teleport(MarsWorld.InteriorSpawn, MarsWorld.InteriorYaw + yaws[i], 5f); yield return Shot(dir, $"off_{i}", 1.0f); }
            MarsWorld.SetPower(1); Game.Sky.Apply();
            for (int i = 0; i < yaws.Length; i++) { pl.Teleport(MarsWorld.InteriorSpawn, MarsWorld.InteriorYaw + yaws[i], 5f); yield return Shot(dir, $"on_{i}", 1.0f); }
            Application.Quit();
        }

        /// <summary>Pictures of the Dec 6 features with the HUD visible: NOVA box, night planner, controls, stamina, chair, night lamp, rover HUD.</summary>
        IEnumerator FeatShot(string dir)
        {
            Directory.CreateDirectory(dir);
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(2f);
            var pl = Game.Player; var hud = FindAnyObjectByType<Hud>();
            int big = 0; foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (tr.name.Contains("SF_Rocks")) big++;
            Debug.Log("FEAT bigrocks " + big);
            yield return Shot(dir, "f_hud", 0.5f);
            if (hud) { hud.Say("This is PERSEVERANCE, a real NASA rover on Mars since 2021!"); yield return Shot(dir, "f_nova_box", 1.5f); }
            if (Computers.I) { Computers.I.OpenPower(); yield return Shot(dir, "f_planner", 1.2f); Computers.I.Close(); yield return new WaitForSeconds(0.5f); }
            var scr = FindAnyObjectByType<Screens>();
            if (scr) { scr.ShowControls(true); yield return Shot(dir, "f_controls", 1.0f); scr.ShowControls(false); yield return new WaitForSeconds(0.5f); }
            MarsWorld.SetSurface(false); MarsWorld.Interior.SetActive(true); yield return null;
            var seats = FindObjectsByType<C_Seat>(FindObjectsSortMode.None);
            Debug.Log("FEAT seats " + seats.Length);
            if (seats.Length > 0)
            {
                var st = seats[0].transform; foreach (var s0 in seats) { var l0 = s0.GetComponent<Interactable>(); if (l0 && l0.Label.Contains("TABLE")) { st = s0.transform; break; } } var sp = st.position + st.forward * 1.2f;
                for (int k = 0; k < 10; k++) { pl.Teleport(sp, st.eulerAngles.y + 180); pl.LookAt(st.position + Vector3.up * 0.5f); yield return null; }
                var it = st.GetComponent<Interactable>(); PlayerController.ThirdPerson = true; yield return new WaitForSeconds(1f); it.OnUse?.Invoke();
                var side = new GameObject("SideCam").AddComponent<Camera>(); side.depth = 50; side.fieldOfView = 50; side.nearClipPlane = 0.05f;
                side.transform.position = st.position + st.right * 2.3f + st.forward * 0.6f + Vector3.up * 1.1f; side.transform.LookAt(st.position + Vector3.up * 0.6f + st.forward * 0.2f);
                yield return Shot(dir, "f_sit_side_a", 0.5f); yield return Shot(dir, "f_sit_side_b", 0.6f);
                yield return new WaitForSeconds(2f); yield return Shot(dir, "f_sit_side_c", 0.1f);
                { var rg = pl.GetComponentInChildren<AstroRig>(true); var hb = rg ? rg.HipsBone : null;
                  Debug.Log("FEAT table seat " + it.Label + " current " + (C_Seat.Current ? C_Seat.Current.GetComponent<Interactable>().Label : "none") + " chair " + st.position.ToString("F2") + " player " + pl.transform.position.ToString("F2") + " hips " + (hb ? hb.position.ToString("F2") : "-") + " rig active " + (rg && rg.isActiveAndEnabled) + " seated " + (rg && rg.Seated)); }
                side.transform.position = st.position + st.forward * 2.4f + Vector3.up * 1.2f; side.transform.LookAt(st.position + Vector3.up * 0.6f);
                yield return Shot(dir, "f_sit_front", 0.3f);
                Destroy(side.gameObject); PlayerController.ThirdPerson = false; yield return null;
                Debug.Log("FEAT seated " + (C_Seat.Current != null));
                yield return Shot(dir, "f_sit_fp", 0.3f);
                PlayerController.ThirdPerson = true; yield return Shot(dir, "f_sit_tp", 1.5f);
                it.OnUse?.Invoke(); yield return new WaitForSeconds(2.5f); PlayerController.ThirdPerson = false;
                Debug.Log("FEAT stood " + (C_Seat.Current == null));
                // the bug the player hit: sit in the back view, stand up in FIRST person, back view again -> must stand, not float sitting
                PlayerController.ThirdPerson = true; yield return new WaitForSeconds(0.5f); it.OnUse?.Invoke(); yield return new WaitForSeconds(2.5f);
                PlayerController.ThirdPerson = false; yield return new WaitForSeconds(0.3f); it.OnUse?.Invoke(); yield return new WaitForSeconds(1.5f);
                PlayerController.ThirdPerson = true; yield return new WaitForSeconds(0.5f);
                { var rg = pl.GetComponentInChildren<AstroRig>(true); Debug.Log("FEAT fp-standup seat " + (C_Seat.Current != null) + " rigSeated " + (rg && rg.Seated)); }
                yield return Shot(dir, "f_after_fp_stand", 0.5f);
                // eating while standing: arms only, legs straight
                AstroRig.PlayOnPlayer("Eating"); yield return Shot(dir, "f_eat_stand_a", 0.8f); yield return Shot(dir, "f_eat_stand_b", 1.2f);
                PlayerController.ThirdPerson = false;
            }
            foreach (var se in seats) { var si = se.GetComponent<Interactable>(); if (si == null || !(si.Label.Contains("NAVIGATION") || si.Label.Contains("WEATHER"))) continue;
                var t2 = se.transform; for (int k = 0; k < 6; k++) { pl.Teleport(t2.position + t2.forward * -1.0f, t2.eulerAngles.y); yield return null; }
                PlayerController.ThirdPerson = true; si.OnUse?.Invoke(); yield return new WaitForSeconds(3f);
                { var rg = pl.GetComponentInChildren<AstroRig>(); var hb = rg ? rg.HipsBone : null; Debug.Log("FEAT seat " + si.Label + " chair " + t2.position.ToString("F2") + " hips " + (hb ? hb.position.ToString("F2") : "-") + " player " + pl.transform.position.ToString("F2")); }
                var sc = new GameObject("SideCam2").AddComponent<Camera>(); sc.depth = 50; sc.fieldOfView = 55; sc.nearClipPlane = 0.05f;
                var eye = t2.position + Vector3.up * 1.3f; var side = t2.right; if (Physics.Raycast(eye, (t2.right * 2.2f - t2.forward * 0.6f).normalized, 2.4f)) side = -t2.right;
                sc.transform.position = eye + side * 2.2f - t2.forward * 0.6f; sc.transform.LookAt(t2.position + Vector3.up * 0.6f + t2.forward * 0.3f);
                yield return Shot(dir, si.Label.Contains("NAV") ? "f_sit_nav" : "f_sit_weather", 0.3f); Destroy(sc.gameObject);
                si.OnUse?.Invoke(); yield return new WaitForSeconds(2f); PlayerController.ThirdPerson = false; }
            MarsWorld.Interior.SetActive(false); MarsWorld.SetSurface(true); yield return null;
            { var door = MarsWorld.BunkerDoorPanel; var front = door.position + door.forward * 9f; front.y = MarsTerrain.H(front.x, front.z) + 0.1f;
              float tod = Game.Sky.TimeOfDay; Game.Sky.TimeOfDay = 0.97f;
              for (int k = 0; k < 10; k++) { pl.Teleport(front, door.eulerAngles.y); yield return null; }
              yield return Shot(dir, "f_night_fp", 1.5f);
              PlayerController.ThirdPerson = true; yield return Shot(dir, "f_night_tp", 1.5f); PlayerController.ThirdPerson = false;
              Game.Sky.TimeOfDay = tod; }
            var rv = MarsWorld.TheRover;
            if (rv) { var rp = rv.transform.position - rv.transform.right * 3f; for (int k = 0; k < 5; k++) { pl.Teleport(rp, 0); yield return null; }
                rv.Battery = 0; rv.Use.enabled = true; rv.Enter(); yield return Shot(dir, "f_rover_hud", 2.5f);
                Debug.Log("FEAT crawling " + rv.Crawling); rv.Exit(); yield return null; }
            Debug.Log("FEAT done");
            Application.Quit();
        }

        /// <summary>The rocket on the pad: empty (hologram), then after each part is installed; front and close-up of the engine end.</summary>
        IEnumerator RocketShot(string dir)
        {
            Directory.CreateDirectory(dir);
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            var pl = Game.Player; var rk = MarsWorld.Rocket; if (!rk) { Application.Quit(); yield break; }
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            IEnumerator Look(string n, float dist, float lookUp)
            {
                var toBase = MarsWorld.G(MarsWorld.BunkerXZ) - rk.position; toBase.y = 0; toBase.Normalize();
                var at = rk.position + toBase * dist; at = MarsWorld.G(at.x, at.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(rk.position + Vector3.up * lookUp); yield return null; }
                yield return Shot(dir, n, 0.4f);
            }
            yield return Look("r0_empty", 30f, 11f);
            for (int i = 0; i < MarsWorld.Parts.Length; i++)
            {
                var p = MarsWorld.Parts[i]; p.Found = true;
                { var toBase = MarsWorld.G(MarsWorld.BunkerXZ) - rk.position; toBase.y = 0; toBase.Normalize(); var at = rk.position + toBase * 16f; at = MarsWorld.G(at.x, at.z, 0.1f);
                  for (int f = 0; f < 5; f++) { pl.Teleport(at, 0); pl.LookAt(rk.position + Vector3.up * 4f); yield return null; } }
                Game.Story.StartCoroutine("InstallParts"); yield return new WaitForSeconds(0.55f);
                yield return Shot(dir, "r" + (i + 1) + "_flying", 0f); yield return new WaitForSeconds(2.5f);
                yield return Look("r" + (i + 1) + "_built", 30f, 11f);
                if (i == 0) yield return Look("r1_engine_close", 12f, 2.5f);
            }
            Application.Quit();
        }

        /// <summary>Pictures of the Dec 8 features: NOVA pop-ups, ladder, lander charger, rover + crane, ice drill robot, flight home.</summary>
        /// <summary>Test pictures: an astronaut RUNS past (the Mars run: one foot after the other, long floating strides).</summary>
        IEnumerator RunShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true;
            { float t = 0; while ((NovaTalk.Open || !Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1f);
            var pl = Game.Player; var f = Vector3.forward; var side = Vector3.right;
            var open = MarsWorld.G(62f, 34f, 0.1f); pl.Teleport(open, 0); yield return null; // open ground, nothing in the way
            var start = open + f * 6f - side * 6f;
            var go = AstroRig.Spawn(MarsWorld.G(start.x, start.z, 0f), Quaternion.LookRotation(side).eulerAngles.y, 1.8f, null);
            var rig = go.GetComponent<AstroRig>(); rig.Walk = 1; rig.Run = 1; rig.Speed = 4.5f; rig.Dust = 1f; // the after-storm look
            var eye = pl.transform.position;
            float x = 0; int k = 0; float next = 1.2f;
            while (x < 12f)
            {
                x += Time.deltaTime * 4.5f; var p = start + side * x; go.transform.position = MarsWorld.G(p.x, p.z, 0f);
                pl.Teleport(eye, 0); pl.LookAt(go.transform.position + Vector3.up * 0.9f);
                if (x > next && k < 8) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "r" + k + ".png")); k++; next += 0.45f; }
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Test pictures for the Dec 8 fixes: the airlock inside the shelter model, the shelter socket, the ice drill in the mine.</summary>
        IEnumerator FixShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true;
            { float t = 0; while ((NovaTalk.Open || !Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            var pl = Game.Player; var lk = MarsWorld.Vestibule;
            if (lk)
            {
                var at = lk.TransformPoint(new Vector3(0, .06f, 1.4f));
                for (int f = 0; f < 10; f++) { pl.Teleport(at, MarsWorld.BunkerOutsideYaw + 180); pl.LookAt(lk.TransformPoint(new Vector3(0, 1.4f, -2f))); yield return null; }
                yield return Shot(dir, "f1_airlock_back", 0.5f);
                pl.LookAt(lk.TransformPoint(new Vector3(1.6f, 2.6f, 0.6f))); yield return Shot(dir, "f1b_airlock_up", 0.3f);
                pl.LookAt(lk.TransformPoint(new Vector3(0, 1.3f, 5f))); yield return Shot(dir, "f1c_airlock_door", 0.3f);
                var o = lk.TransformPoint(new Vector3(-3f, 0, 11f)); o = MarsWorld.G(o.x, o.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(o, 0); pl.LookAt(lk.TransformPoint(new Vector3(1.5f, 1f, 4.5f))); yield return null; }
                yield return Shot(dir, "f2_shelter_socket", 0.5f);
                var o2 = lk.TransformPoint(new Vector3(7.5f, 0, 5.5f)); o2 = MarsWorld.G(o2.x, o2.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(o2, 0); pl.LookAt(lk.TransformPoint(new Vector3(2.5f, 0.8f, 5.5f))); yield return null; }
                yield return Shot(dir, "f2b_socket_side", 0.4f);
                var o3 = lk.TransformPoint(new Vector3(-7f, 0, -5f)); o3 = MarsWorld.G(o3.x, o3.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(o3 + Vector3.up * 2f, 0); pl.LookAt(lk.TransformPoint(new Vector3(0, 2f, 1f))); yield return null; }
                yield return Shot(dir, "f2c_mound_back", 0.4f);
            }
            if (MarsWorld.Mine && IceDrillBot.I)
            {
                Game.Story.StartCoroutine("EnterMine"); yield return new WaitForSeconds(3f); // the real way down (the story then knows you are underground)
                int cores = 0; IceDrillBot.OnCore = () => cores++; IceDrillBot.CanWork = () => true;
                var bot = IceDrillBot.I.transform; var back = MarsWorld.MineSpawn - bot.position; back.y = 0; back.Normalize();
                float y0 = bot.position.y;
                pl.Teleport(MarsWorld.MineSpawn, MarsWorld.MineSpawnYaw); pl.LookAt(MarsWorld.MineSpawn + Vector3.forward * 6f + Vector3.left * 2f);
                yield return Shot(dir, "f3_tunnel_walls", 1.0f);
                pl.LookAt(MarsWorld.MineSpawn + Vector3.forward * 6f + Vector3.right * 2f); yield return Shot(dir, "f3b_tunnel_walls", 0.4f);
                if (pl.HelmetLamp) { pl.HelmetLamp.intensity = 4f; pl.HelmetLamp.range = 16f; }
                for (int k = 0; k < 10; k++)
                {
                    Time.timeScale = 1;
                    var bp = bot.position; var mo = MarsWorld.Mine.transform.position; float wz = bp.z - 4.5f; var want = new Vector3(mo.x + MarsWorld.IceTunnelCentre(wz - mo.z), bp.y + 0.05f, wz); // on the tunnel centre line, behind the drill
                    pl.Teleport(want, 0); pl.LookAt(bp + Vector3.up * 0.4f);
                    yield return Shot(dir, "f4_drill_" + k, k == 0 ? 1.0f : 2.6f);
                    Debug.Log($"FIXSHOT drill y {bot.position.y - y0:F2} pos {bot.position:F1}");
                }
                Debug.Log("FIXSHOT ice cores " + cores);
            }
            Application.Quit();
        }

        IEnumerator NewShot(string dir)
        {
            Directory.CreateDirectory(dir);
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            { float t = 0; while (!NovaTalk.Open && t < 25) { t += Time.unscaledDeltaTime; yield return null; } }
            if (NovaTalk.Open) { yield return new WaitForSecondsRealtime(1.0f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "n0_welcome.png")); yield return null; }
            NovaTalk.AutoNext = true;
            { float t = 0; while ((NovaTalk.Open || !Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(1.5f);
            NovaTalk.AutoNext = false;
            var pl = Game.Player; var st = Game.Story;
            {   // the mission briefing pop-up
                var m = st.GetType().GetMethod("Brief", bf);
                if (m != null) { st.StartCoroutine((IEnumerator)m.Invoke(st, new object[] { new[] { "Test: NOVA tells you the jobs." } })); yield return new WaitForSecondsRealtime(1.2f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "n0b_brief.png")); yield return null; NovaTalk.AutoNext = true; float t = 0; while (NovaTalk.Open && t < 30) { t += Time.unscaledDeltaTime; yield return null; } }
                else Debug.Log("NEWSHOT no Brief method");
            }
            if (Game.Bot && pl)
            {   // NOVA (the 3D model) floating in the world, close up
                var bot = Game.Bot; var e = pl.transform.position + Vector3.up * 1.6f; var f = pl.transform.forward; f.y = 0; f.Normalize();
                var at = e + f * 2.2f; bot.Teleport(at); bot.Lead = at; bot.LookTarget = pl.transform;
                for (int k = 0; k < 40; k++) { pl.LookAt(bot.Body.position); yield return null; }
                bot.Talk(3f); yield return Shot(dir, "n0c_nova", 0.6f);
                bot.Celebrate(); yield return Shot(dir, "n0d_nova_wave", 0.5f);
                bot.Lead = null; bot.LookTarget = null;
            }
            var lp = LanderPower.I; var rig = lp ? lp.GetComponent<D_LanderRig>() : null;
            if (rig && rig.Ladder)
            {
                var c = Util.Bounds(rig.Ladder.gameObject).center; var outD = rig.OutW; outD.y = 0; outD.Normalize(); var side = Vector3.Cross(Vector3.up, outD);
                var at = c + outD * 7f + side * 4f; at = MarsWorld.G(at.x, at.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(c); yield return null; }
                yield return Shot(dir, "n1_ladder", 0.5f);
                at = c + side * 6f + outD * 0.5f; at = MarsWorld.G(at.x, at.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(c); yield return null; }
                yield return Shot(dir, "n1b_ladder_side", 0.4f);
                Debug.Log("NEWSHOT ladder active " + rig.Ladder.gameObject.activeInHierarchy + " children " + rig.Ladder.childCount);
            }
            else Debug.Log("NEWSHOT no lander rig");
            if (lp && ChargePad.I)
            {
                var a = lp.OutletPoint; var b = ChargePad.I.Spot; var mid = (a + b) * 0.5f; var d = b - a; d.y = 0; var perp = Vector3.Cross(Vector3.up, d.normalized);
                var at = mid + perp * (d.magnitude * 0.9f + 6f); at = MarsWorld.G(at.x, at.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(mid); yield return null; }
                yield return Shot(dir, "n2_lander_charger", 0.5f);
                Debug.Log($"NEWSHOT outlet {a:F1} pad {b:F1} dist {d.magnitude:0.0} lander {lp.transform.position:F1}");
            }
            {   // the shelter entrance model: closed, then the doors sliding open
                var door = MarsWorld.BunkerDoorPanel; var front = door.position + door.forward * 9f + door.right * 2.5f; front = MarsWorld.G(front.x, front.z, 0.1f);
                for (int f = 0; f < 10; f++) { pl.Teleport(front, 0); pl.LookAt(door.position + Vector3.up * 0.8f); yield return null; }
                yield return Shot(dir, "n8_shelter", 0.5f);
                StartCoroutine(door.GetComponent<SlideDoor>().Move(true)); yield return Shot(dir, "n8b_shelter_open", 0.6f);
            }
            {   // parts: the rover loads them, drives to the pad, the crane lifts them in
                var rv = MarsWorld.TheRover; var mLoad = st.GetType().GetMethod("LoadPart", bf);
                if (rv && mLoad != null)
                {
                    for (int i = 0; i < MarsWorld.Parts.Length; i++)
                    {
                        var p = MarsWorld.Parts[i]; p.Found = true; p.Go.SetActive(true);
                        var pp = p.Go.transform.position; var rp = MarsWorld.G(pp.x + 5f, pp.z + 1f, 0f);
                        rv.Park(rp, 0); yield return null; yield return null;
                        if (i == 0) { var at = MarsWorld.G(pp.x - 4f, pp.z - 6f, 0.1f); for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(pp + Vector3.up); yield return null; } yield return Shot(dir, "n3_part_on_ground", 0.4f); }
                        mLoad.Invoke(st, new object[] { p }); yield return new WaitForSeconds(1.8f);
                        Debug.Log($"NEWSHOT part {p.Id} loaded {p.Loaded} size {Util.Bounds(p.Go).size:F2}");
                    }
                    var rk = MarsWorld.Rocket; var toBase = MarsWorld.G(MarsWorld.BunkerXZ) - rk.position; toBase.y = 0; toBase.Normalize();
                    var park = rk.position + toBase * 14f; park = MarsWorld.G(park.x, park.z, 0f);
                    rv.Park(park, Quaternion.LookRotation(Vector3.Cross(Vector3.up, toBase)).eulerAngles.y); yield return null;
                    var eye = park + Vector3.Cross(Vector3.up, toBase) * 2f + toBase * 9f; eye = MarsWorld.G(eye.x, eye.z, 0.1f);
                    for (int f = 0; f < 10; f++) { pl.Teleport(eye, 0); pl.LookAt(rv.transform.position + Vector3.up * 1.5f); yield return null; }
                    yield return Shot(dir, "n4_rover_loaded", 0.5f);
                    var wide = rk.position + toBase * 34f + Vector3.Cross(Vector3.up, toBase) * 10f; wide = MarsWorld.G(wide.x, wide.z, 0.1f);
                    for (int f = 0; f < 10; f++) { pl.Teleport(wide, 0); pl.LookAt(rk.position + Vector3.up * 8f); yield return null; }
                    st.StartCoroutine("InstallParts");
                    yield return Shot(dir, "n5a_crane", 1.6f); yield return Shot(dir, "n5b_crane", 1.8f); yield return Shot(dir, "n5c_crane", 1.6f);
                    yield return new WaitForSeconds(14f); yield return Shot(dir, "n5d_built", 0.2f);
                    int inst = 0; foreach (var p in MarsWorld.Parts) if (p.Installed) inst++; Debug.Log("NEWSHOT installed " + inst);
                }
                else Debug.Log("NEWSHOT no rover or LoadPart");
            }
            if (MarsWorld.Mine && IceDrillBot.I)
            {   // the ice mine: the robot drill scans, drives, drills, the ice pops into the trailer
                MarsWorld.SetSurface(false); MarsWorld.Mine.SetActive(true);
                Game.Sky.Mode = SkyMode.Interior; Game.Sky.InteriorBright = 0.9f; Game.Sky.Apply();
                int cores = 0; IceDrillBot.OnCore = () => cores++; IceDrillBot.CanWork = () => true;
                var bot = IceDrillBot.I.transform; var back = MarsWorld.MineSpawn - bot.position; back.y = 0; back.Normalize();
                var at = bot.position + back * 6f; at.y = MarsWorld.MineSpawn.y;
                for (int f = 0; f < 10; f++) { pl.Teleport(at, 0); pl.LookAt(bot.position + Vector3.up * 0.6f); yield return null; }
                if (pl.HelmetLamp) { pl.HelmetLamp.intensity = 4f; pl.HelmetLamp.range = 16f; }
                for (int k = 0; k < 8; k++)
                {
                    MarsWorld.SetSurface(false); MarsWorld.Mine.SetActive(true); Game.Sky.Mode = SkyMode.Interior; Game.Sky.InteriorBright = 0.9f; Game.Sky.Apply(); Time.timeScale = 1;
                    var bp = bot.position; var want = bp + back * 5f + Vector3.Cross(Vector3.up, back) * 1.2f; want.y = MarsWorld.MineSpawn.y;
                    pl.Teleport(want, 0); pl.LookAt(bp + Vector3.up * 0.6f);
                    yield return Shot(dir, "n6_drill_" + k, k == 0 ? 1.0f : 3.0f);
                }
                Debug.Log("NEWSHOT ice cores " + cores);
                MarsWorld.Mine.SetActive(false); MarsWorld.SetSurface(true); Game.Sky.Mode = SkyMode.Surface; Game.Sky.Apply();
            }
            else Debug.Log("NEWSHOT no mine or drill bot");
            if (Greenhouse.I)
            {   // the plantation with the new plant models, fully grown
                var gh = Greenhouse.I; st.StartCoroutine("EnterGreenhouse"); yield return new WaitForSeconds(2.5f);
                gh.ShowGrown(); var fw = Quaternion.Euler(0, gh.SpawnYaw, 0) * Vector3.forward; var rt = Quaternion.Euler(0, gh.SpawnYaw, 0) * Vector3.right;
                pl.Teleport(gh.Spawn, gh.SpawnYaw); pl.LookAt(gh.Spawn + fw * 3f - Vector3.up * 0.9f); yield return Shot(dir, "n9_plants", 0.6f);
                pl.LookAt(gh.Spawn + rt * 2f + fw * 1.5f - Vector3.up * 1.1f); yield return Shot(dir, "n9b_plants", 0.4f);
                pl.LookAt(gh.Spawn - rt * 2f + fw * 1.5f - Vector3.up * 1.1f); yield return Shot(dir, "n9c_plants", 0.4f);
            }
            if (SpaceSet.I)
            {   // the flight home: Earth lap, the service stage drops, entry, parachutes, splashdown
                var cam = new GameObject("TestCineCam").AddComponent<Camera>(); cam.depth = 60;
                pl.Cam.enabled = false; Game.Cam = cam; SpaceSet.I.Enter(cam);
                bool done = false; IEnumerator Run() { yield return SpaceSet.I.Ending(); done = true; }
                StartCoroutine(Run());
                for (int k = 0; k < 40 && !done; k++) yield return Shot(dir, "n7_home_" + k.ToString("00"), 1.4f);
                Debug.Log("NEWSHOT home done " + done);
            }
            Debug.Log("NEWSHOT done");
            Application.Quit();
        }

        /// <summary>Only the flight home (Earth lap, stage drop, entry, parachutes, splashdown): one picture a second.</summary>
        /// <summary>Clean pictures for the website: no screen boxes, the astronaut at the shelter gate, the rover in the canyon,
        /// the ice cave and the shelter room.</summary>
        IEnumerator SiteShot(string dir)
        {
            Directory.CreateDirectory(dir);
            NovaTalk.AutoNext = true; HudTour.AutoNext = true; NovaTalk.AutoNextDelay = 0.2f;
            { float t = 0, calm = 0; bool toured = false;
              while (t < 150 && calm < 2f) { t += Time.unscaledDeltaTime; if (HudTour.Running) toured = true; bool quiet = toured && Game.Player && !Game.Player.Frozen && !UIState.Cinematic && !NovaTalk.Open && !HudTour.Running; calm = quiet ? calm + Time.unscaledDeltaTime : 0; yield return null; } }
            var pl = Game.Player; PlayerController.ThirdPerson = true;
            IEnumerator Clean(string n, float wait) { yield return new WaitForSecondsRealtime(wait); foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false; yield return Shot(dir, n, 0.15f); foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = true; }
            // 1. the astronaut at the shelter gate, the base behind
            pl.Teleport(MarsWorld.BunkerOutside, MarsWorld.BunkerOutsideYaw + 180, 0); PlayerController.FakeOrbit = true;
            foreach (var y in new[] { 150f, 205f }) { PlayerController.FakeOrbitYaw = y; PlayerController.FakeOrbitPitch = 12f; yield return Clean("site_gate_" + (int)y, 1.0f); }
            foreach (var y in new[] { 0f, 120f, 240f }) { PlayerController.FakeOrbitYaw = y; PlayerController.FakeOrbitPitch = 50f; yield return Clean("site_gate_top" + (int)y, 0.8f); }
            PlayerController.FakeOrbit = false;
            // 2. the rover in the canyon
            var rv = MarsWorld.TheRover;
            if (rv) { var cp = MarsTerrain.CanyonPoint(0.46f); rv.Park(MarsWorld.G(cp.x, cp.y, 0.1f), 95); rv.Enter(); yield return Clean("site_rover_canyon", 2.5f); var cp2 = MarsTerrain.CanyonPoint(0.56f); rv.Park(MarsWorld.G(cp2.x, cp2.y, 0.1f), 80); yield return Clean("site_rover_canyon2", 2.0f); rv.Exit(); yield return new WaitForSecondsRealtime(1f); }
            // 3. the ice cave
            Game.Story.StartCoroutine("EnterMine"); yield return new WaitForSecondsRealtime(4f);
            NovaTalk.SkipAll = true; yield return new WaitForSecondsRealtime(0.5f); NovaTalk.SkipAll = false;
            { var mine = MarsWorld.Mine.transform; float cx = IceCave.CentreX; Vector3 M(float x, float z) => mine.TransformPoint(new Vector3(x, 0, z));
              pl.Teleport(M(cx, 40f) + Vector3.up * 0.2f, 0, 0); PlayerController.FakeOrbit = true;
              foreach (var y in new[] { 160f, 30f }) { PlayerController.FakeOrbitYaw = y; PlayerController.FakeOrbitPitch = 14f; yield return Clean("site_cave_" + (int)y, 1.0f); }
              PlayerController.FakeOrbit = false;
              pl.Teleport(M(cx - 1.5f, 34f) + Vector3.up * 0.2f, 0, 0); yield return new WaitForSecondsRealtime(0.3f); pl.LookAt(M(cx + 0.5f, 44f) + Vector3.up * 2.5f); PlayerController.ThirdPerson = false; yield return Clean("site_cave_arch", 1.0f); PlayerController.ThirdPerson = true; }
            // 4. the shelter room
            MarsWorld.SetSurface(false); MarsWorld.Interior.SetActive(true); Game.Sky.Mode = SkyMode.Interior; MarsWorld.SetPower(1); Game.Sky.Apply();
            pl.Teleport(MarsWorld.InteriorSpawn, MarsWorld.InteriorYaw, 0); PlayerController.FakeOrbit = true; PlayerController.FakeOrbitYaw = 160; PlayerController.FakeOrbitPitch = 15f;
            yield return Clean("site_shelter", 1.2f); PlayerController.FakeOrbit = false;
            Debug.Log("SITESHOT done"); Application.Quit();
        }

        /// <summary>Test: eating in the back view, a few arm poses, from the front and the side.</summary>
        IEnumerator EatShot(string dir)
        {
            Directory.CreateDirectory(dir); NovaTalk.AutoNext = true;
            { float t = 0; while ((NovaTalk.Open || !Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSecondsRealtime(2f);
            { var pp = Game.Player.transform.position + new Vector3(14, 0, -10); Game.Player.Teleport(MarsWorld.G(pp.x, pp.z, 0.1f), 200); } // open ground
            PlayerController.ThirdPerson = true; yield return new WaitForSeconds(0.8f);
            var poses = new (float fw, float dn, float tw)[] { (0.30f, 0.08f, 40), (0.26f, 0.12f, 40), (0.34f, 0.05f, 60), (0.28f, 0.10f, 0) };
            for (int i = 0; i < poses.Length; i++)
            {
                var p = poses[i]; AstroRig.EatReachFwd = p.fw; AstroRig.EatReachDown = p.dn; AstroRig.EatTwist = p.tw;
                PlayerController.FakeOrbit = true; PlayerController.FakeOrbitYaw = 155; PlayerController.FakeOrbitPitch = 6;
                AstroRig.PlayOnPlayer("Eating"); StartCoroutine(EatView.Play(i % 2 == 0 ? "POUCH" : "SAUCE"));
                yield return new WaitForSeconds(1.1f); yield return Shot(dir, $"eat_{i}_front", 0.02f);
                PlayerController.FakeOrbitYaw = 100; yield return new WaitForSeconds(0.2f); yield return Shot(dir, $"eat_{i}_side", 0.02f);
                PlayerController.FakeOrbit = false; yield return new WaitForSeconds(2.5f);
            }
            Debug.Log("EATTEST done"); Application.Quit();
        }

        IEnumerator HomeShot(string dir)
        {
            Directory.CreateDirectory(dir); NovaTalk.AutoNext = true;
            { float t = 0; while ((NovaTalk.Open || !Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSecondsRealtime(1f);
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.name != "Cinema" && !cv.name.Contains("Cinema")) cv.enabled = false;
            var cam = new GameObject("TestCineCam").AddComponent<Camera>(); cam.depth = 60; Game.Player.Cam.enabled = false; Game.Cam = cam; SpaceSet.I.Enter(cam);
            bool done = false; IEnumerator Run() { yield return SpaceSet.I.Ending(); done = true; }
            StartCoroutine(Run());
            for (int k = 0; k < 140 && !done; k++) yield return Shot(dir, "h_" + k.ToString("00"), 1.0f);
            Debug.Log("HOMETEST done " + done); Application.Quit();
        }

        IEnumerator WalkShot(string dir)
        {
            Directory.CreateDirectory(dir); NovaTalk.AutoNext = true; // the welcome pop-up closes by itself
            { float t = 0; while ((!Game.Player || Game.Player.Frozen || UIState.Cinematic) && t < 120) { t += Time.unscaledDeltaTime; yield return null; } }
            yield return new WaitForSeconds(2f);
            var pl = Game.Player; var door = MarsWorld.BunkerDoorPanel;
            var inter = pl.GetComponent<Interactor>();
            // the door: from the roof (must say nothing), then from the front (must offer the door)
            var roof = door.position + Vector3.up * 1.55f - door.forward * 1.2f;
            for (int f = 0; f < 40; f++) { pl.Teleport(roof, door.eulerAngles.y); pl.LookAt(door.position + door.forward * 0.4f); yield return null; }
            Debug.Log("DOORTEST roof: " + (inter && inter.Current ? inter.Current.Label : "nothing") + "  feet y " + pl.transform.position.y.ToString("0.0") + " door y " + door.position.y.ToString("0.0"));
            yield return Shot(dir, "door_roof", 0.3f);
            { // the back of the roof (over the hill) must NOT offer the door
                var backRoof = MarsWorld.Vestibule.TransformPoint(new Vector3(0, 2.85f, -0.3f));
                for (int f = 0; f < 40; f++) { pl.Teleport(backRoof, door.eulerAngles.y); pl.LookAt(door.position); yield return null; }
                Debug.Log("DOORTEST back of roof: " + (inter && inter.Current ? inter.Current.Label : "nothing"));
            }
            var front = door.position + door.forward * 2.6f; front.y = MarsTerrain.H(front.x, front.z) + 0.1f;
            for (int f = 0; f < 40; f++) { pl.Teleport(front, door.eulerAngles.y + 180); pl.LookAt(door.position); yield return null; }
            Debug.Log("DOORTEST front: " + (inter && inter.Current ? inter.Current.Label : "nothing"));
            { // the countdown sign over the door, the big tower screen, the charging pad and the rover dashboard
                MarsWorld.TimerHolo.SetActive(true);
                for (int f = 0; f < 20; f++) { pl.Teleport(door.position + door.forward * 7f + Vector3.down * 1.2f, 0); pl.LookAt(MarsWorld.TimerHolo.transform.position); yield return null; }
                yield return Shot(dir, "door_sign", 0.3f);
                var scr = MarsWorld.TowerText.transform; var sp = scr.position - scr.forward * 26f; sp.y = MarsTerrain.H(sp.x, sp.z) + 0.1f;
                for (int f = 0; f < 20; f++) { pl.Teleport(sp, 0); pl.LookAt(scr.position); yield return null; }
                yield return Shot(dir, "tower_screen", 0.5f);
                var pad = ChargePad.I; var rv = MarsWorld.TheRover;
                if (pad && rv)
                {
                    var pv = pad.Spot - pad.transform.forward * 14f + pad.transform.right * 6f; pv.y = MarsTerrain.H(pv.x, pv.z) + 0.1f;
                    for (int f = 0; f < 20; f++) { pl.Teleport(pv, 0); pl.LookAt(pad.Spot + Vector3.up); yield return null; }
                    yield return Shot(dir, "charge_pad", 0.4f);
                    for (int f = 0; f < 8; f++) { pl.Teleport(pad.Spot + Vector3.up * 9f - pad.transform.forward * 0.1f, 0); pl.LookAt(pad.Spot); yield return null; }
                    yield return Shot(dir, "charge_top", 0.1f);
                    var bc = MarsWorld.G(MarsWorld.BaseXZ); 
                    for (int f = 0; f < 8; f++) { pl.Teleport(bc + new Vector3(0, 90f, -40f), 0); pl.LookAt(bc); yield return null; }
                    yield return Shot(dir, "base_top", 0.1f);
                    rv.Park(pad.Spot, pad.transform.eulerAngles.y); rv.Battery = 15; ChargePad.Powered = true; rv.Use.enabled = true; rv.Enter(); // only PARK: the charger must plug in by itself
                    yield return Shot(dir, "charge_dash", 2.5f);
                    Debug.Log($"CHARGETEST charging {pad.Charging} battery {rv.Battery:0.0} rate {pad.RatePerSec:0.00}");
                    rv.Exit(); yield return null;
                    var lp = rv.transform.InverseTransformPoint(pl.transform.position);
                    Debug.Log($"EXITTEST player x {lp.x:0.0} (negative = left side)");
                    pl.LookAt(rv.transform.position + Vector3.up); yield return Shot(dir, "rover_exit", 0.4f);
                    // the charger cable by hand: unplug, take it from its post, carry it, plug it into the rover
                    var portIt = rv.transform.Find("ChargePort").GetComponent<Interactable>();
                    var holdIt = pad.transform.Find("ChargerCableHolder").GetComponent<Interactable>();
                    portIt.Use(); yield return null;
                    var hp = holdIt.transform.position - pad.transform.right * 1.2f - pad.transform.forward * 3f; hp.y = MarsTerrain.H(hp.x, hp.z) + 0.1f;
                    for (int f = 0; f < 10; f++) { pl.Teleport(hp, 0); pl.LookAt(holdIt.transform.position + Vector3.up * 0.8f); yield return null; }
                    yield return Shot(dir, "plug_holder", 0.3f);
                    holdIt.Use(); yield return null;
                    var mid = Vector3.Lerp(holdIt.transform.position, portIt.transform.position, 0.5f) - pad.transform.right * 2.5f; mid.y = MarsTerrain.H(mid.x, mid.z) + 0.1f;
                    for (int f = 0; f < 10; f++) { pl.Teleport(mid, 0); pl.LookAt(portIt.transform.position); yield return null; }
                    yield return Shot(dir, "plug_in_hand", 0.3f);
                    portIt.Use(); yield return new WaitForSeconds(1f);
                    Debug.Log($"PLUGTEST plugged {pad.PluggedIn} charging {pad.Charging}");
                    var side = rv.transform.position - rv.transform.right * 7f - rv.transform.forward * 3f; side.y = MarsTerrain.H(side.x, side.z) + 0.1f;
                    for (int f = 0; f < 10; f++) { pl.Teleport(side, 0); pl.LookAt(rv.transform.position); yield return null; }
                    yield return Shot(dir, "plug_rover", 0.3f);
                }
            }
            // out on open ground
            var start = door.position + door.forward * 14f; start.y = MarsTerrain.H(start.x, start.z) + 0.2f;
            float yaw0 = door.eulerAngles.y;
            pl.Teleport(start, yaw0); PlayerController.ThirdPerson = true;
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false; // see the boots: no panels in the way
            yield return Shot(dir, "tp_stand", 1.2f);
            Debug.Log("FEETTEST stand " + FeetGap(pl)); { var cs = GameObject.Find("ContactShadow"); Debug.Log("BLOBTEST " + (cs ? cs.activeSelf + " at " + cs.transform.position.ToString("F2") + " player " + pl.transform.position.ToString("F2") + " mat " + cs.GetComponent<MeshRenderer>().sharedMaterial.shader.name : "missing")); }
            { float tod = Game.Sky.TimeOfDay; Game.Sky.TimeOfDay = 0.42f; var pp = pl.transform.position;
              for (int f = 0; f < 10; f++) { pl.Teleport(pp, yaw0); pl.LookAt(pp + pl.transform.forward * 1.5f); yield return null; }
              yield return Shot(dir, "tp_shadow_down", 0.6f); Game.Sky.TimeOfDay = tod; pl.Teleport(pp, yaw0); yield return null; }
            { var bd = pl.transform.Find("Astronaut"); if (bd) foreach (var r in bd.GetComponentsInChildren<Renderer>(true)) { var sm = r.sharedMaterial; Debug.Log($"SHADOWTEST {r.name} {r.GetType().Name} on={r.enabled}/{r.gameObject.activeInHierarchy} cast={r.shadowCastingMode} layer={r.gameObject.layer} shader={(sm ? sm.shader.name : "none")} casterPass={(sm ? sm.FindPass("ShadowCaster") : -9)}"); }
              Debug.Log($"SHADOWTEST sun shadows={(Game.Sky && Game.Sky.Sun ? Game.Sky.Sun.shadows.ToString() : "?")} mask={(Game.Sky && Game.Sky.Sun ? Game.Sky.Sun.cullingMask : 0)} quality={QualitySettings.GetQualityLevel()} shadowsQS={QualitySettings.shadows}"); }
            PlayerController.TestMove = new Vector2(0, 1);
            for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.15f); Debug.Log("FEETTEST walk " + FeetGap(pl)); }
            PlayerController.TestSprint = true;
            for (int i = 0; i < 16; i++) { yield return new WaitForSeconds(0.1f); Debug.Log("FEETTEST sprint " + FeetGap(pl)); }
            PlayerController.TestSprint = false; PlayerController.TestMove = Vector2.zero;
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.3f); Debug.Log("FEETTEST stop " + FeetGap(pl)); }
            pl.Teleport(start, yaw0 + 90f); yield return Shot(dir, "tp_stand_side", 0.4f); // the body still faces the old way: seen from the side
            PlayerController.TestSprint = true; PlayerController.TestMove = new Vector2(-1, 0); // runs to the left across the screen
            for (int i = 0; i < 6; i++) yield return Shot(dir, "tp_side_run_" + i, i == 0 ? 1.2f : 0.13f);
            PlayerController.TestSprint = false; PlayerController.TestMove = Vector2.zero; yield return new WaitForSeconds(0.8f);
            pl.Teleport(start, yaw0);
            PlayerController.TestSprint = true; PlayerController.TestMove = new Vector2(1, 0);
            yield return Shot(dir, "tp_run_right", 1.0f);
            PlayerController.TestMove = new Vector2(0, -1);
            yield return Shot(dir, "tp_run_back", 1.0f);
            PlayerController.TestMove = new Vector2(0, 1);
            yield return Shot(dir, "tp_run_fwd", 1.4f);
            PlayerController.TestSprint = false; PlayerController.TestMove = Vector2.zero;
            yield return new WaitForSeconds(1f);
            // the jump: how high, how long
            foreach (var hh in Physics.RaycastAll(pl.transform.position + Vector3.up * 1.0f, Vector3.up, 6f, ~0, QueryTriggerInteraction.Ignore)) if (!hh.collider.transform.IsChildOf(pl.transform)) Debug.Log($"JUMPTEST above: {hh.collider.name} ({hh.collider.GetType().Name}) at {hh.distance:0.00} m, parent {(hh.collider.transform.parent ? hh.collider.transform.parent.name : "-")}");
            float y0 = pl.transform.position.y, top = y0, air = 0; PlayerController.TestJump = true; yield return null; yield return null;
            while (!pl.Grounded || air < 0.1f) { air += Time.deltaTime; top = Mathf.Max(top, pl.transform.position.y); if (air > 0.5f && air < 0.55f) ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tp_jump.png")); if (air > 4) break; yield return null; }
            Debug.Log($"JUMPTEST height {top - y0:0.00} m, air time {air:0.00} s");
            // a trail of boot prints: walk a curve, then look back at it
            PlayerController.TestMove = new Vector2(0.4f, 1);
            yield return new WaitForSeconds(4f);
            PlayerController.TestMove = Vector2.zero; yield return new WaitForSeconds(0.6f);
            var back = pl.transform.position - pl.transform.forward * 5f; back.y = MarsTerrain.H(back.x, back.z);
            pl.LookAt(back); yield return Shot(dir, "prints_tp", 0.6f);
            PlayerController.ThirdPerson = false; pl.LookAt(back); yield return Shot(dir, "prints_fp", 0.8f);
            Application.Quit();
        }

        /// <summary>The whole intro film and the hatch: two pictures of every shot (early and late), then a few on the ground; quits.</summary>
        IEnumerator IntroShot(string dir)
        {
            Directory.CreateDirectory(dir);
            D_Intro.Watch = true;
            int last = -1, lastPage = -1; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f)
            {
                if (D_Intro.BeatNo != last && D_Intro.BeatNo >= 0)
                {
                    last = D_Intro.BeatNo;
                    string n = $"{last:00}_{D_Intro.BeatName}"; float len = D_Intro.BeatLen;
                    StartCoroutine(SnapAt(dir, n + "_a", len * 0.3f, last));
                    StartCoroutine(SnapAt(dir, n + "_b", len * 0.78f, last));
                    if (last == 6) StartCoroutine(HoldShot(dir));
                }
                if (NovaTalk.Page != lastPage) { lastPage = NovaTalk.Page; if (lastPage >= 0 && last >= 0) StartCoroutine(SnapAt(dir, $"{last:00}_{D_Intro.BeatName}_nova{lastPage}", 2.4f, last)); }
                if (last >= 13 && Game.Player && !UIState.Cinematic) break;
                yield return null;
            }
            yield return Shot(dir, "14_ground_nova", 5f);
            {   // NOVA's tour of the screen: one picture per part
                NovaTalk.AutoNext = true; HudTour.AutoNext = true;
                int step = -1; float tw = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tw < 40f && (step < 0 || HudTour.Running))
                {
                    if (HudTour.StepNo != step && HudTour.StepNo >= 0) { step = HudTour.StepNo; yield return new WaitForSecondsRealtime(1.0f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"14_tour{step}.png")); }
                    yield return null;
                }
                NovaTalk.AutoNext = false; HudTour.AutoNext = false;
            }
            yield return Shot(dir, "15_ground_later", 6f);
            if (D_LanderRig.Map && Game.Player)
            {   // the lander as a landmark: seen from the side, then from the front (door and ladder)
                var L = D_LanderRig.Map.transform; var o = D_LanderRig.Map.OutW; var sd = Vector3.Cross(Vector3.up, o);
                var from = L.position + o * 9f + sd * 7f;
                Game.Player.Teleport(MarsWorld.G(from.x, from.z, 0.1f), 0); Game.Player.LookAt(L.position + Vector3.up * 2.4f);
                yield return Shot(dir, "16_lander_front", 1.2f);
                from = L.position - o * 8f + sd * 9f;
                Game.Player.Teleport(MarsWorld.G(from.x, from.z, 0.1f), 0); Game.Player.LookAt(L.position + Vector3.up * 2.4f);
                yield return Shot(dir, "17_lander_back", 1.2f);
            }
            Application.Quit();
        }
        /// <summary>The quick pause in the middle of a film: everything must stand still (two pictures 2 s apart).</summary>
        IEnumerator HoldShot(string dir)
        {
            yield return new WaitForSecondsRealtime(3f);
            Screens.I.TestHold(true);
            yield return new WaitForSecondsRealtime(1f); yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "pause_a.png"));
            yield return new WaitForSecondsRealtime(2f); yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "pause_b.png"));
            Screens.I.TestHold(false);
        }
        IEnumerator SnapAt(string dir, string name, float wait, int beat)
        {
            yield return new WaitForSeconds(wait);
            if (D_Intro.BeatNo != beat) yield break; // the shot is already over
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        }

        IEnumerator TitleShot(string file)
        {
            yield return new WaitForSeconds(6f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            // the orange line on another menu item, then the same screen in Russian
            yield return new WaitForSeconds(0.5f); Screens.I.TestSelect(2); yield return new WaitForSeconds(0.8f); yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file.Replace(".png", "_b.png"));
            Loc.Set(true); yield return new WaitForSeconds(1.5f); yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file.Replace(".png", "_ru.png"));
            Loc.Set(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        // ---------------- demo video recording (only with -video <dir>) ----------------
        bool rec; string recDir; int recFrame;
        void Rec(string dir, string seg) { recDir = Path.Combine(dir, seg); Directory.CreateDirectory(recDir); recFrame = 0; rec = true; }
        void Stop() { rec = false; }
        IEnumerator RecLoop()
        {
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (!rec) continue;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(recDir, $"f_{recFrame++:00000}.jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
            }
        }

        IEnumerator Preview(bool shelter)
        {
            while (!Game.Player || UIState.Cinematic) yield return null;
            yield return new WaitForSeconds(3f);
            Vector2 target = shelter ? MarsWorld.BunkerXZ : new Vector2(-4, -44);
            Vector2 from = shelter ? target + new Vector2(14, 14) : target + new Vector2(-26, -26);
            for (int i = 0; i < 400; i++) // hold the view for a few seconds
            {
                Game.Player.Teleport(MarsWorld.G(from, shelter ? 1f : 9f), 0);
                Game.Player.LookAt(MarsWorld.G(target, 2f));
                yield return null;
            }
        }

        IEnumerator VideoTour(string dir)
        {
            Directory.CreateDirectory(dir);
            Time.captureFramerate = 30;
            StartCoroutine(RecLoop());
            // A: the crash
            yield return new WaitForSeconds(13.0f);
            Rec(dir, "a_crash"); yield return new WaitForSeconds(6f); Stop();
            // B: waking up
            while (!Game.Player) yield return null;
            yield return new WaitForSeconds(3.5f);
            Rec(dir, "b_wake"); yield return new WaitForSeconds(4f); Stop();
            // C: real solar flare warning
            while (Game.Story.CurrentFlare == null) yield return null;
            Game.Player.LookAt(MarsWorld.BunkerOutside + Vector3.up * 5);
            Rec(dir, "c_flare"); yield return new WaitForSeconds(6f); Stop();
            while (Game.Suit.Storm < 0.3f) yield return null;
            Rec(dir, "c2_storm"); yield return new WaitForSeconds(3f); Stop();
            MarsWorld.BunkerDoor.Use();
            // D: MOXIE info card
            while (!MarsWorld.MoxieSlot.enabled) yield return null;
            yield return new WaitForSeconds(1f);
            MarsWorld.MoxieCrate.Use(); yield return new WaitForSeconds(0.8f);
            Rec(dir, "d_moxie"); yield return new WaitForSeconds(4f); Stop();
            Screens.I.SendMessage("CloseInfoForTour"); yield return new WaitForSeconds(0.6f);
            MarsWorld.MoxieSlot.Use(); yield return new WaitForSeconds(0.5f);
            MarsWorld.WaterCrate.Use(); yield return new WaitForSeconds(0.5f);
            Screens.I.SendMessage("CloseInfoForTour"); yield return new WaitForSeconds(0.6f);
            MarsWorld.WaterSlot.Use();
            Rec(dir, "d2_bunker"); yield return new WaitForSeconds(3f); Stop();
            MarsWorld.ExitDoor.Use();
            yield return new WaitForSeconds(48f);
            // E: puzzle
            var p = MarsWorld.Parts[0];
            p.Stage = p.Path.Length - 1; p.Go.transform.position = MarsWorld.G(p.Path[p.Stage], 0.4f);
            Game.Player.Teleport(MarsWorld.G(p.Path[p.Stage].x + 5, p.Path[p.Stage].y + 4, 0.2f), 0);
            Game.Player.LookAt(p.Go.transform.position + Vector3.up);
            Rec(dir, "e_part"); yield return new WaitForSeconds(2f); Stop();
            p.Use.Use(); yield return new WaitForSeconds(1f);
            Rec(dir, "e_puzzle"); yield return new WaitForSeconds(1.8f);
            Screens.I.TourAnswer(); yield return new WaitForSeconds(2.4f); Stop();
            Screens.I.TourContinue(); yield return new WaitForSeconds(0.6f);
            Screens.I.TourAnswer(); yield return new WaitForSeconds(0.6f);
            Screens.I.TourContinue(); yield return new WaitForSeconds(1f);
            // F: meteors
            Game.Player.Teleport(MarsWorld.G(10, -10, 0.2f), 30);
            Game.Story.StartCoroutine(Game.Story.MeteorShower());
            yield return new WaitForSeconds(5f);
            Rec(dir, "f_meteor"); yield return new WaitForSeconds(5f); Stop();
            yield return new WaitForSeconds(20f);
            // G: build the new rocket
            Game.Player.Teleport(MarsWorld.G(MarsWorld.PadXZ.x - 24, MarsWorld.PadXZ.y + 16, 0.1f), 0);
            Game.Player.LookAt(MarsWorld.Rocket.position + Vector3.up * 9);
            yield return new WaitForSeconds(1f);
            Rec(dir, "g_build");
            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < 3; i++) { MarsWorld.BuildSection(i); Sfx.Play("build", 0.8f); yield return new WaitForSeconds(1.0f); }
            yield return new WaitForSeconds(1f); Stop();
            // H: the flare report
            Game.Story.StartCoroutine(Game.Story.SecondStorm());
            yield return new WaitForSeconds(42f);
            Rec(dir, "h_report"); yield return new WaitForSeconds(3.5f); Stop();
            Application.Quit();
        }

        /// <summary>Screenshots of the new missions: closed door, dark shelter, power-up, rover, ice, air leak.</summary>
        IEnumerator Tour2(string dir)
        {
            Directory.CreateDirectory(dir);
            while (!Game.Player || Game.Player.Frozen) yield return null;
            while (Game.Suit.Storm < 0.2f) yield return null;
            var door = MarsWorld.BunkerOutside;
            var away = door - MarsWorld.Bunker.position; away.y = 0; Game.Player.Teleport(MarsWorld.G(door.x + away.normalized.x * 5f, door.z + away.normalized.z * 5f, 0.1f), 0); Game.Player.LookAt(MarsWorld.BunkerDoorPanel.position + Vector3.up * 1.5f);
            yield return Shot(dir, "a_door_closed", 1.5f);
            MarsWorld.BunkerDoor.Use();
            yield return Shot(dir, "b_door_opening", 0.25f);
            while (!MarsWorld.BatteryPlug.enabled) yield return null;
            Game.Player.LookAt(MarsWorld.BatteryPlug.transform.position + Vector3.up * 0.6f);
            yield return Shot(dir, "c_dark_power_corner", 2f);
            MarsWorld.BatteryPlug.Use(); yield return new WaitForSeconds(1f); MarsWorld.PowerSwitch.Use();
            yield return Shot(dir, "d_power_on", 3f);
            Game.Player.LookAt(MarsWorld.LeakPos - Vector3.up * 1.2f);
            yield return Shot(dir, "e_south_wall", 1f);
            Game.Player.LookAt(MarsWorld.Interior.transform.TransformPoint(new Vector3(5.5f, 1.5f, 0)));
            yield return Shot(dir, "e2_east_wall", 1f);
            while (!MarsWorld.MoxieSlot.enabled) yield return null;
            MarsWorld.MoxieCrate.Use(); yield return new WaitForSeconds(0.3f); MarsWorld.MoxieSlot.Use();
            yield return new WaitForSeconds(0.5f); MarsWorld.WaterCrate.Use(); yield return new WaitForSeconds(0.3f); MarsWorld.WaterSlot.Use();
            yield return new WaitForSeconds(2f);
            for (int k = 0; k < 3; k++) { Screens.I.SendMessage("CloseInfoForTour", SendMessageOptions.DontRequireReceiver); yield return new WaitForSeconds(0.4f); }
            MarsWorld.ExitDoor.Use();
            yield return new WaitForSeconds(2f);
            Game.Player.LookAt(MarsWorld.TheRover.transform.position);
            yield return Shot(dir, "f_outside_rover", 0.5f);
            MarsWorld.TheRover.Enter();
            yield return Shot(dir, "g_rover_cam", 2f);
            MarsWorld.TheRover.Exit();
            while (!MarsWorld.IceBlocks[0].activeSelf) yield return null;
            var ice = MarsWorld.IceBlocks[0].transform.position;
            Game.Player.Teleport(MarsWorld.G(ice.x + 9, ice.z + 6, 0.1f), 0); Game.Player.LookAt(ice + Vector3.up);
            yield return Shot(dir, "h_ice", 2f);
            Game.Player.Teleport(MarsWorld.BunkerOutside, MarsWorld.BunkerOutsideYaw);
            yield return new WaitForSeconds(20f);
            MarsWorld.BunkerDoor.Use(); yield return new WaitForSeconds(2f);
            Game.Story.StartCoroutine(Game.Story.AirLeak());
            Game.Player.LookAt(MarsWorld.LeakPos);
            yield return Shot(dir, "i_leak", 4f);
            yield return Shot(dir, "j_leak2", 3f);
            Application.Quit();
        }

        IEnumerator Tour(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return Shot(dir, "01_launch", 3f);
            yield return Shot(dir, "02_transit", 6f);
            yield return Shot(dir, "03_entry", 6f);
            yield return Shot(dir, "03b_crash", 2.6f);
            yield return Shot(dir, "03c_crash", 0.4f);
            while (!Game.Player) yield return null;
            yield return Shot(dir, "04_wake", 3f);
            while (Game.Player.Frozen) yield return null;
            yield return Shot(dir, "05_hud", 2f);
            Game.Player.LookAt(Game.Player.Cam.transform.position + MarsWorld.Earth.GetComponent<SkyBody>().Dir * 100);
            yield return Shot(dir, "06_earth", 2f);
            while (Game.Suit.Storm < 0.2f) yield return null;
            Game.Player.LookAt(MarsWorld.BunkerOutside + Vector3.up * 6);
            yield return Shot(dir, "07_storm", 2.5f);
            MarsWorld.BunkerDoor.Use();
            yield return Shot(dir, "08_inside", 2.5f);
            yield return new WaitForSeconds(12f);
            yield return Shot(dir, "09_inside2", 1f);
            // jump ahead: give everything, start parts hunt
            while (!MarsWorld.MoxieSlot.enabled) yield return null;
            var crate = MarsWorld.MoxieCrate; crate.Use(); yield return new WaitForSeconds(0.3f); MarsWorld.MoxieSlot.Use();
            yield return new WaitForSeconds(0.5f); MarsWorld.WaterCrate.Use(); yield return new WaitForSeconds(0.3f); MarsWorld.WaterSlot.Use();
            yield return Shot(dir, "10_machines", 3f);
            MarsWorld.ExitDoor.Use();
            yield return new WaitForSeconds(48f);
            Game.Player.LookAt(MarsWorld.Bunker.position + Vector3.up * 10);
            yield return Shot(dir, "11_timer", 2f);
            Game.Player.Teleport(MarsWorld.G(MarsWorld.PadXZ.x - 22, MarsWorld.PadXZ.y + 14, 0.1f), 0); Game.Player.LookAt(MarsWorld.Rocket.position + Vector3.up * 5);
            yield return Shot(dir, "11b_pad", 1.5f);
            Game.Player.Teleport(MarsWorld.G(-40, -10, 0.1f), 0); Game.Player.LookAt(MarsWorld.G(-66, -40, 6));
            yield return Shot(dir, "11c_basecamp", 1.5f);
            var p = MarsWorld.Parts[0];
            p.Stage = 1; p.Go.transform.position = MarsWorld.G(p.Path[1], 0.4f);
            Game.Player.Teleport(MarsWorld.G(p.Path[1].x + 5, p.Path[1].y + 4, 0.2f), 0);

            Game.Player.LookAt(p.Go.transform.position + Vector3.up * 3);
            yield return Shot(dir, "12_part", 2f);
            p.Use.Use();
            yield return Shot(dir, "13_puzzle", 1.5f);
            Screens.I.OpenData(true);
            yield return Shot(dir, "14_data", 1f);
            Screens.I.SendMessage("CloseData"); Screens.I.TogglePause(false); yield return new WaitForSeconds(0.5f);
            Game.Player.Teleport(MarsWorld.G(10, -10, 0.2f), 0);
            Game.Story.StartCoroutine(Game.Story.MeteorShower());
            yield return Shot(dir, "15_meteors", 9f);
            yield return Shot(dir, "16_meteors2", 2f);
            Game.Story.StartCoroutine(Game.Story.SecondStorm());
            yield return Shot(dir, "16b_flare", 8f);
            yield return new WaitForSeconds(30f);
            yield return Shot(dir, "16c_flare_report", 1f);
            Screens.I.SendMessage("CloseInfoForTour", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSeconds(1f);
            Game.Story.StartCoroutine(Game.Story.DustStorm());
            yield return Shot(dir, "17_dust", 12f);
            Game.Player.LookAt(MarsWorld.Rocket.position + Vector3.up * 6);
            yield return Shot(dir, "18_dust2", 3f);
            Application.Quit();
        }
    }
}
