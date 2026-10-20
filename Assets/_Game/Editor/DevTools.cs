using System.IO;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Helpers for scripted play-mode checks driven over Unity MCP.</summary>
    public static class DevTools
    {
        /// <summary>Runs <paramref name="frames"/> frames synchronously (Time advances per frame), which works even while
        /// the Editor window is in the background. Play mode must already be paused: stepping from a command that runs
        /// inside a live player loop makes Unity report a recursive PlayerLoop call. Returns false (and pauses) otherwise;
        /// issue the step again from the next command.</summary>
        public static bool StepFrames(int frames)
        {
            if (!EditorApplication.isPlaying) return false;
            if (!EditorApplication.isPaused)
            {
                EditorApplication.isPaused = true;
                Debug.LogWarning("DevTools.StepFrames: play mode was running; paused it. Step again from the next command.");
                return false;
            }
            for (int i = 0; i < frames; i++) EditorApplication.Step();
            return true;
        }

        /// <summary>Starts a player build on the next Editor tick (so the MCP call returns at once) and writes the outcome to
        /// <c>Temp/razef-build-{target}.txt</c>: line 1 is "BUILD: Succeeded|Failed|RUNNING", then size, time and errors.</summary>
        public static string BuildDeferred(BuildTarget target, string locationPath)
        {
            string report = $"Temp/razef-build-{target}.txt";
            File.WriteAllText(report, "BUILD: RUNNING\n");
            EditorApplication.delayCall += () =>
            {
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Game/Scenes/Game.unity" },
                    locationPathName = locationPath,
                    target = target,
                    options = BuildOptions.None,
                };
                var result = BuildPipeline.BuildPlayer(options);
                var s = result.summary;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"BUILD: {s.result}");
                sb.AppendLine($"size={s.totalSize / (1024f * 1024f):0.0} MB time={s.totalTime} errors={s.totalErrors} warnings={s.totalWarnings}");
                foreach (var step in result.steps)
                    foreach (var m in step.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("ERROR " + m.content);
                File.WriteAllText(report, sb.ToString());
            };
            return report;
        }

        /// <summary>Instantiates a level prefab with coloured markers (cyan player spawn, red enemy spawns, blue patrol,
        /// green cover, gold altar) and captures it from straight above.</summary>
        public static string CaptureLevelLayout(GameObject levelPrefab, string fileName)
        {
            var instance = Object.Instantiate(levelPrefab, new Vector3(0f, -200f, 0f), Quaternion.identity);
            var root = instance.GetComponent<Razef.Levels.LevelRoot>();
            void Marker(Transform t, Color c, float size)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(m.GetComponent<Collider>());
                m.transform.SetParent(instance.transform, true);
                m.transform.position = t.position + Vector3.up * 2.5f;
                m.transform.localScale = Vector3.one * size;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.SetColor("_BaseColor", c);
                m.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Marker(root.playerSpawn, Color.cyan, 1.2f);
            foreach (var t in root.enemySpawns) Marker(t, Color.red, 1f);
            foreach (var t in root.patrolPoints) Marker(t, Color.blue, 0.7f);
            foreach (var c in instance.GetComponentsInChildren<Razef.Levels.CoverPoint>()) Marker(c.transform, Color.green, 0.5f);
            Marker(root.altarPoint, new Color(1f, 0.8f, 0.2f), 1f);

            var camGo = new GameObject("LayoutCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 12.5f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, -170f, 1f), Quaternion.Euler(90f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            string path = Render(cam, fileName, 1000, 900);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(instance);
            return path;
        }

        /// <summary>Puts the player and every enemy prefab side by side in their idle pose and captures them twice: from
        /// the side (orthographic, so heights compare 1:1) and from the game camera's pitch. Returns both paths.</summary>
        public static string CaptureCharacterLineup(string fileName = "lineup")
        {
            string[] prefabs =
            {
                "Assets/_Game/Prefabs/Player/Player.prefab", "Assets/_Game/Prefabs/Enemies/Enemy_Flanker.prefab",
                "Assets/_Game/Prefabs/Enemies/Enemy_Shooter.prefab", "Assets/_Game/Prefabs/Enemies/Enemy_Vanguard.prefab",
                "Assets/_Game/Prefabs/Enemies/Enemy_VanguardElite.prefab", "Assets/_Game/Prefabs/Enemies/Enemy_Dragon.prefab",
            };
            var stage = new GameObject("LineupStage").transform;
            stage.position = new Vector3(0f, -300f, 0f);
            var animators = new System.Collections.Generic.List<Animator>();
            float x = 0f;
            foreach (var p in prefabs)
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p), stage);
                float half = go.name.Contains("Dragon") ? 4.5f : 1.3f;
                x += half;
                go.transform.localPosition = new Vector3(x, 0f, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                x += half;
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false;
                animators.Add(go.GetComponentInChildren<Animator>());
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(stage, false);
            floor.transform.localPosition = new Vector3(x / 2f, 0f, 0f);
            floor.transform.localScale = new Vector3(4f, 1f, 2f);
            var sun = new GameObject("LineupSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.SetParent(stage, false);
            sun.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
            var camGo = new GameObject("LineupCam");
            camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f);

            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                foreach (var a in animators)
                {
                    var idle = System.Linq.Enumerable.FirstOrDefault(a.runtimeAnimatorController.animationClips, c => c.name.ToLower().Contains("idle"));
                    if (idle != null) AnimationMode.SampleAnimationClip(a.gameObject, idle, 0.3f);
                }
                AnimationMode.EndSampling();

                cam.orthographic = true;
                cam.orthographicSize = 4.5f;
                cam.transform.localPosition = new Vector3(x / 2f, 4f, -30f);
                cam.transform.localRotation = Quaternion.identity;
                Render(cam, fileName + "_side.png", 1800, 800); // the first render after sampling comes out empty
                string side = Render(cam, fileName + "_side.png", 1800, 800);

                cam.orthographic = false;
                cam.fieldOfView = 60f;
                cam.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
                cam.transform.localPosition = new Vector3(x / 2f, 0f, 0f) - cam.transform.forward * 16f;
                string game = Render(cam, fileName + "_game.png", 1800, 800);
                return side + "\n" + game;
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(stage.gameObject);
            }
        }

        /// <summary>Renders <see cref="Camera.main"/> (overlay UI is not included) to a PNG and returns its path.</summary>
        public static string CaptureMainCamera(string fileName = "capture.png", int width = 1280, int height = 720)
        {
            var cam = Camera.main;
            if (cam == null) return "no main camera";
            return Render(cam, fileName, width, height);
        }

        /// <summary>Like <see cref="CaptureMainCamera"/> but includes overlay canvases (temporarily switched to
        /// Screen Space - Camera on the main camera).</summary>
        public static string CaptureWithUI(string fileName, int width = 1600, int height = 900)
        {
            var cam = Camera.main;
            if (cam == null) return "no main camera";
            var canvases = Object.FindObjectsByType<Canvas>();
            var switched = new System.Collections.Generic.List<Canvas>();
            foreach (var c in canvases)
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
                switched.Add(c);
            }
            Canvas.ForceUpdateCanvases();
            string path = Render(cam, fileName, width, height);
            foreach (var c in switched) c.renderMode = RenderMode.ScreenSpaceOverlay;
            return path;
        }

        /// <summary>Edit-mode capture of a UI prefab on a 1920×1080-reference canvas in a preview scene (nothing touches
        /// the open scene). <paramref name="backdrop"/> puts the menu background + fog behind it; <paramref name="prepare"/>
        /// can set state (e.g. select a row) before rendering.</summary>
        public static string CapturePrefabUI(string prefabPath, string fileName, bool backdrop = true,
            System.Action<GameObject> prepare = null, int width = 1600, int height = 900)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return "no prefab at " + prefabPath;
            var theme = Razef.UI.UiTheme.Load();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(width, height, 24);
            try
            {
                var camGo = new GameObject("Camera");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.targetTexture = rt;

                var canvasGo = new GameObject("Canvas", typeof(RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasGo, scene);
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                if (backdrop && theme != null)
                {
                    UIKit.Backdrop(canvasGo.transform, "Background", theme.background, Color.white);
                    var fog = UIKit.Img(canvasGo.transform, "Fog", theme.fog, Color.white);
                    fog.rectTransform.anchorMin = Vector2.zero;
                    fog.rectTransform.anchorMax = new Vector2(1f, 0.38f);
                    fog.rectTransform.offsetMin = fog.rectTransform.offsetMax = Vector2.zero;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(canvasGo.transform, false);
                prepare?.Invoke(instance);

                Canvas.ForceUpdateCanvases();
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvasGo.transform);
                foreach (var text in canvasGo.GetComponentsInChildren<TMPro.TMP_Text>(true)) text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                string path = Render(cam, fileName, width, height);
                cam.targetTexture = null;
                return path;
            }
            finally
            {
                rt.Release();
                Object.DestroyImmediate(rt);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static string Render(Camera cam, string fileName, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;

            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;

            Directory.CreateDirectory("Temp/Captures");
            string path = Path.GetFullPath(Path.Combine("Temp/Captures", fileName));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            return path;
        }
    }
}
