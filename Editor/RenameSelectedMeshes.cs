#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public static class RenameMeshAssetsLikeFirst
{
    [MenuItem("Tools/Shatter/Rename Selected Mesh ASSETS Like First (Fix Warning)")]
    static void RenameSelectedMeshAssetsLikeFirst()
    {
        // Only take Mesh objects that are MAIN assets (not sub-assets)
        var selectedMeshes = Selection.objects
            .OfType<Mesh>()
            .Select(m => new { mesh = m, path = AssetDatabase.GetAssetPath(m) })
            .Where(x => !string.IsNullOrEmpty(x.path))
            .ToArray();

        if (selectedMeshes.Length < 2)
        {
            EditorUtility.DisplayDialog(
                "Rename Mesh Assets",
                "Select at least 2 Mesh assets in the Project window.\n\nTip: click the one you want as base name FIRST.",
                "OK"
            );
            return;
        }

        // First selected provides base name (you rename it manually beforehand)
        string baseName = selectedMeshes[0].mesh.name;
        baseName = StripTrailingNumber(baseName);

        // Keep only renameable MAIN assets
        var renameTargets = selectedMeshes
            .Where(x => AssetDatabase.IsMainAsset(x.mesh) && !AssetDatabase.IsSubAsset(x.mesh))
            .ToArray();

        if (renameTargets.Length < 2)
        {
            EditorUtility.DisplayDialog(
                "Rename Mesh Assets",
                "The selection appears to contain sub-assets (meshes inside another asset).\n" +
                "Unity cannot rename sub-asset filenames.\n\n" +
                "This tool only renames standalone .asset mesh files.",
                "OK"
            );
            return;
        }

        // Stable ordering: by current asset path
        var ordered = renameTargets
            .OrderBy(x => x.path, System.StringComparer.OrdinalIgnoreCase)
            .ToArray();

        int digits = Mathf.Max(2, ordered.Length.ToString().Length);

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < ordered.Length; i++)
            {
                string newName = $"{baseName}_{(i + 1).ToString().PadLeft(digits, '0')}";

                // 1) Rename the asset file (Project window name)
                string err = AssetDatabase.RenameAsset(ordered[i].path, newName);
                if (!string.IsNullOrEmpty(err))
                {
                    Debug.LogWarning($"Failed to rename file '{ordered[i].path}' -> '{newName}': {err}");
                    continue;
                }

                // 2) Rename the main object inside the asset to match (fixes the warning)
                // Need to re-load using the new path
                string dir = Path.GetDirectoryName(ordered[i].path)?.Replace("\\", "/");
                string newPath = $"{dir}/{newName}.asset";
                var main = AssetDatabase.LoadMainAssetAtPath(newPath) as Mesh;
                if (main != null)
                {
                    Undo.RecordObject(main, "Rename Mesh Object");
                    main.name = newName;
                    EditorUtility.SetDirty(main);
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"Done. Renamed mesh asset files + synced object names to '{baseName}_..'.");
    }

    private static string StripTrailingNumber(string name)
    {
        // Removes common suffixes like _01, -01, 01, etc.
        // Example: Cube_Shatter_02 -> Cube_Shatter
        name = Regex.Replace(name, @"([_\-\s])\d+$", "");
        name = Regex.Replace(name, @"_\d{2,4}$", "");
        return name.Trim();
    }
}
#endif
