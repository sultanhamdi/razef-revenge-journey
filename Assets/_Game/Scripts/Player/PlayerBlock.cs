using System;
using Razef.Combat;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>Melee block (spec 2026-12-11 §2): holding <c>Player/AimZoom</c> (right click / LT) with a melee weapon
    /// raises the guard. A blockable hit from the front keeps <see cref="BlockMath.DamageKept"/> of its damage and costs
    /// stamina; a hit the stamina can't pay for lands in full and breaks the guard. Added by <see cref="PlayerCombat"/>.</summary>
    public class PlayerBlock : MonoBehaviour
    {
        public static bool CanBlock(bool held, AttackType type, bool dead, bool dodging, bool attackPending, bool broken) =>
            held && !dead && !dodging && !attackPending && !broken &&
            (type == AttackType.MeleeArc || type == AttackType.Pierce || type == AttackType.Radial);

        public Stamina Stamina { get; } = new Stamina();
        public bool IsBlocking { get; private set; }

        /// <summary>A hit was caught (its reduced damage is about to land).</summary>
        public event Action<DamageInfo> Blocked;
        /// <summary>A hit the stamina couldn't pay for broke the guard.</summary>
        public event Action GuardBroken;

        PlayerCombat combat;
        PlayerController controller;
        PlayerInputReader input;
        Health health;

        void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
        }

        void OnEnable()
        {
            if (health != null) health.DamageFilter = Filter;
        }

        void OnDisable()
        {
            if (health != null && health.DamageFilter == (Func<DamageInfo, DamageInfo>)Filter) health.DamageFilter = null;
            Lower();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused: keep the guard as it was
            Stamina.Tick(dt, IsBlocking);
            var build = combat != null ? combat.Build : null;
            bool want = build != null && input != null && CanBlock(input.AimZoomHeld, build.Stats.AttackType,
                health != null && health.IsDead, controller != null && controller.IsDodging, combat.AttackPending, Stamina.Broken);
            if (want) Raise();
            else Lower();
        }

        void Raise()
        {
            IsBlocking = true;
            if (controller != null) controller.MoveScale = BlockMath.MoveScale;
        }

        void Lower()
        {
            IsBlocking = false;
            if (controller != null) controller.MoveScale = 1f;
        }

        public void Refill() => Stamina.Refill();

        /// <summary>Sparks where the hit met the guard: the held weapon's own hit effect, in front of the chest.</summary>
        void Spark(Vector3 source)
        {
            var weapon = combat != null && combat.Build != null ? combat.Build.Weapon : null;
            if (weapon == null || weapon.hitVfxPrefab == null) return;
            Vector3 to = source - transform.position;
            to.y = 0f;
            Vector3 dir = to.sqrMagnitude > 1e-4f ? to.normalized : transform.forward;
            var vfx = Instantiate(weapon.hitVfxPrefab, transform.position + Vector3.up * 1.2f + dir * 0.6f, Quaternion.LookRotation(dir));
            Destroy(vfx, 1.5f);
        }

        DamageInfo Filter(DamageInfo info)
        {
            if (!IsBlocking || !BlockMath.Blockable(info)) return info;
            Vector3 forward = controller != null ? controller.Forward : transform.forward;
            if (!BlockMath.InFront(transform.position, forward, info.SourcePosition)) return info;
            if (Stamina.TrySpend(info.Amount))
            {
                info.Amount *= BlockMath.DamageKept;
                info.Blocked = true;
                Spark(info.SourcePosition);
                Blocked?.Invoke(info);
            }
            else
            {
                Lower();
                GuardBroken?.Invoke();
            }
            return info;
        }
    }
}
