using System.Collections.Generic;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    [System.Serializable]
    public struct BuffVisualProfile
    {
        public Color tintColor;
        public Color emissionColor;
        public Color particleColor;
        public float particleRate;
        public float particleSize;

        public BuffVisualProfile(Color tint, Color emission, Color particle, float rate = 14f, float size = 0.08f)
        {
            tintColor = tint;
            emissionColor = emission;
            particleColor = particle;
            particleRate = rate;
            particleSize = size;
        }
    }

    /// <summary>
    /// Displays 3D weapon models on the player character and handles procedural attack feedback animations.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class PlayerWeaponVisual : MonoBehaviour
    {
        [Header("Mounts")]
        [SerializeField] Transform mainHandMount;
        [SerializeField] Transform offHandMount;
        [Tooltip("Swing and bob the mounts in code. Off when the mounts sit on the hand bones of an animated model, " +
                 "whose attack animation already moves the weapon.")]
        public bool proceduralMotion = true;

        [Header("Buff VFX")]
        [SerializeField] Material buffParticleMaterial;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public static readonly Dictionary<string, BuffVisualProfile> BuffProfiles = new Dictionary<string, BuffVisualProfile>
        {
            // Pedang (Sword)
            ["bloodthirsty"] = new BuffVisualProfile(new Color(1f, 0.2f, 0.2f), new Color(0.9f, 0.1f, 0.1f), new Color(1f, 0.15f, 0.2f), 16f, 0.08f),
            ["dual_wield"] = new BuffVisualProfile(new Color(0.3f, 0.9f, 1f), new Color(0.1f, 0.8f, 1f), new Color(0.4f, 0.95f, 1f), 16f, 0.07f),
            ["heavy_blade"] = new BuffVisualProfile(new Color(1f, 0.5f, 0.1f), new Color(1f, 0.4f, 0.05f), new Color(1f, 0.6f, 0.1f), 15f, 0.09f),

            // Panah (Bow)
            ["spread_shot"] = new BuffVisualProfile(new Color(0.2f, 1f, 0.4f), new Color(0.1f, 0.9f, 0.3f), new Color(0.3f, 1f, 0.5f), 14f, 0.07f),
            ["sniper_string"] = new BuffVisualProfile(new Color(1f, 0.95f, 0.2f), new Color(1f, 0.9f, 0.1f), new Color(1f, 0.95f, 0.3f), 12f, 0.06f),
            ["agility_draw"] = new BuffVisualProfile(new Color(0.2f, 0.95f, 0.8f), new Color(0.1f, 0.9f, 0.7f), new Color(0.3f, 1f, 0.85f), 16f, 0.07f),

            // Tombak (Spear)
            ["phalanx_stance"] = new BuffVisualProfile(new Color(0.25f, 0.55f, 1f), new Color(0.15f, 0.45f, 1f), new Color(0.35f, 0.65f, 1f), 14f, 0.08f),
            ["long_reach"] = new BuffVisualProfile(new Color(0.75f, 0.25f, 1f), new Color(0.7f, 0.15f, 1f), new Color(0.85f, 0.35f, 1f), 15f, 0.08f),
            ["lightning_thrust"] = new BuffVisualProfile(new Color(1f, 1f, 0.25f), new Color(1f, 0.95f, 0.15f), new Color(1f, 1f, 0.4f), 20f, 0.07f),

            // Palu (Hammer)
            ["earthquake"] = new BuffVisualProfile(new Color(1f, 0.6f, 0.2f), new Color(0.9f, 0.5f, 0.1f), new Color(1f, 0.65f, 0.25f), 14f, 0.09f),
            ["berserker_smash"] = new BuffVisualProfile(new Color(1f, 0.1f, 0.1f), new Color(0.85f, 0.05f, 0.05f), new Color(1f, 0.2f, 0.1f), 18f, 0.09f),
            ["lightweight_alloy"] = new BuffVisualProfile(new Color(0.9f, 0.95f, 1f), new Color(0.75f, 0.9f, 1f), new Color(0.9f, 0.98f, 1f), 14f, 0.07f),

            // Tongkat (Scepter / Staff)
            ["overcharge"] = new BuffVisualProfile(new Color(0.9f, 0.2f, 1f), new Color(0.85f, 0.15f, 1f), new Color(0.95f, 0.3f, 1f), 18f, 0.09f),
            ["mana_shield"] = new BuffVisualProfile(new Color(0.2f, 0.75f, 1f), new Color(0.1f, 0.65f, 1f), new Color(0.3f, 0.85f, 1f), 15f, 0.08f),
            ["homing_missile"] = new BuffVisualProfile(new Color(1f, 0.2f, 0.55f), new Color(0.95f, 0.15f, 0.45f), new Color(1f, 0.3f, 0.65f), 16f, 0.08f)
        };

        PlayerCombat combat;
        GameObject currentMainVisual;
        GameObject currentOffVisual;

        Vector3 baseMainPos;
        Quaternion baseMainRot;
        Vector3 baseOffPos;
        Quaternion baseOffRot;

        bool isAnimating;
        float animTimer;
        float animDuration;
        AttackType currentAttackType;

        public Transform MainHandMount => mainHandMount;
        public Transform OffHandMount => offHandMount;
        public GameObject CurrentMainVisual => currentMainVisual;
        public GameObject CurrentOffVisual => currentOffVisual;

        void Awake()
        {
            Init();
        }

        void Start()
        {
            if (currentMainVisual == null && combat != null && combat.Build != null && combat.Build.Weapon != null)
            {
                OnWeaponEquipped(combat.Build.Weapon);
            }
            else
            {
                ApplyBuffVisuals();
            }
        }

        public void Init()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            EnsureMounts();

            baseMainPos = mainHandMount.localPosition;
            baseMainRot = mainHandMount.localRotation;
            baseOffPos = offHandMount.localPosition;
            baseOffRot = offHandMount.localRotation;

            if (combat != null)
            {
                combat.WeaponEquipped -= OnWeaponEquipped;
                combat.WeaponEquipped += OnWeaponEquipped;
                combat.AttackExecuted -= OnAttackExecuted;
                combat.AttackExecuted += OnAttackExecuted;
                combat.CastStarted -= OnCastStarted;
                combat.CastStarted += OnCastStarted;

                if (combat.Build != null && combat.Build.Weapon != null)
                {
                    OnWeaponEquipped(combat.Build.Weapon);
                }
            }
        }

        void OnDestroy()
        {
            if (combat != null)
            {
                combat.WeaponEquipped -= OnWeaponEquipped;
                combat.AttackExecuted -= OnAttackExecuted;
                combat.CastStarted -= OnCastStarted;
            }
        }

        void EnsureMounts()
        {
            if (mainHandMount == null)
            {
                var existing = transform.Find("WeaponMount_R");
                if (existing != null)
                {
                    mainHandMount = existing;
                }
                else
                {
                    var go = new GameObject("WeaponMount_R");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(0.42f, 0.95f, 0.35f);
                    go.transform.localRotation = Quaternion.identity;
                    mainHandMount = go.transform;
                }
            }

            if (offHandMount == null)
            {
                var existing = transform.Find("WeaponMount_L");
                if (existing != null)
                {
                    offHandMount = existing;
                }
                else
                {
                    var go = new GameObject("WeaponMount_L");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(-0.42f, 0.95f, 0.35f);
                    go.transform.localRotation = Quaternion.identity;
                    offHandMount = go.transform;
                }
            }
        }

        public void OnWeaponEquipped(WeaponDefinition weapon)
        {
            EnsureMounts();

            if (currentMainVisual != null)
            {
                SafeDestroy(currentMainVisual);
                currentMainVisual = null;
            }
            if (currentOffVisual != null)
            {
                SafeDestroy(currentOffVisual);
                currentOffVisual = null;
            }

            if (weapon == null) return;

            if (weapon.visualPrefab != null)
            {
                currentMainVisual = Instantiate(weapon.visualPrefab, mainHandMount);
                currentMainVisual.transform.localPosition = weapon.holdOffset;
                currentMainVisual.transform.localEulerAngles = weapon.holdRotation;
                currentMainVisual.transform.localScale = weapon.holdScale != Vector3.zero ? weapon.holdScale : Vector3.one;

                // Strip any colliders so they don't interfere with physics or CharacterController
                foreach (var col in currentMainVisual.GetComponentsInChildren<Collider>())
                {
                    col.enabled = false;
                    SafeDestroy(col);
                }
            }

            if (weapon.offHandVisualPrefab != null)
            {
                currentOffVisual = Instantiate(weapon.offHandVisualPrefab, offHandMount);
                currentOffVisual.transform.localPosition = weapon.offHandOffset;
                currentOffVisual.transform.localEulerAngles = weapon.offHandRotation;
                currentOffVisual.transform.localScale = weapon.offHandScale != Vector3.zero ? weapon.offHandScale : Vector3.one;

                foreach (var col in currentOffVisual.GetComponentsInChildren<Collider>())
                {
                    col.enabled = false;
                    SafeDestroy(col);
                }
            }
            else if (weapon.id == "sword" && HasActiveBuff("dual_wield") && weapon.visualPrefab != null)
            {
                // Dual Wield buff: equip second sword in off-hand
                currentOffVisual = Instantiate(weapon.visualPrefab, offHandMount);
                Vector3 offPos = weapon.holdOffset;
                offPos.x = -offPos.x;
                currentOffVisual.transform.localPosition = offPos;
                currentOffVisual.transform.localEulerAngles = weapon.holdRotation;
                Vector3 offScale = weapon.holdScale != Vector3.zero ? weapon.holdScale : Vector3.one;
                offScale.x = -offScale.x;
                currentOffVisual.transform.localScale = offScale;

                foreach (var col in currentOffVisual.GetComponentsInChildren<Collider>())
                {
                    col.enabled = false;
                    SafeDestroy(col);
                }
            }

            ResetMountTransforms();
            ApplyBuffVisuals();
        }

        public bool HasActiveBuff(string buffId)
        {
            if (combat?.Build?.Buffs == null) return false;
            var buffs = combat.Build.Buffs;
            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i] != null && buffs[i].id == buffId) return true;
            }
            return false;
        }

        public void ApplyBuffVisuals()
        {
            var buffs = combat?.Build?.Buffs;
            bool hasBuffs = buffs != null && buffs.Count > 0;

            if (!hasBuffs)
            {
                ClearBuffVisual(currentMainVisual);
                ClearBuffVisual(currentOffVisual);
                return;
            }

            // Get profile of latest active buff
            var primaryBuff = buffs[buffs.Count - 1];
            if (primaryBuff == null) return;

            if (!BuffProfiles.TryGetValue(primaryBuff.id, out var profile))
            {
                profile = new BuffVisualProfile(new Color(1f, 0.9f, 0.5f), new Color(0.8f, 0.7f, 0.3f), Color.yellow);
            }

            ApplyBuffVisuals(profile);
        }

        public void ApplyBuffVisuals(BuffVisualProfile profile)
        {
            ApplyBuffToVisual(currentMainVisual, profile);
            ApplyBuffToVisual(currentOffVisual, profile);
        }

        void ApplyBuffToVisual(GameObject visualGo, BuffVisualProfile profile)
        {
            if (visualGo == null) return;

            // 1. Material tint & subtle emission glow via MaterialPropertyBlock
            var mpb = new MaterialPropertyBlock();
            var renderers = visualGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, profile.tintColor);
                mpb.SetColor(ColorId, profile.tintColor);
                mpb.SetColor(EmissionColorId, profile.emissionColor * 0.6f);
                r.SetPropertyBlock(mpb);
            }

            // 2. Animated floating sparkles / particles
            var existingParticles = visualGo.transform.Find("BuffParticleEffect");
            if (existingParticles != null)
            {
                SafeDestroy(existingParticles.gameObject);
            }

            var pGo = new GameObject("BuffParticleEffect");
            pGo.transform.SetParent(visualGo.transform, false);
            pGo.transform.localPosition = Vector3.zero;
            pGo.transform.localRotation = Quaternion.identity;

            var ps = pGo.AddComponent<ParticleSystem>();
            var psr = pGo.GetComponent<ParticleSystemRenderer>();

            Material pMat = buffParticleMaterial;
            if (pMat == null)
            {
#if UNITY_EDITOR
                pMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/VFX/M_VFX_Additive.mat");
#endif
                if (pMat == null)
                {
                    var s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
                    if (s != null) pMat = new Material(s);
                }
            }
            if (pMat != null) psr.material = pMat;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 0.55f;
            main.startSpeed = 0.2f;
            main.startSize = profile.particleSize;
            main.startColor = profile.particleColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = profile.particleRate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.12f, 0.5f, 0.12f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(profile.particleColor, 0f), new GradientColorKey(profile.particleColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 0f));

            ps.Play();
        }

        void ClearBuffVisual(GameObject visualGo)
        {
            if (visualGo == null) return;

            var renderers = visualGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer) continue;
                renderers[i].SetPropertyBlock(null);
            }

            var existingParticles = visualGo.transform.Find("BuffParticleEffect");
            if (existingParticles != null)
            {
                SafeDestroy(existingParticles.gameObject);
            }
        }

        static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(obj);
            else
                Destroy(obj);
#else
            Destroy(obj);
#endif
        }

        public void OnAttackExecuted(AttackType attackType, float attackCooldown)
        {
            if (proceduralMotion)
            {
                currentAttackType = attackType;
                animDuration = Mathf.Clamp(attackCooldown * 0.5f, 0.1f, 0.3f);
                animTimer = 0f;
                isAnimating = true;
            }

            SpawnAttackVfx(attackType);
        }

        public void OnCastStarted(float duration)
        {
            var weapon = combat?.Build?.Weapon;
            if (weapon == null || currentMainVisual == null) return;

            // Optional cast glint/spark at scepter tip
            if (weapon.attackType == AttackType.MagicProjectile)
            {
                Vector3 tipPos = currentMainVisual.transform.position + currentMainVisual.transform.up * 0.7f;
                // If weapon has a charge/cast effect
            }
        }

        void SpawnAttackVfx(AttackType attackType)
        {
            var weapon = combat?.Build?.Weapon;
            if (weapon == null || weapon.attackVfxPrefab == null) return;

            Vector3 aimDir = transform.forward;
            if (combat != null && combat.Controller != null)
            {
                aimDir = combat.Controller.AimPoint - transform.position;
                aimDir.y = 0f;
                if (aimDir.sqrMagnitude < 1e-4f) aimDir = transform.forward;
                else aimDir.Normalize();
            }

            Vector3 spawnPos = transform.position + Vector3.up * 1.0f + aimDir * 0.8f;
            Quaternion spawnRot = Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation;

            if (attackType == AttackType.MeleeArc)
            {
                float forwardOffset = weapon.isUnarmed ? 0.5f : 1.0f;
                spawnPos = transform.position + Vector3.up * 1.0f + aimDir * forwardOffset;
                spawnRot = Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation;
            }
            else if (attackType == AttackType.Radial)
            {
                spawnPos = transform.position + aimDir * 0.8f;
                spawnPos.y = transform.position.y + 0.05f;
                spawnRot = weapon.attackVfxPrefab.transform.rotation;
            }
            else if (attackType == AttackType.Projectile)
            {
                spawnPos = mainHandMount != null ? mainHandMount.position + aimDir * 0.3f : spawnPos;
                spawnRot = Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation;
            }
            else if (attackType == AttackType.Pierce)
            {
                spawnPos = transform.position + Vector3.up * 1.0f + aimDir * 1.8f;
                spawnRot = Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation;
            }

            var vfx = Instantiate(weapon.attackVfxPrefab, spawnPos, spawnRot);
            if (vfx != null)
            {
                var pss = vfx.GetComponentsInChildren<ParticleSystem>();
                for (int i = 0; i < pss.Length; i++)
                {
                    if (!pss[i].isPlaying) pss[i].Play(true);
                }
                Destroy(vfx, 3f);
            }
        }

        void Update()
        {
            if (!proceduralMotion) return;
            if (isAnimating)
            {
                animTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(animTimer / animDuration);
                ApplyAttackAnimation(progress);

                if (animTimer >= animDuration)
                {
                    isAnimating = false;
                    ResetMountTransforms();
                }
            }
            else
            {
                // Gentle breathing bob when idle
                float bob = Mathf.Sin(Time.time * 2.5f) * 0.015f;
                mainHandMount.localPosition = baseMainPos + new Vector3(0f, bob, 0f);
                offHandMount.localPosition = baseOffPos + new Vector3(0f, bob, 0f);
            }
        }

        void ApplyAttackAnimation(float progress)
        {
            float peak = Mathf.Sin(progress * Mathf.PI);

            switch (currentAttackType)
            {
                case AttackType.MeleeArc:
                    // Slash from right to left with a slight forward reach
                    float yaw = Mathf.Lerp(30f, -40f, progress);
                    mainHandMount.localRotation = baseMainRot * Quaternion.Euler(10f * peak, yaw, -15f * peak);
                    mainHandMount.localPosition = baseMainPos + new Vector3(-0.1f * peak, 0.05f * peak, 0.25f * peak);
                    if (currentOffVisual != null)
                    {
                        // Offhand punch / recoil
                        offHandMount.localPosition = baseOffPos + new Vector3(0.05f * peak, 0f, 0.2f * (1f - progress));
                    }
                    break;

                case AttackType.Pierce:
                    // Rapid thrust straight forward
                    mainHandMount.localPosition = baseMainPos + new Vector3(0f, 0f, 0.45f * peak);
                    mainHandMount.localRotation = baseMainRot * Quaternion.Euler(5f * peak, 0f, 0f);
                    break;

                case AttackType.Radial:
                    // Heavy overhead slam down
                    mainHandMount.localPosition = baseMainPos + new Vector3(0f, -0.2f * peak, 0.2f * peak);
                    mainHandMount.localRotation = baseMainRot * Quaternion.Euler(40f * peak, 0f, 0f);
                    break;

                case AttackType.Projectile:
                    // Recoil pull back then release
                    mainHandMount.localPosition = baseMainPos - new Vector3(0f, 0f, 0.15f * peak);
                    mainHandMount.localRotation = baseMainRot * Quaternion.Euler(-10f * peak, 0f, 0f);
                    break;

                case AttackType.MagicProjectile:
                    // Cast push forward and pulse
                    mainHandMount.localPosition = baseMainPos + new Vector3(0f, 0.1f * peak, 0.25f * peak);
                    mainHandMount.localRotation = baseMainRot * Quaternion.Euler(-15f * peak, 0f, 0f);
                    break;
            }
        }

        void ResetMountTransforms()
        {
            if (mainHandMount != null)
            {
                mainHandMount.localPosition = baseMainPos;
                mainHandMount.localRotation = baseMainRot;
            }
            if (offHandMount != null)
            {
                offHandMount.localPosition = baseOffPos;
                offHandMount.localRotation = baseOffRot;
            }
        }
    }
}
