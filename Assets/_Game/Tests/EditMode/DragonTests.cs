using System.Linq;
using NUnit.Framework;
using Razef.AI;
using Razef.Core;
using Razef.Levels;
using Razef.UI;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Level 6 boss (design doc §18): the dragon's utility scoring, strikes, phases and data.</summary>
    public class DragonTests
    {
        static readonly UtilityTuning T = new UtilityTuning();

        static UtilityContext Context(float distance, bool melee, float damage, float hp = 1f, bool ready = true) => new UtilityContext
        {
            CanSeePlayer = true,
            IsAware = true,
            DistanceToPlayer = distance,
            ClawRange = 3.5f,
            BreathRange = 8f,
            GustRange = 4.5f,
            ClawReady = ready,
            BreathReady = ready,
            GustReady = ready,
            Player = new PlayerSnapshot { IsMelee = melee, Damage = damage, HpPercent = hp },
        };

        static ActionId Best(UtilityContext c)
        {
            var scores = new ActionScores();
            new DragonScorer().Score(c, T, scores);
            return UtilitySelector.Pick(scores, ActionId.Patrol, 0f);
        }

        [Test]
        public void HardHittingMeleePlayer_Close_GetsBlownAway() =>
            Assert.AreEqual(ActionId.WingGust, Best(Context(2.5f, melee: true, damage: 40f)));

        [Test]
        public void WeakMeleePlayer_Close_GetsClawed() =>
            Assert.AreEqual(ActionId.DragonClaw, Best(Context(2.5f, melee: true, damage: 10f)));

        [Test]
        public void RangedPlayer_MidRange_GetsBreathedOn() =>
            Assert.AreEqual(ActionId.FireBreath, Best(Context(6f, melee: false, damage: 12f)));

        [Test]
        public void LowHpPlayer_RaisesClawScore()
        {
            float Claw(float hp)
            {
                var s = new ActionScores();
                new DragonScorer().Score(Context(2f, true, 10f, hp), T, s);
                return s.Get(ActionId.DragonClaw);
            }
            Assert.Greater(Claw(0.2f), Claw(1f));
        }

        [Test]
        public void NothingReady_Chases()
        {
            var c = Context(2f, melee: true, damage: 40f, ready: false);
            Assert.AreEqual(ActionId.Chase, Best(c));
            c.IsAware = false;
            c.CanSeePlayer = false;
            Assert.AreEqual(ActionId.Patrol, Best(c), "unaware: no attacks, no chase");
        }

        [Test]
        public void Strike_HitsInsideConeOrCircleOnly()
        {
            var o = Vector3.zero;
            var f = Vector3.forward;
            Assert.IsTrue(AreaStrike.Hits(o, f, new Vector3(0f, 0f, 7f), 8f, 60f), "ahead, in range");
            Assert.IsFalse(AreaStrike.Hits(o, f, new Vector3(0f, 0f, 9f), 8f, 60f), "too far");
            Assert.IsFalse(AreaStrike.Hits(o, f, new Vector3(5f, 0f, 5f), 8f, 60f), "45° off a 60° cone");
            Assert.IsTrue(AreaStrike.Hits(o, f, new Vector3(0f, 0f, -3f), 4.5f, 360f), "a circle hits behind too");
        }

        [Test]
        public void Cooldowns_PerMove()
        {
            var cd = new BossCooldowns();
            Assert.IsTrue(cd.Ready(BossMove.FireBreath, 0f));
            cd.Use(BossMove.FireBreath, 1f, 4f);
            Assert.IsFalse(cd.Ready(BossMove.FireBreath, 4.9f));
            Assert.IsTrue(cd.Ready(BossMove.FireBreath, 5f));
            Assert.IsTrue(cd.Ready(BossMove.Claw, 1f), "other moves are independent");
        }

        [Test]
        public void Phase2_TriggersOnceBelowThreshold()
        {
            var phase = new BossPhase(0.5f);
            Assert.IsFalse(phase.Update(0.8f));
            Assert.IsTrue(phase.Update(0.49f));
            Assert.IsTrue(phase.Enraged);
            Assert.IsFalse(phase.Update(0.3f), "only the first crossing roars");
        }

        [Test]
        public void Level6_IsTheDragonAlone()
        {
            var level = LoadLevel(6);
            Assert.AreEqual(1, level.TotalEnemies);
            Assert.AreEqual(EnemyArchetype.Dragon, level.enemies[0].enemy.archetype);
            Assert.AreEqual(6, GameFlow.FinalLevel);
        }

        [Test]
        public void DragonData_IsComplete()
        {
            var d = LoadEnemy("dragon");
            Assert.AreEqual(EnemyArchetype.Dragon, d.archetype);
            Assert.Greater(d.maxHP, LoadEnemy("vanguard_elite").maxHP);
            Assert.Less(d.knockbackScale, 0.5f, "player weapons barely push the boss");
            foreach (var (name, s) in new[] { ("claw", d.boss.claw), ("breath", d.boss.breath), ("gust", d.boss.gust) })
            {
                Assert.Greater(s.damage, 0f, name);
                Assert.Greater(s.range, 0f, name);
                Assert.Greater(s.cooldown, 0f, name);
                Assert.Greater(s.windup, 0f, name);
            }
            Assert.AreEqual(360f, d.boss.gust.angle, "the wing gust hits all around");
            Assert.Greater(d.boss.gust.knockback, 0f);
            Assert.IsNotNull(d.boss.claw.vfx, "claw fire swipe");
            Assert.IsNotNull(d.boss.breath.vfx, "breath fire");
            Assert.IsNotNull(d.boss.gust.vfx, "wing gust shockwave");
            Assert.IsNotNull(d.boss.firePoolPrefab, "phase 2 fire pools");
            Assert.IsNotNull(d.prefab.GetComponent<AreaTelegraph>(), "ground telegraph");
        }

        /// <summary>The dragon is big (design doc §18): it stops short of standing inside the player, every weapon (even
        /// fists) reaches its body from where its hitbox stops the player, and regular enemies keep the 0.4 allowance.</summary>
        [Test]
        public void BigDragon_KeepsItsDistance_AndCanBeHitUpClose()
        {
            var d = LoadEnemy("dragon");
            var body = d.prefab.GetComponent<CapsuleCollider>();
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab").GetComponent<CharacterController>();
            Assert.Greater(body.height, 2f * player.height, "towers over the player");

            float closest = body.radius + player.radius + player.skinWidth;
            Assert.Greater(d.boss.claw.range * 0.7f, closest, "BossChaseState stops at 70% of the claw range");
            float fists = LoadWeapon("fists").range + Razef.Combat.WeaponAttackExecutor.Pad(d.prefab.GetComponent<Razef.Combat.Health>());
            Assert.GreaterOrEqual(fists, closest + 0.5f, "fists reach the dragon's body");
            foreach (var id in new[] { "vanguard", "vanguard_elite", "shooter", "flanker" })
                Assert.AreEqual(Razef.Combat.WeaponAttackExecutor.BodyAllowance,
                    Razef.Combat.WeaponAttackExecutor.Pad(LoadEnemy(id).prefab.GetComponent<Razef.Combat.Health>()), id);
        }

        [Test]
        public void ThreatEstimate_CountsTheBoss()
        {
            var t = ThreatEstimate.Summarize(LoadLevel(6));
            Assert.AreEqual(1, t.Boss);
            Assert.AreEqual(0, t.Melee);
            Assert.AreEqual(0, t.Ranged);
            StringAssert.StartsWith("Threat Level: 0 Melee, 0 Ranged, 1 Boss", ThreatEstimate.Format(LoadLevel(6)));
            Assert.AreEqual(0, ThreatEstimate.Summarize(LoadLevel(5)).Boss);
        }

        [Test]
        public void ThreatRow_ShowsTheBoss()
        {
            var row = RunText.ThreatRow(ThreatEstimate.Summarize(LoadLevel(6)), Color.gray, Color.red, Color.white);
            StringAssert.Contains(Razef.Localization.Loc.T("choice.threat.boss", 1), row);
            StringAssert.Contains(Razef.Localization.Loc.EnemyName("dragon", "?"), row);
        }

        [Test]
        public void Hud_HasABossBar()
        {
            var root = PrefabUtility.LoadPrefabContents(Razef.Editor.UIBuilder.PrefabPath);
            try
            {
                var hud = root.GetComponent<GameUI>().hud;
                Assert.IsNotNull(hud.bossPanel, "panel");
                Assert.IsNotNull(hud.bossName, "name");
                Assert.IsNotNull(hud.bossFill, "fill");
                Assert.IsFalse(hud.bossPanel.activeSelf, "hidden until a boss fight");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
