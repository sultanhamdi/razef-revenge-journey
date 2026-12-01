using Razef.Combat;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Burning ground left by the dragon's phase-2 breath: hurts the player standing in it, then burns out.
    /// Runs on scaled time, so it waits while the game is paused.</summary>
    public class FirePool : MonoBehaviour
    {
        const float TickSeconds = 0.5f;

        Health target;
        GameObject source;
        float radius, dps, seconds, elapsed, nextTick;

        public void Init(Health player, GameObject from, float radius, float dps, float seconds)
        {
            target = player;
            source = from;
            this.radius = radius;
            this.dps = dps;
            this.seconds = seconds;
            nextTick = TickSeconds;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= seconds)
            {
                Destroy(gameObject);
                return;
            }
            if (elapsed < nextTick || target == null || target.IsDead) return;
            nextTick += TickSeconds;
            Vector3 d = target.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= radius)
                target.ApplyDamage(new DamageInfo { Amount = dps * TickSeconds, SourcePosition = transform.position, Instigator = source, FromArea = true });
        }
    }
}
