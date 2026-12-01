using System.Collections.Generic;
using NUnit.Framework;
using Razef.AI;
using UnityEngine;

namespace Razef.Tests
{
    public class SquadTacticsTests
    {
        static readonly SquadTuning K = new SquadTuning();

        static SquadMemberInfo M(EnemyArchetype a, float x, float z, float pincerRadius = 1.6f) => new SquadMemberInfo
        {
            Archetype = a,
            Position = new Vector3(x, 0, z),
            DistanceToPlayer = new Vector2(x, z).magnitude,
            PincerRadius = pincerRadius,
        };

        static SquadSituation S(int v, int s, int f, bool melee = true, float dmg = 10f, float skill = 0.5f, int alive = -1, int initial = -1)
        {
            int n = v + s + f;
            return new SquadSituation
            {
                Vanguards = v, Shooters = s, Flankers = f,
                Alive = alive < 0 ? n : alive, Initial = initial < 0 ? n : initial,
                PlayerMelee = melee, PlayerDamage = dmg, Skill = skill, RegroupAvailable = true,
            };
        }

        [Test]
        public void VanguardPlusFlanker_PicksPincer() =>
            Assert.AreEqual(SquadTactic.Pincer, TacticPlanner.Choose(S(1, 0, 1), K, SquadTactic.Press, false));

        [Test]
        public void ShooterWithMelee_VsRangedPlayer_PicksSuppress() =>
            Assert.AreEqual(SquadTactic.SuppressAdvance, TacticPlanner.Choose(S(1, 1, 0, melee: false), K, SquadTactic.Press, false));

        [Test]
        public void HardHittingMeleePlayer_PicksBaitPunish() =>
            Assert.AreEqual(SquadTactic.BaitPunish, TacticPlanner.Choose(S(3, 0, 0, dmg: 40f), K, SquadTactic.Press, false));

        [Test]
        public void SquadCutDown_Regroups() =>
            Assert.AreEqual(SquadTactic.Regroup, TacticPlanner.Choose(S(2, 0, 0, alive: 2, initial: 5), K, SquadTactic.Pincer, false));

        [Test]
        public void LowSkill_FallsBackToPress() =>
            Assert.AreEqual(SquadTactic.Press, TacticPlanner.Choose(S(1, 0, 1, skill: 0f), K, SquadTactic.Press, false));

        [Test]
        public void LockedTactic_IsKept_UnlessImpossible()
        {
            Assert.AreEqual(SquadTactic.Pincer, TacticPlanner.Choose(S(1, 1, 1, melee: false), K, SquadTactic.Pincer, true));
            // Pincer impossible with a single melee member: switch even while locked.
            Assert.AreNotEqual(SquadTactic.Pincer, TacticPlanner.Choose(S(1, 1, 0), K, SquadTactic.Pincer, true));
        }

        [Test]
        public void Roles_AtMostTwoActiveMelee_ShootersSupport()
        {
            var members = new List<SquadMemberInfo>
            {
                M(EnemyArchetype.Vanguard, 0, 3), M(EnemyArchetype.Vanguard, 0, 5), M(EnemyArchetype.Vanguard, 0, 7),
                M(EnemyArchetype.Flanker, 4, 4), M(EnemyArchetype.Shooter, 0, 10),
            };
            var roles = TacticPlanner.AssignRoles(members, SquadTactic.Pincer);
            Assert.AreEqual(SquadRole.Anchor, roles[0], "closest Vanguard anchors");
            Assert.AreEqual(SquadRole.Pincer, roles[3], "the Flanker takes the pincer");
            Assert.AreEqual(SquadRole.Reserve, roles[1]);
            Assert.AreEqual(SquadRole.Reserve, roles[2]);
            Assert.AreEqual(SquadRole.Support, roles[4]);
        }

        [Test]
        public void Roles_AreSticky_ActiveMemberKeepsItsRole()
        {
            var members = new List<SquadMemberInfo>
            {
                M(EnemyArchetype.Vanguard, 0, 2), M(EnemyArchetype.Flanker, 3, 0), M(EnemyArchetype.Flanker, 2, 0),
            };
            var previous = new[] { SquadRole.Anchor, SquadRole.Pincer, SquadRole.Reserve };
            var roles = TacticPlanner.AssignRoles(members, SquadTactic.Pincer, previous);
            Assert.AreEqual(SquadRole.Pincer, roles[1], "the active Flanker keeps the pincer though the other is closer");
            Assert.AreEqual(SquadRole.Reserve, roles[2]);
        }

        [Test]
        public void Regroup_SendsMeleeToRally()
        {
            var members = new List<SquadMemberInfo> { M(EnemyArchetype.Vanguard, 0, 3), M(EnemyArchetype.Shooter, 0, 9) };
            var roles = TacticPlanner.AssignRoles(members, SquadTactic.Regroup);
            Assert.AreEqual(SquadRole.Regroup, roles[0]);
            Assert.AreEqual(SquadRole.Support, roles[1]);
            var slots = TacticPlanner.Slots(Vector3.zero, members, roles, K);
            Assert.Greater(slots[0].z, 9f, "rally point lies behind the Shooter, away from the player");
        }

        [Test]
        public void PincerSlot_IsOppositeTheAnchor()
        {
            var members = new List<SquadMemberInfo> { M(EnemyArchetype.Vanguard, 0, 3), M(EnemyArchetype.Flanker, 2, 2, 3.5f) };
            var roles = TacticPlanner.AssignRoles(members, SquadTactic.Pincer);
            var slots = TacticPlanner.Slots(Vector3.zero, members, roles, K);
            float angle = Vector3.Angle(Vector3.forward, slots[1]);
            Assert.AreEqual(K.pincerAngle, angle, 1f);
            Assert.AreEqual(3.5f, slots[1].magnitude, 1e-3f);
        }

        [Test]
        public void ReserveSlots_DoNotStack()
        {
            var members = new List<SquadMemberInfo>
            {
                M(EnemyArchetype.Vanguard, 0, 3), M(EnemyArchetype.Vanguard, 0.2f, 5), M(EnemyArchetype.Vanguard, 0.4f, 6),
                M(EnemyArchetype.Vanguard, 0.6f, 7),
            };
            var roles = TacticPlanner.AssignRoles(members, SquadTactic.Press);
            var slots = TacticPlanner.Slots(Vector3.zero, members, roles, K);
            for (int i = 0; i < slots.Length; i++)
                for (int j = i + 1; j < slots.Length; j++)
                    if (roles[i] == SquadRole.Reserve && roles[j] == SquadRole.Reserve)
                        Assert.Greater(Vector3.Distance(slots[i], slots[j]), 2f);
        }

        [Test]
        public void EngageDelays_ClosestFirst()
        {
            var members = new List<SquadMemberInfo> { M(EnemyArchetype.Vanguard, 0, 9), M(EnemyArchetype.Vanguard, 0, 3) };
            var delays = TacticPlanner.EngageDelays(members, 0.8f);
            Assert.AreEqual(0f, delays[1]);
            Assert.AreEqual(0.8f, delays[0], 1e-5f);
        }

        [Test]
        public void IsTargeted_OnlyDuringSwing_InCone()
        {
            var p = new PlayerSnapshot { AttackDirection = Vector3.forward, AttackCooldownRemaining = 0.3f };
            Assert.IsTrue(TacticPlanner.IsTargeted(p, new Vector3(0, 0, 2), K));
            Assert.IsFalse(TacticPlanner.IsTargeted(p, new Vector3(2, 0, 0), K));
            p.AttackCooldownRemaining = 0f;
            Assert.IsFalse(TacticPlanner.IsTargeted(p, new Vector3(0, 0, 2), K));
        }

        [Test]
        public void BaitPunish_AnchorHoldsUntilOpening()
        {
            var t = new UtilityTuning();
            var c = new UtilityContext { Tactic = SquadTactic.BaitPunish, Role = SquadRole.Anchor, Player = new PlayerSnapshot { IsMelee = true } };
            Assert.IsTrue(VanguardScorer.ShouldHold(c, t));
            Assert.IsFalse(VanguardScorer.OpeningAllowsAttack(c));
            c.Player.AttackCooldownRemaining = 0.4f;
            Assert.IsFalse(VanguardScorer.ShouldHold(c, t));
            Assert.IsTrue(VanguardScorer.OpeningAllowsAttack(c));
        }

        [Test]
        public void Reserve_RepositionsInsteadOfChasing()
        {
            var t = new UtilityTuning();
            var s = new ActionScores();
            new VanguardScorer().Score(new UtilityContext { IsAware = true, CanSeePlayer = true, Role = SquadRole.Reserve, HasSlot = true }, t, s);
            Assert.AreEqual(0f, s.Get(ActionId.Chase));
            Assert.AreEqual(t.repositionScore, s.Get(ActionId.Reposition), 1e-5f);
        }

        [Test]
        public void Flanker_StrikesWhenPlayerBusyWithOther()
        {
            var c = new UtilityContext { Role = SquadRole.Pincer, PlayerBusyWithOther = true };
            Assert.IsTrue(FlankerScorer.HasOpening(c));
            c.PlayerBusyWithOther = false;
            c.FlankPatienceExpired = true;
            Assert.IsFalse(FlankerScorer.HasOpening(c), "feint first when patience runs out");
            c.FeintDone = true;
            Assert.IsTrue(FlankerScorer.HasOpening(c));
        }
    }
}
