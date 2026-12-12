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
        public const string EnemyVanguardSlamPath = VfxPrefabDir + "/VFX_EnemyVanguardSlam.prefab";
        public const string EnemyEliteSlamPath = VfxPrefabDir + "/VFX_EnemyEliteSlam.prefab";
        public const string EnemyFlankerSlashPath = VfxPrefabDir + "/VFX_EnemyFlankerSlash.prefab";
        public const string EnemyFlankerBackstabPath = VfxPrefabDir + "/VFX_EnemyFlankerBackstab.prefab";
        public const string EnemyFrostImpactPath = VfxPrefabDir + "/VFX_EnemyFrostImpact.prefab";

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

            // 4. Enemy Attack VFX
            BuildEnemyVfx(addMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static Material EnsureShinyMaterial() =>
            UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Double Slash/Shiny.mat"));

        public static Material EnsureShockwaveMaterial() =>
            UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Explosion Slash/Fire Explosion/Fire Shockwave.mat"));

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
            SetBlend(mat, additive);

            EditorUtility.SetDirty(mat);
            return mat;
        }
        #endregion

        /// <summary>URP Particles/Unlit transparent blend. Additive is URP's _Blend 2 (One, no premultiply keyword):
        /// _Blend 1 is premultiply, which without _ALPHAPREMULTIPLY_ON draws every particle as a square.</summary>
        public static void SetBlend(Material mat, bool additive)
        {
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", additive ? 2 : 0);
            mat.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        /// <summary>Solid, alpha-blended URP material for the melee swing trails and the hammer's ground ring
        /// (spec 2026-12-08). No texture: a soft dot stretched along a trail leaves only a faint blob.</summary>
        public static Material EnsureTrailMaterial()
        {
            BuilderUtil.EnsureFolder(VfxMatDir);
            string path = $"{VfxMatDir}/M_VFX_Trail.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", null);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Cull", 0); // both faces
            SetBlend(mat, additive: false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        #region Projectiles
        static void BuildMagicOrbProjectile(Material orbCoreMat, Material addMat)
        {
            var orbRoot = new GameObject("MagicOrbProjectile");
            var proj = orbRoot.AddComponent<Projectile>();
            proj.illuminateWhileFlying = true;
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
            var targetPath = $"{VfxPrefabDir}/VFX_SwordSlash_Clean.prefab";
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Slash VFX/Prefabs/Slash VFX.prefab");
            if (basePrefab == null) basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            if (basePrefab == null) return;

            var inst = Object.Instantiate(basePrefab);
            inst.name = "VFX_SwordSlash_Clean";

            var impactChild = inst.transform.Find("Impact");
            if (impactChild != null) Object.DestroyImmediate(impactChild.gameObject);
            var smokeChild = inst.transform.Find("Smoke");
            if (smokeChild != null) Object.DestroyImmediate(smokeChild.gameObject);
            var pointLightChild = inst.transform.Find("Point Light");
            if (pointLightChild != null) Object.DestroyImmediate(pointLightChild.gameObject);

            // Orient the slash forward (+Z) so it sweeps cleanly across the forward 90-degree attack cone
            inst.transform.localRotation = Quaternion.Euler(0f, 83f, 0f);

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

        const string SlashFx = "Assets/Matthew Guz/Slash Effects FREE/Materials/";

        /// <summary>The spear's thrust (Slash Effects FREE). The pack's materials use the Built-in "Particles/Standard
        /// Unlit" shader, which URP draws magenta or not at all, so the prefab uses URP copies (<see cref="UrpParticleCopy"/>).</summary>
        public static void BuildSpearThrustClean()
        {
            var hitMat = UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Basic Slash/Hit.mat"));
            var slashMat = UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Basic Slash/Slash.mat"));
            var shockwaveMat = UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Explosion Slash/Fire Explosion/Fire Shockwave.mat"));
            if (shockwaveMat == null) shockwaveMat = hitMat;
            var shinyMat = UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Double Slash/Shiny.mat"));
            if (shinyMat == null) shinyMat = hitMat;
            var sparksMat = UrpParticleCopy(AssetDatabase.LoadAssetAtPath<Material>(SlashFx + "Explosion Slash/Sparks.mat"));
            if (sparksMat == null) sparksMat = hitMat;

            if (hitMat == null) return;

            var root = new GameObject("VFX_SpearThrust_Clean");

            Color spearColor = new Color(1.0f, 0.78f, 0.35f, 1.0f);
            Color coreColor = new Color(1.0f, 0.95f, 0.75f, 1.0f);

            // 1. Root Primary Piercing Stream: 3D ribbon laser trail along forward vector
            var rootPs = root.AddComponent<ParticleSystem>();
            var rootPsr = root.GetComponent<ParticleSystemRenderer>();
            rootPsr.sharedMaterial = hitMat;
            rootPsr.trailMaterial = slashMat != null ? slashMat : hitMat;
            rootPsr.renderMode = ParticleSystemRenderMode.None; // 3D ribbon trails only

            var main = rootPs.main;
            main.playOnAwake = true;
            main.loop = false;
            main.duration = 0.30f;
            main.startLifetime = 0.15f;
            main.startSpeed = 29f; // Reaches 4.1m forward in 0.14s
            main.startSize = 0.30f;
            main.startColor = spearColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = rootPs.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });

            var shape = rootPs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 0.1f;
            shape.radius = 0.02f;

            var trails = rootPs.trails;
            trails.enabled = true;
            trails.ratio = 1.0f;
            trails.lifetime = new ParticleSystem.MinMaxCurve(0.18f);
            trails.minVertexDistance = 0.05f;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 0.05f));
            trails.colorOverLifetime = CreateFadeGradient(spearColor, new Color(spearColor.r, spearColor.g, spearColor.b, 0f));

            // 2. Inner Core Laser: intense white-gold piercing laser along the center
            var coreGo = new GameObject("Core_Beam");
            coreGo.transform.SetParent(root.transform, false);
            var corePs = coreGo.AddComponent<ParticleSystem>();
            var corePsr = coreGo.GetComponent<ParticleSystemRenderer>();
            corePsr.sharedMaterial = hitMat;
            corePsr.trailMaterial = hitMat;
            corePsr.renderMode = ParticleSystemRenderMode.None;

            var cMain = corePs.main;
            cMain.playOnAwake = true;
            cMain.loop = false;
            cMain.duration = 0.30f;
            cMain.startLifetime = 0.15f;
            cMain.startSpeed = 30f;
            cMain.startSize = 0.20f;
            cMain.startColor = coreColor;
            cMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var cEm = corePs.emission;
            cEm.rateOverTime = 0f;
            cEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });

            var cShape = corePs.shape;
            cShape.shapeType = ParticleSystemShapeType.Cone;
            cShape.angle = 0.05f;
            cShape.radius = 0.01f;

            var cTrails = corePs.trails;
            cTrails.enabled = true;
            cTrails.ratio = 1.0f;
            cTrails.lifetime = new ParticleSystem.MinMaxCurve(0.18f);
            cTrails.minVertexDistance = 0.05f;
            cTrails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.22f, 1f, 0.02f));
            cTrails.colorOverLifetime = CreateFadeGradient(coreColor, new Color(coreColor.r, coreColor.g, coreColor.b, 0f));

            // 3. Muzzle Flash: explosive energy pop at spear thrust origin (player position)
            var muzzleGo = new GameObject("Muzzle_Flash");
            muzzleGo.transform.SetParent(root.transform, false);
            var mPs = muzzleGo.AddComponent<ParticleSystem>();
            var mPsr = muzzleGo.GetComponent<ParticleSystemRenderer>();
            mPsr.sharedMaterial = hitMat;
            mPsr.renderMode = ParticleSystemRenderMode.Billboard;

            var mMain = mPs.main;
            mMain.playOnAwake = true;
            mMain.loop = false;
            mMain.duration = 0.25f;
            mMain.startLifetime = 0.12f;
            mMain.startSpeed = 4f;
            mMain.startSize = 0.55f;
            mMain.startColor = coreColor;
            mMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var mEm = mPs.emission;
            mEm.rateOverTime = 0f;
            mEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) });

            var mShape = mPs.shape;
            mShape.shapeType = ParticleSystemShapeType.Sphere;
            mShape.radius = 0.1f;

            var mSizeLife = mPs.sizeOverLifetime;
            mSizeLife.enabled = true;
            mSizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            // 4. Tip Burst: sparks burst when spear reaches maximum extension (4.1m)
            var hitChild = new GameObject("Hit");
            hitChild.transform.SetParent(root.transform, false);
            hitChild.transform.localPosition = new Vector3(0f, 0f, 4.1f);
            var tipPs = hitChild.AddComponent<ParticleSystem>();
            var tipPsr = hitChild.GetComponent<ParticleSystemRenderer>();
            tipPsr.sharedMaterial = sparksMat;
            tipPsr.renderMode = ParticleSystemRenderMode.Billboard;

            var tipMain = tipPs.main;
            tipMain.playOnAwake = true;
            tipMain.loop = false;
            tipMain.duration = 0.30f;
            tipMain.startLifetime = 0.18f;
            tipMain.startSpeed = 16f;
            tipMain.startSize = 0.22f;
            tipMain.startColor = coreColor;
            tipMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var tipEm = tipPs.emission;
            tipEm.rateOverTime = 0f;
            tipEm.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 20) });

            var tipShape = tipPs.shape;
            tipShape.shapeType = ParticleSystemShapeType.Sphere;
            tipShape.radius = 0.15f;

            var tipSizeLife = tipPs.sizeOverLifetime;
            tipSizeLife.enabled = true;
            tipSizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            // 5. Tip Shockwave: expanding circular energy ring perpendicular to thrust
            var tipSwGo = new GameObject("Shockwave");
            tipSwGo.transform.SetParent(root.transform, false);
            tipSwGo.transform.localPosition = new Vector3(0f, 0f, 4.1f);
            tipSwGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var swPs = tipSwGo.AddComponent<ParticleSystem>();
            var swPsr = tipSwGo.GetComponent<ParticleSystemRenderer>();
            swPsr.sharedMaterial = shockwaveMat;
            swPsr.renderMode = ParticleSystemRenderMode.Billboard;

            var swMain = swPs.main;
            swMain.playOnAwake = true;
            swMain.loop = false;
            swMain.duration = 0.30f;
            swMain.startLifetime = 0.20f;
            swMain.startSpeed = 0f;
            swMain.startSize = 0.8f;
            swMain.startColor = spearColor;
            swMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var swEm = swPs.emission;
            swEm.rateOverTime = 0f;
            swEm.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 1) });

            var swSizeLife = swPs.sizeOverLifetime;
            swSizeLife.enabled = true;
            swSizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 2.2f));

            var swColLife = swPs.colorOverLifetime;
            swColLife.enabled = true;
            swColLife.color = CreateFadeGradient(spearColor, new Color(spearColor.r, spearColor.g, spearColor.b, 0f));

            // 6. Tip Star: sharp glint at spearhead point
            var tipStarGo = new GameObject("Tip_Star");
            tipStarGo.transform.SetParent(root.transform, false);
            tipStarGo.transform.localPosition = new Vector3(0f, 0f, 4.1f);
            var starPs = tipStarGo.AddComponent<ParticleSystem>();
            var starPsr = tipStarGo.GetComponent<ParticleSystemRenderer>();
            starPsr.sharedMaterial = shinyMat;
            starPsr.renderMode = ParticleSystemRenderMode.Billboard;

            var starMain = starPs.main;
            starMain.playOnAwake = true;
            starMain.loop = false;
            starMain.duration = 0.30f;
            starMain.startLifetime = 0.16f;
            starMain.startSpeed = 0f;
            starMain.startSize = 1.3f;
            starMain.startColor = coreColor;
            starMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var starEm = starPs.emission;
            starEm.rateOverTime = 0f;
            starEm.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 1) });

            var starSizeLife = starPs.sizeOverLifetime;
            starSizeLife.enabled = true;
            starSizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.3f, 1f, 0f));

            root.transform.localScale = Vector3.one;

            SavePrefab(root, $"{VfxPrefabDir}/VFX_SpearThrust_Clean.prefab");
        }
        #endregion

        #region Enemy Attack VFX Builders
        static void BuildEnemyVfx(Material addMat)
        {
            const string groundHitPath = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab";
            const string fireCrossPath = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Fire/CFXR4 Sword Hit FIRE (Cross).prefab";
            const string plainCrossPath = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Plain/CFXR4 Sword Hit PLAIN (Cross).prefab";
            const string impactPath = "Assets/Free Slash VFX/Prefabs/Impact.prefab";
            const string swordSlashPath = VfxPrefabDir + "/VFX_SwordSlash_Clean.prefab";

            // 1. Vanguard Slam: compact ground shockwave + warm amber dust/sparks
            {
                var root = new GameObject("VFX_EnemyVanguardSlam");
                AddVfxChild(root.transform, groundHitPath, "GroundHit", Vector3.zero, Vector3.zero, 0.55f, new Color(1f, 0.72f, 0.35f, 1f));
                AddRadialSparks(root.transform, "SlamSparks", addMat, new Color(1f, 0.68f, 0.28f, 1f), 14, 4.5f, 0.16f);
                SavePrefab(root, EnemyVanguardSlamPath);
            }

            // 2. Vanguard Elite Slam: larger fiery shockwave + crimson cross flare
            {
                var root = new GameObject("VFX_EnemyEliteSlam");
                AddVfxChild(root.transform, groundHitPath, "GroundHit", Vector3.zero, Vector3.zero, 0.72f, new Color(1f, 0.32f, 0.14f, 1f));
                AddVfxChild(root.transform, fireCrossPath, "FireCross", new Vector3(0f, 0.85f, 0f), Vector3.zero, 0.55f, null);
                AddRadialSparks(root.transform, "EliteSparks", addMat, new Color(1f, 0.28f, 0.10f, 1f), 20, 5.5f, 0.20f);
                SavePrefab(root, EnemyEliteSlamPath);
            }

            // 3. Flanker Normal Slash: fast violet blade arc
            {
                var root = new GameObject("VFX_EnemyFlankerSlash");
                AddVfxChild(root.transform, swordSlashPath, "Slash", Vector3.zero, Vector3.zero, 0.58f, new Color(0.78f, 0.35f, 1f, 1f));
                SavePrefab(root, EnemyFlankerSlashPath);
            }

            // 4. Flanker Backstab: crimson-magenta blade arc + cross flare
            {
                var root = new GameObject("VFX_EnemyFlankerBackstab");
                var crimson = new Color(1f, 0.16f, 0.42f, 1f);
                AddVfxChild(root.transform, swordSlashPath, "Slash", Vector3.zero, Vector3.zero, 0.72f, crimson);
                AddVfxChild(root.transform, plainCrossPath, "BackstabCross", Vector3.zero, Vector3.zero, 0.55f, crimson);
                SavePrefab(root, EnemyFlankerBackstabPath);
            }

            // 5. Shooter Frost Bolt Impact: icy burst when EnemyProjectile hits player or obstacle
            {
                var root = new GameObject("VFX_EnemyFrostImpact");
                var frost = new Color(0.45f, 0.80f, 1f, 1f);
                AddVfxChild(root.transform, impactPath, "Impact", Vector3.zero, Vector3.zero, 0.52f, frost);
                AddRadialSparks(root.transform, "FrostSparks", addMat, frost, 12, 3.8f, 0.14f);
                SavePrefab(root, EnemyFrostImpactPath);
            }
        }

        public static GameObject AddVfxChild(Transform parent, string assetPath, string name, Vector3 localPos, Vector3 localEuler, float scale, Color? tint)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) return null;
            var child = Object.Instantiate(src, parent);
            child.name = name;
            child.transform.localPosition = localPos;
            child.transform.localRotation = Quaternion.Euler(localEuler) * src.transform.localRotation;
            child.transform.localScale = src.transform.localScale * scale;
            // Strip CFXR_Effect so enemy swings don't trigger camera shake or premature self-destruct.
            foreach (var mb in child.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb.GetType().Name == "CFXR_Effect") Object.DestroyImmediate(mb);
            foreach (var ps in child.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.playOnAwake = true;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                if (tint.HasValue) main.startColor = tint.Value;
            }
            return child;
        }

        static void AddRadialSparks(Transform parent, string name, Material mat, Color color, short count, float speed, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = mat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = false;
            main.duration = 0.25f;
            main.startLifetime = 0.22f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = CreateFadeGradient(color, new Color(color.r, color.g, color.b, 0f));
        }
        #endregion

        #region Helpers
        /// <summary>A URP "Particles/Unlit" copy of a Built-in particle material (Particles/Standard Unlit), saved as
        /// <c>URP_&lt;name&gt;.mat</c> in <see cref="VfxMatDir"/>: same texture, same (HDR) colour, same blend: additive
        /// when the vendor adds (DstBlend One), alpha otherwise. The vendor material is left untouched. Rebuilt in place.</summary>
        public static Material UrpParticleCopy(Material vendor)
        {
            if (vendor == null) return null;
            BuilderUtil.EnsureFolder(VfxMatDir);
            string path = $"{VfxMatDir}/URP_{vendor.name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = mat == null;
            if (create) mat = new Material(shader);
            mat.shader = shader;
            if (vendor.HasProperty("_MainTex")) mat.SetTexture("_BaseMap", vendor.GetTexture("_MainTex"));
            if (vendor.HasProperty("_Color")) mat.SetColor("_BaseColor", vendor.GetColor("_Color"));
            bool additive = vendor.HasProperty("_DstBlend") && Mathf.Approximately(vendor.GetFloat("_DstBlend"), (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", vendor.HasProperty("_Cull") ? vendor.GetFloat("_Cull") : 2f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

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
