using System.Linq;
using Razef.AI;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Level 6 boss extras (design doc §18): the fire-breath and fire-pool effects, wired into the dragon's
    /// EnemyDefinition, and a first version of the arena dressing. Run after Data Assets and VFX (it reuses VFXBuilder's
    /// additive particle material) and before Levels.</summary>
    public static class BossBuilder
    {
        public const string BreathPath = VFXBuilder.VfxPrefabDir + "/VFX_DragonBreath.prefab";
        public const string FirePoolPath = VFXBuilder.VfxPrefabDir + "/FX_FirePool.prefab";
        const string DragonPath = "Assets/_Game/Data/Enemies/Enemy_Dragon.asset";
        const string FireMaterialPath = VFXBuilder.VfxMatDir + "/M_VFX_Fire.mat";
        const string SoftCircle = VFXBuilder.VfxArtDir + "/tex_vfx_circle.png";
        const string GustVfx = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab";
        const string Inferno = "Assets/ithappy/Inferno_World_Free/Prefabs";
        const string ArchitectureSource = "Assets/_Game/Prefabs/Levels/Dressing/Level_1_Dressing.prefab";

        [MenuItem("Razef/Build/Boss")]
        public static void BuildAll()
        {
            BuilderUtil.EnsureFolder(VFXBuilder.VfxPrefabDir);
            var material = AdditiveGlow();

            var breath = Save(Breath(material), BreathPath);
            var pool = Save(Pool(material), FirePoolPath);

            var dragon = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DragonPath);
            if (dragon != null)
            {
                dragon.boss.breath.vfx = breath;
                dragon.boss.gust.vfx = AssetDatabase.LoadAssetAtPath<GameObject>(GustVfx);
                dragon.boss.firePoolPrefab = pool;
                EditorUtility.SetDirty(dragon);
            }
            SeedArenaDressing();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Creates Level_6_Dressing once, if it doesn't exist: Level 1's room architecture (floor, walls, torches,
        /// door arch) plus an Inferno World lair — columns on the four pillars, the dragon's gold at the north end, bones
        /// and braziers. After that it is hand-edited like every dressing (LevelPrefabBuilder never writes it).</summary>
        public static void SeedArenaDressing()
        {
            string path = LevelPrefabBuilder.DressingPath("Level_6");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            if (!AssetDatabase.CopyAsset(ArchitectureSource, path)) return;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = "Level_6_Dressing";
                foreach (var child in root.transform.Cast<Transform>().ToList())
                    if (child.name.StartsWith("Obstacle_") || child.name == "AlchemyDecoration") Object.DestroyImmediate(child.gameObject);

                var lair = new GameObject("InfernoLair").transform;
                lair.SetParent(root.transform, false);
                // Pillars sit on the LevelPrefabBuilder Level_6 obstacles (1.6 m boxes at x ±6, z 3 / −3.5).
                // Their own (unreadable) mesh colliders are dropped too: the greybox obstacle colliders under them block
                // movement, sight and fire, and the runtime NavMesh can't read those meshes in a player build.
                Prop(lair, "Decorations/ColumnBig_001", new Vector3(-6f, 0f, 3f), 0.36f, 0f);
                Prop(lair, "Decorations/ColumnBig_001", new Vector3(6f, 0f, 3f), 0.36f, 90f);
                Prop(lair, "Decorations/ColumnBigBroken_001", new Vector3(-6f, 0f, -3.5f), 0.36f, 30f);
                Prop(lair, "Decorations/ColumnBigBroken_001", new Vector3(6f, 0f, -3.5f), 0.36f, 200f);
                // The hoard behind the dragon, clear of the door path (x 0) and the patrol points (x ±10, z 7).
                Prop(lair, "Props/GoldPileBig_001", new Vector3(-6.5f, 0f, 8.6f), 0.7f, 20f);
                Prop(lair, "Props/GoldPileBig_001", new Vector3(6.5f, 0f, 8.6f), 0.7f, 160f);
                Prop(lair, "Props/GoldPile_002", new Vector3(-4.2f, 0f, 9.1f), 0.8f, 70f);
                Prop(lair, "Props/GoldPileSmall_001", new Vector3(4.3f, 0f, 9.2f), 0.8f, 10f);
                Prop(lair, "Decorations/ChestBig_001", new Vector3(-8.7f, 0f, 9.2f), 0.55f, 15f);
                Prop(lair, "Props/Vase_002", new Vector3(8.6f, 0f, 9.3f), 0.7f, 0f);
                foreach (var (gem, at) in new[] { ("Gem_001", new Vector3(-5.2f, 0f, 7.6f)), ("Gem_003", new Vector3(5.4f, 0f, 7.7f)), ("Gem_005", new Vector3(-7.4f, 0f, 7.9f)) })
                    Prop(lair, "Props/" + gem, at, 1f, 45f);
                // Bones in the corners, braziers on the side walls.
                Prop(lair, "Decorations/Bone_004", new Vector3(-12.2f, 0f, -9.2f), 0.3f, 40f);
                Prop(lair, "Decorations/Bone_003", new Vector3(12.2f, 0f, -9.2f), 0.25f, 300f);
                Prop(lair, "Decorations/Bone_004", new Vector3(12.3f, 0f, 9.3f), 0.28f, 210f);
                Prop(lair, "Rocks/StoneSmall_001", new Vector3(-12f, 0f, 2.5f), 0.6f, 0f);
                Prop(lair, "Rocks/StoneSmall_004", new Vector3(12.1f, 0f, -1.5f), 0.6f, 120f);
                Prop(lair, "Rocks/Stone_002", new Vector3(-2.8f, 0f, -6.8f), 0.5f, 60f);
                foreach (var at in new[] { new Vector3(-12f, 0f, 5.5f), new Vector3(12f, 0f, 5.5f), new Vector3(-12f, 0f, -5.5f), new Vector3(12f, 0f, -5.5f) })
                {
                    var brazier = Prop(lair, "Props/Brazier_002", at, 0.5f, 0f);
                    var light = new GameObject("Fire").AddComponent<Light>();
                    light.transform.SetParent(brazier.transform, false);
                    light.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.45f, 0.15f);
                    light.range = 7f;
                    light.intensity = 3f;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>An Inferno World prop as a nested prefab, without its colliders: the greybox colliders own gameplay,
        /// and a gold pile shouldn't snag the player.</summary>
        static GameObject Prop(Transform parent, string name, Vector3 position, float scale, float yaw)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Inferno}/{name}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        /// <summary>URP Particles/Unlit, truly additive (SrcAlpha, One) on VFXBuilder's soft circle, so overlapping flames
        /// glow instead of stacking into squares. Tinted per particle system; also used for projectile cores and the
        /// Altar glow.</summary>
        public static Material AdditiveGlow()
        {
            VFXBuilder.EnsureCircleTexture();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FireMaterialPath);
            bool create = mat == null;
            if (create) mat = new Material(shader);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SoftCircle));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(mat, FireMaterialPath);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>A 60° cone of fire from the mouth of the 5 m dragon along +Z, about 10 m long (the breath's range),
        /// for 0.7 s.</summary>
        static GameObject Breath(Material material)
        {
            var root = new GameObject("VFX_DragonBreath");
            var ps = Particles(root.transform, "Fire", material, new Vector3(0f, 3.2f, 2.6f), Quaternion.Euler(14f, 0f, 0f));
            var main = ps.main;
            main.duration = 0.7f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 17f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.45f, 0.1f));
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 420f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.5f;
            Grow(ps, 2.6f);
            FadeToEmber(ps);
            return root;
        }

        /// <summary>Low flames over a 1.2 m disc on the floor; FirePool sets its lifetime.</summary>
        static GameObject Pool(Material material)
        {
            var root = new GameObject("FX_FirePool");
            root.AddComponent<FirePool>();
            var ps = Particles(root.transform, "Flames", material, new Vector3(0f, 0.05f, 0f), Quaternion.Euler(-90f, 0f, 0f));
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.25f), new Color(0.95f, 0.3f, 0.05f));
            var emission = ps.emission;
            emission.rateOverTime = 70f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.2f;
            FadeToEmber(ps);

            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.5f, 0.15f);
            light.range = 3.5f;
            light.intensity = 2.5f;
            return root;
        }

        static ParticleSystem Particles(Transform parent, string name, Material material, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        static void Grow(ParticleSystem ps, float factor)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, factor));
        }

        /// <summary>Yellow-white core to orange to dark red, fading out.</summary>
        static void FadeToEmber(ParticleSystem ps)
        {
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.4f), new GradientColorKey(new Color(0.5f, 0.08f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.1f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
        }

        static GameObject Save(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
