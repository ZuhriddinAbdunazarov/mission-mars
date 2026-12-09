using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MissionMars.EditorTools
{
    /// <summary>Turns the bought Artemis II (SLS + Orion) model into Assets/Paid/Resources/Paid/ArtemisII.prefab
    /// for the launch shot of the intro. The model is paid and git-ignored: without it the intro uses Saturn V.
    /// Unity.exe -batchmode -quit -projectPath MissionMars -executeMethod MissionMars.EditorTools.ArtemisSetup.Build</summary>
    public static class ArtemisSetup
    {
        const string Dir = "Assets/Paid/Artemis", Fbx = Dir + "/ArtemisII.fbx", Prefab = "Assets/Paid/Resources/Paid/ArtemisII.prefab";

        [MenuItem("Mission Mars/Build Artemis II prefab")]
        public static void Build()
        {
            if (!File.Exists(Fbx)) { Debug.LogWarning("[Artemis] " + Fbx + " not found (paid model, not in git)"); return; }
            var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            if (mi.meshCompression != ModelImporterMeshCompression.High || mi.importAnimation || mi.isReadable)
            {   // 175k triangles: compress the mesh for the web, no animation, no CPU copy
                mi.meshCompression = ModelImporterMeshCompression.High; mi.importAnimation = false; mi.isReadable = false;
                mi.importCameras = false; mi.importLights = false; mi.addCollider = false;
                mi.SaveAndReimport();
            }
            Directory.CreateDirectory(Dir + "/Mats");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string part, float metal, float smooth)
            {
                string path = $"{Dir}/Mats/Artemis_{part}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
                m.shader = lit;
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Textures/Artemis_{part}_Color.png"));
                m.SetColor("_BaseColor", Color.white);
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Textures/Artemis_{part}_Normal.png");
                m.SetTexture("_BumpMap", n); if (n) m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
                EditorUtility.SetDirty(m); return m;
            }
            var tank = Mat("Tank", 0.05f, 0.35f); var white = Mat("White", 0.1f, 0.45f);
            var g1 = Mat("Greeble1", 0.4f, 0.4f); var g2 = Mat("Greeble2", 0.4f, 0.4f);
            Material Pick(string n)
            {
                n = n.ToLower();
                if (n.Contains("tank")) return tank;
                if (n.Contains("white")) return white;
                if (n.Contains("2")) return g2;
                return g1; // "baked group 1" and anything else small
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var root = new GameObject("ArtemisII");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            int tris = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => Pick(m ? m.name : "")).ToArray();
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Prefab));
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Artemis] saved {Prefab}, {tris} triangles");
        }
    }
}
