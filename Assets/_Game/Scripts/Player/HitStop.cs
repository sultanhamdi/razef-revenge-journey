using System.Collections.Generic;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>Local hit-stop (spec 2026-12-08 konfirmasi kena §3.4): when a melee swing lands, the player's and the hit
    /// enemies' animators pause for a moment. Only the animation stops: Time.timeScale (owned by ModalStack), damage,
    /// cooldowns, movement and the swing trail keep running. Counts down on scaled time, so it holds while paused.</summary>
    [DisallowMultipleComponent]
    public class HitStop : MonoBehaviour
    {
        readonly List<Animator> frozen = new List<Animator>();

        /// <summary>Seconds left before the frozen animators run again.</summary>
        public float Remaining { get; private set; }
        public bool IsFrozen => frozen.Count > 0;

        /// <summary>Pauses <paramref name="animator"/> until the hit-stop ends. Several hits don't stack: the longest
        /// duration wins.</summary>
        public void Freeze(Animator animator, float duration)
        {
            if (animator == null || duration <= 0f) return;
            if (!frozen.Contains(animator)) frozen.Add(animator);
            animator.speed = 0f;
            Remaining = Mathf.Max(Remaining, duration);
        }

        public void Tick(float dt)
        {
            if (!IsFrozen) return;
            Remaining -= dt;
            if (Remaining <= 0f) ReleaseAll();
        }

        /// <summary>Runs every frozen animator again (skipping any that were destroyed, such as a removed corpse).</summary>
        public void ReleaseAll()
        {
            foreach (var a in frozen)
                if (a != null) a.speed = 1f;
            frozen.Clear();
            Remaining = 0f;
        }

        /// <summary>One frame: counts down while the game runs, and lets go at once when it stops (timeScale 0: pause,
        /// choice panel, end screen). Paused, the Normal-mode animators stand still anyway; an end screen right after a
        /// hit would otherwise leave the unscaled death animations behind it frozen for good.</summary>
        public void Step(float deltaTime, float timeScale)
        {
            if (timeScale <= 0f) ReleaseAll();
            else Tick(deltaTime);
        }

        void Update() => Step(Time.deltaTime, Time.timeScale);

        void OnDisable() => ReleaseAll();
    }

    /// <summary>One of the player's hits that dealt damage (spec 2026-12-08 konfirmasi kena §3.1).</summary>
    public struct HitInfo
    {
        public Razef.Combat.Health Target;
        public float Dealt;
        /// <summary>This hit brought the target's HP to 0.</summary>
        public bool Killed;
        /// <summary>The weapon the attack was fired with (an arrow still flying after a swap keeps its own).</summary>
        public Razef.Stats.WeaponDefinition Weapon;
    }
}
