using System.Collections.Generic;
using System.IO;
using Razef.Player;
using Razef.Stats;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>
    /// Bakes 2D Sprite icons from 3D weapon models and procedural buff auras.
    /// Saves crisp transparent PNGs for all weapons and buffs, configures them as Sprites,
    /// and assigns them to the WeaponDefinition and BuffDefinition ScriptableObjects.
    /// </summary>
    public static class WeaponIconBaker
    {
        public const string IconsRoot = "Assets/_Game/Textures/Icons";
        public const string WeaponsDir = IconsRoot + "/Weapons";
        public const string BuffsDir = IconsRoot + "/Buffs";

        const int IconResolution = 256;

        struct BuffMeta
        {
            public string weaponId;
            public string auraType;

            public BuffMeta(string weapon, string aura)
            {
                weaponId = weapon;
                auraType = aura;
            }
        }

        static readonly Dictionary<string, BuffMeta> BuffMapping = new Dictionary<string, BuffMeta>
        {
            // Pedang (Sword)
            ["bloodthirsty"] = new BuffMeta("sword", "blood"),
            ["dual_wield"] = new BuffMeta("sword", "dual"),
            ["heavy_blade"] = new BuffMeta("sword", "heavy"),

            // Panah (Bow)
            ["spread_shot"] = new BuffMeta("bow", "spread"),
            ["sniper_string"] = new BuffMeta("bow", "sniper"),
            ["agility_draw"] = new BuffMeta("bow", "agility"),

            // Tombak (Spear)
            ["phalanx_stance"] = new BuffMeta("spear", "shield"),
            ["long_reach"] = new BuffMeta("spear", "reach"),
            ["lightning_thrust"] = new BuffMeta("spear", "lightning"),

            // Palu (Hammer)
            ["earthquake"] = new BuffMeta("hammer", "shockwave"),
            ["berserker_smash"] = new BuffMeta("hammer", "berserk"),
            ["lightweight_alloy"] = new BuffMeta("hammer", "alloy"),

            // Tongkat (Staff)
            ["overcharge"] = new BuffMeta("staff", "overcharge"),
            ["mana_shield"] = new BuffMeta("staff", "manashield"),
            ["homing_missile"] = new BuffMeta("staff", "homing"),
        };

        [MenuItem("Razef/Bake/Weapon and Buff Icons")]
        public static void BakeAllMenu()
        {
            BakeAll();
        }

        public static void BakeAll()
        {
            BuilderUtil.EnsureFolder(IconsRoot);
            BuilderUtil.EnsureFolder(WeaponsDir);
            BuilderUtil.EnsureFolder(BuffsDir);

            var weaponIds = new[] { "sword", "bow", "spear", "hammer", "staff", "fists" };
            var weaponDefs = new Dictionary<string, WeaponDefinition>();
            foreach (var wid in weaponIds)
            {
                var assetName = wid switch
                {
                    "sword" => "Sword",
                    "bow" => "Bow",
                    "spear" => "Spear",
                    "hammer" => "Hammer",
                    "staff" => "Staff",
                    "fists" => "Fists",
                    _ => wid
                };
                var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Game/Data/Weapons/Weapon_{assetName}.asset");
                if (w != null) weaponDefs[wid] = w;
            }

            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");

            BuilderUtil.InScratchScene(() =>
            {
                // Setup Camera
                var camGo = new GameObject("IconBakeCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // transparent background
                cam.orthographic = true;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.transform.rotation = Quaternion.identity;

                // Setup Key & Fill Lights
                var keyLightGo = new GameObject("KeyLight");
                var keyLight = keyLightGo.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.color = new Color(1f, 0.98f, 0.94f);
                keyLight.intensity = 1.35f;
                keyLightGo.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

                var fillLightGo = new GameObject("FillLight");
                var fillLight = fillLightGo.AddComponent<Light>();
                fillLight.type = LightType.Directional;
                fillLight.color = new Color(0.72f, 0.85f, 1f);
                fillLight.intensity = 0.7f;
                fillLightGo.transform.rotation = Quaternion.Euler(-25f, 50f, 0f);

                var rimLightGo = new GameObject("RimLight");
                var rimLight = rimLightGo.AddComponent<Light>();
                rimLight.type = LightType.Directional;
                rimLight.color = Color.white;
                rimLight.intensity = 0.5f;
                rimLightGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                var rt = RenderTexture.GetTemporary(IconResolution, IconResolution, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;

                // 1. Bake Weapons
                foreach (var pair in weaponDefs)
                {
                    string id = pair.Key;
                    var w = pair.Value;
                    if (w.visualPrefab == null) continue;

                    var stage = new GameObject("Stage_" + id);
                    var model = Object.Instantiate(w.visualPrefab, stage.transform);
                    model.transform.localPosition = Vector3.zero;

                    SetupWeaponTransform(id, model, isDual: false);
                    FrameCamera(cam, stage, padding: 1.02f);

                    RenderAndSave(cam, rt, $"{WeaponsDir}/icon_weapon_{id}.png");
                    Object.DestroyImmediate(stage);
                }

                // 2. Bake Buffs
                foreach (var buffEntry in BuffMapping)
                {
                    string buffId = buffEntry.Key;
                    var meta = buffEntry.Value;
                    if (!weaponDefs.TryGetValue(meta.weaponId, out var weapon) || weapon.visualPrefab == null) continue;

                    PlayerWeaponVisual.BuffProfiles.TryGetValue(buffId, out var profile);

                    var stage = new GameObject("Stage_Buff_" + buffId);

                    // Instantiate weapon model(s)
                    if (buffId == "dual_wield")
                    {
                        var left = Object.Instantiate(weapon.visualPrefab, stage.transform);
                        SetupWeaponTransform(meta.weaponId, left, isDual: false);
                        left.transform.localPosition = new Vector3(-0.25f, 0f, 0f);
                        left.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);

                        var right = Object.Instantiate(weapon.visualPrefab, stage.transform);
                        SetupWeaponTransform(meta.weaponId, right, isDual: false);
                        right.transform.localPosition = new Vector3(0.25f, 0f, 0.05f);
                        right.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);

                        ApplyBuffColors(left, profile);
                        ApplyBuffColors(right, profile);
                    }
                    else
                    {
                        var model = Object.Instantiate(weapon.visualPrefab, stage.transform);
                        model.transform.localPosition = Vector3.zero;
                        SetupWeaponTransform(meta.weaponId, model, isDual: false);
                        ApplyBuffColors(model, profile);
                    }

                    FrameCamera(cam, stage, padding: 1.02f);

                    RenderAndSave(cam, rt, $"{BuffsDir}/icon_buff_{buffId}.png");

                    Object.DestroyImmediate(stage);
                }

                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
            });

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Configure Texture Importers as Sprites
            ConfigureFolderSprites(WeaponsDir);
            ConfigureFolderSprites(BuffsDir);

            // Assign Sprites to WeaponDefinitions
            foreach (var pair in weaponDefs)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{WeaponsDir}/icon_weapon_{pair.Key}.png");
                if (sprite != null)
                {
                    pair.Value.icon = sprite;
                    EditorUtility.SetDirty(pair.Value);
                }
            }

            // Assign Sprites to BuffDefinitions
            foreach (var buffEntry in BuffMapping)
            {
                string buffId = buffEntry.Key;
                var buffAsset = FindBuffAsset(buffId);
                if (buffAsset != null)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BuffsDir}/icon_buff_{buffId}.png");
                    if (sprite != null)
                    {
                        buffAsset.icon = sprite;
                        EditorUtility.SetDirty(buffAsset);
                    }
                }
            }

            AssetDatabase.SaveAssets();

            // Rebuild UI so GameUI prefab has updated card references
            UIBuilder.BuildGameUI(true);

            Debug.Log("[WeaponIconBaker] Successfully baked all weapon and buff icons, updated assets and rebuilt GameUI prefab!");
        }

        static BuffDefinition FindBuffAsset(string buffId)
        {
            var guids = AssetDatabase.FindAssets("t:BuffDefinition", new[] { "Assets/_Game/Data/Buffs" });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var b = AssetDatabase.LoadAssetAtPath<BuffDefinition>(path);
                if (b != null && b.id == buffId) return b;
            }
            return null;
        }

        static void SetupWeaponTransform(string weaponId, GameObject model, bool isDual)
        {
            switch (weaponId)
            {
                case "sword":
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
                    break;
                case "bow":
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
                case "spear":
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);
                    break;
                case "hammer":
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
                    break;
                case "staff":
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);
                    break;
                case "fists":
                    model.transform.localRotation = Quaternion.Euler(15f, -25f, -10f);
                    break;
                default:
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                    break;
            }
        }

        static void FrameCamera(Camera cam, GameObject target, float padding)
        {
            var bounds = CalculateBounds(target);
            cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);
            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y);
            cam.orthographicSize = Mathf.Max(0.5f, (maxDim * 0.5f) * padding);
        }

        static Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i].name == "Aura") continue; // don't count background aura in bounds framing
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        static void ApplyBuffColors(GameObject visualGo, BuffVisualProfile profile)
        {
            var mpb = new MaterialPropertyBlock();
            var renderers = visualGo.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r is ParticleSystemRenderer || r.name == "Aura") continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", profile.tintColor);
                mpb.SetColor("_Color", profile.tintColor);
                mpb.SetColor("_EmissionColor", profile.emissionColor * 1.5f);
                r.SetPropertyBlock(mpb);
            }
        }

        static void RenderAndSave(Camera cam, RenderTexture rt, string path)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            cam.Render();

            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            RenderTexture.active = prev;

            File.WriteAllBytes(path, bytes);
        }

        static void ConfigureFolderSprites(string folder)
        {
            var files = Directory.GetFiles(folder, "*.png");
            foreach (var file in files)
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }
        }

        static Texture2D GenerateAuraTexture(string auraType, Color primary, Color emission)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float center = s * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f - center) / center; // -1 to 1
                    float ny = (y + 0.5f - center) / center;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    float alpha = 0f;
                    Color col = primary;

                    switch (auraType)
                    {
                        case "blood": // soft inner pulse + edge droplets
                            alpha = Mathf.Clamp01(1f - dist * 1.2f) * 0.7f;
                            col = Color.Lerp(primary, Color.red, 0.4f);
                            break;

                        case "dual": // double ring glow
                            float r1 = Mathf.Abs(dist - 0.45f);
                            float r2 = Mathf.Abs(dist - 0.75f);
                            alpha = (Mathf.Clamp01(1f - r1 * 4f) * 0.6f) + (Mathf.Clamp01(1f - r2 * 5f) * 0.5f);
                            break;

                        case "heavy": // fiery expanding flame base
                            float flameNy = ny + 0.3f;
                            float flameDist = Mathf.Sqrt(nx * nx * 1.5f + flameNy * flameNy);
                            alpha = Mathf.Clamp01(1f - flameDist * 1.1f) * 0.85f;
                            col = Color.Lerp(new Color(1f, 0.4f, 0.05f), emission, dist);
                            break;

                        case "spread": // 3-fan directional burst
                            float angle = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                            float fan = Mathf.Cos(angle * 3f * Mathf.Deg2Rad);
                            alpha = Mathf.Clamp01(1f - dist * 1.1f) * (0.4f + Mathf.Max(0f, fan) * 0.5f);
                            break;

                        case "sniper": // crosshair ring + bright center glint
                            float ring = Mathf.Abs(dist - 0.65f);
                            float ch = (Mathf.Abs(nx) < 0.04f || Mathf.Abs(ny) < 0.04f) && dist < 0.85f ? 0.7f : 0f;
                            alpha = Mathf.Max(Mathf.Clamp01(1f - ring * 6f) * 0.8f, ch);
                            break;

                        case "agility": // spiral / vortex swoosh
                            float rotAngle = Mathf.Atan2(ny, nx) + dist * 3.5f;
                            float streak = Mathf.Sin(rotAngle * 2f);
                            alpha = Mathf.Clamp01(1f - dist * 1.1f) * (0.35f + Mathf.Max(0f, streak) * 0.55f);
                            break;

                        case "shield": // shield crest contour
                            float shieldShape = Mathf.Abs(nx) + (ny < 0f ? -ny * 0.5f : ny * 0.8f);
                            alpha = Mathf.Clamp01(1f - shieldShape * 1.2f) * 0.8f;
                            break;

                        case "reach": // piercing linear beacon
                            float reachBeam = Mathf.Abs(nx - ny * 0.8f);
                            alpha = Mathf.Clamp01(1f - reachBeam * 3.5f) * Mathf.Clamp01(1f - dist * 0.9f) * 0.8f;
                            break;

                        case "lightning": // electric jagged burst
                            float lAngle = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                            float jagged = Mathf.Sin(lAngle * 8f * Mathf.Deg2Rad) * 0.15f;
                            alpha = Mathf.Clamp01(1f - (dist + jagged) * 1.2f) * 0.85f;
                            break;

                        case "shockwave": // double concentric shockwave ripple
                            float wave1 = Mathf.Abs(dist - 0.35f);
                            float wave2 = Mathf.Abs(dist - 0.7f);
                            alpha = (Mathf.Clamp01(1f - wave1 * 5f) * 0.7f) + (Mathf.Clamp01(1f - wave2 * 6f) * 0.6f);
                            break;

                        case "berserk": // aggressive spiky starburst
                            float bAngle = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                            float spike = Mathf.Abs(Mathf.Sin(bAngle * 4f * Mathf.Deg2Rad)) * 0.3f;
                            alpha = Mathf.Clamp01(1f - (dist - spike) * 1.3f) * 0.85f;
                            col = Color.Lerp(Color.red, emission, dist);
                            break;

                        case "alloy": // clean diamond starburst
                            float diamond = Mathf.Abs(nx) + Mathf.Abs(ny);
                            alpha = Mathf.Clamp01(1f - diamond * 1.1f) * 0.85f;
                            col = Color.Lerp(Color.white, primary, dist);
                            break;

                        case "overcharge": // intense pulsing arcane orb
                            alpha = Mathf.Clamp01(1f - dist * 0.9f);
                            alpha = Mathf.Pow(alpha, 1.4f) * 0.9f;
                            col = Color.Lerp(primary, emission, 0.5f);
                            break;

                        case "manashield": // protective glowing sphere shell
                            float shell = Mathf.Abs(dist - 0.7f);
                            float core = Mathf.Clamp01(1f - dist * 1.8f) * 0.35f;
                            alpha = (Mathf.Clamp01(1f - shell * 4.5f) * 0.75f) + core;
                            break;

                        case "homing": // orbital tracking diamond reticle
                            float targetDiamond = Mathf.Abs(nx) + Mathf.Abs(ny);
                            float dLine = Mathf.Abs(targetDiamond - 0.75f);
                            alpha = Mathf.Clamp01(1f - dLine * 5f) * 0.85f + Mathf.Clamp01(1f - dist * 2f) * 0.4f;
                            break;

                        default:
                            alpha = Mathf.Clamp01(1f - dist) * 0.7f;
                            break;
                    }

                    col.a = Mathf.Clamp01(alpha);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
