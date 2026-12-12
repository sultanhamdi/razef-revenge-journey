using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.Player;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>The project renders with URP: a particle material on a Built-in shader (e.g. "Particles/Standard Unlit",
    /// as in the Slash Effects FREE pack) draws magenta or not at all. Weapon VFX and the player's buff/cast particles
    /// must use URP-compatible shaders, and must not depend on Shader.Find at runtime (stripped from builds).</summary>
    public class VfxMaterialTests
    {
        static readonly string[] Weapons = { "fists", "sword", "bow", "spear", "hammer", "staff" };

        static bool UrpCompatible(Shader shader) =>
            shader != null && (shader.name.StartsWith("Universal Render Pipeline/") || shader.name.StartsWith("Shader Graphs/") ||
                               shader.name.StartsWith("Cartoon FX/"));

        static IEnumerable<Material> ParticleMaterials(GameObject prefab) =>
            prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)
                .SelectMany(r => new[] { r.sharedMaterial, r.trailMaterial })
                .Where(m => m != null);

        [Test]
        public void WeaponAttackVfx_UseUrpShaders()
        {
            foreach (var id in Weapons)
            {
                var vfx = LoadWeapon(id).attackVfxPrefab;
                if (vfx == null) continue;
                foreach (var m in ParticleMaterials(vfx))
                    Assert.IsTrue(UrpCompatible(m.shader), $"{id}: {vfx.name} uses {m.name} [{m.shader.name}]");
            }
        }

        /// <summary>A URP particle material in premultiplied mode (SrcBlend One) needs _ALPHAPREMULTIPLY_ON, or the texture's
        /// transparent corners are added at full strength and each particle draws as a square (the staff's cast sparks and
        /// the fists' claw sparks did, through M_VFX_Additive).</summary>
        [Test]
        public void ParticleMaterials_DontDrawSquares()
        {
            var materials = Weapons.Select(id => LoadWeapon(id).attackVfxPrefab).Where(p => p != null).SelectMany(ParticleMaterials)
                .Append(AssetDatabase.LoadAssetAtPath<Material>(VFXBuilder.VfxMatDir + "/M_VFX_Additive.mat"))
                .Where(m => m.shader.name.StartsWith("Universal Render Pipeline/Particles"));
            foreach (var m in materials)
            {
                bool premultiplied = m.HasProperty("_SrcBlend") && Mathf.Approximately(m.GetFloat("_SrcBlend"), (float)UnityEngine.Rendering.BlendMode.One)
                                     && m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
                if (premultiplied) Assert.IsTrue(m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), $"{m.name}: premultiplied blend without _ALPHAPREMULTIPLY_ON draws squares");
            }
        }

        [Test]
        public void Player_BuffParticleMaterial_IsAssignedAndUrp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath);
            var visual = prefab.GetComponent<PlayerWeaponVisual>();
            var material = new SerializedObject(visual).FindProperty("buffParticleMaterial").objectReferenceValue as Material;
            Assert.IsNotNull(material, "buffParticleMaterial: without it a build falls back to Shader.Find");
            Assert.IsTrue(UrpCompatible(material.shader), material.shader.name);
        }

        [Test]
        public void EnemyAttackVfx_UseUrpShaders_AndDontDrawSquares()
        {
            string[] enemyVfxPaths =
            {
                VFXBuilder.EnemyVanguardSlamPath,
                VFXBuilder.EnemyEliteSlamPath,
                VFXBuilder.EnemyFlankerSlashPath,
                VFXBuilder.EnemyFlankerBackstabPath,
                VFXBuilder.EnemyFrostImpactPath,
                BossBuilder.ClawPath,
                BossBuilder.BreathPath,
                BossBuilder.GustPath,
            };
            foreach (var path in enemyVfxPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, "missing enemy VFX prefab: " + path);
                foreach (var m in ParticleMaterials(prefab))
                {
                    Assert.IsTrue(UrpCompatible(m.shader), $"{prefab.name} uses {m.name} [{m.shader.name}]");
                    if (m.shader.name.StartsWith("Universal Render Pipeline/Particles"))
                    {
                        bool premultiplied = m.HasProperty("_SrcBlend") && Mathf.Approximately(m.GetFloat("_SrcBlend"), (float)UnityEngine.Rendering.BlendMode.One)
                                             && m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
                        if (premultiplied) Assert.IsTrue(m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), $"{m.name}: premultiplied blend without _ALPHAPREMULTIPLY_ON");
                    }
                }
            }
        }
    }
}
