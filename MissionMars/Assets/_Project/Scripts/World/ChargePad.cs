using UnityEngine;

namespace MissionMars
{
    /// <summary>The ROVER CHARGING station next to the solar field. First it needs POWER: in mission 2 you lay a cable from the
    /// solar JUNCTION BOX to its socket. Then: park the rover, take the CHARGER CABLE from its holder (E), walk it to the rover
    /// and plug it into the orange CHARGE PORT on the rover's side (E). The battery fills from the Sun in the day, and slower
    /// from the base battery at night. Driving away pulls the plug out.
    /// Real numbers: the rover battery holds 20 kWh, the solar field gives about 4.8 kW at noon
    /// (Mars gets only about 43% of the sunlight Earth gets), so a full charge takes about 5 real hours. The game speeds it up.</summary>
    public class ChargePad : MonoBehaviour
    {
        public static ChargePad I;
        public Vector3 Spot;               // where the rover must stop (centre of the pad)
        public bool Charging { get; private set; }
        public float RatePerSec { get; private set; } // % per second right now
        /// <summary>Has the charger got power from the solar panels? (the cable from the junction box, mission 2)</summary>
        public static bool Powered;
        enum PlugAt { Holder, Hand, Rover }
        PlugAt plugAt; bool plugTaught, roverUseWas;
        Interactable holderUse, portUse; Transform port; LineRenderer lay; Renderer holderPlug;
        /// <summary>Plugged into the rover right now?</summary>
        public bool PluggedIn => plugAt == PlugAt.Rover;
        const float CordLen = 14f;
        Transform plug; LineRenderer cord; Light glow; Renderer bolt; Material boltOn, boltOff;
        float lastTen = -1; bool factSaid, blockSaid, noPowerSaid;
        Waypoint wp;
        TMPro.TextMeshPro sign; float signT;
        /// <summary>Height of the pad's top: the rover drives up onto it (it no longer sinks into the ground on a slope).</summary>
        public float DeckY { get; private set; }
        /// <summary>Is this world point on the pad (where the rover parks)?</summary>
        public bool OnDeck(Vector3 w) { var l = transform.InverseTransformPoint(w); return Mathf.Abs(l.x) < 2.9f && Mathf.Abs(l.z) < 3.3f; }
        /// <summary>"2:30": minutes and seconds.</summary>
        public static string Clock(float sec) { int s = Mathf.Max(0, Mathf.CeilToInt(sec)); return $"{s / 60}:{s % 60:00}"; }

        /// <summary>Build the pad at a ground point, facing `fwd`. `from` = the solar junction box (the cable starts there).</summary>
        public static ChargePad Build(Vector3 at, Vector3 fwd, Vector3 from, Transform parent)
        {
            var g = new GameObject("ChargingPad"); g.transform.SetParent(parent, false);
            g.transform.position = at; g.transform.rotation = Quaternion.LookRotation(fwd);
            var cp = g.AddComponent<ChargePad>(); I = cp; cp.Make(from); return cp;
        }

        void Make(Vector3 from)
        {
            var t = transform;
            // stand ON the ground: on a slope the pad rests on its highest point and a concrete base fills the gap on the low side
            float hi = float.MinValue, lo = float.MaxValue;
            for (int ix = -3; ix <= 3; ix++)
                for (int iz = -3; iz <= 3; iz++)
                { var w = t.TransformPoint(new Vector3(ix * 1.05f, 0, iz * 1.15f)); float h = MarsTerrain.H(w.x, w.z); hi = Mathf.Max(hi, h); lo = Mathf.Min(lo, h); }
            t.position = new Vector3(t.position.x, hi, t.position.z);
            if (hi - lo > 0.03f)
            {
                float depth = hi - lo + 0.35f;
                ProcMesh.Prim(PrimitiveType.Cube, "Foundation", t, new Vector3(0, 0.02f - depth / 2f, 0), new Vector3(6.7f, depth, 7.3f), R.HullDark, null, true);
            }
            DeckY = hi + 0.1f;
            Spot = t.position;
            var prefab = R.Model("P_ChargingStation");
            if (prefab)
            {   // the team's own model (made with ChatGPT): scale it so the whole station is about 6 m wide
                var m = Instantiate(prefab, t, false); m.name = "Model";
                var b = Util.Bounds(m);
                m.transform.localScale = Vector3.one * (6f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)));
                b = Util.Bounds(m);
                m.transform.position += new Vector3(t.position.x - b.center.x, t.position.y - b.min.y + 0.02f, t.position.z - b.center.z);
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else
            {   // fallback: a flat pad with stripes and a post
                ProcMesh.Prim(PrimitiveType.Cube, "Pad", t, new Vector3(0, 0.06f, 0), new Vector3(5f, 0.12f, 6f), R.Floor, null, false);
                foreach (int s in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(s * 2.4f, 0.13f, 0), new Vector3(0.2f, 0.02f, 6f), R.Orange, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Post", t, new Vector3(-3.2f, 0.8f, 1.8f), new Vector3(0.5f, 1.6f, 0.5f), R.Panel);
            }
            // a big glowing lightning bolt on the ground: off (dim) when free, bright green while charging
            boltOff = R.Emissive(new Color(0.1f, 0.12f, 0.1f), new Color(0.2f, 0.5f, 0.25f));
            boltOn = R.Emissive(Color.black, new Color(0.4f, 3.2f, 0.9f));
            if (!prefab) { var boltGo = ProcMesh.Prim(PrimitiveType.Cube, "Bolt", t, new Vector3(0, 0.16f, 0), new Vector3(0.5f, 0.02f, 2.2f), boltOff, new Vector3(0, 25, 0), false); bolt = boltGo.GetComponent<Renderer>(); }
            glow = new GameObject("ChargeGlow").AddComponent<Light>(); glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, 2.5f, 0);
            glow.type = LightType.Point; glow.range = 9; glow.intensity = 0; glow.color = new Color(0.4f, 1f, 0.6f);
            // the plug lives at the post (left side of the pad) and jumps onto the rover while charging
            plug = new GameObject("Plug").transform; plug.SetParent(t, false); plug.localPosition = new Vector3(-3.1f, 1.1f, 1.8f);
            cord = new GameObject("Cord").AddComponent<LineRenderer>(); cord.transform.SetParent(t, false);
            cord.material = R.Lit(new Color(0.95f, 0.45f, 0.12f), 0.4f); cord.widthMultiplier = 0.09f; cord.positionCount = 20; cord.enabled = false;
            // the power cable from the solar JUNCTION BOX, lying on the ground
            lay = new GameObject("PadCable").AddComponent<LineRenderer>(); lay.transform.SetParent(t, false); lay.enabled = false; // shown when a saved game already has the cable
            lay.material = R.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f); lay.widthMultiplier = 0.12f;
            int n = 24; lay.positionCount = n; var end = plug.position;
            for (int i = 0; i < n; i++) { var p = Vector3.Lerp(from, end, i / (n - 1f)); p.y = MarsTerrain.H(p.x, p.z) + 0.07f; lay.SetPosition(i, p); }
            // a big sign so kids find it from far away
            sign = MarsWorld.World3DText(t, new Vector3(0, 4.2f, 0), "ROVER CHARGING\n<size=60%>park the rover here: it charges by itself</size>", 3.2f, new Color(0.5f, 1f, 0.6f));
            sign.gameObject.AddComponent<Billboard>();
            // the CHARGER CABLE holder: a post with the orange plug on top. Take it (E) and carry it to the rover.
            var holder = new GameObject("ChargerCableHolder").transform; holder.SetParent(t, false); holder.localPosition = new Vector3(plug.localPosition.x, 0, plug.localPosition.z);
            ProcMesh.Prim(PrimitiveType.Cube, "Post", holder, new Vector3(0, 0.5f, 0), new Vector3(0.22f, 1.0f, 0.22f), R.HullDark, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Coil", holder, new Vector3(0, 0.75f, 0.16f), new Vector3(0.42f, 0.06f, 0.42f), R.Lit(new Color(0.95f, 0.45f, 0.12f), 0.4f), new Vector3(90, 0, 0), false);
            holderPlug = ProcMesh.Prim(PrimitiveType.Cube, "Plug", holder, new Vector3(0, 1.1f, 0), new Vector3(0.16f, 0.2f, 0.16f), R.Orange, null, false).GetComponent<Renderer>();
            if (C_Models.Has("lander_charger"))
            {   // the team's model of the charger post (screen, status light, the plug): it faces the pad
                foreach (Transform c in holder) c.gameObject.SetActive(false);
                var toPad = t.position - holder.position; toPad.y = 0;
                var cm = Util.PlaceModel("P_Models/lander_charger", holder.position, 1.95f, Quaternion.LookRotation(toPad.sqrMagnitude > 0.01f ? toPad : t.forward).eulerAngles.y, holder, true, true);
                foreach (var c in cm.GetComponentsInChildren<Transform>()) if (c.name == "plug") { var pr = c.GetComponentInChildren<Renderer>(); if (pr) { holderPlug = pr; plug.position = pr.bounds.center; } }
            }
            holderUse = Interactable.Add(holder.gameObject, "Take", "the CHARGER CABLE", TakePlug); holderUse.Range = 3.5f;
            Powered = Game.ExploreBase; // the story turns it on (mission 2 cable, or a saved game after it)
        }

        /// <summary>The charger gets power. showCable: draw the cable from the junction box (a saved game; when you lay it yourself, your own cable stays).</summary>
        public void SetPowered(bool on, bool showCable) { Powered = on; if (lay) lay.enabled = on && showCable; }

        /// <summary>The orange CHARGE PORT on the rover's side (made the first time it is needed).</summary>
        void EnsurePort(Rover rv)
        {
            if (port) return;
            port = new GameObject("ChargePort").transform; port.SetParent(rv.transform, false); port.localPosition = new Vector3(-1.3f, 1.1f, -0.6f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Port", port, Vector3.zero, new Vector3(0.26f, 0.03f, 0.26f), R.Emissive(new Color(0.9f, 0.4f, 0.1f), new Color(2.2f, 0.8f, 0.1f)), new Vector3(0, 0, 90), false);
            var bc = port.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(-0.15f, 0, 0); bc.size = new Vector3(0.8f, 1.2f, 1.6f); bc.isTrigger = true;
            portUse = Interactable.Add(port.gameObject, "Plug the charger cable into", "the ROVER CHARGE PORT", UsePort, 0, false); portUse.Range = 3.5f; portUse.enabled = false;
        }

        void TakePlug()
        {
            if (!Powered) { if (Game.Hud) Game.Hud.Say("The charger has no power yet! In mission 2 you lay a CABLE from our OLD LANDER to the ROVER CHARGER socket. After that you can charge any time.", 6); Sfx.Play("error", 0.5f); return; }
            // no carrying: the cable plugs in by itself when the rover stops on the pad
            if (Game.Hud) Game.Hud.Say("Easy! Just DRIVE the rover onto this green pad and stop. The cable plugs in by itself and charging starts.", 5);
            Sfx.Play("click", 0.7f, 0.8f);
        }
        void UsePort()
        {
            var rv = MarsWorld.TheRover; if (!rv) return;
            if (plugAt == PlugAt.Rover) { Unplug("Unplugged."); return; }
            if (plugAt != PlugAt.Hand) return;
            if (Vector3.Distance(plug.position, port.position) > CordLen - 1f) { if (Game.Hud) Game.Hud.Say("The cable is too short! Park the rover on the CHARGING PAD first.", 4); return; }
            LeaveHand(); plugAt = PlugAt.Rover; Sfx.Play("build", 0.6f); Sfx.Play("powerup", 0.45f, 1.5f);
            if (Game.Hud) Game.Hud.Toast("CHARGER PLUGGED IN", "Power from the lander's solar wings flows into the rover battery.", "power", HC.Green);
        }
        void LeaveHand() { var rv = MarsWorld.TheRover; if (plugAt == PlugAt.Hand && rv && rv.Use) rv.Use.enabled = roverUseWas; }
        void Unplug(string why)
        {
            LeaveHand(); plugAt = PlugAt.Holder; Sfx.Play("click", 0.6f, 0.7f);
            if (Game.Hud && !string.IsNullOrEmpty(why)) Game.Hud.Say(why, 3);
        }
        /// <summary>Tests and automatic runs: plug straight into the parked rover.</summary>
        public void PlugIn() { var rv = MarsWorld.TheRover; if (!rv) return; EnsurePort(rv); Powered = true; LeaveHand(); plugAt = PlugAt.Rover; }

        void Update()
        {
            var rv = MarsWorld.TheRover; if (!rv) return;
            EnsurePort(rv);
            var pl = Game.Player;
            // the plug: in its holder, in your hand, or in the rover
            if (plugAt == PlugAt.Hand && (!pl || rv.Driving || Vector3.Distance(pl.transform.position, plug.position) > CordLen))
                Unplug(rv.Driving ? "" : "The charger cable is only 14 m long! It rolled back into its holder.");
            // EASY CHARGING: park the rover on the pad and stop: the cable plugs in by itself. Drive off the pad: it unplugs.
            bool parked = OnDeck(rv.transform.position) && Mathf.Abs(rv.Speed) < 0.4f;
            if (plugAt != PlugAt.Rover && parked && Powered)
            {
                LeaveHand(); plugAt = PlugAt.Rover; Sfx.Play("build", 0.6f); Sfx.Play("powerup", 0.45f, 1.5f);
                if (Game.Hud && rv.Battery < 99.9f) Game.Hud.Toast("CHARGER PLUGGED IN", "The rover is parked on the pad: the lander's solar wings fill its battery.", "power", HC.Green);
            }
            if (parked && !Powered && !noPowerSaid && Game.Hud) { noPowerSaid = true; Game.Hud.Say("The charger has no power yet! Lay a CABLE from our OLD LANDER's power box to the ROVER CHARGER socket (mission 2). Then just park here to charge.", 6); Sfx.Play("error", 0.5f); }
            if (!OnDeck(rv.transform.position)) noPowerSaid = false;
            if (plugAt == PlugAt.Rover && (!OnDeck(rv.transform.position) || Vector3.Distance(plug.position, port.position) > CordLen))
                Unplug(rv.Battery < 99.9f ? "Unplugged: you drove off the charging pad." : "");
            holderUse.enabled = plugAt == PlugAt.Holder;
            if (holderPlug) holderPlug.enabled = plugAt == PlugAt.Holder;
            portUse.enabled = false; // nothing to plug by hand any more
            portUse.Verb = plugAt == PlugAt.Rover ? "Unplug the charger cable from" : "Plug the charger cable into";
            // the power comes from the OLD LANDER: folded wings (storm) or dusty wings give no charge, and NOVA tells you why
            var lp = LanderPower.I; bool wingsFolded = lp && !lp.Open, wingsDusty = lp && lp.Dust > 0.3f;
            bool blocked = Powered && plugAt == PlugAt.Rover && rv.Battery < 99.9f && (wingsFolded || wingsDusty);
            if (blocked && !blockSaid && Game.Hud && !Game.Hud.Talking)
            {
                blockSaid = true; Sfx.Play("error", 0.5f);
                Game.Hud.Say(wingsFolded ? "The rover can't charge now: the lander folded its solar wings to hide from the dust storm. Wait until the storm is over!"
                    : "Oh no! The dust storm covered our LANDER's solar wings with dust, so the rover can't charge. Go to the lander and press E at each wing to brush it clean!", 8);
            }
            if (!blocked) blockSaid = false;
            bool want = Powered && plugAt == PlugAt.Rover && rv.Battery < 99.9f && !blocked;
            if (want != Charging) { Charging = want; Sfx.Play(want ? "powerup" : "click", 0.45f, want ? 1.5f : 1f); if (want) lastTen = Mathf.Floor(rv.Battery / 10f); }
            // day: straight from the solar panels. Night: slowly from the base battery. Dust storms block the Sun.
            float sun = Game.Sky ? Mathf.Clamp01(Game.Sky.Day) : 1f, dust = Game.Sky ? Game.Sky.DustStorm : 0f;
            RatePerSec = (sun > 0.2f ? Mathf.Lerp(0.6f, 1.6f, sun) : 0.5f) * Mathf.Lerp(1f, 0.4f, dust);
            if (Charging)
            {
                rv.Battery = Mathf.Min(100f, rv.Battery + RatePerSec * Time.deltaTime);
                float ten = Mathf.Floor(rv.Battery / 10f);
                if (ten > lastTen) { lastTen = ten; Sfx.Play("beep", 0.4f, 0.9f + ten * 0.05f); }
                if (rv.Battery >= 99.9f) { Sfx.Play("success", 0.6f); if (Game.Hud) Game.Hud.Toast("ROVER BATTERY FULL", "100%: ready for a long drive!", "power", HC.Green); }
                if (!factSaid && Game.Hud && !Game.Hud.Talking)
                {
                    factSaid = true;
                    Game.Hud.Say("Charging! The power comes from our OLD LANDER's solar wings. Mars gets less than half the sunlight Earth gets, so filling the rover's 20 kWh battery really takes many hours. We speed it up!", 7);
                }
            }
            // the orange cord: from the holder to your hand, or to the rover's charge port (it sags down toward the ground)
            cord.enabled = plugAt != PlugAt.Holder && pl;
            if (cord.enabled)
            {
                var a = plug.position;
                var b = plugAt == PlugAt.Rover ? port.position : pl.transform.position + Vector3.up * 1.0f + pl.transform.right * 0.35f;
                float sag = Mathf.Min(1.0f, 0.15f + Vector3.Distance(a, b) * 0.08f);
                for (int i = 0; i < cord.positionCount; i++)
                {
                    float k = i / (cord.positionCount - 1f); var p = Vector3.Lerp(a, b, k); p.y -= Mathf.Sin(k * Mathf.PI) * sag;
                    p.y = Mathf.Max(p.y, MarsTerrain.H(p.x, p.z) + 0.05f); cord.SetPosition(i, p);
                }
            }
            if (Time.time > signT)
            {   // the sign and the prompt show what is going on, and how long until the battery is full
                signT = Time.time + 0.5f;
                if (sign) sign.text = !Powered ? "ROVER CHARGER\n<size=60%>no power yet: lay its cable from the lander</size>"
                    : blocked ? (wingsFolded ? "NO CHARGE\n<size=60%>lander wings folded: dust storm</size>" : "NO CHARGE\n<size=60%>lander wings are dusty: brush them clean</size>")
                    : Charging ? $"CHARGING {Mathf.FloorToInt(rv.Battery)}%\n<size=60%>full in {Clock(SecondsToFull(rv.Battery))}</size>"
                    : PluggedIn ? "ROVER FULL\n<size=60%>drive off when you are ready</size>"
                    : "ROVER CHARGING\n<size=60%>park the rover here: it charges by itself</size>";
                holderUse.Label = Powered ? "the CHARGER (park the rover on the pad)" : "the CHARGER (no power yet)";
                if (portUse) portUse.Label = Charging ? $"the ROVER ({Mathf.FloorToInt(rv.Battery)}%, full in {Clock(SecondsToFull(rv.Battery))})" : "the ROVER CHARGE PORT";
            }
            if (bolt) bolt.sharedMaterial = Charging && Mathf.Repeat(Time.time * 1.5f, 1f) < 0.7f ? boltOn : boltOff;
            glow.intensity = Mathf.MoveTowards(glow.intensity, Charging ? 3f : 0f, Time.deltaTime * 6f);
            // low battery: a green marker shows the way to the pad
            if (Game.Hud)
            {
                if (wp == null) { wp = Game.Hud.AddWaypoint("CHARGING PAD", () => Spot + Vector3.up * 2f, HC.Green); }
                wp.On = Powered && rv.Battery < 25f && !Charging && rv.Driving;
            }
        }

        /// <summary>Seconds until the battery is full at today's charging speed.</summary>
        public float SecondsToFull(float battery) => RatePerSec > 0.01f ? (100f - battery) / RatePerSec : 0f;
    }
}
