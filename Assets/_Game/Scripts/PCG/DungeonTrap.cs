using Razef.Combat;
using Razef.Player;
using UnityEngine;

namespace Razef.PCG
{
    /// <summary>Hazard placed at dead-end corridor tips: damages the player when they step into it.</summary>
    public class DungeonTrap : MonoBehaviour
    {
        public float triggerRadius = 1.4f;
        public float damage = 10f;
        public float cooldown = 1.2f;

        PlayerCombat player;
        float nextTriggerTime;

        void Update()
        {
            if (Time.timeScale <= 0f || Time.time < nextTriggerTime) return;
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerCombat>();
                if (player == null) return;
            }
            if (player.Health == null || player.Health.IsDead) return;

            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= triggerRadius)
            {
                nextTriggerTime = Time.time + cooldown;
                player.Health.ApplyDamage(new DamageInfo
                {
                    Amount = damage,
                    SourcePosition = transform.position,
                    Instigator = gameObject
                });
            }
        }
    }
}

