using System.Collections.Generic;
using NUnit.Framework;
using Razef.AI;
using Razef.Combat;
using Razef.Core;
using Razef.Player;
using Razef.UI;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-08 konfirmasi kena: crosshair hit marker, enemy flash, local hit-stop, hammer shake.</summary>
    public class HitConfirmTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
            made.Clear();
        }

        GameObject Make(string name)
        {
            var go = new GameObject(name);
            made.Add(go);
            return go;
        }

        Health Target(float hp, Vector3 position)
        {
            var go = Make("Target");
            go.layer = Layers.Enemy;
            go.transform.position = position;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            var health = go.AddComponent<Health>();
            health.team = Team.Enemy;
            health.Initialize(hp);
            return health;
        }

        // ---------- 3.1 hit signal ----------

        [Test]
        public void MeleeHit_ReportsTheTargetAndWhetherItDied()
        {
            var weak = Target(5f, new Vector3(0f, 0f, 1.5f));
            var tough = Target(1000f, new Vector3(0.5f, 0f, 1.5f));
            var hits = new List<HitInfo>();
            Physics.SyncTransforms();
            var sword = LoadWeapon("sword");
            WeaponAttackExecutor.Execute(new AttackRequest
            {
                Stats = Compute(sword),
                Origin = Vector3.zero,
                Direction = Vector3.forward,
                Team = Team.Player,
                OnDamageDealt = (h, dealt) => hits.Add(PlayerCombat.MakeHit(h, dealt, sword)),
            });
            Assert.AreEqual(2, hits.Count);
            var w = hits.Find(h => h.Target == weak);
            var t = hits.Find(h => h.Target == tough);
            Assert.IsTrue(w.Killed, "the killing blow is marked");
            Assert.IsFalse(t.Killed);
            Assert.AreEqual(5f, w.Dealt, 1e-4f);
            Assert.AreSame(sword, t.Weapon);
        }

        // ---------- 3.2 crosshair marker ----------

        HitMarkerView Marker()
        {
            var go = Make("Marker");
            go.AddComponent<RectTransform>();
            var view = go.AddComponent<HitMarkerView>();
            view.ticks = new UnityEngine.UI.Image[4];
            for (int i = 0; i < 4; i++)
            {
                var tick = new GameObject("Tick" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tick.transform.SetParent(go.transform, false);
                view.ticks[i] = tick.GetComponent<UnityEngine.UI.Image>();
            }
            view.normalColor = Color.white;
            view.killColor = Color.red;
            return view;
        }

        [Test]
        public void Marker_HitIsBriefAndPale_KillIsLongerRedAndBigger()
        {
            var view = Marker();
            view.Show(false);
            Assert.AreEqual(HitMarkerView.Life, view.Remaining, 1e-4f);
            Assert.AreEqual(Color.white.r, view.ticks[0].color.r, 1e-4f);
            Assert.AreEqual(1f, view.transform.localScale.x, 1e-4f);
            view.Tick(HitMarkerView.Life + 0.01f);
            Assert.IsFalse(view.ticks[0].enabled, "gone after its life");

            view.Show(true);
            Assert.AreEqual(HitMarkerView.KillLife, view.Remaining, 1e-4f);
            Assert.AreEqual(0f, view.ticks[0].color.g, 1e-4f);
            Assert.AreEqual(HitMarkerView.KillScale, view.transform.localScale.x, 1e-4f);
            Assert.Greater(HitMarkerView.KillLife, HitMarkerView.Life);
        }

        [Test]
        public void Marker_FadesLinearly_AndAPlainHitDoesNotHideAFreshKill()
        {
            var view = Marker();
            view.Show(false);
            view.Tick(HitMarkerView.Life * 0.5f);
            Assert.AreEqual(0.5f, view.ticks[0].color.a, 0.01f);

            view.Show(true);
            view.Show(false); // another enemy grazed by the same swing
            Assert.AreEqual(HitMarkerView.KillLife, view.Remaining, 1e-4f);
            Assert.AreEqual(0f, view.ticks[0].color.g, 1e-4f);
        }

        [Test]
        public void GameUiPrefab_HasAHitMarkerUnderTheCrosshair()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/GameUI.prefab");
            var ui = prefab.GetComponent<GameUI>();
            Assert.IsNotNull(ui.hitMarker, "GameUI.hitMarker wired");
            Assert.IsTrue(ui.hitMarker.transform.IsChildOf(ui.hud.crosshair.transform), "hidden with the crosshair while paused");
            Assert.AreEqual(4, ui.hitMarker.ticks.Length);
            foreach (var tick in ui.hitMarker.ticks)
            {
                Assert.IsNotNull(tick);
                Assert.IsFalse(tick.raycastTarget);
                // The pale ticks sit on the enemy's white flash and on pale stone: a dark rim keeps them readable.
                var rim = tick.GetComponent<UnityEngine.UI.Outline>();
                Assert.IsNotNull(rim, "dark outline on each tick");
                Assert.Less(rim.effectColor.r + rim.effectColor.g + rim.effectColor.b, 0.5f);
                Assert.IsTrue(rim.useGraphicAlpha, "the outline fades with the tick");
            }
            Assert.Greater(ui.hitMarker.killColor.r, ui.hitMarker.killColor.g, "kill is red");
        }

        // ---------- 3.3 enemy flash ----------

        [Test]
        public void FlashColour_StartsWhite_AndFadesToTheTelegraphState()
        {
            Assert.AreEqual(Color.white, EnemyAttack.GlowColor(false, 1f));
            Assert.AreEqual(Color.black, EnemyAttack.GlowColor(false, 0f));
            Assert.AreEqual(EnemyAttack.TelegraphColor, EnemyAttack.GlowColor(true, 0f), "a telegraph survives the flash");
            Color mid = EnemyAttack.GlowColor(false, 0.5f);
            Assert.AreEqual(0.5f, mid.r, 1e-4f);
        }

        [Test]
        public void Enemy_FlashesWhenDamaged_NotWhenUnhurt()
        {
            var go = Make("Enemy");
            var health = go.AddComponent<Health>();
            health.team = Team.Enemy;
            health.Initialize(100f);
            var attack = go.AddComponent<EnemyAttack>();
            attack.Configure(null);
            Assert.AreEqual(0f, attack.FlashRemaining);
            health.ApplyDamage(new DamageInfo { Amount = 0f });
            Assert.AreEqual(0f, attack.FlashRemaining, "no damage, no flash");
            health.ApplyDamage(new DamageInfo { Amount = 10f });
            Assert.AreEqual(EnemyAttack.FlashLife, attack.FlashRemaining, 1e-4f);
            Assert.AreEqual(0.1f, EnemyAttack.FlashLife, 1e-4f);
        }

        [Test]
        public void Enemy_KillingBlow_LeavesNoWhiteCorpse()
        {
            // EnemyBrain detaches the model as a corpse and destroys the root (and this component) in the same call:
            // a flash still on at that moment would stay white for the corpse's whole life.
            var go = Make("Enemy");
            var health = go.AddComponent<Health>();
            health.team = Team.Enemy;
            health.Initialize(10f);
            var body = Make("Body").AddComponent<MeshRenderer>();
            var attack = go.AddComponent<EnemyAttack>();
            attack.bodies = new Renderer[] { body };
            attack.Configure(null);
            health.ApplyDamage(new DamageInfo { Amount = 50f });
            Assert.AreEqual(0f, attack.FlashRemaining);
            var block = new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            Assert.AreEqual(Color.black, block.GetColor("_EmissionColor"));
        }

        // ---------- 3.4 hit-stop ----------

        [Test]
        public void HitStop_ReleasesWhenTheGameStops()
        {
            // An end screen (timeScale 0) right after a hit: scaled time never runs out, and the unscaled death
            // animations behind the screen would stay frozen. Paused, the Normal-mode animators stand still anyway.
            var stop = Make("Player").AddComponent<HitStop>();
            var a = Make("A").AddComponent<Animator>();
            stop.Freeze(a, 0.09f);
            stop.Step(0.02f, 1f);
            Assert.AreEqual(0f, a.speed, "running: still frozen");
            stop.Step(0f, 0f);
            Assert.AreEqual(1f, a.speed);
            Assert.IsFalse(stop.IsFrozen);
        }

        [Test]
        public void HitStop_FreezesAnimators_ThenRestoresThem()
        {
            var stop = Make("Player").AddComponent<HitStop>();
            var a = Make("A").AddComponent<Animator>();
            var b = Make("B").AddComponent<Animator>();
            stop.Freeze(a, 0.05f);
            stop.Freeze(b, 0.05f);
            Assert.AreEqual(0f, a.speed);
            Assert.AreEqual(0f, b.speed);
            stop.Tick(0.03f);
            Assert.AreEqual(0f, a.speed, "still frozen");
            stop.Tick(0.03f);
            Assert.AreEqual(1f, a.speed);
            Assert.AreEqual(1f, b.speed);
            Assert.IsFalse(stop.IsFrozen);
        }

        [Test]
        public void HitStop_DoesNotStack_TheLongestWins()
        {
            var stop = Make("Player").AddComponent<HitStop>();
            var a = Make("A").AddComponent<Animator>();
            stop.Freeze(a, 0.09f);
            stop.Freeze(a, 0.03f);
            stop.Freeze(a, 0.05f);
            Assert.AreEqual(0.09f, stop.Remaining, 1e-4f);
            stop.Tick(0.1f);
            Assert.AreEqual(1f, a.speed);
        }

        [Test]
        public void HitStop_SkipsAnimatorsThatAreGone_AndReleasesOnDisable()
        {
            var stop = Make("Player").AddComponent<HitStop>();
            var a = Make("A").AddComponent<Animator>();
            var gone = Make("Corpse").AddComponent<Animator>();
            stop.Freeze(a, 0.05f);
            stop.Freeze(gone, 0.05f);
            Object.DestroyImmediate(gone.gameObject);
            Assert.DoesNotThrow(() => stop.Tick(0.1f));
            Assert.AreEqual(1f, a.speed);

            stop.Freeze(a, 0.05f);
            stop.ReleaseAll();
            Assert.AreEqual(1f, a.speed, "disable / death / scene change never leaves a model frozen");
            Assert.IsFalse(stop.IsFrozen);
            stop.Freeze(a, 0f);
            Assert.AreEqual(1f, a.speed, "no hit-stop for a zero duration");
        }

        [TestCase("fists", 0.03f, 0f)]
        [TestCase("sword", 0.05f, 0f)]
        [TestCase("spear", 0.05f, 0f)]
        [TestCase("hammer", 0.09f, 0.08f)]
        [TestCase("bow", 0f, 0f)]
        [TestCase("staff", 0f, 0f)]
        public void Weapons_HitStopAndShake(string id, float hitStop, float hitShake)
        {
            var w = LoadWeapon(id);
            Assert.AreEqual(hitStop, w.hitStop, 1e-4f);
            Assert.AreEqual(hitShake, w.hitShake, 1e-4f);
        }
    }
}
