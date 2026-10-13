using System.IO;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    static class BuilderUtil
    {
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Loads the asset at <paramref name="path"/> or creates it. Returns null when it exists and
        /// <paramref name="overwrite"/> is false, meaning "leave it alone".</summary>
        public static T LoadOrCreate<T>(string path, bool overwrite, out T existing) where T : ScriptableObject
        {
            existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return overwrite ? existing : null;
            EnsureFolder(Path.GetDirectoryName(path));
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
