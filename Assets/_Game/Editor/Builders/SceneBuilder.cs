using Razef.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Razef.Editor
{
    /// <summary>Builds the Sandbox (manual checks) and Game scenes from code.</summary>
    public static class SceneBuilder
    {
        public const string SandboxPath = "Assets/_Game/Scenes/Sandbox.unity";

        [MenuItem("Razef/Build/Sandbox Scene")]
        public static void BuildSandbox()
        {
            SaveDirtyScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            AddLight();
            var floor = PrefabBuilder.Primitive(PrimitiveType.Cube, "Floor", null, new Vector3(0f, -0.5f, 0f), new Vector3(26f, 1f, 20f),
                GreyboxMaterials.Get("Floor", new Color(0.55f, 0.55f, 0.58f)), keepCollider: true);
            floor.isStatic = true;

            var obstacleMat = GreyboxMaterials.Get("Obstacle", new Color(0.50f, 0.33f, 0.18f));
            foreach (var p in new[] { new Vector3(-6, 1, 4), new Vector3(6, 1, 4), new Vector3(-6, 1, -4), new Vector3(6, 1, -4) })
            {
                var box = PrefabBuilder.Primitive(PrimitiveType.Cube, "Obstacle", null, p, new Vector3(2f, 2f, 2f), obstacleMat, keepCollider: true);
                box.layer = Layers.Obstacle;
                box.isStatic = true;
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath));
            player.transform.position = new Vector3(0f, 0f, -6f);
            AddCamera(player.transform);

            BuilderUtil.EnsureFolder("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, SandboxPath);
        }

        public const string AISandboxPath = "Assets/_Game/Scenes/AISandbox.unity";
        public const string GamePath = "Assets/_Game/Scenes/Game.unity";

        /// <summary>The real game scene; also makes it the only scene in Build Settings.</summary>
        [MenuItem("Razef/Build/Game Scene")]
        public static void BuildGameScene()
        {
            SaveDirtyScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddLight();
            var cam = AddCamera(null);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 14.7f, -18.3f), Quaternion.Euler(55f, 0f, 0f));

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            var levelContainer = new GameObject("Level").transform;
            var dungeonGen = levelContainer.gameObject.AddComponent<Razef.PCG.DungeonGenerator>();
            var levelManager = new GameObject("LevelManager").AddComponent<LevelManager>();
            levelManager.container = levelContainer;
            levelManager.dungeonGenerator = dungeonGen;

            var manager = new GameObject("GameManager").AddComponent<GameManager>();
            manager.config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset");
            manager.levelManager = levelManager;
            manager.cameraFollow = cam.GetComponent<CameraFollow>();

            BuilderUtil.EnsureFolder("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, GamePath);
            SetBuildScenes();
        }

        public const string MainMenuPath = "Assets/_Game/Scenes/MainMenu.unity";
        public const string MainMenuUIPath = "Assets/_Game/Prefabs/UI/MainMenuUI.prefab";

        /// <summary>Main menu scene (build index 0): camera, EventSystem and the MainMenuUI prefab (rebuilt first).</summary>
        [MenuItem("Razef/Build/Main Menu Scene")]
        public static void BuildMainMenuScene()
        {
            SaveDirtyScenes();
            MainMenuBuilder.BuildPrefab();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(5 / 255f, 10 / 255f, 11 / 255f);
            cam.gameObject.AddComponent<AudioListener>();

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuUIPath));

            BuilderUtil.EnsureFolder("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, MainMenuPath);
            SetBuildScenes();
        }

        /// <summary>Build Settings = [MainMenu (0), Game (1)], skipping a scene that hasn't been built yet.</summary>
        static void SetBuildScenes()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var path in new[] { MainMenuPath, GamePath })
                if (System.IO.File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Dev scene: one level + its squad around an unarmed player (no game flow). Opens it and saves it.</summary>
        public static void BuildAISandbox(int levelNumber)
        {
            SaveDirtyScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddLight();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath));
            AddCamera(player.transform);

            var managers = new GameObject("LevelManager");
            var levelManager = managers.AddComponent<LevelManager>();
            levelManager.container = new GameObject("Level").transform;
            var sandbox = managers.AddComponent<Razef.DebugTools.AISandbox>();
            sandbox.config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset");
            sandbox.levelNumber = levelNumber;
            sandbox.levelManager = levelManager;

            BuilderUtil.EnsureFolder("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, AISandboxPath);
        }

        public static void AddLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        public static Camera AddCamera(Transform target)
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
            cam.fieldOfView = 60f;
            cam.gameObject.AddComponent<AudioListener>();
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = target;
            if (target != null) follow.SnapToTarget();
            return cam;
        }

        static void SaveDirtyScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isDirty && !string.IsNullOrEmpty(s.path)) EditorSceneManager.SaveScene(s);
            }
        }
    }
}
