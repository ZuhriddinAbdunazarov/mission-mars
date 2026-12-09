using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MissionMars.EditorTools
{
    /// <summary>Developer tool: prints what is inside a model and renders pictures of it from the front, side and top.
    /// Unity.exe -batchmode -projectPath MissionMars -executeMethod MissionMars.EditorTools.ModelPreview.Run -previewModel Paid/AstronautJJ -previewOut C:/path</summary>
    public static class ModelPreview
    {
        static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

        public static void Run()
        {
            string model = Arg("-previewModel") ?? "Paid/AstronautJJ", outDir = Arg("-previewOut") ?? "Temp/preview";
            Directory.CreateDirectory(outDir);
            // the astronaut is posed at runtime, so its mesh must be readable
            foreach (var guid in AssetDatabase.FindAssets("AstronautJJ t:Model"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi && (!mi.isReadable || mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard))
                { mi.isReadable = true; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.SaveAndReimport(); }
            }
            var prefab = Resources.Load<GameObject>(model);
            var log = new StringBuilder();
            if (!prefab) { File.WriteAllText(Path.Combine(outDir, "info.txt"), "not found: " + model); EditorApplication.Exit(1); return; }
            var go = Object.Instantiate(prefab);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                int depth = 0; for (var p = t.parent; p; p = p.parent) depth++;
                log.Append(new string(' ', depth * 2)).Append(t.name).Append("  pos ").Append(t.localPosition.ToString("F3")).Append(" rot ").Append(t.localEulerAngles.ToString("F0")).Append(" scl ").Append(t.localScale.ToString("F3"));
                var mf = t.GetComponent<MeshFilter>(); var sm = t.GetComponent<SkinnedMeshRenderer>();
                var mesh = mf ? mf.sharedMesh : sm ? sm.sharedMesh : null;
                if (mesh) log.Append($"  MESH {mesh.name} v{mesh.vertexCount} sub{mesh.subMeshCount} readable={mesh.isReadable} bounds {mesh.bounds.center:F3}/{mesh.bounds.size:F3}");
                var r = t.GetComponent<Renderer>();
                if (r) foreach (var m in r.sharedMaterials) log.Append($"  MAT {(m ? m.name + " " + m.shader.name + " " + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : m.HasProperty("_Color") ? m.GetColor("_Color").ToString() : "") + (m.mainTexture ? " tex " + m.mainTexture.name : "") : "null")}");
                log.AppendLine();
            }
            var b = new Bounds(go.transform.position, Vector3.zero); bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            log.AppendLine($"WORLD BOUNDS center {b.center:F3} size {b.size:F3}");
            // vertical slices: how wide is the model at each height (arms out = wide at the shoulders)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (!m || !m.isReadable) continue;
                var v = m.vertices; var mtx = mf.transform.localToWorldMatrix;
                for (int s = 0; s < 10; s++)
                {
                    float y0 = b.min.y + b.size.y * s / 10f, y1 = b.min.y + b.size.y * (s + 1) / 10f; float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f; int c = 0;
                    foreach (var vv in v) { var w = mtx.MultiplyPoint3x4(vv); if (w.y < y0 || w.y >= y1) continue; c++; minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x); minZ = Mathf.Min(minZ, w.z); maxZ = Mathf.Max(maxZ, w.z); }
                    log.AppendLine($"  {mf.name} slice {s} y {y0:F2}-{y1:F2}: {c} verts  x {minX:F2}..{maxX:F2}  z {minZ:F2}..{maxZ:F2}");
                }
            }
            // how deep is any opening on the front (+Z)? rays from the front going -Z
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            Physics.SyncTransforms();
            log.AppendLine("FRONT DEPTH MAP (rows y, cols x; value = z where the ray hits; front face z max = " + b.max.z.ToString("F2") + ")");
            for (float y = b.min.y + 0.01f; y < b.min.y + b.size.y * 0.5f; y += b.size.y * 0.04f)
            {
                var row = new StringBuilder($"y {y - b.min.y:F2}: ");
                for (float x = b.min.x + b.size.x * 0.2f; x <= b.max.x - b.size.x * 0.2f; x += b.size.x * 0.04f)
                    row.Append(Physics.Raycast(new Vector3(x, y, b.max.z + 1), Vector3.back, out var h, 5) ? h.point.z.ToString("F2").PadLeft(6) : "  ----");
                log.AppendLine(row.ToString());
            }
            File.WriteAllText(Path.Combine(outDir, "info.txt"), log.ToString());

            // pictures
            var light = new GameObject("L").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.3f; light.transform.rotation = Quaternion.Euler(40, 150, 0);
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            var cam = new GameObject("C").AddComponent<Camera>(); cam.backgroundColor = new Color(0.3f, 0.32f, 0.38f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 35;
            var rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt;
            float dist = b.size.magnitude * 1.8f;
            foreach (var (name, dir) in new[] { ("front", Vector3.forward), ("back", Vector3.back), ("side", Vector3.right), ("top", new Vector3(0.01f, 1, 0.3f)) })
            {
                cam.transform.position = b.center + dir.normalized * dist; cam.transform.LookAt(b.center);
                cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(900, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            EditorApplication.Exit(0);
        }

        /// <summary>Pictures of many models in one go: -previewModels "Paid/Models/A,Paid/Models/B" -previewOut C:/path
        /// (a 3/4 view and a top view of each, plus sizes in info.txt).</summary>
        public static void RunMany()
        {
            string outDir = Arg("-previewOut") ?? "Temp/preview"; Directory.CreateDirectory(outDir);
            var names = (Arg("-previewModels") ?? "").Split(',');
            var log = new StringBuilder();
            var light = new GameObject("L").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.3f; light.transform.rotation = Quaternion.Euler(40, 150, 0);
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            var cam = new GameObject("C").AddComponent<Camera>(); cam.backgroundColor = new Color(0.3f, 0.32f, 0.38f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 35;
            var rt = new RenderTexture(800, 800, 24); cam.targetTexture = rt;
            foreach (var model in names)
            {
                var prefab = Resources.Load<GameObject>(model.Trim());
                if (!prefab) { log.AppendLine("not found: " + model); continue; }
                var go = Object.Instantiate(prefab);
                var b = new Bounds(go.transform.position, Vector3.zero); bool any = false; int tris = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
                log.AppendLine($"{model}: size {b.size:F2} centre {b.center:F2} min {b.min:F2} tris {tris}");
                foreach (var r in go.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m) log.AppendLine($"   MAT {m.name} {m.shader.name}" + (m.mainTexture ? $" tex {m.mainTexture.width}" : ""));
                float dist = b.size.magnitude * 1.5f; string shortName = Path.GetFileName(model.Trim());
                foreach (var (view, dir) in new[] { ("a", new Vector3(0.7f, 0.45f, 1f)), ("b", new Vector3(-0.8f, 0.3f, -0.7f)), ("top", new Vector3(0.01f, 1, 0.2f)) })
                {
                    cam.transform.position = b.center + dir.normalized * dist; cam.transform.LookAt(b.center);
                    cam.Render();
                    RenderTexture.active = rt; var tex = new Texture2D(800, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, shortName + "_" + view + ".png"), tex.EncodeToPNG());
                }
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.Combine(outDir, "info.txt"), log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
