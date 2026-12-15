using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>A cartoon crew rover the player can drive: W/S drive, A/D steer, E get in / get out.
    /// Real NASA crew rovers (the Apollo Lunar Roving Vehicle) let astronauts travel much farther than on foot.</summary>
    public class Rover : MonoBehaviour
    {
        public bool Driving { get; private set; }
        public bool Turbo;                 // Astronaut Pass reward: hold SHIFT for extra speed
        public float MaxSpeed = 9f; // about 32 km/h: real Mars rovers drive slowly and carefully
        public Interactable Use;
        /// <summary>Battery in % (20 kWh when full). Driving uses it up; the CHARGING PAD by the solar panels fills it.</summary>
        public float Battery = 60f;
        public float Speed => speed;
        /// <summary>About how far the battery still takes you at full speed, in km.</summary>
        public float RangeKm => Battery / 0.55f * MaxSpeed / 1000f;
        bool lowSaid, emptySaid;
        public System.Action OnFirstDrive;
        /// <summary>The player has driven the rover at least once.</summary>
        public bool EverDriven => everDriven;
        readonly List<Transform> wheels = new List<Transform>();
        float tireRadius = 0.48f;
        float speed, yaw, camYaw, steepSaid = -99; Vector3 camPos; int enterFrame; bool everDriven;
        AudioSource hum, crunch; Light headlight;
        /// <summary>The battery is empty: the rover can only crawl (about 3 m/s) on its small emergency reserve.</summary>
        public bool Crawling => Battery <= 0f;

        public static Rover Create(Vector3 pos, float yawDeg, Transform parent)
        {
            var g = new GameObject("Rover"); g.transform.SetParent(parent, false);
            var r = g.AddComponent<Rover>(); r.Build(); r.yaw = yawDeg; r.Place(pos, true);
            return r;
        }

        /// <summary>The team's bought rover model (Assets/Paid, not in git). It is long along its X axis with the cabin at -X: turn it so the cabin faces +Z.</summary>
        bool BuildModel()
        {
            // (Dec 13 2026) the team's rover WITH its own cargo trailer (MissionMars_Crew_Rover.glb: the same rover, a trailer hitched behind);
            // without it, the old rover model and a cargo bed made in code
            var prefab = C_Models.Prefab("MissionMars_Crew_Rover"); bool withTrailer = prefab;
            if (!prefab) prefab = R.Model("P_MarsBaseCrewRover"); if (!prefab) return false;
            var m = Instantiate(prefab, transform, false); m.name = "Model";
            Transform Part(string n) { foreach (var c in m.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
            // (Dec 14) the newer model: "Rover" (its 6 wheels under Suspension_/Steering_/Wheel_) + "CargoTrailer" with 3 cargo cradles, built in metres
            bool v2 = withTrailer && Part("Rover") && Part("CargoTrailer");
            var body = v2 ? Part("Rover") : withTrailer ? (Part("Original MarsBaseCrewRover") ?? m.transform) : m.transform;
            var trailer = v2 ? Part("CargoTrailer") : withTrailer ? Part("Cargo trailer") : null;
            if (trailer)
            {   // turn it so the trailer is BEHIND (-Z): the cabin then faces forward
                var d = Util.Bounds(trailer.gameObject).center - Util.Bounds(body.gameObject).center; d.y = 0;
                m.transform.localRotation = Quaternion.Euler(0, Vector3.SignedAngle(d, Vector3.back, Vector3.up), 0) * m.transform.localRotation;
            }
            else m.transform.localRotation = Quaternion.Euler(0, -90, 0); // cabin to the front (+Z)
            var b = Util.Bounds(body.gameObject); // the size comes from the ROVER only (the trailer is extra)
            if (!v2) m.transform.localScale *= 4.8f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)); // (the newer model is already in metres)
            b = Util.Bounds(body.gameObject);
            m.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            b = Util.Bounds(body.gameObject);
            foreach (var part in (v2 ? m.transform : body).GetComponentsInChildren<Transform>())
                if (part.name.StartsWith(v2 ? "Wheel_" : "Tire_")) wheels.Add(part);
            if (v2)
            {   // the trailer's 3 cargo cradles, front to back: the rocket parts ride on them
                foreach (var n in new[] { "Cradle_EngineNozzle", "Cradle_FuelPump", "Cradle_FlightComputer" }) { var c = Part(n); if (c) cradles.Add(c); }
                cradles.Sort((x, y) => transform.InverseTransformPoint(y.position).z.CompareTo(transform.InverseTransformPoint(x.position).z));
                Debug.Log($"[Rover] new model: body {b.size:F2}, {wheels.Count} wheels, {cradles.Count} cradles");
            }
            if (wheels.Count > 0) tireRadius = Util.Bounds(wheels[0].gameObject).extents.y;
            var bc = gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
            if (trailer)
            {   // the model's trailer is the cargo bed: cargo rides on its deck
                var deck = Part("White flatbed deck"); var db = Util.Bounds(deck ? deck.gameObject : trailer.gameObject);
                var bed = new GameObject("CargoBed").transform; bed.SetParent(transform, false);
                var lc = transform.InverseTransformPoint(db.center); float top = transform.InverseTransformPoint(db.max).y;
                bed.localPosition = new Vector3(lc.x, top - 0.92f, lc.z); Cargo = bed;
            }
            else BuildCargoBed(transform.InverseTransformPoint(b.min).z);
            Use = Interactable.Add(gameObject, "Drive", "MARS ROVER", Enter, 0, false); Use.Range = 5.5f;
            headlight = new GameObject("Headlight").AddComponent<Light>(); headlight.transform.SetParent(transform, false);
            headlight.transform.localPosition = new Vector3(0, b.size.y * 0.6f, b.max.z + 0.2f); headlight.transform.localRotation = Quaternion.Euler(12, 0, 0);
            headlight.type = LightType.Spot; headlight.spotAngle = 70; headlight.range = 30; headlight.intensity = 0; headlight.shadows = LightShadows.None;
            return true;
        }

        /// <summary>The CARGO BED behind the rover: a flat bed with orange rails on two wheels, hitched to the back. Rocket parts ride here.</summary>
        public Transform Cargo;
        /// <summary>Where cargo place i (0..2) is, in the rover's own space.</summary>
        readonly List<Transform> cradles = new List<Transform>();
        public Vector3 CargoSlot(int i) => cradles.Count > 0
            ? transform.InverseTransformPoint(CradleTop(cradles[Mathf.Clamp(i, 0, cradles.Count - 1)]))
            : Cargo ? transform.InverseTransformPoint(Cargo.TransformPoint(new Vector3(0, 0.95f, 0.75f - Mathf.Clamp(i, 0, 2) * 0.8f))) : new Vector3(0, 2.2f, 0.9f - i * 1.1f);
        static Vector3 CradleTop(Transform c) { var r = c.GetComponent<Renderer>(); var b = r ? r.bounds : Util.Bounds(c.gameObject); return new Vector3(b.center.x, b.max.y + 0.05f, b.center.z); }
        void BuildCargoBed(float rearZ)
        {
            var bed = new GameObject("CargoBed").transform; bed.SetParent(transform, false); bed.localPosition = new Vector3(0, 0, rearZ - 1.45f); Cargo = bed;
            var white = R.Lit(new Color(0.88f, 0.89f, 0.9f), 0.45f, 0.35f); var dark = R.Lit(new Color(0.13f, 0.13f, 0.14f), 0.2f, 0.1f);
            var steel = R.Lit(new Color(0.55f, 0.57f, 0.6f), 0.6f, 0.85f);
            ProcMesh.Prim(PrimitiveType.Cube, "Bed", bed, new Vector3(0, 0.86f, 0), new Vector3(2.1f, 0.12f, 2.5f), white, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Underframe", bed, new Vector3(0, 0.74f, 0), new Vector3(1.6f, 0.14f, 2.3f), steel, null, false);
            foreach (int s in new[] { -1, 1 })
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Rail", bed, new Vector3(s * 1.02f, 1.1f, 0), new Vector3(0.07f, 0.36f, 2.5f), white, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "RailStripe", bed, new Vector3(s * 1.03f, 1.16f, 0), new Vector3(0.075f, 0.08f, 2.4f), R.Orange, null, false);
                var w = ProcMesh.Prim(PrimitiveType.Cylinder, "Wheel", bed, new Vector3(s * 1.2f, 0.44f, -0.15f), new Vector3(0.88f, 0.14f, 0.88f), dark, new Vector3(0, 0, 90), false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Hub", bed, new Vector3(s * 1.29f, 0.44f, -0.15f), new Vector3(0.36f, 0.03f, 0.36f), steel, new Vector3(0, 0, 90), false);
                ProcMesh.Prim(PrimitiveType.Cube, "Fender", bed, new Vector3(s * 1.2f, 0.93f, -0.15f), new Vector3(0.24f, 0.05f, 1.05f), white, null, false);
            }
            ProcMesh.Prim(PrimitiveType.Cube, "BackRail", bed, new Vector3(0, 1.1f, -1.22f), new Vector3(2.1f, 0.36f, 0.07f), white, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "FrontRail", bed, new Vector3(0, 1.0f, 1.22f), new Vector3(2.1f, 0.16f, 0.07f), white, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Hitch", bed, new Vector3(0, 0.68f, 1.55f), new Vector3(0.22f, 0.14f, 0.75f), steel, null, false);
            foreach (int s in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "Lamp", bed, new Vector3(s * 0.8f, 0.86f, -1.27f), new Vector3(0.22f, 0.08f, 0.03f), R.Emissive(Color.black, new Color(2.5f, 0.3f, 0.2f)), null, false);
            foreach (var r in bed.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void Build()
        {
            if (BuildModel()) return;
            var t = transform;
            var white = R.Lit(new Color(0.95f, 0.95f, 0.97f), 0.55f, 0.05f);
            var rubber = R.Lit(new Color(0.12f, 0.12f, 0.13f), 0.15f, 0f);
            var glass = R.Emissive(new Color(0.25f, 0.55f, 0.8f), new Color(0.05f, 0.25f, 0.45f), 0.95f);
            ProcMesh.Prim(PrimitiveType.Cube, "Chassis", t, new Vector3(0, 0.95f, 0), new Vector3(2.2f, 0.55f, 4.0f), white, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(0, 1.02f, 0), new Vector3(2.24f, 0.14f, 4.04f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Cabin", t, new Vector3(0, 1.45f, 0.55f), new Vector3(1.9f, 1.35f, 2.1f), glass, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "CabinRing", t, new Vector3(0, 1.25f, 0.55f), new Vector3(2.0f, 0.06f, 2.2f), white, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Cargo", t, new Vector3(0, 1.45f, -1.35f), new Vector3(1.9f, 0.55f, 1.2f), R.Panel, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Bumper", t, new Vector3(0, 0.8f, 2.05f), new Vector3(2.0f, 0.22f, 0.15f), R.HullDark, null, false);
            for (int s = -1; s <= 1; s += 2)
                ProcMesh.Prim(PrimitiveType.Cube, "Lamp", t, new Vector3(s * 0.7f, 1.0f, 2.03f), new Vector3(0.35f, 0.16f, 0.05f), R.Emissive(Color.black, new Color(2.5f, 2.4f, 2f)), null, false);
            // antenna with a little dish (talks to Earth through orbiters)
            ProcMesh.Prim(PrimitiveType.Cylinder, "Mast", t, new Vector3(-0.65f, 2.0f, -1.5f), new Vector3(0.05f, 0.45f, 0.05f), R.HullDark, null, false);
            var dish = ProcMesh.MeshObj("Dish", ProcMesh.Dome(16, 5, 0), white, t);
            dish.transform.localPosition = new Vector3(-0.65f, 2.5f, -1.5f); dish.transform.localScale = new Vector3(0.45f, 0.15f, 0.45f); dish.transform.localEulerAngles = new Vector3(-60, 0, 0);
            ProcMesh.Prim(PrimitiveType.Sphere, "Beacon", t, new Vector3(0.65f, 1.8f, -1.6f), Vector3.one * 0.18f, R.Emissive(Color.black, new Color(3f, 1.2f, 0.2f)), null, false);
            // 6 big wheels (they spin when you drive)
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k++)
                {
                    var w = new GameObject("Wheel").transform; w.SetParent(t, false); w.localPosition = new Vector3(s * 1.28f, 0.48f, k * 1.45f);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Tyre", w, Vector3.zero, new Vector3(0.95f, 0.17f, 0.95f), rubber, new Vector3(0, 0, 90), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Hub", w, new Vector3(s * 0.18f, 0, 0), new Vector3(0.42f, 0.03f, 0.42f), R.Orange, new Vector3(0, 0, 90), false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Spoke", w, new Vector3(s * 0.19f, 0, 0), new Vector3(0.02f, 0.75f, 0.1f), R.HullDark, null, false);
                    wheels.Add(w);
                }
            var bc = gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.2f, 0); bc.size = new Vector3(2.8f, 2.0f, 4.3f);
            Use = Interactable.Add(gameObject, "Drive", "MARS ROVER", Enter, 0, false); Use.Range = 5.5f;
            headlight = new GameObject("Headlight").AddComponent<Light>(); headlight.transform.SetParent(t, false);
            headlight.transform.localPosition = new Vector3(0, 1.3f, 2.2f); headlight.transform.localRotation = Quaternion.Euler(12, 0, 0);
            headlight.type = LightType.Spot; headlight.spotAngle = 70; headlight.range = 30; headlight.intensity = 0; headlight.shadows = LightShadows.None;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        public void Park(Vector3 position, float heading)
        {
            yaw = heading;
            Place(position, true);
        }

        Quaternion groundRot = Quaternion.identity; float lift, pitch, roll; bool onBump;
        void Place(Vector3 p, bool snap)
        {
            p.y = MarsTerrain.H(p.x, p.z);
            var n = MarsTerrain.Normal(p.x, p.z);
            var q = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, 0.8f)) * Quaternion.Euler(0, yaw, 0);
            groundRot = snap ? q : Quaternion.Slerp(groundRot, q, Time.deltaTime * 8);
            // small rocks: the wheels roll UP over the rock and DOWN again (the rover lifts and tilts)
            float fl = 0, fr = 0, rl = 0, rrr = 0;
            if (!snap)
            {
                var f = groundRot * Vector3.forward; var r = groundRot * Vector3.right;
                Vector3 FL = p + f * 1.45f - r * 1.2f, FR = p + f * 1.45f + r * 1.2f, RL = p - f * 1.45f - r * 1.2f, RR = p - f * 1.45f + r * 1.2f;
                foreach (var b in MarsWorld.Bumps)
                {
                    if (Mathf.Abs(b.x - p.x) > 4f || Mathf.Abs(b.y - p.z) > 4f) continue;
                    float H(Vector3 w) { float d = Vector2.Distance(new Vector2(w.x, w.z), new Vector2(b.x, b.y)) / (b.z + tireRadius); return d < 1 ? b.w * Mathf.Sqrt(1 - d * d) : 0; }
                    fl = Mathf.Max(fl, H(FL)); fr = Mathf.Max(fr, H(FR)); rl = Mathf.Max(rl, H(RL)); rrr = Mathf.Max(rrr, H(RR));
                }
            }
            // lift so the wheel that is on the rock stays ON the rock (the tilt below takes care of the others)
            float tLift = (fl + fr + rl + rrr) / 4f + Mathf.Max(Mathf.Max(fl, fr), Mathf.Max(rl, rrr)) * 0.3f;
            var pad = ChargePad.I; if (pad && pad.OnDeck(p)) tLift = Mathf.Max(tLift, pad.DeckY - p.y); // up on the charging pad, not sunk into it
            float tPitch = Mathf.Atan2(((fl + fr) - (rl + rrr)) / 2f, 2.9f) * Mathf.Rad2Deg;
            float tRoll = Mathf.Atan2(((fl + rl) - (fr + rrr)) / 2f, 2.4f) * Mathf.Rad2Deg;
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 14);
            lift = Mathf.Lerp(lift, tLift, k); pitch = Mathf.Lerp(pitch, tPitch, k); roll = Mathf.Lerp(roll, tRoll, k);
            bool bump = tLift > 0.12f;
            if (bump && !onBump && Driving) { Sfx.Play("thud", 0.35f, 1.3f); if (Game.Player) Game.Player.Shake(0.08f, 0.2f); }
            onBump = bump;
            transform.position = p + Vector3.up * lift;
            transform.rotation = groundRot * Quaternion.Euler(-pitch, 0, roll);
        }

        AudioSource Src(string n, AudioClip c)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false);
            var a = g.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; return a;
        }

        float camPitch = 14f, lookT = -99;
        public void Enter()
        {
            var p = Game.Player; if (!p || Driving) return;
            Driving = true; enterFrame = Time.frameCount;
            UIState.Refresh();
            p.Frozen = true; Use.enabled = false; GetComponent<BoxCollider>().enabled = false;
            speed = 0; camYaw = 0; camPitch = 14f; lookT = -99;
            camPos = transform.position + Vector3.up * 3.5f - transform.forward * 9f;
            headlight.intensity = 6;
            if (!hum) { hum = Src("EvMotor", A_EvSound.Motor); crunch = Src("EvGravel", A_EvSound.Gravel); }
            hum.volume = 0; crunch.volume = 0; hum.Play(); crunch.Play();
            Sfx.Play("powerup", 0.4f, 1.3f);
            if (!everDriven) { everDriven = true; OnFirstDrive?.Invoke(); }
        }

        /// <summary>Get out next to the rover.</summary>
        public void Exit()
        {
            var p = Game.Player; if (!Driving) return;
            Driving = false; UIState.Refresh(); Use.enabled = true; speed = 0; GetComponent<BoxCollider>().enabled = true;
            headlight.intensity = 0;
            if (hum) hum.Stop(); if (crunch) crunch.Stop();
            if (!p) return;
            var side = transform.position - transform.right * 2.8f; // the door is on the LEFT side
            side.y = MarsTerrain.H(side.x, side.z) + 0.1f;
            p.Cam.transform.localPosition = Vector3.zero; p.Cam.transform.localRotation = Quaternion.identity;
            p.Teleport(side, yaw);
            p.Frozen = false;
            Sfx.Play("thud", 0.3f, 1.2f);
        }

        void Update()
        {
            if (!Driving) return;
            var p = Game.Player; if (!p) return;
            float dt = Time.deltaTime;
            bool control = !Game.InMenu && !UIState.Modal && !UIState.Cinematic && !Game.Paused;
            float th = 0, st = 0;
            if (control)
            {
                if (RoverDash.Held(KeyCode.W)) th += 1;
                if (RoverDash.Held(KeyCode.S)) th -= 1;
                if (RoverDash.Held(KeyCode.D)) st += 1;
                if (RoverDash.Held(KeyCode.A)) st -= 1;
            }
            // in a dust storm you cannot see far, so you drive slowly (the thin air itself cannot push the rover)
            float dust = Game.Sky ? Game.Sky.DustStorm : 0;
            bool boosting = control && Turbo && RoverDash.Held(KeyCode.LeftShift);
            float max = MaxSpeed * (boosting ? 1.6f : 1f) * Mathf.Lerp(1f, 0.55f, dust);
            // the battery: faster = more power used. Empty: only a slow crawl on the emergency reserve.
            Battery = Mathf.Max(0f, Battery - (0.02f + 0.55f * Mathf.Abs(speed) / MaxSpeed) * dt);
            if (Battery <= 0f) max = Mathf.Min(MaxSpeed, 3f) * Mathf.Lerp(1f, 0.55f, dust); // crawl on the reserve (no turbo): slow, but you are never stuck
            if (Battery < 25f && !lowSaid && Game.Hud) { lowSaid = true; Game.Hud.Warn("ROVER BATTERY LOW", 4, false); Game.Hud.Say(ChargePad.Powered ? "Low battery! Follow the green marker to the CHARGING PAD." : "Low battery! Drive back home slowly.", 6); }
            if (Battery > 40f) lowSaid = false;
            if (Battery <= 0f && !emptySaid && Game.Hud) { emptySaid = true; Game.Hud.Warn("ROVER BATTERY EMPTY", 4); Game.Hud.Say(ChargePad.Powered ? "Battery empty! Crawl slowly onto the green CHARGING PAD." : "Battery empty! We can only crawl home slowly.", 6); }
            if (Battery > 5f) emptySaid = false;
            float target = th > 0 ? max : th < 0 ? -max * 0.45f : 0;
            float rate = Mathf.Abs(target) > Mathf.Abs(speed) ? 6f : 11f;
            speed = Mathf.MoveTowards(speed, target, rate * dt);
            yaw += st * Mathf.Clamp01(Mathf.Abs(speed) / 3f) * 75f * dt * (speed < 0 ? -1 : 1);

            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var pos = transform.position;
            var step = fwd * speed * dt;
            // bump into big rocks and buildings (but drive up gentle hills)
            if (Mathf.Abs(speed) > 0.2f)
            {
                var dir = fwd * Mathf.Sign(speed);
                foreach (var h in Physics.SphereCastAll(pos + Vector3.up * 1.3f, 0.9f, dir, Mathf.Abs(speed * dt) + 1.4f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.IsChildOf(transform) || h.collider.transform.IsChildOf(p.transform)) continue;
                    if (h.collider is TerrainCollider || h.distance <= 0) continue;                     // the ground itself
                    if (h.collider.GetComponent<Bumpable>()) continue;                                  // a small rock: drive over it
                    if (h.normal.y > 0.85f && h.point.y < pos.y + 0.6f) continue;                       // a low flat deck or pad
                    if (Mathf.Abs(speed) > 5) { Sfx.Play("thud", 0.6f, 0.8f); p.Shake(0.25f, 0.25f); }
                    speed = -speed * 0.3f; step = Vector3.zero; break;                                 // rocks, buildings, the shelter mound
                }
                // too steep to drive up: the rover stops and rolls back a little
                var ahead = pos + dir * 2.6f; var n = MarsTerrain.Normal(ahead.x, ahead.z);
                if (step != Vector3.zero && n.y < 0.8f && Vector3.Dot(new Vector3(n.x, 0, n.z).normalized, dir) < -0.3f)
                {
                    speed = -Mathf.Sign(speed) * 1.5f; step = Vector3.zero; p.Shake(0.12f, 0.3f);
                    if (Time.time > steepSaid + 8 && Game.Hud) { steepSaid = Time.time; Game.Hud.Say("Too steep for the rover! Drive around the hill.", 3); }
                }
            }
            pos += step;
            pos.x = Mathf.Clamp(pos.x, -300, 300); pos.z = Mathf.Clamp(pos.z, -300, 300);
            float travel = Vector3.Dot(pos - transform.position, fwd);
            Place(pos, false);
            foreach (var w in wheels) w.Rotate(transform.right, travel / tireRadius * Mathf.Rad2Deg, Space.World);
            if (hum)
            {   // electric, like a Tesla: a quiet "ready" hum when it stands, a smooth whine that rises with speed
                // (a little louder while you press the pedal), and stones crunching under the wheels
                float k = Mathf.Clamp01(Mathf.Abs(speed) / MaxSpeed), quiet = (Game.Paused || UIState.Modal || !AudioManager.MusicOn) ? 0f : 1f;
                float push = th != 0 && Mathf.Abs(speed) < Mathf.Abs(target) - 0.3f ? 1f : 0f;
                hum.pitch = Mathf.Lerp(hum.pitch, 0.55f + k * 1.25f + (boosting ? 0.15f : 0f), dt * 3f);
                hum.volume = Mathf.Lerp(hum.volume, (0.035f + k * 0.17f + push * 0.05f) * quiet, dt * 4f);
                crunch.pitch = 0.8f + k * 0.5f;
                crunch.volume = Mathf.Lerp(crunch.volume, Mathf.Clamp01(k * 1.4f) * 0.32f * quiet, dt * 6f);
            }
            if (Mathf.Abs(speed) > 4 && Random.value < dt * 6) FX.DustBlast(transform.position - fwd * 2f, 0.25f);

            // the astronaut rides inside: keep the player (for air, radiation, markers) at the rover
            p.Teleport(transform.position + Vector3.up * 0.2f, yaw);
            if (control && Input.GetKeyDown(KeyCode.E) && Time.frameCount > enterFrame + 1) Exit();
        }

        void LateUpdate()
        {
            if (!Driving) return;
            var p = Game.Player; if (!p) return;
            float dt = Time.deltaTime;
            // the mouse turns the camera all the way round the rover, and up and down
            if (!UIState.Modal && !UIState.Cinematic && !NovaTalk.Open && !Game.Paused && Application.isFocused && !Game.PointerOverUI && Input.touchCount == 0)
            {
                float mx = Mathf.Clamp(Input.GetAxisRaw("Mouse X") * PlayerController.Sensitivity * 1.5f, -25, 25);
                float my = Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * PlayerController.Sensitivity, -20, 20);
                camYaw += mx; camPitch = Mathf.Clamp(camPitch - my, -10f, 60f);
                if (Mathf.Abs(mx) + Mathf.Abs(my) > 0.05f) lookT = Time.time;
            }
            // only when the player has not touched the mouse for 2 seconds does it swing back behind the rover
            if (Mathf.Abs(speed) > 1 && Time.time > lookT + 2f) { camYaw = Mathf.LerpAngle(camYaw, 0, dt * 1.2f); camPitch = Mathf.Lerp(camPitch, 14f, dt * 1.2f); }
            var q = Quaternion.Euler(camPitch, yaw + camYaw, 0);
            var focus = transform.position + Vector3.up * 2.2f;
            var want = focus - q * Vector3.forward * 9f + Vector3.up * 0.6f;
            float gy = MarsTerrain.H(want.x, want.z) + 1.2f; if (want.y < gy) want.y = gy;
            camPos = Vector3.Lerp(camPos, want, 1 - Mathf.Exp(-dt * 7));
            var cam = p.Cam.transform;
            cam.position = camPos;
            cam.rotation = Quaternion.LookRotation(focus + Quaternion.Euler(0, yaw + camYaw, 0) * Vector3.forward * 3f - camPos);
        }
    }
}
