using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    public static class IceTunnel
    {
        const int Bays = 40;
        const float Step = 0.75f;

        // Counterclockwise from the left edge of the floor, viewed in XY.
        static readonly Vector2[] Profile = {
            new(-1.75f, 0), new(0, 0), new(1.78f, 0), new(2.07f, .28f),
            new(2.13f, .84f), new(2.17f, 1.33f), new(2.05f, 2.28f),
            new(1.58f, 2.94f), new(0, 3.21f), new(-1.5f, 3.01f),
            new(-2.03f, 2.34f), new(-2.18f, 1.4f), new(-2.10f, .91f), new(-2.03f, .28f)
        };

        static float Centre(float z) => 1.85f * (1f - Mathf.Cos(z * .148f));

        public static void Build()
        {
            if (BuildFromModel()) return; // the finished GLB model (Assets/Paid/Resources/Paid/UndergroundIceTunnel.glb)
            BuildInCode();
            // the ice pick and the light switch are not used any more: the mine is lit and you dig straight away
            foreach (var it in new[] { MarsWorld.PickHead, MarsWorld.PickHandle, MarsWorld.MineSwitch }) if (it) it.gameObject.SetActive(false);
            MarsWorld.PickHead = MarsWorld.PickHandle = MarsWorld.MineSwitch = null;
        }

        /// <summary>The tunnel from the GLB file: the same mine, as one finished model. Its parts have names
        /// ("Excavated rock", "Dusty ice seam", "Main ice seam", "Mine light", "Work lamp diffuser", "Winch cage", "Cage controls").</summary>
        static bool BuildFromModel()
        {
            var prefab = R.Model("P_UndergroundIceTunnel"); if (!prefab) return false;
            var mine = new GameObject("IceMine");
            mine.transform.position = MarsWorld.MineOrigin;
            MarsWorld.Mine = mine; MarsWorld.Cave = mine.transform;
            MarsWorld.MineLights.Clear(); MarsWorld.MineBulbs.Clear(); MarsWorld.WallIce.Clear();
            MarsWorld.PickHead = MarsWorld.PickHandle = MarsWorld.MineSwitch = null;
            var inst = Object.Instantiate(prefab, mine.transform, false); inst.name = "UndergroundIceTunnel";
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l); // our own lamps below (the file's light units differ)
            Transform cage = null, rock = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Ice pick") || n.StartsWith("Lighting breaker") || n.StartsWith("Dusty ice seam")) { t.gameObject.SetActive(false); continue; } // not used any more (no hand digging: the AUTO DRILL finds the ice)
                if (n.StartsWith("Tunnel steelwork")) NoShelves(t);
                if (n == "Excavated rock") rock = t;
                if (n.StartsWith("Excavated rock") || n.StartsWith("Tunnel steelwork"))
                    foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                else if (n.StartsWith("Dusty ice seam") || n.StartsWith("Main ice seam"))
                {   // a touch zone around each ice seam, so HOLD E finds it
                    var b = Util.Bounds(t.gameObject); var bc = t.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true;
                    bc.center = t.InverseTransformPoint(b.center); bc.size = Vector3.Max(b.size, Vector3.one * 0.6f);
                    if (n.StartsWith("Main")) MarsWorld.CaveIce = t.gameObject; else MarsWorld.WallIce.Add(t.gameObject);
                }
                else if (n.StartsWith("Work lamp diffuser")) { var r = t.GetComponentInChildren<Renderer>(); if (r) MarsWorld.MineBulbs.Add(r); }
                else if (n.StartsWith("Mine light"))
                {
                    bool atCage = t.localPosition.y < 2f; // the small green light by the winch cage
                    var l = t.GetComponent<Light>(); if (!l) l = t.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None;
                    l.color = atCage ? new Color(.48f, 1f, .63f) : new Color(1f, .87f, .73f); l.range = atCage ? 2.5f : 8.6f; l.intensity = atCage ? .8f : 5f;
                    MarsWorld.MineLights.Add(l);
                }
                else if (n == "Winch cage") cage = t;
                else if (n.StartsWith("Cage controls"))
                {
                    MarsWorld.MineExit = Interactable.Add(t.gameObject, "Ride up", "the WINCH CAGE (back to the surface)", null);
                    MarsWorld.MineExit.Range = 4f;
                }
            }
            if (cage) MarsWorld.MineSpawn = cage.position + Vector3.up * .17f; else MarsWorld.MineSpawn = mine.transform.position + new Vector3(0, .2f, 1.4f);
            MarsWorld.MineSpawnYaw = 0; // the tunnel goes on along +Z
            // the ICE DRILL stands near the main ice seam at the end of the tunnel
            MarsWorld.PlaceIceDrill(mine.transform, MarsWorld.CaveIce ? MarsWorld.CaveIce.transform.position : mine.transform.position + Vector3.forward * 26f);
            MarsWorld.PlaceMineTools(mine.transform); // the hand-drill rack by the cage and the ice bin by the drill
            IceCave.Build(mine.transform, rock); // the team's ICE CAVE models at the far end of the tunnel (when they are there)
            MarsWorld.LightMine(true);
            mine.SetActive(false);
            return true;
        }

/// <summary>The two grey SHELVES (flat "tables" about 0.85 m high along the walls, 5 m and 8 m into the tunnel) are not
        /// used: their two boxes are taken out of the steelwork mesh (found by where they are; glTF x is mirrored in Unity,
        /// so both sides are checked).</summary>
        static void NoShelves(Transform steel)
        {
            var boxes = new[] { new Vector4(-2.64f, 4.91f, -1.91f, 5.89f), new Vector4(0.08f, 7.91f, 0.81f, 8.89f) }; // x0, z0, x1, z1 (file space)
            bool In(Vector3 v)
            {
                if (v.y < 0.75f || v.y > 0.92f) return false;
                foreach (var bx in boxes)
                    foreach (float sx in new[] { 1f, -1f })
                    {
                        float x0 = Mathf.Min(bx.x * sx, bx.z * sx) - 0.03f, x1 = Mathf.Max(bx.x * sx, bx.z * sx) + 0.03f;
                        if (v.x >= x0 && v.x <= x1 && v.z >= bx.y - 0.03f && v.z <= bx.w + 0.03f) return true;
                    }
                return false;
            }
            foreach (var mf in steel.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh; if (!mesh || !mesh.isReadable) { Debug.Log("[IceTunnel] steelwork mesh not readable: shelves stay"); continue; }
                var vs = mesh.vertices; Mesh copy = null; int cut = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var tri = mesh.GetTriangles(sm); var keep = new List<int>(tri.Length);
                    for (int i = 0; i < tri.Length; i += 3)
                    {
                        if (In(vs[tri[i]]) && In(vs[tri[i + 1]]) && In(vs[tri[i + 2]])) { cut++; continue; }
                        keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
                    }
                    if (keep.Count == tri.Length) continue;
                    if (!copy) { copy = Object.Instantiate(mesh); copy.name = mesh.name + " (no shelves)"; }
                    copy.SetTriangles(keep, sm);
                }
                if (copy) mf.sharedMesh = copy;
                Debug.Log($"[IceTunnel] shelves removed: {cut} triangles");
            }
        }

        static void BuildInCode()
        {
            var mine = new GameObject("IceMine");
            mine.SetActive(false);
            mine.transform.position = MarsWorld.MineOrigin;
            MarsWorld.Mine = mine;
            MarsWorld.Cave = mine.transform;
            MarsWorld.MineLights.Clear();
            MarsWorld.MineBulbs.Clear();
            MarsWorld.WallIce.Clear();

            var rings = CutRock(mine.transform);
            MakeDeposits(mine.transform, rings);
            FitOut(mine.transform);
            MarsWorld.LightMine(true);
        }

        static Vector3[,] CutRock(Transform root)
        {
            var basalt = R.LitTex("rock_boulder_dry_diff", "rock_boulder_dry_nor", new Color(.68f, .43f, .34f), .68f, .17f);
            var soil = R.LitTex("red_laterite_soil_stones_diff", "red_laterite_soil_stones_nor", new Color(.75f, .59f, .51f), .83f, .1f);
            var shale = R.LitTex("rock_boulder_dry_diff", "rock_boulder_dry_nor", new Color(.53f, .32f, .28f), .93f, .13f);
            var rock = new Geometry(basalt, soil, shale);
            int sides = Profile.Length;
            var rings = new Vector3[Bays + 1, sides];
            for (int i = 0; i <= Bays; i++)
            {
                float z = i * Step;
                for (int j = 0; j < sides; j++)
                {
                    var p = Profile[j];
                    float rough = Mathf.PerlinNoise(z * .81f + 3f, j * 1.7f) - .5f;
                    float bed = .12f * Mathf.Sin(z * .65f + p.x) + .08f * Mathf.Sin(z * 1.7f - p.x);
                    float y = p.y + (p.y > 0 ? bed + .19f * rough : .035f * rough);
                    // Raise the first three metres of roof into a blind, rock-capped shaft.
                    if (i <= 3 && j >= 7 && j <= 9) y += 4.6f;
                    rings[i, j] = new Vector3(Centre(z) + p.x + .32f * rough, y, z);
                }
            }

            for (int i = 0; i < Bays; i++)
            {
                float v = 0;
                for (int j = 0; j < sides; j++)
                {
                    int next = (j + 1) % sides;
                    float width = Vector2.Distance(Profile[j], Profile[next]);
                    int layer = j <= 2 || j == 13 ? 1 : j == 4 || j == 11 ? 2 : 0;
                    rock.Quad(layer, rings[i, j], rings[i + 1, j], rings[i + 1, next], rings[i, next],
                        new Vector2(i * Step, v), new Vector2(Step, width));
                    v += width;
                }
            }

            foreach (int end in new[] { 0, Bays })
            {
                var middle = new Vector3(Centre(end * Step), end == 0 ? 2.9f : 1.4f, end * Step);
                for (int j = 0; j < sides; j++)
                {
                    var a = rings[end, j];
                    var b = rings[end, (j + 1) % sides];
                    if (end == Bays) (a, b) = (b, a);
                    rock.Triangle(0, middle, a, b, middle, a, b);
                }
            }
            var shell = rock.Make("Excavated rock", root, smooth: true);
            shell.AddComponent<MeshCollider>().sharedMesh = shell.GetComponent<MeshFilter>().sharedMesh;
            return rings;
        }

        // Sample the actual two triangles of a rock panel so a vein follows its bedding.
        static Vector3 Surface(Vector3[,] rings, int edge, float z, float across)
        {
            int i = Mathf.Min(Mathf.FloorToInt(z / Step), Bays - 1);
            int next = (edge + 1) % Profile.Length;
            float along = z / Step - i;
            var a = rings[i, edge];
            var c = rings[i + 1, next];
            if (along >= across)
                return (1 - along) * a + (along - across) * rings[i + 1, edge] + across * c;
            return (1 - across) * a + along * c + (across - along) * rings[i, next];
        }

        static void MakeDeposits(Transform root, Vector3[,] rings)
        {
            // Use fine rock relief across the grey ice and leave narrow sediment inclusions.
            var ice = R.LitTex("rock_boulder_dry_diff", "rock_boulder_dry_nor", new Color(.91f, .95f, .98f), .82f, .36f);
            ice.SetFloat("_BumpScale", .48f);
            var silt = new Material(ice);
            silt.SetColor("_BaseColor", new Color(.62f, .56f, .52f));
            var frost = new Material(ice);
            frost.SetColor("_BaseColor", new Color(.75f, .77f, .79f));
            int[] edges = { 4, 11, 0, 5, 12, 4, 1, 11, 5, 12, 0, 4, 11, 5, 1, 12, 4, 0 };
            for (int n = 0; n < edges.Length; n++)
            {
                bool main = n == edges.Length - 1;
                float z = 4.45f + n * 1.43f;
                int edge = edges[n];
                var centre = Surface(rings, edge, z, .5f);
                var step = Profile[(edge + 1) % Profile.Length] - Profile[edge];
                Vector3 inward = new Vector3(-step.y, step.x, 0).normalized;
                var seam = new Geometry(ice, silt, frost);
                const int slices = 12;
                var rows = new Vector3[slices + 1, 5];
                for (int i = 0; i <= slices; i++)
                {
                    float t = i / (float)slices;
                    float at = z + (t - .5f) * (main ? 2.5f : 1.65f + .34f * Mathf.Sin(n));
                    float width = (.055f + .83f * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.PI * t)), .75f)) *
                        (.78f + .18f * Mathf.Sin(17 * t + n) + .10f * Mathf.Cos(35 * t - n));
                    float mid = .5f + .11f * Mathf.Sin(t * 8 + n);
                    for (int band = 0; band < 5; band++)
                    {
                        float offset = band == 0 ? -.5f : band == 1 ? -.15f : band == 2 ? -.07f : band == 3 ? .27f : .5f;
                        float lip = band == 0 || band == 4 ? .008f : .021f + width * .034f;
                        rows[i, band] = Surface(rings, edge, at, mid + width * offset) - centre + inward * lip;
                    }
                }
                for (int i = 0; i < slices; i++)
                    for (int band = 0; band < 4; band++)
                        seam.Quad(band == 1 ? 1 : band == 3 ? 2 : 0, rows[i, band], rows[i + 1, band],
                            rows[i + 1, band + 1], rows[i, band + 1], new Vector2(n * .27f + i * .16f, n * .37f + band * .09f), new Vector2(.16f, .09f));
                var patch = seam.Make(main ? "Main ice seam" : "Dusty ice seam", root, smooth: true);
                patch.transform.localPosition = centre;
                var bounds = patch.GetComponent<MeshFilter>().sharedMesh.bounds;
                var target = patch.AddComponent<BoxCollider>();
                target.center = bounds.center;
                target.size = Vector3.Max(bounds.size, Vector3.one * .16f);
                target.isTrigger = true;
                if (main) MarsWorld.CaveIce = patch;
                else MarsWorld.WallIce.Add(patch);
            }
        }

        static void FitOut(Transform root)
        {
            var steel = R.Lit(new Color(.42f, .45f, .46f), .46f, .66f);
            var oxide = R.Lit(new Color(.67f, .30f, .115f), .31f, .45f);
            var rubber = R.Lit(new Color(.095f, .084f, .077f), .24f);
            var tread = R.LitTex("metal_plate_diff", "metal_plate_nor", new Color(.84f, .87f, .9f), 3f, .47f, .56f);
            var metal = new Geometry(steel, oxide, rubber, tread);
            var lensOff = R.Lit(new Color(.29f, .28f, .24f));
            for (int bay = 1; bay <= 9; bay++)
            {
                float z = bay * 3f;
                var frame = new Vector3(Centre(z), 0, z);
                foreach (int side in new[] { -1, 1 })
                {
                    var foot = frame + new Vector3(side * 1.87f, .03f, 0);
                    var shoulder = frame + new Vector3(side * 1.82f, 2.29f, 0);
                    var top = frame + new Vector3(side * 1.40f, 2.78f, 0);
                    metal.Box(0, foot, new Vector3(.33f, .08f, .32f), Quaternion.identity);
                    metal.Girder(foot, shoulder);
                    metal.Girder(shoulder, top);
                    Box(root, (foot + shoulder) * .5f, new Vector3(.18f, 2.26f, .18f));
                }
                metal.Girder(frame + new Vector3(-1.45f, 2.78f, 0), frame + new Vector3(1.45f, 2.78f, 0));
                Box(root, frame + Vector3.up * 2.78f, new Vector3(2.90f, .19f, .18f));
                if (bay % 2 == 1)
                {
                    var at = frame + new Vector3(bay % 4 == 1 ? -.96f : .96f, 2.65f, 0);
                    metal.Box(2, at, new Vector3(.46f, .14f, .26f), Quaternion.identity);
                    var lens = ProcMesh.Prim(PrimitiveType.Cube, "Work lamp diffuser", root, at - Vector3.up * .085f,
                        new Vector3(.38f, .055f, .21f), lensOff, null, false);
                    MarsWorld.MineBulbs.Add(lens.GetComponent<Renderer>());
                    Lamp(root, at - Vector3.up * .23f, new Color(1f, .87f, .73f), 8.6f, 5f);
                }
            }
            for (int cable = 0; cable < 2; cable++)
            {
                Vector3 CablePoint(int i)
                {
                    float z = i * .5f;
                    float sag = Mathf.Sin(Mathf.PI * (z % 3f) / 3f);
                    return new Vector3(Centre(z) - 1.79f + .025f * sag, 2.09f - .09f * cable - .14f * sag, z);
                }
                for (int i = 1; i < 59; i++) metal.Bar(2, CablePoint(i - 1), CablePoint(i), .037f, .037f);
            }

            var cage = new GameObject("Winch cage").transform;
            cage.SetParent(root, false);
            var landing = new Vector3(Centre(1.4f), 0, 1.4f);
            cage.localPosition = landing;
            metal.Box(3, landing + Vector3.up * .07f, new Vector3(1.72f, .14f, 1.66f), Quaternion.identity);
            metal.Box(0, landing + Vector3.up * 2.33f, new Vector3(1.72f, .1f, 1.66f), Quaternion.identity);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                    metal.Box(1, landing + new Vector3(side * .82f, 1.19f, end * .78f), new Vector3(.07f, 2.32f, .07f), Quaternion.identity);
                foreach (float y in new[] { .38f, .87f, 1.36f })
                    metal.Box(0, landing + new Vector3(side * .82f, y, 0), new Vector3(.045f, .045f, 1.56f), Quaternion.identity);
                metal.Bar(0, landing + new Vector3(side * .7f, 2.38f, 0), landing + Vector3.up * 2.96f, .07f, .08f);
                metal.Box(0, landing + new Vector3(side * .99f, 3.65f, -.57f), new Vector3(.09f, 7.3f, .09f), Quaternion.identity);
                Box(cage, new Vector3(side * .82f, .75f, 0), new Vector3(.08f, 1.5f, 1.62f));
            }
            metal.Bar(2, landing + Vector3.up * 2.94f, landing + Vector3.up * 7.7f, .055f, .055f);
            for (int i = 0; i < 7; i++)
                metal.Box(0, landing + new Vector3(0, .29f + i * .27f, -.78f), new Vector3(1.6f, .035f, .04f), Quaternion.identity);
            Box(cage, Vector3.up * .07f, new Vector3(1.72f, .14f, 1.66f));
            Box(cage, Vector3.up * 2.33f, new Vector3(1.72f, .1f, 1.66f));
            Box(cage, new Vector3(0, 1.1f, -.78f), new Vector3(1.7f, 2.2f, .07f));
            var call = ProcMesh.Prim(PrimitiveType.Cube, "Cage controls", cage, new Vector3(.73f, 1.32f, .61f),
                new Vector3(.16f, .35f, .19f), rubber);
            MarsWorld.MineExit = Interactable.Add(call, "Ride up", "the WINCH CAGE (back to the surface)", null);
            MarsWorld.MineExit.Range = 4f;
            ProcMesh.Prim(PrimitiveType.Cube, "Return indicator", cage, new Vector3(.73f, 1.44f, .61f),
                new Vector3(.18f, .085f, .20f), R.Emissive(Color.black, new Color(.18f, 1.4f, .39f)), null, false);
            Lamp(root, landing + new Vector3(.64f, 1.56f, .62f), new Color(.48f, 1f, .63f), 2.5f, .8f);
            MarsWorld.MineSpawn = cage.TransformPoint(Vector3.up * .17f);
            MarsWorld.MineSpawnYaw = 0;

            var breaker = new Vector3(Centre(3f) - 1.69f, 1.35f, 3.05f);
            var cabinet = ProcMesh.Prim(PrimitiveType.Cube, "Lighting breaker", root, breaker, new Vector3(.29f, .57f, .42f), steel);
            metal.Box(1, breaker + new Vector3(.17f, 0, 0), new Vector3(.07f, .22f, .11f), Quaternion.Euler(0, 0, -17));
            MarsWorld.MineSwitch = Interactable.Add(cabinet, "Switch on", "the WORK LIGHTS", null);
            // Parts rest on separate wall shelves and remain individually collectible.
            var head = new Vector3(Centre(5.4f) + 1.71f, .92f, 5.4f);
            var handle = new Vector3(Centre(8.4f) - 1.70f, .93f, 8.4f);
            foreach (var p in new[] { head, handle })
                metal.Box(0, p - Vector3.up * .09f, new Vector3(.73f, .1f, .98f), Quaternion.identity);
            metal.Make("Tunnel steelwork and service cables", root);
            var pick = new Geometry(steel, rubber);
            pick.Bar(0, new Vector3(0, 0, -.29f), new Vector3(0, .09f, -.04f), .055f, .07f);
            pick.Bar(0, new Vector3(0, .09f, -.04f), new Vector3(0, .03f, .26f), .075f, .085f);
            pick.Box(1, new Vector3(0, .065f, 0), new Vector3(.14f, .12f, .12f), Quaternion.identity);
            var part = pick.Make("Ice pick head", root);
            part.transform.localPosition = head;
            MarsWorld.PickHead = Interactable.Add(part, "Pick up", "the ICE PICK HEAD", null);
            var shaft = new Geometry(oxide, rubber);
            shaft.Bar(0, Vector3.back * .34f, Vector3.forward * .34f, .058f, .058f);
            shaft.Bar(1, Vector3.back * .35f, Vector3.back * .11f, .075f, .075f);
            part = shaft.Make("Ice pick handle", root);
            part.transform.localPosition = handle;
            MarsWorld.PickHandle = Interactable.Add(part, "Pick up", "the ICE PICK HANDLE", null);
        }

        static void Box(Transform parent, Vector3 centre, Vector3 size)
        {
            var box = parent.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        static void Lamp(Transform root, Vector3 at, Color colour, float range, float intensity)
        {
            var light = new GameObject("Mine light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            MarsWorld.MineLights.Add(light);
        }

        // One renderer per assembly, one submesh per shared material.
        sealed class Geometry
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly Material[] materials;
            readonly List<int>[] triangles;

            public Geometry(params Material[] materials)
            {
                this.materials = materials;
                triangles = new List<int>[materials.Length];
                for (int i = 0; i < materials.Length; i++) triangles[i] = new List<int>();
            }

            public void Triangle(int mat, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uv.Add(ua); uv.Add(ub); uv.Add(uc);
                triangles[mat].Add(start); triangles[mat].Add(start + 1); triangles[mat].Add(start + 2);
            }

            public void Quad(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 origin, Vector2 span)
            {
                var opposite = origin + span;
                Triangle(mat, a, b, c, origin, new Vector2(opposite.x, origin.y), opposite);
                Triangle(mat, a, c, d, origin, opposite, new Vector2(origin.x, opposite.y));
            }

            public void Box(int mat, Vector3 centre, Vector3 size, Quaternion rotation)
            {
                var x = rotation * Vector3.right * size.x * .5f;
                var y = rotation * Vector3.up * size.y * .5f;
                var z = rotation * Vector3.forward * size.z * .5f;
                void Face(Vector3 normal, Vector3 u, Vector3 v)
                {
                    var p = centre + normal;
                    Quad(mat, p-u-v, p+u-v, p+u+v, p-u+v, Vector2.zero, Vector2.one);
                }
                Face(x, y, z); Face(-x, z, y);
                Face(y, z, x); Face(-y, x, z);
                Face(z, x, y); Face(-z, y, x);
            }

            public void Bar(int mat, Vector3 a, Vector3 b, float width, float depth)
            {
                Box(mat, (a + b) * .5f, new Vector3(width, (b-a).magnitude, depth), Quaternion.FromToRotation(Vector3.up, b-a));
            }

            public void Girder(Vector3 a, Vector3 b)
            {
                var flange = Vector3.forward * .075f;
                Bar(1, a - flange, b - flange, .19f, .026f);
                Bar(1, a + flange, b + flange, .19f, .026f);
                // Web joins both flanges along the whole span.
                Bar(0, a, b, .044f, .15f);
            }

            public GameObject Make(string name, Transform root, bool smooth = false)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = triangles.Length;
                for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateNormals();
                if (smooth)
                {
                    // UV seams and material boundaries duplicate vertices. Average their lighting normals.
                    var normals = mesh.normals;
                    var sums = new Dictionary<Vector3, Vector3>();
                    for (int i = 0; i < normals.Length; i++)
                    {
                        sums.TryGetValue(vertices[i], out var sum);
                        sums[vertices[i]] = sum + normals[i];
                    }
                    for (int i = 0; i < normals.Length; i++) normals[i] = sums[vertices[i]].normalized;
                    mesh.normals = normals;
                }
                mesh.RecalculateTangents();
                var g = ProcMesh.MeshObj(name, mesh, materials[0], root);
                g.GetComponent<Renderer>().sharedMaterials = materials;
                return g;
            }
        }
    }
}
