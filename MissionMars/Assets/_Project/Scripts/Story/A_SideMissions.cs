using System.Collections;
using System.Globalization;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Things that are always there, whatever the mission:
    /// - the NAVIGATION, WEATHER and NASA DATA computers work from the start;
    /// - the HAPPY FACE crater never traps you: a WAY OUT marker, and H lets NOVA pull you out;
    /// - three short SIDE MISSIONS after mission 2 (optional, they never block the main story):
    ///   RADIO (scan a spotted rock, report it to Earth), WEATHER (a dust storm is coming: get ready),
    ///   NAVIGATION (find the next launch window, radio the date to Earth).</summary>
    public partial class Story
    {
        float aTickT; bool sideStarted, happyActive, rescuing; Waypoint wpWayOut; bool wayOutSaid;

        static int SideDone { get => PlayerPrefs.GetInt("mm_side", 0); set { PlayerPrefs.SetInt("mm_side", value); PlayerPrefs.Save(); } }
        /// <summary>A new game: the side missions start fresh.</summary>
        void A_ResetSide() { SideDone = 0; }
        /// <summary>Tests: run one side mission now (1 radio, 2 weather, 3 navigation).</summary>
        public IEnumerator TestSide(int which) => which == 1 ? RadioSide() : which == 2 ? WeatherSide() : NavSide();
        /// <summary>Tests: is the night clock held (mission 5)?</summary>
        public bool HoldingNight => holdNight;

        void A_Tick()
        {
            if (!player || Game.InMenu || Game.ExploreBase) return;
            // H inside the crater: NOVA pulls you out (checked every frame)
            if (InHappyCrater() && !happyActive && !busy && !rescuing && !UIState.Modal && !UIState.Cinematic && Input.GetKeyDown(KeyCode.H)) StartCoroutine(A_Rescue());
            if (Time.time < aTickT) return; aTickT = Time.time + 0.5f;
            A_WireComputers();
            A_WayOut();
            if (!sideStarted && curCp >= 3 && suit && suit.Active) { sideStarted = true; StartCoroutine(SideMissions()); }
        }

        // ------------------------------------------------------------------ computers: always on
        void A_WireComputers()
        {
            if (MarsWorld.NavComputer && MarsWorld.NavComputer.OnUse == null)
                MarsWorld.NavComputer.OnUse = () => { Computers.I.OpenOrbit(); AstroPass.Award("navigator", "Used the navigation computer", 2); };
            if (MarsWorld.WeatherComputer && MarsWorld.WeatherComputer.OnUse == null) MarsWorld.WeatherComputer.OnUse = () => Computers.I.OpenWeather();
            if (MarsWorld.DataConsole && MarsWorld.DataConsole.OnUse == null) MarsWorld.DataConsole.OnUse = () => screens.OpenData(false);
        }

        // ------------------------------------------------------------------ the Happy Face crater: always a way out
        Vector3 HappyGate => MarsWorld.G(MarsTerrain.HappyC + new Vector2(-1, 0) * (MarsTerrain.HappyR + 16));
        bool InHappyCrater()
        {
            if (!player) return false; var p = player.transform.position;
            return Vector2.Distance(new Vector2(p.x, p.z), MarsTerrain.HappyC) < MarsTerrain.HappyR * 0.95f;
        }
        void A_WayOut()
        {
            if (!hud) return;
            bool show = InHappyCrater() && !happyActive;
            if (show && wpWayOut == null) { wpWayOut = hud.AddWaypoint("WAY OUT", () => HappyGate + Vector3.up * 3f, HC.Amber); }
            if (wpWayOut != null) wpWayOut.On = show;
            if (show && !wayOutSaid && !busy && !hud.Talking && !UIState.Modal)
            {
                wayOutSaid = true;
                hud.Say("To leave the crater, go to its LOW WEST side: follow the WAY OUT marker. Stuck? Press H and I pull you out!", 6);
            }
            if (!show && wayOutSaid && !InHappyCrater()) wayOutSaid = false;
        }
        IEnumerator A_Rescue()
        {
            rescuing = true; busy = true; UIState.Cinematic = true; UIState.Refresh();
            yield return Cinema.I.ToBlack(0.6f);
            var gate = HappyGate; var rv = MarsWorld.TheRover;
            if (rv && rv.Driving) rv.Park(gate, 270);
            else
            {
                player.Teleport(gate + Vector3.up * 0.1f, 270);
                if (rv && Vector2.Distance(new Vector2(rv.transform.position.x, rv.transform.position.z), MarsTerrain.HappyC) < MarsTerrain.HappyR * 1.05f)
                    rv.Park(gate + Vector3.forward * 7f, 270); // the rover comes out too
            }
            yield return new WaitForSeconds(0.4f);
            UIState.Cinematic = false; UIState.Refresh();
            yield return Cinema.I.FromBlack(0.6f);
            busy = false; rescuing = false;
            hud.Say("Hup! NOVA pulled you out of the crater. The easy way in and out is the LOW WEST side of the rim.", 5);
        }

        // ------------------------------------------------------------------ side missions
        bool SideCalm() => player && suit && suit.Active && !busy && !inside && !UIState.Modal && !UIState.Cinematic && !Game.Paused && hud && !hud.Talking;

        IEnumerator SideMissions()
        {
            while (true)
            {
                int done = SideDone;
                int next = (done & 1) == 0 && curCp >= 3 ? 1 : (done & 2) == 0 && curCp >= 4 ? 2 : (done & 4) == 0 && curCp >= 5 ? 4 : 0;
                if (next == 0) { if ((done & 7) == 7) yield break; yield return new WaitForSeconds(5f); continue; }
                yield return new WaitForSeconds(next == 1 ? 45f : 90f); // a little time after the main mission's news
                while (!SideCalm()) yield return new WaitForSeconds(1f);
                if (next == 1) yield return RadioSide();
                else if (next == 2) yield return WeatherSide();
                else yield return NavSide();
            }
        }

        /// <summary>Where the waypoint points: the thing itself when you are in the shelter, else the shelter door.</summary>
        System.Func<Vector3> InShelter(System.Func<Vector3> thing) => () => inside ? thing() + Vector3.up * 1.2f : MarsWorld.BunkerOutside + Vector3.up * 2f;

        Transform radioT;
        Vector3 RadioPos()
        {
            if (!radioT)
            {
                float best = 1e9f;
                foreach (var it in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
                    if (it.Label == "EARTH RADIO") { float d = Vector3.Distance(it.transform.position, MarsWorld.InteriorSpawn); if (d < best) { best = d; radioT = it.transform; } }
            }
            return radioT ? radioT.position : MarsWorld.InteriorSpawn;
        }

        /// <summary>Wait until Earth answers the report (with hints now and then).</summary>
        IEnumerator WaitForEarth(string hint)
        {
            bool answered = false; System.Action a = () => answered = true; Computers.ReportAnswered += a;
            var wp = hud.AddWaypoint("EARTH RADIO", InShelter(RadioPos), HC.Cyan);
            float hintT = Time.time + 75f;
            while (!answered)
            {
                if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say(hint, 5); }
                yield return null;
            }
            Computers.ReportAnswered -= a; hud.RemoveWaypoint(wp);
            while (UIState.Modal) yield return null;
        }

        Vector3 FreeSpot()
        {
            var cands = new[] { new Vector2(28, 8), new Vector2(-28, 12), new Vector2(30, -12), new Vector2(-32, -8), new Vector2(12, 38), new Vector2(-14, 36), new Vector2(48, 10), new Vector2(-46, 6) };
            foreach (var c in cands)
            {
                if (MarsTerrain.Normal(c.x, c.y).y < 0.94f) continue;
                if (Physics.CheckSphere(MarsWorld.G(c, 1.7f), 1.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                return MarsWorld.G(c, 0.02f);
            }
            return MarsWorld.G(cands[0], 0.02f);
        }

        // ---- 1. RADIO TO EARTH: a spotted rock
        IEnumerator RadioSide()
        {
            var col = new Color(0.85f, 0.55f, 1f);
            var at = FreeSpot(); bool taken = false;
            var sample = SpawnSample(at, col, "a SPOTTED ROCK", () => taken = true);
            var rock = sample.transform.Find("Rock");
            if (rock)
            {   // leopard spots: little pale rings with dark edges
                var dark = R.Lit(new Color(0.12f, 0.1f, 0.09f), 0.2f); var pale = R.Lit(new Color(0.85f, 0.8f, 0.7f), 0.2f);
                for (int i = 0; i < 9; i++)
                {
                    var dir = Random.onUnitSphere; if (dir.y < -0.2f) dir.y = -dir.y;
                    var sp = ProcMesh.Prim(PrimitiveType.Sphere, "Spot", rock, dir * 0.47f, new Vector3(0.16f, 0.16f, 0.05f), dark, null, false);
                    sp.transform.localRotation = Quaternion.LookRotation(dir);
                    ProcMesh.Prim(PrimitiveType.Sphere, "Ring", sp.transform, new Vector3(0, 0, 0.25f), new Vector3(0.65f, 0.65f, 0.5f), pale, null, false);
                }
            }
            var wp = hud.AddWaypoint("SPOTTED ROCK", () => at + Vector3.up * 2f, col);
            hud.Toast("SIDE MISSION: THE SPOTTED ROCK", "Scan the strange rock, then tell Earth by radio.", "science", HC.Amber);
            yield return hud.SayWait("Commander, look! My camera found a rock with strange SPOTS, like a leopard. Let's scan it and tell Earth!", 6);
            float hintT = Time.time + 75f;
            while (!taken)
            {
                if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say("The SPOTTED ROCK is waiting! Follow the purple marker, get out of the rover and HOLD E to scan it.", 5); }
                yield return null;
            }
            while (busy) yield return null;
            hud.RemoveWaypoint(wp);
            hud.Toast("LASER SCAN: SPOTTED ROCK", "Little pale rings with dark edges. Earth must see this!", "science", col);
            Computers.PendingReport = "We found a rock with leopard spots near the base!";
            Computers.PendingReply = "WOW! In 2024 NASA's Perseverance rover found spots like these on a rock called CHEYAVA FALLS. On Earth, tiny living things can make spots like that. Maybe a sign of very old life! Keep it safe.";
            yield return hud.SayWait("Now we tell Earth! Go into the SHELTER, press E on the RADIO TO EARTH and press SEND REPORT.", 6);
            yield return WaitForEarth("Earth is waiting for our news! Go to the RADIO TO EARTH in the shelter and press SEND REPORT.");
            SideDone |= 1;
            AstroPass.Award("side_radio", "Reported a discovery to Earth", 2);
            hud.Toast("SIDE MISSION DONE!", "Earth got your report. Real scientists do exactly this!", "check", HC.Green);
            yield return hud.SayWait("Did you notice? Earth's answer took a while. Radio is as fast as light, but Mars is SO far: a message needs 3 to 22 minutes each way!", 6);
        }

        // ---- 2. WEATHER: a dust storm is coming
        IEnumerator WeatherSide()
        {
            Computers.StormForecast = true;
            hud.Toast("SIDE MISSION: A DUST STORM IS COMING", "Read the forecast at the WEATHER COMPUTER.", "dust", HC.Amber);
            yield return hud.SayWait("Beep beep! A weather satellite sees a big DUST STORM. Let's read the forecast on the WEATHER COMPUTER in the shelter!", 6);
            bool read = false; System.Action a = () => read = true; Computers.WeatherOpened += a;
            var wp = hud.AddWaypoint("WEATHER COMPUTER", InShelter(() => MarsWorld.WeatherComputer ? MarsWorld.WeatherComputer.transform.position : MarsWorld.InteriorSpawn), HC.Amber);
            float hintT = Time.time + 75f;
            while (!read)
            {
                if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say("Go into the SHELTER and press E on the WEATHER COMPUTER to read the forecast.", 5); }
                yield return null;
            }
            Computers.WeatherOpened -= a; hud.RemoveWaypoint(wp);
            while (UIState.Modal) yield return null;
            yield return hud.SayWait("The forecast says: DUST STORM IN 2 SOLS! Dust hides the Sun, so the solar panels will make almost no power. Let's get ready!", 6);
            // a. fill the rover battery while the Sun still shines
            var rv = MarsWorld.TheRover; var pad = ChargePad.I;
            if (rv && rv.Battery < 80f)
            {
                hud.Toast("GET READY 1 OF 2", "Charge the ROVER to 80% while the Sun shines.", "battery", HC.Amber);
                var wpC = hud.AddWaypoint("CHARGER", () => (pad ? pad.Spot : rv.transform.position) + Vector3.up * 2f, HC.Green);
                hintT = Time.time + 60f;
                while (rv.Battery < 80f)
                {
                    if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say("Drive the rover onto the green CHARGING PAD and stop: it charges by itself. Wait for 80%.", 5); }
                    yield return null;
                }
                hud.RemoveWaypoint(wpC);
                hud.Toast("ROVER READY", "80%: enough power for the dark days.", "battery", HC.Green);
            }
            // b. close the storm shutters on the plantation air vents
            bool shut = false;
            var lever = StormShutterLever(() => shut = true);
            var wpS = hud.AddWaypoint("STORM SHUTTERS", () => lever.transform.position + Vector3.up * 2.5f, HC.Amber);
            hud.Toast("GET READY 2 OF 2", "Close the STORM SHUTTERS on the plantation air vents.", "dust", HC.Amber);
            hintT = Time.time + 60f;
            while (!shut)
            {
                if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say("Go to the PLANTATION and press E on the yellow STORM SHUTTERS lever, so dust stays out of the air vents.", 5); }
                yield return null;
            }
            hud.RemoveWaypoint(wpS);
            Computers.StormForecast = false;
            SideDone |= 2;
            AstroPass.Award("side_storm", "Got the base ready for a dust storm", 2);
            hud.Toast("SIDE MISSION DONE!", "The base is ready for the dust storm.", "check", HC.Green);
            yield return hud.SayWait("Ready for the storm! Real fact: in 2018 a dust storm covered ALL of Mars. NASA's Opportunity rover could not charge its batteries and went to sleep forever. Being ready saves missions!", 8);
        }
        GameObject StormShutterLever(System.Action closed)
        {
            var yaw = MarsWorld.GreenhouseOutsideYaw; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var p = MarsWorld.GreenhouseOutside + right * 2.6f; p = MarsWorld.G(p.x, p.z);
            var g = new GameObject("StormShutters"); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            ProcMesh.Prim(PrimitiveType.Cube, "Post", g.transform, new Vector3(0, 0.6f, 0), new Vector3(0.35f, 1.2f, 0.35f), R.HullDark, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Sign", g.transform, new Vector3(0, 1.35f, 0.19f), new Vector3(0.6f, 0.3f, 0.03f), R.Orange, null, false);
            var arm = new GameObject("Arm").transform; arm.SetParent(g.transform, false); arm.localPosition = new Vector3(0, 1.0f, 0.2f); arm.localRotation = Quaternion.Euler(-35, 0, 0);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Lever", arm, new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.3f, 0.07f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Knob", arm, new Vector3(0, 0.62f, 0), Vector3.one * 0.16f, R.HullDark, null, false);
            var t = MarsWorld.World3DText(g.transform, new Vector3(0, 2.4f, 0), "STORM SHUTTERS", 1.6f, new Color(1f, 0.8f, 0.3f)); t.gameObject.AddComponent<Billboard>();
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.9f, 0); bc.size = new Vector3(1.2f, 1.8f, 1.2f); bc.isTrigger = true;
            Interactable it = null;
            it = Interactable.Add(g, "Close", "the PLANTATION STORM SHUTTERS", () =>
            {
                if (!it || !it.enabled) return;
                it.enabled = false; Sfx.Play("build", 0.6f); Sfx.Play("thud", 0.5f, 0.8f);
                Tween.Run(0.5f, k => arm.localRotation = Quaternion.Euler(Mathf.Lerp(-35, 35, k), 0, 0));
                hud.Toast("STORM SHUTTERS CLOSED", "No dust can get into the plantation's air.", "dust", HC.Green);
                closed();
            }, 0, false);
            it.Range = 3.5f;
            return g;
        }

        // ---- 3. NAVIGATION: when can supplies come?
        IEnumerator NavSide()
        {
            Computers.SeekWindow = true;
            hud.Toast("SIDE MISSION: WHEN CAN SUPPLIES COME?", "Find the next launch window on the NAVIGATION computer.", "rocket", HC.Amber);
            yield return hud.SayWait("Earth wants to send us a supply rocket! But rockets can only fly when Earth and Mars are close. Let's find that day on the NAVIGATION computer.", 7);
            bool found = false; System.DateTime when = default;
            System.Action<System.DateTime> f = d => { found = true; when = d; }; Computers.WindowFound += f;
            var wp = hud.AddWaypoint("NAVIGATION", InShelter(() => MarsWorld.NavComputer ? MarsWorld.NavComputer.transform.position : MarsWorld.InteriorSpawn), HC.Amber);
            float hintT = Time.time + 75f;
            while (!found)
            {
                if (Time.time > hintT && SideCalm()) { hintT = Time.time + 75f; hud.Say("Go into the SHELTER, press E on the NAVIGATION computer and press FAST FORWARD. Watch Earth catch up with Mars!", 5); }
                yield return null;
            }
            Computers.WindowFound -= f; hud.RemoveWaypoint(wp);
            Computers.SeekWindow = false;
            string day = when.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            Computers.PendingReport = $"The next launch window is {day}. Please send supplies!";
            Computers.PendingReply = "Thank you, navigator! A supply rocket will launch in that window. It reaches Mars about 7 months later.";
            yield return hud.SayWait("You found it! Earth is faster and catches up with Mars only about every 26 months. Now press SEND REPORT on the RADIO TO EARTH: the computer has the radio button too!", 7);
            yield return WaitForEarth("Send the launch window date to Earth: RADIO TO EARTH in the shelter, then SEND REPORT.");
            SideDone |= 4;
            AstroPass.Award("side_nav", "Found the next launch window", 2);
            hud.Toast("SIDE MISSION DONE!", "A supply rocket is coming in the launch window.", "check", HC.Green);
        }
    }
}
