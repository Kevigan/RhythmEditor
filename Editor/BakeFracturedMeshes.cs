#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public static class BakeSelectedMeshes
{
    private const string OutFolder = "Assets/ShatterMeshes";

    [MenuItem("Tools/Shatter/Bake Selected Meshes")]
    static void Bake()
    {
        EnsureFolder("Assets", "ShatterMeshes");

        // We bake MeshFilters found on selected objects + their children.
        // If you only want exactly-selected objects, change true -> false.
        var selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0)
        {
            Debug.LogWarning("Select shard GameObjects in the Hierarchy (or a root that contains them).");
            return;
        }

        // Avoid baking the same in-memory mesh instance multiple times
        var bakedMap = new Dictionary<int, string>();

        int scannedMeshFilters = 0;
        int createdAssets = 0;

        foreach (var root in selected)
        {
            if (!root) continue;

            // Include children so you can just select the parent root
            var mfs = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in mfs)
            {
                scannedMeshFilters++;

                var mesh = mf.sharedMesh;
                if (!mesh) continue;

                // Already a real asset? keep it.
                if (AssetDatabase.Contains(mesh))
                    continue;

                int id = mesh.GetInstanceID();

                // If we've already baked this exact mesh instance, reuse it
                if (bakedMap.TryGetValue(id, out var existingPath))
                {
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(existingPath);
                    if (existing) mf.sharedMesh = existing;
                    continue;
                }

                var baked = Object.Instantiate(mesh);

                // Name: <SelectedRoot>_<ShardObject>_Mesh.asset
                string baseName = $"{Sanitize(root.name)}_{Sanitize(mf.gameObject.name)}_Mesh";
                baked.name = MakeUniqueAssetName(OutFolder, baseName);

                string path = $"{OutFolder}/{baked.name}.asset";
                AssetDatabase.CreateAsset(baked, path);

                mf.sharedMesh = baked;
                bakedMap[id] = path;

                createdAssets++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Done. MeshFilters scanned: {scannedMeshFilters}, new mesh assets created: {createdAssets}. Output: {OutFolder}");
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static string Sanitize(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c.ToString(), "_");
        return name.Trim();
    }

    private static string MakeUniqueAssetName(string folder, string baseName)
    {
        string name = baseName;
        int i = 1;
        while (File.Exists($"{folder}/{name}.asset"))
        {
            name = $"{baseName}_{i}";
            i++;
        }
        return name;
    }
}
#endif
