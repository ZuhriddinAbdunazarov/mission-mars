using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>A rocket part that the wind keeps blowing away. Catch it, solve the puzzle, keep it.</summary>
    public class RocketPart
    {
        public string Id, Name, Icon; public Color Color;
        public Vector2[] Path;          // spots it tumbles between; the last one is where it stops
        public int Stage;               // index into Path
        public GameObject Go, Beam; public Interactable Use; public Light Light;
        public bool Found, Installed, Moving;
        /// <summary>The part is on the ROVER's cargo rack (they are big and heavy: the rover carries them to the pad).</summary>
        public bool Loaded;
        public int Puzzle, Section;
        public GameObject Slot, Mounted;
        public Vector3 Pos => Go.transform.position;
    }

    /// <summary>Builds the whole playable world.</summary>
    public static class MarsWorld
    {
        public static readonly Vector2 WakeXZ = new Vector2(0, 0);
        public static readonly Vector2 CrashXZ = new Vector2(10, 26);
        public static readonly Vector2 BunkerXZ = new Vector2(-22, -48); // the shelter is next to the MARS BASE
        public static readonly Vector2 PadXZ = new Vector2(40, -34);
        public static readonly Vector3 InteriorOrigin = new Vector3(0, -90, 0);
        public static readonly Vector2[] IceXZ = { new Vector2(-82, -8), new Vector2(-74, -66), new Vector2(-48, -96) };
        public static readonly Vector2 BaseXZ = new Vector2(4, -70); // the MARS BASE (bought Tripo model, Assets/Paid)
        public const float BaseSize = 34f;                            // metres across (smaller = sharper texture, real-size doors)
        public static Transform MarsBase;

        public static GameObject Root, Interior;
        public static Transform Wreck, Bunker, Pad, Rocket;
        public static Interactable BunkerDoor, ExitDoor, MoxieCrate, WaterCrate, MoxieSlot, WaterSlot, Bed, Tap, LaunchConsole, RocketUse, DataConsole;
        public static readonly List<Interactable> Pouches = new List<Interactable>();
        public static GameObject MoxieInstalled, WaterInstalled, MoxieGhost, WaterGhost;
        public static Vector3 BunkerOutside, InteriorSpawn; public static float BunkerOutsideYaw, InteriorYaw;
        public static TextMeshPro TimerText, TimerInside, TowerText; public static GameObject TimerHolo;
        public static Transform TowerBar;
        public static RocketPart[] Parts;
        public static Transform Earth, Phobos;
        public static readonly List<Light> InteriorLights = new List<Light>();
        public static Light AlarmLight;
        public static ParticleSystem MoxieBubbles, WaterDrip;
        // new missions: closed doors, power-up, oxygen leak, rover + ice
        public static Transform BunkerDoorPanel, ExitDoorPanel;
        public static Interactable BatteryPlug, PowerSwitch, LeakValve;
        public static GameObject Cable; public static ParticleSystem LeakSteam; public static Vector3 LeakPos;
        public static Rover TheRover; public static readonly List<GameObject> IceBlocks = new List<GameObject>();
        /// <summary>The ice spot nearest the shelter is inside the ICE CAVE (Mars ice hides from the Sun in dark caves).</summary>
        public static int CaveIndex { get { int best = 0; float bd = 1e9f; for (int i = 0; i < IceXZ.Length; i++) { float d = Vector2.Distance(IceXZ[i], BunkerXZ); if (d < bd) { bd = d; best = i; } } return best; } }
        public static GameObject CaveIce; public static Transform Cave; public static readonly List<GameObject> WallIce = new List<GameObject>();
        static readonly List<(Light l, float on)> powerLights = new List<(Light, float)>();
        static readonly List<(Material m, Color c)> powerGlows = new List<(Material, Color)>();
        static Light emergency;

        static Material holoCyan, holoAmber;

        public static Vector3 G(Vector2 xz, float up = 0) => MarsTerrain.Ground(xz.x, xz.y, up);
        public static Vector3 G(float x, float z, float up = 0) => MarsTerrain.Ground(x, z, up);

        public static void Build()
        {
            Root = new GameObject("World");
            holoCyan = R.Holo(new Color(0.3f, 0.9f, 1f), 1.4f, 0.12f);
            holoAmber = R.Holo(new Color(1f, 0.6f, 0.2f), 1.4f, 0.12f);
            var terrain = MarsTerrain.Build(R.Template("Terrain"));
            terrain.transform.SetParent(Root.transform, true);
            BuildWreck();
            BuildBunker();
            BuildPad();
            if (!Game.ExploreBase) BuildParts(); else Pad.gameObject.SetActive(false);
            BuildRoverAndIce();
            BuildMarsBase();
            PlaceLabels();
            Rocks();
            BuildRover();
            BuildInterior();
            Greenhouse.Build();
            if (Game.ExploreBase) BuildRooms(); // the story mode has everything inside the shelter
            else BuildJobs();
            SkyBodies();
            // (no distant "dust banks": at night they glowed like orange smoke on the horizon)
        }

        static bool Avoid(Vector2 xz, float pad)
        {
            if (Vector2.Distance(xz, WakeXZ) < 8 + pad) return true;
            if (Vector2.Distance(xz, CrashXZ) < 26 + pad) return true;
            if (Vector2.Distance(xz, BunkerXZ) < 20 + pad) return true;
            if (Vector2.Distance(xz, PadXZ) < 16 + pad) return true;
            for (int qi = 0; qi < IceXZ.Length; qi++) if (Vector2.Distance(xz, IceXZ[qi]) < (qi == CaveIndex ? 9 : 5) + pad) return true; // the ice mine entrance
            if (Vector2.Distance(xz, BaseXZ) < BaseSize * 1.15f + pad) return true; // keep big boulders away from the base view
            if (Vector2.Distance(xz, MarsTerrain.CanyonC) < MarsTerrain.CanyonOut + MarsTerrain.RampLen + 6 + pad) return true; // the canyon and its ramps
            if (Vector2.Distance(xz, MarsTerrain.HappyC) < MarsTerrain.HappyR * 1.3f + pad) return true;                       // the Happy Face crater
            if (Parts != null) foreach (var p in Parts) foreach (var q in p.Path) if (Vector2.Distance(xz, q) < 5 + pad) return true;
            foreach (var q in ChainSpots) if (Vector2.Distance(xz, q) < 9f + pad) return true; // a clear circle around every find: never inside or behind a rock
            foreach (var q in RollSpots) if (Vector2.Distance(xz, q) < 9f + pad) return true;
            return false;
        }

        // ------------------------------------------------------------------
        /// <summary>Small rocks the rover climbs over: (x, z, radius, height above the ground).</summary>
        public static readonly List<Vector4> Bumps = new List<Vector4>();
        static void Rocks()
        {
            Bumps.Clear();
            var parent = new GameObject("Rocks").transform; parent.SetParent(Root.transform);
            var meshes = new Mesh[8]; for (int i = 0; i < meshes.Length; i++) meshes[i] = ProcMesh.Rock(100 + i * 7, 2);
            var mat = R.Rock; mat.enableInstancing = true;
            var dark = R.LitTex("rock_boulder_dry_diff", "rock_boulder_dry_nor", new Color(0.45f, 0.30f, 0.24f), 1f, 0.1f, 0); dark.enableInstancing = true;
            var rng = new System.Random(9);
            float Rnd() => (float)rng.NextDouble();
            int placed = 0;
            for (int i = 0; i < 3000 && placed < 950; i++)
            {
                float x = Rnd() * 640 - 320, z = Rnd() * 640 - 320;
                var xz = new Vector2(x, z);
                float big = Mathf.Pow(Rnd(), 7f);
                float s = Mathf.Lerp(0.18f, 1.2f, Mathf.Pow(Rnd(), 2.5f)) + big * 5f;
                if (Avoid(xz, 1 + s * 0.9f)) continue;
                // no huge boulders anywhere: made in code they look like flat blocks up close and they block the way
                // (the real photo-scanned rocks below and the small rocks stay)
                if (s > 1.1f) continue; // only knee-to-waist rocks: the big ones were ugly up close and stood in the way
                float density = Mathf.PerlinNoise(x * 0.02f + 3, z * 0.02f + 9);
                if (density < 0.42f && big < 0.2f) continue;
                var g = ProcMesh.MeshObj("Rock", meshes[rng.Next(meshes.Length)], Rnd() < 0.3f ? dark : mat, parent);
                var n = MarsTerrain.Normal(x, z);
                g.transform.position = G(x, z, -s * 0.18f);
                g.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, 0.6f)) * Quaternion.Euler(0, Rnd() * 360, 0);
                g.transform.localScale = new Vector3(s * (0.8f + Rnd() * 0.5f), s * (0.7f + Rnd() * 0.5f), s * (0.8f + Rnd() * 0.5f));
                // every rock taller than a step is solid: you walk around it (or step up on it), never through it
                if (s > 0.55f) { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }
                // small rocks (lower than the rover's wheel): the rover drives OVER them, tilting up and down. Big ones stop it.
                {
                    var rb = g.GetComponent<MeshRenderer>().bounds; float top = rb.max.y - MarsTerrain.H(x, z);
                    if (top > 0.08f && top <= 0.75f)
                    {
                        Bumps.Add(new Vector4(x, z, Mathf.Max(rb.extents.x, rb.extents.z), top));
                        if (s > 0.55f) g.AddComponent<Bumpable>();
                    }
                }
                if (s <= 1.4f) g.GetComponent<MeshRenderer>().shadowCastingMode = s > 0.6f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                placed++;
            }
            // no photo-scanned boulders any more (3-7 m grey blocks next to the cable rolls): the players asked to remove them completely
        }

        // ------------------------------------------------------------------
        static void BuildWreck()
        {
            Wreck = new GameObject("CrashSite").transform; Wreck.SetParent(Root.transform);
            Vector3 c = G(CrashXZ);
            // OUR lander, standing on its 4 legs where it touched down (soft landing); its door faces the base
            var toBase = new Vector3(BunkerXZ.x - CrashXZ.x, 0, BunkerXZ.y - CrashXZ.y).normalized;
            var lander = D_LanderRig.Build(Wreck, c, Quaternion.LookRotation(toBase), 1f);
            D_LanderRig.Map = lander;
            lander.Plant(); lander.Landed(); lander.AddColliders();
            LanderPower.Attach(lander); // the solar wings: power meter, fold in storms, dust to brush off
            if (Game.ExploreBase) return;
            // salvage: the two machines + water pouches
            MoxieCrate = Machine("MOXIE", "MOXIE Oxygen Maker", G(CrashXZ.x - 9, CrashXZ.y - 9), new Color(0.3f, 0.85f, 1f));
            WaterCrate = Machine("ICE", "Ice-to-Water Machine", G(CrashXZ.x + 12, CrashXZ.y - 8), new Color(0.45f, 0.65f, 1f));
            Pouches.Clear(); // (the floating emergency packs were removed)
        }

        static Interactable Machine(string id, string label, Vector3 pos, Color glow)
        {
            var g = new GameObject(label); g.transform.SetParent(Wreck); g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0, id == "MOXIE" ? 25 : -35, 0);
            // the SAME machine model you later see installed in the shelter, strapped on a cargo pallet from the crashed ship
            var pallet = R.Lit(new Color(0.32f, 0.33f, 0.35f), 0.35f, 0.3f);
            ProcMesh.Prim(PrimitiveType.Cube, "Pallet", g.transform, new Vector3(0, 0.08f, 0), new Vector3(1.7f, 0.16f, 1.3f), pallet);
            for (int i = -1; i <= 1; i++) ProcMesh.Prim(PrimitiveType.Cube, "Skid", g.transform, new Vector3(i * 0.7f, 0.03f, 0), new Vector3(0.14f, 0.06f, 1.3f), R.HullDark, null, false);
            GameObject machine = null;
            try
            {
                var src = ModelRoom.Place("09_Storm_Shelter_Interior", g.transform, Vector3.zero);
                var part = ModelRoom.Part(src, id == "MOXIE" ? "Oxygen production" : "Two water purifiers");
                float half = part.localPosition.y;
                part.SetParent(g.transform, false); part.localRotation = Quaternion.identity; part.localPosition = new Vector3(0, 0.16f + half, 0);
                machine = part.gameObject; Object.Destroy(src);
            }
            catch { }
            if (!machine) machine = ProcMesh.Prim(PrimitiveType.Cube, "Case", g.transform, new Vector3(0, 0.61f, 0), new Vector3(1.2f, 0.9f, 0.9f), R.Panel);
            foreach (var r in machine.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // two orange cargo straps over the machine
            var mb = Util.Bounds(machine); float top = mb.max.y - pos.y + 0.02f;
            foreach (int sd in new[] { -1, 1 })
            {
                ProcMesh.Prim(PrimitiveType.Cube, "StrapTop", g.transform, new Vector3(sd * 0.3f, top, 0), new Vector3(0.06f, 0.015f, 1.32f), R.Orange, null, false);
                foreach (int fz in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "StrapSide", g.transform, new Vector3(sd * 0.3f, (top + 0.16f) / 2, fz * 0.66f), new Vector3(0.06f, top - 0.16f, 0.015f), R.Orange, null, false);
            }
            // a cargo tag with its name
            var tag = World3DText(g.transform, new Vector3(0, top + 0.7f, 0), id == "MOXIE" ? "MOXIE  (oxygen maker)" : "WATER MACHINE", 2.2f, glow);
            tag.gameObject.AddComponent<Billboard>(); tag.outlineWidth = 0.2f; tag.outlineColor = new Color32(0, 0, 0, 200);
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 1.6f;
            l.type = LightType.Point; l.range = 5; l.intensity = 2; l.color = glow;
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.7f, 0); bc.size = new Vector3(1.8f, 1.5f, 1.4f);
            return Interactable.Add(g, "Pick up", label, null);
        }

        // ------------------------------------------------------------------
        public static Transform Vestibule;
        public static SlideDoor InnerHatch;
        static void BuildBunker()
        {
            Bunker = new GameObject("Bunker").transform; Bunker.SetParent(Root.transform);
            Vector3 c = G(BunkerXZ); Bunker.position = c;
            Vector3 toWake = new Vector3(WakeXZ.x - BunkerXZ.x, 0, WakeXZ.y - BunkerXZ.y).normalized;
            Bunker.rotation = Quaternion.LookRotation(toWake);
            var lockT = new GameObject("Airlock").transform;
            lockT.SetParent(Bunker, false);
            lockT.localPosition = new Vector3(0, 0, 7.2f);
            var sill = lockT.TransformPoint(Vector3.forward*3.45f);
            var lockPos=lockT.position; lockPos.y=MarsTerrain.H(sill.x,sill.z); lockT.position=lockPos;
            var entrance = ModelRoom.Place("04_Storm_Shelter_Entrance", lockT, new Vector3(0,-0.35f,-2.8f), -90);
            ModelRoom.Part(entrance, "Armoured hatch").gameObject.SetActive(false);
            var portal = ModelRoom.Part(entrance, "Concrete portal");
            // the hidden ramp leaves a pit in the dirt mound behind the airlock: fill it up to the mound's surface
            portal.gameObject.SetActive(false);
            ModelRoom.AddColliders(entrance);
            PitFill(lockT);
            void Panel(string name, Vector3 p, Vector3 size, Material mat) =>
                ProcMesh.Prim(PrimitiveType.Cube, name, lockT, p, size, mat);
            Panel("Airlock deck", new Vector3(0,-0.045f,1.4f), new Vector3(2.9f,0.12f,4.8f), R.Floor);
            Panel("Roof", new Vector3(0,2.68f,1.4f), new Vector3(3.1f,.22f,4.8f), R.Panel);
            foreach (int side in new[]{-1,1})
            {
                Panel("Pressure wall", new Vector3(side*1.45f,1.34f,1.4f), new Vector3(.16f,2.68f,4.8f), R.Panel);
                Panel("Guidance light", new Vector3(side*1.35f,.46f,1.4f), new Vector3(.045f,.07f,4.2f), R.CyanGlow);
                var pipe = ProcMesh.Prim(PrimitiveType.Cylinder, side<0?"Atmosphere sampling mast":"Equipment exhaust", lockT,
                    new Vector3(side*2,2.6f,-3.4f),new Vector3(.32f,2.6f,.32f),R.HullDark);
                ProcMesh.Prim(PrimitiveType.Cylinder,"Weather hood",lockT,new Vector3(side*2,5.22f,-3.4f),new Vector3(.55f,.08f,.55f),R.Hull);
                for(int k=0;k<3;k++) ProcMesh.Prim(PrimitiveType.Cylinder,"Louvre",lockT,new Vector3(side*2,4.86f+k*.1f,-3.4f),new Vector3(.43f,.023f,.43f),R.Panel);
            }
            bool vault = R.Model("P_PlantationExterior"); // (Dec 13) the shelter looks like the plantation: no separate soil hill
            bool v2 = C_Models.Has("MissionMars_Storm_Shelter_v2"); // (Dec 14) the team's full shelter: hill, door, airlock room, inner door
            if (!UseShelterModel && !vault && !v2)
            {   // the airlock is buried: a low hill of Mars soil covers its roof and walls, only the steel gate looks out (no bare box on top)
                { var eb = Util.Bounds(entrance); var lmin = lockT.InverseTransformPoint(eb.min); var lmax = lockT.InverseTransformPoint(eb.max); Debug.Log("[World] shelter gate in airlock space: " + lmin.ToString("F2") + " .. " + lmax.ToString("F2")); }
                SoilHill(lockT, entrance);
            }
            var lamp = new GameObject("Vestibule lamp").AddComponent<Light>(); lamp.transform.SetParent(lockT,false);
            lamp.transform.localPosition = new Vector3(0,2.3f,1.2f); lamp.range=5; lamp.intensity=2;
            Vestibule = lockT;
            InnerHatch = DoorPanel(lockT,new Vector3(0,1.27f,-.62f),new Vector3(2.7f,2.5f,.12f)).GetComponent<SlideDoor>();
            // (no corridor behind the inner door any more: after the airlock you go straight into the shelter)
            BunkerDoorPanel = DoorPanel(lockT,new Vector3(0,1.27f,3.45f),new Vector3(2.7f,2.5f,.12f));
            BunkerDoor = Interactable.Add(BunkerDoorPanel.gameObject,"Cycle","Shelter airlock",null); BunkerDoor.Range=4.5f;
            // in front of the door at ground level, OR standing on the roof's front EDGE right above the door (you hop down and go in).
            // Never from the back of the roof or the hill behind it.
            BunkerDoor.Allowed = () => { if (!Game.Player) return true; var lp = lockT.InverseTransformPoint(Game.Player.transform.position);
                bool ground = lp.y > -1.2f && lp.y < 1.4f && lp.z > -0.7f && Mathf.Abs(lp.x) < 3.6f;
                bool edge = lp.y >= 1.4f && lp.y < 4.5f && lp.z > 1.6f && Mathf.Abs(lp.x) < 2.4f;
                return ground || edge; };
            var outside = lockT.TransformPoint(Vector3.forward*5.5f);
            BunkerOutside = G(outside.x,outside.z,.06f); BunkerOutsideYaw=Bunker.eulerAngles.y;
            if (v2 && ShelterV2(lockT, entrance)) { } // the full shelter model (Dec 14)
            else if (vault && ShelterVault(lockT, entrance)) { } // like the plantation (Dec 13)
            else if (C_Models.Has("MissionMars_Storm_Shelter")) StormShelterModel(lockT, entrance); // the team's storm-shelter model (Dec 13)
            else if (UseShelterModel && C_Models.Has("shelter_entrance")) ShelterModel(lockT, entrance);

            // the 2-year countdown hologram above the bunker
            // a small countdown sign over the shelter door (the BIG one is on the rocket tower)
            TimerHolo = new GameObject("TimerHolo"); TimerHolo.transform.SetParent(lockT, false); TimerHolo.transform.localPosition = new Vector3(0, 3.55f, 3.62f);
            ProcMesh.Prim(PrimitiveType.Cube, "SignBack", TimerHolo.transform, new Vector3(0, 0, -0.05f), new Vector3(2.9f, 0.62f, 0.06f), R.Emissive(new Color(0.02f, 0.06f, 0.08f), new Color(0.01f, 0.05f, 0.07f)), null, false);
            TimerText = World3DText(TimerHolo.transform, new Vector3(0, 0, 0.0f), "", 2.2f, new Color(0.55f, 0.95f, 1f));
            TimerText.rectTransform.sizeDelta = new Vector2(2.8f, 0.6f); TimerText.rectTransform.localRotation = Quaternion.Euler(0, 180, 0); // readable from the front of the door
            TimerHolo.SetActive(false);
        }

        /// <summary>The soil hill over the buried shelter gate: flat on top (just above the gate building), sloping down at the sides
        /// and the back, and cut straight down at the gate's FRONT (the door stays free). A height field in the airlock's space.</summary>
        static void SoilHill(Transform lockT, GameObject gate)
        {
            var eb = Util.Bounds(gate); Vector3 lo = lockT.InverseTransformPoint(eb.min), hi = lockT.InverseTransformPoint(eb.max);
            float x0 = Mathf.Min(lo.x, hi.x) - 0.35f, x1 = Mathf.Max(lo.x, hi.x) + 0.35f, zBack = Mathf.Min(lo.z, hi.z) - 0.4f, top = Mathf.Max(lo.y, hi.y) + 0.45f;
            const float zFront = 3.55f, slope = 4.2f; // the gate's face; how far the hill runs out at the sides and back
            int nx = 44, nz = 70; float gx0 = x0 - slope - 0.5f, gx1 = x1 + slope + 0.5f, gz0 = zBack - slope - 0.5f, gz1 = zFront + slope + 0.5f;
            float H(float x, float z)
            {
                if (z > zFront && x > x0 + 0.3f && x < x1 - 0.3f) return -1f;         // in front of the gate: no soil (the door is free)
                float dx = Mathf.Max(0, Mathf.Max(x0 - x, x - x1)), dz = Mathf.Max(0, Mathf.Max(zBack - z, z - zFront));
                float d = Mathf.Sqrt(dx * dx + dz * dz), k = 1f - Mathf.SmoothStep(0, 1, d / slope);
                float bumps = 0.18f * (Mathf.PerlinNoise(x * 0.35f + 7, z * 0.35f + 3) - 0.5f);
                return k <= 0 ? -1f : top * k + bumps * k - 0.35f * (1 - k);
            }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(gx0, gx1, i / (float)nx), z = Mathf.Lerp(gz0, gz1, j / (float)nz);
                    v.Add(new Vector3(x, H(x, z), z)); uv.Add(new Vector2(x * 0.25f, z * 0.25f));
                }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
                {
                    int a0 = j * (nx + 1) + i, a1 = a0 + 1, b0 = a0 + nx + 1, b1 = b0 + 1;
                    if (v[a0].y < -0.5f && v[a1].y < -0.5f && v[b0].y < -0.5f && v[b1].y < -0.5f) continue; // nothing here
                    tri.Add(a0); tri.Add(b0); tri.Add(a1); tri.Add(a1); tri.Add(b0); tri.Add(b1);
                }
            var mesh = new Mesh { name = "Soil hill" }; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject("Soil hill"); g.transform.SetParent(lockT, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = R.Rock;
            Debug.Log($"[World] soil hill over the gate: x {x0:F1}..{x1:F1}, z {zBack:F1}..{zFront:F1}, top {top:F1}");
        }

        /// <summary>false (the user's choice, 2026-12-11): the shelter keeps the steel GATE of the base set (black frame, red stripe,
        /// light-blue door). true: the team's STORM SHELTER model with double doors is laid over it.</summary>
        /// <summary>(Dec 13 2026) the team's STORM SHELTER model (MissionMars_Storm_Shelter.glb): a steel airlock door with a round window
        /// and a hand wheel in a hill of red Mars soil, hazard stripes, a glowing STORM SHELTER sign, lamps and sandbags.
        /// It goes over the doorway; the game's own door (now invisible) still does the work, and the model's door swings open with it.</summary>
        /// <summary>(Dec 13 2026) the SHELTER looks like the PLANTATION: the same buried barrel vault under staggered regolith bags,
        /// with a steel airlock door at the front, now with a STORM SHELTER sign. The game's own door (invisible) does the work;
        /// the model's door swings open with it.</summary>
        static bool ShelterVault(Transform lockT, GameObject oldEntrance)
        {
            var prefab = R.Model("P_PlantationExterior"); if (!prefab) return false;
            var g = Object.Instantiate(prefab); g.name = "ShelterVaultModel";
            foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            Transform N(string n) { foreach (var c in g.GetComponentsInChildren<Transform>(true)) if (c.name.StartsWith(n)) return c; return null; }
            var door = N("Airlock door"); if (!door) { Object.Destroy(g); return false; }
            // the plantation's own extras do not belong here
            foreach (var c in g.GetComponentsInChildren<Transform>(true))
                if (c.name.StartsWith("Plantation power socket") || c.name.StartsWith("Socket footing") || c.name.StartsWith("Post") || c.name.StartsWith("Power junction")
                    || c.name.StartsWith("Rain lip") || c.name.StartsWith("Cable receptacle") || c.name.StartsWith("Socket contacts") || c.name == "SocketLamp"
                    || c.name.StartsWith("Rover tread") || c.name == "PLANTATION")
                    c.gameObject.SetActive(false);
            // turn it so the door looks OUT of the airlock, then put the door in the doorway
            var face = Util.Bounds(door.gameObject).center - Util.Bounds(g).center; face.y = 0; if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
            var want = lockT.forward; want.y = 0;
            g.transform.rotation = Quaternion.Euler(0, Vector3.SignedAngle(face, want, Vector3.up), 0) * g.transform.rotation;
            var db = Util.Bounds(door.gameObject); if (db.size.y < 2.4f) g.transform.localScale *= 2.45f / Mathf.Max(0.3f, db.size.y); // an astronaut fits through
            db = Util.Bounds(door.gameObject);
            var at = lockT.TransformPoint(new Vector3(0, 0.02f, 3.45f));
            g.transform.position += at - new Vector3(db.center.x, db.min.y, db.center.z);
            {   // only the TOP of the vault shows: squash it down to 78 %, the doorway stays on the ground
                // (not lower: its door opening must stay taller than an astronaut, or the bags over it hang into the doorway)
                var refL = g.transform.InverseTransformPoint(at);
                var sc = g.transform.localScale; sc.y *= 0.78f; g.transform.localScale = sc;
                var moved = g.transform.TransformPoint(refL); g.transform.position += new Vector3(0, at.y - moved.y, 0);
            }
            g.transform.SetParent(lockT, true);
            if (C_Models.Has("MissionMars_Storm_Shelter"))
            {   // the team's STORM SHELTER door goes in: hide the plantation's door, its dark front wall, frame, sign and lamps
                float front = float.MinValue; // where the front of the vault is (the plantation's door collar), in airlock space
                var col = N("Pressed metal entrance collar"); float lip = col ? Util.Bounds(col.gameObject).max.y - at.y : 2.5f; // the top of the door opening
                foreach (var n in new[] { "Pressed metal entrance collar", "Airlock bulkhead" })
                {
                    var t = N(n); if (!t) continue; var b = Util.Bounds(t.gameObject);
                    foreach (var x in new[] { b.min.x, b.max.x }) foreach (var z in new[] { b.min.z, b.max.z }) front = Mathf.Max(front, lockT.InverseTransformPoint(new Vector3(x, b.center.y, z)).z);
                }
                foreach (var c in g.GetComponentsInChildren<Transform>(true))
                    foreach (var n in new[] { "Airlock door", "Door gasket", "Inspection port", "Lift handle", "Plantation sign", "Pressed metal entrance collar", "Airlock bulkhead", "Lamp guard", "Work lamp", "Airlock light" })
                        if (c.name.StartsWith(n)) { c.gameObject.SetActive(false); break; }
                if (oldEntrance) oldEntrance.SetActive(false);
                foreach (Transform c in lockT)
                    if (c.name is "Atmosphere sampling mast" or "Equipment exhaust" or "Weather hood" or "Louvre" or "Pit fill") c.gameObject.SetActive(false);
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.gameObject.activeInHierarchy) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                foreach (var rr in g.GetComponentsInChildren<Renderer>(true)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (StormShelterModel(lockT, null, true, front > float.MinValue ? front + 0.03f : float.NaN, Mathf.Clamp(lip - 0.12f, 2.0f, 2.5f))) { Debug.Log("SHELTER vault + storm-shelter door, front at " + front.ToString("F2")); return true; }
            }
            // the STORM SHELTER sign on the plantation's sign plate
            var plate = N("Plantation sign");
            if (plate)
            {
                var pb = Util.Bounds(plate.gameObject);
                var sign = World3DText(lockT, Vector3.zero, "STORM SHELTER", 2.2f, new Color(1f, 0.82f, 0.35f));
                sign.transform.position = pb.center + lockT.forward * (pb.extents.z + 0.04f); sign.transform.rotation = Quaternion.LookRotation(-lockT.forward);
                sign.rectTransform.sizeDelta = new Vector2(Mathf.Max(pb.size.x, pb.size.z) * 0.95f, pb.size.y * 0.9f); sign.enableAutoSizing = true; sign.fontSizeMin = 0.5f; sign.fontSizeMax = 2.2f;
            }
            // the door swings on its side edge; its window and handle go with it
            var leaf = new System.Collections.Generic.List<Transform> { door };
            foreach (var n in new[] { "Door gasket", "Inspection port rim", "Inspection port", "Lift handle" }) { var t = N(n); if (t && !t.IsChildOf(door)) leaf.Add(t); }
            var hinge = new GameObject("DoorHinge").transform; hinge.SetParent(lockT, true);
            var hp = db.center - lockT.right * db.extents.x; hp.y = db.min.y; hinge.position = hp; hinge.rotation = lockT.rotation;
            foreach (var t in leaf) t.SetParent(hinge, true);
            // what it replaces
            if (oldEntrance) oldEntrance.SetActive(false);
            foreach (Transform c in lockT)
                if (c.name is "Atmosphere sampling mast" or "Equipment exhaust" or "Weather hood" or "Louvre" or "Pit fill") c.gameObject.SetActive(false);
            foreach (var rr in BunkerDoorPanel.GetComponentsInChildren<Renderer>()) rr.enabled = false; // its box still blocks the doorway until it opens
            // solid soil and bags (not the door)
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (!mf.transform.IsChildOf(hinge)) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            foreach (var rr in g.GetComponentsInChildren<Renderer>(true)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var rr in hinge.GetComponentsInChildren<Renderer>(true)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var lamp = N("Airlock light");
            if (lamp)
            {
                var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(lamp, false);
                l.type = LightType.Point; l.range = 7f; l.intensity = 2.2f; l.color = new Color(1f, .85f, .65f); l.shadows = LightShadows.None;
            }
            var sw = hinge.gameObject.AddComponent<SwingDoor>(); sw.Driver = BunkerDoorPanel.GetComponent<SlideDoor>(); sw.Init();
            Debug.Log($"SHELTER vault (like the plantation) door {db.size:F2} at {db.center:F1}");
            return true;
        }

        /// <summary>true when the full shelter model is used: you walk through its airlock room (outer door, room, inner door).</summary>
        public static bool ShelterWalkIn;

        /// <summary>(Dec 14 2026) the team's FULL storm shelter (MissionMars_Storm_Shelter_v2.glb): a low red-soil hill, the steel door in a
        /// striped concrete frame, the STORM SHELTER sign, lamps, sandbags, and behind the door a real airlock room with a round inner door.
        /// Its origin is the middle of the outer door's sill, +Z out of the door. The game's two (invisible) doors do the work; the model's
        /// two doors swing open with them.</summary>
        static bool ShelterV2(Transform lockT, GameObject oldEntrance)
        {
            var prefab = C_Models.Prefab("MissionMars_Storm_Shelter_v2"); if (!prefab) return false;
            var g = Object.Instantiate(prefab); g.name = "ShelterV2Model";
            foreach (var l in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            Transform N(string n) { foreach (var c in g.GetComponentsInChildren<Transform>(true)) if (c.name == n || c.name.StartsWith(n + " ")) return c; return null; }
            var outerHinge = N("DoorHinge"); var innerHinge = N("InnerDoorHinge"); var mound = N("Rust-red soil mound");
            if (!outerHinge || !mound) { Object.Destroy(g); return false; }
            { var bench = N("Side equipment bench"); if (bench) Object.DestroyImmediate(bench.gameObject); } // (Dec 15) no blue chair in the airlock room
            // the door's sill sits where the game's door is (its front 9 cm in front of the game door's middle)
            const float sillZ = 3.54f;
            g.transform.SetParent(lockT, false); g.transform.localPosition = new Vector3(0, 0, sillZ); g.transform.localRotation = Quaternion.identity;
            // the hill must be BEHIND the door (into the airlock): if the importer turned it round, turn it back
            if (lockT.InverseTransformPoint(Util.Bounds(mound.gameObject).center).z > sillZ) g.transform.localRotation = Quaternion.Euler(0, 180, 0);
            // what it replaces: the old gate, the airlock room made in code, the masts
            if (oldEntrance) oldEntrance.SetActive(false);
            foreach (Transform c in lockT)
                if (c.name is "Atmosphere sampling mast" or "Equipment exhaust" or "Weather hood" or "Louvre" or "Pit fill" or "Airlock deck" or "Roof" or "Pressure wall" or "Guidance light" or "Vestibule lamp")
                    c.gameObject.SetActive(false);
            // the game's doors: invisible boxes that block the doorways until they open
            foreach (var rr in BunkerDoorPanel.GetComponentsInChildren<Renderer>()) rr.enabled = false;
            if (InnerHatch)
            {
                foreach (var rr in InnerHatch.GetComponentsInChildren<Renderer>()) rr.enabled = false;
                if (innerHinge)
                {   // move it into the model's inner doorway
                    var p = InnerHatch.Closed; p.z = lockT.InverseTransformPoint(innerHinge.position).z - 0.08f;
                    InnerHatch.Closed = p; InnerHatch.transform.localPosition = p;
                }
            }
            // solid hill, frame, bags and room walls (not the two doors)
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.transform.IsChildOf(outerHinge) || (innerHinge && mf.transform.IsChildOf(innerHinge))) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            foreach (var rr in g.GetComponentsInChildren<Renderer>(true)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // real lights: the warm lamps beside the door and the two ceiling lights in the airlock room
            foreach (var c in g.GetComponentsInChildren<Transform>(true))
            {
                bool warm = c.name.StartsWith("LampPoint"), room = c.name.StartsWith("RoomLightPoint");
                if (!warm && !room) continue;
                var l = new GameObject(warm ? "LampLight" : "RoomLight").AddComponent<Light>(); l.transform.SetParent(c, false);
                if (warm) l.transform.position = c.position + lockT.forward * 0.35f;
                l.type = LightType.Point; l.shadows = LightShadows.None;
                if (warm) { l.range = 5f; l.intensity = 1.8f; l.color = new Color(1f, 0.7f, 0.35f); }
                else { l.range = 4.5f; l.intensity = 2.2f; l.color = new Color(0.85f, 0.95f, 1f); }
            }
            if (innerHinge)
            {   // the room's back wall is open above and beside the round door (you saw the sky through it): close it
                float iz = lockT.InverseTransformPoint(innerHinge.position).z - 0.04f;
                foreach (var (p, s) in new[] { (new Vector3(-1.05f, 1.4f, iz), new Vector3(0.9f, 2.8f, 0.05f)), (new Vector3(1.05f, 1.4f, iz), new Vector3(0.9f, 2.8f, 0.05f)), (new Vector3(0, 2.48f, iz), new Vector3(1.3f, 0.64f, 0.05f)) })
                    ProcMesh.Prim(PrimitiveType.Cube, "Back wall cover", lockT, p, s, R.Panel);
            }
            // the doors swing INTO the airlock (away from you)
            var hd = outerHinge.gameObject.AddComponent<HingeDoor>(); hd.Driver = BunkerDoorPanel.GetComponent<SlideDoor>(); hd.Init(-lockT.forward);
            if (innerHinge && InnerHatch) { var hi = innerHinge.gameObject.AddComponent<HingeDoor>(); hi.Driver = InnerHatch; hi.Init(-lockT.forward); }
            ShelterWalkIn = true;
            var mb = Util.Bounds(mound.gameObject);
            Debug.Log($"SHELTER v2: hill {mb.size:F2}, door hinge at {lockT.InverseTransformPoint(outerHinge.position):F2}, inner at {(innerHinge ? lockT.InverseTransformPoint(innerHinge.position).ToString("F2") : "-")}, turned {g.transform.localEulerAngles.y:F0}");
            return true;
        }

        static bool StormShelterModel(Transform lockT, GameObject oldEntrance, bool doorOnly = false, float frontZ = float.NaN, float doorH = float.NaN)
        {
            var prefab = C_Models.Prefab("MissionMars_Storm_Shelter"); if (!prefab) return false;
            var g = Object.Instantiate(prefab); g.name = "StormShelterModel";
            if (doorOnly)   // only the door, its hazard-stripe frame, the sign and the lamps: the hill, rocks, sandbags, vents and antenna go
                foreach (var c in g.GetComponentsInChildren<Transform>(true))
                    if (c.name.StartsWith("Rust-red soil mound") || c.name.StartsWith("Underside of soil mound") || c.name.StartsWith("Embedded volcanic rock")
                        || c.name.StartsWith("Sandbag") || c.name.StartsWith("Stitched sandbag") || c.name.StartsWith("Vent") || c.name.StartsWith("Capped mushroom vent")
                        || c.name.StartsWith("Antenna") || c.name.StartsWith("Short radio antenna"))
                        c.gameObject.SetActive(false);
            // the door: all its parts move together (the hinges and the frame stay)
            string[] doorParts = { "Airlock door", "Door armour face", "Inset service panel", "Door vent slot", "Door perimeter hex bolt", "Black porthole gasket",
                "Porthole interior", "Porthole glass", "Brushed porthole surround", "Wheel spindle", "Orange handwheel", "Handwheel spoke", "Status lights bar", "Status lamp" };
            var leaf = new System.Collections.Generic.List<Transform>();
            foreach (var c in g.GetComponentsInChildren<Transform>(true)) foreach (var p in doorParts) if (c.name.StartsWith(p)) { leaf.Add(c); break; }
            var door = leaf.Find(t => t.name.StartsWith("Airlock door"));
            if (!door) { Object.Destroy(g); return false; }
            Bounds DoorB() { var b = Util.Bounds(door.gameObject); return b; }
            // turn it so the door looks OUT of the airlock (where you stand outside): the striped frame stands in front of the door
            Transform jamb = null; foreach (var c in g.GetComponentsInChildren<Transform>(true)) if (c.name.StartsWith("Hazard jamb backing")) { jamb = c; break; }
            var face = jamb ? Util.Bounds(jamb.gameObject).center - DoorB().center : DoorB().center - Util.Bounds(g).center; face.y = 0;
            if (jamb) { var jl = g.transform.InverseTransformDirection(face); jl.x = 0; face = g.transform.TransformDirection(jl); } // (only front/back, not the side of that one jamb)
            if (face.sqrMagnitude < 0.0001f) face = Vector3.forward;
            var want = lockT.forward; want.y = 0;
            g.transform.rotation = Quaternion.Euler(0, Vector3.SignedAngle(face, want, Vector3.up), 0) * g.transform.rotation;
            var db = DoorB();
            if (!float.IsNaN(doorH)) g.transform.localScale *= doorH / Mathf.Max(0.3f, db.size.y); // fits the opening it goes into
            else if (db.size.y < 2.5f) g.transform.localScale *= 2.55f / Mathf.Max(0.3f, db.size.y); // an astronaut fits through
            db = DoorB();
            var at = lockT.TransformPoint(new Vector3(0, 0.02f, 3.45f)); // the doorway: where the game's door is, on the ground
            g.transform.position += at - new Vector3(db.center.x, db.min.y, db.center.z);
            if (!float.IsNaN(frontZ))
            {   // in the sandbag vault: the front of the striped frame comes forward to the front of the bags (else it hides inside them)
                float fz = float.MinValue;
                foreach (var c in g.GetComponentsInChildren<Renderer>(true))
                    if (c.name.StartsWith("Hazard jamb") || c.name.StartsWith("Jamb chevrons") || c.name.StartsWith("Hazard lintel") || c.name.StartsWith("Lintel chevrons"))
                    { var b = c.bounds; foreach (var x in new[] { b.min.x, b.max.x }) foreach (var z in new[] { b.min.z, b.max.z }) fz = Mathf.Max(fz, lockT.InverseTransformPoint(new Vector3(x, b.center.y, z)).z); }
                if (fz > float.MinValue) g.transform.position += lockT.forward * (frontZ - fz);
            }
            g.transform.SetParent(lockT, true);
            // the door's hinge line: its left edge (seen from outside), where the model has its hinges
            db = DoorB();
            var hingeSide = -lockT.right; // left, seen from outside (the player looks along -forward)
            var hinge = new GameObject("DoorHinge").transform; hinge.SetParent(lockT, true);
            var hp = db.center + hingeSide * db.extents.x; hp.y = db.min.y; hinge.position = hp; hinge.rotation = lockT.rotation;
            foreach (var t in leaf) t.SetParent(hinge, true);
            // what the model replaces
            if (oldEntrance) oldEntrance.SetActive(false);
            foreach (Transform c in lockT)
                if (c.name is "Atmosphere sampling mast" or "Equipment exhaust" or "Weather hood" or "Louvre") c.gameObject.SetActive(false);
            foreach (var rr in BunkerDoorPanel.GetComponentsInChildren<Renderer>()) rr.enabled = false; // its box still blocks the doorway until it opens
            // solid soil, frame and sandbags (not the door: the game's door box does that)
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            foreach (var mf in hinge.GetComponentsInChildren<MeshCollider>()) Object.Destroy(mf);
            foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var rr in hinge.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // the warm lamps beside the door really glow
            foreach (var c in g.GetComponentsInChildren<Transform>(true))
                if (c.name.StartsWith("Warm airlock lamp"))
                {
                    var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(c, false); l.transform.position = c.position + lockT.forward * 0.4f;
                    l.type = LightType.Point; l.range = 4.5f; l.intensity = 1.6f; l.color = new Color(1f, 0.7f, 0.35f); l.shadows = LightShadows.None;
                }
            var sw = hinge.gameObject.AddComponent<SwingDoor>(); sw.Driver = BunkerDoorPanel.GetComponent<SlideDoor>(); sw.Init();
            Debug.Log($"SHELTER storm-shelter model door {db.size:F2} at {db.center:F1}");
            return true;
        }

        public static bool UseShelterModel = false;

        /// <summary>The team's SHELTER ENTRANCE model: a big double door in a hill of Mars soil, with a keypad. It replaces the old
        /// entrance and the airlock walls made in code. The game's own door (now invisible) still does the work; the model's two doors follow it.</summary>
        static void ShelterModel(Transform lockT, GameObject oldEntrance)
        {
            var g = Object.Instantiate(C_Models.Prefab("shelter_entrance")); g.name = "ShelterEntranceModel";
            Transform N(string n) { foreach (var c in g.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
            var dl = N("door_left"); var dr = N("door_right");
            if (!dl || !dr) { Object.Destroy(g); return; }
            Bounds Doors() { var b = Util.Bounds(dl.gameObject); b.Encapsulate(Util.Bounds(dr.gameObject)); return b; }
            // turn it so the doors look out of the airlock (where you stand outside)
            var face = Doors().center - Util.Bounds(g).center; face.y = 0; if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
            var want = lockT.forward; want.y = 0;
            g.transform.rotation = Quaternion.Euler(0, Vector3.SignedAngle(face, want, Vector3.up), 0) * g.transform.rotation;
            var db = Doors(); if (db.size.y < 2.5f) g.transform.localScale *= 2.6f / Mathf.Max(0.3f, db.size.y); // an astronaut fits through
            db = Doors();
            var at = lockT.TransformPoint(new Vector3(0, 0.02f, 3.45f)); // the doorway: where the game's door is, on the ground
            g.transform.position += at - new Vector3(db.center.x, db.min.y, db.center.z);
            g.transform.SetParent(lockT, true);
            // what the model replaces
            if (oldEntrance) oldEntrance.SetActive(false);
            foreach (Transform c in lockT)
            {
                if (c.name is "Atmosphere sampling mast" or "Equipment exhaust" or "Weather hood" or "Louvre" or "Pit fill")
                    c.gameObject.SetActive(false);
                else if (c.name is "Airlock deck" or "Roof" or "Pressure wall" or "Guidance light")
                {   // the airlock ROOM stays (floor, walls, roof): without it you stand inside the hill and see the ground from below.
                    // It ends just behind the model's doors, so nothing sticks out in front.
                    var p = c.localPosition; var sc = c.localScale; float back = p.z - sc.z * 0.5f, front = 3.3f;
                    p.z = (back + front) * 0.5f; sc.z = front - back; if (c.name == "Roof") p.y = 2.72f;
                    c.localPosition = p; c.localScale = sc;
                }
            }
            foreach (var rr in BunkerDoorPanel.GetComponentsInChildren<Renderer>()) rr.enabled = false; // its box still blocks the doorway until it slides open
            // (the inner hatch at the back of the airlock stays: it is the door into the shelter)
            // solid soil and walls (not the doors: the game's door box does that)
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                if (f.transform.IsChildOf(dl) || f.transform.IsChildOf(dr)) continue;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var tw = g.AddComponent<TwinDoors>(); tw.Driver = BunkerDoorPanel.GetComponent<SlideDoor>(); tw.L = dl; tw.R = dr; tw.Init();
            Debug.Log($"SHELTER model doors {db.size:F2} at {db.center:F1}");
        }

        /// <summary>What you see when the second (inner) airlock door opens: a lit corridor going down into the shelter,
        /// not the dirt of the hill. It sits inside the soil mound, behind the inner hatch (airlock coordinates).</summary>
        static void InnerCorridor(Transform lockT)
        {
            var c = new GameObject("InnerCorridor").transform; c.SetParent(lockT, false);
            const float z0 = -0.7f, z1 = -3.5f, hw = 1.3f, h = 2.42f; float len = z0 - z1, zc = (z0 + z1) / 2;
            void Box(string n, Vector3 p, Vector3 s, Material m) => ProcMesh.Prim(PrimitiveType.Cube, n, c, p, s, m, null, false);
            Box("Floor", new Vector3(0, 0.0f, zc), new Vector3(hw * 2, 0.04f, len), R.Floor);
            Box("Ceiling", new Vector3(0, h + 0.03f, zc), new Vector3(hw * 2 + 0.1f, 0.06f, len), R.Panel);
            foreach (int sd in new[] { -1, 1 })
            {
                Box("Wall", new Vector3(sd * hw, h / 2, zc), new Vector3(0.06f, h, len), R.Panel);
                Box("GuideLight", new Vector3(sd * (hw - 0.05f), 0.4f, zc), new Vector3(0.03f, 0.06f, len - 0.3f), R.CyanGlow);
                for (float z = z0 - 0.5f; z > z1; z -= 1.1f) Box("Rib", new Vector3(sd * (hw - 0.04f), h / 2, z), new Vector3(0.08f, h, 0.12f), R.HullDark);
            }
            Box("CeilingLight", new Vector3(0, h - 0.01f, zc), new Vector3(0.22f, 0.03f, len - 0.4f), R.Emissive(Color.white, new Color(2.2f, 2.2f, 2.1f)));
            // the end: the shelter room glows warm through an open doorway, with its sign
            Box("EndWall", new Vector3(0, h / 2, z1), new Vector3(hw * 2, h, 0.08f), R.Panel);
            Box("RoomGlow", new Vector3(0, 1.1f, z1 + 0.05f), new Vector3(1.3f, 2.1f, 0.02f), R.Emissive(new Color(0.9f, 0.8f, 0.6f), new Color(1.6f, 1.35f, 0.95f)));
            foreach (int sd in new[] { -1, 1 }) Box("DoorFrame", new Vector3(sd * 0.72f, 1.1f, z1 + 0.07f), new Vector3(0.14f, 2.2f, 0.1f), R.HullDark);
            Box("DoorTop", new Vector3(0, 2.25f, z1 + 0.07f), new Vector3(1.6f, 0.14f, 0.1f), R.HullDark);
            var sign = World3DText(c, new Vector3(0, 2.0f, z1 + 0.12f), "SHELTER", 1.6f, new Color(0.5f, 1f, 0.6f)); sign.rectTransform.sizeDelta = new Vector2(3, 0.5f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var l = new GameObject("CorridorLight").AddComponent<Light>(); l.transform.SetParent(c, false); l.transform.localPosition = new Vector3(0, 2.1f, zc);
            l.type = LightType.Point; l.range = 6; l.intensity = 1.6f; l.color = new Color(1f, 0.95f, 0.88f); l.shadows = LightShadows.None;
        }

        /// <summary>A sloped block of Mars rock that fills the old ramp pit of the shelter mound. The pit sits right behind
        /// the airlock (airlock coordinates, measured from a top-down picture): 3.3 m wide, from the airlock's back (z -1)
        /// about 1.6 m into the hill; the mound around it is about 3 m high inside and 2.3 m next to the airlock.</summary>
        static void PitFill(Transform lockT)
        {
            const float w = 1.8f, yb = -0.4f, zIn = -2.9f, zOut = -0.75f, hIn = 3.05f, hOut = 2.45f;
            var c = new[] {
                new Vector3(-w, yb, zIn), new Vector3(w, yb, zIn), new Vector3(w, yb, zOut), new Vector3(-w, yb, zOut), // bottom
                new Vector3(-w, hIn, zIn), new Vector3(w, hIn, zIn), new Vector3(w, hOut, zOut), new Vector3(-w, hOut, zOut) }; // top
            int[][] quads = { new[] { 4, 5, 6, 7 }, new[] { 0, 3, 2, 1 }, new[] { 0, 1, 5, 4 }, new[] { 3, 7, 6, 2 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 } };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            foreach (var q in quads)
                for (int side = 0; side < 2; side++) // both sides, so it looks right whichever way the model is mirrored
                {
                    int b = v.Count;
                    foreach (int i in q) { var p = c[i]; v.Add(p); uv.Add(new Vector2(p.x + p.z, p.y + p.z * 0.5f) / 3f); }
                    if (side == 0) tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                    else tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            var mesh = new Mesh { name = "Pit fill" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject("Pit fill"); g.transform.SetParent(lockT, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = R.Rock;
            g.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        public static TextMeshPro World3DText(Transform parent, Vector3 lpos, string s, float size, Color c)
        {
            var g = new GameObject("Text3D"); g.transform.SetParent(parent, false); g.transform.localPosition = lpos;
            var t = g.AddComponent<TextMeshPro>(); t.font = R.Title; t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center;
            t.text = s; t.rectTransform.sizeDelta = new Vector2(20, 6); t.enableWordWrapping = false;
            t.fontSharedMaterial.EnableKeyword("GLOW_ON");
            g.AddComponent<LocText>();
            return t;
        }

        static void Dome(Transform parent, Vector3 lp, float r, Material glass, Material frame)
        {
            var d = ProcMesh.MeshObj("Dome", ProcMesh.Dome(28, 10, 0), glass, parent);
            d.transform.localPosition = lp; d.transform.localScale = new Vector3(r, r * 0.78f, r);
            var mc = d.AddComponent<MeshCollider>(); mc.sharedMesh = d.GetComponent<MeshFilter>().sharedMesh;
            // geodesic ribs
            for (int i = 0; i < 8; i++)
            {
                var rib = ProcMesh.MeshObj("Rib", ProcMesh.Dome(28, 10, 0), frame, d.transform);
                rib.transform.localScale = new Vector3(0.05f, 1.012f, 1.012f); rib.transform.localEulerAngles = new Vector3(0, i * 22.5f, 0);
            }
            for (int k = 1; k <= 3; k++)
            {
                float h = k / 4f, rr = Mathf.Sqrt(1 - h * h);
                var band = ProcMesh.Prim(PrimitiveType.Cylinder, "Band", d.transform, new Vector3(0, h, 0), new Vector3(rr * 2.02f, 0.012f, rr * 2.02f), frame, null, false);
            }
            ProcMesh.Prim(PrimitiveType.Cylinder, "Footing", parent, lp + Vector3.up * 0.15f, new Vector3(r * 2.04f, 0.3f, r * 2.04f), R.HullDark, null, false);
        }

        static void Tube(Transform parent, Vector3 a, Vector3 b, Material m)
        {
            var mid = (a + b) / 2 + Vector3.up * 1.1f; var dir = b - a;
            var t = ProcMesh.Prim(PrimitiveType.Cylinder, "Tube", parent, mid, new Vector3(1.8f, dir.magnitude / 2 + 1f, 1.8f), m, null, false);
            t.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90, 0, 0);
        }

        // ------------------------------------------------------------------
        static void BuildPad()
        {
            Pad = new GameObject("LaunchPad").transform; Pad.SetParent(Root.transform);
            Vector3 c = G(PadXZ); Pad.position = c;
            ProcMesh.Prim(PrimitiveType.Cylinder, "Pad", Pad, new Vector3(0, 0.25f, 0), new Vector3(15, 0.5f, 15), R.LitTex("metal_plate_diff", "metal_plate_nor", new Color(0.35f, 0.33f, 0.32f), 6, 0.3f, 0.3f));
            ProcMesh.Prim(PrimitiveType.Cylinder, "PadRing", Pad, new Vector3(0, 0.52f, 0), new Vector3(7f, 0.02f, 7f), R.Emissive(Color.black, new Color(2f, 0.7f, 0.2f)), null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Flame", Pad, new Vector3(0, 0.53f, 0), new Vector3(6.5f, 0.02f, 6.5f), R.Lit(new Color(0.08f, 0.07f, 0.07f), 0.2f), null, false);
            var tower = new GameObject("Tower").transform; tower.SetParent(Pad, false); tower.localPosition = new Vector3(5.6f, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2) * 1.6f - 0.8f, z = (i / 2) * 1.6f - 0.8f;
                ProcMesh.Prim(PrimitiveType.Cube, "Leg", tower, new Vector3(x, 8, z), new Vector3(0.18f, 16, 0.18f), R.Orange);
            }
            for (int k = 0; k < 8; k++)
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Brace", tower, new Vector3(0, 1 + k * 2, -0.8f), new Vector3(1.8f, 0.1f, 0.1f), R.HullDark, new Vector3(0, 0, k % 2 == 0 ? 35 : -35), false);
                ProcMesh.Prim(PrimitiveType.Cube, "Brace", tower, new Vector3(0, 1 + k * 2, 0.8f), new Vector3(1.8f, 0.1f, 0.1f), R.HullDark, new Vector3(0, 0, k % 2 == 0 ? -35 : 35), false);
            }
            {   // the BIG LAUNCH WINDOW countdown screen, high on the tower, turned towards the shelter so you see it from the base
                var scr = new GameObject("CountdownScreen").transform; scr.SetParent(Pad, false);
                var toBase = new Vector3(BunkerXZ.x - c.x, 0, BunkerXZ.y - c.z).normalized;
                var sideB = Vector3.Cross(Vector3.up, toBase);
                var foot = c + toBase * 7f + sideB * 17f; foot = G(foot.x, foot.z); // well to the side: it never hides the rocket
                scr.position = foot + Vector3.up * 6.5f; scr.rotation = Quaternion.LookRotation(-toBase);
                foreach (int s in new[] { -1, 1 })
                {   // two legs down to the ground
                    var lp = scr.TransformPoint(new Vector3(s * 3.2f, 0, 0.3f)); float gy = MarsTerrain.H(lp.x, lp.z);
                    var leg = ProcMesh.Prim(PrimitiveType.Cube, "Leg", Pad, Vector3.zero, new Vector3(0.3f, lp.y - gy, 0.3f), R.Orange);
                    leg.transform.position = new Vector3(lp.x, (lp.y + gy) / 2, lp.z); leg.transform.rotation = scr.rotation;
                }
                var frameM = R.Lit(new Color(0.2f, 0.21f, 0.23f), 0.4f, 0.6f);
                // (Dec 13, the team's picture) a TALLER screen: the countdown, a live Sun / Earth / Mars map and the TIME TO LAUNCH bar
                ProcMesh.Prim(PrimitiveType.Cube, "Frame", scr, new Vector3(0, 0, 0.12f), new Vector3(8.4f, 7.0f, 0.2f), frameM, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Glass", scr, new Vector3(0, 0, 0.0f), new Vector3(8f, 6.6f, 0.05f), R.Emissive(new Color(0.01f, 0.03f, 0.06f), new Color(0.01f, 0.05f, 0.09f)), null, false);
                foreach (int s in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "Arm", scr, new Vector3(s * 3.2f, -0.4f, 0.8f), new Vector3(0.15f, 0.15f, 1.6f), frameM, null, false);
                TowerScreen.Build(scr, new Vector2(8f, 6.6f));
                {   // a small post under the screen: press E for the NAVIGATION computer
                    var pp = scr.TransformPoint(new Vector3(-2.3f, 0, -1.6f)); pp = G(pp.x, pp.z); // to the side: a NASA fact card stands in the middle
                    var post = new GameObject("NavPost"); post.transform.SetParent(Pad, false); post.transform.position = pp; post.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(scr.forward, Vector3.up));
                    ProcMesh.Prim(PrimitiveType.Cube, "Stand", post.transform, new Vector3(0, 0.5f, 0), new Vector3(0.45f, 1f, 0.35f), frameM, null, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Top", post.transform, new Vector3(0, 1.08f, -0.05f), new Vector3(0.7f, 0.08f, 0.5f), frameM, new Vector3(-25, 0, 0), false);
                    ProcMesh.Prim(PrimitiveType.Cube, "TopScreen", post.transform, new Vector3(0, 1.13f, -0.07f), new Vector3(0.58f, 0.02f, 0.38f), R.Emissive(new Color(0.05f, 0.2f, 0.3f), new Color(0.2f, 0.9f, 1.4f)), new Vector3(-25, 0, 0), false);
                    { var bc = post.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, 0); bc.size = new Vector3(0.8f, 1.3f, 0.7f); } // (the parts lose their own colliders only at the end of this frame)
                    var it = Interactable.Add(post, "Open", "NAVIGATION", () => { if (Computers.I) Computers.I.OpenOrbit(); }); it.Range = 4f;
                }
                var sl = new GameObject("ScreenLight").AddComponent<Light>(); sl.transform.SetParent(scr, false); sl.transform.localPosition = new Vector3(0, 0, -2f);
                sl.type = LightType.Point; sl.range = 8; sl.intensity = 1.2f; sl.color = new Color(0.5f, 0.9f, 1f);
            }
            var tl = new GameObject("TowerLight").AddComponent<Light>(); tl.transform.SetParent(tower, false); tl.transform.localPosition = new Vector3(0, 16.5f, 0);
            tl.type = LightType.Point; tl.range = 12; tl.intensity = 4; tl.color = new Color(1, 0.2f, 0.15f); tl.gameObject.AddComponent<Blink>();

            bool sf = R.Model("SF_Rocket");
            RocketModel = sf ? "SF_Rocket" : "Saturn_V";
            var rocket = Util.PlaceUpright(RocketModel, c + Vector3.up * 0.55f, 24, Pad);
            Rocket = rocket.transform;
            RocketUse = Interactable.Add(rocket, "Repair", "Escape Rocket", null, 1.0f); RocketUse.Range = 9; RocketUse.enabled = false;
            var console = new GameObject("Console").transform; console.SetParent(Pad, false); console.localPosition = new Vector3(-7f, 0.5f, -3.5f);
            console.localRotation = Quaternion.Euler(0, 60, 0);
            ProcMesh.Prim(PrimitiveType.Cube, "Desk", console, new Vector3(0, 0.55f, 0), new Vector3(1.6f, 1.1f, 0.8f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Screen", console, new Vector3(0, 1.35f, 0.1f), new Vector3(1.4f, 0.6f, 0.06f), R.Emissive(Color.black, new Color(0.3f, 1.6f, 0.7f)), new Vector3(-20, 0, 0));
            LaunchConsole = Interactable.Add(console.gameObject, "Start", "Launch Countdown", null); LaunchConsole.enabled = false;
        }

        // ------------------------------------------------------------------
        public static string RocketModel = "SF_Rocket";
        public static List<Renderer>[] PadBins;
        static readonly Dictionary<Renderer, Material[]> padMats = new Dictionary<Renderer, Material[]>();
        public static readonly string[] SectionNames = { "Engines & Boosters", "Main Body", "Upper Stage" };

        /// <summary>Split an upright rocket into 3 sections (bottom / middle / top) by renderer height.</summary>
        public static List<Renderer>[] Bins(GameObject root)
        {
            var bins = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
            var b = Util.Bounds(root);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                float k = (r.bounds.center.y - b.min.y) / Mathf.Max(0.01f, b.size.y);
                bins[k < 0.35f ? 0 : k < 0.55f ? 1 : 2].Add(r);
            }
            // never leave a bin empty: borrow the closest renderer
            for (int i = 0; i < 3; i++) if (bins[i].Count == 0) { int j = i == 0 ? 1 : i - 1; if (bins[j].Count > 1) { bins[i].Add(bins[j][bins[j].Count - 1]); bins[j].RemoveAt(bins[j].Count - 1); } }
            return bins;
        }

        /// <summary>A copy of the rocket showing only one section, centred on its own origin (pivot = section centre).</summary>
        public static GameObject SectionCopy(int bin, float height, Transform parent)
        {
            var holder = new GameObject("Section" + bin); if (parent) holder.transform.SetParent(parent, false);
            var full = Util.PlaceUpright(RocketModel, Vector3.zero, height, null);
            Object.DestroyImmediate(full.GetComponent<BoxCollider>());
            var bins = Bins(full);
            for (int j = 0; j < 3; j++) if (j != bin) foreach (var r in bins[j]) r.enabled = false;
            var c = Util.Bounds(full).center;
            full.transform.SetParent(holder.transform, true);
            full.transform.localPosition = -c; full.transform.localRotation = Quaternion.identity;
            return holder;
        }

        public static void BuildSection(int i)
        {
            if (PadBins == null) return;
            foreach (var r in PadBins[i]) if (padMats.TryGetValue(r, out var m)) { r.sharedMaterials = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; } // real metal now (with shadows)
            FX.BurstSparks(SectionBounds(i).center, new Color(1f, 0.7f, 0.3f), 80);
        }
        /// <summary>The box around one section of the pad rocket (0 = engine at the bottom).</summary>
        public static Bounds SectionBounds(int i)
        {
            var b = new Bounds(Rocket ? Rocket.position : Vector3.zero, Vector3.zero); bool init = false;
            if (PadBins != null && i >= 0 && i < PadBins.Length) foreach (var r in PadBins[i]) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
            return b;
        }
        /// <summary>A loose copy of a rocket part (the same model you found on the ground), centred on its own middle, no colliders:
        /// for the part flying out of your bag onto the rocket.</summary>
        public static GameObject PartModel(string id)
        {
            var g = new GameObject("PartFly_" + id);
            var model = new GameObject("Model").transform; model.SetParent(g.transform, false);
            PartMesh(id, model); FitPart(id, model);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bb = Util.Bounds(g); model.position -= bb.center - g.transform.position;
            return g;
        }

        static void BuildParts()
        {
            // the pad rocket starts as a hologram; each recovered section turns real
            PadBins = Bins(Rocket.gameObject);
            var ghost = R.Holo(new Color(0.3f, 0.9f, 1f), 1.2f, 0.1f);
            padMats.Clear();
            foreach (var bin in PadBins) foreach (var r in bin) { padMats[r] = r.sharedMaterials; var gm = new Material[r.sharedMaterials.Length]; for (int k = 0; k < gm.Length; k++) gm[k] = ghost; r.sharedMaterials = gm; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // 3 details from the crashed ship, scattered across Mars. Each one builds one section of the new rocket.
            Parts = new[]
            {
                new RocketPart { Id = "ENGINE", Name = "Rocket Engine", Icon = "nozzle", Color = new Color(1f, 0.45f, 0.3f), Puzzle = 0, Section = 0,
                    Path = new[] { new Vector2(-100, 86), new Vector2(-118, 102) } },
                new RocketPart { Id = "VALVE", Name = "Fuel Pump", Icon = "pump", Color = new Color(1f, 0.75f, 0.3f), Puzzle = 1, Section = 1,
                    Path = new[] { new Vector2(100, 80), new Vector2(116, 96) } },
                new RocketPart { Id = "COMPUTER", Name = "Flight Computer", Icon = "chip", Color = new Color(0.45f, 1f, 0.6f), Puzzle = 2, Section = 2,
                    Path = new[] { new Vector2(102, -100), new Vector2(110, -124) } },
            };
            // a different map every game: 3 of 6 landing spots, chosen at random
            var spots = new List<Vector2> { new Vector2(-118, 102), new Vector2(116, 96), new Vector2(110, -124), new Vector2(-110, -116), new Vector2(-146, -8), new Vector2(20, 150) };
            for (int i = spots.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            for (int i = 0; i < Parts.Length; i++) { var fin = spots[i]; Parts[i].Path = new[] { fin - fin.normalized * 22f, fin }; }
            BuildCrane();
            var parent = new GameObject("Parts").transform; parent.SetParent(Root.transform);
            foreach (var p in Parts)
            {
                var g = new GameObject("Part_" + p.Id); g.transform.SetParent(parent);
                p.Stage = p.Path.Length - 1; // it lies where it fell and stays there (no wind blows it away: Mars air is too thin)
                g.transform.position = G(p.Path[p.Stage], 0f);
                var model = new GameObject("Model").transform; model.SetParent(g.transform, false);
                PartMesh(p.Id, model);
                FitPart(p.Id, model); // REAL size: the engine is taller than you
                foreach (var mr in model.GetComponentsInChildren<Renderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", g.transform, new Vector3(0, 60, 0), new Vector3(0.8f, 60, 0.8f), R.Holo(p.Color, 1.2f, 0.25f, 1f), null, false);
                beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.Beam = beam;
                var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 1.5f, 0);
                l.type = LightType.Point; l.range = 9; l.intensity = 4; l.color = p.Color; p.Light = l;
                FX.Smoke(g.transform.position + Vector3.up * 0.5f, 0.5f, g.transform, 0.12f);
                p.Use = Interactable.Add(g, "Answer to load:", p.Name, null); p.Use.Range = 6f;
                { var gb = g.AddComponent<BoxCollider>(); var bb = Util.Bounds(model.gameObject); gb.isTrigger = true; gb.center = g.transform.InverseTransformPoint(bb.center); gb.size = bb.size + Vector3.one * 0.4f; }
                p.Go = g;
                g.SetActive(false);
            }
        }

        /// <summary>Real sizes (metres, the longest side): a rocket ENGINE 2.2 m, a FUEL TURBOPUMP 1.3 m, a FLIGHT COMPUTER 1.0 m.</summary>
        public static float PartSize(string id) => id == "ENGINE" ? 2.2f : id == "VALVE" ? 1.3f : 1.0f;
        static void FitPart(string id, Transform model)
        {
            model.localScale = Vector3.one;
            var b = Util.Bounds(model.gameObject); float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (m > 0.01f) model.localScale = Vector3.one * (PartSize(id) / m);
            b = Util.Bounds(model.gameObject); model.position += Vector3.up * (model.parent ? model.parent.position.y - b.min.y : 0); // stands ON the ground
        }
        // ---- the CRANE at the launch pad: it lifts the parts off the rover into the rocket
        public static Transform CraneMast, CraneArm; public static float CraneTopY;
        static void BuildCrane()
        {
            craneAway = false;
            if (!Pad || !Rocket) return;
            var rb = Util.Bounds(Rocket.gameObject); float top = rb.max.y + 3f; CraneTopY = top;
            if (C_Models.Has("pad_crane") && CraneModel(top)) return;
            var mast = new GameObject("PadCrane").transform; mast.SetParent(Pad, false); mast.localPosition = new Vector3(-9.5f, 0, 0); CraneMast = mast;
            float h = top - mast.position.y;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2) * 1.2f - 0.6f, z = (i / 2) * 1.2f - 0.6f;
                ProcMesh.Prim(PrimitiveType.Cube, "Leg", mast, new Vector3(x, h / 2, z), new Vector3(0.16f, h, 0.16f), R.Orange);
            }
            for (float y = 1.5f; y < h; y += 2.2f) ProcMesh.Prim(PrimitiveType.Cube, "Brace", mast, new Vector3(0, y, 0), new Vector3(1.3f, 0.1f, 1.3f), R.HullDark, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Cab", mast, new Vector3(0, h + 0.4f, 0), new Vector3(1.6f, 0.8f, 1.6f), R.Panel, null, false);
            var arm = new GameObject("Arm").transform; arm.SetParent(mast, false); arm.localPosition = new Vector3(0, h + 0.9f, 0); CraneArm = arm;
            ProcMesh.Prim(PrimitiveType.Cube, "Boom", arm, new Vector3(0, 0, 0.5f), new Vector3(0.5f, 0.5f, 1f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Counter", arm, new Vector3(0, -0.1f, -1.4f), new Vector3(1.0f, 0.8f, 1.2f), R.HullDark, null, false);
            AimCrane(Rocket.position, 9.5f);
            var lb = craneLabel = World3DText(Root.transform, mast.position + Vector3.up * (h + 3f), "PAD CRANE\n<size=60%>drive the rover here: it lifts the parts</size>", 3f, new Color(1f, 0.75f, 0.35f));
            lb.gameObject.AddComponent<Billboard>();
        }
        static Transform craneTrolley, craneHook, craneRopes; static Vector3 craneJib, hookRestLocal; static float craneJibMax, hookRestBottom, ropeLen0;
        /// <summary>The team's PAD CRANE model: the whole crane turns on its mast, the hook and its ropes run along the arm (a trolley)
        /// and the hook goes up and down (the ropes stretch).</summary>
        static bool CraneModel(float top)
        {
            var g = Object.Instantiate(C_Models.Prefab("pad_crane")); g.name = "Model";
            Transform N(string n) { foreach (var c in g.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
            var lat = N("Lattice mast and base shoes"); var hook = N("hook"); var ropes = N("Hoist ropes");
            if (!lat || !hook) { Object.Destroy(g); return false; }
            var mast = new GameObject("PadCrane").transform; mast.SetParent(Pad, false); CraneMast = mast;
            {   // beside the rocket, toward where the rover parks (not between the base and the rocket: it would hide the rocket)
                var tb = G(BunkerXZ) - Rocket.position; tb.y = 0; tb = tb.sqrMagnitude > 0.01f ? tb.normalized : Vector3.forward; var sd = Vector3.Cross(Vector3.up, tb);
                var at = Rocket.position - sd * 8f + tb * 5f; mast.position = new Vector3(at.x, Mathf.Max(Pad.position.y, MarsTerrain.H(at.x, at.z)), at.z);
            }
            float h = top - mast.position.y;
            var b = Util.Bounds(g); g.transform.localScale *= (h - 1f) / Mathf.Max(0.1f, b.size.y);
            var mb = Util.Bounds(lat.gameObject); b = Util.Bounds(g);
            g.transform.position += new Vector3(mast.position.x - mb.center.x, mast.position.y - b.min.y, mast.position.z - mb.center.z);
            var pivot = new GameObject("Arm").transform; pivot.SetParent(mast, false); CraneArm = pivot;
            g.transform.SetParent(pivot, true);
            mb = Util.Bounds(lat.gameObject);
            var bc = mast.gameObject.AddComponent<BoxCollider>(); bc.center = mast.InverseTransformPoint(mb.center); bc.size = new Vector3(mb.size.x * 0.8f, mb.size.y, mb.size.z * 0.8f);
            var tr = new GameObject("Trolley").transform; tr.SetParent(pivot, false); craneTrolley = tr;
            hook.SetParent(tr, true); craneHook = hook; hookRestLocal = hook.localPosition;
            var hb = Util.Bounds(hook.gameObject); hookRestBottom = hb.min.y;
            if (ropes)
            {   // the ropes hang from their top: a pivot there, so they stretch down with the hook
                var rpb = Util.Bounds(ropes.gameObject);
                craneRopes = new GameObject("Ropes").transform; craneRopes.SetParent(tr, false); craneRopes.position = new Vector3(rpb.center.x, rpb.max.y, rpb.center.z);
                ropes.SetParent(craneRopes, true); ropeLen0 = Mathf.Max(0.1f, rpb.size.y);
            }
            var d = pivot.InverseTransformPoint(hb.center); d.y = 0;
            craneJibMax = d.magnitude; craneJib = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
            var arm = N("arm"); float armY = arm ? Util.Bounds(arm.gameObject).min.y : top;
            CraneTopY = armY - 2.2f;
            foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            AimCrane(Rocket.position, 9.5f);
            var lb = craneLabel = World3DText(Root.transform, mast.position + Vector3.up * (b.size.y + 2.5f), "PAD CRANE\n<size=60%>drive the rover here: it lifts the parts</size>", 3f, new Color(1f, 0.75f, 0.35f));
            lb.gameObject.AddComponent<Billboard>();
            return true;
        }

        /// <summary>Turn the crane's boom toward a point and make it reach that far (the boom piece is 1 m long, scaled).
        /// The model crane: with no reach given, its hook also goes down to the point (just above it).</summary>
        public static void AimCrane(Vector3 at, float reach = -1)
        {
            if (!CraneArm) return;
            if (craneTrolley)
            {
                var dd = at - CraneArm.position; dd.y = 0; if (dd.sqrMagnitude < 0.01f) return;
                CraneArm.rotation = Quaternion.LookRotation(dd) * Quaternion.Inverse(Quaternion.LookRotation(craneJib));
                float tl = Mathf.Clamp(reach > 0 ? reach : dd.magnitude, craneJibMax * 0.3f, craneJibMax);
                craneTrolley.localPosition = craneJib * (tl - craneJibMax);
                float drop = reach > 0 ? 0f : Mathf.Clamp(hookRestBottom - (at.y + 0.35f), -ropeLen0 * 0.8f, 60f);
                craneHook.localPosition = hookRestLocal + craneHook.parent.InverseTransformVector(Vector3.down * drop);
                if (craneRopes) craneRopes.localScale = new Vector3(1f, (ropeLen0 + drop) / ropeLen0, 1f);
                return;
            }
            var d = at - CraneArm.position; d.y = 0; if (d.sqrMagnitude < 0.01f) return;
            CraneArm.rotation = Quaternion.LookRotation(d);
            var boom = CraneArm.Find("Boom"); float len = reach > 0 ? reach : d.magnitude;
            if (boom) { boom.localScale = new Vector3(0.5f, 0.5f, len); boom.localPosition = new Vector3(0, 0, len / 2); }
        }
        static TextMeshPro craneLabel; static bool craneAway;
        /// <summary>The rocket is complete: the crane swings its arm away from the rocket, pulls its hook in and rolls back
        /// a few metres, like a real launch tower before liftoff. instant = straight to the end (a saved game).</summary>
        public static IEnumerator CraneAway(bool instant = false)
        {
            if (!CraneMast || !Rocket || craneAway) yield break;
            craneAway = true;
            if (craneLabel) craneLabel.gameObject.SetActive(false);
            var home = CraneMast.position;
            var away = home - Rocket.position; away.y = 0; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            var end = home + away * 7f; end.y = MarsTerrain.H(end.x, end.z);
            void Pose(float swing, float roll)
            {
                var p = Vector3.Lerp(home, end, roll); p.y = Mathf.Lerp(home.y, end.y, roll); CraneMast.position = p;
                var dir = Quaternion.AngleAxis(170f * swing, Vector3.up) * -away;   // the arm turns from the rocket to the far side
                AimCrane(CraneArm.position + dir * 10f, Mathf.Lerp(9.5f, 2.5f, swing)); // ...and pulls the hook in close to the mast
            }
            if (!instant)
            {
                Sfx.Play("build", 0.6f, 0.7f); Sfx.Play("whoosh", 0.4f, 0.5f);
                for (float t = 0; t < 1; t += Time.deltaTime / 3f) { Pose(Tween.EaseInOut(t), 0); yield return null; }
                Sfx.Play("click", 0.6f, 0.7f);
                for (float t = 0; t < 1; t += Time.deltaTime / 3f) { Pose(1, Tween.EaseInOut(t)); yield return null; }
                Sfx.Play("thud", 0.5f, 0.8f);
            }
            Pose(1, 1);
        }
        public static Vector3 CraneTip => craneHook ? HookBottom() : CraneArm ? CraneArm.position + CraneArm.forward * (CraneArm.Find("Boom") ? CraneArm.Find("Boom").localScale.z : 1f) : Vector3.zero;

        static Vector3 HookBottom() { var b = Util.Bounds(craneHook.gameObject); return new Vector3(b.center.x, b.min.y, b.center.z); }

        static void PartMesh(string id, Transform t, Material over = null)
        {
            Material M(Material m) => over ? over : m;
            // the team's own model of this part (Paid/Models/part_engine, part_valve, part_computer), if it is there
            // (the old part_valve looked like a water tap: the FUEL PUMP is a real rocket turbopump, from part_pump.glb or made in code)
            string file = id == "ENGINE" ? (C_Models.Has("part_nozzle") ? "part_nozzle" : "part_engine") : id == "VALVE" ? (C_Models.Has("part_pump") ? "part_pump" : null) : id == "COMPUTER" ? "part_computer" : null;
            float size = id == "ENGINE" ? 1.2f : id == "VALVE" ? 0.85f : 0.9f; // about as big as the shapes below
            if (file != null)
            {
                var g = C_Models.Spawn(file, t, t.position, size, t.eulerAngles.y);
                if (g)
                {
                    if (over) foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = new Material[r.sharedMaterials.Length]; for (int k = 0; k < ms.Length; k++) ms[k] = over; r.sharedMaterials = ms; }
                    return;
                }
            }
            switch (id)
            {
                case "VALVE":
                {   // a rocket FUEL TURBOPUMP: round pump housing, a turbine drum, thick fuel pipes with bolted flanges, on a skid
                    var steel = M(R.Lit(new Color(0.55f, 0.56f, 0.58f), 0.7f, 0.9f)); var dark = M(R.HullDark);
                    ProcMesh.Prim(PrimitiveType.Cube, "Skid", t, new Vector3(0, 0.05f, 0), new Vector3(1.3f, 0.1f, 0.7f), dark, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Housing", t, new Vector3(-0.25f, 0.45f, 0), new Vector3(0.7f, 0.22f, 0.7f), steel, new Vector3(90, 0, 0), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Turbine", t, new Vector3(0.3f, 0.45f, 0), new Vector3(0.45f, 0.35f, 0.45f), steel, new Vector3(0, 0, 90), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Shaft", t, new Vector3(0.05f, 0.45f, 0), new Vector3(0.18f, 0.2f, 0.18f), dark, new Vector3(0, 0, 90), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Inlet", t, new Vector3(-0.25f, 0.85f, 0), new Vector3(0.24f, 0.22f, 0.24f), M(R.Orange), null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "InletFlange", t, new Vector3(-0.25f, 1.06f, 0), new Vector3(0.34f, 0.03f, 0.34f), steel, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Outlet", t, new Vector3(-0.25f, 0.45f, 0.42f), new Vector3(0.2f, 0.16f, 0.2f), M(R.Lit(new Color(0.85f, 0.85f, 0.88f), 0.5f)), new Vector3(90, 0, 0), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "OutletFlange", t, new Vector3(-0.25f, 0.45f, 0.58f), new Vector3(0.3f, 0.03f, 0.3f), steel, new Vector3(90, 0, 0), false);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; ProcMesh.Prim(PrimitiveType.Cylinder, "Bolt", t, new Vector3(-0.25f + Mathf.Cos(a) * 0.13f, 1.08f, Mathf.Sin(a) * 0.13f), new Vector3(0.03f, 0.02f, 0.03f), dark, null, false); }
                    break;
                }
                case "COMPUTER":
                    ProcMesh.Prim(PrimitiveType.Cube, "Box", t, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.55f, 0.6f), M(R.Panel), null, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Screen", t, new Vector3(0, 0.35f, 0.31f), new Vector3(0.7f, 0.35f, 0.02f), M(R.Emissive(new Color(0.05f, 0.2f, 0.1f), new Color(0.2f, 1.6f, 0.6f))), null, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Handle", t, new Vector3(0, 0.62f, 0), new Vector3(0.5f, 0.06f, 0.08f), M(R.HullDark), null, false);
                    break;
                case "ANTENNA":
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Mast", t, new Vector3(0, 0.5f, 0), new Vector3(0.08f, 0.5f, 0.08f), M(R.Hull), null, false);
                    var dish = ProcMesh.MeshObj("Dish", ProcMesh.Dome(20, 6, 0), M(R.Lit(new Color(0.9f, 0.9f, 0.92f), 0.6f, 0.3f)), t);
                    dish.transform.localPosition = new Vector3(0, 1.0f, 0); dish.transform.localScale = new Vector3(0.6f, 0.25f, 0.6f); dish.transform.localEulerAngles = new Vector3(-120, 0, 0);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Base", t, new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.06f, 0.5f), M(R.HullDark), null, false);
                    break;
                default:
                    var bell = ProcMesh.MeshObj("Bell", ProcMesh.Dome(24, 8, 0), M(R.Lit(new Color(0.35f, 0.3f, 0.28f), 0.7f, 0.9f)), t);
                    bell.transform.localPosition = new Vector3(0, 0.05f, 0); bell.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Throat", t, new Vector3(0, 1.0f, 0), new Vector3(0.35f, 0.15f, 0.35f), M(R.HullDark), null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Ring", t, new Vector3(0, 0.5f, 0), new Vector3(0.95f, 0.03f, 0.95f), M(R.Orange), null, false);
                    break;
            }
        }

        static void BuildRover()
        {
            var site = new GameObject("RoverSite").transform; site.SetParent(Root.transform);
            // NASA's robots move like the real ones: the rover drives slowly and looks around, the helicopter makes short hops
            var percy = Util.PlaceModel("Mars_2020_Perseverance_Rover", G(-58, 30), 3.0f, 120, site, false, true);
            if (percy.transform.childCount > 0) percy.AddComponent<RoverNPC>();
            var heli = Util.PlaceModel("Ingenuity_Mars_Helicopter", G(-52, 35), 1.2f, 30, site, false, true);
            if (heli.transform.childCount > 0) heli.AddComponent<HeliNPC>();
        }

        /// <summary>Our drivable crew rover parked next to the shelter, glowing path lights, and 3 blocks of Mars ice
        /// for the bonus mission (NASA orbiters found water ice just under the ground in many places on Mars).</summary>
        static void BuildRoverAndIce()
        {
            var lockT = Bunker.Find("Airlock");
            // path lights from the shelter door
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    var wp = lockT.TransformPoint(new Vector3(s * 1.9f, 0, 2.4f + k * 3f)); wp.y = MarsTerrain.H(wp.x, wp.z);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Bollard", Root.transform, wp + Vector3.up * 0.45f, new Vector3(0.18f, 0.45f, 0.18f), R.Panel, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "BollardTop", Root.transform, wp + Vector3.up * 0.92f, new Vector3(0.2f, 0.04f, 0.2f), R.CyanGlow, null, false);
                }
            var rp = Bunker.TransformPoint(new Vector3(8f, 0, 12f));
            TheRover = Rover.Create(rp, Bunker.eulerAngles.y + 20, Root.transform);

            IceBlocks.Clear();
            if (Game.ExploreBase) return;
            CaveIce = null; Cave = null; WallIce.Clear();
            // Mars ice is only in the ICE CAVE (no ice-crystal rocks with beams on the surface any more)
            BuildIceCave(IceXZ[CaveIndex]);
            CaveIce.SetActive(false);
            IceBlocks.Add(CaveIce);
        }

        // ------------------------------------------------------------------ the ICE MINE (under the ground)
        public static readonly Vector3 MineOrigin = new Vector3(0, -430, 0);
        public static GameObject Mine; public static Interactable MineDoor, MineExit, MineSwitch, PickHead, PickHandle;
        /// <summary>The ICE DRILL in the mine (Assets/Paid/Resources/Paid/IceDrill.glb): HOLD E at the drill to dig out ice.</summary>
        public static Interactable DrillUse; public static IceDrillAnim IceDrillParts;
        public static void PlaceIceDrill(Transform mine, Vector3 seam)
        {
            DrillUse = null; IceDrillParts = null;
            var prefab = R.Model("P_IceDrill"); if (!prefab) return;
            var root = new GameObject("IceDrill").transform; root.SetParent(mine, true);
            // stand 2.6 m back from the main ice seam, in the middle of the tunnel, facing the seam
            var toSeam = seam - mine.position; toSeam.y = 0;
            var at = seam - Vector3.forward * 2.6f; at.x = Mathf.Lerp(at.x, mine.position.x + IceTunnelCentre(at.z - mine.position.z), 0.6f);
            Physics.SyncTransforms();
            float floor = mine.position.y; foreach (var h in Physics.RaycastAll(at + Vector3.up * 2.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)) floor = Mathf.Max(floor, h.point.y);
            var inst = Object.Instantiate(prefab, root, false); inst.name = "IceDrillModel";
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            root.position = new Vector3(at.x, floor, at.z);
            var face = seam - root.position; face.y = 0; if (face.sqrMagnitude > 0.01f) root.rotation = Quaternion.LookRotation(face);
            var b = Util.Bounds(inst); inst.transform.position += Vector3.up * (floor - b.min.y + 0.02f); // wheels on the floor
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true)) if (mf.name.StartsWith("Chassis") || mf.name.StartsWith("Heater") || mf.name.StartsWith("Feed mast")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            IceDrillParts = root.gameObject.AddComponent<IceDrillAnim>(); IceDrillParts.Find(inst.transform);
            // no flat control-panel "table" on the cart: the whole drill is the button
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Control panel") || t.name.StartsWith("Operator console")) t.gameObject.SetActive(false);
            var zone = new GameObject("DrillZone"); zone.transform.SetParent(root, false); zone.transform.localPosition = new Vector3(0, 1f, 0);
            var bc = zone.AddComponent<BoxCollider>(); bc.size = new Vector3(1.6f, 2.2f, 2.2f); bc.isTrigger = true;
            DrillUse = Interactable.Add(zone, "Switch on", "the AUTOMATIC ICE DRILL", null, 0f);
            DrillUse.Range = 4f;
            var lamp = new GameObject("DrillLight").AddComponent<Light>(); lamp.transform.SetParent(root, false); lamp.transform.localPosition = new Vector3(0, 2.6f, 0);
            lamp.type = LightType.Point; lamp.range = 5f; lamp.intensity = 1.4f; lamp.color = new Color(1f, .9f, .75f); lamp.shadows = LightShadows.None;
        }
        internal static float IceTunnelCentre(float z) => 1.85f * (1f - Mathf.Cos(z * .148f)); // the same bend as the tunnel
        // ---- in the mine: the TOOL RACK with the hand ice drill (by the cage) and the ICE BIN next to the automatic drill
        public static Interactable HandDrillRack, IceBin; public static GameObject RackDrill;
        static readonly List<GameObject> binBlocks = new List<GameObject>();
        static float FloorAt(Vector3 p, float fallback)
        {
            float y = fallback; bool hit = false;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore)) { if (!hit || h.point.y > y) y = h.point.y; hit = true; }
            return y;
        }
        public static void PlaceMineTools(Transform mine)
        {
            Physics.SyncTransforms();
            // the TOOL RACK with the HAND ICE DRILL (you drill the first ice yourself; then the AUTOMATIC drill helps)
            // TOOL RACK: against the right wall, 2.5 m into the tunnel from the cage
            float z = MineSpawn.z - mine.position.z + 4.5f; float cx = mine.position.x + IceTunnelCentre(z);
            var eye = new Vector3(cx, MineSpawn.y + 1.1f, mine.position.z + z);
            float wallX = cx + 1.7f;
            foreach (var h in Physics.RaycastAll(eye, Vector3.right, 4f, ~0, QueryTriggerInteraction.Ignore)) if (h.distance > 1.2f) wallX = Mathf.Min(wallX, h.point.x); // the rock wall (not the cage)
            var rack = new GameObject("ToolRack").transform; rack.SetParent(mine, true);
            var at = new Vector3(wallX - 0.3f, 0, eye.z); at.y = FloorAt(at + Vector3.up * MineSpawn.y, MineSpawn.y - 0.17f);
            rack.position = at; rack.rotation = Quaternion.LookRotation(Vector3.right); // its front (with the drill) faces the tunnel
            var rackSteel = R.Lit(new Color(0.45f, 0.46f, 0.48f), 0.6f, 0.8f);
            foreach (int sd in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "Post", rack, new Vector3(sd * 0.45f, 0.8f, 0.05f), new Vector3(0.07f, 1.6f, 0.07f), rackSteel, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Board", rack, new Vector3(0, 1.15f, 0.08f), new Vector3(1.0f, 0.7f, 0.04f), R.Lit(new Color(0.22f, 0.24f, 0.26f), 0.4f), null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", rack, new Vector3(0, 1.53f, 0.07f), new Vector3(1.0f, 0.06f, 0.05f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Shelf", rack, new Vector3(0, 0.75f, -0.08f), new Vector3(1.0f, 0.04f, 0.3f), rackSteel, null, false);
            var t = World3DText(rack, new Vector3(0, 1.72f, 0.02f), "TOOLS", 1.6f, new Color(1f, 0.75f, 0.35f)); t.transform.localPosition = new Vector3(0, 1.72f, -0.05f);
            RackDrill = DigTool.BuildModel(out _).gameObject; RackDrill.transform.SetParent(rack, false);
            RackDrill.transform.localPosition = new Vector3(0, 1.1f, -0.06f); RackDrill.transform.localRotation = Quaternion.Euler(0, 90, 0); RackDrill.transform.localScale = Vector3.one * 1.1f;
            var lamp = new GameObject("RackLight").AddComponent<Light>(); lamp.transform.SetParent(rack, false); lamp.transform.localPosition = new Vector3(0, 1.9f, -0.6f);
            lamp.type = LightType.Point; lamp.range = 3f; lamp.intensity = 1.6f; lamp.color = new Color(1f, 0.85f, 0.6f); lamp.shadows = LightShadows.None;
            var bc = rack.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1f, -0.1f); bc.size = new Vector3(1.1f, 1.4f, 0.6f); bc.isTrigger = true;
            HandDrillRack = Interactable.Add(rack.gameObject, "Take", "the HAND ICE DRILL", null); HandDrillRack.Range = 3.5f;

            // ICE TRAILER: the automatic drill puts every ice core it drills in here (up to 6)
            binBlocks.Clear(); IceBin = null;
            if (!IceDrillParts) return;
            var dr = IceDrillParts.transform;
            // the ICE TRAILER: hooked behind the drill, it drives everywhere with it
            // where the drill's own body ends at the back (its low part, where a hitch goes), measured from its meshes
            float rearZ = -1.2f;
            {
                bool any = false; float mz = 0;
                foreach (var mf in dr.GetComponentsInChildren<MeshFilter>())
                {
                    if (!mf.sharedMesh || !mf.gameObject.activeInHierarchy) continue;
                    var mb = mf.sharedMesh.bounds;
                    for (int c = 0; c < 8; c++)
                    {
                        var p = dr.InverseTransformPoint(mf.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                        if (p.y < 1.0f && Mathf.Abs(p.x) < 0.9f && (!any || p.z < mz)) { mz = p.z; any = true; }
                    }
                }
                if (any) rearZ = mz;
                Debug.Log("[World] ice drill rear at z " + rearZ.ToString("F2"));
            }
            const float gap = 0.85f, hitchY = 0.32f; // the trailer's front wall is 0.85 m behind the drill; the hitch at axle height
            var bin = new GameObject("IceBin").transform; bin.SetParent(dr, false); bin.localPosition = new Vector3(0, 0, rearZ - gap - 0.35f); bin.localRotation = Quaternion.identity;
            {   // a real TOW HITCH: a receiver bolted to the drill's back, a hitch ball, and an A-frame drawbar from the trailer that
                // clamps over the ball (with a safety chain), so the trailer is clearly pulled BY the drill
                var steel = R.Lit(new Color(0.32f, 0.34f, 0.37f), 0.6f, 0.85f);
                float hz = gap + 0.35f; // the drill's back, in trailer space
                ProcMesh.Prim(PrimitiveType.Cube, "HitchPlate", bin, new Vector3(0, hitchY + 0.02f, hz + 0.02f), new Vector3(0.34f, 0.24f, 0.05f), steel, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Receiver", bin, new Vector3(0, hitchY, hz - 0.12f), new Vector3(0.09f, 0.09f, 0.3f), R.HullDark, null, false);
                ProcMesh.Prim(PrimitiveType.Sphere, "HitchBall", bin, new Vector3(0, hitchY + 0.075f, hz - 0.24f), new Vector3(0.08f, 0.08f, 0.08f), steel, null, false);
                ProcMesh.Prim(PrimitiveType.Cylinder, "BallNeck", bin, new Vector3(0, hitchY + 0.05f, hz - 0.24f), new Vector3(0.04f, 0.02f, 0.04f), steel, null, false);
                var coupler = new Vector3(0, hitchY + 0.1f, hz - 0.26f);
                ProcMesh.Prim(PrimitiveType.Cube, "Coupler", bin, coupler + new Vector3(0, 0.01f, -0.02f), new Vector3(0.11f, 0.07f, 0.18f), R.Orange, null, false);
                foreach (int sd in new[] { -1, 1 })
                {
                    var a = new Vector3(sd * 0.33f, 0.22f, 0.36f); var b = coupler + new Vector3(sd * 0.03f, -0.01f, -0.1f);
                    var d = b - a;
                    ProcMesh.Prim(PrimitiveType.Cube, "DrawBar", bin, (a + b) / 2, new Vector3(0.06f, 0.06f, d.magnitude + 0.04f), R.HullDark, Quaternion.LookRotation(d).eulerAngles, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "BarMount", bin, new Vector3(sd * 0.33f, 0.22f, 0.37f), new Vector3(0.1f, 0.12f, 0.03f), steel, null, false);
                }
                // the safety chain: a few links sagging from the drawbar to the hitch plate
                for (int i = 0; i < 6; i++)
                {
                    float k = (i + 0.5f) / 6f;
                    var p = Vector3.Lerp(coupler + new Vector3(0.07f, -0.04f, -0.08f), new Vector3(0.12f, hitchY - 0.06f, hz - 0.01f), k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.07f;
                    ProcMesh.Prim(PrimitiveType.Cube, "ChainLink", bin, p, new Vector3(0.012f, 0.03f, 0.045f), steel, new Vector3(0, 0, i % 2 == 0 ? 0 : 90), false);
                }
            }
            foreach (int sd in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cylinder, "Wheel", bin, new Vector3(sd * 0.5f, 0.14f, 0), new Vector3(0.28f, 0.05f, 0.28f), R.HullDark, new Vector3(0, 0, 90), false);
            var binMat = R.Lit(new Color(0.3f, 0.33f, 0.36f), 0.5f, 0.6f);
            ProcMesh.Prim(PrimitiveType.Cube, "Bottom", bin, new Vector3(0, 0.05f, 0), new Vector3(0.9f, 0.1f, 0.7f), binMat, null, false); // (on its two wheels)
            foreach (int sd in new[] { -1, 1 })
            {
                ProcMesh.Prim(PrimitiveType.Cube, "SideX", bin, new Vector3(sd * 0.43f, 0.27f, 0), new Vector3(0.04f, 0.45f, 0.7f), binMat, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "SideZ", bin, new Vector3(0, 0.27f, sd * 0.33f), new Vector3(0.9f, 0.45f, 0.04f), binMat, null, false);
            }
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", bin, new Vector3(0, 0.44f, -0.355f), new Vector3(0.9f, 0.06f, 0.02f), R.Orange, null, false);
            var bt = World3DText(bin, new Vector3(0, 0.95f, 0), "ICE TRAILER", 1.6f, new Color(0.6f, 0.9f, 1f)); bt.gameObject.AddComponent<Billboard>();
            var iceM = IceDrillBot.DirtyIce(); // frozen soil: white frost with red dust in it
            for (int i = 0; i < 6; i++)
            {   // the ice cores lie in the trailer side by side
                var lp = new Vector3((i % 3 - 1) * 0.25f, 0.13f + (i / 3) * 0.17f, (i / 3 == 0 ? -0.06f : 0.06f));
                var blk = IceCave.Chunk(bin, bin.TransformPoint(lp), 0.27f, i); // the team's glassy ice blocks when they are there
                if (blk) blk.transform.localRotation = Quaternion.Euler(0, i * 47f, i % 2 == 0 ? 0 : 90);
                else blk = ProcMesh.Prim(PrimitiveType.Cylinder, "IceCore", bin, lp + Vector3.up * 0.07f, new Vector3(0.19f, 0.27f, 0.19f), iceM, new Vector3(90, i * 9 - 20, 0), false);
                blk.SetActive(false); binBlocks.Add(blk);
            }
            var bbc = bin.gameObject.AddComponent<BoxCollider>(); bbc.center = new Vector3(0, 0.4f, 0); bbc.size = new Vector3(1.1f, 0.9f, 0.9f); bbc.isTrigger = true;
            IceBin = Interactable.Add(bin.gameObject, "Take the ice from", "the ICE TRAILER", null); IceBin.Range = 3.5f;
            // the drill drives by itself from ice to ice (floor spots from the cage to the end of the tunnel)
            float z0 = MineSpawn.z - mine.position.z + 7f, z1 = dr.position.z - mine.position.z + 0.5f;
            IceDrillBot.Attach(dr, mine, z0, z1, IceTunnelCentre).SetTrailer(bin);
        }
        /// <summary>How many ice blocks lie in the bin (0..6).</summary>
        public static void ShowBin(int n) { for (int i = 0; i < binBlocks.Count; i++) if (binBlocks[i]) binBlocks[i].SetActive(i < n); }
        public static readonly List<Light> MineLights = new List<Light>();
        internal static readonly List<Renderer> MineBulbs = new List<Renderer>();
        public static bool MineLit { get; private set; }
        /// <summary>The work lights in the ice mine: on (bright) or off (only your helmet lamp).</summary>
        public static void LightMine(bool on)
        {
            MineLit = on;
            foreach (var l in MineLights) if (l) l.enabled = on;
            var lit = R.Emissive(new Color(1f, 0.95f, 0.85f), new Color(2.6f, 2.2f, 1.6f)); var off = R.Lit(new Color(0.25f, 0.24f, 0.22f), 0.4f);
            foreach (var b in MineBulbs) if (b) b.sharedMaterial = on ? lit : off;
        }
        // the winch chain: broken pieces lie on the map; joined, the chain hangs from the drum down into the shaft
        public static GameObject ChainHanging, ChainBroken;
        public static Vector3 MineOutside, MineSpawn; public static float MineOutsideYaw, MineSpawnYaw;
        public static Transform MineEntrance;

        static void BuildIceCave(Vector2 xz)
        {
            IceTunnel.Build();
            BuildMineEntrance(xz);
        }

        /// <summary>On the surface: only the top of the shaft (a steel collar, a winch frame, a lamp and a pile of dug-out soil).</summary>
        static void BuildMineEntrance(Vector2 xz)
        {
            var c = G(xz);
            var root = new GameObject("IceMineEntrance").transform; root.SetParent(Root.transform, false); root.position = c; MineEntrance = root;
            var toShelter = new Vector3(BunkerXZ.x - xz.x, 0, BunkerXZ.y - xz.y).normalized;
            root.rotation = Quaternion.LookRotation(toShelter);
            var dirt = R.Lit(new Color(0.5f, 0.28f, 0.17f), 0.06f);
            var pile = ProcMesh.MeshObj("DugSoil", ProcMesh.Dome(20, 6, 0), dirt, root); pile.transform.localPosition = new Vector3(-4.5f, -0.1f, -1.5f); pile.transform.localScale = new Vector3(2.6f, 1.2f, 2.2f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Collar", root, new Vector3(0, 0.25f, 0), new Vector3(3.2f, 0.25f, 3.2f), R.HullDark);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Stripe", root, new Vector3(0, 0.51f, 0), new Vector3(3.25f, 0.02f, 3.25f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "ShaftHole", root, new Vector3(0, 0.535f, 0), new Vector3(2.6f, 0.01f, 2.6f), R.Lit(new Color(0.02f, 0.015f, 0.012f), 0.02f), null, false); // the dark hole going down
            foreach (int sd in new[] { -1, 1 })
                ProcMesh.Prim(PrimitiveType.Cube, "WinchPost", root, new Vector3(sd * 1.7f, 1.9f, 0), new Vector3(0.16f, 3.8f, 0.16f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "WinchBeam", root, new Vector3(0, 3.75f, 0), new Vector3(3.6f, 0.18f, 0.18f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Drum", root, new Vector3(0, 3.45f, 0), new Vector3(0.45f, 0.5f, 0.45f), R.HullDark, new Vector3(0, 0, 90), false);
            // the chain: whole, it hangs from the drum all the way down into the dark shaft (you can see where it goes);
            // broken, only a short end hangs from the drum
            var steel = R.Lit(new Color(0.5f, 0.5f, 0.52f), 0.6f, 0.9f);
            void Links(Transform parent, float top, float bottom)
            {
                int k = 0;
                for (float y = top; y > bottom; y -= 0.16f, k++)
                {
                    var link = ProcMesh.Prim(PrimitiveType.Cylinder, "Link", parent, new Vector3(0, y, 0), new Vector3(0.11f, 0.008f, 0.17f), steel, new Vector3(90, k % 2 == 0 ? 0 : 90, 0), false);
                    link.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            ChainHanging = new GameObject("ChainWhole"); ChainHanging.transform.SetParent(root, false);
            Links(ChainHanging.transform, 3.25f, -2.5f);   // down past the hole: it goes into the mine
            ChainHanging.SetActive(false);
            ChainBroken = new GameObject("ChainBroken"); ChainBroken.transform.SetParent(root, false);
            Links(ChainBroken.transform, 3.25f, 2.4f);
            ProcMesh.Prim(PrimitiveType.Cube, "SnappedEnd", ChainBroken.transform, new Vector3(0.03f, 2.35f, 0), new Vector3(0.05f, 0.1f, 0.05f), R.Orange, new Vector3(0, 0, 25), false);
            var bsign = World3DText(root, new Vector3(0, 4.4f, 0), "WINCH CHAIN BROKEN", 2.4f, new Color(1f, 0.45f, 0.3f)); bsign.gameObject.AddComponent<Billboard>();
            bsign.transform.SetParent(ChainBroken.transform, true);
            foreach (int sd in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "LadderTop", root, new Vector3(sd * 0.32f, 0.9f, 1.05f), new Vector3(0.07f, 1.2f, 0.07f), R.Orange, null, false);
            var l = new GameObject("MineLamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0, 3.4f, 0.6f);
            l.type = LightType.Point; l.range = 8; l.intensity = 2.5f; l.color = new Color(0.6f, 0.88f, 1f); l.shadows = LightShadows.None;
            var zone = new GameObject("MineHatch"); zone.transform.SetParent(root, false); zone.transform.localPosition = new Vector3(0, 0.8f, 0);
            var bc = zone.AddComponent<BoxCollider>(); bc.size = new Vector3(3.4f, 1.6f, 3.4f); bc.isTrigger = true;
            MineDoor = Interactable.Add(zone, "Climb down into", "the ICE MINE (ice under the ground)", null); MineDoor.Range = 5f;
            var stand = root.TransformPoint(new Vector3(0, 0, 3.2f));
            MineOutside = G(stand.x, stand.z, 0.1f); MineOutsideYaw = root.eulerAngles.y + 180;
            Label(Root.transform, c + Vector3.up * 6.5f, "ICE MINE", "Mars ice is UNDER the ground", new Color(0.6f, 0.9f, 1f));
        }

        /// <summary>Dish tower: send a message to Earth. It travels at the speed of light and still needs
        /// several minutes (3-22 min one way, depending on where the planets are). In the game 1 second = 1 minute.</summary>
        static void EarthLink(GameObject tower)
        {
            var link = Interactable.Add(tower, "Open", "EARTH RADIO", () => Computers.I.OpenTerminal());
            link.Range = 4f;
        }

        // ------------------------------------------------------------------ MARS BASE
        /// <summary>The MARS BASE, built from clean artist-made pieces (Quaternius Ultimate Space Kit + Kenney Space Kit, both CC0):
        /// a habitat hub, a walk-in PLANTATION dome (press E at its door to go inside), a lab with the weather station,
        /// the dish that calls Earth and a solar field. Every building has a big floating name and teaches something.</summary>
        static void BuildMarsBase()
        {
            var root = new GameObject("MarsBase").transform; root.SetParent(Root.transform); MarsBase = root;
            root.position = G(BaseXZ);
            var toBunker = new Vector3(BunkerXZ.x - BaseXZ.x, 0, BunkerXZ.y - BaseXZ.y);
            root.rotation = Quaternion.LookRotation(toBunker); // the front (+z) faces the shelter

            // one kit piece, standing on the ground at (x, z) in base space; returns the piece
            GameObject Kit(string model, float x, float z, float yaw, float scale, bool solid = true, float lift = 0)
            {
                var prefab = R.Model(model); if (!prefab) return null;
                var w = root.TransformPoint(new Vector3(x, 0, z)); w.y = MarsTerrain.H(w.x, w.z) - 0.15f + lift;
                var g = Object.Instantiate(prefab, root, true); g.name = model;
                g.transform.position = w; g.transform.rotation = root.rotation * Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * scale;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (solid)
                {
                    var b = Util.Bounds(g); var bc = g.AddComponent<BoxCollider>();
                    bc.center = g.transform.InverseTransformPoint(b.center);
                    bc.size = new Vector3(b.size.x, b.size.y, b.size.z) / scale * 0.94f;
                }
                return g;
            }

            Interactable Module(string asset, float x, float z, string doorName, string label, out Vector3 outside)
            {
                var module = ModelRoom.Place(asset, root, new Vector3(x, 0, z), -90);
                var pos = module.transform.position;
                module.transform.position = G(pos.x, pos.z);
                ModelRoom.AddColliders(module);
                var door = ModelRoom.Part(module, doorName);
                var approach = door.position + root.forward * 3f;
                outside = G(approach.x, approach.z, 0.1f);
                var use = Interactable.Add(door.gameObject, "Go into", label, null);
                use.Range = 5f;
                return use;
            }

            // The habitat and the weather lab now live INSIDE the shelter (one buried home: less time in the suit,
            // safe from radiation and meteorites). Only the plantation stays out here, and it is buried under soil too.
            BuryPlantation(root);
            if (Game.ExploreBase)
            {   // the separate "explore the base" mode keeps the old walk-in habitat and weather lab
                HabitatDoor = Module("01_Habitat_Exterior", 0, 0, "03 | Airlock", "HABITAT", out HabitatOutside);
                WeatherDoor = Module("02_Weather_Lab_Exterior", -18, -2, "Airlock |", "WEATHER LAB", out WeatherOutside);
            }

            // 5. SOLAR FIELD (power for the base)
            GameObject panel = null; SolarField.Clear();
            for (int row = 0; row < 2; row++)        // 2 rows of 4, with a 3 m aisle between the rows to walk and brush
                for (int i = 0; i < 4; i++)
                {
                    var p = Kit("Q_SolarPanel_Ground", 6 + i * 3.1f, -13.5f - row * 6.8f, 0, 2.2f);
                    if (!panel) panel = p;
                    if (p) SolarField.Add(p);
                }
            // one big rock at the far edge (the rocks next to the plantation were removed: they blocked the view)
            // no giant rock here any more (players asked)

            // what each building does (press E)

            if (panel) SolarInfo(panel);

            // big floating names + NOVA's guided tour stops
            BaseStops.Clear();
            void Stop(Vector3 local, string name, string what, string line, Color c)
            {
                var w = root.TransformPoint(local); w.y = MarsTerrain.H(w.x, w.z) + local.y;
                Label(Root.transform, w, name, what, c);
                BaseStops.Add((w, line));
            }
            Stop(new Vector3(20, 6f, -3), "PLANTATION", "under 2 m of soil: grow potatoes", "The PLANTATION is buried under Mars soil, which blocks radiation. Pink LED lamps inside give the plants light.", HC.Green);
            Stop(new Vector3(11, 6, -17), "SOLAR PANELS", "power from the Sun", "SOLAR PANELS make our power. Mars gets only about half the sunlight Earth gets, so we need a lot of them.", HC.Amber);
            var title = World3DText(root, new Vector3(0, 24, 0), "MARS BASE", 16, new Color(1f, 0.8f, 0.35f));
            title.gameObject.AddComponent<Billboard>();
        }

        static void BuryPlantation(Transform baseRoot)
        {
            var greenhouse = new GameObject("Plantation exterior").transform;
            greenhouse.SetParent(baseRoot, false);
            var site = baseRoot.TransformPoint(new Vector3(20, 0, -3));
            greenhouse.position = G(site.x, site.z);
            PlantationExterior.Build(greenhouse);
        }

        public static Interactable HabitatDoor, WeatherDoor; public static Vector3 HabitatOutside, WeatherOutside;
        public static ModelRoom HabitatRoom, WeatherRoom;
        public static Interactable Bunk, Kitchen, Locker, NavComputer, WeatherComputer, Racks;
        /// <summary>All 4 beds in the shelter (bottom and top of both bunk beds): you can sleep in any of them.</summary>
        public static readonly List<Interactable> Bunks = new List<Interactable>();
        public static GameObject[] LockerSuits; public static Transform[] CabinetDoors;
        /// <summary>Swing the suit cabinet's glass doors open (or shut).</summary>
        public static System.Collections.IEnumerator CabinetOpen(bool open, float d = 0.7f)
        {
            if (CabinetDoors == null) yield break;
            Sfx.Play(open ? "whoosh" : "thud", 0.35f, open ? 1.4f : 1.2f);
            float a0 = CabinetDoors[0].localEulerAngles.y; a0 = a0 > 180 ? a0 - 360 : a0; float a1 = open ? 105 : 0;
            for (float t = 0; t < 1; t += Time.deltaTime / d)
            {
                float a = Mathf.Lerp(Mathf.Abs(a0), a1, Tween.EaseInOut(t));
                CabinetDoors[0].localRotation = Quaternion.Euler(0, -a, 0); CabinetDoors[1].localRotation = Quaternion.Euler(0, a, 0);
                yield return null;
            }
            CabinetDoors[0].localRotation = Quaternion.Euler(0, -a1, 0); CabinetDoors[1].localRotation = Quaternion.Euler(0, a1, 0);
        }

        /// <summary>The walk-in HABITAT and WEATHER LAB rooms, made from the team's Tripo interiors (Assets/Paid).
        /// Press-E zones sit on the model's furniture (positions measured from the model's height map).</summary>
        static void BuildRooms()
        {
            HabitatRoom = ModelRoom.Build("06_Habitat_Interior", new Vector3(0, -260, 0), 10, 5);
            Bunk = HabitatRoom.UsePart("Double bunk -", "Sleep in", "your bunk bed (1 sol passes)");
            Kitchen = HabitatRoom.UsePart("Galley", "Eat & drink at", "the kitchen");
            Locker = HabitatRoom.UsePart("EVA locker", "Put on", "SPACESUIT");
            // real 3D astronaut suits in a clean open cabinet (the model has locker + simple suits as ONE piece:
            // we hide its look but keep it as the press-E spot, and build the cabinet around the real NASA suit models)
            if (R.Model("Astronaut"))
            {
                var lockerT = Locker.transform; var sb = Util.Bounds(lockerT.gameObject);
                foreach (var rr in lockerT.GetComponentsInChildren<Renderer>()) rr.enabled = false;
                // a cabinet is wide and shallow: its front is along the SHORT side, toward the open room
                var toRoom = HabitatRoom.Room.transform.position - sb.center; toRoom.y = 0;
                bool alongX = sb.size.x < sb.size.z;
                var face = alongX ? new Vector3(Mathf.Sign(toRoom.x == 0 ? 1 : toRoom.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(toRoom.z == 0 ? 1 : toRoom.z));
                {   // check: the front must open into free space (not a wall); else turn around
                    Physics.SyncTransforms(); var from = sb.center + Vector3.up * 0.3f;
                    float fwdFree = Physics.Raycast(from + face * (Mathf.Abs(Vector3.Dot(sb.extents, face)) + 0.05f), face, out var hf, 3f) ? hf.distance : 3f;
                    float backFree = Physics.Raycast(from - face * (Mathf.Abs(Vector3.Dot(sb.extents, face)) + 0.05f), -face, out var hb, 3f) ? hb.distance : 3f;
                    if (backFree > fwdFree + 0.3f) face = -face;
                }
                float yaw = Quaternion.LookRotation(face).eulerAngles.y;
                var side = Quaternion.Euler(0, 90, 0) * face;
                float w = Mathf.Abs(Vector3.Dot(sb.size, new Vector3(Mathf.Abs(side.x), 0, Mathf.Abs(side.z)))), dp = Mathf.Abs(Vector3.Dot(sb.size, new Vector3(Mathf.Abs(face.x), 0, Mathf.Abs(face.z)))), h = sb.size.y;
                var cab = new GameObject("SuitCabinet").transform; cab.SetParent(HabitatRoom.Room.transform, true);
                cab.position = new Vector3(sb.center.x, sb.min.y, sb.center.z); cab.rotation = Quaternion.Euler(0, yaw, 0);
                var wood = R.Lit(new Color(0.86f, 0.87f, 0.89f), 0.35f); var dark = R.Lit(new Color(0.18f, 0.2f, 0.23f), 0.3f);
                ProcMesh.Prim(PrimitiveType.Cube, "Back", cab, new Vector3(0, h / 2, -dp / 2 + 0.03f), new Vector3(w, h, 0.06f), dark, null, false);
                foreach (int sd in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cube, "Side", cab, new Vector3(sd * (w / 2 - 0.03f), h / 2, 0), new Vector3(0.06f, h, dp), wood, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Top", cab, new Vector3(0, h - 0.03f, 0), new Vector3(w, 0.06f, dp), wood, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Floor", cab, new Vector3(0, 0.04f, 0), new Vector3(w, 0.08f, dp), dark, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Light", cab, new Vector3(0, h - 0.08f, 0.1f), new Vector3(w * 0.8f, 0.03f, 0.08f), R.Emissive(Color.white, new Color(1.6f, 1.6f, 1.5f)), null, false);
                LockerSuits = new GameObject[2];
                for (int i = 0; i < 2; i++)
                {   // two spacesuits hanging relaxed, arms down (Jungle Jim astronaut model)
                    var at = cab.TransformPoint(new Vector3((i == 0 ? -1 : 1) * w * 0.23f, 0.08f, -0.05f));
                    LockerSuits[i] = AstroRig.Spawn(at, yaw, Mathf.Min(h * 0.86f, 1.8f), cab, true); // empty suits: no breathing
                }
                // glass doors on hinges: they swing open when you take a suit
                var glass = R.Holo(new Color(0.65f, 0.85f, 1f), 0.35f, 0.07f);
                CabinetDoors = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    int sd = i == 0 ? -1 : 1;
                    var hinge = new GameObject(i == 0 ? "HingeL" : "HingeR").transform; hinge.SetParent(cab, false);
                    hinge.localPosition = new Vector3(sd * (w / 2 - 0.03f), 0, dp / 2 + 0.02f);
                    float dw = w / 2 - 0.04f;
                    ProcMesh.Prim(PrimitiveType.Cube, "Pane", hinge, new Vector3(-sd * dw / 2, h / 2, 0), new Vector3(dw - 0.06f, h - 0.16f, 0.015f), glass, null, false);
                    foreach (var (pos, size) in new[] { (new Vector3(-sd * dw / 2, 0.06f, 0), new Vector3(dw, 0.05f, 0.04f)), (new Vector3(-sd * dw / 2, h - 0.08f, 0), new Vector3(dw, 0.05f, 0.04f)),
                                                        (new Vector3(-sd * 0.02f, h / 2, 0), new Vector3(0.05f, h - 0.1f, 0.04f)), (new Vector3(-sd * (dw - 0.02f), h / 2, 0), new Vector3(0.05f, h - 0.1f, 0.04f)) })
                        ProcMesh.Prim(PrimitiveType.Cube, "Frame", hinge, pos, size, wood, null, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Handle", hinge, new Vector3(-sd * (dw - 0.08f), h * 0.5f, 0.04f), new Vector3(0.03f, 0.3f, 0.03f), dark, null, false);
                    CabinetDoors[i] = hinge;
                }
            }
            NavComputer = HabitatRoom.UsePart("Crew workstation", "Use", "NAVIGATION COMPUTER (Earth & Mars)");
            HabitatRoom.Room.SetActive(false);

            WeatherRoom = ModelRoom.Build("07_Weather_Lab_Interior", new Vector3(0, -340, 0), 7, 4);
            WeatherComputer = WeatherRoom.UsePart("Forecast bench", "Use", "WEATHER COMPUTER (real NASA data)");
            Racks = WeatherRoom.UsePart("Instrumentation rack 1", "Read", "the instrument racks");
            EarthLink(ModelRoom.Part(WeatherRoom.Room, "Instrumentation rack 2").gameObject);
            WeatherRoom.Room.SetActive(false);
        }

        public static Interactable GreenhouseDoor; public static Transform GreenhouseDoorPanel; public static Vector3 GreenhouseOutside; public static float GreenhouseOutsideYaw;

        /// <summary>Big floating names over the main places, so kids always know where they are.</summary>
        static void PlaceLabels()
        {
            Label(Root.transform, Bunker.TransformPoint(new Vector3(0, 7.5f, -1.5f)), "YOUR SHELTER", "underground: safe from space rays", HC.Green);
            if (TheRover) Label(TheRover.transform, TheRover.transform.position + Vector3.up * 4.5f, "ROVER", "press E to drive", HC.Amber);
            if (!Game.ExploreBase) Label(Root.transform, Pad.position + Vector3.up * 28f, "LAUNCH PAD", "build your new rocket here", HC.Amber);
            Label(Root.transform, G(CrashXZ, 14f), "OUR LANDER", Game.ExploreBase ? "cargo ramp / expedition case" : "mission cargo", HC.Red);
        }

        /// <summary>Points NOVA shows on the base tour: where to look + what NOVA says.</summary>
        public static readonly List<(Vector3 pos, string line)> BaseStops = new List<(Vector3, string)>();

        /// <summary>A big floating name (and a short "what it is") above a place. Always faces you; only shows when you are near.</summary>
        public static void Label(Transform parent, Vector3 world, string name, string what, Color c)
        {
            var g = new GameObject("Label_" + name); g.transform.SetParent(parent, true); g.transform.position = world;
            var t = World3DText(g.transform, Vector3.zero, name, 11, c); t.fontStyle = TMPro.FontStyles.Bold;
            t.outlineWidth = 0.25f; t.outlineColor = new Color32(0, 0, 0, 200);
            var s2 = World3DText(g.transform, new Vector3(0, -1.9f, 0), what, 7, Color.white);
            s2.outlineWidth = 0.25f; s2.outlineColor = new Color32(0, 0, 0, 200);
            g.AddComponent<Billboard>(); g.AddComponent<NearOnly>();
        }

        /// <summary>Farm: plant potatoes, wait, eat (plants make food AND oxygen; astronauts must grow their own food).</summary>
        static void BaseFarm(GameObject zone, string label)
        {
            bool planted = false; float ready = 0;
            Interactable use = null;
            use = Interactable.Add(zone, "Plant potatoes in", label, () =>
            {
                var suit = Game.Suit; var hud = Game.Hud;
                if (!planted)
                {
                    planted = true; ready = Time.time + 20; use.Verb = "Eat from";
                    if (hud) hud.Toast("POTATOES PLANTED!", "Plants make FOOD and OXYGEN. On Mars, astronauts must grow their own food. Come back in 20 seconds!", "food", HC.Green);
                    AstroPass.Award("farm", "Mars farmer", 1);
                }
                else if (Time.time >= ready)
                {
                    if (suit) suit.Eat(25); ready = Time.time + 60;
                    if (hud) hud.Toast("YUM! FRESH POTATOES", "Food gives you energy. Life support +25", "food", HC.Green);
                }
                else if (hud) hud.Toast("STILL GROWING…", $"Plants need time. Ready in {Mathf.CeilToInt(ready - Time.time)} seconds!", "food", HC.Amber);
            });
            use.Range = 6f;
        }

        /// <summary>Weather station: the REAL Mars weather measured by NASA's InSight lander.</summary>
        static void WeatherStation(GameObject zone)
        {
            var use = Interactable.Add(zone, "Check", "Weather station", () =>
            {
                var api = NasaApi.I; var hud = Game.Hud; if (!api || !hud) return;
                var w = api.LastSol;
                hud.Toast("MARS WEATHER (NASA InSight)", $"Night {w.tempMinC:0} °C, day {w.tempMaxC:0} °C. Air pressure {w.pressurePa:0} Pa: less than 1% of Earth's!", "sun", HC.Amber);
                hud.Say($"Real Mars weather from NASA's InSight lander, sol {w.sol}!", 6);
                AstroPass.Award("weather", "Weather watcher", 1);
            });
            use.Range = 6f;
        }

        /// <summary>Habitat dome: a safe room with fresh air.</summary>
        static void Habitat(GameObject zone)
        {
            float next = 0;
            var use = Interactable.Add(zone, "Rest in", "Habitat dome", () =>
            {
                var suit = Game.Suit; var hud = Game.Hud;
                if (Time.time < next) { if (hud) hud.Toast("THE AIR IS REFILLING", "Come back in a minute.", "air", HC.Amber); return; }
                next = Time.time + 60; if (suit) suit.Drink(30);
                if (hud) hud.Toast("FRESH AIR!", "The habitat keeps air at the right pressure, like home. Life support +30", "air", HC.Cyan);
            });
            use.Range = 6f;
        }

        /// <summary>Solar field: explains why power is precious on Mars.</summary>
        public static Transform SolarPanel;
        public static readonly List<GameObject> SolarField = new List<GameObject>();
        /// <summary>Dust on one panel (true) or brushed clean (false).</summary>
        public static void DustPanel(GameObject g, bool dusty)
        {   // a layer of red dust on the glass, that a brush can wipe off bit by bit
            if (!g) return;
            if (dusty) PanelDust.Ensure(g).Fill(); else PanelDust.Remove(g);
        }

        // ------------------------------------------------------------------ JOBS: things to find and connect on the map
        public static readonly List<Interactable> ChainPieces = new List<Interactable>(), CableRolls = new List<Interactable>();
        public static Interactable Junction, ShelterSocket, FarmSocket, MineSocket, ChargerSocket;
        public static Vector3 JunctionPoint, ShelterSocketPoint, FarmSocketPoint, MineSocketPoint, ChargerSocketPoint;
        static readonly Vector2[] ChainSpots = { new Vector2(-40, -20), new Vector2(-55, -40), new Vector2(-32, -82), new Vector2(-62, -78), new Vector2(-12, -98), new Vector2(-72, -30) };
        static readonly Vector2[] RollSpots = { new Vector2(20, -12), new Vector2(42, -92), new Vector2(-6, -112), new Vector2(62, -60), new Vector2(-36, -4), new Vector2(18, 12), new Vector2(58, -8) };
        public static Vector3 SocketPoint(Interactable s) => s == ShelterSocket ? ShelterSocketPoint : s == MineSocket ? MineSocketPoint : s == ChargerSocket ? ChargerSocketPoint : FarmSocketPoint;

        /// <summary>A thing lying on the ground that you can find: a little light and a thin beam so it can be seen from far away.</summary>
        static Interactable Collectible(string name, string label, Vector2 xz, Color c, System.Action<Transform> mesh)
        {
            var g = new GameObject(name); g.transform.SetParent(Root.transform, false); g.transform.position = G(xz, 0.05f);
            mesh(g.transform);
            var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", g.transform, new Vector3(0, 12, 0), new Vector3(0.25f, 12, 0.25f), R.Holo(c, 1.1f, 0.18f, 1f), null, false);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 1.2f;
            l.type = LightType.Point; l.range = 5; l.intensity = 2.2f; l.color = c; l.shadows = LightShadows.None;
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(1.6f, 1.2f, 1.6f); bc.isTrigger = true;
            var it = Interactable.Add(g, "Pick up", label, null, 0, false); it.Range = 4f;
            g.SetActive(false);
            return it;
        }

        internal static void BuildRoverChargePad(Vector3 at, Vector3 cableStart)
        {
            // the story: the charger stands next to our OLD LANDER, and its cable comes from the lander's solar wings
            bool byLander = LanderPower.I && !Game.ExploreBase;
            if (byLander) { cableStart = LanderPower.I.OutletPoint; at = LanderPower.I.PadWant; }
            // the ROVER CHARGING PAD: at the base's left-back corner beside the solar field, its own cable from the junction box.
            // Fallback: open, flat ground near the junction box: nothing built within 8 m, away from the shelter path and the launch pad
            Physics.SyncTransforms();
            // the pad is 6 m wide: the WHOLE square must be flat, or one corner sinks into the sand. Pick the flattest free spot
            // (nearest first when they are equally flat) and set the pad on the HIGHEST point under it, so no edge goes under the ground.
            Vector3 padAt = Vector3.zero; bool found = false; float bestSpread = 0.12f;
            // FIRST CHOICE: right at the MARS BASE, on its LEFT-BACK corner (as you look at the base from the shelter),
            // beside the solar field: a short cable from the junction box and easy to find again.
            if (MarsBase && !Game.ExploreBase)
            {
                var want = byLander ? G(at.x, at.z) : MarsBase.TransformPoint(new Vector3(25f, 0, -19f));
                float best = float.MaxValue;
                for (float rad = 0; rad <= 14; rad += 2)
                    for (int k = 0; k < (rad == 0 ? 1 : 16); k++)
                    {
                        float a = k * Mathf.PI * 2 / 16; var q = want + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad; q = G(q.x, q.z);
                        if (MarsTerrain.Normal(q.x, q.z).y < 0.97f) continue;
                        float lo = float.MaxValue, hi = float.MinValue;
                        for (int sx = -2; sx <= 2; sx++) for (int sz = -2; sz <= 2; sz++)
                        { float h = MarsTerrain.H(q.x + sx * 1.6f, q.z + sz * 1.6f); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                        if (hi - lo > 0.6f) continue;
                        bool blocked = false;
                        foreach (var col in Physics.OverlapSphere(q + Vector3.up * 1.5f, 5f, ~0, QueryTriggerInteraction.Ignore)) if (!(col is TerrainCollider)) { blocked = true; break; }
                        if (blocked) continue;
                        float score = (hi - lo) * 4f + rad * 0.05f;
                        if (score < best) { best = score; padAt = new Vector3(q.x, hi, q.z); found = true; }
                    }
            }
            if (!found)
            for (float rad = 12; rad <= 52; rad += 4)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI * 2 / 24; var q = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad; q = G(q.x, q.z);
                    if (Avoid(new Vector2(q.x, q.z), 6)) continue;
                    if (MarsTerrain.Normal(q.x, q.z).y < 0.985f) continue;
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int sx = -2; sx <= 2; sx++) for (int sz = -2; sz <= 2; sz++)
                    { float h = MarsTerrain.H(q.x + sx * 1.6f, q.z + sz * 1.6f); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                    float spread = hi - lo + rad * 0.0015f; // a little closer wins a tie
                    if (spread >= bestSpread) continue;
                    bool blocked = false;
                    foreach (var col in Physics.OverlapSphere(q + Vector3.up * 1.5f, 8f, ~0, QueryTriggerInteraction.Ignore)) if (!(col is TerrainCollider)) { blocked = true; break; }
                    if (blocked) continue;
                    padAt = new Vector3(q.x, hi, q.z); found = true; bestSpread = spread;
                }
            if (!found) { padAt = at + Vector3.Cross(Vector3.up, new Vector3(BunkerXZ.x - at.x, 0, BunkerXZ.y - at.z).normalized) * 14f; padAt = G(padAt.x, padAt.z); }
            var padFwd = new Vector3(cableStart.x - padAt.x, 0, cableStart.z - padAt.z).normalized; // the pad points at where its cable comes from
            ChargePad.Build(padAt, Vector3.Cross(Vector3.up, padFwd), cableStart, Root.transform);
            // the MOXIE and water machines must not stand next to the charger: move a machine that is too close to the nearest free spot
            var lander = LanderPower.I ? LanderPower.I.transform.position : G(CrashXZ.x, CrashXZ.y);
            foreach (var cr in new[] { MoxieCrate, WaterCrate })
            {
                if (!cr) continue;
                var c0 = cr.transform.position; if (Flat(c0 - padAt) >= 12f) continue;
                Vector3 bestAt = c0; float bestD = float.MaxValue;
                for (float rad = 12f; rad <= 24f; rad += 3f)
                    for (int k = 0; k < 24; k++)
                    {
                        float a = k * Mathf.PI * 2 / 24; var q = padAt + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad; q = G(q.x, q.z);
                        if (Flat(q - lander) < 9f || SegDist(q, padAt, cableStart) < 4f || MarsTerrain.Normal(q.x, q.z).y < 0.96f) continue;
                        var other = cr == MoxieCrate ? WaterCrate : MoxieCrate; if (other && Flat(q - other.transform.position) < 5f) continue;
                        float d = Flat(q - c0); if (d < bestD) { bestD = d; bestAt = q; }
                    }
                cr.transform.position = bestAt;
                Debug.Log($"[World] {cr.Label} moved away from the rover charger: {Flat(bestAt - padAt):F1} m from it");
            }
        }
        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static float SegDist(Vector3 p, Vector3 a, Vector3 b) { p.y = a.y = b.y = 0; var ab = b - a; float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0; return Vector3.Distance(p, a + ab * t); }

        static void BuildJobs()
        {
            ChainPieces.Clear(); CableRolls.Clear();
            var rnd = new System.Random();
            List<Vector2> Pick(Vector2[] spots, int n) { var l = new List<Vector2>(spots); for (int i = l.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } return l.GetRange(0, n); }
            var steel = R.Lit(new Color(0.5f, 0.5f, 0.52f), 0.6f, 0.9f);
            // 3 pieces of the broken winch chain, somewhere between the shelter and the ice mine
            foreach (var xz in Pick(ChainSpots, 3))
                ChainPieces.Add(Collectible("ChainPiece", "a piece of the WINCH CHAIN", xz, new Color(0.75f, 0.85f, 1f), t =>
                {
                    for (int k = 0; k < 6; k++)
                        ProcMesh.Prim(PrimitiveType.Cylinder, "Link", t, new Vector3(k * 0.13f - 0.32f, 0.05f, Mathf.Sin(k) * 0.05f), new Vector3(0.11f, 0.008f, 0.17f), steel, new Vector3(0, k % 2 == 0 ? 0 : 90, k % 2 == 0 ? 0 : 90), false);
                }));
            // 5 rolls of power cable, scattered on the map (shelter 2, plantation 1, ice mine 1, rover charger 1)
            var cableMat = R.Lit(new Color(0.1f, 0.1f, 0.11f), 0.3f);
            var rollXZ = Pick(RollSpots, 5); rollXZ.Sort((a, b) => Vector2.Distance(a, BunkerXZ).CompareTo(Vector2.Distance(b, BunkerXZ))); // nearest first: mission 2 uses the 2 nearest
            foreach (var xz in rollXZ)
                CableRolls.Add(Collectible("CableRoll", "a roll of POWER CABLE", xz, new Color(1f, 0.6f, 0.2f), t =>
                {
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Drum", t, new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.25f, 0.7f), cableMat, new Vector3(90, 0, 0), false);
                    foreach (int sd in new[] { -1, 1 }) ProcMesh.Prim(PrimitiveType.Cylinder, "Flange", t, new Vector3(0, 0.35f, sd * 0.27f), new Vector3(0.85f, 0.02f, 0.85f), R.Orange, new Vector3(90, 0, 0), false);
                }));
            // the JUNCTION BOX at the solar field: every cable starts here
            if (SolarField.Count > 0)
            {
                var b = Util.Bounds(SolarField[0]); foreach (var p in SolarField) if (p) b.Encapsulate(Util.Bounds(p));
                var toShelter = new Vector3(BunkerXZ.x - b.center.x, 0, BunkerXZ.y - b.center.z).normalized;
                var at = b.center + toShelter * (Mathf.Max(b.extents.x, b.extents.z) + 2.5f); at = G(at.x, at.z);
                var box = new GameObject("JunctionBox").transform; box.SetParent(Root.transform, false); box.position = at; box.rotation = Quaternion.LookRotation(toShelter);
                ProcMesh.Prim(PrimitiveType.Cube, "Box", box, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 1.2f, 0.5f), R.Panel);
                ProcMesh.Prim(PrimitiveType.Cube, "Stripe", box, new Vector3(0, 1.0f, 0.26f), new Vector3(0.9f, 0.1f, 0.02f), R.Orange, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "Bolt", box, new Vector3(0, 0.65f, 0.26f), new Vector3(0.25f, 0.3f, 0.02f), R.Emissive(Color.black, new Color(2.5f, 1.8f, 0.2f)), null, false);
                JunctionPoint = box.TransformPoint(new Vector3(0, 0.2f, 0.4f));
                Junction = Interactable.Add(box.gameObject, "Connect a cable to", "the SOLAR JUNCTION BOX", null); Junction.Range = 3.5f;
                Label(Root.transform, at + Vector3.up * 3.2f, "JUNCTION BOX", "cables start here", new Color(1f, 0.8f, 0.3f));
                BuildRoverChargePad(at, JunctionPoint);
            }
            // POWER SOCKETS: on the shelter's airlock and next to the plantation door
            Interactable Socket(Vector3 pos, Quaternion rot, string label, out Vector3 point)
            {
                var s = new GameObject("PowerSocket").transform; s.SetParent(Root.transform, false); s.position = pos; s.rotation = rot;
                ProcMesh.Prim(PrimitiveType.Cube, "Plate", s, new Vector3(0, 0.75f, 0), new Vector3(0.5f, 0.6f, 0.15f), R.Panel);
                ProcMesh.Prim(PrimitiveType.Cylinder, "Plug", s, new Vector3(0, 0.75f, 0.09f), new Vector3(0.22f, 0.03f, 0.22f), R.Orange, new Vector3(90, 0, 0), false);
                ProcMesh.Prim(PrimitiveType.Cube, "Post", s, new Vector3(0, 0.35f, -0.05f), new Vector3(0.12f, 0.7f, 0.12f), R.HullDark, null, false);
                var lamp = ProcMesh.Prim(PrimitiveType.Sphere, "Lamp", s, new Vector3(0, 1.15f, 0), Vector3.one * 0.12f, R.Emissive(Color.black, new Color(3f, 0.4f, 0.2f)), null, false);
                lamp.name = "SocketLamp";
                point = s.TransformPoint(new Vector3(0, 0.75f, 0.15f));
                var it = Interactable.Add(s.gameObject, "Plug the cable into", label, null); it.Range = 3.5f;
                return it;
            }
            var lockT = Bunker.Find("Airlock");
            var sp = lockT.TransformPoint(new Vector3(3.0f, 0, 6.0f)); sp = G(sp.x, sp.z); // in front of the mound (it reaches 1.4 m out from the doors)
            ShelterSocket = Socket(sp, Quaternion.LookRotation(lockT.forward), "the SHELTER POWER SOCKET", out ShelterSocketPoint);
            // the ICE MINE socket, next to the winch: it powers the automatic ice drill down below
            if (MineEntrance)
            {
                var mp = MineEntrance.TransformPoint(new Vector3(4.3f, 0, 1.8f)); mp = G(mp.x, mp.z);
                MineSocket = Socket(mp, Quaternion.LookRotation(MineEntrance.forward), "the ICE MINE SOCKET (power for the auto drill)", out MineSocketPoint);
            }
            // the ROVER CHARGER socket, beside the charger cable holder: the charger works only with power from the panels
            if (ChargePad.I)
            {
                var cpT = ChargePad.I.transform; var cpp = cpT.TransformPoint(new Vector3(-3.1f, 0, 3.6f)); cpp = G(cpp.x, cpp.z);
                ChargerSocket = Socket(cpp, Quaternion.LookRotation(-cpT.right), "the ROVER CHARGER SOCKET", out ChargerSocketPoint);
            }
            // a big sign over every socket, so kids can see from far away where each cable goes
            foreach (var (sock, name) in new[] { (ShelterSocket, "SHELTER POWER"), (FarmSocket, "PLANTATION POWER"), (MineSocket, "ICE MINE POWER"), (ChargerSocket, "ROVER CHARGER POWER") })
            {
                if (!sock) continue;
                var sign = World3DText(Root.transform, sock.transform.position + Vector3.up * 2.3f, name + "\n<size=60%>plug the cable in here</size>", 3.2f, new Color(1f, 0.78f, 0.3f));
                sign.gameObject.AddComponent<Billboard>();
            }

        }

        /// <summary>A plugged socket shows a green lamp.</summary>
        public static void SocketOn(Interactable socket)
        {
            if (!socket) return;
            var lamp = socket.transform.Find("SocketLamp"); if (lamp) lamp.GetComponent<Renderer>().sharedMaterial = R.Emissive(Color.black, new Color(0.3f, 3f, 0.6f));
        }
        /// <summary>Red Mars dust on all the solar panels (true), or all clean (false).</summary>
        public static void DustPanels(bool dusty) { foreach (var g in SolarField) DustPanel(g, dusty); }
        static void SolarInfo(GameObject panel)
        {
            if (!panel) return;
            SolarPanel = panel.transform;
            // the solar panels open the NIGHT POWER PLANNER (power budget mission)
            var i = Interactable.Add(panel, "Plan the night power at", "SOLAR PANELS", () => { if (Computers.I) Computers.I.OpenPower(); });
            i.Range = 5f;
        }


        // ------------------------------------------------------------------
        static void BuildInterior()
        {
            Interior = new GameObject("BunkerInterior");
            var t = Interior.transform; t.position = InteriorOrigin;
            float W = 15, D = 10, Hh = 3.6f; // bigger: the shelter is the whole home now (beds, kitchen, weather, radio)
            var shellWall = R.Lit(new Color(0.34f, 0.36f, 0.39f), 0.35f, 0.45f); // dark metal walls and ceiling: a real underground shelter, not a bright office
            var shell = ModelRoom.Place("09_Storm_Shelter_Interior", t, Vector3.zero);
            shell.transform.localScale = new Vector3(W / 8f, Hh / 2f, D / 5f);
            ModelRoom.Part(shell, "Centered short-wall").gameObject.SetActive(false);
            // solid walls just behind the model walls: no gaps where you could see the outside (behind the bunks)
            foreach (var (pos, size) in new[] { (new Vector3(-W / 2 - 0.12f, Hh / 2, 0), new Vector3(0.14f, Hh + 0.4f, D + 0.4f)), (new Vector3(W / 2 + 0.12f, Hh / 2, 0), new Vector3(0.14f, Hh + 0.4f, D + 0.4f)),
                                                (new Vector3(0, Hh / 2, D / 2 + 0.12f), new Vector3(W + 0.4f, Hh + 0.4f, 0.14f)) })
                ProcMesh.Prim(PrimitiveType.Cube, "BackWall", t, pos, size, shellWall);

            // Reposition the pack's equipment at the shelter mission stations.
            GameObject Equipment(string name, Transform parent, Vector3 floor, float yaw = 0)
            {
                var part = ModelRoom.Part(shell, name);
                float halfHeight = part.localPosition.y;
                part.SetParent(parent, false);
                part.localRotation = Quaternion.Euler(0, yaw, 0);
                part.localPosition = floor + Vector3.up * halfHeight;
                ModelRoom.AddColliders(part.gameObject);
                return part.gameObject;
            }

            var bunk = Equipment("Double bunk -", t, new Vector3(-W / 2 + 0.7f, 0, 2.2f), 90);
            var bunk2 = Equipment("Double bunk 1", t, new Vector3(-W / 2 + 0.7f, 0, 0), 90);
            var prov = Equipment("Emergency provisions", t, new Vector3(-W / 2 + 0.3f, 0, -3.1f));
            if (!Game.ExploreBase) { Provisions = Interactable.Add(prov, "Take a food pouch from", "the EARTH FOOD SHELF", null); Provisions.Range = 3f; }
            // Leave a real opening behind the cabin hatch, with a lit view of the pressure lock.
            ModelRoom.Part(shell,"Starboard | removable").gameObject.SetActive(false);
            void CabinPanel(string name,float x,float y,float z,float w,float h,float d,Material m) =>
                ProcMesh.Prim(PrimitiveType.Cube,name,t,new Vector3(x,y,z),new Vector3(w,h,d),m);
            float end=-D/2;
            // the end wall, with the doorway at x -4.05 .. -2.35
            CabinPanel("Port bulkhead",(-W/2-4.05f)/2,Hh/2,end,W/2-4.05f,Hh,.14f,shellWall);
            CabinPanel("Service bulkhead",(W/2-2.35f)/2,Hh/2,end,W/2+2.35f,Hh,.14f,shellWall);
            CabinPanel("Hatch lintel",-3.2f,2.98f,end,1.65f,1.24f,.14f,shellWall);
            CabinPanel("Return passage deck",-3.2f,-.07f,end-1.25f,1.8f,.14f,2.5f,R.Floor);
            CabinPanel("Return passage roof",-3.2f,2.55f,end-1.25f,1.8f,.14f,2.5f,shellWall);
            foreach(int side in new[]{-1,1}){
                CabinPanel("Return passage lining",-3.2f+side*.85f,1.25f,end-1.25f,.12f,2.5f,2.5f,shellWall);
                CabinPanel("Return guide lamp",-3.2f+side*.77f,.65f,end-1.25f,.04f,.07f,2.3f,R.CyanGlow);
            }
            DoorPanel(t,new Vector3(-3.2f,1.25f,end-2.4f),new Vector3(1.72f,2.5f,.12f));
            // Static walls and floor coincide with the imported deck, including its corner posts.
            foreach (var prefix in new[] { "Deck", "Port | removable", "Near |", "Door end" })
                ModelRoom.AddColliders(ModelRoom.Part(shell, prefix).gameObject);
            ProcMesh.Prim(PrimitiveType.Cube, "Ceiling", t, new Vector3(0, Hh + 0.1f, 0), new Vector3(W, 0.2f, D), shellWall);
            for (int i = -3; i <= 3; i++)
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Rib", t, new Vector3(i * 2.3f, Hh - 0.05f, 0), new Vector3(0.25f, 0.18f, D), R.HullDark, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "RibN", t, new Vector3(i * 2.3f, Hh / 2, D / 2 - 0.12f), new Vector3(0.25f, Hh, 0.08f), R.HullDark, null, false);
            }
            ProcMesh.Prim(PrimitiveType.Cube, "FloorStripe", t, new Vector3(0, 0.005f, 0), new Vector3(W - 1, 0.01f, 0.25f), R.Orange, null, false);

            // ---- LIGHTS: bright and warm once the power is on (the power-up mission turns them on) ----
            powerLights.Clear(); powerGlows.Clear(); InteriorLights.Clear();
            var strip = R.Emissive(Color.black, new Color(2.2f, 2.3f, 2.5f)); Glow(strip);
            for (int i = -1; i <= 1; i += 2)
            {
                ProcMesh.Prim(PrimitiveType.Cube, "Strip", t, new Vector3(i * 1.1f, Hh - 0.02f, 0), new Vector3(0.12f, 0.03f, D - 1), strip, null, false);
            }
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(i * 4.6f, Hh - 0.5f, k * 2.4f);
                    l.type = LightType.Point; l.range = 11; l.intensity = 3.2f; l.color = new Color(1f, 0.96f, 0.9f); l.shadows = LightShadows.None;
                    InteriorLights.Add(l); powerLights.Add((l, l.intensity));
                }
            // wall lamps (one per wall)
            // dim orange emergency light: all you have while the power is off
            emergency = new GameObject("Emergency").AddComponent<Light>(); emergency.transform.SetParent(t, false); emergency.transform.localPosition = new Vector3(-2f, Hh - 0.4f, 1.5f);
            emergency.type = LightType.Point; emergency.range = 12; emergency.intensity = 0; emergency.color = new Color(1f, 0.55f, 0.25f); emergency.shadows = LightShadows.None;
            AlarmLight = new GameObject("Alarm").AddComponent<Light>(); AlarmLight.transform.SetParent(t, false); AlarmLight.transform.localPosition = new Vector3(0, Hh - 0.3f, -2);
            AlarmLight.type = LightType.Point; AlarmLight.range = 12; AlarmLight.intensity = 0; AlarmLight.color = new Color(1f, 0.15f, 0.08f);
            AlarmLight.gameObject.AddComponent<Blink>().Rate = 1.2f;

            // ---- POWER CORNER (north wall): battery + cable reel + main switch ----
            var bat = Equipment("Battery drawers", t, new Vector3(-3.0f, 0, D / 2 - 0.45f));
            Glow(bat);
            BatteryPlug = Interactable.Add(bat, "Plug in", "Battery (stores solar power)", null); BatteryPlug.enabled = false;
            var sw = new GameObject("MainSwitch"); sw.transform.SetParent(t, false); sw.transform.localPosition = new Vector3(-1.4f, 0, D / 2 - 0.5f);
            ProcMesh.Prim(PrimitiveType.Cube, "Box", sw.transform, new Vector3(0, 0.9f, 0), new Vector3(1f, 1.8f, 0.6f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Lever", sw.transform, new Vector3(0, 1.2f, -0.35f), new Vector3(0.15f, 0.45f, 0.12f), R.Orange, null, false);
            Glow(sw);
            PowerSwitch = Interactable.Add(sw, "Hold E: turn on", "MAIN POWER SWITCH", null, 1.0f); PowerSwitch.enabled = false;
            // the cable appears when you plug it in
            Cable = ProcMesh.Prim(PrimitiveType.Cylinder, "Cable", t, new Vector3(-2.2f, 0.05f, D / 2 - 0.75f), new Vector3(0.07f, 0.8f, 0.07f), R.CyanGlow, new Vector3(0, 0, 90), false);
            Cable.SetActive(false);
            var powerSign = World3DText(t, new Vector3(-2.2f, 2.55f, D / 2 - 0.15f), "POWER", 2.6f, new Color(1f, 0.8f, 0.3f));
            powerSign.transform.localRotation = Quaternion.Euler(0, 0, 0);

            // ---- AIR FILTER (south wall): this is where the oxygen leak happens ----
            ProcMesh.Prim(PrimitiveType.Cube, "AirFilter", t, new Vector3(2.4f, 0.9f, -D / 2 + 0.55f), new Vector3(1.2f, 1.8f, 0.7f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cylinder, "AirPipeUp", t, new Vector3(2.4f, 2.7f, -D / 2 + 0.3f), new Vector3(0.22f, 0.9f, 0.22f), R.Hull);
            // the AIR PIPE across the front of the filter at eye height: this is the pipe that cracks (you can see it and reach it)
            float fz = -D / 2 + 0.98f;
            var pipe = ProcMesh.Prim(PrimitiveType.Cylinder, "AirPipe", t, new Vector3(2.4f, 1.45f, fz), new Vector3(0.14f, 0.62f, 0.14f), R.Lit(new Color(0.72f, 0.74f, 0.77f), 0.6f, 0.8f), new Vector3(0, 0, 90));
            foreach (float x in new[] { 1.85f, 2.95f })
            {   // the pipe bends back into the filter at both ends
                ProcMesh.Prim(PrimitiveType.Cylinder, "PipeElbow", t, new Vector3(x, 1.45f, fz - 0.06f), new Vector3(0.15f, 0.06f, 0.15f), R.HullDark, new Vector3(90, 0, 0), false);
            }
            foreach (float x in new[] { 2.15f, 2.65f }) ProcMesh.Prim(PrimitiveType.Cylinder, "Flange", t, new Vector3(x, 1.45f, fz), new Vector3(0.2f, 0.02f, 0.2f), R.HullDark, new Vector3(0, 0, 90), false);
            ProcMesh.Prim(PrimitiveType.Cube, "Crack", t, new Vector3(2.4f, 1.45f, fz + 0.066f), new Vector3(0.12f, 0.025f, 0.01f), R.Lit(new Color(0.05f, 0.05f, 0.06f)), new Vector3(0, 0, 18), false);
            var af = World3DText(t, new Vector3(2.4f, 2.0f, fz - 0.06f), "AIR FILTER", 1.6f, new Color(0.6f, 0.9f, 1f)); af.transform.localRotation = Quaternion.Euler(0, 180, 0);
            LeakPos = t.TransformPoint(new Vector3(2.4f, 1.45f, fz + 0.08f));
            LeakSteam = FX.Mist(LeakPos, t, new Color(0.95f, 0.97f, 1f, 1f));
            {   // a hard white JET of air from the crack, into the room (not a soft cloud up at the ceiling)
                var m = LeakSteam.main; m.playOnAwake = false; m.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 3.2f); m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f); m.maxParticles = 200;
                var e = LeakSteam.emission; e.rateOverTime = 120; var s = LeakSteam.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 14; s.radius = 0.02f;
                var col = LeakSteam.colorOverLifetime; col.enabled = true;
                var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0, 1) }); col.color = g;
                LeakSteam.transform.localRotation = Quaternion.Euler(-8, 0, 0); LeakSteam.Stop();
            }
            LeakValve = Interactable.Add(pipe, "Hold E: patch", "AIR LEAK", null, 1.5f); LeakValve.enabled = false;

            // exit: a CLOSED airlock door; Mars daylight shows behind it when it slides open
            ProcMesh.Prim(PrimitiveType.Cube, "ExitSign", t, new Vector3(-3.2f, 2.55f, -D / 2 + 0.15f), new Vector3(0.7f, 0.18f, 0.05f), R.Emissive(Color.black, new Color(0.3f, 2.2f, 0.9f)), null, false);
            ExitDoorPanel = DoorPanel(t, new Vector3(-3.2f, 1.18f, -D / 2 + 0.1f), new Vector3(1.7f, 2.4f, 0.1f)); // fills the whole doorway, slides shut behind you
            ExitDoor = Interactable.Add(ExitDoorPanel.gameObject, "Go outside", "Airlock", null);
            InteriorSpawn = t.TransformPoint(new Vector3(-3.2f, 0.05f, -D / 2 + 1.4f)); InteriorYaw = 0;

            // MOXIE station (east wall)
            var mox = new GameObject("MoxieStation").transform; mox.SetParent(t, false); mox.localPosition = new Vector3(W / 2 - 1f, 0, 1.6f); mox.localRotation = Quaternion.Euler(0, -90, 0);
            MoxieGhost = StationGhost(mox, holoCyan, "MOXIE");
            MoxieInstalled = new GameObject("Installed"); MoxieInstalled.transform.SetParent(mox, false);
            Equipment("Oxygen production", MoxieInstalled.transform, Vector3.zero);
            MoxieBubbles = FX.Mist(mox.TransformPoint(new Vector3(0, 2.0f, 0)), MoxieInstalled.transform, new Color(0.4f, 0.8f, 1f));
            MoxieInstalled.SetActive(false);
            MoxieSlot = Interactable.Add(MoxieGhost, "Install", "MOXIE here", null); MoxieSlot.enabled = false;

            // Water station (north-east)
            var wat = new GameObject("WaterStation").transform; wat.SetParent(t, false); wat.localPosition = new Vector3(W / 2 - 1f, 0, -1.6f); wat.localRotation = Quaternion.Euler(0, -90, 0);
            WaterGhost = StationGhost(wat, holoCyan, "WATER");
            WaterInstalled = new GameObject("Installed"); WaterInstalled.transform.SetParent(wat, false);
            var tap = Equipment("Two water purifiers", WaterInstalled.transform, Vector3.zero);
            WaterInstalled.SetActive(false);
            WaterSlot = Interactable.Add(WaterGhost, "Install", "Water machine here", null); WaterSlot.enabled = false;
            Tap = Interactable.Add(tap, "Drink", "Fresh Water", null);

            // SLEEP in any of the 4 beds: the bottom and the top bed of both bunk beds (look at the one you want and press E)
            Bunks.Clear();
            foreach (var bk in new[] { bunk, bunk2 })
            {
                if (!bk) continue;
                var bb = Util.Bounds(bk); float bh = bb.size.y;
                for (int lvl = 0; lvl < 2; lvl++)
                {
                    var spot = new GameObject(lvl == 0 ? "BunkLower" : "BunkUpper");
                    spot.transform.position = new Vector3(bb.center.x, bb.min.y + bh * (lvl == 0 ? 0.25f : 0.75f), bb.center.z);
                    spot.transform.SetParent(t, true);
                    var box = spot.AddComponent<BoxCollider>(); box.isTrigger = true;
                    var ls = spot.transform.lossyScale;
                    box.size = new Vector3((bb.size.x + 0.06f) / ls.x, bh * 0.5f / ls.y, (bb.size.z + 0.06f) / ls.z);
                    var it = Interactable.Add(spot, lvl == 0 ? "Lie down in" : "Climb up into", lvl == 0 ? "the BOTTOM bunk (1 sol passes)" : "the TOP bunk (1 sol passes)", null);
                    it.Range = 2.6f; Bunks.Add(it);
                }
            }
            Bed = Bunk = Bunks.Count > 0 ? Bunks[0] : Interactable.Add(bunk, "Lie down in", "your bunk bed (1 sol passes)", null);

            // data console with countdown
            var desk = new GameObject("DataConsole").transform; desk.SetParent(t, false); desk.localPosition = new Vector3(0.8f, 0, D / 2 - 0.8f);
            ProcMesh.Prim(PrimitiveType.Cube, "Desk", desk, new Vector3(0, 0.75f, 0), new Vector3(2.8f, 0.08f, 0.9f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Leg", desk, new Vector3(0, 0.37f, 0), new Vector3(2.6f, 0.74f, 0.1f), R.HullDark);
            var scr = ProcMesh.Prim(PrimitiveType.Cube, "Screen", desk, new Vector3(0, 1.75f, 0.35f), new Vector3(2.6f, 1.3f, 0.06f), R.Emissive(new Color(0.01f, 0.02f, 0.03f), new Color(0.02f, 0.08f, 0.12f), 0.9f));
            TimerInside = World3DText(desk, new Vector3(0, 1.75f, 0.3f), "", 3.2f, new Color(0.55f, 0.95f, 1f));

            TimerInside.rectTransform.sizeDelta = new Vector2(2.4f, 1.2f);
            DataConsole = Interactable.Add(scr, "Open", "NASA Data", null);
            Util.PlaceModel("Helmet", desk.TransformPoint(new Vector3(-0.9f, 0.8f, 0)), 0.42f, 160, t);
            Util.PlaceModel("Wrench", desk.TransformPoint(new Vector3(0.9f, 0.8f, 0.1f)), 0.35f, 70, t);
            Util.PlaceModel("Crew_Lock_Bag", t.TransformPoint(new Vector3(-W / 2 + 1.0f, 0, -1.6f)), 0.9f, 20, t);
            if (!Game.ExploreBase) HomeFurniture(t, W, D);
            Interior.SetActive(false);
        }

        public static Interactable Plate, EatTable, O2Panel, FoodMachine, Provisions; public static Renderer FoodWindow;
        /// <summary>The habitat and the weather lab moved INTO the shelter: a kitchen with a plate next to it, a table to eat at,
        /// the navigation computer, the weather computer, the radio to Earth and the oxygen controller.
        /// The furniture comes from the team's habitat and weather lab models (Assets/Paid).</summary>

        /// <summary>The base model's desks have a chair glued into the same mesh. Cut those triangles out (box in the glTF file's
        /// x/z, tried with both axis flips, the flip that holds the most points wins) and put a REAL chair you can sit on in its place,
        /// facing the desk.</summary>
        static void DeskChair(Transform room, GameObject desk, float x0, float x1, float z0, float z1, string label)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var mf in desk.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh; if (!src || !src.isReadable) continue;
                var v = src.vertices; int bestSx = 1, bestSz = 1, best = -1;
                foreach (int sx in new[] { 1, -1 }) foreach (int sz in new[] { 1, -1 })
                {
                    int c = 0; foreach (var p in v) { float x = p.x * sx, z = p.z * sz; if (x >= x0 && x <= x1 && z >= z0 && z <= z1) c++; }
                    if (c > best) { best = c; bestSx = sx; bestSz = sz; }
                }
                if (best < 20) continue;
                bool In(Vector3 p) { float x = p.x * bestSx, z = p.z * bestSz; return x >= x0 && x <= x1 && z >= z0 && z <= z1; }
                var m = Object.Instantiate(src); m.name = src.name + "_noChair";
                for (int si = 0; si < m.subMeshCount; si++)
                {
                    var tri = m.GetTriangles(si); var keep = new List<int>(tri.Length);
                    for (int k = 0; k < tri.Length; k += 3)
                    {
                        if (In(v[tri[k]]) && In(v[tri[k + 1]]) && In(v[tri[k + 2]])) { for (int q = 0; q < 3; q++) { sum += mf.transform.TransformPoint(v[tri[k + q]]); n++; } continue; }
                        keep.Add(tri[k]); keep.Add(tri[k + 1]); keep.Add(tri[k + 2]);
                    }
                    m.SetTriangles(keep, si);
                }
                m.RecalculateBounds(); mf.sharedMesh = m;
                var mc = mf.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
            }
            if (n == 0) { Debug.Log("[DeskChair] no chair found in " + desk.name); return; }
            var at = sum / n; var db = Util.Bounds(desk);
            var toDesk = new Vector3(db.center.x - at.x, 0, db.center.z - at.z); toDesk = Vector3.Project(toDesk, desk.transform.forward); if (toDesk.sqrMagnitude < 1e-4f) toDesk = desk.transform.forward;
            toDesk.Normalize();
            at -= toDesk * 0.12f; // a little more room for the knees
            var local = room.InverseTransformPoint(new Vector3(at.x, desk.transform.position.y - desk.transform.localPosition.y * room.lossyScale.y, at.z)); local.y = 0;
            float yaw = Quaternion.LookRotation(room.InverseTransformDirection(toDesk)).eulerAngles.y;
            C_Seat.Make(room, local, yaw, label);
        }

        static void HomeFurniture(Transform t, float W, float D)
        {
            var hab = ModelRoom.Place("06_Habitat_Interior", t, Vector3.zero);
            var lab = ModelRoom.Place("07_Weather_Lab_Interior", t, Vector3.zero);
            GameObject Borrow(GameObject src, string prefix, Vector3 floor, float yaw, float sx = 1)
            {
                var part = ModelRoom.Part(src, prefix); float half = part.localPosition.y;
                part.SetParent(t, false); part.localRotation = Quaternion.Euler(0, yaw, 0); part.localScale = new Vector3(sx, 1, 1);
                part.localPosition = floor + Vector3.up * half;
                ModelRoom.AddColliders(part.gameObject);
                return part.gameObject;
            }
            TextMeshPro Sign(string s, Vector3 lp, float yaw, Color c)
            {
                var tx = World3DText(t, lp, s, 2.2f, c); tx.rectTransform.sizeDelta = new Vector2(4, 0.6f); tx.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                tx.outlineWidth = 0.2f; tx.outlineColor = new Color32(0, 0, 0, 200); return tx;
            }
            // south wall (faces the room = +z): the MARS KITCHEN, the navigation computer and the radio
            var galley = Borrow(hab, "Galley", new Vector3(5.2f, 0, -D / 2 + 0.45f), 0);
            Kitchen = Interactable.Add(galley, "HOLD E: wash potatoes at", "the SINK (washes off the Mars salt)", null, 1.2f); Kitchen.Range = 3.2f;
            Sign("SINK", new Vector3(5.2f, 2.35f, -D / 2 + 0.2f), 180, new Color(0.5f, 0.85f, 1f));
            // the FOOD MACHINE next to the sink: washed potatoes in -> cooked -> mashed into puree -> sealed in space food pouches
            var fm = new GameObject("FoodMachine").transform; fm.SetParent(t, false); fm.localPosition = new Vector3(W / 2 - 0.55f, 0, -3.4f); fm.localRotation = Quaternion.Euler(0, -90, 0);
            var steelM = R.Lit(new Color(0.78f, 0.8f, 0.83f), 0.75f, 0.6f);
            ProcMesh.Prim(PrimitiveType.Cube, "Body", fm, new Vector3(0, 0.75f, 0), new Vector3(1.1f, 1.5f, 0.75f), steelM);
            ProcMesh.Prim(PrimitiveType.Cube, "Hopper", fm, new Vector3(-0.25f, 1.62f, 0), new Vector3(0.45f, 0.25f, 0.45f), R.Panel, null, false);
            FoodWindow = ProcMesh.Prim(PrimitiveType.Cube, "Window", fm, new Vector3(0.2f, 1.05f, 0.38f), new Vector3(0.45f, 0.35f, 0.02f), R.Emissive(new Color(0.05f, 0.08f, 0.1f), new Color(0.1f, 0.25f, 0.35f)), null, false).GetComponent<Renderer>();
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", fm, new Vector3(0, 1.38f, 0.38f), new Vector3(1.1f, 0.06f, 0.02f), R.Orange, null, false);
            var tray = new GameObject("Tray"); tray.transform.SetParent(fm, false); tray.transform.localPosition = new Vector3(0, 0.55f, 0.5f);
            ProcMesh.Prim(PrimitiveType.Cube, "TrayPlate", tray.transform, Vector3.zero, new Vector3(0.8f, 0.03f, 0.3f), R.HullDark, null, false);
            var food = new GameObject("Food"); food.transform.SetParent(tray.transform, false);
            var pouchMat = R.Lit(new Color(0.85f, 0.86f, 0.88f), 0.8f, 0.6f); var label = R.Lit(new Color(0.95f, 0.8f, 0.45f), 0.3f);
            for (int i = 0; i < 4; i++)
            {
                var pouch = ProcMesh.Prim(PrimitiveType.Cube, "Pouch", food.transform, new Vector3(-0.27f + i * 0.18f, 0.05f, 0), new Vector3(0.14f, 0.06f, 0.2f), pouchMat, new Vector3(0, i * 8 - 12, 0), false);
                ProcMesh.Prim(PrimitiveType.Cube, "Label", pouch.transform, new Vector3(0, 0.52f, 0), new Vector3(0.7f, 0.05f, 0.5f), label, null, false);
            }
            food.SetActive(false);
            {   // the CHILI SAUCE: small red bottles with white caps (real hot sauce colour)
                var sauce = new GameObject("Sauce"); sauce.transform.SetParent(tray.transform, false);
                var red = R.Lit(Greenhouse.ChiliColor, 0.75f, 0.1f); var cap = R.Lit(new Color(0.92f, 0.92f, 0.9f), 0.5f);
                for (int i = 0; i < 4; i++)
                {
                    var b = ProcMesh.Prim(PrimitiveType.Cylinder, "Bottle", sauce.transform, new Vector3(-0.27f + i * 0.18f, 0.1f, 0), new Vector3(0.09f, 0.085f, 0.09f), red, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Neck", sauce.transform, new Vector3(-0.27f + i * 0.18f, 0.21f, 0), new Vector3(0.04f, 0.03f, 0.04f), red, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Cap", sauce.transform, new Vector3(-0.27f + i * 0.18f, 0.25f, 0), new Vector3(0.045f, 0.015f, 0.045f), cap, null, false);
                }
                sauce.SetActive(false);
            }
            Plate = Interactable.Add(tray, "Take", "your POTATO PUREE", null, 0, false);
            var pc = tray.AddComponent<BoxCollider>(); pc.center = new Vector3(0, 0.05f, 0); pc.size = new Vector3(0.9f, 0.3f, 0.5f); pc.isTrigger = true;
            Plate.Range = 3f; Plate.enabled = false;
            FoodMachine = Interactable.Add(fm.gameObject, "Use", "the FOOD MACHINE (potatoes to puree, chili to sauce)", null); FoodMachine.Range = 3.2f;
            Sign("FOOD MACHINE", new Vector3(W / 2 - 0.2f, 2.0f, -3.4f), 90, new Color(1f, 0.8f, 0.4f));
            // a table with chairs to eat at
            // the base model's table has 4 chairs glued to it: we build our own plain table and put 4 REAL chairs around it (you can sit on each)
            var mess = new GameObject("MessTable"); mess.transform.SetParent(t, false); mess.transform.localPosition = new Vector3(2.4f, 0, -2.0f);
            {
                var topM = R.Lit(new Color(0.86f, 0.87f, 0.88f), 0.45f, 0.2f); var legM = R.Lit(new Color(0.55f, 0.57f, 0.6f), 0.6f, 0.8f);
                ProcMesh.Prim(PrimitiveType.Cube, "Top", mess.transform, new Vector3(0, 0.88f, 0), new Vector3(2.3f, 0.05f, 1.2f), topM); // bigger and higher: the thick spacesuit legs fit under it
                ProcMesh.Prim(PrimitiveType.Cube, "Edge", mess.transform, new Vector3(0, 0.845f, 0), new Vector3(2.26f, 0.03f, 1.16f), legM, null, false);
                for (int lx = -1; lx <= 1; lx += 2) for (int lz = -1; lz <= 1; lz += 2)
                    ProcMesh.Prim(PrimitiveType.Cube, "Leg", mess.transform, new Vector3(lx * 1.06f, 0.42f, lz * 0.52f), new Vector3(0.06f, 0.84f, 0.06f), legM, null, false);
            }
            EatTable = Interactable.Add(mess, "Eat at", "the TABLE", null); EatTable.Range = 3f;
            var work = Borrow(hab, "Crew workstation", new Vector3(-0.4f, 0, -D / 2 + 0.62f), 180);
            NavComputer = Interactable.Add(work, "Use", "NAVIGATION COMPUTER (Earth & Mars)", null);
            // chairs you can SIT on (E), like in Minecraft: two at the table, one at the navigation computer
            {
                var tc = mess.transform.localPosition;
                foreach (float cx in new[] { -0.55f, 0.55f })
                {
                    C_Seat.Make(t, new Vector3(tc.x + cx, 0, tc.z - 1.02f), 0, "chair at the TABLE");
                    C_Seat.Make(t, new Vector3(tc.x + cx, 0, tc.z + 1.02f), 180, "chair at the TABLE");
                }
                DeskChair(t, work, -0.3f, 0.3f, -0.7f, -0.08f, "chair at the NAVIGATION COMPUTER"); // the desk model has a chair glued on: cut it out, put a real one there
            }
            Sign("NAVIGATION", new Vector3(-0.4f, 2.35f, -D / 2 + 0.2f), 180, new Color(0.5f, 0.9f, 1f));
            var radio = Borrow(lab, "Instrumentation rack 2", new Vector3(-5.4f, 0, -D / 2 + 0.42f), 180);
            EarthLink(radio);
            Sign("RADIO TO EARTH", new Vector3(-5.4f, 2.35f, -D / 2 + 0.2f), 180, new Color(0.5f, 0.9f, 1f));
            // north wall: the WEATHER STATION (real NASA weather), next to the data console
            var bench = Borrow(lab, "Forecast bench", new Vector3(5.0f, 0, D / 2 - 0.62f), 180, 0.8f);
            WeatherComputer = Interactable.Add(bench, "Use", "WEATHER COMPUTER (real NASA data)", null);
            DeskChair(t, bench, 0.05f, 0.8f, 0.08f, 0.7f, "chair at the WEATHER STATION");
            Sign("WEATHER STATION", new Vector3(5.0f, 2.45f, D / 2 - 0.2f), 0, new Color(1f, 0.75f, 0.35f));
            Object.Destroy(hab); Object.Destroy(lab);
            // east wall, between MOXIE and the water machine: the OXYGEN CONTROLLER
            O2Panel = OxygenController(t, new Vector3(W / 2 - 0.1f, 1.5f, 0), -90, true);
        }

        /// <summary>A wall panel that shows the air: oxygen, pressure and whether MOXIE is running. Press E to read what it means.</summary>
        public static Interactable OxygenController(Transform parent, Vector3 lp, float yaw, bool shelter)
        {
            var g = new GameObject("OxygenController").transform; g.SetParent(parent, false); g.localPosition = lp; g.localRotation = Quaternion.Euler(0, yaw, 0);
            ProcMesh.Prim(PrimitiveType.Cube, "Box", g, Vector3.zero, new Vector3(1.3f, 0.95f, 0.12f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Screen", g, new Vector3(0, 0.05f, 0.065f), new Vector3(1.15f, 0.7f, 0.02f), R.Emissive(new Color(0.01f, 0.03f, 0.03f), new Color(0.02f, 0.12f, 0.1f)), null, false);
            var head = World3DText(g, new Vector3(0, 0.36f, 0.08f), "OXYGEN CONTROLLER", 0.9f, new Color(0.5f, 1f, 0.75f)); head.rectTransform.sizeDelta = new Vector2(1.2f, 0.2f);
            var txt = World3DText(g, new Vector3(0, 0.0f, 0.08f), "", 1.0f, Color.white); txt.rectTransform.sizeDelta = new Vector2(1.1f, 0.6f); txt.enableWordWrapping = true;
            head.transform.localRotation = txt.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var op = g.gameObject.AddComponent<OxygenPanel>(); op.Text = txt; op.Shelter = shelter;
            var it = Interactable.Add(g.gameObject, "Read", "the OXYGEN CONTROLLER", null); it.Range = 3.2f;
            return it;
        }

        // ------------------------------------------------------------------ props, power, doors
        static void Glow(Material m) { if (m && m.HasProperty("_EmissionColor")) powerGlows.Add((m, m.GetColor("_EmissionColor"))); }
        static void Glow(GameObject g)
        {
            if (!g) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) foreach (var m in r.materials) Glow(m);
        }
        public static bool PowerOn { get; private set; } = true;
        /// <summary>0 = power off (dark, orange emergency light), 1 = all lights on.</summary>
        public static void SetPower(float k)
        {
            PowerOn = k > 0.99f;
            foreach (var (l, on) in powerLights) if (l) { l.intensity = on * k; l.enabled = l.intensity > 0.01f; }
            foreach (var (m, c) in powerGlows) if (m) m.SetColor("_EmissionColor", c * k);
            if (emergency) emergency.intensity = Mathf.Lerp(3.2f, 0, k); // power off: a little brighter, still clearly the emergency light
            if (Game.Sky) Game.Sky.InteriorBright = Mathf.Lerp(0.62f, 1f, k);
        }

        static Transform DoorPanel(Transform parent, Vector3 lp, Vector3 size)
        {
            var root = new GameObject("DoorPanel").transform; root.SetParent(parent, false); root.localPosition = lp;
            float fz = size.z / 2 + 0.01f;
            ProcMesh.Prim(PrimitiveType.Cube, "Slab", root, Vector3.zero, size, R.Panel);
            for (int i = -1; i <= 1; i += 2)
                ProcMesh.Prim(PrimitiveType.Cube, "Stripe", root, new Vector3(0, i * size.y * 0.38f, fz), new Vector3(size.x, 0.16f, 0.02f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Window", root, new Vector3(0, size.y * 0.16f, fz), new Vector3(size.x * 0.4f, 0.32f, 0.02f), R.Emissive(new Color(0.05f, 0.15f, 0.2f), new Color(0.2f, 0.9f, 1.3f)), null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Handle", root, new Vector3(-size.x * 0.36f, -0.05f, fz + 0.03f), new Vector3(0.08f, 0.5f, 0.06f), R.HullDark, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Status", root, new Vector3(size.x * 0.36f, 0.1f, fz), Vector3.one * 0.12f, R.Emissive(Color.black, new Color(0.3f, 2.5f, 0.6f)), null, false);
            var sd = root.gameObject.AddComponent<SlideDoor>(); sd.Closed = lp; sd.Slide = size.x + 0.05f;
            return root;
        }

        static GameObject StationGhost(Transform parent, Material holo, string label)
        {
            var g = new GameObject("Ghost"); g.transform.SetParent(parent, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Outline", g.transform, new Vector3(0, 0.6f, 0), new Vector3(1.3f, 1.2f, 0.9f), holo, null, true);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Pad", g.transform, new Vector3(0, 0.02f, 0), new Vector3(1.8f, 0.01f, 1.8f), holo, null, false);
            var txt = World3DText(g.transform, new Vector3(0, 1.6f, 0), label, 2.2f, new Color(0.5f, 0.95f, 1f));
            txt.rectTransform.sizeDelta = new Vector2(3, 0.6f); txt.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return g;
        }

        // ------------------------------------------------------------------
        static void SkyBodies()
        {
            var em = new Material(R.Template("Planet")); em.SetTexture("_MainTex", (R.Tex("Earth_HD") ? R.Tex("Earth_HD") : R.Tex("Earth__A_")));
            // from Mars, Earth is only a small bright blue STAR, softened by the dusty air (not a big ball)
            em.SetColor("_AtmoColor", new Color(0.45f, 0.62f, 0.9f)); em.SetFloat("_AtmoStrength", 0.8f); em.SetColor("_Tint", new Color(0.78f, 0.74f, 0.72f));
            Earth = ProcMesh.Prim(PrimitiveType.Sphere, "SkyEarth", null, Vector3.zero, Vector3.one * 26f, em, null, false).transform;
            Earth.GetComponent<MeshFilter>().sharedMesh = ProcMesh.HiSphere;
            var mm = new Material(R.Template("Planet")); mm.SetTexture("_MainTex", R.Tex("Mars___Phobos")); mm.SetColor("_Tint", new Color(0.8f, 0.78f, 0.76f)); mm.SetFloat("_AtmoStrength", 0);
            Phobos = ProcMesh.Prim(PrimitiveType.Sphere, "SkyPhobos", null, Vector3.zero, new Vector3(110, 85, 95), mm, null, false).transform;
            var sb = Earth.gameObject.AddComponent<SkyBody>(); sb.Dir = new Vector3(0.55f, 0.3f, 0.78f).normalized;
            var sp = Phobos.gameObject.AddComponent<SkyBody>(); sp.Dir = new Vector3(-0.8f, 0.3f, 0.1f).normalized; sp.Spin = 2f;
            Earth.SetParent(Root.transform, true); Phobos.SetParent(Root.transform, true);
        }

        public static void SetSurface(bool on) { if (Root) Root.SetActive(on); }
    }

    /// <summary>Keeps a planet at a fixed direction in the sky (follows the camera so it looks infinitely far).</summary>
    public class SkyBody : MonoBehaviour
    {
        public Vector3 Dir; public float Dist = 2600; public float Spin = 1f; Material m;
        Renderer rend;
        void Start() { rend = GetComponent<Renderer>(); m = rend.material; }
        void LateUpdate()
        {
            var cam = Game.Cam; if (!cam) return;
            transform.position = cam.transform.position + Dir * Dist;
            if (rend && Game.Sky) rend.enabled = Game.Sky.DustStorm < 0.25f;
            transform.Rotate(0, Spin * Time.deltaTime, 0, Space.Self);
            if (m) m.SetVector("_SunDirW", (-Dir + Vector3.up * 0.3f + Vector3.Cross(Vector3.up, Dir) * 0.5f).normalized);
        }
    }

    /// <summary>An airlock door that slides sideways.</summary>
    /// <summary>The two halves of the shelter model's door slide apart when the game's (invisible) airlock door opens.</summary>
    public class TwinDoors : MonoBehaviour
    {
        public SlideDoor Driver; public Transform L, R; Vector3 l0, r0, axis; float w;
        public void Init()
        {
            l0 = L.localPosition; r0 = R.localPosition;
            var a = Util.Bounds(R.gameObject).center - Util.Bounds(L.gameObject).center; a.y = 0;
            w = a.magnitude * 0.96f; axis = a.sqrMagnitude > 0.0001f ? a.normalized : Vector3.right;
        }
        void LateUpdate()
        {
            if (!Driver || !L || !R) return;
            float k = Mathf.Clamp01((Driver.transform.localPosition - Driver.Closed).magnitude / Mathf.Max(0.01f, Driver.Slide));
            L.localPosition = l0 + L.parent.InverseTransformVector(-axis * w * k);
            R.localPosition = r0 + R.parent.InverseTransformVector(axis * w * k);
        }
    }

    /// <summary>A hinged door that swings open (outwards, 100 degrees) as far as the game's sliding door (the Driver) is open.</summary>
    public class SwingDoor : MonoBehaviour
    {
        public SlideDoor Driver; Quaternion r0;
        public void Init() { r0 = transform.localRotation; }
        void LateUpdate()
        {
            if (!Driver) return;
            float k = Mathf.Clamp01((Driver.transform.localPosition - Driver.Closed).magnitude / Mathf.Max(0.01f, Driver.Slide));
            transform.localRotation = r0 * Quaternion.Euler(0, -100f * k, 0);
        }
    }

    /// <summary>A model's hinged door (its node's origin is on the hinge line). It swings 100 degrees round the up axis, the way that
    /// takes it INWARD, as far as the game's sliding door (the Driver) is open.</summary>
    public class HingeDoor : MonoBehaviour
    {
        public SlideDoor Driver; Quaternion r0; Vector3 axis = Vector3.up; float ang = 100f;
        public void Init(Vector3 inwardWorld, float deg = 100f)
        {
            r0 = transform.localRotation;
            axis = transform.parent ? transform.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            var c = Util.Bounds(gameObject).center - transform.position; c.y = 0;
            var turned = Quaternion.AngleAxis(deg, Vector3.up) * c;
            ang = Vector3.Dot(turned - c, inwardWorld) > 0 ? deg : -deg;
        }
        void LateUpdate()
        {
            if (!Driver) return;
            float k = Mathf.Clamp01((Driver.transform.localPosition - Driver.Closed).magnitude / Mathf.Max(0.01f, Driver.Slide));
            transform.localRotation = Quaternion.AngleAxis(ang * k, axis) * r0;
        }
    }

    public class SlideDoor : MonoBehaviour
    {
        public Vector3 Direction = Vector3.right;
        public Vector3 Closed; public float Slide = 1.5f;
        public bool AutoClose = true; bool isOpen, moving; float openedAt;
        public IEnumerator Move(bool open, float d = 0.45f)
        {
            moving = true;
            Vector3 from = transform.localPosition, to = Closed + (open ? Direction * Slide : Vector3.zero);
            Sfx.Play("whoosh", 0.35f, open ? 1.4f : 1.1f);
            float t = 0;
            while (t < d) { t += Time.deltaTime; transform.localPosition = Vector3.Lerp(from, to, Tween.EaseInOut(t / d)); yield return null; }
            transform.localPosition = to;
            if (!open) Sfx.Play("thud", 0.3f, 1.3f);
            moving = false; isOpen = open; openedAt = Time.time;
        }
        public void Snap(bool open) { transform.localPosition = Closed + (open ? Direction * Slide : Vector3.zero); isOpen = open; openedAt = Time.time; }
        // a door never stays open: it slides shut by itself after 2.5 seconds
        void Update() { if (AutoClose && isOpen && !moving && Time.time - openedAt > 2.5f) StartCoroutine(Move(false)); }
    }

    /// <summary>Shows its children only when the camera is near (so labels do not clutter the sky).</summary>
    public class NearOnly : MonoBehaviour
    {
        public float Far = 70f, Near = 9f; bool shown = true;
        void LateUpdate()
        {
            var c = Game.Cam; if (!c) return;
            float d = Vector3.Distance(c.transform.position, transform.position);
            bool driving = MarsWorld.TheRover && MarsWorld.TheRover.Driving;
            bool show = d < Far && d > Near && !driving; // hidden when far, when right next to it, and while you drive the rover
            if (show != shown) { shown = show; foreach (Transform ch in transform) ch.gameObject.SetActive(show); }
        }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { var c = Game.Cam; if (!c) return; var d = transform.position - c.transform.position; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); }
    }
    public class Spin : MonoBehaviour { public float Speed = 30; void Update() => transform.Rotate(0, Speed * Time.deltaTime, 0, Space.World); }
    /// <summary>A small rock the rover drives over (it does not stop the rover).</summary>
    public class Bumpable : MonoBehaviour { }

    /// <summary>The moving parts of the ice drill: the auger spins and goes down, the beacon turns green, the hose fills with water.</summary>
    public class IceDrillAnim : MonoBehaviour
    {
        Transform carriage, auger, water, beaconOff, beaconOn; Vector3 carriage0, water0; float t, spin;
        public bool Working => t > 0;
        /// <summary>The AUTOMATIC drill: once switched on it never stops (it works day and night).</summary>
        public bool Always;
        /// <summary>The drill bot runs the auger itself (only while it drills, not while it drives).</summary>
        public bool Driven; public bool SwitchedOn => Always;
        public void Find(Transform model)
        {
            foreach (var x in model.GetComponentsInChildren<Transform>(true))
            {
                if (x.name.StartsWith("Feed carriage")) carriage = x;
                else if (x.name.StartsWith("Auger spindle")) auger = x;
                else if (x.name.StartsWith("Water column")) water = x;
                else if (x.name == "Status beacon - working") beaconOn = x;
                else if (x.name.StartsWith("Status beacon")) beaconOff = x;
            }
            if (carriage) carriage0 = carriage.localPosition;
            if (water) { water0 = water.localScale; water.localScale = new Vector3(water0.x, 0.001f, water0.z); }
            if (beaconOn) beaconOn.localScale = Vector3.zero;
        }
        /// <summary>Run the drill for a few seconds.</summary>
        public void Run(float seconds = 3f) { t = seconds; }
        void Update()
        {
            if (Always && !Driven) t = Mathf.Max(t, 2f);
            if (t <= 0) return;
            t -= Time.deltaTime; float k = Mathf.Clamp01(t);  // 1 while working, fades out at the end
            spin += Time.deltaTime * 900f * k;
            if (auger) auger.localRotation = Quaternion.Euler(0, spin, 0);
            if (carriage) carriage.localPosition = carriage0 - Vector3.up * 0.35f * Mathf.Min(1, (3f - t) * 0.8f) * k;
            if (water) water.localScale = new Vector3(water0.x, Mathf.Lerp(water.localScale.y, Mathf.Max(water0.y, 1f) * k, Time.deltaTime * 2f), water0.z);
            if (beaconOn) beaconOn.localScale = t > 0.05f ? Vector3.one : Vector3.zero;
            if (beaconOff) beaconOff.localScale = t > 0.05f ? Vector3.zero : Vector3.one;
            if (t <= 0 && carriage) carriage.localPosition = carriage0;
        }
    }
    /// <summary>Live numbers on the oxygen controller: the air in the room (like the Space Station: 21% oxygen, 101 kPa).</summary>
    public class OxygenPanel : MonoBehaviour
    {
        public TextMeshPro Text; public bool Shelter; float next;
        void Update()
        {
            if (Time.time < next || !Text) return; next = Time.time + 0.5f;
            var s = Game.Suit; bool moxie = s && s.MoxieOn; bool power = MarsWorld.PowerOn;
            string o2 = moxie && power ? "<color=#7FE07F>21 %</color>" : "<color=#FF6A60>LOW</color>";
            string src = Shelter ? (moxie ? (power ? "MOXIE: <color=#7FE07F>ON</color>" : "MOXIE: <color=#FFB347>NO POWER</color>") : "MOXIE: <color=#FF6A60>MISSING</color>")
                                 : "PLANTS: <color=#7FE07F>MAKE O2</color>";
            Text.text = $"O2  {o2}\nPRESSURE  101 kPa\n{src}";
        }
    }
    public class Bob : MonoBehaviour
    {
        Vector3 basePos; float ph;
        void Start() { basePos = transform.position; ph = Random.value * 6; }
        public void Rebase() { basePos = transform.position; }
        void Update() => transform.position = basePos + Vector3.up * (0.08f + Mathf.Sin(Time.time * 2 + ph) * 0.08f);
    }
    public class Flicker : MonoBehaviour
    {
        Light l; float b;
        void Start() { l = GetComponent<Light>(); b = l.intensity; }
        void Update() => l.intensity = b * (0.75f + Mathf.PerlinNoise(Time.time * 9, 0) * 0.5f);
    }
    public class Blink : MonoBehaviour
    {
        public float Rate = 1f; Light l; float b;
        void Start() { l = GetComponent<Light>(); b = l.intensity; }
        void Update() { if (b > 0) l.intensity = (Mathf.Sin(Time.time * Rate * 6.28f) > 0 ? 1 : 0.15f) * b; }
        public void SetBase(float v) { b = v; }
    }
}
