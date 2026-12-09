using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The walk-in PLANTATION inside the glass dome of the Mars base.
    /// Mission: plant potato seeds → turn on the water pump (melted Mars ice) → watch them grow under the sunlight
    /// coming through the glass → harvest → eat. Teaches: plants need light + water + soil, and they give FOOD and OXYGEN.
    /// Real fact: in 2015 astronauts on the Space Station ate lettuce they grew in NASA's Veggie garden.</summary>
    public class Greenhouse : MonoBehaviour
    {
        public static Greenhouse I;
        bool calibrating, lightsCalibrated;
        /// <summary>The LED grow lights need electricity: true when a power cable reaches the plantation socket.</summary>
        public static System.Func<bool> HasPower = () => true;
        /// <summary>The LED lights ask their calibration question before they switch on.</summary>
        public static System.Func<IEnumerator> BeforeLights;
        public static readonly Vector3 Origin = new Vector3(0, -180, 0);
        public GameObject Room; public Vector3 Spawn; public float SpawnYaw;
        public Interactable ExitDoor; public Transform ExitPanel;
        readonly List<Transform> plants = new List<Transform>();
        readonly List<GameObject> potatoes = new List<GameObject>();
        readonly List<Interactable> beds = new List<Interactable>();
        readonly List<Renderer> water = new List<Renderer>();
        Interactable pump, crate; GameObject cratePile; Material waterMat;
        int state;          // 0 plant, 1 water, 2 growing, 3 harvest, 4 eat
        bool told;
        /// <summary>For the kid guide: which step we are on, and where the thing to press is.</summary>
        public int State => state;
        public bool ModelMode => modelMode;
        public static event System.Action Ate, Harvested;
        // ---- harvest in parts, like a farm game: each bed is picked in 3 goes (3 x E), 2 beds = 6 goes, 2 potatoes each time
        public const int PicksPerBed = 3; public const int PerPick = 2;
        readonly int[] picked = new int[2];
        public int Picks => picked[0] + picked[1];
        public int PicksTotal => PicksPerBed * picked.Length;
        public Interactable LedSwitch => ledSwitch;
        /// <summary>Bed 0 (and the old room): potatoes. Bed 1: CHILI PEPPERS, eaten raw (id "CHILI").</summary>
        public const int ChiliBed = 1;
        public static readonly Color ChiliColor = new Color(0.86f, 0.13f, 0.08f);
        bool chiliFactSaid;
        bool PotatoesToBag(Hud hud, int n, int bed = 0)
        {
            var suit = Game.Suit;
            bool chili = bed == ChiliBed;
            var item = chili ? new Item("CHILI", "Mars chili peppers", "chili", ChiliColor, false, n, true)
                             : new Item("POTATO", "Raw Mars potatoes", "food", new Color(0.85f, 0.65f, 0.38f), false, n, true);
            if (suit && !suit.Add(item))
            { hud.Say("Your bag is full! Use or drop something first (keys 1-6).", 4); return false; }
            int have = suit ? suit.CountOf(item.Id) : n;
            string done = Picks < PicksTotal ? $"Harvest {Picks} of {PicksTotal}. Keep picking!" : "All picked! Cook the potatoes in the MARS KITCHEN in the shelter.";
            if (chili) hud.Toast($"+{n} CHILI PEPPERS  ·  {have} IN YOUR BAG", Picks < PicksTotal ? "Eat one with F or the RIGHT mouse button. " + done : done, "chili", HC.Amber);
            else hud.Toast($"+{n} POTATOES  ·  {have} IN YOUR BAG", done, "food", HC.Green);
            if (chili && !chiliFactSaid) { chiliFactSaid = true; StartCoroutine(ChiliFact(hud)); }
            Harvested?.Invoke(); return true;
        }
        /// <summary>Why grow chili on Mars? NOVA explains after the first chili harvest.</summary>
        IEnumerator ChiliFact(Hud hud)
        {
            yield return new WaitForSeconds(1.2f);
            yield return hud.SayWait("Why CHILI? In space, food tastes plain! Without gravity, body fluids move up into the head, so astronauts get a stuffy nose, like a cold. Less smell means less taste.", 7);
            yield return hud.SayWait("So astronauts love SPICY food: the hot feeling of chili still comes through. In 2021 astronauts on the Space Station grew real Hatch chile peppers and made TACOS with them!", 7);
        }
        /// <summary>One go of picking on a bed: a third of the plants come out, potatoes go into the bag.</summary>
        void Pick(int bed)
        {
            var hud = Game.Hud;
            if (state != 3 || bed < 0 || bed >= picked.Length) return;
            if (picked[bed] >= PicksPerBed) { hud.Say("This bed is empty now. Pick the OTHER bed!", 3); return; }
            picked[bed]++;
            if (!PotatoesToBag(hud, PerPick, bed)) { picked[bed]--; return; }
            Sfx.Play("pickup", 0.8f, 0.9f + picked[bed] * 0.1f);
            if (modelMode)
            {   // a third of the plants come out of the soil (every 3rd one), the food flies into your bag
                var list = bedPlants[bed]; int k = picked[bed] - 1; int n = 0;
                for (int i = 0; i < list.Count; i++) if (i % PicksPerBed == k) { StartCoroutine(PullUp(list[i], bed)); if (n++ < 2) StartCoroutine(FlyToBag(list[i].position + Vector3.up * 0.2f, bed == ChiliBed, n * 0.12f)); }
            }
            else
            {
                var crop = potatoes[bed].transform; float left = 1f - picked[bed] / (float)PicksPerBed;
                crop.localScale = new Vector3(1, Mathf.Max(0.05f, left), 1);
                if (left <= 0) potatoes[bed].SetActive(false);
                FX.BurstSparks(beds[bed].transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.55f, 0.3f), 18);
            }
            beds[bed].Verb = picked[bed] < PicksPerBed ? $"Harvest ({picked[bed] + 1} of {PicksPerBed})" : "Empty bed:";
            if (Picks >= PicksTotal)
            {   // everything picked: the lights stay on, plant again to grow more
                state = 1; pump.enabled = false; sown[0] = sown[1] = false;
                foreach (var b in beds) { b.enabled = modelMode; b.Verb = "Plant seeds in"; }
                if (!modelMode) { foreach (var b in beds) b.enabled = false; pump.enabled = true; }
                hud.Say($"All picked: {Game.Suit.CountOf("POTATO")} potatoes and {Game.Suit.CountOf("CHILI")} chili peppers! Raw potatoes are not tasty. Take them to the MARS KITCHEN in the shelter and COOK them. Chili you can eat right away.", 6);
            }
        }
        public Vector3 TargetPos()
        {
            if (NeedsPlanting) return beds[sown[0] ? 1 : 0].transform.position;
            Interactable t = state == 0 ? (modelMode ? ledSwitch : (beds.Count > 0 ? beds[0] : null)) : state == 1 ? pump : state == 3 ? (beds.Count > 0 ? beds[0] : null) : state == 4 ? crate : null;
            return t ? t.transform.position : Spawn;
        }

        public static Greenhouse Build()
        {
            var g = new GameObject("Greenhouse"); I = g.AddComponent<Greenhouse>(); I.Make(); return I;
        }

        // ---- the realistic room made from the team's Tripo model (Assets/Paid/PlantationIn) ----
        bool modelMode; Interactable ledSwitch; readonly List<Light> growLights = new List<Light>(); readonly List<Material> growMats = new List<Material>();
        // the plants in each bed (each one grows from a seed), and their food (potatoes in the soil, chili peppers on the stems)
        readonly List<Transform>[] bedPlants = { new List<Transform>(), new List<Transform>() };
        readonly List<GameObject>[] bedFood = { new List<GameObject>(), new List<GameObject>() };
        readonly bool[] sown = new bool[2];
        /// <summary>The lights are on, but a bed still needs its seeds (press E on it).</summary>
        public bool NeedsPlanting => modelMode && state == 1 && !(sown[0] && sown[1]);
        public Collider BedsCollider;
        public Interactable O2Panel;

        public void SetExpeditionCrop(bool ripe,bool lighting)
        {
            if (modelMode) { for (int b = 0; b < 2; b++) { foreach (var p in bedPlants[b]) SetGrowth(p, ripe ? 1 : 0); foreach (var f in bedFood[b]) if (f) f.SetActive(ripe); } }
            else foreach(var plant in potatoes) plant.SetActive(ripe);
            foreach(var lamp in growLights) lamp.intensity=lighting?2.2f:0f;
        }
        /// <summary>The ICE MELT machine's window: the model showed three smooth blue balls that looked like eggs. They are cut out
        /// of the mesh, and the window shows what really melts in there: rough chunks of DIRTY Mars ice (white frost with red
        /// dust, like the ice from the drill) sitting half under the melt water.</summary>
        static void RealIce(Transform part)
        {
            // the three balls in the model (mesh space; the glTF import mirrors X, so try both sides and keep the one that has them)
            int removed = 0; float side = 1;
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>())
            {
                var src = mf.sharedMesh; if (!src || !src.isReadable) continue;
                var v = src.vertices;
                foreach (float sx in new[] { 1f, -1f })
                {
                    bool In(Vector3 p) { float x = p.x * sx; return x > 0.30f && x < 0.635f && p.y > -0.19f && p.y < -0.03f && p.z > 0.02f && p.z < 0.16f; }
                    int count = 0;
                    for (int s = 0; s < src.subMeshCount; s++) { var tr = src.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) if (In(v[tr[i]]) && In(v[tr[i + 1]]) && In(v[tr[i + 2]])) count++; }
                    if (count < 50) continue;
                    var m = Object.Instantiate(src); m.name = src.name + "_noEggs";
                    for (int s = 0; s < src.subMeshCount; s++)
                    {
                        var tr = src.GetTriangles(s); var keep = new List<int>(tr.Length);
                        for (int i = 0; i < tr.Length; i += 3) if (!(In(v[tr[i]]) && In(v[tr[i + 1]]) && In(v[tr[i + 2]]))) { keep.Add(tr[i]); keep.Add(tr[i + 1]); keep.Add(tr[i + 2]); }
                        m.SetTriangles(keep, s);
                    }
                    mf.sharedMesh = m; removed += count; side = sx;

                    var holder = new GameObject("MeltWindow").transform; holder.SetParent(mf.transform, false);
                    BuildMeltIce(holder, sx);
                    break;
                }
            }
            Debug.Log("[Greenhouse] ice melt window: removed " + removed + " ball triangles, side " + side);
        }

        /// <summary>Melt water in the lower part of the window and four rough ice chunks floating in it (mesh space of the machine).</summary>
        static void BuildMeltIce(Transform t, float sx)
        {
            float cx = 0.465f * sx; // the window's middle (it spans 0.29..0.64 across, -0.30..0.01 up); the yellow lamp below stays free
            // a small viewing tank on the window: a steel frame, melt water in the lower half, the chunks' lower parts are inside
            // the water box (they look half under water)
            var steel = R.Lit(new Color(0.62f, 0.64f, 0.67f), 0.7f, 0.8f);
            foreach (float y in new[] { -0.235f, 0.0f }) ProcMesh.Prim(PrimitiveType.Cube, "TankFrame", t, new Vector3(cx, y, 0.108f), new Vector3(0.35f, 0.016f, 0.1f), steel, null, false);
            foreach (float x in new[] { -0.17f, 0.17f }) ProcMesh.Prim(PrimitiveType.Cube, "TankFrame", t, new Vector3(cx + x, -0.1175f, 0.108f), new Vector3(0.016f, 0.25f, 0.1f), steel, null, false);
            var water = R.Emissive(new Color(0.16f, 0.24f, 0.28f), new Color(0.03f, 0.08f, 0.11f), 0.95f);
            ProcMesh.Prim(PrimitiveType.Cube, "MeltWater", t, new Vector3(cx, -0.18f, 0.105f), new Vector3(0.33f, 0.1f, 0.09f), water, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "WaterLine", t, new Vector3(cx, -0.13f, 0.105f), new Vector3(0.33f, 0.004f, 0.09f), R.Emissive(new Color(0.5f, 0.62f, 0.68f), new Color(0.08f, 0.16f, 0.2f), 0.95f), null, false);
            // clean melting ice: bright frosty white with a cold blue tint, a little wet shine (it glows a bit so it reads in the dim window)
            var ice = R.Emissive(new Color(0.86f, 0.91f, 0.95f), new Color(0.1f, 0.14f, 0.18f), 0.85f);
            var at = new[] { new Vector3(-0.095f, -0.125f, 0.1f), new Vector3(0.0f, -0.115f, 0.095f), new Vector3(0.1f, -0.13f, 0.1f), new Vector3(0.05f, -0.075f, 0.09f) };
            var sz = new[] { new Vector3(0.055f, 0.042f, 0.04f), new Vector3(0.062f, 0.05f, 0.045f), new Vector3(0.046f, 0.036f, 0.038f), new Vector3(0.036f, 0.03f, 0.032f) };
            for (int i = 0; i < at.Length; i++)
            {
                var g = ProcMesh.MeshObj("IceChunk", ProcMesh.Rock(31 + i * 7, 2), ice, t);
                g.transform.localPosition = new Vector3(cx + at[i].x * sx, at[i].y, at[i].z);
                g.transform.localScale = sz[i]; g.transform.localRotation = Quaternion.Euler(i * 23f, i * 71f, i * 13f);
                var c = g.GetComponent<Collider>(); if (c) Object.Destroy(c);
            }
        }

        void MakeFromModel()
        {
            var module = ModelRoom.Build("08_Greenhouse_Interior", Origin, 12, 5);
            Room = module.Room;
            Spawn = module.Spawn;
            SpawnYaw = module.SpawnYaw;
            ExitPanel = module.ExitPanel;
            ExitDoor = module.ExitDoor;
            modelMode = true;

            int bi = 0;
            foreach (var side in new[] { "Port", "Starboard" })
            {
                int myBed = bi++;
                var bed = module.UsePart(side + " | planting trough", "Plant seeds in", myBed == ChiliBed ? "the CHILI bed" : "the POTATO bed", () => BedUse(myBed));
                bed.enabled = false;
                beds.Add(bed);
                // the soil of the trough: the model's stiff stems go, real plants grow there from seeds (potatoes on one side, chili on the other)
                var crop = ModelRoom.Part(Room, side + " | potato stems");
                var bb = Util.Bounds(crop.gameObject);
                crop.gameObject.SetActive(false);
                var row = new GameObject(myBed == ChiliBed ? "chili plants" : "potato plants").transform; row.SetParent(crop.parent, false);
                PlantRow(row, bb, myBed);
                potatoes.Add(row.gameObject);
                var lamp = ModelRoom.Part(Room, side + " | cantilever");
                var light = lamp.gameObject.AddComponent<Light>();
                light.color = new Color(1f, 0.45f, 1f);
                light.range = 8;
                light.intensity = 0;
                growLights.Add(light);
            }
            var sw = ProcMesh.Prim(PrimitiveType.Cube, "LED switch", Room.transform,
                new Vector3(-5.7f, 1.35f, 0.85f), new Vector3(0.18f, 0.4f, 0.25f), R.CyanGlow);
            ledSwitch = Interactable.Add(sw, "Switch on", "LED GROW LIGHTS", Use);
            pump = module.UsePart("Ice melt system", "Turn on", "WATER PUMP", Use);
            pump.enabled = false;
            RealIce(pump.transform);
            crate = module.UsePart("Harvest crate", "Eat", "fresh Mars potatoes", Use);
            cratePile = crate.gameObject;
            crate.enabled = false;
            cratePile.SetActive(false);
            // the plantation is buried under soil: solid walls all around, no windows (light comes only from the LED lamps)
            {
                var db = Util.Bounds(ModelRoom.Part(Room, "Deck").gameObject); float h = 2.75f, y = db.max.y + h / 2;
                var wall = R.Lit(new Color(0.6f, 0.63f, 0.66f), 0.2f);
                foreach (var (pos, size) in new[] {
                    (new Vector3(db.center.x, y, db.min.z - 0.04f), new Vector3(db.size.x + 0.2f, h, 0.08f)), (new Vector3(db.center.x, y, db.max.z + 0.04f), new Vector3(db.size.x + 0.2f, h, 0.08f)),
                    (new Vector3(db.min.x - 0.04f, y, db.center.z), new Vector3(0.08f, h, db.size.z + 0.2f)), (new Vector3(db.max.x + 0.04f, y, db.center.z), new Vector3(0.08f, h, db.size.z + 0.2f)) })
                {
                    var w = ProcMesh.Prim(PrimitiveType.Cube, "SolidWall", Room.transform, Vector3.zero, size, wall);
                    w.transform.position = pos;
                }
            }
            // the oxygen controller: here the PLANTS make oxygen too
            O2Panel = MarsWorld.OxygenController(Room.transform, new Vector3(-5.85f, 1.55f, -1.2f), 90, false);
            Room.SetActive(false);
        }

        void Make()
        {
            if (Resources.Load<GameObject>("MarsBase9/08_Greenhouse_Interior")) { MakeFromModel(); return; }
            Room = new GameObject("GreenhouseRoom"); var t = Room.transform; t.position = Origin;
            const float W = 14, D = 14, H = 6.5f;
            var white = R.Panel;
            var glass = R.Emissive(new Color(0.85f, 0.62f, 0.45f), new Color(1.05f, 0.78f, 0.55f), 0.9f); // bright Mars sky through the glass
            var frame = R.Lit(new Color(0.92f, 0.93f, 0.95f), 0.5f, 0.1f);
            var soil = R.Lit(new Color(0.36f, 0.22f, 0.13f), 0.05f);
            waterMat = R.Lit(new Color(0.45f, 0.45f, 0.47f), 0.3f); // dry channel until the pump is on

            ProcMesh.Prim(PrimitiveType.Cube, "Floor", t, new Vector3(0, -0.1f, 0), new Vector3(W, 0.2f, D), R.Floor);
            // low white walls + tall glass walls and a glass roof with white frames (sunlight comes in)
            foreach (var (pos, size) in new[] {
                (new Vector3(0, 0.7f, D / 2), new Vector3(W, 1.4f, 0.3f)), (new Vector3(0, 0.7f, -D / 2), new Vector3(W, 1.4f, 0.3f)),
                (new Vector3(W / 2, 0.7f, 0), new Vector3(0.3f, 1.4f, D)), (new Vector3(-W / 2, 0.7f, 0), new Vector3(0.3f, 1.4f, D)) })
                ProcMesh.Prim(PrimitiveType.Cube, "LowWall", t, pos, size, white);
            foreach (var (pos, size) in new[] {
                (new Vector3(0, 1.4f + (H - 1.4f) / 2, D / 2), new Vector3(W, H - 1.4f, 0.1f)), (new Vector3(0, 1.4f + (H - 1.4f) / 2, -D / 2), new Vector3(W, H - 1.4f, 0.1f)),
                (new Vector3(W / 2, 1.4f + (H - 1.4f) / 2, 0), new Vector3(0.1f, H - 1.4f, D)), (new Vector3(-W / 2, 1.4f + (H - 1.4f) / 2, 0), new Vector3(0.1f, H - 1.4f, D)),
                (new Vector3(0, H, 0), new Vector3(W, 0.1f, D)) })
                ProcMesh.Prim(PrimitiveType.Cube, "Glass", t, pos, size, glass);
            for (int i = -3; i <= 3; i++) // window frames
            {
                ProcMesh.Prim(PrimitiveType.Cube, "FrameN", t, new Vector3(i * 2f, 3.9f, D / 2 - 0.08f), new Vector3(0.14f, 5f, 0.12f), frame, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "FrameS", t, new Vector3(i * 2f, 3.9f, -D / 2 + 0.08f), new Vector3(0.14f, 5f, 0.12f), frame, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "FrameE", t, new Vector3(W / 2 - 0.08f, 3.9f, i * 2f), new Vector3(0.12f, 5f, 0.14f), frame, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "FrameW", t, new Vector3(-W / 2 + 0.08f, 3.9f, i * 2f), new Vector3(0.12f, 5f, 0.14f), frame, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "RoofX", t, new Vector3(i * 2f, H - 0.1f, 0), new Vector3(0.14f, 0.14f, D), frame, null, false);
                ProcMesh.Prim(PrimitiveType.Cube, "RoofZ", t, new Vector3(0, H - 0.1f, i * 2f), new Vector3(W, 0.14f, 0.14f), frame, null, false);
            }
            // warm "sunlight" coming through the roof
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(i * 3.5f, H - 0.6f, k * 3.5f);
                    l.type = LightType.Point; l.range = 12; l.intensity = 3.4f; l.color = new Color(1f, 0.93f, 0.8f); l.shadows = LightShadows.None;
                }

            // three soil beds with water channels between them
            for (int b = -1; b <= 1; b++)
            {
                float x = b * 4.2f;
                ProcMesh.Prim(PrimitiveType.Cube, "BedRim", t, new Vector3(x, 0.3f, 0.6f), new Vector3(2.8f, 0.6f, 9.4f), white);
                var bed = ProcMesh.Prim(PrimitiveType.Cube, "Soil", t, new Vector3(x, 0.62f, 0.6f), new Vector3(2.5f, 0.06f, 9.1f), soil);
                var use = Interactable.Add(bed, "Plant", "potato seeds", Use); use.Range = 5f; beds.Add(use);
                for (int k = 0; k < 5; k++)
                {
                    var p = new GameObject("Plant").transform; p.SetParent(t, false); p.localPosition = new Vector3(x + (k % 2 == 0 ? -0.45f : 0.45f), 0.65f, -3.2f + k * 1.9f);
                    if (b == 1) ChiliPlant(p, b * 5 + k); else PotatoPlant(p, b * 5 + k);
                    p.localScale = Vector3.zero; plants.Add(p);
                    for (int s = 0; s < 3; s++) // potatoes, shown when ready to harvest
                    {
                        var pot = ProcMesh.Prim(PrimitiveType.Sphere, "Potato", t, p.localPosition + new Vector3(-0.3f + s * 0.3f, 0.06f, 0.35f), new Vector3(0.24f, 0.18f, 0.2f), R.Lit(new Color(0.62f, 0.45f, 0.26f), 0.2f), null, false);
                        pot.SetActive(false); potatoes.Add(pot);
                    }
                }
                // LED grow lights (pink = red + blue light, the colours plants use most; NASA's Veggie garden uses the same)
                ProcMesh.Prim(PrimitiveType.Cube, "GrowLight", t, new Vector3(x, 3.1f, 0.6f), new Vector3(0.5f, 0.1f, 8.6f), R.Emissive(new Color(0.2f, 0.1f, 0.2f), new Color(2.6f, 0.7f, 2.8f)), null, false);
                for (int w = -1; w <= 1; w += 2) ProcMesh.Prim(PrimitiveType.Cylinder, "Wire", t, new Vector3(x, 3.9f + 0.7f, 0.6f + w * 3.8f), new Vector3(0.03f, 1.5f, 0.03f), R.HullDark, null, false);
                { var gl = new GameObject("GrowGlow").AddComponent<Light>(); gl.transform.SetParent(t, false); gl.transform.localPosition = new Vector3(x, 2.8f, 0.6f); gl.type = LightType.Point; gl.range = 5; gl.intensity = 1.6f; gl.color = new Color(1f, 0.45f, 1f); gl.shadows = LightShadows.None; }
                if (b < 1) // water channel
                {
                    var ch = ProcMesh.Prim(PrimitiveType.Cube, "WaterChannel", t, new Vector3(x + 2.1f, 0.04f, 0.6f), new Vector3(0.5f, 0.06f, 9.4f), waterMat, null, false);
                    water.Add(ch.GetComponent<Renderer>());
                }
            }
            // the water pump on the back wall (water = melted Mars ice from the shelter's machine)
            var pumpGo = new GameObject("WaterPump"); pumpGo.transform.SetParent(t, false); pumpGo.transform.localPosition = new Vector3(0, 0, D / 2 - 1.1f);
            var barrel = R.Model("K_machine_barrelLarge");
            if (barrel) { var b = Instantiate(barrel, pumpGo.transform, false); b.transform.localScale = Vector3.one * 2.4f; }
            else ProcMesh.Prim(PrimitiveType.Cylinder, "Tank", pumpGo.transform, new Vector3(0, 0.8f, 0), new Vector3(1.2f, 0.8f, 1.2f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Pipe", t, new Vector3(0, 0.15f, D / 2 - 2.2f), new Vector3(0.25f, 0.1f, 0.25f), R.CyanGlow, null, false);
            var pc = pumpGo.AddComponent<BoxCollider>(); pc.center = new Vector3(0, 1, 0); pc.size = new Vector3(2.2f, 2.2f, 1.6f);
            pump = Interactable.Add(pumpGo, "Turn on", "WATER PUMP (melted Mars ice)", Use, 0, false); pump.Range = 5f; pump.enabled = false;
            // the potato crate near the door
            var crateGo = ProcMesh.Prim(PrimitiveType.Cube, "Crate", t, new Vector3(4.6f, 0.45f, -D / 2 + 1.6f), new Vector3(1.6f, 0.9f, 1.1f), R.Lit(new Color(0.55f, 0.38f, 0.22f), 0.2f));
            cratePile = new GameObject("Pile"); cratePile.transform.SetParent(crateGo.transform, false);
            for (int i = 0; i < 9; i++) ProcMesh.Prim(PrimitiveType.Sphere, "Potato", cratePile.transform, new Vector3(-0.3f + (i % 3) * 0.3f, 0.55f, -0.25f + (i / 3) * 0.25f), new Vector3(0.18f, 0.2f, 0.25f), R.Lit(new Color(0.62f, 0.45f, 0.26f), 0.2f), null, false);
            cratePile.SetActive(false);
            crate = Interactable.Add(crateGo, "Eat", "fresh Mars potatoes", Use); crate.Range = 4f; crate.enabled = false;

            // big signs
            var sign = MarsWorld.World3DText(t, new Vector3(0, 3.6f, D / 2 - 0.2f), "PLANTATION", 7, new Color(0.5f, 1f, 0.5f));
            var sign2 = MarsWorld.World3DText(t, new Vector3(0, 2.6f, D / 2 - 0.2f), "Sunlight + Water + Soil = FOOD + OXYGEN", 3.6f, Color.white);
            sign.outlineWidth = sign2.outlineWidth = 0.25f; sign.outlineColor = sign2.outlineColor = new Color32(0, 0, 0, 220);

            // exit door (same sliding airlock door as the shelter)
            ProcMesh.Prim(PrimitiveType.Cube, "Doorway", t, new Vector3(-3.5f, 1.2f, -D / 2 + 0.17f), new Vector3(1.4f, 2.4f, 0.02f), R.Emissive(new Color(0.9f, 0.55f, 0.35f), new Color(1.6f, 0.85f, 0.5f)), null, false);
            var door = new GameObject("DoorPanel").transform; door.SetParent(t, false); door.localPosition = new Vector3(-3.5f, 1.2f, -D / 2 + 0.3f);
            ProcMesh.Prim(PrimitiveType.Cube, "Slab", door, Vector3.zero, new Vector3(1.5f, 2.45f, 0.1f), R.Panel);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", door, new Vector3(0, 0.9f, 0.06f), new Vector3(1.5f, 0.16f, 0.02f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Window", door, new Vector3(0, 0.4f, 0.06f), new Vector3(0.6f, 0.32f, 0.02f), R.Emissive(new Color(0.05f, 0.15f, 0.2f), new Color(0.2f, 0.9f, 1.3f)), null, false);
            var sd = door.gameObject.AddComponent<SlideDoor>(); sd.Closed = door.localPosition; sd.Slide = 1.55f;
            ExitPanel = door; ExitDoor = Interactable.Add(door.gameObject, "Go outside", "Mars base", null);
            Spawn = t.TransformPoint(new Vector3(-3.5f, 0.05f, -D / 2 + 1.6f)); SpawnYaw = 0;
            Room.SetActive(false);
        }

        /// <summary>Called by the story each time the player walks in.</summary>
        public IEnumerator OnEnter(Hud hud)
        {
            if(Game.ExploreBase){hud.Say("The grow beds need power and water. Load ice at the melt system, then use the pump.");yield break;}
            Objective(hud);
            if (told) yield break;
            told = true;
            yield return hud.SayWait("Welcome to the PLANTATION! Plants need LIGHT, WATER and good SOIL. On Mars all three are hard to get!", 4);
            yield return hud.SayWait("LIGHT: this room is under 2 metres of Mars soil to block radiation, so no sunlight comes in. Pink LED GROW LIGHTS give the plants light.", 5);
            yield return hud.SayWait("SOIL: Mars dirt has a salt called perchlorate that is bad for plants and people, so astronauts WASH it first.", 5);
            yield return hud.SayWait("WATER: we melt Mars ice. And the plants give back FOOD and OXYGEN. Let's grow POTATOES on one side and CHILI PEPPERS on the other!", 5);
        }

        void Objective(Hud hud)
        {
            if (Guide.I) return; // the story's kid checklist shows the steps
            if (modelMode)
            {
                string S2(int n, string txt) => state > n ? $"<color=#7FE07F><s>{txt}</s></color>" : state == n ? $"<b>{txt}</b>" : $"<color=#9FB6D6>{txt}</color>";
                hud.Objective("GROW YOUR FOOD", $"{S2(0, "1. Switch on the LED GROW LIGHTS (by the door)")}\n{S2(1, "2. Plant the seeds (E on both beds), then the WATER PUMP")}\n{S2(2, "3. Wait: the potatoes grow!")}\n{S2(3, "4. Harvest (E on the soil beds)")}\n{S2(4, "5. Eat the potatoes (harvest crate)")}");
                return;
            }
            string Step(int n, string s) => state > n ? $"<color=#7FE07F><s>{s}</s></color>" : state == n ? $"<b>{s}</b>" : $"<color=#9FB6D6>{s}</color>";
            hud.Objective("GROW YOUR FOOD", $"{Step(0, "1. Plant seeds (E on a soil bed)")}\n{Step(1, "2. Turn on the WATER PUMP")}\n{Step(2, "3. Wait: they grow!")}\n{Step(3, "4. Harvest (E on a bed)")}\n{Step(4, "5. Eat the potatoes (crate)")}");
        }

        void Use() { StartCoroutine(Step()); }

        IEnumerator Step()
        {
            var hud = Game.Hud;
            if (modelMode) { yield return StepModel(hud); yield break; }
            switch (state)
            {
                case 0: // plant
                    state = 1; Sfx.Play("build", 0.6f);
                    foreach (var p in plants) StartCoroutine(Grow(p, 0.18f, 0.5f));
                    foreach (var b in beds) b.Verb = "Harvest";
                    pump.enabled = true; foreach (var b in beds) b.enabled = false;
                    Objective(hud);
                    hud.Say("Seeds planted! Now they need WATER. Turn on the WATER PUMP at the back.", 4);
                    break;
                case 1: // water
                    state = 2; pump.enabled = false; Sfx.Play("powerup", 0.5f);
                    waterMat.SetColor("_BaseColor", new Color(0.25f, 0.6f, 1f)); waterMat.SetFloat("_Smoothness", 0.95f);
                    Objective(hud);
                    yield return hud.SayWait("Water from melted Mars ice flows to the plants. Now watch them grow in the sunlight!", 3);
                    for (int stage = 1; stage <= 2; stage++)
                    {
                        yield return new WaitForSeconds(4f);
                        Sfx.Play("pickup", 0.5f, 0.8f + stage * 0.2f);
                        foreach (var p in plants) { StartCoroutine(Grow(p, stage == 1 ? 0.55f : 1f, 1.2f)); FX.BurstSparks(p.position + Vector3.up * 0.4f, new Color(0.5f, 1f, 0.4f), 8); }
                    }
                    yield return new WaitForSeconds(1.5f);
                    foreach (var pot in potatoes) pot.SetActive(true);
                    state = 3; foreach (var b in beds) b.enabled = true;
                    Objective(hud);
                    hud.Say("The potatoes are ready! Press E on a bed to HARVEST them.", 4);
                    break;
                case 3: // harvest: the potatoes go into your bag, to cook in the shelter kitchen
                    if (!PotatoesToBag(hud, 8)) break;
                    PotatoesToBag(hud, 4, ChiliBed);
                    state = 0; Sfx.Play("pickup", 0.8f);
                    foreach (var pot in potatoes) pot.SetActive(false);
                    foreach (var p in plants) StartCoroutine(Grow(p, 0f, 0.6f));
                    foreach (var b in beds) { b.enabled = true; b.Verb = "Plant"; }
                    break;
                case 4: // eat
                    state = 0; crate.enabled = false; cratePile.SetActive(false);
                    foreach (var b in beds) { b.enabled = true; b.Verb = "Plant"; }
                    if (Game.Suit) Game.Suit.Eat(40);
                    Sfx.Play("success", 0.7f);
                    hud.Toast("YUM! FRESH MARS POTATOES", "Food gives you energy. Life support +40", "food", HC.Green);
                    AstroPass.Award("farm", "Grew your own food", 3); Ate?.Invoke();
                    Objective(hud);
                    yield return hud.SayWait("Real fact: in 2015 astronauts on the Space Station ate lettuce they grew in NASA's Veggie garden, under the same pink LED lights!", 5);
                    yield return hud.SayWait("And in 2017 scientists in Peru grew potatoes in a box that copied Mars conditions. Potatoes could really feed astronauts on Mars!", 5);
                    break;
            }
        }

        static Material leafA, leafB, stem;
        /// <summary>A leafy green potato plant: a short stem and a bunch of round leaves (real potato plants are bushy, about knee high).</summary>
        static void PotatoPlant(Transform p, int seed)
        {
            leafA = leafA ? leafA : R.Lit(new Color(0.28f, 0.68f, 0.24f), 0.35f);
            leafB = leafB ? leafB : R.Lit(new Color(0.42f, 0.8f, 0.3f), 0.35f);
            stem = stem ? stem : R.Lit(new Color(0.3f, 0.5f, 0.18f), 0.2f);
            var rng = new System.Random(seed * 31 + 7);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Stem", p, new Vector3(0, 0.22f, 0), new Vector3(0.07f, 0.22f, 0.07f), stem, null, false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + (float)rng.NextDouble(), r = i == 0 ? 0 : 0.22f + (float)rng.NextDouble() * 0.12f;
                var pos = new Vector3(Mathf.Cos(a) * r, 0.42f + (i == 0 ? 0.18f : (float)rng.NextDouble() * 0.12f), Mathf.Sin(a) * r);
                float s = i == 0 ? 0.4f : 0.3f + (float)rng.NextDouble() * 0.1f;
                ProcMesh.Prim(PrimitiveType.Sphere, "Leaf", p, pos, new Vector3(s, s * 0.6f, s), i % 2 == 0 ? leafA : leafB, null, false);
            }
        }

        static Material chiliRed, chiliGreen, chiliLeaf;
        /// <summary>A chili pepper plant: a thin stem, small dark leaves and long pointed peppers hanging down (red ones ripe, a few still green).</summary>
        static void ChiliPlant(Transform p, int seed)
        {
            chiliRed = chiliRed ? chiliRed : R.Lit(ChiliColor, 0.75f);
            chiliGreen = chiliGreen ? chiliGreen : R.Lit(new Color(0.25f, 0.55f, 0.12f), 0.7f);
            chiliLeaf = chiliLeaf ? chiliLeaf : R.Lit(new Color(0.16f, 0.45f, 0.14f), 0.35f);
            stem = stem ? stem : R.Lit(new Color(0.3f, 0.5f, 0.18f), 0.2f);
            var rng = new System.Random(seed * 17 + 3);
            float R01() => (float)rng.NextDouble();
            ProcMesh.Prim(PrimitiveType.Cylinder, "Stem", p, new Vector3(0, 0.25f, 0), new Vector3(0.04f, 0.25f, 0.04f), stem, null, false);
            for (int i = 0; i < 9; i++) // leaves: a loose bush
            {
                float a = i * 0.7f + R01(), r = 0.08f + R01() * 0.16f;
                var pos = new Vector3(Mathf.Cos(a) * r, 0.3f + R01() * 0.3f, Mathf.Sin(a) * r);
                float s = 0.12f + R01() * 0.08f;
                var leaf = ProcMesh.Prim(PrimitiveType.Sphere, "Leaf", p, pos, new Vector3(s, s * 0.35f, s * 1.8f), chiliLeaf, null, false);
                leaf.transform.localRotation = Quaternion.Euler(R01() * 30 - 15, a * Mathf.Rad2Deg, 0);
            }
            for (int i = 0; i < 7; i++) // peppers: long thin cones hanging down
            {
                float a = i * 0.9f + R01(), r = 0.1f + R01() * 0.14f;
                var pos = new Vector3(Mathf.Cos(a) * r, 0.22f + R01() * 0.25f, Mathf.Sin(a) * r);
                var pep = ProcMesh.Prim(PrimitiveType.Capsule, "Pepper", p, pos, new Vector3(0.045f, 0.075f, 0.045f), i % 3 == 2 ? chiliGreen : chiliRed, null, false);
                pep.transform.localRotation = Quaternion.Euler(R01() * 30 - 15, 0, R01() * 30 - 15);
            }
        }
        /// <summary>For screenshots: show fully grown plants with potatoes.</summary>
        public void ShowGrown() { if (modelMode) { for (int b = 0; b < 2; b++) { foreach (var p in bedPlants[b]) SetGrowth(p, 1); foreach (var f in bedFood[b]) if (f) f.SetActive(true); } foreach (var gm in growMats) gm.SetColor("_EmissionColor", new Color(2.8f, 0.7f, 3f)); foreach (var gl in growLights) gl.intensity = 2.2f; return; } foreach (var p in plants) p.localScale = Vector3.one; foreach (var pot in potatoes) pot.SetActive(true); waterMat.SetColor("_BaseColor", new Color(0.25f, 0.6f, 1f)); }

        IEnumerator StepModel(Hud hud)
        {
            switch (state)
            {
                case 0: // LED grow lights on
                    if (!HasPower()) { hud.Say("No power! The LED lamps need electricity. Lay a CABLE from the solar JUNCTION BOX to the PLANTATION socket outside.", 5); Sfx.Play("error", 0.5f); yield break; }
                    if (calibrating) yield break;
                    if (BeforeLights != null && !lightsCalibrated) { calibrating = true; yield return BeforeLights(); calibrating = false; lightsCalibrated = true; }
                    state = 1; ledSwitch.enabled = false; pump.enabled = false; Sfx.Play("powerup", 0.6f);
                    foreach (var gm in growMats) gm.SetColor("_EmissionColor", new Color(2.8f, 0.7f, 3f));
                    foreach (var gl in growLights) gl.intensity = 2.2f;
                    sown[0] = sown[1] = false;
                    foreach (var b in beds) { b.enabled = true; b.Verb = "Plant seeds in"; }
                    Objective(hud);
                    hud.Say("Pink LED light! Plants use mostly RED and BLUE light, so that is all we give them. Now PLANT: press E on the POTATO bed and on the CHILI bed.", 5);
                    break;
                case 1: // water
                    state = 2; pump.enabled = false; Sfx.Play("powerup", 0.5f, 0.8f);
                    Objective(hud);
                    yield return hud.SayWait("Water from melted Mars ice flows through the channels to every plant. Now they grow!", 3);
                    float[] size = { 0.4f, 0.72f, 1f };
                    for (int g = 1; g <= 3; g++)
                    {
                        yield return new WaitForSeconds(2.2f);
                        Sfx.Play("pickup", 0.5f, 0.8f + g * 0.15f);
                        for (int b = 0; b < 2; b++) for (int i = 0; i < bedPlants[b].Count; i++)
                        {
                            var p = bedPlants[b][i]; StartCoroutine(GrowPlant(p, size[g - 1], 1.4f, i * 0.04f));
                            if (i % 3 == g % 3) FX.BurstSparks(p.position + Vector3.up * 0.3f * size[g - 1], new Color(0.5f, 1f, 0.4f), 4);
                        }
                        if (g == 3) for (int b = 0; b < 2; b++) foreach (var f in bedFood[b]) if (f) f.SetActive(true); // the potatoes swell, the peppers turn red
                        hud.Toast($"GROWING… {g * 33 + 1}%", g == 1 ? "First leaves! The roots drink the water." : g == 2 ? "Bigger! Leaves use the light to make sugar." : "Ripe! Potatoes under the soil, red peppers on the chili.", "food", HC.Green);
                    }
                    yield return new WaitForSeconds(1.6f);
                    picked[0] = picked[1] = 0;
                    state = 3; foreach (var b in beds) { b.enabled = true; b.Verb = $"Harvest (1 of {PicksPerBed})"; }
                    Objective(hud);
                    hud.Say("Ready! Press E on the POTATO bed 3 times, then on the CHILI bed 3 times.", 5);
                    break;
                case 3: // harvest happens bed by bed (Pick)
                    break;
                case 4: // eat
                    state = 1; crate.enabled = false; cratePile.SetActive(false); pump.enabled = true; // lights stay on: water again to grow more
                    if (Game.Suit) Game.Suit.Eat(40);
                    Sfx.Play("success", 0.7f);
                    hud.Toast("YUM! FRESH MARS POTATOES", "Food gives you energy. Life support +40", "food", HC.Green);
                    AstroPass.Award("farm", "Grew your own food", 3); Ate?.Invoke();
                    Objective(hud);
                    yield return hud.SayWait("Real fact: in 2015 astronauts on the Space Station ate lettuce they grew in NASA's Veggie garden, under pink LED lights!", 5);
                    yield return hud.SayWait("And in 2017 scientists in Peru grew potatoes in a box that copied Mars conditions. Potatoes could really feed astronauts!", 5);
                    break;
            }
        }

        // ================================================================== plants that grow from seeds (the model room)
        /// <summary>A row of plants along the trough (box b, world space): potatoes in bed 0, chili in bed 1. All start as bare soil.</summary>
        void PlantRow(Transform row, Bounds b, int bed)
        {
            bool chili = bed == ChiliBed;
            bool alongX = b.size.x >= b.size.z; float len = alongX ? b.size.x : b.size.z, wid = alongX ? b.size.z : b.size.x;
            int n = Mathf.Clamp(Mathf.RoundToInt(len / (chili ? 0.42f : 0.52f)), 3, 16), rows = wid > 0.7f ? 2 : 1;
            float scale = Mathf.Clamp(b.size.y / 0.6f, 0.8f, 1.4f);
            var tuber = R.Lit(new Color(0.62f, 0.45f, 0.27f), 0.25f);
            for (int i = 0; i < n; i++)
                for (int r = 0; r < rows; r++)
                {
                    float u = (i + 0.5f) / n - 0.5f, v = rows == 1 ? 0 : (r == 0 ? -0.22f : 0.22f);
                    var w = b.center + (alongX ? new Vector3(u * len, 0, v * wid) : new Vector3(v * wid, 0, u * len)); w.y = b.min.y;
                    var p = new GameObject(chili ? "Chili" : "Potato").transform; p.SetParent(row, true); p.position = w; p.localScale = Vector3.one * scale;
                    p.rotation = Quaternion.Euler(0, (i * 53 + r * 97) % 360, 0);
                    var body = new GameObject("Plant").transform; body.SetParent(p, false);
                    int seed = bed * 100 + i * 2 + r;
                    if (C_Models.Has(chili ? "chili_plant" : "potato_plant")) ModelPlant(body, chili, bed, (i * 53 + r * 97) % 360);
                    else if (chili) { ChiliPlant(body, seed); foreach (Transform c in body) if (c.name == "Pepper") { c.gameObject.SetActive(false); bedFood[bed].Add(c.gameObject); } }
                    else
                    {   PotatoPlant(body, seed);   // 3 potatoes peeking out of the soil around the stem
                        var pots = new GameObject("Potatoes").transform; pots.SetParent(p, false);
                        for (int k = 0; k < 3; k++)
                        {
                            float a = k * 2.1f + i; float s = 0.09f + 0.02f * ((i + k) % 3);
                            ProcMesh.Prim(PrimitiveType.Sphere, "Potato", pots, new Vector3(Mathf.Cos(a) * 0.17f, 0.015f, Mathf.Sin(a) * 0.17f), new Vector3(s * 1.25f, s * 0.8f, s), tuber, new Vector3(0, a * 40f, 0), false);
                        }
                        pots.gameObject.SetActive(false); bedFood[bed].Add(pots.gameObject);
                    }
                    body.localScale = Vector3.zero;
                    bedPlants[bed].Add(p);
                }
        }
        /// <summary>The team's plant model (chili_plant / potato_plant). Its food (the peppers / the potato tubers) shows at harvest time.</summary>
        void ModelPlant(Transform body, bool chili, int bed, float yaw)
        {
            var g = Util.PlaceModel(chili ? "P_Models/chili_plant" : "P_Models/potato_plant", body.position, chili ? 0.62f : 0.55f, yaw, body, true);
            foreach (var c in g.GetComponentsInChildren<Transform>(true))
                if (c.name == (chili ? "peppers" : "tubers")) { c.gameObject.SetActive(false); bedFood[bed].Add(c.gameObject); break; }
        }
        static void SetGrowth(Transform p, float g) { var body = p.Find("Plant"); if (body) { body.localScale = Vector3.one * g; body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity; } }
        static IEnumerator GrowPlant(Transform p, float to, float d, float delay = 0)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var body = p.Find("Plant"); if (!body) yield break;
            float from = body.localScale.x, t = 0;
            while (t < d) { t += Time.deltaTime; body.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, Tween.Back(t / d)); body.localRotation = Quaternion.Euler(Mathf.Sin(t * 9f) * 4f * (1 - t / d), 0, 0); yield return null; }
            body.localScale = Vector3.one * to; body.localRotation = Quaternion.identity;
        }
        /// <summary>E on a soil bed: plant the seeds (lights on) or harvest (ripe).</summary>
        void BedUse(int bed)
        {
            if (state == 1 && modelMode && !sown[bed]) { StartCoroutine(Sow(bed)); return; }
            if (state == 3) Pick(bed);
        }
        /// <summary>Planting, plant by plant along the bed: a seed (chili) or a small seed potato drops into the soil, a puff of soil, a tiny sprout.</summary>
        IEnumerator Sow(int bed)
        {
            sown[bed] = true; beds[bed].enabled = false;
            var hud = Game.Hud; bool chili = bed == ChiliBed;
            var seedMat = chili ? R.Lit(new Color(0.95f, 0.86f, 0.55f), 0.3f) : R.Lit(new Color(0.66f, 0.5f, 0.3f), 0.25f);
            Sfx.Play("whoosh", 0.3f, 1.6f);
            foreach (var p in bedPlants[bed])
            {
                var s = ProcMesh.Prim(PrimitiveType.Sphere, "Seed", p, Vector3.up * 0.45f, Vector3.one * (chili ? 0.035f : 0.09f) / Mathf.Max(0.01f, p.localScale.x), seedMat, null, false).transform;
                StartCoroutine(DropSeed(s, p));
                yield return new WaitForSeconds(0.08f);
            }
            yield return new WaitForSeconds(0.6f);
            hud.Toast(chili ? "CHILI SEEDS PLANTED" : "SEED POTATOES PLANTED", chili ? "Tiny chili seeds go 1 cm deep into the soil." : "Farmers plant small pieces of potato: every piece grows a new plant!", chili ? "chili" : "food", HC.Green);
            if (sown[0] && sown[1]) { pump.enabled = true; Objective(hud); hud.Say("Both beds are planted! Now turn on the WATER PUMP at the big tank.", 4); }
            else hud.Say(chili ? "Now plant the POTATO bed too!" : "Now plant the CHILI bed too!", 3);
        }
        IEnumerator DropSeed(Transform s, Transform p)
        {
            var a = s.localPosition;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f) { s.localPosition = Vector3.Lerp(a, Vector3.up * 0.01f, t * t); yield return null; }
            FX.BurstSparks(p.position + Vector3.up * 0.04f, new Color(0.42f, 0.28f, 0.18f), 5);
            Sfx.Play("step", 0.12f, 1.6f);
            Destroy(s.gameObject);
            yield return GrowPlant(p, 0.14f, 0.5f); // a tiny green sprout
        }
        /// <summary>Harvest one plant: it comes up out of the soil with its food, shrinks away, and the soil is bare again.</summary>
        IEnumerator PullUp(Transform p, int bed)
        {
            var body = p.Find("Plant"); var pots = p.Find("Potatoes");
            Sfx.Play("whoosh", 0.25f, 1.3f);
            FX.BurstSparks(p.position + Vector3.up * 0.05f, new Color(0.42f, 0.28f, 0.18f), 8);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.55f)
            {
                float k = Tween.EaseOut(t), up = Mathf.Sin(t * Mathf.PI * 0.5f) * 0.35f;
                if (body) { body.localPosition = Vector3.up * up; body.localRotation = Quaternion.Euler(18f * k, 0, 8f * k); body.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t * t); }
                if (pots) { pots.localPosition = Vector3.up * up; pots.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t * t); }
                yield return null;
            }
            SetGrowth(p, 0);
            if (pots) { pots.gameObject.SetActive(false); pots.localPosition = Vector3.zero; pots.localScale = Vector3.one; }
            if (bed == ChiliBed && body) foreach (Transform c in body) if (c.name == "Pepper") c.gameObject.SetActive(false);
        }
        /// <summary>A potato (or a chili pepper) jumps out of the bed and flies into your bag (the camera).</summary>
        IEnumerator FlyToBag(Vector3 from, bool chili, float delay)
        {
            yield return new WaitForSeconds(delay);
            var cam = Game.Cam ? Game.Cam.transform : null; if (!cam) yield break;
            var go = chili ? ProcMesh.Prim(PrimitiveType.Capsule, "FlyChili", null, from, new Vector3(0.05f, 0.08f, 0.05f), R.Lit(ChiliColor, 0.75f), null, false)
                           : ProcMesh.Prim(PrimitiveType.Sphere, "FlyPotato", null, from, new Vector3(0.12f, 0.09f, 0.1f), R.Lit(new Color(0.62f, 0.45f, 0.27f), 0.25f), null, false);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.6f)
            {
                var to = cam.position - cam.up * 0.45f + cam.forward * 0.3f;
                go.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                go.transform.Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(go);
        }

        static IEnumerator Grow(Transform p, float to, float d)
        {
            float from = p.localScale.x, t = 0;
            while (t < d) { t += Time.deltaTime; p.localScale = Vector3.one * Mathf.Lerp(from, to, Tween.Back(t / d)); yield return null; }
            p.localScale = Vector3.one * to;
        }
    }
}
