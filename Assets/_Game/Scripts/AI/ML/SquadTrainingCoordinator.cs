using System.Collections.Generic;
using UnityEngine;

namespace Razef.AI.ML
{
    /// <summary>Coordinates one cooperative SquadTrainingArea containing a Vanguard, Flanker, and Shooter fighting
    /// one SimulatedPlayerDummy together. Manages synchronized resets, teammate queries, and cooperative team/assist
    /// rewards so the three archetypes learn pincer attacks, crossfire, and anti-clumping.</summary>
    public class SquadTrainingCoordinator : MonoBehaviour
    {
        [Header("References")]
        public SimulatedPlayerDummy dummyPlayer;
        public List<SquadEnemyMLAgent> members = new List<SquadEnemyMLAgent>();

        [Header("Episode Settings")]
        public float arenaHalfSize = 7.5f;
        public int maxEpisodeTicks = 400;

        readonly List<Transform> threatTransforms = new List<Transform>();
        int episodeTick;
        bool initialized;

        void Start()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            ResetSquadEpisode();
        }

        void FixedUpdate()
        {
            if (!initialized || dummyPlayer == null || members.Count == 0) return;

            threatTransforms.Clear();
            int aliveCount = 0;
            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m != null && !m.IsTrainingDead)
                {
                    threatTransforms.Add(m.transform);
                    aliveCount++;
                }
            }

            if (aliveCount == 0)
            {
                EndSquadEpisode();
                return;
            }

            dummyPlayer.StepSimulation(Time.fixedDeltaTime, threatTransforms, out var struck, out float dmg);
            if (struck != null)
            {
                for (int i = 0; i < members.Count; i++)
                {
                    var m = members[i];
                    if (m != null && m.transform == struck)
                    {
                        m.OnHitByDummyPlayer(dmg);
                        break;
                    }
                }
            }

            episodeTick++;
            if (episodeTick >= maxEpisodeTicks)
                EndSquadEpisode();
        }

        public void ResetSquadEpisode()
        {
            episodeTick = 0;
            if (dummyPlayer != null)
                dummyPlayer.ResetDummy(2.2f, true);

            for (int i = 0; i < members.Count; i++)
            {
                if (members[i] != null)
                    members[i].ResetForSquadEpisode();
            }
        }

        public bool TryGetNearestAlly(SquadEnemyMLAgent requester, out Vector3 allyWorldPos)
        {
            allyWorldPos = Vector3.zero;
            float bestSq = float.PositiveInfinity;
            bool found = false;
            Vector3 selfPos = requester.transform.position;

            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m == null || m == requester || m.IsTrainingDead) continue;
                Vector3 d = m.transform.position - selfPos;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    allyWorldPos = m.transform.position;
                    found = true;
                }
            }
            return found;
        }

        public bool IsPlayerBusyWithOther(SquadEnemyMLAgent requester)
        {
            if (dummyPlayer == null || dummyPlayer.CurrentFocusTarget == null) return false;
            return dummyPlayer.CurrentFocusTarget != requester.transform;
        }

        /// <summary>Cooperative assist reward: when a Flanker lands a backstab while the player is facing another
        /// frontline ally (e.g., Vanguard), that ally receives a cooperative assist reward.</summary>
        public void NotifyBackstabScored(SquadEnemyMLAgent flanker)
        {
            if (dummyPlayer == null) return;
            Transform focus = dummyPlayer.CurrentFocusTarget;
            if (focus == null || focus == flanker.transform) return;

            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m != null && m != flanker && !m.IsTrainingDead && m.transform == focus)
                {
                    m.AddReward(0.6f); // Vanguard/frontline successfully baited player for Flanker's backstab!
                }
            }
        }

        /// <summary>Called when any squad member damages the dummy player. If the dummy is defeated, all surviving
        /// squad members receive a shared cooperative victory bonus and the squad episode resets.</summary>
        public void NotifyDummyDamaged(SquadEnemyMLAgent attacker, float damage)
        {
            if (dummyPlayer == null || dummyPlayer.IsDead) return;
            bool killed = dummyPlayer.TakeDamage(damage);
            if (!killed) return;

            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m != null && !m.IsTrainingDead)
                    m.AddReward(0.5f);
            }
            EndSquadEpisode();
        }

        public void EndSquadEpisode()
        {
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i] != null)
                    members[i].EndEpisode();
            }
            ResetSquadEpisode();
        }
    }
}
