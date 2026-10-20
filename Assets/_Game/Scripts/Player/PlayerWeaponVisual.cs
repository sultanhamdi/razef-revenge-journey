using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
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

            ResetMountTransforms();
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
