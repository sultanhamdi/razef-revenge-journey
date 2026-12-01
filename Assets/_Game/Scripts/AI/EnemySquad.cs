using System;
using System.Collections.Generic;
using Razef.Levels;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Per-level coordination (design doc §7.4): shared sightings, attack tokens, flank slots, cover reservation.</summary>
    public class EnemySquad : MonoBehaviour
    {
        public const int MaxMeleeAttackers = 2;

        readonly List<EnemyBrain> members = new List<EnemyBrain>();
        Vector3 lastSighting;
        float lastSightingTime = float.NegativeInfinity;

        public LevelRoot Level { get; private set; }
        public IReadOnlyList<EnemyBrain> Members => members;
        public int AliveCount => members.Count;
        public AttackTokenPool Tokens { get; } = new AttackTokenPool(MaxMeleeAttackers);

        public event Action<EnemyBrain> EnemyDied;
        public event Action AllDead;

        public void Initialize(LevelRoot level)
        {
            Level = level;
            Tactic = SquadTactic.Press;
            engaged = false;
            initialCount = 0;
            tacticSince = float.NegativeInfinity;
            nextPlan = 0f;
            regroupUntil = regroupReadyAt = float.NegativeInfinity;
            orders.Clear();
        }

        public void Register(EnemyBrain brain)
        {
            if (members.Contains(brain)) return;
            members.Add(brain);
            initialCount++;
            orders[brain] = new SquadOrder { EngageAt = float.PositiveInfinity };
        }

        // ---- Squad Tactician (design doc §7.6) ----

        /// <summary>One member's orders from the tactician.</summary>
        public struct SquadOrder
        {
            public SquadRole Role;
            public Vector3 Slot;
            public bool HasSlot;
            /// <summary>The member only reacts to squad sightings from this time on (staggered engagement).</summary>
            public float EngageAt;
            /// <summary>The player's current swing is aimed at this member.</summary>
            public bool Targeted;
        }

        public SquadTuning Tuning { get; set; } = new SquadTuning();
        /// <summary>DDA skill 0..1 (design doc §7.5): how coordinated the squad plays.</summary>
        public float Skill { get; set; } = 0.5f;
        public SquadTactic Tactic { get; private set; } = SquadTactic.Press;
        public event Action<SquadTactic> TacticChanged;

        readonly Dictionary<EnemyBrain, SquadOrder> orders = new Dictionary<EnemyBrain, SquadOrder>();
        readonly List<SquadMemberInfo> infos = new List<SquadMemberInfo>();
        readonly List<SquadRole> previousRoles = new List<SquadRole>();
        int initialCount;
        bool engaged;
        float tacticSince, nextPlan, regroupUntil, regroupReadyAt;

        public SquadOrder OrderOf(EnemyBrain brain) =>
            orders.TryGetValue(brain, out var o) ? o : new SquadOrder { EngageAt = float.PositiveInfinity };

        /// <summary>The player is swinging at another member: an opening for this one.</summary>
        public bool PlayerBusyWithOther(EnemyBrain brain)
        {
            foreach (var pair in orders)
                if (pair.Key != brain && pair.Value.Targeted) return true;
            return false;
        }

        void Update()
        {
            if (members.Count == 0 || Time.deltaTime <= 0f || Time.time < nextPlan) return;
            nextPlan = Time.time + Tuning.planInterval;
            Plan(Time.time);
        }

        void Plan(float now)
        {
            var player = members[0].Player;
            if (player == null) return;
            var snap = player.GetSnapshot();

            infos.Clear();
            var s = new SquadSituation
            {
                Alive = members.Count,
                Initial = initialCount,
                PlayerMelee = snap.IsMelee,
                PlayerDamage = snap.Damage,
                Skill = Skill,
                RegroupAvailable = Tactic == SquadTactic.Regroup ? now < regroupUntil : now >= regroupReadyAt,
            };
            foreach (var m in members)
            {
                var def = m.Definition;
                switch (def.archetype)
                {
                    case EnemyArchetype.Vanguard: s.Vanguards++; break;
                    case EnemyArchetype.Shooter: s.Shooters++; break;
                    case EnemyArchetype.Flanker: s.Flankers++; break;
                }
                Vector3 d = m.transform.position - snap.Position;
                d.y = 0f;
                infos.Add(new SquadMemberInfo
                {
                    Archetype = def.archetype,
                    Position = m.transform.position,
                    DistanceToPlayer = d.magnitude,
                    PincerRadius = def.archetype == EnemyArchetype.Flanker ? def.tuning.flankRadius : def.attackRange * 0.8f,
                });
            }

            // Staggered engagement: the first squad sighting releases members one by one, closest first.
            if (!engaged && now - lastSightingTime <= 0.5f)
            {
                engaged = true;
                var delays = TacticPlanner.EngageDelays(infos, Tuning.engageStagger * Mathf.Lerp(1.5f, 0.5f, Skill));
                for (int i = 0; i < members.Count; i++)
                {
                    var o = OrderOf(members[i]);
                    o.EngageAt = now + delays[i];
                    orders[members[i]] = o;
                }
            }

            bool locked = now - tacticSince < Tuning.minTacticSeconds;
            var next = TacticPlanner.Choose(s, Tuning, Tactic, locked);
            if (next != Tactic)
            {
                if (Tactic == SquadTactic.Regroup) regroupReadyAt = now + Tuning.regroupCooldown;
                if (next == SquadTactic.Regroup) regroupUntil = now + Tuning.regroupSeconds;
                Tactic = next;
                tacticSince = now;
                TacticChanged?.Invoke(next);
            }

            previousRoles.Clear();
            foreach (var m in members) previousRoles.Add(OrderOf(m).Role);
            var roles = TacticPlanner.AssignRoles(infos, Tactic, previousRoles);
            var slots = TacticPlanner.Slots(snap.Position, infos, roles, Tuning);
            for (int i = 0; i < members.Count; i++)
            {
                var o = OrderOf(members[i]);
                o.Role = roles[i];
                o.Slot = slots[i];
                o.HasSlot = UnityEngine.AI.NavMesh.SamplePosition(slots[i], out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas);
                if (o.HasSlot) o.Slot = hit.position;
                o.Targeted = TacticPlanner.IsTargeted(snap, infos[i].Position, Tuning);
                orders[members[i]] = o;
            }
        }

        /// <summary>Called when a member dies. Fires <see cref="EnemyDied"/> and, for the last one, <see cref="AllDead"/>.</summary>
        readonly FlankSlotAllocator flankSlots = new FlankSlotAllocator();

        /// <summary>The side (+1 right, -1 left) this Flanker should work; balanced across the squad's Flankers.</summary>
        public int FlankSide(EnemyBrain brain) => flankSlots.Assign(brain);

        public void Unregister(EnemyBrain brain)
        {
            if (!members.Remove(brain)) return;
            Tokens.Release(brain);
            flankSlots.Release(brain);
            orders.Remove(brain);
            EnemyDied?.Invoke(brain);
            if (members.Count == 0) AllDead?.Invoke();
        }

        public void ReportSighting(Vector3 position, float time)
        {
            lastSighting = position;
            lastSightingTime = time;
        }

        public bool TryGetRecentSighting(float now, float window, out Vector3 position)
        {
            position = lastSighting;
            return now - lastSightingTime <= window;
        }

        // ---- Cover reservation (Shooters) ----

        readonly Dictionary<EnemyBrain, CoverPoint> reservedCover = new Dictionary<EnemyBrain, CoverPoint>();
        readonly List<CoverCandidate> candidates = new List<CoverCandidate>();

        /// <summary>Reserves the hidden, free cover with the shortest NavMesh path for <paramref name="brain"/>,
        /// releasing its previous one. Returns the cover index in <see cref="LevelRoot.CoverPoints"/>, or -1.</summary>
        public int ReserveCover(EnemyBrain brain, Vector3 playerChest)
        {
            var covers = Level != null ? Level.CoverPoints : new CoverPoint[0];
            FillCandidates(covers);
            Vector3 from = brain.transform.position;
            int index = CoverSelector.Select(candidates, brain, p => IsHidden(covers, p, playerChest), p => PathLength(from, p));
            ReleaseCover(brain);
            if (index < 0) return -1;
            covers[index].ReservedBy = brain;
            reservedCover[brain] = covers[index];
            return index;
        }

        /// <summary>Cheap dry run used every decision tick: is there any hidden cover this brain could take?</summary>
        public bool HasCover(EnemyBrain brain, Vector3 playerChest)
        {
            var covers = Level != null ? Level.CoverPoints : new CoverPoint[0];
            FillCandidates(covers);
            Vector3 from = brain.transform.position;
            return CoverSelector.Select(candidates, brain, p => IsHidden(covers, p, playerChest), p => Vector3.Distance(from, p)) >= 0;
        }

        public CoverPoint CoverOf(EnemyBrain brain) => reservedCover.TryGetValue(brain, out var c) ? c : null;

        public void ReleaseCover(EnemyBrain brain)
        {
            if (!reservedCover.TryGetValue(brain, out var cover)) return;
            if (cover != null && cover.ReservedBy == (object)brain) cover.ReservedBy = null;
            reservedCover.Remove(brain);
        }

        void FillCandidates(CoverPoint[] covers)
        {
            candidates.Clear();
            foreach (var c in covers) candidates.Add(new CoverCandidate { Position = c.Position, ReservedBy = c.ReservedBy });
        }

        static bool IsHidden(CoverPoint[] covers, Vector3 position, Vector3 playerChest)
        {
            foreach (var c in covers)
                if (c.Position == position) return c.IsHiddenFrom(playerChest);
            return false;
        }

        UnityEngine.AI.NavMeshPath path;

        float PathLength(Vector3 from, Vector3 to)
        {
            path ??= new UnityEngine.AI.NavMeshPath();
            if (!UnityEngine.AI.NavMesh.CalculatePath(from, to, UnityEngine.AI.NavMesh.AllAreas, path) ||
                path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                return float.PositiveInfinity;
            float length = 0f;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }
    }
}
