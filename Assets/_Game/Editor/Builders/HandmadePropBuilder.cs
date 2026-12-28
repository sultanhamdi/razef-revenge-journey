using System.Collections.Generic;
using System.Linq;
using Razef.Levels;
using Razef.PCG;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Prefabs for the props the team modelled itself in Blender (source: ArtSource/Blender/razef-props.blend, exported
    /// to Art/Models): the armillary sphere and three mana crystal clusters. Wires them into the DungeonTheme.</summary>
    public static class HandmadePropBuilder
    {
        public const string ModelDir = "Assets/_Game/Art/Models";
        public const string PrefabDir = "Assets/_Game/Prefabs/Props";
        public const string ArmillaryPath = PrefabDir + "/Armilari.prefab";
        public const string BrazierPath = PrefabDir + "/TungkuApi.prefab";
        public static readonly string[] CrystalPaths =
        {
            PrefabDir + "/KristalMana_Besar.prefab", PrefabDir + "/KristalMana_Sedang.prefab", PrefabDir + "/KristalMana_Kecil.prefab",
        };
        const string MaterialDir = "Assets/_Game/Art/Materials/Props";
        const string ThemePath = "Assets/_Game/Data/DungeonTheme.asset";

        [MenuItem("Razef/Build/Handmade Props")]
        public static void BuildAll()
        {
            BuilderUtil.EnsureFolder(PrefabDir);
            BuilderUtil.EnsureFolder(MaterialDir);
            var materials = Materials();
            BuilderUtil.InScratchScene(() =>
            {
                BuildArmillary(materials);
                BuildBrazier(materials);
                foreach (var path in CrystalPaths) BuildCrystal(path, materials);
            });

            var theme = AssetDatabase.LoadAssetAtPath<DungeonTheme>(ThemePath);
            theme.armillaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArmillaryPath);
            theme.brazierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrazierPath);
            theme.largeCrystalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CrystalPaths[0]);
            theme.smallCrystalPrefabs = CrystalPaths.Skip(1).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        static void BuildArmillary(Dictionary<string, Material> materials)
        {
            var root = Wrap("Armilari", materials);
            Transform Find(string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
            // The pins sit on the Blender Z, X and Z axes of the outer, middle and inner ring; the import keeps those axes.
            root.AddComponent<ArmillarySpin>().rings = new[]
            {
                new ArmillarySpin.Ring { ring = Find("Armilari_Cincin_Luar"), axis = Vector3.forward, degreesPerSecond = 14f },
                new ArmillarySpin.Ring { ring = Find("Armilari_Cincin_Tengah"), axis = Vector3.right, degreesPerSecond = -22f },
                new ArmillarySpin.Ring { ring = Find("Armilari_Cincin_Dalam"), axis = Vector3.forward, degreesPerSecond = 34f },
            };
            AddGlow(root, new Vector3(0f, 1.28f, 0f), new Color(0.35f, 0.8f, 1f), 1.2f, 4.5f);
            Save(root, ArmillaryPath);
        }

        static void BuildBrazier(Dictionary<string, Material> materials)
        {
            var root = Wrap("TungkuApi", materials);
            AddGlow(root, new Vector3(0f, 1.85f, 0f), new Color(1f, 0.50f, 0.14f), 3.2f, 7.5f);
            AddBrazierFireParticles(root);
            Save(root, BrazierPath);
        }

        static void AddBrazierFireParticles(GameObject root)
        {
            var fireMat = AssetDatabase.LoadAssetAtPath<Material>(VFXBuilder.VfxMatDir + "/M_VFX_Fire.mat");
            if (fireMat == null) return;

            var go = new GameObject("FireVFX");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 1.66f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.72f, 0.22f, 0.85f),
                new Color(1f, 0.32f, 0.05f, 0.90f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 16f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.24f;
            shape.angle = 10f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.82f, 0.28f), 0f),
                    new GradientColorKey(new Color(1f, 0.34f, 0.04f), 0.55f),
                    new GradientColorKey(new Color(0.25f, 0.04f, 0.01f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.2f),
                    new GradientAlphaKey(0f, 1f),
                });
            colorOverLifetime.color = grad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = fireMat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        static void BuildCrystal(string path, Dictionary<string, Material> materials)
        {
            var root = Wrap(System.IO.Path.GetFileNameWithoutExtension(path), materials);
            // Only the large cluster carries a light; the smaller ones glow by their material alone.
            if (path == CrystalPaths[0]) AddGlow(root, new Vector3(0f, 1f, 0f), new Color(0.55f, 0.38f, 1f), 2.2f, 5f);
            Save(root, path);
        }

        /// <summary>The model under an unrotated root: the FBX root carries the Blender axis turn, which placement code would overwrite.</summary>
        static GameObject Wrap(string name, Dictionary<string, Material> materials)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{name}.fbx");
            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            model.name = "Model";
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => materials[m.name]).ToArray();
            return root;
        }

        static void AddGlow(GameObject root, Vector3 at, Color color, float intensity, float range)
        {
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static Dictionary<string, Material> Materials() => new[]
        {
            // Linear colours, as in the .blend. Metals are toned down: the dungeon has little to reflect.
            Make("M_Armilari_Kuningan", new Color(0.72f, 0.43f, 0.13f), 0.65f, 0.6f),
            Make("M_Armilari_Besi", new Color(0.10f, 0.09f, 0.11f), 0.6f, 0.5f),
            Make("M_Armilari_Batu", new Color(0.20f, 0.19f, 0.23f), 0f, 0.15f),
            Make("M_Armilari_Inti", new Color(0.02f, 0.35f, 0.6f), 0f, 0.85f, new Color(0.01f, 0.30f, 0.55f) * 1.1f),
            Make("M_Kristal_Batu", new Color(0.12f, 0.11f, 0.15f), 0f, 0.1f),
            Make("M_Kristal_Mana", new Color(0.07f, 0.02f, 0.42f), 0f, 0.85f, new Color(0.05f, 0.008f, 0.42f) * 0.8f),
            Make("M_Kristal_Ujung", new Color(0.18f, 0.08f, 0.85f), 0f, 0.88f, new Color(0.12f, 0.04f, 0.95f) * 1.6f),
            Make("M_Tungku_Batu", new Color(0.14f, 0.13f, 0.14f), 0f, 0.14f),
            Make("M_Tungku_Besi", new Color(0.09f, 0.085f, 0.095f), 0.72f, 0.55f),
            Make("M_Tungku_Bara", new Color(0.04f, 0.015f, 0.01f), 0f, 0.10f, new Color(0.95f, 0.14f, 0.01f) * 1.4f),
            Make("M_Tungku_Api", new Color(1.0f, 0.42f, 0.04f), 0f, 0.20f, new Color(1.0f, 0.42f, 0.04f) * 2.6f),
        }.ToDictionary(m => m.name);

        static Material Make(string name, Color linear, float metallic, float smoothness, Color? emission = null)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", linear.gamma);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
