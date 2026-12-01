using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Unity 6000.6.10 dropped the legacy "External" material location for model imports and warns on every FBX
    /// still set to it ("MaterialLocation.External is obsolete"). This moves those models to embedded materials and remaps
    /// each one to the .mat file the old setting found (same naming and search rules), so nothing changes on screen.</summary>
    public static class FbxMaterialLocationFixer
    {
        const int LegacyExternal = 0; // ModelImporterMaterialLocation.External, obsolete

        [MenuItem("Razef/Fix/Embed Legacy FBX Materials")]
        public static void FixAll()
        {
            var paths = LegacyModels();
            if (paths.Count == 0)
            {
                Debug.Log("FbxMaterialLocationFixer: no model uses the legacy External material location.");
                return;
            }

            int remapped = 0, embeddedOnly = 0;
            var noMatch = new List<string>();
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < paths.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Embedding FBX materials", paths[i], (float)i / paths.Count);
                    var importer = (ModelImporter)AssetImporter.GetAtPath(paths[i]);
                    var naming = importer.materialName;
                    var search = importer.materialSearch;
                    importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    if (importer.materialImportMode != ModelImporterMaterialImportMode.None
                        && importer.SearchAndRemapMaterials(naming, search)) remapped++;
                    else
                    {
                        embeddedOnly++;
                        if (importer.materialImportMode != ModelImporterMaterialImportMode.None) noMatch.Add(paths[i]);
                    }
                    AssetDatabase.WriteImportSettingsIfDirty(paths[i]);
                    AssetDatabase.ImportAsset(paths[i]);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"FbxMaterialLocationFixer: {paths.Count} models moved to embedded materials; {remapped} remapped to their existing .mat files, {embeddedOnly} without a remap.");
            if (noMatch.Count > 0)
                Debug.LogWarning("FbxMaterialLocationFixer: found no .mat to remap for (they now use their embedded materials):\n" + string.Join("\n", noMatch));
        }

        /// <summary>Models whose import settings still use the legacy External material location.</summary>
        public static List<string> LegacyModels()
        {
            var result = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter importer && (int)importer.materialLocation == LegacyExternal)
                    result.Add(path);
            }
            return result;
        }
    }
}
