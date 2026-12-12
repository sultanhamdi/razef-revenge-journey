using UnityEngine;

namespace Razef.Characters
{
    /// <summary>Sways a staggered enemy's model back and to the side, so the player sees the opening
    /// (spec 2026-12-12 ciri khas §5).</summary>
    public class StaggerWobble : MonoBehaviour
    {
        const float Lean = 18f, Sway = 14f, SwayRate = 14f;

        Transform model;
        Quaternion rest;
        float duration, left;

        public static void Play(GameObject enemy, float seconds)
        {
            if (!enemy.TryGetComponent<CharacterAnimator>(out var character) || character.animator == null) return;
            if (!enemy.TryGetComponent<StaggerWobble>(out var wobble)) wobble = enemy.AddComponent<StaggerWobble>();
            wobble.Begin(character.animator.transform, seconds);
        }

        void Begin(Transform target, float seconds)
        {
            if (left <= 0f) rest = target.localRotation;
            model = target;
            duration = left = seconds;
        }

        void LateUpdate()
        {
            if (left <= 0f || model == null) return;
            left -= Time.deltaTime;
            if (left <= 0f) { model.localRotation = rest; return; }
            float strength = Mathf.Sin(Mathf.PI * Mathf.Clamp01(left / duration)); // in and out, upright at both ends
            model.localRotation = rest * Quaternion.Euler(-Lean * strength, 0f, Mathf.Sin(left * SwayRate) * Sway * strength);
        }

        void OnDisable()
        {
            if (left > 0f && model != null && model.IsChildOf(transform)) model.localRotation = rest;
            left = 0f;
        }
    }
}
