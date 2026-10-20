using System.IO;
using Razef.Combat;
using Razef.Core;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>
    /// Generates stylized URP particle textures, materials, and weapon visual effect prefabs.
    /// Idempotent and reproducible via [MenuItem("Razef/Build/VFX")].
    /// </summary>
    public static class VFXBuilder
    {
        public const string VfxArtDir = "Assets/_Game/Art/VFX";
        public const string VfxMatDir = "Assets/_Game/Art/Materials/VFX";
        public const string VfxPrefabDir = "Assets/_Game/Prefabs/VFX";
        public const string MagicOrbPath = "Assets/_Game/Prefabs/Projectiles/MagicOrbProjectile.prefab";
        public const string ArrowProjPath = "Assets/_Game/Prefabs/Projectiles/ArrowProjectile.prefab";

        [MenuItem("Razef/Build/VFX")]
        public static void BuildMenu() => BuildAll();

        public static void BuildAll()
        {
            BuilderUtil.EnsureFolder(VfxArtDir);
            BuilderUtil.EnsureFolder(VfxMatDir);
            BuilderUtil.EnsureFolder(VfxPrefabDir);

            // 1. Textures & Shared Materials
            var circleTex = MakeSoftCircleTexture();
            var addMat = GetParticleMat("VFX_Additive", circleTex, true);
            var orbCoreMat = GreyboxMaterials.GetUnlit("MagicOrbCore", new Color(0.70f, 0.40f, 1.0f));

            // 2. Projectiles
            BuildMagicOrbProjectile(orbCoreMat, addMat);
            UpdateArrowProjectile(addMat);

            // 3. Clean Melee VFX
            BuildClawSwipe();
            BuildSwordSlashClean();
            BuildSpearThrustClean();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        #region Textures & Materials
        /// <summary>The soft circle every particle effect uses; created on first need.</summary>
        public static Texture2D EnsureCircleTexture()
        {
            BuilderUtil.EnsureFolder(VfxArtDir);
            return MakeSoftCircleTexture();
        }

        /// <summary>A glowing ball made of particles (no primitive, GDD §6): a bright core, a small light, and the
        /// projectile's own trail. Particles stay in local space so the core travels with the projectile.</summary>
        public static GameObject GlowCore(Transform parent, Color color, float size, float lightRange = 3f)
        {
            var go = new GameObject("Core");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 0.16f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size);
            main.startColor = color;
            main.maxParticles = 40;
            var emission = ps.emission;
            emission.rateOverTime = 90f;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = BossBuilder.AdditiveGlow();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.type = LightType.Point;
            light.color = color;
            light.range = lightRange;
            light.intensity = 1.5f;
            return go;
        }

        static Texture2D MakeSoftCircleTexture()
        {
            string path = $"{VfxArtDir}/tex_vfx_circle.png";
            if (File.Exists(path))
            {
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (existing != null) return existing;
            }

            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float norm = Mathf.Clamp01(dist / radius);
                    float alpha = Mathf.SmoothStep(1f, 0f, norm);
                    alpha = Mathf.Pow(alpha, 1.6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material GetParticleMat(string name, Texture2D mainTex, bool additive)
        {
            string path = $"{VfxMatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.mainTexture = mainTex;
            if (additive)
            {
                mat.SetFloat("_Surface", 1); // Transparent
                mat.SetFloat("_Blend", 1);   // Additive
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 1);
                mat.SetFloat("_Blend", 0);   // Alpha
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
        #endregion

        #region Projectiles
        static void BuildMagicOrbProjectile(Material orbCoreMat, Material addMat)
        {
            var orbRoot = new GameObject("MagicOrbProjectile");
            var proj = orbRoot.AddComponent<Projectile>();
            var expPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR Explosion 1.prefab");
            proj.impactVfxPrefab = expPrefab;

            // Visual core: particles, not a sphere (GDD §6: no primitives in the final release)
            GlowCore(orbRoot.transform, new Color(0.80f, 0.50f, 1.0f), 0.6f);

            // Particle Aura
            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(orbRoot.transform, false);
            var auraPs = auraGo.AddComponent<ParticleSystem>();
            var auraRen = auraGo.GetComponent<ParticleSystemRenderer>();
            auraRen.sharedMaterial = addMat;
            var aMain = auraPs.main;
            aMain.duration = 1.0f;
            aMain.loop = true;
            aMain.startLifetime = 0.25f;
            aMain.startSpeed = 0.5f;
            aMain.startSize = 0.3f;
            aMain.startColor = new Color(0.80f, 0.45f, 1.0f, 0.85f);
            var aEm = auraPs.emission;
            aEm.rateOverTime = 20f;
            var aShape = auraPs.shape;
            aShape.shapeType = ParticleSystemShapeType.Sphere;
            aShape.radius = 0.25f;

            // Trail
            var trail = orbRoot.AddComponent<TrailRenderer>();
            trail.sharedMaterial = addMat;
            trail.time = 0.25f;
            trail.startWidth = 0.3f;
            trail.endWidth = 0f;
            trail.colorGradient = CreateFadeGradient(new Color(0.85f, 0.45f, 1.0f, 0.9f), new Color(0.40f, 0.10f, 0.80f, 0f));

            PrefabBuilder.SetLayerRecursively(orbRoot, Layers.Projectile);
            SavePrefab(orbRoot, MagicOrbPath);
        }

        static void UpdateArrowProjectile(Material addMat)
        {
            var arrowGo = AssetDatabase.LoadAssetAtPath<GameObject>(ArrowProjPath);
            if (arrowGo == null) return;

            var proj = arrowGo.GetComponent<Projectile>();
            if (proj != null)
            {
                var impPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Slash VFX/Prefabs/Impact.prefab");
                proj.impactVfxPrefab = impPrefab;
            }

            var trail = arrowGo.GetComponent<TrailRenderer>();
            if (trail == null)
            {
                trail = arrowGo.AddComponent<TrailRenderer>();
            }
            trail.sharedMaterial = addMat;
            trail.time = 0.18f;
            trail.startWidth = 0.12f;
            trail.endWidth = 0f;
            trail.colorGradient = CreateFadeGradient(new Color(0.40f, 0.90f, 0.40f, 0.85f), new Color(0.20f, 0.70f, 0.20f, 0f));
            EditorUtility.SetDirty(arrowGo);
        }
        #endregion

        #region Clean Melee VFX Builders
        static void BuildClawSwipe()
        {
            var slashMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Free Slash VFX/Materials/Slash.mat");
            UnityEngine.Mesh slashMesh = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/Free Slash VFX/Model/Slash/Slash .fbx"))
            {
                if (obj is UnityEngine.Mesh m && m.name == "Circle.005")
                {
                    slashMesh = m;
                    break;
                }
            }

            if (slashMesh == null || slashMat == null) return;

            string matPath = $"{VfxMatDir}/Mat_ClawSlash.mat";
            var clawMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (clawMat == null)
            {
                clawMat = new Material(slashMat);
                clawMat.name = "Mat_ClawSlash";
                clawMat.SetColor("_Color", new Color(1.0f, 0.75f, 0.30f, 1.0f));
                clawMat.SetFloat("_Emission", 2.5f);
                AssetDatabase.CreateAsset(clawMat, matPath);
            }

            var root = new GameObject("VFX_ClawSwipe");

            void AddClawStreak(string name, Vector3 localPos, Vector3 localRot, float size, float lifetime)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = localPos;
                go.transform.localEulerAngles = localRot;

                var ps = go.AddComponent<ParticleSystem>();
                var ren = go.GetComponent<ParticleSystemRenderer>();
                ren.renderMode = ParticleSystemRenderMode.Mesh;
                ren.mesh = slashMesh;
                ren.sharedMaterial = clawMat;
                ren.alignment = ParticleSystemRenderSpace.Local;

                var main = ps.main;
                main.playOnAwake = true;
                main.duration = 0.25f;
                main.loop = false;
                main.startLifetime = lifetime;
                main.startSpeed = 0f;
                main.startSize = size;
                main.startRotation3D = true;
                main.startRotationX = 90f * Mathf.Deg2Rad;
                main.startRotationY = 0f;
                main.startRotationZ = 0f;
                main.startColor = new Color(1f, 0.82f, 0.40f, 1f);

                var em = ps.emission;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

                var shape = ps.shape;
                shape.enabled = false;
            }

            AddClawStreak("Claw_Top", new Vector3(0f, 0.10f, 0.08f), new Vector3(0f, 6f, 0f), 0.9f, 0.18f);
            AddClawStreak("Claw_Mid", new Vector3(0f, 0.00f, 0.00f), new Vector3(0f, 0f, 0f), 1.1f, 0.20f);
            AddClawStreak("Claw_Bot", new Vector3(0f, -0.10f, -0.08f), new Vector3(0f, -6f, 0f), 0.9f, 0.18f);

            var sparkGo = new GameObject("Claw_Sparks");
            sparkGo.transform.SetParent(root.transform, false);
            var spPs = sparkGo.AddComponent<ParticleSystem>();
            var spRen = sparkGo.GetComponent<ParticleSystemRenderer>();
            var sparkMat = AssetDatabase.LoadAssetAtPath<Material>($"{VfxMatDir}/M_VFX_Additive.mat");
            spRen.sharedMaterial = sparkMat;
            var sMain = spPs.main;
            sMain.playOnAwake = true;
            sMain.duration = 0.2f;
            sMain.loop = false;
            sMain.startLifetime = 0.15f;
            sMain.startSpeed = 3f;
            sMain.startSize = 0.12f;
            sMain.startColor = new Color(1f, 0.85f, 0.4f, 1f);
            var sEm = spPs.emission;
            sEm.rateOverTime = 0f;
            sEm.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 6) });
            var sShape = spPs.shape;
            sShape.shapeType = ParticleSystemShapeType.Sphere;
            sShape.radius = 0.2f;

            SavePrefab(root, $"{VfxPrefabDir}/VFX_ClawSwipe.prefab");
        }

        static void BuildSwordSlashClean()
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Slash VFX/Prefabs/Slash VFX.prefab");
            if (basePrefab == null) return;

            var inst = Object.Instantiate(basePrefab);
            inst.name = "VFX_SwordSlash_Clean";

            var impactChild = inst.transform.Find("Impact");
            if (impactChild != null) Object.DestroyImmediate(impactChild.gameObject);
            var smokeChild = inst.transform.Find("Smoke");
            if (smokeChild != null) Object.DestroyImmediate(smokeChild.gameObject);
            var pointLightChild = inst.transform.Find("Point Light");
            if (pointLightChild != null) Object.DestroyImmediate(pointLightChild.gameObject);

            foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.playOnAwake = true;
                main.duration = 0.35f;
                if (ps.gameObject == inst)
                {
                    main.startLifetime = 0.35f;
                    main.startSize = 2.2f;
                }
            }

            SavePrefab(inst, $"{VfxPrefabDir}/VFX_SwordSlash_Clean.prefab");
        }

        static void BuildSpearThrustClean()
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Slash VFX/Prefabs/Slash Fire VFX.prefab");
            if (basePrefab == null) return;

            var inst = Object.Instantiate(basePrefab);
            inst.name = "VFX_SpearThrust_Clean";

            var impactChild = inst.transform.Find("Impact");
            if (impactChild != null) Object.DestroyImmediate(impactChild.gameObject);
            var smokeChild = inst.transform.Find("Smoke");
            if (smokeChild != null) Object.DestroyImmediate(smokeChild.gameObject);
            var pointLightChild = inst.transform.Find("Point Light");
            if (pointLightChild != null) Object.DestroyImmediate(pointLightChild.gameObject);

            foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.playOnAwake = true;
                main.duration = 0.35f;
                if (ps.gameObject == inst)
                {
                    main.startLifetime = 0.35f;
                    main.startSize = 3.6f;
                }
            }

            SavePrefab(inst, $"{VfxPrefabDir}/VFX_SpearThrust_Clean.prefab");
        }
        #endregion

        #region Helpers
        static Gradient CreateFadeGradient(Color start, Color end)
        {
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(start.a, 0f), new GradientAlphaKey(end.a, 1f) }
            );
            return grad;
        }

        static void SavePrefab(GameObject go, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }
        #endregion
    }
}
