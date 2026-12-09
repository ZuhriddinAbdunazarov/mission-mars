using System.Collections;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Missions 7 and 8: two rover trips to bring back the last parts for the flight HOME (see FlightParts.cs).
    /// 7: the CANYON in the east: down a ramp, find our HEAT SHIELD on the floor, out by either ramp.
    /// 8: the MYSTERY CRATER, a long rover trip: find the PARACHUTE inside; from the sky it turns out to be Galle, the HAPPY FACE of Mars.
    /// Each ends with the camera flying up to show the place from above, NOVA telling where you found the part and when NASA
    /// photographed that place, and a MARS ATLAS page with the real NASA photo.</summary>
    public partial class Story
    {
        public static bool TestExpeditions, TripsThenGoOn; // test mode: run both trips by themselves

        static Vector3 XZ(Vector2 v, float up = 0) => MarsWorld.G(v, up);
        bool InRover => MarsWorld.TheRover && MarsWorld.TheRover.Driving;
        Vector3 PlayerXZPos => player.transform.position;

        /// <summary>A glowing sample case on the ground with a light beam; E scans it with the laser and takes it.</summary>
        GameObject SpawnSample(Vector3 at, Color c, string label, System.Action onTaken)
        {
            var g = new GameObject("Sample"); g.transform.position = at;
            var prefab = R.Model("P_SampleCase");
            if (prefab)
            {
                var m = Object.Instantiate(prefab, g.transform, false); var b = Util.Bounds(m);
                m.transform.localScale = Vector3.one * (0.9f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)));
                b = Util.Bounds(m); m.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            }
            else
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Case", g.transform, new Vector3(0, 0.15f, 0), new Vector3(0.8f, 0.3f, 0.5f), R.Hull, null, false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Tube", g.transform, new Vector3(0, 0.36f, 0), new Vector3(0.12f, 0.25f, 0.12f), R.CyanGlow, new Vector3(0, 0, 90), false);
            }
            // a rock next to it: what we scan
            var rock = ProcMesh.Prim(PrimitiveType.Sphere, "Rock", g.transform, new Vector3(0.9f, 0.25f, 0.2f), new Vector3(0.9f, 0.5f, 0.7f), R.Rock, null, false);
            { var rp = rock.transform.position; rock.transform.position = MarsWorld.G(new Vector2(rp.x, rp.z), 0.12f); } // sits on the ground, even on a slope
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", g.transform, new Vector3(0, 14, 0), new Vector3(0.3f, 14, 0.3f), R.Holo(c, 1.2f, 0.2f, 1f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 1.4f;
            l.type = LightType.Point; l.range = 7; l.intensity = 2.5f; l.color = c; l.shadows = LightShadows.None;
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0.4f, 0.5f, 0); bc.size = new Vector3(2.2f, 1.2f, 1.6f); bc.isTrigger = true;
            var it = Interactable.Add(g, "HOLD E: laser-scan and collect", label, null, 1.2f, false); it.Range = 4.5f;
            it.OnUse = () => { if (!busy) StartCoroutine(Scan(g, rock.transform, onTaken)); };
            return g;
        }

        /// <summary>Like NASA's SuperCam on Perseverance: a laser zaps the rock and reads what it is made of.</summary>
        IEnumerator Scan(GameObject sample, Transform rock, System.Action onTaken)
        {
            busy = true; player.Frozen = true;
            var lr = new GameObject("Laser").AddComponent<LineRenderer>(); lr.material = R.Emissive(Color.black, new Color(4f, 0.4f, 0.3f)); lr.widthMultiplier = 0.03f; lr.positionCount = 2;
            Sfx.Play("beep", 0.5f, 1.6f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                lr.SetPosition(0, player.Head.position + player.Cam.transform.right * 0.25f - Vector3.up * 0.2f); lr.SetPosition(1, rock.position + Random.insideUnitSphere * 0.05f);
                if (Random.value < Time.deltaTime * 12) { FX.DustBlast(rock.position, 0.08f); Sfx.Play("click", 0.25f, 2f); }
                yield return null;
            }
            Object.Destroy(lr.gameObject);
            Sfx.Play("pickup", 0.7f);
            yield return FX.FlyToBag(sample.transform); // the case flies into your bag (the bottom bar), like in real survival games
            sample.SetActive(false);
            player.Frozen = false; busy = false;
            onTaken();
        }

        /// <summary>The camera flies up high and looks straight down (north at the top of the screen), with captions.</summary>
        IEnumerator RevealFromSky(Vector3 center, float height, float hold, params string[] captions)
        {
            busy = true;
            UIState.Cinematic = true; UIState.Refresh(); player.Frozen = true;
            hud.Show(false, 0.4f);
            var camGo = new GameObject("RevealCam"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = 0.2f; cam.farClipPlane = 5000;
            ConfigCam(cam);
            var myEars = player.Cam.GetComponent<AudioListener>(); if (myEars) myEars.enabled = false; camGo.AddComponent<AudioListener>();
            var from = player.Cam.transform.position; var fromRot = player.Cam.transform.rotation;
            player.Cam.enabled = false; var oldCam = Game.Cam; Game.Cam = cam;
            float fog = SkyController.FogScale;
            // far terrain normally uses a cheap base map that loses our red tint (rock looks green from high up): full detail while we look
            var terr = MarsTerrain.T; float baseDist = terr ? terr.basemapDistance : 0; if (terr) terr.basemapDistance = 1500;
            float tod = Game.Sky.TimeOfDay; Game.Sky.TimeOfDay = 0.3f; // a low morning sun: long shadows make the hills and cliffs stand out, like in NASA's pictures
            var to = center + Vector3.up * height; var toRot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            Sfx.Play("whoosh", 0.6f, 0.7f);
            float d = 5.5f;
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / d), kr = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / d * 1.3f));
                var p = Vector3.Lerp(from, to, k); p.y = Mathf.Lerp(from.y, to.y, Mathf.Pow(k, 0.7f));
                cam.transform.position = p; cam.transform.rotation = Quaternion.Slerp(fromRot, toRot, kr);
                SkyController.FogScale = Mathf.Lerp(fog, 0.25f, k); // thinner haze so the shape is clear from up high
                yield return null;
            }
            cam.transform.SetPositionAndRotation(to, toRot);
            foreach (var c in captions) { Cinema.I.Caption(c, hold); for (float t = 0; t < hold && !(TestExpeditions && t > 1.2f); t += Time.deltaTime) yield return null; }
            if (TestExpeditions) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(TestDir, "reveal_" + Mathf.RoundToInt(center.x) + ".png")); yield return new WaitForSeconds(0.3f); }
            yield return Cinema.I.ToBlack(0.5f);
            SkyController.FogScale = fog; Game.Sky.TimeOfDay = tod; if (terr) terr.basemapDistance = baseDist;
            Object.Destroy(camGo); if (myEars) myEars.enabled = true;
            player.Cam.enabled = true; Game.Cam = oldCam ? oldCam : player.Cam;
            UIState.Cinematic = false; UIState.Refresh(); player.Frozen = InRover;
            hud.Show(true, 0.4f);
            yield return Cinema.I.FromBlack(0.5f);
            busy = false;
        }
        public static string TestDir = "";

        // ================================================================== MISSION 7: the lost heat shield (the canyon)
        IEnumerator CanyonMission()
        {
            var C = MarsTerrain.CanyonC;
            var inTop = XZ(C + MarsTerrain.CanyonInDir * (MarsTerrain.CanyonOut + MarsTerrain.RampLen + 2));
            var inFoot = XZ(MarsTerrain.CanyonPoint(MarsTerrain.CanyonRampFootS + 0.03f));
            var outTop = XZ(C + MarsTerrain.CanyonOutDir * (MarsTerrain.CanyonOut + MarsTerrain.RampLen + 2));
            var part = heatShield;
            var sign = MarsWorld.World3DText(null, Vector3.zero, "THE CANYON\n<size=60%>ramp in: drive down here</size>", 4f, new Color(1f, 0.8f, 0.4f));
            sign.transform.position = inTop + Vector3.up * 6f; sign.gameObject.AddComponent<Billboard>();
            var wpC = hud.AddWaypoint("CANYON", () => inTop, HC.Amber);
            guide.Mission(7, "canyon", "THE LOST HEAT SHIELD", "Drive to the CANYON in the east", "Drive DOWN the ramp into the canyon", "Find the HEAT SHIELD and take it (hold E)", "Drive out of the canyon (either ramp)");
            yield return Brief("The rocket is built! But to fly HOME we need two more things. First: a HEAT SHIELD. Ours fell off when we landed, and NOVA's scanner sees it at the bottom of the big CANYON to the east!");
            bool InCanyon() => MarsTerrain.CanyonCut(PlayerXZPos.x, PlayerXZPos.z) > MarsTerrain.CanyonDepth - 5f;
            while (!InCanyon() && Dist(inTop) > 10f)
            {
                if (TestExpeditions && !inside && !busy) { MarsWorld.TheRover.Park(inTop, 90); if (!InRover) MarsWorld.TheRover.Enter(); }
                guide.Focus(0, "Take the ROVER and drive east to the CANYON. Follow the orange arrow to the top of the ramp.", () => inTop, "CANYON"); yield return null;
            }
            hud.RemoveWaypoint(wpC);
            while (!InCanyon())
            {
                if (TestExpeditions) MarsWorld.TheRover.Park(inFoot, 90);
                guide.Focus(1, "Drive slowly DOWN the ramp. The canyon walls are cliffs: the ramp is the only way down!", () => inFoot, "RAMP"); yield return null;
            }
            hud.Say("Look at the walls: stripes of rock, one layer on top of another, like pages in a book!", 6);
            if (TestExpeditions) { yield return new WaitForSeconds(0.5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(TestDir, "canyon_inside.png")); yield return new WaitForSeconds(0.5f); }
            while (part != null && !part.Taken)
            {
                if (TestExpeditions && !busy && part.G)
                {   // test: stand by the heat shield, take a picture, then take it
                    if (InRover) MarsWorld.TheRover.Exit(); var p = part.G.transform.position; var near = XZ(MarsTerrain.CanyonPoint(0.505f), 0.1f); // on the canyon floor path
                    player.Teleport(near, 90); player.LookAt(p + Vector3.up * 0.6f); yield return new WaitForSeconds(0.8f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(TestDir, "canyon_heatshield.png")); yield return new WaitForSeconds(0.4f);
                    part.G.GetComponent<Interactable>().Use();
                }
                guide.Focus(2, "Drive along the winding canyon floor and look for the light beam. Get out of the rover (E), walk to the HEAT SHIELD and HOLD E to take it.", () => part.G ? part.G.transform.position : XZ(MarsTerrain.CanyonSide(0.53f, 3f)), "HEAT SHIELD");
                yield return null;
            }
            while (busy) yield return null;
            yield return hud.SayWait("Got it! Our heat shield is a bit burnt, but still strong. Now drive out of the canyon, up either ramp!", 5);
            // it does not matter which way you leave: the arrow shows the nearer ramp, and climbing out of the canyon anywhere ends it
            Vector3 WayOut() => Dist(inTop) < Dist(outTop) ? inTop : outTop;
            var wpOut = hud.AddWaypoint("WAY OUT", WayOut, HC.Amber);
            while (MarsTerrain.CanyonCut(PlayerXZPos.x, PlayerXZPos.z) > 1.5f) // up on the plain again (top of a ramp), whichever ramp
            {
                if (TestExpeditions) { var p = outTop; MarsWorld.TheRover.Park(p, 90); if (!InRover) MarsWorld.TheRover.Enter(); }
                guide.Focus(3, "Back in the rover (E) and drive out of the canyon. Either ramp is fine: the arrow shows the nearer one.", WayOut, "WAY OUT"); yield return null;
            }
            hud.RemoveWaypoint(wpOut);
            guide.Point(null, null); // out: no more arrow (nothing to press here)
            Object.Destroy(sign.gameObject);
            // MISSION DONE: fly up and see the whole canyon, NOVA explains the clues, then the ATLAS page right away
            yield return RevealFromSky(XZ(C), 150f, 3.2f, "From up high: a long, wild canyon cut deep into the rock.", "This is where you found our HEAT SHIELD!");
            yield return NovaTalk.Feel("WHERE DID YOU FIND IT?",
                (NovaMood.Kind.Happy, "You found our HEAT SHIELD at the bottom of a giant CANYON! When we fly into Earth's air, it gets hotter than fire outside. The heat shield keeps us safe."),
                (NovaMood.Kind.Wow, "In real life this canyon is called VALLES MARINERIS. NASA's Mariner 9 spacecraft discovered it in 1972. It was so big that it got named after Mariner!"),
                (NovaMood.Kind.Wow, "It is about 4,000 km long and up to 7 km deep! On Earth it would reach all the way across the USA. The Grand Canyon would fit in it many, many times."),
                (NovaMood.Kind.Talk, "NASA's two Viking spacecraft flew around Mars from 1976 to 1980 and took thousands of pictures. They made the photo you will see now."));
            yield return AtlasCard.Show("THE GIANT CANYON", "Atlas/PIA00422", new Rect(0.2f, 0, 0.56f, 1), "Valles Marineris. Photo: NASA/JPL-Caltech/USGS, Viking orbiters, 1976-1980 (PIA00422)",
                "Your find: our HEAT SHIELD. It protects the capsule from the fire of the trip back into Earth's air.",
                "The place: Valles Marineris, the biggest canyon we know of in the whole solar system.",
                "Its size: about 4,000 km long and up to 7 km deep, about 4 times deeper than the Grand Canyon.",
                "NASA history: discovered by Mariner 9 in 1972. The Viking orbiters took this photo between 1976 and 1980.");
            guide.Complete();
            yield return new WaitForSeconds(2.5f);
        }

        // ================================================================== MISSION 8: the mystery crater (the Happy Face)
        /// <summary>A plain road sign at the north edge of the base: from here the long drive north starts.</summary>
        static void BuildRoadSign(Transform t)
        {
            var post = R.Lit(new Color(0.55f, 0.57f, 0.6f), 0.5f, 0.8f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Post", t, new Vector3(0, 1.4f, 0), new Vector3(0.12f, 1.4f, 0.12f), post);
            ProcMesh.Prim(PrimitiveType.Cube, "Board", t, new Vector3(0, 2.6f, 0), new Vector3(2.4f, 0.8f, 0.08f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Arrow", t, new Vector3(0, 2.6f, 0.05f), new Vector3(1.6f, 0.14f, 0.02f), R.Lit(new Color(0.95f, 0.95f, 0.92f), 0.3f), null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Tip", t, new Vector3(0.85f, 2.6f, 0.05f), new Vector3(0.3f, 0.3f, 0.02f), R.Lit(new Color(0.95f, 0.95f, 0.92f), 0.3f), new Vector3(0, 0, 45), false);
        }

        IEnumerator HappyFaceMission()
        {
            happyActive = true; // the mission itself leads you in and out of the crater
            var rv = MarsWorld.TheRover; var pad = ChargePad.I;
            var H = MarsTerrain.HappyC; float HR = MarsTerrain.HappyR;
            var flagXZ = new Vector2(-5, 78); var flag = XZ(flagXZ);
            var gate = XZ(H + new Vector2(-1, 0) * (HR + 16)); // outside the low west side of the rim
            // the ROAD NORTH sign at the north edge of the base: the long drive starts here
            var fg = new GameObject("RoadNorth"); fg.transform.position = flag;
            BuildRoadSign(fg.transform);
            var ft = MarsWorld.World3DText(fg.transform, new Vector3(0, 5.5f, 0), "ROAD NORTH\n<size=60%>mystery crater: 230 km</size>", 4f, new Color(1f, 0.75f, 0.35f)); ft.gameObject.AddComponent<Billboard>();
            var part = chutePart;
            guide.Mission(8, "happy", "THE MYSTERY CRATER", "Drive to the ROAD NORTH sign", "Find the PARACHUTE in the crater", "Drive out of the crater");
            yield return Brief("The last part: a PARACHUTE, to land softly on Earth. Ours tore away when we came down and flew far north, into a MYSTERY CRATER 230 kilometres away!");
            var wpF = hud.AddWaypoint("ROAD NORTH", () => flag + Vector3.up * 3f, HC.Amber);
            while (true)
            {
                if (TestExpeditions) { rv.Park(flag, 0); if (!InRover) rv.Enter(); }
                bool atFlag = Vector3.Distance(PlayerXZPos, flag) < 9f, nearCrater = Vector2.Distance(new Vector2(PlayerXZPos.x, PlayerXZPos.z), H) < HR + 30f;
                if ((atFlag || nearCrater) && InRover) break;
                if (atFlag && !InRover && Time.frameCount % 300 == 0) hud.Say("230 km is far too long to walk! Bring the ROVER to the sign.", 4);
                guide.Focus(0, "Drive the ROVER to the ROAD NORTH sign at the north edge of the base.", () => flag, "ROAD NORTH"); yield return null;
            }
            hud.RemoveWaypoint(wpF);
            // the long drive (sped up): about 2 sols, half the battery
            busy = true; UIState.Cinematic = true; UIState.Refresh();
            yield return Cinema.I.ToBlack(0.8f);
            Cinema.I.Caption("Driving 230 km north… The rover drives slowly and safely: about 2 sols on the road.", 3.5f);
            Sfx.Play("whoosh", 0.5f, 0.5f);
            Sol += 2; Game.Sky.TimeOfDay = 0.42f;
            rv.Battery = Mathf.Max(50f, rv.Battery - 45f); // (the long drive is sped up: you always arrive with enough to explore)
            rv.Park(gate, 90); yield return new WaitForSeconds(TestExpeditions ? 0.5f : 3.2f);
            UIState.Cinematic = false; UIState.Refresh();
            yield return Cinema.I.FromBlack(0.8f);
            busy = false;
            Cinema.I.Caption("Sol " + Sol + ": we made it! (In the game the crater is 1,900 times smaller than the real one.)", 4f);
            yield return hud.SayWait("We're here! This crater has strange groups of hills inside. Drive in and look for the light beam of our PARACHUTE!", 5);
            if (TestExpeditions) { yield return new WaitForSeconds(0.4f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(TestDir, "happy_ground.png")); yield return new WaitForSeconds(0.4f); }
            bool testShot = false;
            while (part != null && !part.Taken)
            {
                if (TestExpeditions && !busy && part.G)
                {   // test: stand by the parachute, take a picture, then take it
                    if (InRover) rv.Exit(); var p = part.G.transform.position; var near = MarsWorld.G(p.x - 5f, p.z - 3f, 0.1f);
                    player.Teleport(near, 90); player.LookAt(p); yield return new WaitForSeconds(0.8f);
                    if (!testShot) { testShot = true; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(TestDir, "happy_parachute.png")); yield return new WaitForSeconds(0.4f); }
                    part.G.GetComponent<Interactable>().Use();
                }
                guide.Focus(1, "Drive into the crater through the low WEST side of the rim. Find the PARACHUTE's light beam, get out (E) and HOLD E to take it.", () => part.G ? part.G.transform.position : XZ(H), "PARACHUTE");
                yield return null;
            }
            while (busy) yield return null;
            yield return hud.SayWait("Got it! But these hills are in such funny shapes... Drive out of the crater, any way you like, and I'll show you something!", 6);
            while (Vector2.Distance(new Vector2(PlayerXZPos.x, PlayerXZPos.z), H) < HR + 6f)
            {
                if (TestExpeditions) { rv.Park(gate, 270); if (!InRover) rv.Enter(); }
                guide.Focus(2, "Back in the rover (E) and drive out of the crater, any side you like.", () => gate, "OUT OF THE CRATER"); yield return null;
            }
            guide.Point(null, null);
            // MISSION DONE: up, up, up... it's a smile!
            yield return RevealFromSky(XZ(H), 165f, 3.2f, "Now look from up high…", "Two eyes… and a big SMILE!", "It's the HAPPY FACE of Mars!");
            yield return NovaTalk.Feel("WHERE DID YOU FIND IT?",
                (NovaMood.Kind.Happy, "Ha ha ha! Look, Mars is SMILING at us! You found our PARACHUTE inside the HAPPY FACE of Mars!"),
                (NovaMood.Kind.Wow, "Its real name is GALLE CRATER, and it is 230 km wide. NASA's Viking 1 spacecraft took its picture from space in 1976."),
                (NovaMood.Kind.Happy, "The scientists looked at the photo and laughed: a smiley face on Mars! Like Mars was saying: 'Have a nice day!' Since then everybody calls it the Happy Face."),
                (NovaMood.Kind.Talk, "But it is not really a face. The 'eyes' and the 'smile' are just hills and mountains. Your brain LOVES faces, so it joins them into one!"),
                (NovaMood.Kind.Brave, "And now we have the HEAT SHIELD and the PARACHUTE: everything we need to fly HOME!"));
            yield return AtlasCard.Show("THE HAPPY FACE CRATER", "Atlas/PIA04520", new Rect(0, 0.515f, 1, 0.485f), "Galle crater. Photo: NASA/JPL/Malin Space Science Systems, Mars Global Surveyor (PIA04520)",
                "Your find: our PARACHUTE. It slows the capsule down so we land softly in the ocean on Earth.",
                "The place: Galle crater, 230 km wide, a giant hole made by a space rock billions of years ago.",
                "NASA history: Viking 1 first photographed the smiley face in 1976. Mars Global Surveyor took this sharper photo later.",
                "The joke: the 'eyes' and 'smile' are only hills. You see the face only from high above. Scientists call this pareidolia.");
            // and the long drive home
            busy = true; UIState.Cinematic = true; UIState.Refresh();
            yield return Cinema.I.ToBlack(0.8f);
            Cinema.I.Caption("Driving 230 km home with the parachute… another 2 sols.", 3f);
            Sol += 2; rv.Battery = Mathf.Max(30f, rv.Battery - 40f);
            var home = pad ? pad.Spot + pad.transform.right * 9f : XZ(new Vector2(20, -20));
            rv.Park(MarsWorld.G(home.x, home.z), 180); if (!InRover) rv.Enter();
            yield return new WaitForSeconds(TestExpeditions ? 0.5f : 2.5f);
            UIState.Cinematic = false; UIState.Refresh();
            yield return Cinema.I.FromBlack(0.8f);
            busy = false;
            Object.Destroy(fg);
            happyActive = false;
            yield return hud.SayWait("Home again, with the heat shield AND the parachute. Our rocket is ready for the trip to Earth!", 5);
            guide.Complete();
            if (TestExpeditions) { Debug.Log("EXPTEST done, sol " + Sol + ", battery " + rv.Battery.ToString("0")); if (!TripsThenGoOn) { yield return new WaitForSeconds(1f); Application.Quit(); } }
        }
    }
}
