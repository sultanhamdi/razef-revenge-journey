using UnityEngine;

namespace Razef.AI.ML
{
    /// <summary>Pure math helpers for cooperative squad &amp; boss RL observations, player-local action decoding,
    /// and DDA Skill modulation. Kept free of MonoBehaviour/ML-Agents runtime calls so it is fully unit-testable
    /// in EditMode.</summary>
    public static class CombatObservationMath
    {
        public const int SquadObservationSize = 10;
        public const int DragonObservationSize = 10;
        public const float SquadMaxDistance = 12f;
        public const float DragonMaxDistance = 15f;
        public const float MaxPlayerDamageNorm = 40f;

        /// <summary>Fills 10 normalized, rotation-invariant observations in the player's facing frame (XZ plane).
        /// Includes teammate alignment/distance and player distraction for cooperative squad training.</summary>
        public static void FillSquadObservations(
            float[] buffer,
            Vector3 selfPos,
            Vector3 selfVel,
            float maxSpeed,
            bool attackReady,
            Vector3 playerPos,
            Vector3 playerForward,
            bool hasNearestAlly,
            Vector3 nearestAllyPos,
            bool playerBusyWithAllyOrOpening)
        {
            Vector3 fwd = FlatNormalized(playerForward, Vector3.forward);
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x); // Vector3.Cross(Vector3.up, fwd)

            Vector3 fromPlayer = selfPos - playerPos;
            fromPlayer.y = 0f;
            float dist = fromPlayer.magnitude;
            Vector3 dirFromPlayer = dist > 1e-4f ? fromPlayer / dist : fwd;

            // 1-2: Position relative to player in player-facing frame
            float localX = Mathf.Clamp(Vector3.Dot(fromPlayer, right) / SquadMaxDistance, -1f, 1f);
            float localZ = Mathf.Clamp(Vector3.Dot(fromPlayer, fwd) / SquadMaxDistance, -1f, 1f);

            // 3: Normalized distance to player
            float normDist = Mathf.Clamp01(dist / SquadMaxDistance);

            // 4: Alignment with player facing (+1 = directly in front of player, <= 0 = behind >= 90 deg)
            float frontAlignment = Mathf.Clamp(Vector3.Dot(fwd, dirFromPlayer), -1f, 1f);

            // 5-6: Own velocity in player-facing frame
            float invSpeed = maxSpeed > 1e-4f ? 1f / maxSpeed : 0f;
            Vector3 flatVel = new Vector3(selfVel.x, 0f, selfVel.z);
            float velRight = Mathf.Clamp(Vector3.Dot(flatVel, right) * invSpeed, -1f, 1f);
            float velForward = Mathf.Clamp(Vector3.Dot(flatVel, fwd) * invSpeed, -1f, 1f);

            // 7: Own attack cooldown readiness
            float ready = attackReady ? 1f : 0f;

            // 8-9: Cooperative teammate awareness (Pincer angle alignment & anti-clumping distance)
            float allyAlignment = 0f;
            float allyNormDist = 1f;
            if (hasNearestAlly)
            {
                Vector3 allyFromPlayer = nearestAllyPos - playerPos;
                allyFromPlayer.y = 0f;
                if (allyFromPlayer.sqrMagnitude > 1e-4f)
                    allyAlignment = Mathf.Clamp(Vector3.Dot(dirFromPlayer, allyFromPlayer.normalized), -1f, 1f);

                Vector3 toAlly = nearestAllyPos - selfPos;
                toAlly.y = 0f;
                allyNormDist = Mathf.Clamp01(toAlly.magnitude / SquadMaxDistance);
            }

            // 10: Player distracted by another ally OR in attack/dodge opening
            float busy = playerBusyWithAllyOrOpening ? 1f : 0f;

            buffer[0] = localX;
            buffer[1] = localZ;
            buffer[2] = normDist;
            buffer[3] = frontAlignment;
            buffer[4] = velRight;
            buffer[5] = velForward;
            buffer[6] = ready;
            buffer[7] = allyAlignment;
            buffer[8] = allyNormDist;
            buffer[9] = busy;
        }

        /// <summary>Fills 10 normalized observations for the Level 6 Boss Dragon tactical policy.</summary>
        public static void FillDragonObservations(
            float[] buffer,
            float distanceToPlayer,
            float signedAngleDeg,
            float selfHpPercent,
            bool enraged,
            bool clawReady,
            bool breathReady,
            bool gustReady,
            float playerHpPercent,
            bool playerIsMelee,
            float playerDamage)
        {
            buffer[0] = Mathf.Clamp01(distanceToPlayer / DragonMaxDistance);
            buffer[1] = Mathf.Clamp(signedAngleDeg / 180f, -1f, 1f);
            buffer[2] = Mathf.Clamp01(selfHpPercent);
            buffer[3] = enraged ? 1f : 0f;
            buffer[4] = clawReady ? 1f : 0f;
            buffer[5] = breathReady ? 1f : 0f;
            buffer[6] = gustReady ? 1f : 0f;
            buffer[7] = Mathf.Clamp01(playerHpPercent);
            buffer[8] = playerIsMelee ? 1f : 0f;
            buffer[9] = Mathf.Clamp01(playerDamage / MaxPlayerDamageNorm);
        }

        /// <summary>Converts continuous actions (moveRight, moveForward) in player-local frame into a world-space XZ
        /// movement vector of magnitude [0, 1].</summary>
        public static Vector3 LocalActionToWorldDirection(float moveRight, float moveForward, Vector3 playerForward)
        {
            Vector3 fwd = FlatNormalized(playerForward, Vector3.forward);
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector2 clamped = new Vector2(Mathf.Clamp(moveRight, -1f, 1f), Mathf.Clamp(moveForward, -1f, 1f));
            if (clamped.sqrMagnitude > 1f) clamped.Normalize();
            return right * clamped.x + fwd * clamped.y;
        }

        /// <summary>Inverse of <see cref="LocalActionToWorldDirection"/>, used by Heuristic() so WASD moves intuitively
        /// in world XZ while feeding valid player-local actions.</summary>
        public static Vector2 WorldDirectionToLocalAction(Vector3 worldDir, Vector3 playerForward)
        {
            Vector3 fwd = FlatNormalized(playerForward, Vector3.forward);
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude > 1f) worldDir.Normalize();
            return new Vector2(
                Mathf.Clamp(Vector3.Dot(worldDir, right), -1f, 1f),
                Mathf.Clamp(Vector3.Dot(worldDir, fwd), -1f, 1f));
        }

        /// <summary>Modulates an RL steering direction with DDA Skill (0..1): at Skill=1 the policy is untouched;
        /// at lower Skill a bounded yaw perturbation softens responsiveness without breaking movement.</summary>
        public static Vector3 ApplyDdaSteeringModulation(Vector3 worldDir, float ddaSkill, float signedNoiseUnit)
        {
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 1e-6f) return Vector3.zero;
            float skill = Mathf.Clamp01(ddaSkill);
            float maxJitterDeg = Mathf.Lerp(24f, 0f, skill);
            float yaw = Mathf.Clamp(signedNoiseUnit, -1f, 1f) * maxJitterDeg;
            return Quaternion.Euler(0f, yaw, 0f) * worldDir;
        }

        public static Vector3 FlatNormalized(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : fallback;
        }
    }
}
