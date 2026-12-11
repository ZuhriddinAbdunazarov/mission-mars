using UnityEngine;

namespace MissionMars
{
    /// <summary>NOVA — a small helper drone. She floats quietly behind your shoulder (never in your way, never inside a
    /// wall or a rock), lights the path at night, cheers when you win, and comes to the side of your view to talk.
    /// Big explanations: NovaTalk (the game stops and she explains on the screen).</summary>
    public class Robot : MonoBehaviour
    {
        public Transform Body, Eye; Light eyeLight;
        public Vector3? Lead;                // when set, the drone flies there and waits
        public bool Follow = true;
        /// <summary>Look at this instead of the player (the title screen: she looks at you).</summary>
        public Transform LookTarget;
        Material eyeMat, ringMat, tipMat; Transform tip; float talk;
        readonly System.Collections.Generic.List<Material> rings = new System.Collections.Generic.List<Material>();
        NovaRig rig; // her 3D model's animations (orbit_guide), when the model is there
        public bool Party; // Astronaut Pass reward: rainbow antenna light
        /// <summary>Astronaut Pass reward: a shiny gold ring.</summary>
        public void GoldRing()
        {
            var gold = new Color(1f, 0.78f, 0.2f);
            foreach (var m in rings) { m.SetColor("_BaseColor", gold); m.SetColor("baseColorFactor", gold); m.SetFloat("_Metallic", 0.9f); m.SetFloat("metallicFactor", 0.9f); m.SetFloat("_Smoothness", 0.8f); m.SetFloat("roughnessFactor", 0.2f); }
            if (rig) rig.Once("React_Surprised");
            FX.BurstSparks(Body.position, new Color(1f, 0.8f, 0.3f), 50); }
        Vector3 vel;

        public static Robot Create(Vector3 pos)
        {
            var g = new GameObject("NOVA"); g.transform.position = pos;
            var r = g.AddComponent<Robot>(); r.Build(); Game.Bot = r; return r;
        }

        /// <summary>false = the ORIGINAL NOVA from the first versions (a round white drone with a cyan eye, orange ring and side jets),
        /// which the user wants; true = the orbit_guide robot model (Paid/Models), kept only as an option.</summary>
        public static bool UseModel = false;

        void Build()
        {
            Body = new GameObject("Body").transform; Body.SetParent(transform, false);
            if (!UseModel || !ModelBody()) Procedural();
            Lights();
        }

        void Procedural()
        {
            Drone(Body, out eyeMat, out ringMat, out tipMat, out Eye, out tip);
            rings.Add(ringMat);
        }

        /// <summary>The original NOVA drone (first versions): white shell, dark visor with a glowing cyan eye slit, an orange ring,
        /// two side pods with glowing jets, and an antenna with an orange tip.</summary>
        public static void Drone(Transform body, out Material eyeMat, out Material ringMat, out Material tipMat, out Transform eye, out Transform tip)
        {
            var shell = R.Lit(new Color(0.88f, 0.89f, 0.9f), 0.75f, 0.1f);
            var dark = R.Lit(new Color(0.05f, 0.06f, 0.07f), 0.9f, 0.3f);
            eyeMat = R.Emissive(new Color(0.05f, 0.2f, 0.25f), new Color(0.3f, 2.4f, 3.2f));
            ProcMesh.Prim(PrimitiveType.Sphere, "Shell", body, Vector3.zero, new Vector3(0.62f, 0.56f, 0.62f), shell, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Visor", body, new Vector3(0, 0.03f, 0.17f), new Vector3(0.46f, 0.32f, 0.34f), dark, null, false);
            eye = ProcMesh.Prim(PrimitiveType.Sphere, "Eye", body, new Vector3(0, 0.04f, 0.33f), new Vector3(0.2f, 0.09f, 0.04f), eyeMat, null, false).transform;
            ringMat = R.Lit(new Color(0.95f, 0.45f, 0.12f), 0.4f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Ring", body, new Vector3(0, -0.05f, 0), new Vector3(0.7f, 0.025f, 0.7f), ringMat, null, false);
            for (int s = -1; s <= 1; s += 2)
            {
                ProcMesh.Prim(PrimitiveType.Capsule, "Pod", body, new Vector3(s * 0.38f, -0.06f, 0), new Vector3(0.14f, 0.12f, 0.14f), shell, new Vector3(90, 0, 0), false);
                ProcMesh.Prim(PrimitiveType.Sphere, "Jet", body, new Vector3(s * 0.38f, -0.16f, 0), new Vector3(0.09f, 0.04f, 0.09f), eyeMat, null, false);
            }
            ProcMesh.Prim(PrimitiveType.Cylinder, "Antenna", body, new Vector3(0.1f, 0.34f, -0.05f), new Vector3(0.015f, 0.12f, 0.015f), dark, new Vector3(0, 0, -12), false);
            tipMat = R.Emissive(Color.black, new Color(3f, 0.9f, 0.2f));
            tip = ProcMesh.Prim(PrimitiveType.Sphere, "Tip", body, new Vector3(0.13f, 0.47f, -0.05f), Vector3.one * 0.05f, tipMat, null, false).transform;
        }

        /// <summary>NOVA's 3D model (orbit_guide.glb): a little floating robot with a head, two eyes and arms with fingers.</summary>
        bool ModelBody()
        {
            var pf = C_Models.Prefab("orbit_guide"); if (!pf) return false;
            var m = Instantiate(pf, Body); m.name = "NOVA model";
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
            Transform head = null, ant = null;
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Caption")) t.gameObject.SetActive(false); // the briefing text boards: not used
                else if (t.name == "Head") head = t; else if (t.name == "Antenna") ant = t;
            }
            var b = Util.Bounds(m);
            m.transform.localScale = Vector3.one * (0.9f / Mathf.Max(0.05f, b.size.y)); // 0.9 m tall
            b = Util.Bounds(m); m.transform.position += Body.position - b.center;
            // the gold-ring reward paints her amber marks gold
            foreach (var rd in m.GetComponentsInChildren<Renderer>(true))
            {
                bool amber = false; foreach (var sm in rd.sharedMaterials) if (sm && sm.name.StartsWith("Amber")) amber = true;
                if (amber) foreach (var mt in rd.materials) if (mt.name.StartsWith("Amber")) rings.Add(mt);
            }
            // the point between her eyes: the scan beam starts there
            Eye = new GameObject("EyePoint").transform; Eye.SetParent(head ? head : Body, false);
            Eye.position = head ? head.TransformPoint(0, 0.28f, 0.3f) : Body.position + Body.forward * 0.35f;
            // the party light on her antenna (Astronaut Pass reward)
            tipMat = R.Emissive(Color.black, new Color(3f, 0.9f, 0.2f));
            tip = ProcMesh.Prim(PrimitiveType.Sphere, "Tip", ant ? ant : Body, Vector3.zero, Vector3.one * 0.05f, tipMat, null, false).transform;
            if (ant) { var ab = Util.Bounds(ant.gameObject); tip.position = new Vector3(ab.center.x, ab.max.y, ab.center.z); }
            tip.gameObject.SetActive(false);
            rig = m.AddComponent<NovaRig>();
            return true;
        }

        void Lights()
        {
            eyeLight = new GameObject("EyeLight").AddComponent<Light>(); eyeLight.transform.SetParent(Body, false); eyeLight.transform.localPosition = new Vector3(0, 0, rig ? 1.1f : 0.6f); // the model: a bit further out, so it lights the ground, not her own face
            eyeLight.type = LightType.Point; eyeLight.range = 3.5f; eyeLight.intensity = 1.6f; eyeLight.color = new Color(0.4f, 0.9f, 1f); eyeLight.shadows = LightShadows.None;
            var cyan = new Color(0.3f, 0.9f, 1f);
            scanBeam = ProcMesh.Prim(PrimitiveType.Cylinder, "ScanBeam", transform, Vector3.zero, new Vector3(0.04f, 1, 0.04f), R.Holo(cyan, 2.2f, 0.4f), null, false).transform;
            scanRing = ProcMesh.Prim(PrimitiveType.Cylinder, "ScanRing", transform, Vector3.zero, new Vector3(1, 0.006f, 1), R.Holo(cyan, 2f, 0.3f), null, false).transform;
            scanBeam.gameObject.SetActive(false); scanRing.gameObject.SetActive(false);
            lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(Body, false);
            lamp.type = LightType.Spot; lamp.range = 24; lamp.spotAngle = 60; lamp.intensity = 0; lamp.color = new Color(1f, 0.95f, 0.86f); lamp.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ always busy
        enum Act { Idle, Lead, Scan, Sample, LookAround, Flip }
        Act act; float actT, actLen, nextAct = 10f, celebrate, spinYaw, spinRoll; Vector3 actPos, groundPt; bool actFx;
        Transform scanBeam, scanRing; Light lamp;
        /// <summary>A happy loop in the air (a mission step done, a part found).</summary>
        public void Celebrate()
        {
            if (!Body || celebrate > 0) return;
            celebrate = 1.3f; act = Act.Idle; nextAct = 4f; if (rig) rig.Once("Wave");
            FX.BurstSparks(Body.position, new Color(0.45f, 0.95f, 1f), 30); Sfx.At("beep", Body.position, 0.5f, 1.7f);
        }

        static bool Outside => !Game.Suit || (!Game.Suit.Inside && !Game.Suit.Underground);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Runs every frame; changes where NOVA flies and what she looks at while she is busy.</summary>
        void Busy(PlayerController p, float dt, ref Vector3 target, ref Vector3 lookAt)
        {
            bool canAct = p && Follow && !Lead.HasValue && talk <= 0 && !UIState.Cinematic && !UIState.Modal && !Game.InMenu;
            float far = p ? (transform.position - p.transform.position).magnitude : 0;
            if (!canAct || far > 16f) { if (act != Act.Idle) act = Act.Idle; }
            // (no random jobs any more: she stays quietly behind you)
            if (act != Act.Idle)
            {
                actT += dt;
                float k = actT / actLen;
                switch (act)
                {
                    case Act.Lead:
                        target = actPos; var way = Guide.WayPoint; if (way.HasValue) lookAt = way.Value + Vector3.up;
                        if (!actFx && (transform.position - actPos).sqrMagnitude < 1.5f) { actFx = true; FX.BurstSparks(transform.position, new Color(0.4f, 1f, 0.55f), 24); Sfx.At("notify", transform.position, 0.35f, 1.5f); }
                        break;
                    case Act.Scan:
                        target = actPos; lookAt = groundPt;
                        break;
                    case Act.Sample:
                        target = k < 0.65f ? actPos : actPos + Vector3.up * 1.4f; lookAt = groundPt;
                        if (!actFx && k > 0.4f) { actFx = true; FX.BrushDust(groundPt, Vector3.up, 18); Sfx.At("pickup", groundPt, 0.3f, 1.6f); }
                        break;
                    case Act.LookAround: spinYaw = 360f * Tween.EaseInOut(Mathf.Clamp01(k)); break;
                    case Act.Flip: spinRoll = 360f * Tween.EaseInOut(Mathf.Clamp01(k)); target += Vector3.up * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 0.6f; break;
                }
                if (actT >= actLen) { act = Act.Idle; spinYaw = spinRoll = 0; nextAct = Random.Range(12f, 20f); }
            }
            // the scan: a thin blue beam from her eye sweeps a glowing ring on the ground
            bool scan = act == Act.Scan && actT > 0.4f;
            if (scanBeam.gameObject.activeSelf != scan) { scanBeam.gameObject.SetActive(scan); scanRing.gameObject.SetActive(scan); }
            if (scan)
            {
                var g = groundPt + Vector3.Cross(Vector3.up, Flat(groundPt - transform.position).normalized) * Mathf.Sin(actT * 3.2f) * 0.9f;
                var a = Eye.position; var d = g - a;
                scanBeam.position = (a + g) * 0.5f; scanBeam.rotation = Quaternion.FromToRotation(Vector3.up, d);
                scanBeam.localScale = new Vector3(0.035f, d.magnitude * 0.5f, 0.035f);
                float ring = Mathf.Repeat(actT * 1.4f, 1f);
                scanRing.position = g + Vector3.up * 0.04f; scanRing.rotation = Quaternion.identity; scanRing.localScale = new Vector3(0.3f + ring * 1.4f, 0.006f, 0.3f + ring * 1.4f);
            }
            // happy loop
            if (celebrate > 0)
            {
                celebrate -= dt; float c = 1 - Mathf.Clamp01(celebrate / 1.3f);
                spinRoll = 720f * Tween.EaseInOut(c); target += Vector3.up * Mathf.Sin(c * Mathf.PI) * 0.9f;
                if (celebrate <= 0) spinRoll = 0;
            }
            // at night she lights the ground where you look
            float night = Game.Sky && Game.Sky.Mode == SkyMode.Surface && Outside ? Mathf.Clamp01((0.4f - Game.Sky.Day) / 0.35f) : 0;
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, night * 6f, dt * 4f);
            if (lamp.intensity > 0.01f && p)
            {
                var f = Flat(p.Cam.transform.forward).normalized; var aim = p.transform.position + f * 7f;
                lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
            }
        }

        public void Talk(float dur) { talk = Mathf.Max(talk, dur); }

        /// <summary>Never inside anything: if her round body overlaps a wall, a rock, a machine or the rover, she moves to
        /// the nearest free spot around (up first), and never under the Mars ground.</summary>
        void PushOut()
        {
            const float r = 0.42f;
            bool Blocked(Vector3 c)
            {
                foreach (var h in Physics.OverlapSphere(c, r, ~0, QueryTriggerInteraction.Ignore))
                    if (h && !h.GetComponent<CharacterController>() && !h.transform.IsChildOf(transform)) return true;
                return false;
            }
            var pos = transform.position;
            if (Blocked(pos))
            {
                bool found = false;
                foreach (float d in new[] { 0.35f, 0.7f, 1.1f, 1.6f, 2.4f })
                {
                    for (int k = -1; k < 8 && !found; k++)
                    {
                        var dir = k < 0 ? Vector3.up : (Quaternion.Euler(0, k * 45f, 0) * Vector3.forward + Vector3.up * 0.5f).normalized;
                        if (!Blocked(pos + dir * d)) { pos += dir * d; found = true; }
                    }
                    if (found) break;
                }
                transform.position = pos; vel = Vector3.zero;
            }
            if (!Game.Suit || (!Game.Suit.Inside && !Game.Suit.Underground))
            {
                float gy = MarsTerrain.H(pos.x, pos.z) + 0.6f;
                if (pos.y < gy) transform.position = new Vector3(pos.x, gy, pos.z);
            }
        }
        public void Teleport(Vector3 p) { transform.position = p; vel = Vector3.zero; spot = p; rethink = 0; }

        Vector3 spot; float rethink; bool wasTalking, lastTalkSpot;
        /// <summary>A free place near the player: not inside the rover, a building or a hill, and with a clear view to the player.</summary>
        Vector3 FreeSpot(PlayerController p, bool talking)
        {
            var cam = p.Cam.transform;
            var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up); if (fwd.sqrMagnitude < 0.01f) fwd = p.transform.forward; fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd);
            var head = cam.position;
            Vector3[] tries = talking
                ? new[] { fwd * 2.4f + right * 1.3f, fwd * 2.4f - right * 1.3f, fwd * 3.0f + right * 2.6f, fwd * 3.0f - right * 2.6f, right * 3.0f + fwd * 1.0f }   // talking: she comes up to you, in front and a little to the side (you see her talk)
                : new[] { -right * 1.3f - fwd * 1.3f, -right * 1.9f - fwd * 0.3f, right * 1.9f - fwd * 0.6f, -fwd * 2.0f }; // quiet: behind your LEFT shoulder (the back-view camera is over the right one)
            bool outside = !Game.Suit || !Game.Suit.Inside;
            foreach (var off in tries)
            {
                var c = p.transform.position + off + Vector3.up * (talking ? 1.5f : 2.2f);
                if (outside) c.y = Mathf.Max(c.y, MarsTerrain.H(c.x, c.z) + 1.3f);
                if (Physics.CheckSphere(c, 0.5f, ~0, QueryTriggerInteraction.Ignore)) continue;               // inside something
                var d = c - head;
                if (Physics.Raycast(head, d.normalized, out var h, d.magnitude, ~0, QueryTriggerInteraction.Ignore) && !h.collider.GetComponent<CharacterController>()) continue; // a wall between
                return c;
            }
            return p.transform.position + Vector3.up * 2.8f - fwd * 0.5f; // nowhere free: float just above and behind
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            var p = Game.Player;
            Vector3 target = transform.position;
            Vector3 lookAt = p ? p.Cam.transform.position : transform.position + Vector3.forward;
            if (LookTarget) lookAt = LookTarget.position;
            if (Lead.HasValue) { target = Lead.Value; }
            else if (Follow && p)
            {
                // NOVA stays beside you, a little in front on the side, so you always see her.
                // She only moves her spot when you walked away from it, so she does not dance around in front of you.
                rethink -= dt;
                bool far = (transform.position - p.transform.position).sqrMagnitude > 6.5f * 6.5f;
                if (rethink <= 0 || far || (talk > 0) != wasTalking)
                {
                    rethink = 0.35f; wasTalking = talk > 0;
                    var cand = FreeSpot(p, talk > 0);
                    if (far || (cand - spot).sqrMagnitude > 2.2f * 2.2f || (talk > 0) != lastTalkSpot) { spot = cand; lastTalkSpot = talk > 0; }
                }
                target = spot;
            }
            Busy(p, dt, ref target, ref lookAt);
            // never fly through a wall, the rover or the shelter mound: go over it
            var step = target - transform.position;
            if (step.sqrMagnitude > 0.04f && Physics.SphereCast(transform.position, 0.35f, step.normalized, out var hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponent<CharacterController>())
                target = transform.position + Vector3.up * 1.5f + step.normalized * Mathf.Max(0, hit.distance - 0.5f);
            transform.position = Vector3.SmoothDamp(transform.position, target, ref vel, Lead.HasValue ? 0.9f : 0.7f, 10f);
            PushOut();
            var dir = lookAt - transform.position; dir.y *= 0.4f;
            if ((Lead.HasValue || act == Act.Lead) && p && (transform.position - target).sqrMagnitude > 4) dir = vel;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 4);
            Body.localPosition = Vector3.up * Mathf.Sin(t * 2.2f) * 0.07f;
            Body.localRotation = Quaternion.Euler(Mathf.Clamp(vel.magnitude * 3, 0, 18), spinYaw, Mathf.Sin(t * 1.3f) * 4 + spinRoll);
            talk -= dt;
            float pulse = talk > 0 ? 0.6f + Mathf.Abs(Mathf.Sin(t * 14)) * 0.8f : 1f;
            Eye.localScale = new Vector3(0.2f, 0.09f * (talk > 0 ? 0.6f + Mathf.Abs(Mathf.Sin(t * 14)) * 0.6f : (Mathf.Repeat(t, 4f) < 0.12f ? 0.15f : 1f)), 0.04f);
            eyeLight.intensity = 1.6f * pulse;
            if (rig) rig.Loop(talk > 0 ? "Explain" : "Idle");
            if (Party && tip && !tip.gameObject.activeSelf) tip.gameObject.SetActive(true);
            if (Party && tip) { var c = Color.HSVToRGB(Mathf.Repeat(t * 0.5f, 1), 0.9f, 1) * 4f; tipMat.SetColor("_EmissionColor", c); tip.localScale = Vector3.one * (0.09f + Mathf.Abs(Mathf.Sin(t * 6)) * 0.04f); }
        }
    }
}
