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
        [Tooltip("Solid, alpha-blended URP material for the melee swing trails and the hammer's ground ring (set by the builder).")]
        [SerializeField] Material trailMaterial;

        /// <summary>Scale of the hammer's ground hit (spec 2026-12-08 §3.4): fixed, the ring shows the area.</summary>
        public const float HammerBurstScale = 0.8f;

        WeaponTrail mainTrail, offTrail;

        public Material TrailMaterial => trailMaterial;
        /// <summary>The held model's resting place in its mount (the weapon's hold offset and rotation).</summary>
        public Vector3 HoldPosition => baseWeaponPos;
        public Quaternion HoldRotation => baseWeaponRot;

        Razef.Characters.ArmPose armPose;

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
        // The mounts sit under tiny hand bones, so their rest scale is ~90, not 1 (the swap pop scales from it).
        Vector3 baseMainScale = Vector3.one, baseOffScale = Vector3.one;

        Vector3 baseWeaponPos;
        Quaternion baseWeaponRot;
        GameObject activeCastVfx;

        bool isAnimating;
        float animTimer;
        float animDuration;
        AttackType currentAttackType;

        bool isWeaponAnimating;
        float weaponAnimTimer;
        float weaponAnimDuration;
        bool isStaffCasting;
        float staffCastTimer;
        float staffCastDuration;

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
            if (swapTime < 0f)
            {
                baseMainScale = mainHandMount.localScale;
                baseOffScale = offHandMount.localScale;
            }

            if (combat != null)
            {
                combat.WeaponEquipped -= OnWeaponEquipped;
                combat.WeaponEquipped += OnWeaponEquipped;
                combat.AttackExecuted -= OnAttackExecuted;
                combat.AttackExecuted += OnAttackExecuted;
                combat.CastStarted -= OnCastStarted;
                combat.CastStarted += OnCastStarted;
                combat.AttackStarted -= OnAttackStarted;
                combat.AttackStarted += OnAttackStarted;
                combat.AttackCancelled -= OnAttackCancelled;
                combat.AttackCancelled += OnAttackCancelled;
                combat.Swapped -= OnSwapped;
                combat.Swapped += OnSwapped;

                if (combat.Build != null && combat.Build.Weapon != null)
                {
                    OnWeaponEquipped(combat.Build.Weapon);
                }
            }
        }

        void OnDestroy()
        {
            ClearCastVfx();
            if (combat != null)
            {
                combat.WeaponEquipped -= OnWeaponEquipped;
                combat.AttackExecuted -= OnAttackExecuted;
                combat.CastStarted -= OnCastStarted;
                combat.AttackStarted -= OnAttackStarted;
                combat.AttackCancelled -= OnAttackCancelled;
                combat.Swapped -= OnSwapped;
            }
        }

        float swapTime = -1f;

        /// <summary>The reserve weapon comes into the hand: it grows in with a small overshoot (spec 2026-12-11 §4).</summary>
        void OnSwapped()
        {
            swapTime = 0f;
            ScaleMounts(0f);
        }

        void ScaleMounts(float t)
        {
            if (mainHandMount != null) mainHandMount.localScale = SwapPop.MountScale(baseMainScale, t);
            if (offHandMount != null) offHandMount.localScale = SwapPop.MountScale(baseOffScale, t);
        }

        void TickSwap()
        {
            if (swapTime < 0f) return;
            swapTime += Time.deltaTime;
            ScaleMounts(swapTime);
            if (swapTime >= SwapPop.Duration) swapTime = -1f;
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
            ClearCastVfx();
            isWeaponAnimating = false;
            isStaffCasting = false;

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
                // Every weapon rests in the right hand; ArmPose moves the bow to the left hand while it is raised.
                currentMainVisual = Instantiate(weapon.visualPrefab, mainHandMount);
                currentMainVisual.transform.localPosition = weapon.holdOffset;
                currentMainVisual.transform.localEulerAngles = weapon.holdRotation;
                currentMainVisual.transform.localScale = weapon.holdScale != Vector3.zero ? weapon.holdScale : Vector3.one;

                baseWeaponPos = weapon.holdOffset;
                baseWeaponRot = Quaternion.Euler(weapon.holdRotation);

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
            AttachTrails(weapon);
            ApplyBuffVisuals();
        }

        /// <summary>Melee weapons get a swing trail at the tip of each held model (spec 2026-12-08 §3.2).</summary>
        void AttachTrails(WeaponDefinition weapon)
        {
            mainTrail = offTrail = null;
            bool melee = weapon.attackType == AttackType.MeleeArc || weapon.attackType == AttackType.Pierce || weapon.attackType == AttackType.Radial;
            if (!melee) return;
            var material = trailMaterial != null ? trailMaterial : GetParticleMaterial();
            mainTrail = WeaponTrail.Attach(currentMainVisual, mainHandMount, material);
            offTrail = WeaponTrail.Attach(currentOffVisual, offHandMount, material);
        }

        /// <summary>The swing starts: light the trails up to the impact (the staff and bow have none).</summary>
        public void OnAttackStarted(AttackType attackType, float attackCooldown)
        {
            if (mainTrail == null && offTrail == null) return;
            var build = combat != null ? combat.Build : null;
            float windup = build != null ? combat.CurrentAttack.Windup : 0f;
            var color = TrailColor();
            if (mainTrail != null) mainTrail.Swing(windup, color);
            if (offTrail != null) offTrail.Swing(windup, color);
        }

        /// <summary>The pending hit was dropped (dodge, death, new weapon): no trail, and the staff stops charging.</summary>
        void OnAttackCancelled()
        {
            StopTrails();
            if (isStaffCasting)
            {
                isStaffCasting = false;
                if (currentMainVisual != null) currentMainVisual.transform.SetLocalPositionAndRotation(baseWeaponPos, baseWeaponRot);
            }
            ClearCastVfx();
        }

        void StopTrails()
        {
            if (mainTrail != null) mainTrail.Stop();
            if (offTrail != null) offTrail.Stop();
        }

        /// <summary>The latest buff's tint, else <see cref="TrailTint"/> of the weapon colour.</summary>
        Color TrailColor()
        {
            var buffs = combat?.Build?.Buffs;
            if (buffs != null && buffs.Count > 0 && buffs[buffs.Count - 1] != null && BuffProfiles.TryGetValue(buffs[buffs.Count - 1].id, out var profile))
                return profile.tintColor;
            var weapon = combat?.Build?.Weapon;
            return TrailTint(weapon != null ? weapon.color : Color.white);
        }

        /// <summary>The weapon's hue at full brightness and at least 0.45 saturation: a grey steel blade would otherwise
        /// draw a white streak, lost against a light floor or a pale enemy.</summary>
        public static Color TrailTint(Color weapon)
        {
            Color.RGBToHSV(weapon, out float h, out float s, out _);
            return Color.HSVToRGB(h, Mathf.Max(s, 0.45f), 1f);
        }

        /// <summary>Length scale of the spear's thrust beam (built for 4.5 m) so that, starting at the spear tip
        /// <paramref name="tipForward"/> m ahead, it still ends at the Range.</summary>
        public static float SpearReachScale(float range, float tipForward) => Mathf.Max(0.2f, (range - tipForward) / 4.5f);

        /// <summary>Where the nocked arrow leaves the bow (ArmPose), when the bow is held.</summary>
        Vector3? ArrowSpawn()
        {
            if (armPose == null) armPose = GetComponentInChildren<Razef.Characters.ArmPose>();
            return armPose != null ? armPose.ArrowSpawn : null;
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

            var ps = NewParticleSystem(pGo);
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

        static void SafeDestroy(Object obj, float delay = 0f)
        {
            if (obj == null) return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (delay <= 0f)
                    DestroyImmediate(obj);
            }
            else if (delay > 0f)
                Destroy(obj, delay);
            else
                Destroy(obj);
#else
            if (delay > 0f)
                Destroy(obj, delay);
            else
                Destroy(obj);
#endif
        }

        public Vector3 GetAttackOrigin(Vector3 aimDirection, AttackType attackType)
        {
            if (attackType == AttackType.MagicProjectile)
            {
                return GetStaffTipPosition(aimDirection);
            }
            if (attackType == AttackType.Projectile)
            {
                var fromBow = ArrowSpawn();
                if (fromBow.HasValue) return fromBow.Value;
                return mainHandMount != null ? mainHandMount.position + aimDirection * 0.3f : transform.position + Vector3.up * 1.2f + aimDirection * 0.7f;
            }
            return transform.position + Vector3.up * 1.2f + aimDirection * 0.7f;
        }

        /// <summary>
        /// Calculates the position of the staff's tip (ujung tongkat) based on the player's body and staff shape.
        /// Clamps the tip to combat height (chest level) so projectiles reliably hit standard enemy colliders while
        /// originating from the head of the staff.
        /// </summary>
        public Vector3 GetStaffTipPosition(Vector3 aimDirection)
        {
            Vector3 playerPos = transform.position;
            float combatY = playerPos.y + 1.35f;

            // 1. Calculate from staff model shape if instantiated
            if (currentMainVisual != null)
            {
                var mf = currentMainVisual.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var bounds = mf.sharedMesh.bounds;
                    // In mesh local space, the head of the scepter/staff is along local Y (max.y)
                    Vector3 localTip = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                    Vector3 worldTip = mf.transform.TransformPoint(localTip);

                    // Clamp Y to combat height (1.2f - 1.6f) so horizontal projectiles intersect enemy capsules
                    float y = Mathf.Clamp(worldTip.y, combatY - 0.15f, combatY + 0.25f);
                    return new Vector3(worldTip.x, y, worldTip.z);
                }

                Vector3 tip = currentMainVisual.transform.position + currentMainVisual.transform.forward * 1.2f + currentMainVisual.transform.up * 0.5f;
                tip.y = Mathf.Clamp(tip.y, combatY - 0.15f, combatY + 0.25f);
                return tip;
            }

            // 2. Analytical calculation from player body dimensions and staff shape
            // Player body: chest height 1.2m, right hand offset ~0.42m right, 0.35m forward
            Vector3 handPos = playerPos + transform.right * 0.42f + transform.forward * 0.35f + Vector3.up * 1.15f;
            Vector3 forward = aimDirection.sqrMagnitude > 1e-4f ? aimDirection.normalized : transform.forward;
            // Staff shape: ~1.85m length extending outward from hand towards aim direction
            Vector3 calculatedTip = handPos + (forward * 0.85f + transform.right * 0.15f).normalized * 1.85f;
            calculatedTip.y = combatY;
            return calculatedTip;
        }

        public void OnAttackExecuted(AttackType attackType, float attackCooldown)
        {
            isStaffCasting = false;
            ClearCastVfx();

            if (attackType == AttackType.MagicProjectile && currentMainVisual != null)
            {
                isWeaponAnimating = true;
                weaponAnimTimer = 0f;
                weaponAnimDuration = Mathf.Clamp(attackCooldown * 0.4f, 0.15f, 0.3f);
            }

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

            if (weapon.attackType == AttackType.MagicProjectile)
            {
                isStaffCasting = true;
                staffCastTimer = 0f;
                staffCastDuration = Mathf.Max(duration, 0.1f);

                SpawnCastChargeVfx(duration);
            }
        }

        void SpawnCastChargeVfx(float duration)
        {
            ClearCastVfx();
            if (currentMainVisual == null) return;

            activeCastVfx = new GameObject("CastChargeVfx");
            activeCastVfx.transform.SetParent(currentMainVisual.transform, false);

            var mf = currentMainVisual.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                var b = mf.sharedMesh.bounds;
                activeCastVfx.transform.localPosition = new Vector3(b.center.x, b.max.y, b.center.z);
            }
            else
            {
                activeCastVfx.transform.localPosition = Vector3.up * 1.2f;
            }

            var ps = NewParticleSystem(activeCastVfx);
            var psr = activeCastVfx.GetComponent<ParticleSystemRenderer>();
            Material pMat = GetParticleMaterial();
            if (pMat != null) psr.material = pMat;

            Color vfxColor = GetStaffMagicColor();

            var main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.startLifetime = 0.25f;
            main.startSpeed = -0.4f;
            main.startSize = 0.18f;
            main.startColor = vfxColor;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 30;

            var em = ps.emission;
            em.rateOverTime = 40f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            ps.Play();
            SafeDestroy(activeCastVfx, duration + 0.1f);
        }

        void ClearCastVfx()
        {
            if (activeCastVfx != null)
            {
                SafeDestroy(activeCastVfx);
                activeCastVfx = null;
            }
        }

        /// <summary>Adds a particle system that is stopped and empty. A new one plays at once (playOnAwake), and
        /// setting <c>main.duration</c> on a playing system logs a warning and is ignored.</summary>
        static ParticleSystem NewParticleSystem(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        void SpawnMagicMuzzleVfx(Vector3 position, Vector3 direction)
        {
            var vfxGo = new GameObject("StaffMuzzleBurst");
            vfxGo.transform.position = position;
            vfxGo.transform.rotation = Quaternion.LookRotation(direction);

            var ps = NewParticleSystem(vfxGo);
            var psr = vfxGo.GetComponent<ParticleSystemRenderer>();
            Material pMat = GetParticleMaterial();
            if (pMat != null) psr.material = pMat;

            Color vfxColor = GetStaffMagicColor();

            var main = ps.main;
            main.duration = 0.35f;
            main.loop = false;
            main.startLifetime = 0.25f;
            main.startSpeed = 2.0f;
            main.startSize = 0.22f;
            main.startColor = vfxColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 25;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 15) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.08f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(vfxColor, 0f), new GradientColorKey(Color.white, 0.4f), new GradientColorKey(vfxColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            ps.Play();
            SafeDestroy(vfxGo, 0.8f);
        }

        Color GetStaffMagicColor()
        {
            var buffs = combat?.Build?.Buffs;
            if (buffs != null && buffs.Count > 0)
            {
                var last = buffs[buffs.Count - 1];
                if (last != null && BuffProfiles.TryGetValue(last.id, out var profile))
                {
                    return profile.particleColor;
                }
            }
            return new Color(0.85f, 0.45f, 1.0f);
        }

        Material GetParticleMaterial()
        {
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
            return pMat;
        }

        void SpawnAttackVfx(AttackType attackType)
        {
            var weapon = combat?.Build?.Weapon;
            if (weapon == null) return;

            Vector3 aimDir = transform.forward;
            if (combat != null)
            {
                aimDir = combat.LastAttackDirection;
                aimDir.y = 0f;
                if (aimDir.sqrMagnitude < 1e-4f && combat.Controller != null)
                    aimDir = combat.Controller.AimDirection;
                if (aimDir.sqrMagnitude < 1e-4f) aimDir = transform.forward;
                else aimDir.Normalize();
            }

            if (attackType == AttackType.MagicProjectile)
            {
                Vector3 tipPos = GetStaffTipPosition(aimDir);
                SpawnMagicMuzzleVfx(tipPos, aimDir);

                if (weapon.attackVfxPrefab != null)
                {
                    var customVfx = Instantiate(weapon.attackVfxPrefab, tipPos, Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation);
                    SafeDestroy(customVfx, 3f);
                }
                return;
            }

            if (weapon.attackVfxPrefab == null) return;

            Vector3 spawnPos = transform.position + Vector3.up * 1.0f + aimDir * 0.8f;
            Quaternion spawnRot = Quaternion.LookRotation(aimDir) * weapon.attackVfxPrefab.transform.rotation;

            float spearTipForward = 0f;
            if (attackType == AttackType.MeleeArc)
            {
                float forwardOffset = weapon.isUnarmed ? 0.5f : 1.0f;
                spawnPos = transform.position + Vector3.up * 1.0f + aimDir * forwardOffset;
            }
            else if (attackType == AttackType.Radial)
            {
                // The hammer head's spot on the floor, not the player's feet (spec 2026-12-08 §3.4).
                Vector3 head = mainTrail != null ? mainTrail.transform.position : transform.position + aimDir * 1.0f;
                spawnPos = new Vector3(head.x, transform.position.y + 0.05f, head.z);
                spawnRot = weapon.attackVfxPrefab.transform.rotation;
            }
            else if (attackType == AttackType.Projectile)
            {
                spawnPos = ArrowSpawn() ?? (mainHandMount != null ? mainHandMount.position + aimDir * 0.3f : spawnPos);
            }
            else if (attackType == AttackType.Pierce)
            {
                // From the spear tip, ahead of the body that would hide it from behind (spec 2026-12-08 §3.5).
                if (mainTrail != null)
                {
                    spawnPos = mainTrail.transform.position;
                    spearTipForward = Mathf.Max(0f, Vector3.Dot(spawnPos - transform.position, aimDir));
                }
                else spawnPos = transform.position + Vector3.up * 1.0f + aimDir * 0.4f;
            }

            var vfx = Instantiate(weapon.attackVfxPrefab, spawnPos, spawnRot);
            if (vfx != null)
            {
                if (attackType == AttackType.Radial)
                {
                    vfx.transform.localScale = Vector3.one * HammerBurstScale;
                    float aoeRadius = (combat?.CurrentStats ?? combat?.Build?.Stats)?.AoERadius ?? weapon.aoeRadius;
                    if (aoeRadius > 0f)
                        GroundRing.Show(new Vector3(transform.position.x, transform.position.y + 0.05f, transform.position.z), aoeRadius,
                            TrailColor(), trailMaterial != null ? trailMaterial : GetParticleMaterial());
                }
                else if (attackType == AttackType.Pierce)
                {
                    float range = combat?.Build?.Stats?.Range ?? weapon.range;
                    if (range > 0f)
                    {
                        // Base spear range is 4.5m with base scale (0.5, 0.8, 1.95).
                        // Scale length (Z) proportionally to Range / 4.5f (e.g. 1.75x with Long Reach buff).
                        float reachScale = SpearReachScale(range, spearTipForward);
                        Vector3 currentScale = vfx.transform.localScale;
                        vfx.transform.localScale = new Vector3(currentScale.x, currentScale.y, currentScale.z * reachScale);
                    }
                }
                ApplySlashBuffTint(vfx);
                SafeDestroy(vfx, 3f);
            }
        }

        void ApplySlashBuffTint(GameObject vfx)
        {
            if (vfx == null) return;
            var buffs = combat?.Build?.Buffs;
            Color tint = Color.white;
            if (buffs != null && buffs.Count > 0 && BuffProfiles.TryGetValue(buffs[buffs.Count - 1].id, out var profile))
            {
                tint = profile.tintColor;
            }

            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>())
            {
                if (tint != Color.white)
                {
                    var main = ps.main;
                    main.startColor = tint;
                }
                if (!ps.isPlaying) ps.Play(true);
            }
        }

        void Update()
        {
            TickSwap();
            // Procedural animation for the staff weapon model
            if (currentMainVisual != null)
            {
                if (isStaffCasting)
                {
                    staffCastTimer += Time.deltaTime;
                    float t = Mathf.Clamp01(staffCastTimer / staffCastDuration);
                    float castAngle = Mathf.Sin(t * Mathf.PI * 0.5f) * -12f;
                    currentMainVisual.transform.localRotation = baseWeaponRot * Quaternion.Euler(castAngle, 0f, 0f);
                    currentMainVisual.transform.localPosition = baseWeaponPos + new Vector3(0f, 0.05f * t, 0f);
                }
                else if (isWeaponAnimating)
                {
                    weaponAnimTimer += Time.deltaTime;
                    float t = Mathf.Clamp01(weaponAnimTimer / weaponAnimDuration);
                    float thrust = Mathf.Sin(t * Mathf.PI);
                    currentMainVisual.transform.localRotation = baseWeaponRot * Quaternion.Euler(30f * thrust, 0f, 0f);
                    currentMainVisual.transform.localPosition = baseWeaponPos + new Vector3(0f, 0.08f * thrust, 0.22f * thrust);

                    if (weaponAnimTimer >= weaponAnimDuration)
                    {
                        isWeaponAnimating = false;
                        currentMainVisual.transform.localPosition = baseWeaponPos;
                        currentMainVisual.transform.localRotation = baseWeaponRot;
                    }
                }
            }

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
                        if (HasActiveBuff("dual_wield"))
                        {
                            // Dual wield: second sword swings in a mirrored cross-cut!
                            float offYaw = Mathf.Lerp(-35f, 45f, progress);
                            offHandMount.localRotation = baseOffRot * Quaternion.Euler(10f * peak, offYaw, 15f * peak);
                            offHandMount.localPosition = baseOffPos + new Vector3(0.1f * peak, 0.05f * peak, 0.25f * peak);
                        }
                        else
                        {
                            // Offhand punch / recoil
                            offHandMount.localPosition = baseOffPos + new Vector3(0.05f * peak, 0f, 0.2f * (1f - progress));
                        }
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
