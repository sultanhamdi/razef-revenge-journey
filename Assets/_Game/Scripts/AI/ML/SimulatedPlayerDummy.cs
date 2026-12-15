using System.Collections.Generic;
using UnityEngine;

namespace Razef.AI.ML
{
    /// <summary>Lightweight simulated player used in parallel ML-Agents training arenas.
    /// Rotates toward the closest visible threat, strafes gently, and executes periodic frontal melee/ranged attacks
    /// so squad enemies and the Boss Dragon learn realistic timing, positioning, and cooperation.</summary>
    public class SimulatedPlayerDummy : MonoBehaviour
    {
        [Header("Arena")]
        public float arenaHalfSize = 6.5f;
        public float moveSpeed = 3.2f;
        public float minTurnSpeedDeg = 40f;
        public float maxTurnSpeedDeg = 85f;

        [Header("Combat")]
        public float maxHp = 100f;
        public float meleeReach = 2.4f;
        public float meleeHalfAngleDeg = 50f;
        public float attackCooldownMin = 0.7f;
        public float attackCooldownMax = 1.25f;

        public float CurrentHp { get; private set; }
        public float HpPercent => maxHp > 0f ? Mathf.Clamp01(CurrentHp / maxHp) : 0f;
        public bool IsDead => CurrentHp <= 0f;
        public bool IsMelee { get; private set; }
        public float Damage { get; private set; }
        public bool InOpening => attackCooldownTimer > 0f;
        public Transform CurrentFocusTarget { get; private set; }

        float turnSpeedDeg;
        float attackCooldownTimer;
        float strafeTimer;
        float strafeSign = 1f;
        float preferredRange;

        public void ResetDummy(float spawnRadius = 2.5f, bool forceRandomBuild = true)
        {
            CurrentHp = maxHp;
            transform.localPosition = new Vector3(
                Random.Range(-spawnRadius, spawnRadius),
                0.5f,
                Random.Range(-spawnRadius, spawnRadius));
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            turnSpeedDeg = Random.Range(minTurnSpeedDeg, maxTurnSpeedDeg);
            attackCooldownTimer = Random.Range(0f, 0.5f);
            strafeTimer = Random.Range(0.6f, 1.5f);
            strafeSign = Random.value < 0.5f ? -1f : 1f;
            CurrentFocusTarget = null;

            if (forceRandomBuild)
            {
                IsMelee = Random.value < 0.65f;
                Damage = IsMelee ? Random.Range(10f, 38f) : Random.Range(12f, 28f);
                preferredRange = IsMelee ? 2.0f : Random.Range(6.5f, 10.5f);
            }
        }

        public void StepSimulation(float dt, IReadOnlyList<Transform> threats, out Transform struckThreat, out float dealtDamage)
        {
            struckThreat = null;
            dealtDamage = 0f;
            if (IsDead || threats == null || threats.Count == 0) return;

            if (attackCooldownTimer > 0f)
                attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - dt);

            // Pick closest active threat as current focus (simulates player camera targeting nearest melee enemy)
            Transform nearest = null;
            float bestDistSq = float.PositiveInfinity;
            for (int i = 0; i < threats.Count; i++)
            {
                var t = threats[i];
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                Vector3 d = t.localPosition - transform.localPosition;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < bestDistSq)
                {
                    bestDistSq = sq;
                    nearest = t;
                }
            }
            CurrentFocusTarget = nearest;
            if (nearest == null) return;

            Vector3 toTarget = nearest.localPosition - transform.localPosition;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            // Smoothly turn toward focus target (slow enough to be outflanked by agile enemies)
            if (dist > 1e-4f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(toTarget / dist, Vector3.up);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, desiredRot, turnSpeedDeg * dt);
            }

            // Gentle movement: melee dummy walks toward focus; ranged dummy kites toward preferredRange
            strafeTimer -= dt;
            if (strafeTimer <= 0f)
            {
                strafeTimer = Random.Range(0.8f, 1.8f);
                strafeSign = -strafeSign;
            }

            Vector3 fwd = transform.localRotation * Vector3.forward;
            Vector3 right = transform.localRotation * Vector3.right;
            Vector3 move = right * (strafeSign * 0.45f);
            if (dist > preferredRange + 0.6f) move += fwd * 0.75f;
            else if (dist < preferredRange - 0.8f) move -= fwd * 0.75f;

            if (move.sqrMagnitude > 1e-4f)
            {
                Vector3 next = transform.localPosition + move.normalized * (moveSpeed * dt);
                next.x = Mathf.Clamp(next.x, -arenaHalfSize, arenaHalfSize);
                next.z = Mathf.Clamp(next.z, -arenaHalfSize, arenaHalfSize);
                next.y = 0.5f;
                transform.localPosition = next;
            }

            // Execute attack when off cooldown
            if (attackCooldownTimer <= 0f)
            {
                if (IsMelee)
                {
                    if (dist <= meleeReach && Vector3.Angle(fwd, toTarget) <= meleeHalfAngleDeg)
                    {
                        struckThreat = nearest;
                        dealtDamage = Damage;
                        attackCooldownTimer = Random.Range(attackCooldownMin, attackCooldownMax);
                    }
                }
                else
                {
                    if (dist <= 13f && Vector3.Angle(fwd, toTarget) <= 35f)
                    {
                        struckThreat = nearest;
                        dealtDamage = Damage * 0.65f;
                        attackCooldownTimer = Random.Range(attackCooldownMin, attackCooldownMax);
                    }
                }
            }
        }

        public bool IsInFrontalDangerCone(Vector3 localPos)
        {
            Vector3 to = localPos - transform.localPosition;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > meleeReach) return false;
            Vector3 fwd = transform.localRotation * Vector3.forward;
            return Vector3.Angle(fwd, to) <= meleeHalfAngleDeg;
        }

        public bool TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return false;
            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            return IsDead;
        }
    }
}
