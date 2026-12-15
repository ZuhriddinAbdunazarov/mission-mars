using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Procedural Jezero-like crater basin: dunes, ridges, impact craters and a huge rim wall
    /// that doubles as the natural map boundary.</summary>
    public static class MarsTerrain
    {
        public const float Size = 900f;
        public const float MaxH = 160f;
        public const float Base = 22f;
        public static Terrain T;

        // ---- SCIENCE PLACES (missions 7 and 8) ----
        /// <summary>The CANYON on the east side, like the canyons of Valles Marineris: one long winding gorge, 20 m deep, between wild jagged
        /// mountains, with layered cliffs, gullies, sand slopes at the bottom and dead-end side gorges.
        /// A ramp IN on the west and a ramp OUT on the east.</summary>
        public static readonly Vector2 CanyonC = new Vector2(150, -15);
        public const float CanyonIn = 16f, CanyonOut = 46f, CanyonDepth = 20f, CanyonWall = 8f, RampLen = 34f, RampHalfW = 4.5f;
        public static readonly Vector2 CanyonInDir = new Vector2(-1, 0), CanyonOutDir = new Vector2(1, 0);
        /// <summary>The HAPPY FACE crater (Galle crater, 230 km wide on Mars; here about 1,900 times smaller), north of the base.
        /// Its "eyes" are two groups of hills and its "smile" is a curved chain of hills: you only see the face from high above.</summary>
        public static readonly Vector2 HappyC = new Vector2(-20, 170);
        public const float HappyR = 60f;

        public struct Crater { public Vector2 c; public float r, depth, rim; }
        public struct Flat { public Vector2 c; public float r, fall; public float h; }

        public static readonly List<Crater> Craters = new List<Crater>();
        public static readonly List<Flat> Flats = new List<Flat>();

        static float Fbm(float x, float y, int oct)
        {
            float a = 0.5f, f = 1, s = 0;
            for (int i = 0; i < oct; i++) { s += a * (Mathf.PerlinNoise(x * f + 31.7f * i, y * f + 17.3f * i) * 2 - 1); f *= 2.03f; a *= 0.5f; }
            return s;
        }
        static float Ridged(float x, float y, int oct)
        {
            float a = 0.5f, f = 1, s = 0;
            for (int i = 0; i < oct; i++) { float n = 1 - Mathf.Abs(Mathf.PerlinNoise(x * f + 11.1f * i, y * f + 5.3f * i) * 2 - 1); s += a * n * n; f *= 2.1f; a *= 0.5f; }
            return s;
        }

        static void Layout()
        {
            Craters.Clear(); Flats.Clear();
            var rng = new System.Random(42);
            // named craters near the parts
            Craters.Add(new Crater { c = new Vector2(-122, 108), r = 30, depth = 7, rim = 3.2f });
            Craters.Add(new Crater { c = new Vector2(118, -132), r = 26, depth = 6, rim = 3f });
            Craters.Add(new Crater { c = new Vector2(-150, -10), r = 16, depth = 4, rim = 2 });
            Craters.Add(new Crater { c = new Vector2(95, 210), r = 22, depth = 5, rim = 2.5f });
            Craters.Add(new Crater { c = new Vector2(-40, -190), r = 40, depth = 8, rim = 4 });
            for (int i = 0; i < 26; i++)
            {
                var c = new Vector2((float)rng.NextDouble() * 640 - 320, (float)rng.NextDouble() * 640 - 320);
                if (c.magnitude < 130) continue;
                float r = 4 + (float)System.Math.Pow(rng.NextDouble(), 2.2) * 26;
                Craters.Add(new Crater { c = c, r = r, depth = r * 0.22f, rim = r * 0.09f });
            }
            // the outpost sits on a wide flat plain
            Flats.Add(new Flat { c = new Vector2(0, 0), r = 70, fall = 40, h = 0 });
            Flats.Add(new Flat { c = MarsWorld.IceXZ[MarsWorld.CaveIndex], r = 12, fall = 10, h = 0 }); // level ground around the ICE MINE shaft
            Flats.Add(new Flat { c = CanyonC, r = CanyonOut + RampLen + 4, fall = 30, h = 0 }); // flat plain around the canyon (the canyon is cut into it)
            Flats.Add(new Flat { c = HappyC, r = HappyR * 1.25f, fall = 30, h = 0 });          // flat plain around the Happy Face crater

            // craters HERE AND THERE, also on the plain around the outpost: meteorites hit Mars for billions of years,
            // so there are a few big ones and many small ones everywhere (they never sit on a building, a path or a part)
            Late.Clear();
            var keep = new List<(Vector2 c, float r)> { (MarsWorld.WakeXZ, 12), (MarsWorld.CrashXZ, 32), (MarsWorld.BunkerXZ, 26), (MarsWorld.PadXZ, 22),
                (MarsWorld.BaseXZ, MarsWorld.BaseSize * 1.2f), (new Vector2(-58, 30), 10) };
            foreach (var q in MarsWorld.IceXZ) keep.Add((q, 12));
            keep.Add((CanyonC, CanyonOut + RampLen + 10)); keep.Add((HappyC, HappyR * 1.5f));
            foreach (var q in new[] { new Vector2(-118, 102), new Vector2(116, 96), new Vector2(110, -124), new Vector2(-110, -116), new Vector2(-146, -8), new Vector2(20, 150) }) keep.Add((q, 14));
            // the walk from the crash site to the shelter stays clear
            for (float k = 0; k <= 1; k += 0.1f) keep.Add((Vector2.Lerp(MarsWorld.WakeXZ, MarsWorld.BunkerXZ, k), 9));
            bool Free(Vector2 c, float r) { foreach (var (kc, kr) in keep) if (Vector2.Distance(c, kc) < kr + r * 1.3f) return false; foreach (var o in Late) if (Vector2.Distance(c, o.c) < (o.r + r) * 1.2f) return false; return true; }
            var rr = new System.Random(77);
            int big = 0, small = 0;
            for (int i = 0; i < 2000 && (big < 9 || small < 34); i++)
            {
                bool isBig = big < 9 && i % 4 == 0;
                float r = isBig ? 7 + (float)rr.NextDouble() * 7 : 3 + (float)rr.NextDouble() * 3;
                float ang = (float)rr.NextDouble() * Mathf.PI * 2, dist = 30 + (float)rr.NextDouble() * 230;
                var c = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                if (!Free(c, r)) continue;
                Late.Add(new Crater { c = c, r = r, depth = r * 0.2f, rim = r * 0.09f });
                if (isBig) big++; else small++;
            }
        }
        /// <summary>Craters added on top of the flat plain (so they show near the outpost too).</summary>
        public static readonly List<Crater> Late = new List<Crater>();

        /// <summary>Height in metres at world XZ (terrain centred on origin).</summary>
        public static float RawHeight(float x, float z)
        {
            float h = Base;
            float r = new Vector2(x, z).magnitude / (Size * 0.5f);
            // dunes & undulation
            h += Fbm(x * 0.008f, z * 0.008f, 5) * 3.2f;
            h += Ridged(x * 0.0035f + 3, z * 0.0035f + 7, 4) * 9f - 4f;
            // dune ripples in sandy lowlands
            h += Mathf.Sin((x * 0.6f + z * 0.8f) * 0.12f + Fbm(x * 0.02f, z * 0.02f, 2) * 3f) * 0.18f;
            // crater rim (Jezero wall) as world boundary
            float rimNoise = Fbm(x * 0.006f + 50, z * 0.006f, 5);
            h += Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.58f, 0.98f, r + rimNoise * 0.06f)) * (75f + rimNoise * 30f);
            h += Mathf.Clamp01(Mathf.InverseLerp(0.7f, 1f, r)) * Ridged(x * 0.012f, z * 0.012f, 4) * 18f;

            foreach (var c in Craters)
            {
                float d = Vector2.Distance(new Vector2(x, z), c.c) / c.r;
                if (d > 2.2f) continue;
                float bowl = d < 1 ? (d * d - 1) * c.depth : 0;
                float rim = c.rim * Mathf.Exp(-Mathf.Pow((d - 1) / 0.28f, 2));
                h += bowl + rim;
            }
            foreach (var f in Flats)
            {
                float d = Vector2.Distance(new Vector2(x, z), f.c);
                float k = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(f.r, f.r + f.fall, d));
                float target = FlatBase(f.c) + f.h;
                h = Mathf.Lerp(h, target, k);
            }
            foreach (var c in Late)
            {
                float d = Vector2.Distance(new Vector2(x, z), c.c) / c.r;
                if (d > 2.2f) continue;
                h += (d < 1 ? (d * d - 1) * c.depth : 0) + c.rim * Mathf.Exp(-Mathf.Pow((d - 1) / 0.28f, 2));
            }
            h -= CanyonCut(x, z);
            h += HappyFace(x, z, out _);
            var approach=(MarsWorld.WakeXZ-MarsWorld.BunkerXZ).normalized;
            var hatch=MarsWorld.BunkerXZ+approach*10.65f;
            var offset=new Vector2(x,z)-hatch;
            float lateral=Mathf.Abs(offset.x*approach.y-offset.y*approach.x);
            float forward=Vector2.Dot(offset,approach);
            float trench=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,3.1f,lateral)))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,-4,forward))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,5,forward)));
            h-=.24f*trench;
            // (Dec 14) under the shelter's airlock room (behind the door, under the hill): the ground goes down so it never pokes through the floor
            float room=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,2.4f,lateral)))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-5.6f,-5.0f,forward))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.0f,-0.5f,forward)));
            h-=.7f*room;
            var skid = new Vector2(x, z) - MarsWorld.CrashXZ;
            float along = Mathf.InverseLerp(-16,-6,skid.y) * (1-Mathf.InverseLerp(4,8,skid.y));
            float furrow = Mathf.Exp(-skid.x*skid.x/3f);
            return h + along * (-.23f*furrow + .12f*Mathf.Exp(-Mathf.Pow((Mathf.Abs(skid.x)-2.1f)/.65f,2)));

        }

        /// <summary>How deep the canyon cuts the ground here (0 = not in the canyon; below 0 = the mountains around it).</summary>
        public static float CanyonCut(float x, float z) => CanyonShape(x, z, out _);

        // ---- THE CANYON: one long winding gorge (west ramp -> S-bends -> east ramp) with dead-end side gorges,
        //      cut 20 m deep into the plain, between wild jagged mountains that rise right from the cliff tops ----
        const float CanyonHalfLen = CanyonOut + RampLen + 2;   // the ramp tops sit this far west and east of CanyonC
        const float RampFoot = 40f;                            // the ramps reach the floor this far from the middle
        /// <summary>Sideways offset of the gorge (metres, +z = north) at 0..1 along it. Straight at both ends (the ramps),
        /// two big S-bends and a small wobble in between.</summary>
        static float CanyonBend(float s)
        {
            float sp = Mathf.Sin(Mathf.PI * s);
            return 15f * (Mathf.Sin(2 * Mathf.PI * s) - 0.5f * Mathf.Sin(4 * Mathf.PI * s)) + 2.5f * sp * sp * Mathf.Sin(7 * Mathf.PI * s + 0.7f);
        }
        /// <summary>The middle of the gorge floor (world XZ) at 0..1 along it: 0 = top of the west ramp, 1 = top of the east ramp.</summary>
        public static Vector2 CanyonPoint(float s)
        {
            s = Mathf.Clamp01(s);
            return CanyonC + new Vector2(Mathf.Lerp(-CanyonHalfLen, CanyonHalfLen, s), CanyonBend(s));
        }
        /// <summary>A point beside the middle of the gorge floor: "off" metres to the left (+) or right (-) of the way east.</summary>
        public static Vector2 CanyonSide(float s, float off)
        {
            var d = (CanyonPoint(s + 0.004f) - CanyonPoint(s - 0.004f)).normalized;
            return CanyonPoint(s) + new Vector2(-d.y, d.x) * off;
        }
        /// <summary>Where the WEST ramp reaches the floor (0..1 along the gorge).</summary>
        public static float CanyonRampFootS => (CanyonHalfLen - RampFoot) / (2 * CanyonHalfLen);

        /// <summary>The SIDE GORGES: dead ends off the main gorge, like the maze of Noctis Labyrinthus (offsets from where they start).
        /// They get narrower and shallower toward the end and never cross the ramps.</summary>
        static readonly (float s, Vector2[] pts)[] SideGorgeDefs =
        {
            (0.30f, new[] { Vector2.zero, new Vector2(4, 12), new Vector2(10, 21), new Vector2(7, 30) }),
            (0.45f, new[] { Vector2.zero, new Vector2(-6, -10), new Vector2(-14, -17), new Vector2(-17, -27) }),
            (0.62f, new[] { Vector2.zero, new Vector2(6, -12), new Vector2(4, -21), new Vector2(11, -29) }),
            (0.72f, new[] { Vector2.zero, new Vector2(-2, 12), new Vector2(-8, 21), new Vector2(-5, 30) }),
        };
        static Vector2[] gorgeMain; static Vector2[][] gorgeSide;
        static void BuildGorges()
        {
            if (gorgeMain != null) return;
            int n = 165; gorgeMain = new Vector2[n];
            for (int i = 0; i < n; i++) gorgeMain[i] = CanyonPoint(i / (float)(n - 1));
            gorgeSide = new Vector2[SideGorgeDefs.Length][];
            for (int k = 0; k < SideGorgeDefs.Length; k++)
            {
                var (s, pts) = SideGorgeDefs[k]; var o = CanyonPoint(s); var a = new Vector2[pts.Length];
                for (int i = 0; i < pts.Length; i++) a[i] = o + pts[i];
                gorgeSide[k] = a;
            }
        }
        /// <summary>Distance from q to a path of points, and how far along it (0..1) the nearest point is.</summary>
        static float PathDist(Vector2[] path, Vector2 q, out float along)
        {
            float total = 0; for (int i = 1; i < path.Length; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float best = float.MaxValue, run = 0; along = 0;
            for (int i = 1; i < path.Length; i++)
            {
                var a = path[i - 1]; var ab = path[i] - a; float L2 = ab.sqrMagnitude, L = Mathf.Sqrt(L2);
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2);
                float d = (q - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; along = (run + t * L) / total; }
                run += L;
            }
            return Mathf.Sqrt(best);
        }
        /// <summary>Depth of a gorge at distance d from its middle line: a steep cliff of layered rock at the top, then a sand slope
        /// (talus) that flattens out onto the floor. t comes back as 0 on top, 0..1 down the wall, 1 on the floor.</summary>
        static float GorgeCut(float d, float halfW, float wallW, float depth, float x, float z, out float t)
        {
            t = 1 - Mathf.Clamp01((d - halfW) / wallW);
            if (t > 0 && t < 1)   // spurs and gullies: ridges that run straight down the cliffs
            {
                float g = Mathf.Abs(Mathf.Sin((x + z) * 0.37f + Fbm(x * 0.05f, z * 0.05f, 2) * 3f)) - 0.55f;
                t = Mathf.Clamp01(t + 0.22f * g * Mathf.Sin(Mathf.PI * t));
            }
            float D = t < 0.42f ? 0.74f * Mathf.SmoothStep(0, 1, t / 0.42f) : 0.74f + 0.26f * (1 - Mathf.Pow(1 - (t - 0.42f) / 0.58f, 2));
            return D * depth;
        }

        /// <summary>Ground cut (metres down; negative = mountain up). wall: 0 on top, 0..1 down a cliff, 1 on the floor (0.6 on the ramp roads).</summary>
        public static float CanyonShape(float x, float z, out float wall)
        {
            wall = 0;
            var q = new Vector2(x, z); var p = q - CanyonC;
            if (Mathf.Abs(p.x) > CanyonHalfLen + 6 || Mathf.Abs(p.y) > 80f) return 0;
            BuildGorges();
            // the main gorge
            float dM = PathDist(gorgeMain, q, out float sM);
            float u = Mathf.Abs(Mathf.Lerp(-CanyonHalfLen, CanyonHalfLen, sM));              // distance from the middle, east or west
            float depthM = CanyonDepth * Mathf.Clamp01(Mathf.InverseLerp(CanyonHalfLen, RampFoot, u));
            float onRamp = Mathf.InverseLerp(RampFoot - 4, RampFoot + 6, u);
            float halfM = Mathf.Lerp(7f + 2.6f * (Mathf.PerlinNoise(sM * 7f + 3.1f, 0.5f) * 2 - 1), RampHalfW, onRamp);
            float wallM = 4f + 0.3f * depthM;
            float cut = GorgeCut(dM, halfM, wallM, depthM, x, z, out float t);
            float rim = dM - halfM - wallM, rimS = 1e6f;                                       // how far past the cliff top of the main gorge / of a side gorge
            if (t >= 1 && onRamp > 0.5f && depthM < CanyonDepth - 0.5f) wall = 0.6f;          // the ramp road: sand and stones
            else wall = t;
            // the side gorges: where one is deeper than the main gorge here, it wins (it joins the main floor smoothly)
            for (int k = 0; k < gorgeSide.Length; k++)
            {
                float dS = PathDist(gorgeSide[k], q, out float a);
                float halfS = Mathf.Lerp(5f, 1.8f, a), wallS = Mathf.Lerp(9f, 7f, a), depthS = CanyonDepth * Mathf.Lerp(1f, 0.62f, a);
                rimS = Mathf.Min(rimS, dS - halfS - wallS);
                float cS = GorgeCut(dS, halfS, wallS, depthS, x, z, out float tS);
                if (cS > cut) { cut = cS; wall = tS; }
            }
            if (wall >= 1) cut += Fbm(x * 0.04f, z * 0.04f, 3) * 1.4f;                        // a floor of low dunes
            // the MOUNTAINS: wild, jagged peaks that rise right from the cliff tops on both sides (none in front of the ramps)
            float n = Fbm(x * 0.02f + 13, z * 0.02f + 4, 2);
            float e = rim + n * 4f;
            // a long, ragged mountain range that follows the gorge (not a round blob): a band beside the cliffs, ragged outer edge
            float lat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1f, 6f, e)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14f + 12f * n, 30f + 14f * n, e)));
            lat *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1f, 6f, rimS + n * 2f));        // the side gorges are notches cut into the range
            float alongK = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(50f, 72f, u));
            float ell = (p.x / 84f) * (p.x / 84f) + (p.y / 74f) * (p.y / 74f) + 0.25f * Fbm(x * 0.03f + 2, z * 0.03f + 6, 2);
            float radK = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1f, ell));
            float m = lat * alongK * radK;
            if (m > 0.001f)
            {
                float peaks = Ridged(x * 0.034f + 40, z * 0.034f + 12, 4), jag = Ridged(x * 0.11f + 7, z * 0.11f + 3, 2);
                cut -= m * (6f + 30f * Mathf.Pow(Mathf.Clamp01(peaks), 1.5f) + 5f * jag);
            }
            return cut;
        }

        /// <summary>The Happy Face crater, shaped like Galle crater: a flat, dusty floor inside a rough rim of knobby mountains
        /// (broken on the west side, so the rover can get in), two "eyes" that are clusters of small hills and a "smile" that is a curved chain of hills.
        /// From the ground you see only hills; from high above your brain joins them into a face. "feature" = 1 on the rocky parts.</summary>
        public static float HappyFace(float x, float z, out float feature)
        {
            feature = 0;
            var p = (new Vector2(x, z) - HappyC) / HappyR; float d = p.magnitude;
            if (d > 1.7f) return 0;
            float ang = Mathf.Atan2(p.y, p.x); // 0 = east, PI = west
            float westGap = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, 180f) / 24f, 2)); // the way in
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            float knobs = Ridged(x * 0.075f + 3, z * 0.075f + 1, 3);                // little mountains everywhere on the rim
            // flat floor, steep inner wall
            float bowl = -7f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f - 0.3f * westGap, 1.0f + 0.12f * westGap, d))); // gentler inner wall, a long easy ramp at the west gap so you can always walk or drive out
            // the rim: not a smooth ring but a chain of massifs, higher in some places, lower in others
            float rc = 1.02f + 0.05f * Fbm(ca * 2 + 40, sa * 2, 3);
            float massif = 0.2f + 1.5f * Mathf.Clamp01(Fbm(ca * 3.2f + 11, sa * 3.2f + 4, 3) * 1.4f + 0.45f); // big mountains in some places, low and broken in others
            float rimBand = Mathf.Exp(-Mathf.Pow((d - rc) / (0.1f + 0.05f * massif), 2));
            float rim = rimBand * (2.5f + 5.5f * massif * (0.45f + knobs)) * (1 - 0.88f * westGap);
            // hummocky ground thrown out around the crater
            float ejecta = Mathf.Clamp01(Mathf.InverseLerp(1.0f, 1.15f, d)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.2f, 1.65f, d))) * knobs * 1.6f * (1 - westGap);
            float h = bowl + rim + ejecta;
            // eyes: clusters of knobby hills, up and to each side
            foreach (int s in new[] { -1, 1 })
            {
                var e = p - new Vector2(s * 0.3f, 0.26f); float de = e.magnitude / 0.12f;
                if (de < 1.6f) { float m = Mathf.Exp(-de * de * 1.5f); h += m * (2.5f + 4.5f * Ridged(x * 0.16f + s, z * 0.16f, 2)); feature = Mathf.Max(feature, Mathf.Clamp01(1.4f - de)); }
            }
            // smile: a chain of hills along the lower part of a circle (from about 7 to 5 o'clock), with small gaps like the real one
            var mm = p - new Vector2(0, 0.06f); float mr = mm.magnitude, ma = Mathf.Atan2(mm.y, mm.x) * Mathf.Rad2Deg; // -90 = straight down
            float arc = Mathf.Clamp01(1 - Mathf.Abs(Mathf.DeltaAngle(ma, -90f)) / 62f);
            float band = Mathf.Exp(-Mathf.Pow((mr - 0.46f + 0.02f * Fbm(x * 0.05f, z * 0.05f, 2)) / 0.06f, 2));
            if (arc > 0 && band > 0.01f)
            {
                float chain = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(ma * Mathf.Deg2Rad * 9f));   // separate hills along the curve
                float k = band * Mathf.SmoothStep(0, 1, arc * 2.2f);
                h += k * chain * (3f + 3.5f * Ridged(x * 0.2f, z * 0.2f, 2));
                feature = Mathf.Max(feature, Mathf.Clamp01(k * 1.6f));
            }
            // the rim mountains are bare rock (they outline the face from above)
            feature = Mathf.Max(feature, Mathf.Clamp01(rimBand * 1.3f * (1 - 0.85f * westGap)) * Mathf.Clamp01(0.4f + knobs));
            return h;
        }

        static readonly Dictionary<Vector2, float> flatCache = new Dictionary<Vector2, float>();
        static float FlatBase(Vector2 c)
        {
            if (flatCache.TryGetValue(c, out var v)) return v;
            // height without flats, averaged
            float s = 0; int n = 0;
            for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
                {
                    float x = c.x + i * 4, z = c.y + j * 4; float h = Base;
                    h += Fbm(x * 0.008f, z * 0.008f, 5) * 3.2f + Ridged(x * 0.0035f + 3, z * 0.0035f + 7, 4) * 9f - 4f;
                    s += h; n++;
                }
            return flatCache[c] = s / n;
        }

        public static Terrain Build(Material terrainMat)
        {
            Layout(); flatCache.Clear();
            int res = 513;
            var td = new TerrainData { heightmapResolution = res };
            td.size = new Vector3(Size, MaxH, Size);
            var hs = new float[res, res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = i / (float)(res - 1) * Size - Size / 2, z = j / (float)(res - 1) * Size - Size / 2;
                    hs[j, i] = Mathf.Clamp01(RawHeight(x, z) / MaxH);
                }
            td.SetHeights(0, 0, hs);

            // ---- texture layers ----
            var layers = new[]
            {
                Layer("red_sand", new Vector2(11, 11), new Color(1.0f, 0.70f, 0.50f)),
                Layer("red_laterite_soil_stones", new Vector2(8, 8), new Color(1.0f, 0.74f, 0.58f)),
                Layer("mars_rock", new Vector2(12, 12), Color.white), // red-brown rock (pre-tinted: URP terrain ignores the remap tint)
                Layer("cracked_red_ground", new Vector2(9, 9), new Color(1.0f, 0.56f, 0.4f)),
            };
            td.terrainLayers = layers;
            int ar = 512; td.alphamapResolution = ar;
            var am = new float[ar, ar, 4];
            for (int j = 0; j < ar; j++)
                for (int i = 0; i < ar; i++)
                {
                    float u = i / (float)(ar - 1), v = j / (float)(ar - 1);
                    float x = u * Size - Size / 2, z = v * Size - Size / 2;
                    float steep = td.GetSteepness(u, v);
                    float hgt = td.GetInterpolatedHeight(u, v);
                    float n1 = Mathf.PerlinNoise(x * 0.02f + 9, z * 0.02f + 3);
                    float n2 = Mathf.PerlinNoise(x * 0.045f + 1, z * 0.045f + 8);
                    float rock = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 30, steep)) + Mathf.Clamp01((hgt - 70) / 40f) * 0.6f;
                    HappyFace(x, z, out float face); rock = Mathf.Max(rock, face * 1.2f);
                    float cc = CanyonShape(x, z, out float cwall);
                    float stones = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 0.7f, n1)) * 0.9f;
                    float cracked = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.62f, 0.8f, n2)) * 0.8f;
                    if (cwall > 0.02f && cwall < 0.5f && cc > 0.4f) { bool band = Mathf.Repeat(cc / 2.6f + n1 * 0.4f, 1f) < 0.45f; if (band) { cracked = 1f; rock *= 0.25f; } else rock = 1f; } // the cliff: stripes of rock layers
                    else if (cc < -2f && steep > 24f) { bool band = Mathf.Repeat(-cc / 3.1f + n1 * 0.5f, 1f) < 0.4f; if (band) { cracked = Mathf.Max(cracked, 0.8f); rock *= 0.3f; } else rock = 1f; } // the mountains: layered rock too
                    else if (cwall >= 0.5f && cwall < 0.98f) { rock *= 0.35f; stones = Mathf.Max(stones, 0.7f); }   // the sand and stone slope below the cliff
                    if (cwall >= 0.98f) { cracked = Mathf.Max(cracked, 0.55f + n2 * 0.4f); rock *= 0.2f; }            // the dry canyon floor (old mud, cracked)
                    // crash scar
                    float crash = 0;
                    cracked = Mathf.Max(cracked, crash);
                    float sand = 1;
                    float[] w = { sand, stones, rock * 1.6f, cracked };
                    // normalise with priority to rock on slopes
                    float s = 0; for (int k = 0; k < 4; k++) { w[k] = Mathf.Max(0, w[k]); }
                    w[0] = Mathf.Max(0, 1 - Mathf.Max(w[1], Mathf.Max(w[2], w[3])));
                    for (int k = 0; k < 4; k++) s += w[k];
                    for (int k = 0; k < 4; k++) am[j, i, k] = w[k] / s;
                }
            td.SetAlphamaps(0, 0, am);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Mars Terrain";
            go.transform.position = new Vector3(-Size / 2, 0, -Size / 2);
            var t = go.GetComponent<Terrain>();
            t.materialTemplate = terrainMat;
            t.heightmapPixelError = 1; // full detail up close: the ground you SEE is the ground you stand on (4 made the astronaut look like he floats)
            t.basemapDistance = 220;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            t.drawInstanced = false;
            T = t;
            return t;
        }

        static Texture2D _mask;
        /// <summary>Mask map: metallic 0, AO 1, height 0.5, smoothness 0.06 (matte soil). Without it URP uses diffuse alpha (=1) as smoothness and the ground looks wet.</summary>
        static Texture2D MaskTex
        {
            get
            {
                if (_mask) return _mask;
                _mask = new Texture2D(4, 4, TextureFormat.RGBA32, false, true);
                var c = new Color(0, 1, 0.5f, 0.06f); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = c;
                _mask.SetPixels(px); _mask.Apply(); return _mask;
            }
        }

        static TerrainLayer Layer(string tex, Vector2 tile, Color tint)
        {
            var l = new TerrainLayer
            {
                diffuseTexture = R.Tex(tex + "_diff"),
                normalMapTexture = R.Tex(tex + "_nor"),
                tileSize = tile,
                normalScale = 0.55f,
                maskMapTexture = MaskTex,
                smoothness = 0.05f,
                metallic = 0,
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1),
            };
            return l;
        }

        public static float H(float x, float z) => T ? T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y : RawHeight(x, z);
        public static Vector3 Ground(float x, float z, float up = 0) => new Vector3(x, H(x, z) + up, z);
        public static Vector3 Normal(float x, float z)
        {
            if (!T) return Vector3.up;
            var td = T.terrainData;
            return td.GetInterpolatedNormal((x + Size / 2) / Size, (z + Size / 2) / Size);
        }
    }
}
