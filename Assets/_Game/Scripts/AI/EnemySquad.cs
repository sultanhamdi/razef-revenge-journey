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

        public void Initialize(LevelRoot level) => Level = level;

        public void Register(EnemyBrain brain)
        {
            if (!members.Contains(brain)) members.Add(brain);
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
