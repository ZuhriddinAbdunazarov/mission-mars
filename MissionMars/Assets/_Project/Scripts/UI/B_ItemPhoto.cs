using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MissionMars
{
    /// <summary>Real-looking bag icons: a small photo of the item's OWN 3D model (the cable roll, the chain piece,
    /// the rocket parts...), taken once by a hidden camera and kept. Items with no model in the world get a
    /// hand-drawn icon of their own instead (see <see cref="Icons.ForItem"/>).</summary>
    public static class ItemPhoto
    {
        const int N = 160, Layer = 31;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly HashSet<string> failed = new HashSet<string>();
        static readonly Dictionary<string, GameObject> extra = new Dictionary<string, GameObject>();

        /// <summary>Other code can name the model for an item id (for example the chili or a new part).</summary>
        public static void Register(string id, GameObject model) { if (!string.IsNullOrEmpty(id) && model) { extra[id] = model; cache.Remove(id); failed.Remove(id); } }

        /// <summary>The photo for this item id, or null (then use a drawn icon).</summary>
        public static Sprite Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var s) && s) return s;
            if (failed.Contains(id)) return null;
            var src = Source(id);
            if (!src) return null; // the world may not be built yet: try again next time
            try { s = Render(src); }
            catch (System.Exception e) { Debug.LogWarning("[ItemPhoto] " + id + ": " + e.Message); s = null; }
            if (s) cache[id] = s; else failed.Add(id);
            return s;
        }

        static GameObject First(List<Interactable> l)
        {
            if (l == null) return null;
            foreach (var i in l) if (i) return i.gameObject;
            return null;
        }

        /// <summary>The 3D model in the world that shows this item, or null.</summary>
        public static GameObject Source(string id)
        {
            if (extra.TryGetValue(id, out var x) && x) return x;
            switch (id)
            {
                case "CABLE": return First(MarsWorld.CableRolls);
                case "CHAIN": return First(MarsWorld.ChainPieces);
                case "MOXIE": return MarsWorld.MoxieCrate ? MarsWorld.MoxieCrate.gameObject : null;
                case "ICE": return MarsWorld.WaterCrate ? MarsWorld.WaterCrate.gameObject : null;
            }
            if (MarsWorld.Parts != null)
                foreach (var p in MarsWorld.Parts)
                    if (p != null && p.Id == id && p.Go) { var m = p.Go.transform.Find("Model"); return m ? m.gameObject : p.Go; }
            return null;
        }

        static bool Skip(Renderer r)
        {
            var n = r.name.ToLowerInvariant();
            if (n.Contains("beacon") || n.Contains("beam") || n.Contains("glow") || n.Contains("halo") || n.Contains("label")
                || n.Contains("shadow") || n.Contains("decal") || n.Contains("holo") || n.Contains("ring")) return true;
            var m = r.sharedMaterial;
            return m && m.shader && m.shader.name.ToLowerInvariant().Contains("holo");
        }

        /// <summary>A copy of just the visible meshes of a model (no colliders, scripts, lights or beacons) under parent.
        /// Returns false when there is nothing to show. bounds = in world space after copying.</summary>
        public static bool CopyModel(GameObject src, Transform parent, int layer, out Bounds b)
        {
            var inv = src.transform.worldToLocalMatrix;
            b = default; bool any = false;
            foreach (var mr in src.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || Skip(mr)) continue;
                var g = new GameObject("c") { layer = layer }; g.transform.SetParent(parent, false);
                var m = inv * mr.transform.localToWorldMatrix;
                g.transform.localPosition = m.GetColumn(3); g.transform.localRotation = m.rotation; g.transform.localScale = m.lossyScale;
                g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mr.sharedMaterials;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        static Sprite Render(GameObject src)
        {
            var stage = new GameObject("IconStage"); stage.transform.position = new Vector3(0, -9000, 0);
            if (!CopyModel(src, stage.transform, Layer, out var b)) { Object.DestroyImmediate(stage); return null; }

            var camGo = new GameObject("IconCam"); var cam = camGo.AddComponent<Camera>(); cam.enabled = false;
            cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1, 0, 1, 0);
            cam.orthographic = true; cam.allowHDR = false; cam.allowMSAA = false;
            var dir = Quaternion.Euler(26, -35, 0) * Vector3.forward;
            float rad = Mathf.Max(0.05f, b.extents.magnitude);
            cam.orthographicSize = rad * 0.92f; cam.nearClipPlane = 0.01f; cam.farClipPlane = rad * 8 + 10;
            cam.transform.position = b.center - dir * (rad * 3 + 1); cam.transform.rotation = Quaternion.LookRotation(dir);

            var rt = RenderTexture.GetTemporary(N, N, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var key = new GameObject("IconKey").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.7f;
            key.color = new Color(1f, 0.97f, 0.92f); key.shadows = LightShadows.None; key.cullingMask = 1 << Layer;
            key.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(42, -70, 0) * Vector3.forward);
            var off = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l && l != key && l.enabled && l.type == LightType.Directional) { l.enabled = false; off.Add(l); }
            var oldProbe = RenderSettings.ambientProbe; bool oldFog = RenderSettings.fog;
            var sh = new SphericalHarmonicsL2(); sh.AddAmbientLight(new Color(0.5f, 0.5f, 0.55f));
            RenderSettings.ambientProbe = sh; RenderSettings.fog = false;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            try
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
                else cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, N, N), 0, 0); tex.Apply(false);
                RenderTexture.active = prev;
            }
            finally
            {
                foreach (var l in off) if (l) l.enabled = true;
                RenderSettings.ambientProbe = oldProbe; RenderSettings.fog = oldFog;
                cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(camGo); Object.DestroyImmediate(key.gameObject); Object.DestroyImmediate(stage);
            }
            // the magenta background becomes see-through (works whether or not the pipeline kept the alpha)
            var px = tex.GetPixels32(); int solid = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                bool bg = c.r > 200 && c.g < 70 && c.b > 200;
                if (bg || c.a < 8) px[i] = new Color32(0, 0, 0, 0);
                else { px[i] = new Color32(c.r, c.g, c.b, 255); solid++; }
            }
            if (solid < N * N / 60) { Object.Destroy(tex); return null; } // nothing visible: use the drawn icon
            tex.SetPixels32(px); tex.Apply(true);
            return Sprite.Create(tex, new Rect(0, 0, N, N), Vector2.one * 0.5f, 100);
        }
    }
}
