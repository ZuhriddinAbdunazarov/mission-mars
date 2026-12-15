using UnityEngine;

namespace MissionMars
{
    /// <summary>First-person astronaut. Mars gravity = 3.71 m/s^2 (38% of Earth) — jumps feel floaty, as they should.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const float MarsGravity = 3.71f;
        public Camera Cam;
        public Transform Head;
        public Light HelmetLamp;
        public float WalkSpeed = 2.8f, SprintSpeed = 4.8f, JumpSpeed = 3.7f; // Mars jump: 3.7 m/s up = 1.85 m high, 2 s in the air (on Earth the same push = 70 cm, 0.75 s)
        public static float Sensitivity = 2.0f;
        /// <summary>Test only (-walkshot): pretend these keys are held (x = A/D, y = W/S).</summary>
        public static Vector2 TestMove; public static bool TestSprint, TestJump;
        public bool Frozen, Resting;
        public float SpeedMul = 1f;
        public float HeadHeight = 1.62f, ExtraRoll, ExtraPitch;
        public float YawDeg => yaw; public float PitchDeg => pitch;
        /// <summary>Which way the body faces in the back view (a chair turns it while you sit).</summary>
        public float BodyYaw { get => bodyYaw; set => bodyYaw = value; }
        /// <summary>RUN (long low-gravity strides), no time limit: run as long as you like. TAP SHIFT once to run, tap again to walk
        /// (pressing SHIFT again and again makes Windows pop up "Sticky Keys"). Holding SHIFT runs only while you hold it.
        /// Standing still for a moment goes back to walking.</summary>
        public static bool RunOn; float stillT, shiftHeld;

        CharacterController cc;
        float yaw, pitch, vy, bob, stepT, lopePh;
        Vector3 vel;
        public float Sway; // radiation sickness sway 0..1
        public float ShakeAmt;
        float shakeT;
        public bool Grounded => cc && cc.isGrounded;
        public float Speed01 { get; private set; }
        int skipMouse;
        /// <summary>Back from another window (Alt+Tab): lock the mouse again so looking around works at once.</summary>
        void OnApplicationFocus(bool focus)
        {
            skipMouse = 3;
            if (focus) UIState.Refresh();
        }

        public static PlayerController Create(Vector3 pos, float yawDeg)
        {
            var g = new GameObject("Player");
            g.transform.position = pos;
            var cc = g.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.38f; cc.center = new Vector3(0, 0.9f, 0); cc.slopeLimit = 50; cc.stepOffset = 0.45f;
            var p = g.AddComponent<PlayerController>();
            var head = new GameObject("Head").transform; head.SetParent(g.transform, false); head.localPosition = new Vector3(0, 1.62f, 0);
            p.Head = head;
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.transform.SetParent(head, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 6000; cam.fieldOfView = 68;
            camGo.AddComponent<AudioListener>();
            p.Cam = cam;
            var lamp = new GameObject("HelmetLamp").AddComponent<Light>();
            lamp.transform.SetParent(camGo.transform, false); lamp.transform.localPosition = new Vector3(0.15f, 0.1f, 0);
            lamp.type = LightType.Spot; lamp.spotAngle = 70; lamp.innerSpotAngle = 30; lamp.range = 38; lamp.intensity = 0;
            lamp.color = new Color(0.9f, 0.95f, 1f); lamp.shadows = LightShadows.None;
            p.HelmetLamp = lamp;
            p.yaw = yawDeg;
            return p;
        }

        void Awake() { cc = GetComponent<CharacterController>(); }

        public void Teleport(Vector3 pos, float yawDeg, float pitchDeg = 0)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            yaw = yawDeg; pitch = pitchDeg; vy = 0; vel = Vector3.zero; airTime = 0;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Head.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        public void LookAt(Vector3 world)
        {
            var d = world - Head.position;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg;
        }

        public void Shake(float amt, float dur) { ShakeAmt = Mathf.Max(ShakeAmt, amt); shakeT = Mathf.Max(shakeT, dur); }

        /// <summary>A quick right click this frame (eat). A long hold is the 360° look instead.</summary>
        public static bool RightTap;
        /// <summary>True while the right mouse button is held: the camera circles the astronaut.</summary>
        public static bool Orbiting;
        /// <summary>Test only: acts like holding the right mouse button; the orbit angle is set from outside.</summary>
        public static bool FakeOrbit;
        /// <summary>No 360 look now (drilling a sample: the drill is in your hands in front of the camera).</summary>
        public static bool NoOrbit; public static float FakeOrbitYaw, FakeOrbitPitch = 15f;
        float rmbT, orbitYaw, orbitPitch = 15f, orbitBack; bool rmbMoved;

        void Update()
        {
            RightTap = false;
            bool canControl = !Frozen && !UIState.Modal;
            float dt = Time.deltaTime;
            // (Dec 14) while a film plays (launch, landing...) or NOVA explains something (her pop-up is open) the view stays
            // still: no turning round. All other times you can turn 360 degrees (on Windows and in the browser).
            bool lookLock = NovaTalk.Open || UIState.Cinematic;

            // in the browser the mouse can come loose (after a pop-up, or ESC): then it stops at the screen edge and you
            // cannot turn all the way round. One click on the game locks it again. The LEFT/RIGHT arrow keys always turn too.
            bool wantLock = canControl && !UIState.Cinematic && !Game.InMenu && !Game.Paused;
            if (wantLock && Cursor.lockState != CursorLockMode.Locked && (Input.GetMouseButtonDown(0) || Application.platform != RuntimePlatform.WebGLPlayer && Application.isFocused))
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; skipMouse = 2; } // Windows: locks again at once; browser: one click
            if (!Application.isFocused) skipMouse = 2;
            if (canControl)
            {
                float turn = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                // holding an arrow turns faster and faster: a full 360 in about 1.5 seconds
                if (lookLock) turn = 0;
                turnHold = turn != 0 ? turnHold + dt : 0;
                yaw += turn * Mathf.Lerp(150f, 300f, Mathf.Clamp01(turnHold / 0.6f)) * dt;
                if (!lookLock && Cursor.lockState != CursorLockMode.Locked && Application.isFocused && !Game.PointerOverUI)
                {   // the mouse is loose (browser, after a pop-up): it would stop at the screen edge. Push it to the LEFT or RIGHT
                    // edge and you keep turning, all the way round (until one click locks the mouse again)
                    float ex = Input.mousePosition.x / Mathf.Max(1, Screen.width);
                    if (ex >= 0 && ex <= 1) { float edge = ex < 0.06f ? -(1 - ex / 0.06f) : ex > 0.94f ? (ex - 0.94f) / 0.06f : 0; yaw += edge * 160f * dt; }
                }
                // the first frames after the mouse comes back can carry one huge jump: ignore them, and never more than 25 degrees a frame
                float mx = skipMouse > 0 || lookLock ? 0 : Mathf.Clamp(Input.GetAxisRaw("Mouse X") * Sensitivity, -25, 25);
                float my = skipMouse > 0 || lookLock ? 0 : Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * Sensitivity, -25, 25);
                if (skipMouse > 0) skipMouse--;
                // HOLD the RIGHT mouse button and move the mouse: the camera flies all the way round you (360°), you see yourself
                // and the land from any side. A quick right click still eats (RightTap).
                if (Input.GetMouseButtonDown(1)) { rmbT = 0; rmbMoved = false; }
                if (Input.GetMouseButton(1)) { rmbT += Time.unscaledDeltaTime; if (Mathf.Abs(mx) + Mathf.Abs(my) > 1.5f) rmbMoved = true; }
                if (Input.GetMouseButtonUp(1) && rmbT < 0.25f && !rmbMoved) RightTap = true;
                bool roverOn = MarsWorld.TheRover && MarsWorld.TheRover.Driving;
                bool orbitNow = ((Input.GetMouseButton(1) && (rmbT > 0.2f || rmbMoved)) || FakeOrbit) && !lookLock && !Resting && !roverOn && HeadHeight > 1.2f;
                if (orbitNow && !Orbiting) { orbitYaw = 0; orbitPitch = Mathf.Clamp(pitch + 12f, -20f, 60f); }
                Orbiting = orbitNow;
                if (Orbiting && FakeOrbit) { orbitYaw = FakeOrbitYaw; orbitPitch = FakeOrbitPitch; orbitBack = 1; }
                else if (Orbiting) { orbitYaw += mx; orbitPitch = Mathf.Clamp(orbitPitch - my, -35f, 80f); orbitBack = 1; }
                else { yaw += mx; pitch -= my; }
                pitch = Mathf.Clamp(pitch, -85, 85);
            }
            else if (Frozen && !UIState.Modal && !UIState.Cinematic && !NoOrbit && !Resting && !lookLock && Application.isFocused)
            {   // the story holds you still (a cage ride, sitting, a machine at work...): you can STILL turn your head all the way round
                // with the mouse (or the arrow keys), and HOLD the right mouse button to fly the camera round you
                float mx = Mathf.Clamp(Input.GetAxisRaw("Mouse X") * Sensitivity, -25, 25), my = Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * Sensitivity, -25, 25);
                if (skipMouse > 0) { mx = my = 0; skipMouse--; }
                float turn = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                bool orbitNow = (Input.GetMouseButton(1) || FakeOrbit) && HeadHeight > 1.2f;
                if (orbitNow && !Orbiting) { orbitYaw = 0; orbitPitch = Mathf.Clamp(pitch + 12f, -20f, 60f); }
                Orbiting = orbitNow;
                if (Orbiting) { orbitYaw += mx; orbitPitch = Mathf.Clamp(orbitPitch - my, -35f, 80f); orbitBack = 1; }
                else { yaw += mx + turn * 200f * dt; pitch = Mathf.Clamp(pitch - my, -85, 85); }
            }
            else Orbiting = false;

            Vector3 input = Vector3.zero;
            if (canControl)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.z += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.z -= 1;
                if (Input.GetKey(KeyCode.D)) input.x += 1;
                if (Input.GetKey(KeyCode.A)) input.x -= 1;
            }
            if (TestMove != Vector2.zero) input = new Vector3(TestMove.x, 0, TestMove.y);
            input = Vector3.ClampMagnitude(input, 1);
            // back view (V): you can run in ANY direction, the body turns to face where it goes (like GTA)
            bool tpMove = ThirdPerson && !UIState.Cinematic && HeadHeight > 1.2f;
            // run: a tap switches it on / off; a long hold runs only while held
            bool shiftDown = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (canControl && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))) { RunOn = !RunOn; shiftHeld = 0; }
            if (shiftDown) shiftHeld += dt; else { if (shiftHeld > 0.45f) RunOn = false; shiftHeld = 0; }
            stillT = input.sqrMagnitude > 0.01f ? 0 : stillT + dt;
            if (stillT > 1.2f) RunOn = false; // stopped: the next start is a walk again
            bool sprint = canControl && RunOn && (tpMove ? input.sqrMagnitude > 0.01f : input.z > 0) || TestSprint && input.sqrMagnitude > 0.01f;
            float spd = (sprint ? SprintSpeed : WalkSpeed) * SpeedMul;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 target = transform.TransformDirection(input) * spd;
            float accel = cc.isGrounded ? 10f : 2.5f;
            vel = Vector3.Lerp(vel, target, 1 - Mathf.Exp(-accel * dt));

            if (cc.isGrounded)
            {
                if (vy < 0) vy = -4f; // stay on the ground when walking down slopes
                if (canControl && (Input.GetKeyDown(KeyCode.Space) || TestJump))
                {
                    vy = JumpSpeed; jumped = true; Sfx.Play("step", 0.6f, 0.8f); TestJump = false;
                    if (!jumpFactSaid && Game.Hud && !(Game.Suit && (Game.Suit.Inside || Game.Suit.Underground)))
                    {
                        jumpFactSaid = true;
                        Game.Hud.Say("Mars gravity is weak: you jump almost 2 metres high!", 6);
                    }
                }
            }
            vy -= MarsGravity * dt; // real Mars gravity, up and down: 3.7 m/s up = 1.85 m high, 2 s in the air
            if(Resting){vel=Vector3.zero;vy=0;Head.localPosition=Vector3.up*HeadHeight;Head.localRotation=Quaternion.Euler(pitch+ExtraPitch,0,ExtraRoll);return;}
            // too steep to climb: the astronaut slips back down with a little stumble
            if (cc.isGrounded && groundN.y < 0.74f && groundT > Time.time - 0.2f)
            {
                var downhill = new Vector3(groundN.x, 0, groundN.z).normalized;
                if (Vector3.Dot(vel, downhill) < -0.3f || stumble > 0)
                {
                    vel = downhill * 3.2f;
                    if (stumble <= 0)
                    {
                        stumble = 0.7f; Shake(0.12f, 0.25f); Sfx.Play("step", 0.6f, 0.7f);
                        if (Time.time > steepSaid + 10 && Game.Hud) { steepSaid = Time.time; Game.Hud.Say("Too steep to climb! Go around the hill.", 3); }
                    }
                }
            }
            var flags = cc.Move((vel + Vector3.up * vy) * dt);
            // safety net: if you ever slip through the ground on the Mars surface (stuck inside a building's shape), you are put back on top at once
            var suitNow = Game.Suit;
            if (!Frozen && suitNow && !suitNow.Inside && !suitNow.Underground && MarsWorld.Root && MarsWorld.Root.activeInHierarchy && !(MarsWorld.TheRover && MarsWorld.TheRover.Driving))
            {
                var pNow = transform.position; float gNow = MarsTerrain.H(pNow.x, pNow.z);
                if (pNow.y < gNow - 2.5f) { Teleport(new Vector3(pNow.x, gNow + 0.6f, pNow.z), yaw, pitch); Debug.Log("[Player] fell under the ground: put back on top"); }
            }
            if ((flags & CollisionFlags.Above) != 0 && vy > 0) vy = 0;
            // running fast over little bumps or down a slope must never lift you off the ground (only a real jump does):
            // if the ground is just under the boots, step down onto it at once
            if (!cc.isGrounded && !jumped && vy <= 0 && !Frozen
                && Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var gHit, 1.0f, ~0, QueryTriggerInteraction.Ignore)
                && !gHit.collider.transform.IsChildOf(transform) && gHit.normal.y > 0.5f)
                cc.Move(Vector3.down * (gHit.distance - 0.3f + 0.03f));
            if (cc.isGrounded) jumped = false;
            // a slow Mars jump ends with a soft landing: the knees bend, the camera dips and a little dust puffs up
            if (!cc.isGrounded) airTime += dt;
            else
            {
                if (airTime > 0.35f)
                {
                    landDip = Mathf.Clamp(airTime * 0.12f, 0.05f, 0.16f);
                    if (bodyRig) bodyRig.Land = 1;
                    var su = Game.Suit; // sand puffs up only outside, on Mars soil (never on a floor indoors or in the mine)
                    if (!(su && (su.Inside || su.Underground))) FX.DustBlast(transform.position, 0.3f);
                    Sfx.Play("step", 0.55f, 0.75f);
                    Footprint(true, 0.02f); Footprint(false, 0.02f); // both boots land together
                }
                airTime = 0;
            }
            landDip = Mathf.MoveTowards(landDip, 0, dt * 0.6f);
            float dip = 0, tilt = 0;
            if (stumble > 0) { stumble -= dt; float k = Mathf.Sin(Mathf.Clamp01(1 - stumble / 0.7f) * Mathf.PI); dip = k * 0.28f; tilt = k * 9f; }

            // head bob + footsteps
            float hspeed = new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude;
            Speed01 = Mathf.Clamp01(hspeed / SprintSpeed);
            if (cc.isGrounded && hspeed > 0.5f)
            {
                bob += dt * hspeed * 1.55f;
                stepT += dt * hspeed;
                if (stepT > 1.9f) { stepT = 0; if (hspeed < 3.4f) Sfx.Play("step", 0.35f, Random.Range(0.85f, 1.1f)); }
                printT += dt * hspeed;
                if (printT > 0.8f) { printT = 0; leftFoot = !leftFoot; Footprint(leftFoot, 0); }
            }
            else bob = Mathf.Lerp(bob, Mathf.Round(bob / Mathf.PI) * Mathf.PI, dt * 4);
            float bobY = Mathf.Sin(bob * 2) * 0.035f * Mathf.Clamp01(hspeed / 3);
            float bobX = Mathf.Cos(bob) * 0.025f * Mathf.Clamp01(hspeed / 3);
            // RUNNING on Mars: a normal run (one foot after the other, not the Moon's bunny hop) with long strides: the eyes float ~8 cm between steps
            float lopeK = Mathf.Clamp01((hspeed - 3.2f) / 1.4f);
            if (lopeK > 0 && (cc.isGrounded || airTime < 0.3f))
            {
                float before = lopePh; lopePh = Mathf.Repeat(lopePh + dt * hspeed / 2.0f, 1f); // one step = 2 m
                if (lopePh < before) Sfx.Play("step", 0.4f, Random.Range(0.75f, 0.9f)); // a boot lands
                const float stand = 0.35f; float u = lopePh;
                float press = u < stand ? Mathf.Sin(Mathf.PI * u / stand) : 0f, fl = u < stand ? 0f : Mathf.Sin(Mathf.PI * (u - stand) / (1f - stand));
                float up = 0.08f * fl - 0.03f * press;
                bobY = Mathf.Lerp(bobY, up, lopeK); bobX *= 1 - lopeK * 0.5f;
            }

            // sickness sway
            float t = Time.time;
            float swayP = Sway * (Mathf.Sin(t * 0.9f) * 3f + Mathf.Sin(t * 2.3f) * 1.2f);
            float swayR = Sway * Mathf.Sin(t * 0.7f) * 4f;

            // shake
            Vector3 sh = Vector3.zero;
            if (shakeT > 0) { shakeT -= dt; sh = Random.insideUnitSphere * ShakeAmt; if (shakeT <= 0) ShakeAmt = 0; }

            Head.localPosition = new Vector3(bobX, HeadHeight + bobY - dip - landDip, 0) + sh * 0.1f;
            Head.localRotation = Quaternion.Euler(pitch + ExtraPitch + swayP + sh.x * 4 + tilt * 0.6f, sh.y * 4, swayR + ExtraRoll + sh.z * 3 + tilt);
        }

        // ------------------------------------------------------------------ back view (press V), like Minecraft
        /// <summary>True: the camera is behind the astronaut and you see your own body. The mouse wheel zooms.</summary>
        public static bool ThirdPerson;
        static float zoom = 3.8f;
        GameObject body; AstroRig bodyRig; bool camMoved;

        void LateUpdate()
        {
            bool roverDriving = MarsWorld.TheRover && MarsWorld.TheRover.Driving;
            if (!UIState.Modal && !UIState.Cinematic && !Game.InMenu && !Game.Paused && !roverDriving && Input.GetKeyDown(KeyCode.V))
            {
                ThirdPerson = !ThirdPerson; Sfx.Play("click", 0.5f, ThirdPerson ? 1.2f : 0.9f);
            }
            if (!Orbiting) orbitBack = Mathf.MoveTowards(orbitBack, 0, Time.unscaledDeltaTime / 0.35f); // let go: the camera slides back
            bool look360 = (Orbiting || orbitBack > 0) && !UIState.Cinematic && !Resting && !roverDriving && HeadHeight > 1.2f;
            bool tp = (ThirdPerson && !UIState.Cinematic && !Resting && !roverDriving && HeadHeight > 1.2f) || look360;
            if (tp && !UIState.Modal && !Game.Paused) zoom = Mathf.Clamp(zoom - Input.mouseScrollDelta.y * 0.5f, 1.6f, 7f);
            if (tp && !body)
            {
                body = AstroRig.Spawn(transform.position, yaw, 1.8f, transform);
                bodyRig = body.GetComponent<AstroRig>();
                foreach (var c in body.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            if (body && body.activeSelf != tp) body.SetActive(tp);
            ContactShadow(tp);
            if (tp)
            {
                if (!wasTp) bodyYaw = yaw;
                var hv = new Vector3(vel.x, 0, vel.z);
                if (hv.sqrMagnitude > 0.05f) bodyYaw = Mathf.LerpAngle(bodyYaw, Mathf.Atan2(hv.x, hv.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-10f * Time.deltaTime));
                // the boots on the sand: the controller floats a skin width above the ground; a Mars stride lifts the body a little
                // the soles go exactly onto the sand (the animation alone can hold the body up in the air), then 2 cm into the soft dust
                body.transform.localPosition = Vector3.up * ((bodyRig ? bodyRig.Lift - bodyRig.SoleHeight : 0) - cc.skinWidth - 0.02f); body.transform.localRotation = Quaternion.Euler(0, bodyYaw - yaw, 0);
                if (bodyRig)
                {
                    bodyRig.Dust = AstroRig.PlayerDust; // dusty after the storm
                    bodyRig.Run = Mathf.MoveTowards(bodyRig.Run, Mathf.Clamp01((hv.magnitude - 3.2f) / 1.4f), Time.deltaTime * 3f);
                    bodyRig.Speed = cc.isGrounded || bodyRig.Run > 0.5f ? hv.magnitude : 0;
                    bodyRig.Walk = Mathf.MoveTowards(bodyRig.Walk, Speed01 > 0.05f ? Mathf.Clamp01(Speed01 * 1.6f) : 0f, Time.deltaTime * 4f);
                    bodyRig.Air = Mathf.MoveTowards(bodyRig.Air, airTime > 0.12f && (jumped || airTime > 0.5f) ? 1f : 0f, Time.deltaTime * 4f);
                }
                // behind and a little above the right shoulder; walls and the ground push the camera closer
                var from = Head.position; var want = Head.TransformPoint(new Vector3(0.45f, 0.12f, -zoom)) + Vector3.up * 0.05f;
                var dir = want - from; float d = dir.magnitude; dir /= Mathf.Max(0.001f, d);
                foreach (var h in Physics.SphereCastAll(from, 0.22f, dir, d, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(transform) && h.distance > 0) d = Mathf.Min(d, Mathf.Max(0.3f, h.distance - 0.05f));
                Vector3 camP = from + dir * d; Quaternion camR = Head.rotation;
                if (!ThirdPerson) { camP = Head.position; camR = Head.rotation; } // first person: the 360° look starts and ends at the eyes
                if (look360)
                {   // the 360° look: the camera circles the astronaut at the zoom distance, always looking at him
                    var centre = transform.position + Vector3.up * (HeadHeight * 0.8f);
                    var oRot = Quaternion.Euler(orbitPitch, yaw + orbitYaw, 0); var oDir = oRot * Vector3.back; float od = Mathf.Max(zoom, 3.2f);
                    foreach (var h in Physics.SphereCastAll(centre, 0.22f, oDir, od, ~0, QueryTriggerInteraction.Ignore))
                        if (!h.collider.transform.IsChildOf(transform) && h.distance > 0) od = Mathf.Min(od, Mathf.Max(0.4f, h.distance - 0.05f));
                    var oPos = centre + oDir * od; var oLook = Quaternion.LookRotation(centre - oPos);
                    float k = Orbiting ? 1f : Tween.EaseInOut(orbitBack);
                    camP = Vector3.Lerp(camP, oPos, k); camR = Quaternion.Slerp(camR, oLook, k);
                }
                Cam.transform.position = camP; Cam.transform.rotation = camR;
                camMoved = true;
            }
            else if (camMoved && !roverDriving)
            {
                Cam.transform.localPosition = Vector3.zero; Cam.transform.localRotation = Quaternion.identity; camMoved = false;
            }
            // the helmet lamp: in the back view it shines from the astronaut's helmet where HE looks (not from the camera behind him)
            if (HelmetLamp)
            {
                if (tp)
                {
                    var bf = Quaternion.Euler(0, bodyYaw, 0) * Vector3.forward;
                    HelmetLamp.transform.position = transform.position + Vector3.up * (HeadHeight + 0.08f) + bf * 0.4f;
                    HelmetLamp.transform.rotation = Quaternion.Euler(12f + Mathf.Clamp(pitch, -20, 40) * 0.5f, bodyYaw, 0);
                    lampMoved = true;
                }
                else if (lampMoved)
                {
                    HelmetLamp.transform.localPosition = new Vector3(0.15f, 0.1f, 0); HelmetLamp.transform.localRotation = Quaternion.identity; lampMoved = false;
                }
            }
            wasTp = tp;
        }

        // a soft dark patch on the sand right under the boots (the back view): the body always looks like it stands ON the ground,
        // even when the Sun is behind you and the real shadow falls out of sight
        Transform blob;
        void ContactShadow(bool tp)
        {
            if (!blob)
            {
                var g = new GameObject("ContactShadow"); blob = g.transform;
                var m = new Mesh { name = "ContactShadow" };
                m.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                var c = new Color32(40, 28, 22, 210); m.colors32 = new[] { c, c, c, c };
                m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateBounds();
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = g.AddComponent<MeshRenderer>();
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float dx = (x + 0.5f) / 32f - 1, dy = (y + 0.5f) / 32f - 1, d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * 64 + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - d) * 1.6f)) * 255));
                }
                tex.SetPixels32(px); tex.Apply();
                var mat = new Material(R.Template("Decal")) { mainTexture = tex }; mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            var su = Game.Suit;
            RaycastHit gh = default;
            bool show = tp && body && cc && !(su && (su.Inside || su.Underground)) && Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out gh, 3f, ~0, QueryTriggerInteraction.Ignore);
            blob.gameObject.SetActive(show);
            if (!show) return;
            float above = Mathf.Max(0, transform.position.y - gh.point.y - cc.skinWidth);
            float k = Mathf.Clamp01(1 - above / 1.2f); // fades and grows a little while you jump
            blob.position = gh.point + gh.normal * 0.04f;
            blob.rotation = Quaternion.FromToRotation(Vector3.up, gh.normal) * Quaternion.Euler(0, bodyYaw, 0);
            blob.localScale = new Vector3(1.15f, 1, 1.3f) * Mathf.Lerp(1.25f, 1f, k);
            var col = new Color32(40, 28, 22, (byte)(210 * k));
            var mf = blob.GetComponent<MeshFilter>().sharedMesh; mf.colors32 = new[] { col, col, col, col };
        }

        Vector3 groundN = Vector3.up; float groundT, stumble, steepSaid = -99, airTime, landDip, turnHold, printT, bodyYaw; bool leftFoot, wasTp, jumped, lampMoved;
        static bool jumpFactSaid;

        /// <summary>A boot print in the Mars dust, only outside on the soil (never on floors, rocks or in the mine).</summary>
        void Footprint(bool left, float back)
        {
            var su = Game.Suit; if (su && (su.Inside || su.Underground)) return;
            var hv = new Vector3(vel.x, 0, vel.z);
            var fwd = hv.sqrMagnitude > 0.04f ? hv.normalized : Quaternion.Euler(0, ThirdPerson && body ? bodyYaw : yaw, 0) * Vector3.forward;
            var side = Vector3.Cross(Vector3.up, fwd) * (left ? -0.14f : 0.14f);
            var from = transform.position + side - fwd * back + Vector3.up * 0.6f;
            if (!Physics.Raycast(from, Vector3.down, out var hit, 1.4f, ~0, QueryTriggerInteraction.Ignore) || !(hit.collider is TerrainCollider)) return;
            Footprints.Add(hit.point, hit.normal, fwd, left);
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // what we stand on: only Mars hills count as "too steep" (stairs and step edges inside buildings never do)
            if (hit.normal.y > 0.2f && hit.point.y < transform.position.y + 0.5f) { groundN = hit.collider is TerrainCollider ? hit.normal : Vector3.up; groundT = Time.time; }
        }
    }
}
