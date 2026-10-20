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
    }
}
