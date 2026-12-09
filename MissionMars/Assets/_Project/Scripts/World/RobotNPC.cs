using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Shared bits of NASA's two robots: the "press E" zone and the real facts NOVA tells.</summary>
    public static class RobotNPC
    {
        public static Interactable AddUse(GameObject g, string label, System.Action info)
        {
            var b = Util.Bounds(g);
            var zone = new GameObject("UseZone"); zone.transform.SetParent(g.transform, false);
            zone.transform.position = b.center; zone.transform.rotation = Quaternion.identity;
            var bc = zone.AddComponent<BoxCollider>(); bc.isTrigger = true;
            var ls = g.transform.lossyScale; bc.size = new Vector3(Mathf.Max(1.2f, b.size.x) / ls.x, Mathf.Max(1.2f, b.size.y) / ls.y, Mathf.Max(1.2f, b.size.z) / ls.z);
            var it = Interactable.Add(zone, "NASA data:", label, info); it.Range = 6f;
            return it;
        }
        public static void Tell(string who, string text, string star, string starName)
        {
            if (!Game.Hud) return;
            Game.Hud.Toast("REAL NASA DATA", who, "robot", HC.Cyan);
            Game.Hud.Say(text, 8);
            AstroPass.Award(star, starName, 1);
        }
    }

    /// <summary>A loop of free spots AROUND THE MARS BASE (the shelter, the plantation, the solar panels and the base),
    /// away from buildings, rocks and steep hills. The robots travel along it.</summary>
    public static class BaseLoop
    {
        static List<Vector3> loop;
        public static Vector2 Centre => MarsWorld.BaseXZ; // round the MARS BASE itself
        /// <summary>Free ground: flat, no building, no rock (small rocks are fine).</summary>
        public static bool IsClear(Vector3 p, float r) => Clear(p, r);
        static bool Clear(Vector3 p, float r)
        {
            if (MarsTerrain.Normal(p.x, p.z).y < 0.93f) return false;           // too steep
            if (Vector2.Distance(new Vector2(p.x, p.z), MarsWorld.PadXZ) < 18f) return false; // not under the rocket
            if (ChargePad.I && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(ChargePad.I.Spot.x, ChargePad.I.Spot.z)) < 20f) return false; // never round the rover CHARGING PAD (it got in the way)
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1.6f, r, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is TerrainCollider) && !c.GetComponent<Bumpable>() && !c.GetComponentInParent<RoverNPC>() && !c.GetComponentInParent<HeliNPC>()) return false; // small rocks: the rover drives over them
            return true;
        }
        static bool ClearLine(Vector3 a, Vector3 b)
        {
            float d = Vector3.Distance(a, b);
            for (float k = 0; k <= d; k += 2.5f) { var q = Vector3.Lerp(a, b, k / d); q.y = MarsTerrain.H(q.x, q.z); if (!Clear(q, 1.8f)) return false; }
            return true;
        }
        /// <summary>About 12 points on a ring around the base, each one checked to be free, and the road between them too.</summary>
        public static List<Vector3> Get()
        {
            if (loop != null) return loop;
            Physics.SyncTransforms();
            loop = new List<Vector3>(); var c = Centre;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                foreach (float r in new[] { MarsWorld.BaseSize * 0.85f, MarsWorld.BaseSize * 0.75f, MarsWorld.BaseSize * 0.95f, MarsWorld.BaseSize * 1.1f, MarsWorld.BaseSize * 1.25f })
                {
                    var p = new Vector3(c.x + Mathf.Cos(a) * r, 0, c.y + Mathf.Sin(a) * r); p.y = MarsTerrain.H(p.x, p.z);
                    if (Clear(p, 2.2f) && (loop.Count == 0 || ClearLine(loop[loop.Count - 1], p))) { loop.Add(p); break; }
                }
            }
            while (loop.Count > 3 && !ClearLine(loop[loop.Count - 1], loop[0])) loop.RemoveAt(loop.Count - 1); // the loop closes safely too
            if (loop.Count < 3) { loop.Clear(); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var p = new Vector3(c.x + Mathf.Cos(a) * MarsWorld.BaseSize, 0, c.y + Mathf.Sin(a) * MarsWorld.BaseSize); p.y = MarsTerrain.H(p.x, p.z); loop.Add(p); } }
            return loop;
        }
        /// <summary>A free spot on the loop, a short hop (10 to 40 m) away from here.</summary>
        public static Vector3 RandomSpot(Vector3? near = null)
        {
            var l = Get(); var p = l[Random.Range(0, l.Count)];
            if (near.HasValue) { var ok = l.FindAll(q => { float d = Vector3.Distance(new Vector3(q.x, 0, q.z), new Vector3(near.Value.x, 0, near.Value.z)); return d > 10f && d < 40f; }); if (ok.Count > 0) p = ok[Random.Range(0, ok.Count)]; } var r = Random.insideUnitCircle * 6f;
            var q = new Vector3(p.x + r.x, 0, p.z + r.y); q.y = MarsTerrain.H(q.x, q.z);
            return Clear(q, 2f) ? q : p;
        }
    }

    /// <summary>NASA's PERSEVERANCE rover drives a loop AROUND THE BASE, like the real one: it turns in place on its
    /// 4 steering wheels, drives a short way, stops to look around with its mast camera (AutoNav), then drives on.
    /// It stops when you come close. Press E for real data.</summary>
    public class RoverNPC : MonoBehaviour
    {
        // real top speed: 4.2 cm/s. Our Mars clock runs about 100 times faster than real time, so here it is sped up.
        const float Speed = 0.45f, TurnRate = 20f;
        Vector3 normal = Vector3.up; float wait = 4f, yaw, legLeft; int next;
        Transform mast; Quaternion mast0; float mastAngle;
        List<Vector3> route;

        void Start()
        {
            route = BaseLoop.Get();
            // start on the loop, at the point nearest the shelter (so you meet it soon)
            float bd = 1e9f; var sh = new Vector3(MarsWorld.BunkerXZ.x, 0, MarsWorld.BunkerXZ.y);
            for (int i = 0; i < route.Count; i++) { float d = Vector3.Distance(new Vector3(route[i].x, 0, route[i].z), sh); if (d < bd) { bd = d; next = i; } }
            transform.position = route[next]; next = (next + 1) % route.Count;
            yaw = transform.eulerAngles.y;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "top") mast = t; // the head of the camera mast (Mastcam-Z, NavCams)
            if (mast) mast0 = mast.localRotation;
            RobotNPC.AddUse(gameObject, "PERSEVERANCE", Info);
        }

        void Info()
        {
            var w = NasaApi.I ? NasaApi.I.LastSol : null;
            string weather = w != null ? $" Tonight: {w.tempMinC:0} °C (NASA InSight)." : "";
            RobotNPC.Tell("Perseverance rover",
                "This is PERSEVERANCE, a real NASA rover on Mars since 2021. It is slow: only 4 cm a second! Its MOXIE machine made oxygen from Mars air." + weather,
                "percy", "Met the Perseverance rover");
        }

        void Update()
        {
            if (Game.Paused || route == null || route.Count == 0) return;
            float dt = Time.deltaTime;
            // the mast camera pans left and right while the rover stands still (taking pictures to plan the path)
            float want = wait > 0 ? Mathf.Sin(Time.time * 0.6f) * 60f : 0f;
            mastAngle = Mathf.MoveTowards(mastAngle, want, 40f * dt);
            if (mast) { var axis = mast.parent ? mast.parent.InverseTransformDirection(transform.up) : Vector3.up; mast.localRotation = Quaternion.AngleAxis(mastAngle, axis) * mast0; }
            if (wait > 0) { wait -= dt; return; }
            var p = Game.Player;
            if (p && Vector3.Distance(p.transform.position, transform.position) < 6f) return; // it stops for you
            var target = route[next];
            var to = target - transform.position; to.y = 0;
            if (to.magnitude < 0.8f) { next = (next + 1) % route.Count; wait = Random.Range(4f, 8f); return; }
            float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float newYaw = Mathf.MoveTowardsAngle(yaw, wantYaw, TurnRate * dt);
            bool facing = Mathf.Abs(Mathf.DeltaAngle(newYaw, wantYaw)) < 2f;
            var pos = transform.position;
            if (facing)
            {
                pos += Quaternion.Euler(0, newYaw, 0) * Vector3.forward * Speed * dt;
                legLeft -= Speed * dt;
                if (legLeft <= 0) { legLeft = Random.Range(8f, 14f); wait = Random.Range(3f, 5f); } // drive a short way, then stop and look
            }
            pos.y = MarsTerrain.H(pos.x, pos.z);
            yaw = newYaw; normal = Vector3.Slerp(normal, MarsTerrain.Normal(pos.x, pos.z), dt * 3f);
            transform.position = pos;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, yaw, 0);
        }
    }

    /// <summary>NASA's INGENUITY helicopter hops from spot to spot AROUND THE BASE, like the real flights:
    /// the two rotors spin up on the ground (in opposite directions, about 2,500 turns a minute), it climbs straight up
    /// to about 10 m, flies across at about 5 m/s with a small tilt, stops, comes straight down and lands, then rests.</summary>
    public class HeliNPC : MonoBehaviour
    {
        enum Phase { Rest, SpinUp, Climb, Cruise, Descend, SpinDown }
        Phase phase = Phase.Rest; float t, rest = 8f, rpm, spin, yaw;
        Vector3 from, to;
        readonly List<Transform> rotors = new List<Transform>(); readonly List<Quaternion> rotor0 = new List<Quaternion>();
        const float Cruise = 10f, CruiseSpeed = 5f, ClimbSpeed = 1.5f;

        void Start()
        {
            var spot = BaseLoop.RandomSpot(); transform.position = spot; yaw = transform.eulerAngles.y;
            foreach (var x in GetComponentsInChildren<Transform>(true))
                if (x.name.StartsWith("rotors")) { rotors.Add(x); rotor0.Add(x.localRotation); } // the upper and the lower rotor
            RobotNPC.AddUse(gameObject, "INGENUITY", () => RobotNPC.Tell("Ingenuity helicopter",
                "This is INGENUITY, the first helicopter on another planet! Its blades spin 2,500 times a minute. It flew 72 times on Mars.",
                "ingenuity", "Met the Ingenuity helicopter"));
        }

        void Update()
        {
            if (Game.Paused) return;
            float dt = Time.deltaTime; t += dt;
            var p = transform.position; float g = MarsTerrain.H(p.x, p.z);
            switch (phase)
            {
                case Phase.Rest:
                    rpm = 0;
                    if (t > rest) { phase = Phase.SpinUp; t = 0; to = BaseLoop.RandomSpot(p); }
                    break;
                case Phase.SpinUp: // the rotors reach full speed BEFORE it lifts off
                    rpm = Mathf.Clamp01(t / 3f);
                    if (t > 3f) { phase = Phase.Climb; t = 0; FX.DustBlast(p, 0.5f); }
                    break;
                case Phase.Climb:
                    rpm = 1; p.y = Mathf.MoveTowards(p.y, g + Cruise, ClimbSpeed * dt); transform.position = p;
                    if (p.y >= g + Cruise - 0.05f) { phase = Phase.Cruise; t = 0; from = p; }
                    break;
                case Phase.Cruise:
                    {
                        rpm = 1;
                        var d = to - p; d.y = 0;
                        if (d.magnitude < 0.3f) { phase = Phase.Descend; t = 0; break; }
                        var step = Vector3.ClampMagnitude(d, CruiseSpeed * dt); p += step; p.y = MarsTerrain.H(p.x, p.z) + Cruise; transform.position = p;
                        // it does not turn its body: it just tilts a little toward where it flies
                        float slow = Mathf.Clamp01(d.magnitude / 4f);
                        var tiltAxis = Vector3.Cross(Vector3.up, d.normalized);
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.AngleAxis(7f * slow, tiltAxis) * Quaternion.Euler(0, yaw, 0), dt * 3f);
                        break;
                    }
                case Phase.Descend:
                    rpm = 1; p.y = Mathf.MoveTowards(p.y, g, ClimbSpeed * 0.8f * dt); transform.position = p;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), dt * 3f);
                    if (p.y <= g + 0.01f) { phase = Phase.SpinDown; t = 0; FX.DustBlast(p, 0.4f); }
                    break;
                case Phase.SpinDown:
                    rpm = 1 - Mathf.Clamp01(t / 3f);
                    if (t > 3f) { phase = Phase.Rest; t = 0; rest = Random.Range(15f, 25f); }
                    break;
            }
            // two rotors, one above the other, turning in OPPOSITE directions around the mast (shown slower than real, or it would flicker)
            spin += dt * 1300f * rpm;
            var axis = transform.up;
            for (int i = 0; i < rotors.Count; i++)
            {
                var r = rotors[i]; var ax = r.parent ? r.parent.InverseTransformDirection(axis) : Vector3.up;
                r.localRotation = Quaternion.AngleAxis(i % 2 == 0 ? spin : -spin, ax) * rotor0[i];
            }
        }
    }
}
