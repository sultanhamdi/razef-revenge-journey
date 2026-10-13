using System;
using Razef.Stats;
using UnityEngine;

namespace Razef.Combat
{
    /// <summary>Hit points for the player and enemies. Damage goes through <see cref="DamageMath"/> with the
    /// owner's defense.</summary>
    public class Health : MonoBehaviour
    {
        public Team team;

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float Percent => Max > 0f ? Current / Max : 0f;
        public bool IsDead { get; private set; }
        public bool Invulnerable { get; set; }
        public Func<float> DefenseProvider { get; set; }

        /// <summary>(hit, damage actually applied)</summary>
        public event Action<DamageInfo, float> Damaged;
        public event Action<Health> Died;

        public void Initialize(float max)
        {
            Max = max;
            Current = max;
            IsDead = false;
        }

        /// <summary>Changes Max HP; current HP is clamped down but never healed up.</summary>
        public void SetMax(float max)
        {
            Max = max;
            Current = Mathf.Min(Current, Max);
        }

        public float ApplyDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable || info.Amount <= 0f) return 0f;
            float defense = DefenseProvider?.Invoke() ?? 0f;
            float applied = Mathf.Min(Current, DamageMath.DamageTaken(info.Amount, defense));
            Current -= applied;
            Damaged?.Invoke(info, applied);
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
                Died?.Invoke(this);
            }
            return applied;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void HealPercentOfMax(float percent) => Heal(Max * percent);
    }
}
