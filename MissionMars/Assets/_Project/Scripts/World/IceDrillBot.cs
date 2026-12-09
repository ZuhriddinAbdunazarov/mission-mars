using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The AUTOMATIC ICE DRILL drives by itself. Like NASA's ground radar (Perseverance has one, RIMFAX), it finds ice
    /// under the tunnel floor and shows WHERE as coordinates (X across the tunnel, Y along it). It drives there, drills down,
    /// pulls out an ICE CORE that pops up into its trailer, the ice spot is gone, and it drives on to the next ice.
    /// You only switch it on, wait, and take the ice from the trailer.</summary>
    public class IceDrillBot : MonoBehaviour
    {
        public static IceDrillBot I;
        /// <summary>Called when an ice core lands in the trailer.</summary>
        public static System.Action OnCore;
        /// <summary>Is the drill switched on and does the trailer have room?</summary>
        public static System.Func<bool> CanWork = () => false;
        public float DrillSeconds = 9f;

        class Spot { public GameObject G; public Vector3 P; public float Back; }
        readonly List<Spot> spots = new List<Spot>();
        Transform mine; IceDrillAnim anim; TextMeshPro status; Transform trailer;
        Spot target; float drillT, waitT, beepT; int state; // 0 idle, 1 scan, 2 drive, 3 turn, 4 drill, 5 pop
        Transform core; Vector3 coreFrom; float popT;
        Material iceMat, glowMat;

        public static IceDrillBot Attach(Transform drillRoot, Transform mine, float zFrom, float zTo, System.Func<float, float> centre)
        {
            var b = drillRoot.gameObject.AddComponent<IceDrillBot>(); I = b; b.mine = mine; b.anim = drillRoot.GetComponent<IceDrillAnim>();
            if (b.anim) b.anim.Driven = true;
            b.iceMat = DirtyIce();
            b.glowMat = R.Emissive(new Color(0.85f, 0.88f, 0.9f), new Color(0.12f, 0.4f, 0.55f)); b.glowMat.mainTexture = IceTex(); // the radar marks it: a soft blue pulse
            // ice spots in the floor, left and right of the middle, along the tunnel
            int n = 0; float refY = drillRoot.position.y; // the drill stands on the floor: the floor is about this high
            for (float z = zFrom; z <= zTo; z += 4.2f, n++)
            {
                float side = (n % 2 == 0 ? -1f : 1f) * 0.55f;
                var p = new Vector3(mine.position.x + centre(z) + side, 0, mine.position.z + z);
                p.y = b.Floor(p, refY);
                var g = ProcMesh.MeshObj("FloorIce", FrostPatch(n), b.iceMat, mine);
                g.transform.position = p + Vector3.up * 0.005f; g.transform.localScale = SpotScale; g.transform.rotation = Quaternion.Euler(0, n * 37f, 0);
                b.spots.Add(new Spot { G = g, P = p });
            }
            // the status screen above the drill
            b.status = MarsWorld.World3DText(drillRoot, new Vector3(0, 3.3f, 0), "", 1.5f, new Color(0.6f, 0.95f, 1f));
            b.status.gameObject.AddComponent<Billboard>();
            return b;
        }
        public void SetTrailer(Transform t) { trailer = t; }

        /// <summary>The tunnel floor under p, near the height 'near'. Only the floor: the roof beams and the steel arches
        /// overhead are skipped (before, the drill took the highest thing it hit and jumped up onto the roof beams).</summary>
        float Floor(Vector3 p, float near)
        {
            float y = near; bool hit = false;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, near + 1.2f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform) || (trailer && h.collider.transform.IsChildOf(trailer))) continue;
                if (h.point.y > near + 0.7f) continue; // something above the wheels, not the floor
                if (!hit || h.point.y > y) { y = h.point.y; hit = true; }
            }
            return y;
        }

        // ---- Mars ice is not clear blue ice: under the ground it is frozen soil, white frost mixed with red dust
        // (like the ice NASA's Phoenix lander dug up: bright white bits in the dirt, which slowly turn to gas in the air)
        static readonly Vector3 SpotScale = new Vector3(1.1f, 1f, 0.9f), SpotSmall = new Vector3(0.35f, 0.6f, 0.3f);
        static Texture2D iceTex; static Material dirtyIce;
        public static Texture2D IceTex()
        {
            if (iceTex) return iceTex;
            const int S = 128; iceTex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "DirtyIce" };
            var frost = new Color(0.86f, 0.86f, 0.85f); var dust = new Color(0.56f, 0.36f, 0.25f); var dark = new Color(0.33f, 0.2f, 0.14f);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                float big = Mathf.PerlinNoise(u * 5f + 3.1f, v * 5f + 7.7f), small = Mathf.PerlinNoise(u * 22f + 1.3f, v * 22f + 9.2f);
                float speck = Mathf.PerlinNoise(u * 61f, v * 61f);
                float ice = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.38f, 0.62f, big * 0.7f + small * 0.3f));
                var c = Color.Lerp(dust, frost, ice);
                if (speck > 0.72f) c = Color.Lerp(c, dark, 0.55f);       // grains of soil frozen into the ice
                c *= 0.92f + 0.16f * small;
                px[y * S + x] = new Color(c.r, c.g, c.b, 1);
            }
            iceTex.SetPixels(px); iceTex.Apply(true, true);
            return iceTex;
        }
        /// <summary>Dirty Mars ice: frost with red dust in it, a little blue and glassy.</summary>
        public static Material DirtyIce()
        {
            if (dirtyIce) return dirtyIce;
            dirtyIce = R.Lit(new Color(0.78f, 0.9f, 1f), 0.55f, 0f); dirtyIce.mainTexture = IceTex(); dirtyIce.name = "DirtyMarsIce"; // a little blue and glassy, like the ice cave
            return dirtyIce;
        }
        /// <summary>A flat, ragged patch of frost in the floor (not a shiny puddle).</summary>
        static Mesh FrostPatch(int seed)
        {
            const int seg = 22; var v = new Vector3[seg + 1]; var uv = new Vector2[seg + 1]; var tri = new int[seg * 3];
            v[0] = new Vector3(0, 0.035f, 0); uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float r = 0.5f * (0.72f + 0.38f * Mathf.PerlinNoise(seed * 3.7f + Mathf.Cos(a) * 1.4f, seed * 1.9f + Mathf.Sin(a) * 1.4f));
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, 0.004f, Mathf.Sin(a) * r);
                uv[i + 1] = new Vector2(0.5f + v[i + 1].x, 0.5f + v[i + 1].z) * 0.8f + new Vector2(seed * 0.17f, seed * 0.31f);
                tri[i * 3] = 0; tri[i * 3 + 1] = (i + 1) % seg + 1; tri[i * 3 + 2] = i + 1;
            }
            uv[0] = new Vector2(0.5f, 0.5f) * 0.8f + new Vector2(seed * 0.17f, seed * 0.31f);
            var m = new Mesh { name = "FrostPatch", vertices = v, uv = uv, triangles = tri }; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
        float dustT;
        static string Coord(float v) => (v >= 0 ? "+" : "") + v.ToString("0.0");
        string Where(Vector3 p) { var l = p - mine.position; return $"X {Coord(l.x)}  Y {Coord(l.z)}"; }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var s in spots) if (s.G && !s.G.activeSelf && s.Back > 0 && Time.time > s.Back) { s.G.SetActive(true); s.G.transform.localScale = SpotScale; s.Back = 0; }
            if (!CanWork())
            {
                if (state != 0 && state != 5) { state = 0; target = null; }
                if (state == 0) Say(anim && anim.SwitchedOn ? "TRAILER FULL\n<size=70%>take the ice!</size>" : "AUTO ICE DRILL\n<size=70%>switched off</size>");
                if (state != 5) return;
            }
            switch (state)
            {
                case 0: state = 1; waitT = 1.6f; Sfx.At("beep", transform.position, 0.4f, 1.4f); break;
                case 1: // the radar looks for ice under the floor
                    waitT -= dt; Say("RADAR SCAN…\n<size=70%>looking for ice under the floor</size>");
                    if (waitT <= 0)
                    {
                        target = Nearest();
                        if (target == null) { Say("NO ICE LEFT HERE\n<size=70%>new ice is found soon</size>"); waitT = 3f; break; }
                        Sfx.At("notify", transform.position, 0.4f, 1.2f); state = 2;
                    }
                    break;
                case 2: // drive to the ice, along the tunnel
                {
                    var stop = target.P; var to = stop - transform.position; to.y = 0;
                    Say($"ICE FOUND!\n<size=70%>{Where(target.P)}  ·  {to.magnitude:0.0} m</size>");
                    Glow(target, true);
                    if (to.magnitude < 0.08f) { state = 3; break; }
                    var pl = Game.Player;
                    if (pl && Vector3.Distance(pl.transform.position, transform.position + to.normalized * 1.4f) < 1.3f)
                    {   // someone is in the way: wait and beep
                        beepT -= dt; if (beepT <= 0) { beepT = 1.2f; Sfx.At("beep", transform.position, 0.45f, 0.9f); }
                        Say("BEEP BEEP!\n<size=70%>please step aside</size>"); break;
                    }
                    // a heavy machine: it turns slowly on the spot, then rolls slowly along the floor (never up into the air)
                    var want = Quaternion.LookRotation(to);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 32f * dt);
                    bool rolling = Quaternion.Angle(transform.rotation, want) < 20f;
                    if (rolling)
                    {
                        float speed = Mathf.Min(0.45f, 0.2f + to.magnitude * 0.4f); // slows down before it stops
                        var np = Vector3.MoveTowards(transform.position, new Vector3(stop.x, transform.position.y, stop.z), speed * dt);
                        np.y = Mathf.Lerp(transform.position.y, Floor(np, transform.position.y), 6f * dt);
                        transform.position = np;
                    }
                    // dust from the wheels while it moves
                    dustT -= dt;
                    if (dustT <= 0)
                    {
                        dustT = rolling ? 0.35f : 0.7f;
                        foreach (int sd in new[] { -1, 1 })
                            FX.BrushDust(transform.TransformPoint(new Vector3(sd * 0.55f, 0.1f, -0.6f)), -transform.forward + Vector3.up * 0.4f, rolling ? 5 : 2);
                        if (Random.value < 0.3f) Sfx.At("step", transform.position, 0.25f, 0.55f); // the wheels crunch on the gravel
                    }
                    break;
                }
                case 3: // in place: start drilling
                    state = 4; drillT = 0; Sfx.At("crunch", transform.position, 0.6f, 1f); break;
                case 4:
                    drillT += dt; if (anim) anim.Run(0.6f);
                    Say($"DRILLING {Mathf.Min(99, Mathf.FloorToInt(100f * drillT / DrillSeconds))}%\n<size=70%>{Where(target.P)}</size>");
                    if (target.G) target.G.transform.localScale = Vector3.Lerp(SpotScale, SpotSmall, drillT / DrillSeconds);
                    // the auger throws up red dust and grey-white bits of frozen soil (no sparks: ice does not spark)
                    if (Mathf.Repeat(drillT, 0.4f) < dt) FX.BrushDust(target.P + Vector3.up * 0.08f, Vector3.up + Random.insideUnitSphere * 0.4f, 9);
                    if (drillT - dt <= 0.5f && drillT > 0.5f)
                    {   // a little ice turns to gas in the thin air (one short puff of white vapour)
                        var mi = FX.Mist(target.P + Vector3.up * 0.15f, null, new Color(0.9f, 0.9f, 0.92f, 0.3f));
                        var mm = mi.main; mm.loop = false; mm.stopAction = ParticleSystemStopAction.Destroy;
                    }
                    if (Mathf.Repeat(drillT, 1.6f) < dt) Sfx.At("crunch", transform.position, 0.45f, Random.Range(0.9f, 1.1f));
                    if (drillT >= DrillSeconds) StartPop();
                    break;
                case 5: // the ice core pops up out of the hole and flies into the trailer
                {
                    popT += dt;
                    var end = trailer ? trailer.position + Vector3.up * 0.5f : transform.position + Vector3.up * 1.2f;
                    if (popT < 0.7f) { core.position = coreFrom + Vector3.up * (1.6f * Mathf.Sin(popT / 0.7f * Mathf.PI * 0.5f)); core.Rotate(0, 400 * dt, 0, Space.World); }
                    else
                    {
                        float k = Mathf.Clamp01((popT - 0.7f) / 0.6f); var a = coreFrom + Vector3.up * 1.6f;
                        core.position = Vector3.Lerp(a, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f; core.Rotate(200 * dt, 0, 0, Space.Self);
                    }
                    Say("ICE CORE OUT!\n<size=70%>into the trailer</size>");
                    if (popT >= 1.3f)
                    {
                        Destroy(core.gameObject); core = null;
                        Sfx.At("thud", end, 0.5f, 1.5f); Sfx.At("pickup", end, 0.5f, 1.3f);
                        OnCore?.Invoke();
                        state = 0; target = null;
                    }
                    break;
                }
            }
        }

        void StartPop()
        {
            if (target.G) { target.G.SetActive(false); target.Back = Time.time + 75f; } // the ice here is gone (the radar finds more later)
            Glow(target, false);
            var chunk = IceCave.Chunk(mine, target.P, 0.32f, 1); // the team's glassy ice when it is there
            core = chunk ? chunk.transform : ProcMesh.Prim(PrimitiveType.Cylinder, "IceCore", mine, target.P, new Vector3(0.2f, 0.3f, 0.2f), iceMat, null, false).transform;
            coreFrom = target.P + Vector3.up * 0.2f; core.position = coreFrom; popT = 0; state = 5;
            FX.BrushDust(target.P + Vector3.up * 0.15f, Vector3.up, 24);
            Sfx.At("powerup", transform.position, 0.45f, 1.7f);
        }

        Spot Nearest()
        {
            Spot best = null; float bd = 1e9f;
            foreach (var s in spots) if (s.G && s.G.activeSelf) { float d = Vector3.Distance(s.P, transform.position); if (d < bd) { bd = d; best = s; } }
            return best;
        }
        void Glow(Spot s, bool on) { if (s != null && s.G) s.G.GetComponent<Renderer>().sharedMaterial = on && Mathf.Repeat(Time.time * 1.5f, 1f) < 0.5f ? glowMat : iceMat; }
        string last;
        void Say(string s) { if (status && s != last) { last = s; status.text = s; } }

        /// <summary>Tests: put a core straight into the trailer.</summary>
        public void TestCore() { OnCore?.Invoke(); }
    }
}
