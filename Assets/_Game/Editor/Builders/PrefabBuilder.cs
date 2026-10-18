using Razef.Combat;
using Razef.Core;
using Razef.Player;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Builds the greybox prefabs (player, enemies, projectiles) from code so they can be regenerated.</summary>
    public static class PrefabBuilder
    {
        public const string PlayerPath = "Assets/_Game/Prefabs/Player/Player.prefab";

        [MenuItem("Razef/Build/Prefabs")]
        static void BuildMenu() => BuildAll(true);

        public const string PlayerProjectilePath = "Assets/_Game/Prefabs/Projectiles/PlayerProjectile.prefab";
        public const string EnemyProjectilePath = "Assets/_Game/Prefabs/Projectiles/EnemyProjectile.prefab";
        public const string TrainingDummyPath = "Assets/_Game/Prefabs/Debug/TrainingDummy.prefab";

        public const string EnemyDir = "Assets/_Game/Prefabs/Enemies";

        public static void BuildAll(bool overwrite)
        {
            BuildProjectiles(overwrite);
            BuildTrainingDummy();
            BuildPlayer(overwrite);
            BuildEnemies(overwrite);
        }

        public static void BuildEnemies(bool overwrite)
        {
            var projectile = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyProjectilePath).GetComponent<Projectile>();
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var def = AssetDatabase.LoadAssetAtPath<Razef.AI.EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                string assetName = "Enemy_" + System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)).Replace("Enemy_", "");
                string path = $"{EnemyDir}/{assetName}.prefab";
                if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) { Assign(def, path); continue; }

                float s = def.scale;
                var root = new GameObject(assetName);
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.height = 2f * s;
                capsule.radius = 0.5f * s;
                capsule.center = new Vector3(0f, s, 0f);
                var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
                agent.radius = 0.5f;
                agent.height = 2f * s;
                agent.speed = def.moveSpeed;
                root.AddComponent<Health>().team = Team.Enemy;

                var body = Primitive(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, s, 0f), Vector3.one * s,
                    GreyboxMaterials.Get("Enemy_" + def.id, def.color));
                Primitive(PrimitiveType.Cube, "Visor", root.transform, new Vector3(0f, 1.55f * s, 0.42f * s), new Vector3(0.6f, 0.18f, 0.2f) * s,
                    GreyboxMaterials.Get("Visor", new Color(0.08f, 0.08f, 0.1f)));
                var eye = new GameObject("Eye").transform;
                eye.SetParent(root.transform, false);
                eye.localPosition = new Vector3(0f, 1.6f * s, 0.3f * s);

                root.AddComponent<Razef.AI.EnemyPerception>().eye = eye;
                root.AddComponent<Razef.AI.EnemyMotor>();
                var attack = root.AddComponent<Razef.AI.EnemyAttack>();
                attack.body = body.GetComponent<MeshRenderer>();
                attack.projectilePrefab = projectile;
                root.AddComponent<Razef.AI.EnemyBrain>();
                AddDebugView(root, s);

                SetLayerRecursively(root, Layers.Enemy);
                Save(root, path);
                Assign(def, path);
            }
            AssetDatabase.SaveAssets();
        }

        static void AddDebugView(GameObject root, float scale)
        {
            LineRenderer Line(string name, Color color, float width)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.widthMultiplier = width;
                line.numCapVertices = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.sharedMaterial = GreyboxMaterials.GetUnlit("Debug_" + name, color);
                go.SetActive(false);
                return line;
            }

            var view = root.AddComponent<Razef.DebugTools.EnemyDebugView>();
            view.fovLine = Line("FovLine", new Color(1f, 0.9f, 0.2f), 0.05f);
            view.losLine = Line("LosLine", new Color(1f, 0.15f, 0.15f), 0.07f);
            view.pathLine = Line("PathLine", new Color(0.2f, 0.9f, 1f), 0.05f);

            var labelGo = new GameObject("DebugLabel");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.6f * scale, 0f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            label.font = TMPro.TMP_Settings.defaultFontAsset;
            label.fontSize = 4f;
            label.alignment = TMPro.TextAlignmentOptions.Bottom;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.richText = true;
            label.rectTransform.sizeDelta = new Vector2(8f, 2f);
            labelGo.SetActive(false);
            view.label = label;
        }

        static void Assign(Razef.AI.EnemyDefinition def, string path)
        {
            def.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            EditorUtility.SetDirty(def);
        }

        public static void BuildProjectiles(bool overwrite)
        {
            void Build(string path, string name, float size, Color color)
            {
                if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
                var root = new GameObject(name);
                root.AddComponent<Projectile>();
                Primitive(PrimitiveType.Sphere, "Ball", root.transform, Vector3.zero, Vector3.one * size, GreyboxMaterials.Get(name, color));
                SetLayerRecursively(root, Layers.Projectile);
                Save(root, path);
            }
            Build(PlayerProjectilePath, "PlayerProjectile", 0.25f, new Color(0.30f, 0.65f, 1.00f));
            Build(EnemyProjectilePath, "EnemyProjectile", 0.3f, new Color(1.00f, 0.85f, 0.15f));
        }

        public static void BuildTrainingDummy()
        {
            var root = new GameObject("TrainingDummy");
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = new Vector3(0f, 1f, 0f);
            root.AddComponent<Health>().team = Team.Enemy;
            root.AddComponent<Razef.DebugTools.TrainingDummy>();
            Primitive(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 1f, 0f), Vector3.one,
                GreyboxMaterials.Get("Dummy", new Color(0.85f, 0.85f, 0.85f)));
            SetLayerRecursively(root, Layers.Enemy);
            Save(root, TrainingDummyPath);
        }

        public static void BuildPlayer(bool overwrite)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath) != null) return;

            var root = new GameObject("Player");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0f, 1f, 0f);
            root.AddComponent<Health>().team = Team.Player;
            root.AddComponent<PlayerInputReader>();
            root.AddComponent<PlayerController>();
            var combat = root.AddComponent<PlayerCombat>();
            combat.projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerProjectilePath).GetComponent<Projectile>();
            combat.flashMaterial = GreyboxMaterials.Get("AttackFlash", Color.white, transparent: true);

            Primitive(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 1f, 0f), Vector3.one,
                GreyboxMaterials.Get("Player", new Color(0.20f, 0.45f, 0.95f)));
            Primitive(PrimitiveType.Cube, "Nose", root.transform, new Vector3(0f, 1.2f, 0.6f), new Vector3(0.25f, 0.25f, 0.4f),
                GreyboxMaterials.Get("PlayerNose", new Color(0.10f, 0.20f, 0.55f)));
            new GameObject("Chest").transform.SetParent(root.transform, false);
            root.transform.Find("Chest").localPosition = new Vector3(0f, 1.2f, 0f);

            var visual = root.AddComponent<PlayerWeaponVisual>();
            var mountR = new GameObject("WeaponMount_R").transform;
            mountR.SetParent(root.transform, false);
            mountR.localPosition = new Vector3(0.42f, 0.95f, 0.35f);
            var mountL = new GameObject("WeaponMount_L").transform;
            mountL.SetParent(root.transform, false);
            mountL.localPosition = new Vector3(-0.42f, 0.95f, 0.35f);
            var so = new SerializedObject(visual);
            so.FindProperty("mainHandMount").objectReferenceValue = mountR;
            so.FindProperty("offHandMount").objectReferenceValue = mountL;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(root, Layers.Player);
            Save(root, PlayerPath);

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset");
            if (config != null)
            {
                config.playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        public static void Save(GameObject root, string path)
        {
            BuilderUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
