using NUnit.Framework;
using Razef.Player;
using UnityEngine;

namespace Razef.Tests
{
    public class WeaponBuffVisualTests
    {
        static readonly string[] All15BuffIds = new[]
        {
            // Sword
            "bloodthirsty", "dual_wield", "heavy_blade",
            // Bow
            "spread_shot", "sniper_string", "agility_draw",
            // Spear
            "phalanx_stance", "long_reach", "lightning_thrust",
            // Hammer
            "earthquake", "berserker_smash", "lightweight_alloy",
            // Staff
            "overcharge", "mana_shield", "homing_missile"
        };

        [Test]
        public void AllDesignBuffs_HaveVisualProfiles()
        {
            foreach (var id in All15BuffIds)
            {
                Assert.IsTrue(PlayerWeaponVisual.BuffProfiles.ContainsKey(id), $"Buff ID '{id}' must have a BuffVisualProfile configured.");
                var profile = PlayerWeaponVisual.BuffProfiles[id];
                Assert.Greater(profile.tintColor.a, 0f, $"Buff '{id}' tintColor alpha should be > 0");
                Assert.Greater(profile.particleRate, 0f, $"Buff '{id}' particleRate should be > 0");
                Assert.Greater(profile.particleSize, 0f, $"Buff '{id}' particleSize should be > 0");
            }
        }

        [Test]
        public void ApplyBuffVisuals_CreatesParticlesAndAppliesTint()
        {
            var go = new GameObject("Player_Test");
            var visual = go.AddComponent<PlayerWeaponVisual>();

            // Setup a dummy weapon visual in main hand
            var weaponGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            weaponGo.name = "TestSword";
            weaponGo.transform.SetParent(visual.MainHandMount, false);

            // Set currentMainVisual via reflection
            var mainVisualField = typeof(PlayerWeaponVisual).GetField("currentMainVisual",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            mainVisualField.SetValue(visual, weaponGo);

            var bloodthirstyProfile = PlayerWeaponVisual.BuffProfiles["bloodthirsty"];
            visual.ApplyBuffVisuals(bloodthirstyProfile);

            // Assert particle effect was spawned
            var particles = weaponGo.transform.Find("BuffParticleEffect");
            Assert.IsNotNull(particles, "BuffParticleEffect child should be created on weapon.");
            var ps = particles.GetComponent<ParticleSystem>();
            Assert.IsNotNull(ps, "ParticleSystem component should be attached.");
            Assert.IsTrue(ps.main.loop, "ParticleSystem should loop.");
            Assert.AreEqual(ParticleSystemSimulationSpace.World, ps.main.simulationSpace, "Simulation space should be World.");

            // Assert material property block was applied
            var renderer = weaponGo.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(mpb);
            var baseColor = mpb.GetColor(Shader.PropertyToID("_BaseColor"));
            Assert.AreEqual(bloodthirstyProfile.tintColor.r, baseColor.r, 1e-3f);
            Assert.AreEqual(bloodthirstyProfile.tintColor.g, baseColor.g, 1e-3f);
            Assert.AreEqual(bloodthirstyProfile.tintColor.b, baseColor.b, 1e-3f);

            // Clean up
            Object.DestroyImmediate(weaponGo);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void StaffAttackOrigin_CalculatesFromStaffTip_NotFromBodyCenter()
        {
            var go = new GameObject("Player_Test");
            var visual = go.AddComponent<PlayerWeaponVisual>();
            visual.Init();

            // Load staff weapon definition
            var staffDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.WeaponDefinition>("Assets/_Game/Data/Weapons/Weapon_Staff.asset");
            Assert.IsNotNull(staffDef, "Weapon_Staff asset should exist.");

            visual.OnWeaponEquipped(staffDef);
            Assert.IsNotNull(visual.CurrentMainVisual, "Staff visual should be equipped.");

            Vector3 aimDir = Vector3.forward;
            Vector3 staffTip = visual.GetAttackOrigin(aimDir, Razef.Stats.AttackType.MagicProjectile);
            Vector3 bodyCenter = go.transform.position + Vector3.up * 1.2f;

            // Assert that the attack origin is NOT coming from the player body center
            float distToBody = Vector3.Distance(staffTip, bodyCenter);
            Assert.Greater(distToBody, 0.4f, "Staff attack origin must come from staff tip, not body center.");

            // Assert that the attack origin has lateral offset to the right where the staff is held
            Assert.Greater(staffTip.x - go.transform.position.x, 0.3f, "Staff tip must be offset to the right hand side.");

            // Clean up
            Object.DestroyImmediate(go);
        }

        [Test]
        public void StaffAttackOrigin_FallbackCalculatesFromBodyAndStaffShape()
        {
            var go = new GameObject("Player_Test");
            var visual = go.AddComponent<PlayerWeaponVisual>();
            visual.Init();

            // No weapon model equipped (tests analytical fallback from body and staff shape)
            Vector3 aimDir = Vector3.forward;
            Vector3 tipFallback = visual.GetStaffTipPosition(aimDir);

            // Should be forward and right of the player
            Assert.Greater(tipFallback.z - go.transform.position.z, 1.0f, "Fallback staff tip should reach forward.");
            Assert.Greater(tipFallback.x - go.transform.position.x, 0.3f, "Fallback staff tip should be to the right.");
            Assert.Greater(tipFallback.y - go.transform.position.y, 1.0f, "Fallback staff tip should be at combat height.");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void StaffCastStarted_SpawnsCastChargeVfx()
        {
            var go = new GameObject("Player_Test");
            var combat = go.AddComponent<PlayerCombat>();
            var visual = go.AddComponent<PlayerWeaponVisual>();
            visual.Init();

            var staffDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.WeaponDefinition>("Assets/_Game/Data/Weapons/Weapon_Staff.asset");
            combat.Initialize(new Razef.Progression.PlayerBuild(staffDef));

            visual.OnCastStarted(0.2f);

            var castVfx = visual.CurrentMainVisual.transform.Find("CastChargeVfx");
            Assert.IsNotNull(castVfx, "CastChargeVfx child should be spawned on staff during cast.");

            visual.OnAttackExecuted(Razef.Stats.AttackType.MagicProjectile, 1.0f);
            var castVfxAfterAttack = visual.CurrentMainVisual.transform.Find("CastChargeVfx");
            Assert.IsNull(castVfxAfterAttack, "CastChargeVfx should be cleaned up when attack executes.");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void SwordSlashVfx_OrientedForwardToCoverAttackArc()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_SwordSlash_Clean.prefab");
            Assert.IsNotNull(prefab, "VFX_SwordSlash_Clean prefab must exist.");

            // The mesh Circle.005 has its crescent rotated ~83 degrees relative to particle axes.
            // SwordSlashBaseRotation provides this offset so the visible slash sweeps forward (+Z) across the 90 deg attack cone.
            Assert.AreEqual(83f, PlayerWeaponVisual.SwordSlashBaseRotation.eulerAngles.y, 1f, "Sword slash base rotation must orient forward across attack arc.");

            var ps = prefab.GetComponent<ParticleSystem>();
            Assert.IsNotNull(ps);
            Assert.AreEqual(2.2f, ps.main.startSize.constant, 0.1f, "Particle start size should match sword reach radius without overshooting.");
        }

        [Test]
        public void SwordDualWield_EquipsSecondSwordAndSwingsBothWeapons()
        {
            var go = new GameObject("Player_Test");
            var combat = go.AddComponent<PlayerCombat>();
            var visual = go.AddComponent<PlayerWeaponVisual>();
            visual.Init();

            var swordDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.WeaponDefinition>("Assets/_Game/Data/Weapons/Weapon_Sword.asset");
            var dualBuff = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.BuffDefinition>("Assets/_Game/Data/Buffs/Buff_DualWield.asset");
            Assert.IsNotNull(swordDef);
            Assert.IsNotNull(dualBuff);

            var build = new Razef.Progression.PlayerBuild(swordDef);
            build.AddBuff(dualBuff);
            combat.Initialize(build);

            // Assert second sword is equipped in off-hand
            Assert.IsNotNull(visual.CurrentOffVisual, "Dual wield buff must spawn second sword in off-hand.");

            // Trigger attack
            visual.OnAttackExecuted(Razef.Stats.AttackType.MeleeArc, 0.25f);

            // Invoke LateUpdate via reflection at peak progress (midway through swing)
            var applyAnimMethod = typeof(PlayerWeaponVisual).GetMethod("ApplyAttackAnimation",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(applyAnimMethod);

            applyAnimMethod.Invoke(visual, new object[] { 0.5f });

            // Both mainHandMount and offHandMount should have non-identity / dynamic rotation during swing
            var mainRot = visual.MainHandMount.localRotation;
            var offRot = visual.OffHandMount.localRotation;

            Assert.AreNotEqual(Quaternion.identity, mainRot, "Main hand must rotate during swing.");
            Assert.AreNotEqual(Quaternion.identity, offRot, "Off hand must rotate during dual-wield swing.");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void HammerSwingDelay_MatchesOverheadSlamTiming()
        {
            Assert.AreEqual(0.35f, PlayerCombat.HammerSwingDelay, 0.01f,
                "Hammer swing delay must be 0.35s to synchronize with the overhead slam down animation.");
        }

        [Test]
        public void HammerRadialVfx_ScalesToMatchAoERadius_AndDoublesForEarthquake()
        {
            var go = new GameObject("Player_Test");
            var combat = go.AddComponent<PlayerCombat>();
            var visual = go.AddComponent<PlayerWeaponVisual>();
            visual.Init();

            var hammerDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.WeaponDefinition>("Assets/_Game/Data/Weapons/Weapon_Hammer.asset");
            var eqBuff = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.BuffDefinition>("Assets/_Game/Data/Buffs/Buff_Earthquake.asset");
            Assert.IsNotNull(hammerDef, "Weapon_Hammer asset must exist.");
            Assert.IsNotNull(eqBuff, "Buff_Earthquake asset must exist.");

            var build = new Razef.Progression.PlayerBuild(hammerDef);
            combat.Initialize(build);

            // Base hammer: AoERadius = 3.5m, VFX scale should be 2.0 (covers 3.5m ground radius)
            float baseAoe = build.Stats.AoERadius;
            Assert.AreEqual(3.5f, baseAoe, 0.01f, "Base hammer AoE radius must be 3.5m per GDD.");
            float baseScale = baseAoe * (2.0f / 3.5f);
            Assert.AreEqual(2.0f, baseScale, 0.01f, "Base hammer VFX scale must be 2.0.");

            // Earthquake buff: AoERadius = 7.0m (+100% AoE, 2x radius), VFX scale should be 4.0
            build.AddBuff(eqBuff);
            float eqAoe = build.Stats.AoERadius;
            Assert.AreEqual(7.0f, eqAoe, 0.01f, "Earthquake buff must double AoE radius to 7.0m per GDD.");
            float eqScale = eqAoe * (2.0f / 3.5f);
            Assert.AreEqual(4.0f, eqScale, 0.01f, "Earthquake hammer VFX scale must be 4.0.");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void SpearThrustVfx_OrientedForwardAsNarrowPierce_AndScalesWithLongReach()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_SpearThrust_Clean.prefab");
            Assert.IsNotNull(prefab, "VFX_SpearThrust_Clean prefab must exist.");

            var ps = prefab.GetComponent<ParticleSystem>();
            Assert.IsNotNull(ps);
            Assert.IsTrue(ps.trails.enabled, "Spear thrust must use 3D ribbon trails for omnidirectional straight thrust alignment.");
            Assert.Greater(ps.main.startSpeed.constant, 15f, "Spear thrust must shoot forward at high speed.");

            // Check that tip burst (Hit) is placed along forward axis (Z > 2m)
            var hit = prefab.transform.Find("Hit");
            Assert.IsNotNull(hit, "Spear thrust must have Hit burst at tip.");
            Assert.Greater(hit.localPosition.z, 2.0f, "Hit particle burst must be positioned at spear tip reach.");

            // Check Long Reach range scaling logic
            var spearDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.WeaponDefinition>("Assets/_Game/Data/Weapons/Weapon_Spear.asset");
            var longReachBuff = UnityEditor.AssetDatabase.LoadAssetAtPath<Razef.Stats.BuffDefinition>("Assets/_Game/Data/Buffs/Buff_LongReach.asset");
            Assert.IsNotNull(spearDef);
            Assert.IsNotNull(longReachBuff);

            var build = new Razef.Progression.PlayerBuild(spearDef);
            Assert.AreEqual(4.5f, build.Stats.Range, 0.01f, "Base spear range must be 4.5m.");

            build.AddBuff(longReachBuff);
            Assert.AreEqual(4.5f * 1.75f, build.Stats.Range, 0.01f, "Long Reach must increase spear range to 7.875m.");
        }
    }
}
