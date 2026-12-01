using System;
using System.Collections.Generic;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>The plan the whole squad follows (design doc §7.6). Chosen by utility scoring at squad level.</summary>
    public enum SquadTactic
    {
        /// <summary>No coordination: the two closest melee enemies attack, the rest wait in reserve.</summary>
        Press,
        /// <summary>A Vanguard holds the player's attention from the front while a Flanker/second Vanguard closes from behind.</summary>
        Pincer,
        /// <summary>Shooters fire spread bursts to pin the player while the melee enemies advance.</summary>
        SuppressAdvance,
        /// <summary>Against a hard-hitting melee player: one enemy baits a swing, the others strike during its recovery.</summary>
        BaitPunish,
        /// <summary>Squad badly hurt: fall back to a rally point near the Shooters, then re-engage together.</summary>
        Regroup,
    }

    /// <summary>What one squad member does inside the current tactic.</summary>
    public enum SquadRole
    {
        None,
        /// <summary>Front pressure / bait: keeps the player facing it.</summary>
        Anchor,
        /// <summary>Closes from the side or behind, opposite the Anchor.</summary>
        Pincer,
        /// <summary>Ranged: holds a firing slot to the side of the Anchor.</summary>
        Support,
        /// <summary>Waits on an outer ring and only fights if the player comes to it.</summary>
        Reserve,
        /// <summary>Falls back to the rally point.</summary>
        Regroup,
    }

    /// <summary>Squad-level constants (design doc §7.6, [Asumsi]); in <c>GameConfig.squad</c>.</summary>
    [Serializable]
    public class SquadTuning
    {
        public float planInterval = 0.4f;
        [Tooltip("A tactic is kept at least this long (unless it becomes impossible).")]
        public float minTacticSeconds = 3f;
        public float switchMargin = 0.1f;
        [Tooltip("Seconds between members joining the fight when the squad first spots the player (scaled by DDA).")]
        public float engageStagger = 0.8f;

        [Header("Tactic scores")]
        public float pressScore = 0.3f;
        public float pincerScore = 0.7f;
        public float pincerMeleePairScore = 0.55f;
        public float suppressScore = 0.6f;
        public float suppressRangedBonus = 0.15f;
        public float baitScore = 0.45f;
        public float baitThreatBonus = 0.35f;
        public float baitDamageFloor = 15f;
        public float baitDamagePivot = 35f;
        public float regroupScore = 0.9f;
        [Tooltip("Regroup when at most this share of the squad is still alive.")]
        public float regroupAliveRatio = 0.4f;
        public float regroupSeconds = 4f;
        public float regroupCooldown = 12f;

        [Header("Slots around the player (angles from the Anchor's bearing)")]
        public float pincerAngle = 150f;
        public float supportAngle = 70f;
        public float supportRadius = 9f;
        public float reserveAngle = 100f;
        public float reserveRadius = 6f;
        public float reserveSpread = 25f;
        public float regroupDistance = 5f;

        [Header("Reading the player")]
        [Tooltip("The player's swing counts as aimed at a member inside this cone.")]
        public float targetedConeDeg = 50f;
        public float targetedRange = 6f;
        [Tooltip("Chance (at DDA skill 1) that a Flanker feints before its side strike.")]
        public float feintChance = 0.8f;
    }

    public struct SquadSituation
    {
        public int Vanguards;
        public int Shooters;
        public int Flankers;
        public int Alive;
        public int Initial;
        public bool PlayerMelee;
        public float PlayerDamage;
        public bool RegroupAvailable;
        /// <summary>DDA skill 0..1: low skill favours plain Press, high skill coordinated tactics.</summary>
        public float Skill;
    }

    public struct SquadMemberInfo
    {
        public EnemyArchetype Archetype;
        public Vector3 Position;
        public float DistanceToPlayer;
        /// <summary>Where a Pincer of this type stands, from the player.</summary>
        public float PincerRadius;
    }

    public static class TacticPlanner
    {
        public static readonly SquadTactic[] All =
            { SquadTactic.Press, SquadTactic.Pincer, SquadTactic.SuppressAdvance, SquadTactic.BaitPunish, SquadTactic.Regroup };

        public static float Coordination(float skill) => Mathf.Lerp(0.4f, 1.15f, Mathf.Clamp01(skill));

        public static float Score(SquadTactic tactic, in SquadSituation s, SquadTuning k)
        {
            int melee = s.Vanguards + s.Flankers;
            float coord = Coordination(s.Skill);
            switch (tactic)
            {
                case SquadTactic.Press:
                    return s.Alive > 0 ? k.pressScore : 0f;
                case SquadTactic.Pincer:
                    if (s.Vanguards >= 1 && s.Flankers >= 1) return k.pincerScore * coord;
                    return melee >= 2 ? k.pincerMeleePairScore * coord : 0f;
                case SquadTactic.SuppressAdvance:
                    return s.Shooters >= 1 && melee >= 1
                        ? (k.suppressScore + (s.PlayerMelee ? 0f : k.suppressRangedBonus)) * coord
                        : 0f;
                case SquadTactic.BaitPunish:
                    return s.PlayerMelee && melee >= 2 ? (k.baitScore + k.baitThreatBonus * MeleeThreat(s, k)) * coord : 0f;
                case SquadTactic.Regroup:
                    return s.RegroupAvailable && s.Initial >= 3 && s.Alive >= 2 && s.Alive <= k.regroupAliveRatio * s.Initial
                        ? k.regroupScore
                        : 0f;
            }
            return 0f;
        }

        public static float MeleeThreat(in SquadSituation s, SquadTuning k) =>
            s.PlayerMelee ? Mathf.Clamp01((s.PlayerDamage - k.baitDamageFloor) / Mathf.Max(1f, k.baitDamagePivot - k.baitDamageFloor)) : 0f;

        /// <summary>Best tactic, keeping <paramref name="current"/> while <paramref name="locked"/> (unless it became
        /// impossible) or unless another beats it by the switch margin.</summary>
        public static SquadTactic Choose(in SquadSituation s, SquadTuning k, SquadTactic current, bool locked)
        {
            float currentScore = Score(current, s, k);
            if (locked && currentScore > 0f) return current;
            SquadTactic best = current;
            float bestScore = currentScore + k.switchMargin;
            if (currentScore <= 0f) bestScore = float.NegativeInfinity;
            foreach (var t in All)
            {
                float score = Score(t, s, k);
                if (score > 0f && score > bestScore)
                {
                    best = t;
                    bestScore = score;
                }
            }
            return bestScore == float.NegativeInfinity ? SquadTactic.Press : best;
        }

        /// <summary>One role per member (same order). At most two melee members are active (Anchor/Pincer); Shooters
        /// always Support; the rest wait in Reserve. Regroup sends every melee member to the rally point.
        /// Members that were already active (<paramref name="previous"/> Anchor/Pincer) keep priority, so roles don't
        /// flip between two equally close enemies every plan.</summary>
        public static SquadRole[] AssignRoles(IReadOnlyList<SquadMemberInfo> members, SquadTactic tactic,
            IReadOnlyList<SquadRole> previous = null)
        {
            var roles = new SquadRole[members.Count];
            var melee = new List<int>();
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].Archetype == EnemyArchetype.Shooter) roles[i] = SquadRole.Support;
                else if (members[i].Archetype == EnemyArchetype.Dragon) roles[i] = SquadRole.Anchor;
                else
                {
                    roles[i] = tactic == SquadTactic.Regroup ? SquadRole.Regroup : SquadRole.Reserve;
                    melee.Add(i);
                }
            }
            if (tactic == SquadTactic.Regroup || melee.Count == 0) return roles;
            bool WasActive(int i) => previous != null && i < previous.Count
                && (previous[i] == SquadRole.Anchor || previous[i] == SquadRole.Pincer);
            melee.Sort((a, b) =>
            {
                int sticky = WasActive(b).CompareTo(WasActive(a));
                return sticky != 0 ? sticky : members[a].DistanceToPlayer.CompareTo(members[b].DistanceToPlayer);
            });

            // Anchor: the closest Vanguard (Flankers never hold the front).
            int anchor = melee.Find(i => members[i].Archetype == EnemyArchetype.Vanguard);
            bool hasAnchor = melee.Exists(i => members[i].Archetype == EnemyArchetype.Vanguard);
            int active = 0;
            if (hasAnchor)
            {
                roles[anchor] = SquadRole.Anchor;
                active++;
            }

            // Second active member: a Flanker if there is one (Pincer/Bait want the blade behind), else the next closest.
            bool preferFlanker = tactic != SquadTactic.Press;
            if (preferFlanker)
                foreach (int i in melee)
                    if (active < 2 && roles[i] == SquadRole.Reserve && members[i].Archetype == EnemyArchetype.Flanker)
                    {
                        roles[i] = SquadRole.Pincer;
                        active++;
                    }
            foreach (int i in melee)
            {
                if (active >= 2) break;
                if (roles[i] != SquadRole.Reserve) continue;
                roles[i] = tactic == SquadTactic.Press && members[i].Archetype == EnemyArchetype.Vanguard ? SquadRole.Anchor : SquadRole.Pincer;
                active++;
            }
            return roles;
        }

        /// <summary>The bearing (flat, unit) from the player that counts as "front": toward the Anchor, else toward
        /// the squad's centre, else world forward.</summary>
        public static Vector3 FrontBearing(Vector3 player, IReadOnlyList<SquadMemberInfo> members, IReadOnlyList<SquadRole> roles)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < members.Count; i++)
            {
                Vector3 d = members[i].Position - player;
                d.y = 0f;
                if (roles[i] == SquadRole.Anchor && d.sqrMagnitude > 1e-4f) return d.normalized;
                sum += d;
            }
            sum.y = 0f;
            return sum.sqrMagnitude > 1e-4f ? sum.normalized : Vector3.forward;
        }

        /// <summary>Slot for every member (same order). Members of the same role alternate sides so they spread out
        /// instead of bunching; a lone Pincer takes the side it is already on.</summary>
        public static Vector3[] Slots(Vector3 player, IReadOnlyList<SquadMemberInfo> members, IReadOnlyList<SquadRole> roles,
            SquadTuning k)
        {
            var slots = new Vector3[members.Count];
            Vector3 front = FrontBearing(player, members, roles);
            Vector3 rally = RallyPoint(player, members, front, k);
            int pincers = 0, supports = 0, reserves = 0, regroupers = 0;
            for (int i = 0; i < members.Count; i++)
            {
                Vector3 own = members[i].Position - player;
                own.y = 0f;
                float ownSide = Vector3.Cross(front, own).y >= 0f ? 1f : -1f;
                switch (roles[i])
                {
                    case SquadRole.Anchor:
                        slots[i] = player + front * members[i].PincerRadius;
                        break;
                    case SquadRole.Pincer:
                        slots[i] = player + Rotate(front, (pincers++ % 2 == 0 ? ownSide : -ownSide) * k.pincerAngle) * members[i].PincerRadius;
                        break;
                    case SquadRole.Support:
                        slots[i] = player + Rotate(front, (supports % 2 == 0 ? ownSide : -ownSide) * (k.supportAngle + 15f * (supports / 2))) * k.supportRadius;
                        supports++;
                        break;
                    case SquadRole.Reserve:
                        float side = reserves % 2 == 0 ? ownSide : -ownSide;
                        slots[i] = player + Rotate(front, side * (k.reserveAngle - k.reserveSpread * (reserves / 2))) * k.reserveRadius;
                        reserves++;
                        break;
                    case SquadRole.Regroup:
                        slots[i] = rally + Rotate(Vector3.forward, 72f * regroupers++) * 1.5f;
                        break;
                    default:
                        slots[i] = members[i].Position;
                        break;
                }
            }
            return slots;
        }

        /// <summary>Behind the Shooters (or the squad's centre), pushed away from the player.</summary>
        public static Vector3 RallyPoint(Vector3 player, IReadOnlyList<SquadMemberInfo> members, Vector3 front, SquadTuning k)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < members.Count; i++)
                if (members[i].Archetype == EnemyArchetype.Shooter) { sum += members[i].Position; n++; }
            if (n == 0)
                for (int i = 0; i < members.Count; i++) { sum += members[i].Position; n++; }
            Vector3 centre = n > 0 ? sum / n : player + front * k.regroupDistance;
            Vector3 away = centre - player;
            away.y = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : front;
            return centre + away * k.regroupDistance;
        }

        /// <summary>Order in which members join the fight: closest first.</summary>
        public static float[] EngageDelays(IReadOnlyList<SquadMemberInfo> members, float stagger)
        {
            var order = new List<int>();
            for (int i = 0; i < members.Count; i++) order.Add(i);
            order.Sort((a, b) => members[a].DistanceToPlayer.CompareTo(members[b].DistanceToPlayer));
            var delays = new float[members.Count];
            for (int rank = 0; rank < order.Count; rank++) delays[order[rank]] = rank * stagger;
            return delays;
        }

        /// <summary>True while the player's latest swing is aimed at <paramref name="member"/>.</summary>
        public static bool IsTargeted(in PlayerSnapshot p, Vector3 member, SquadTuning k)
        {
            if (p.AttackCooldownRemaining <= 0f) return false;
            Vector3 to = member - p.Position;
            to.y = 0f;
            Vector3 dir = p.AttackDirection;
            dir.y = 0f;
            if (to.sqrMagnitude < 1e-4f || dir.sqrMagnitude < 1e-4f || to.magnitude > k.targetedRange) return false;
            return Vector3.Angle(dir, to) <= k.targetedConeDeg * 0.5f;
        }

        static Vector3 Rotate(Vector3 v, float deg) => Quaternion.Euler(0f, deg, 0f) * v;
    }
}
