using System.IO;
using Razef.AI;
using Razef.AI.ML;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Razef.Editor.Builders
{
    /// <summary>Builds the parallel ML-Agents training scene (10 cooperative squad arenas + 10 Boss Dragon arenas),
    /// builds a headless Windows training executable for fast CPU training, and attaches trained .onnx models to all
    /// enemy prefabs in Inference Only mode.</summary>
    public static class MLTrainingSceneBuilder
    {
        public const string TrainingScenePath = "Assets/_Game/MLTraining/MLTraining_AllEnemies.unity";
        public const string HeadlessBuildPath = "Builds/MLTraining/RazefTraining.exe";
        const string ModelsFolder = "Assets/_Game/Models";

        const int SquadArenaCount = 10;
        const int DragonArenaCount = 10;
        const float ArenaSpacing = 28f;

        [MenuItem("Razef/ML-Agents/1. Build Training Scene (All Enemies)")]
        public static void BuildTrainingScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TrainingScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Light & overview camera
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(56f, 70f, -35f);
            cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

            // 10 Cooperative Squad Training Areas (rows 0..1, 5 per row)
            var squadRoot = new GameObject("SquadTrainingAreas");
            for (int i = 0; i < SquadArenaCount; i++)
            {
                int col = i % 5;
                int row = i / 5;
                var area = CreateSquadArena($"SquadArea_{i + 1:00}", squadRoot.transform);
                area.transform.position = new Vector3(col * ArenaSpacing, 0f, row * ArenaSpacing);
            }

            // 10 Boss Dragon Training Areas (rows 2..3, 5 per row)
            var dragonRoot = new GameObject("DragonTrainingAreas");
            for (int i = 0; i < DragonArenaCount; i++)
            {
                int col = i % 5;
                int row = 2 + (i / 5);
                var area = CreateDragonArena($"DragonArea_{i + 1:00}", dragonRoot.transform);
                area.transform.position = new Vector3(col * ArenaSpacing, 0f, row * ArenaSpacing);
            }

            EditorSceneManager.SaveScene(scene, TrainingScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[MLTrainingSceneBuilder] Saved {TrainingScenePath} ({SquadArenaCount} squad areas + {DragonArenaCount} dragon areas).");
        }

        [MenuItem("Razef/ML-Agents/2. Build Headless Training Executable")]
        public static void BuildHeadlessTrainingExecutable()
        {
            if (!File.Exists(TrainingScenePath))
                BuildTrainingScene();

            Directory.CreateDirectory(Path.GetDirectoryName(HeadlessBuildPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { TrainingScenePath },
                locationPathName = HeadlessBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[MLTrainingSceneBuilder] Headless build result: {report.summary.result} ({report.summary.totalErrors} errors) -> {HeadlessBuildPath}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception($"ML Training build failed: {report.summary.result}");
        }

        [MenuItem("Razef/ML-Agents/3. Attach Trained Models To Enemy Prefabs")]
        public static void AttachTrainedModelsToPrefabs()
        {
            AttachSquadModel("Assets/_Game/Prefabs/Enemies/Enemy_Vanguard.prefab", EnemyArchetype.Vanguard, "VanguardRL", $"{ModelsFolder}/VanguardRL.onnx");
            AttachSquadModel("Assets/_Game/Prefabs/Enemies/Enemy_VanguardElite.prefab", EnemyArchetype.Vanguard, "VanguardRL", $"{ModelsFolder}/VanguardRL.onnx");
            AttachSquadModel("Assets/_Game/Prefabs/Enemies/Enemy_Shooter.prefab", EnemyArchetype.Shooter, "ShooterRL", $"{ModelsFolder}/ShooterRL.onnx");
            AttachSquadModel("Assets/_Game/Prefabs/Enemies/Enemy_Flanker.prefab", EnemyArchetype.Flanker, "FlankerRL", $"{ModelsFolder}/FlankerRL.onnx");
            AttachDragonModel("Assets/_Game/Prefabs/Enemies/Enemy_Dragon.prefab", "DragonRL", $"{ModelsFolder}/DragonRL.onnx");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MLTrainingSceneBuilder] Attached trained ONNX models to all enemy prefabs (InferenceOnly).");
        }

        static GameObject CreateSquadArena(string name, Transform parent)
        {
            var area = new GameObject(name);
            area.transform.SetParent(parent, false);
            var coord = area.AddComponent<SquadTrainingCoordinator>();
            coord.arenaHalfSize = 7.5f;
            coord.maxEpisodeTicks = 400;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(area.transform, false);
            ground.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            ground.transform.localScale = new Vector3(15f, 0.5f, 15f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            var dummyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummyGo.name = "DummyPlayer";
            dummyGo.transform.SetParent(area.transform, false);
            dummyGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            Object.DestroyImmediate(dummyGo.GetComponent<Collider>());
            var dummy = dummyGo.AddComponent<SimulatedPlayerDummy>();
            dummy.arenaHalfSize = 6.5f;
            coord.dummyPlayer = dummy;

            coord.members.Add(CreateSquadAgent("VanguardAgent", area.transform, coord, EnemyArchetype.Vanguard, "VanguardRL", 3.5f, 2.0f, 1.4f, 15f, 60f));
            coord.members.Add(CreateSquadAgent("FlankerAgent", area.transform, coord, EnemyArchetype.Flanker, "FlankerRL", 6.0f, 1.5f, 1.0f, 12f, 35f));
            coord.members.Add(CreateSquadAgent("ShooterAgent", area.transform, coord, EnemyArchetype.Shooter, "ShooterRL", 4.0f, 12.0f, 1.2f, 10f, 40f));

            return area;
        }

        static SquadEnemyMLAgent CreateSquadAgent(
            string name,
            Transform parent,
            SquadTrainingCoordinator coord,
            EnemyArchetype archetype,
            string behaviorName,
            float speed,
            float range,
            float cooldown,
            float damage,
            float maxHp)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(3f, 0.5f, 0f);
            Object.DestroyImmediate(go.GetComponent<Collider>());

            var bp = go.AddComponent<BehaviorParameters>();
            bp.BehaviorName = behaviorName;
            bp.BrainParameters.VectorObservationSize = CombatObservationMath.SquadObservationSize;
            bp.BrainParameters.NumStackedVectorObservations = 1;
            bp.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(2);
            bp.BehaviorType = BehaviorType.Default;

            var agent = go.AddComponent<SquadEnemyMLAgent>();
            agent.trainingMode = true;
            agent.archetype = archetype;
            agent.coordinator = coord;
            agent.trainingMoveSpeed = speed;
            agent.trainingAttackRange = range;
            agent.trainingAttackCooldown = cooldown;
            agent.trainingDamage = damage;
            agent.trainingMaxHp = maxHp;
            agent.MaxStep = 400;

            var dr = go.AddComponent<DecisionRequester>();
            dr.DecisionPeriod = 5;
            dr.TakeActionsBetweenDecisions = true;

            return agent;
        }

        static GameObject CreateDragonArena(string name, Transform parent)
        {
            var area = new GameObject(name);
            area.transform.SetParent(parent, false);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(area.transform, false);
            ground.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            ground.transform.localScale = new Vector3(22f, 0.5f, 22f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            var dummyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummyGo.name = "DummyPlayer";
            dummyGo.transform.SetParent(area.transform, false);
            dummyGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            Object.DestroyImmediate(dummyGo.GetComponent<Collider>());
            var dummy = dummyGo.AddComponent<SimulatedPlayerDummy>();
            dummy.arenaHalfSize = 10f;

            var dragonGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dragonGo.name = "DragonAgent";
            dragonGo.transform.SetParent(area.transform, false);
            dragonGo.transform.localPosition = new Vector3(0f, 0.5f, 5f);
            dragonGo.transform.localScale = new Vector3(2f, 1.5f, 2f);
            Object.DestroyImmediate(dragonGo.GetComponent<Collider>());

            var bp = dragonGo.AddComponent<BehaviorParameters>();
            bp.BehaviorName = "DragonRL";
            bp.BrainParameters.VectorObservationSize = CombatObservationMath.DragonObservationSize;
            bp.BrainParameters.NumStackedVectorObservations = 1;
            bp.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(4);
            bp.BehaviorType = BehaviorType.Default;

            var agent = dragonGo.AddComponent<DragonMLAgent>();
            agent.trainingMode = true;
            agent.dummyPlayer = dummy;
            agent.MaxStep = 400;

            var dr = dragonGo.AddComponent<DecisionRequester>();
            dr.DecisionPeriod = 5;
            dr.TakeActionsBetweenDecisions = true;

            return area;
        }

        static void AttachSquadModel(string prefabPath, EnemyArchetype archetype, string behaviorName, string modelPath)
        {
            var modelObj = AssetDatabase.LoadAssetAtPath<Object>(modelPath);
            if (modelObj == null)
            {
                Debug.LogWarning($"[MLTrainingSceneBuilder] Model not found at {modelPath}; skipping {prefabPath}.");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var bp = root.GetComponent<BehaviorParameters>() ?? root.AddComponent<BehaviorParameters>();
                bp.BehaviorName = behaviorName;
                bp.BrainParameters.VectorObservationSize = CombatObservationMath.SquadObservationSize;
                bp.BrainParameters.NumStackedVectorObservations = 1;
                bp.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(2);
                bp.BehaviorType = BehaviorType.InferenceOnly;
                AssignModel(bp, modelObj);

                var agent = root.GetComponent<SquadEnemyMLAgent>() ?? root.AddComponent<SquadEnemyMLAgent>();
                agent.trainingMode = false;
                agent.archetype = archetype;
                agent.MaxStep = 0;

                var dr = root.GetComponent<DecisionRequester>() ?? root.AddComponent<DecisionRequester>();
                dr.DecisionPeriod = 5;
                dr.TakeActionsBetweenDecisions = true;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[MLTrainingSceneBuilder] Configured {prefabPath} with {modelPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void AttachDragonModel(string prefabPath, string behaviorName, string modelPath)
        {
            var modelObj = AssetDatabase.LoadAssetAtPath<Object>(modelPath);
            if (modelObj == null)
            {
                Debug.LogWarning($"[MLTrainingSceneBuilder] Model not found at {modelPath}; skipping {prefabPath}.");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var bp = root.GetComponent<BehaviorParameters>() ?? root.AddComponent<BehaviorParameters>();
                bp.BehaviorName = behaviorName;
                bp.BrainParameters.VectorObservationSize = CombatObservationMath.DragonObservationSize;
                bp.BrainParameters.NumStackedVectorObservations = 1;
                bp.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(4);
                bp.BehaviorType = BehaviorType.InferenceOnly;
                AssignModel(bp, modelObj);

                var agent = root.GetComponent<DragonMLAgent>() ?? root.AddComponent<DragonMLAgent>();
                agent.trainingMode = false;
                agent.MaxStep = 0;

                var dr = root.GetComponent<DecisionRequester>() ?? root.AddComponent<DecisionRequester>();
                dr.DecisionPeriod = 5;
                dr.TakeActionsBetweenDecisions = true;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[MLTrainingSceneBuilder] Configured {prefabPath} with {modelPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void AssignModel(BehaviorParameters bp, Object modelObj)
        {
            var so = new SerializedObject(bp);
            var prop = so.FindProperty("m_Model");
            if (prop != null)
            {
                prop.objectReferenceValue = modelObj;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError("[MLTrainingSceneBuilder] Could not find m_Model serialized property on BehaviorParameters!");
            }
        }
    }
}
