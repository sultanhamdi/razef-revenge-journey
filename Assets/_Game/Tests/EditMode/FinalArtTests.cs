using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.Levels;
using Razef.UI;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>GDD §6: no Unity primitives may be seen in the final release. Greybox shapes may stay as hidden collider
    /// carriers (their renderer off), and the F1 cover markers are debug-only.</summary>
    public class FinalArtTests
    {
        static readonly string[] Primitives = { "Cube", "Capsule", "Sphere", "Cylinder", "Quad", "Plane" };

        static string[] VisiblePrimitives(GameObject root) => root.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.sharedMesh != null && AssetDatabase.GetAssetPath(f.sharedMesh) == "Library/unity default resources" && Primitives.Contains(f.sharedMesh.name))
            .Where(f => f.GetComponent<Renderer>() is Renderer r && r.enabled && f.name != "DebugMarker")
            .Select(f => $"{f.name} ({f.sharedMesh.name})").ToArray();

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void Level_ShowsNoPrimitives(int n) =>
            CollectionAssert.IsEmpty(VisiblePrimitives(LoadLevel(n).prefab), $"level {n}");

        [TestCase(PrefabBuilder.EnemyProjectilePath)]
        [TestCase(PrefabBuilder.PlayerProjectilePath)]
        [TestCase(VFXBuilder.MagicOrbPath)]
        public void Projectile_ShowsNoPrimitives(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            CollectionAssert.IsEmpty(VisiblePrimitives(prefab), path);
            Assert.IsNotNull(prefab.GetComponentInChildren<ParticleSystem>(), "glowing core");
        }

        /// <summary>GDD §6.4: a lectern holding a giant open grimoire, with candelabra and golden particles.</summary>
        [TestCase(0)] [TestCase(3)] [TestCase(6)]
        public void Altar_IsAGrimoireLectern(int n)
        {
            var altar = LoadLevel(n).prefab.GetComponentInChildren<Altar>(true);
            var visual = altar.visual.transform;
            Assert.IsNotNull(visual.Find("Lectern"), "lectern");
            Assert.IsNotNull(visual.Find("Grimoire"), "open book");
            Assert.AreEqual(2, visual.Cast<Transform>().Count(t => t.name.StartsWith("Candelabra")), "two candelabra");
            Assert.IsNotNull(visual.GetComponentInChildren<ParticleSystem>(), "golden glow");
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    Assert.IsFalse(m != null && m.IsKeywordEnabled("_SPECULAR_SETUP"), $"{r.name}: specular-setup variant (pink after a failed compile)");
            Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true), "the altar is interacted by distance; props must not block");
        }

        /// <summary>The Blue Olive book stand rendered pink with its vendor (specular-setup) material; levels use the URP
        /// metallic copies from Art/Materials/Props instead.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void Level_UsesNoBlueOliveVendorMaterial(int n)
        {
            var vendor = LoadLevel(n).prefab.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials.Where(m => m != null && AssetDatabase.GetAssetPath(m).StartsWith("Assets/Blue Olive Studio")).Select(m => $"{r.name}: {m.name}"))
                .Distinct().ToArray();
            CollectionAssert.IsEmpty(vendor, $"level {n}");
        }

        [Test]
        public void Door_IsAStoneSlab_WithItsBlockingCollider()
        {
            var door = LoadLevel(1).prefab.GetComponentInChildren<Door>(true);
            var panel = door.panel;
            Assert.IsNotNull(panel.GetComponent<Collider>(), "the panel still blocks the doorway");
            Assert.AreEqual(Razef.Core.Layers.Obstacle, panel.gameObject.layer);
            Assert.IsFalse(panel.GetComponent<Renderer>().enabled, "greybox look hidden");
            Assert.IsNotNull(panel.Find("Slab"), "stone slab model slides with the panel");
        }

        [Test]
        public void Hud_ShowsTheWeaponIcon()
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try
            {
                var hud = root.GetComponent<GameUI>().hud;
                Assert.IsNotNull(hud.weaponIcon, "GDD §7.1: icon of the current weapon");
                Assert.IsTrue(hud.weaponIcon.preserveAspect);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>WebGL uses the Mobile quality level. With main-light shadows on, every lit draw failed there
        /// ("Mismatch between texture format and sampler type") and the game scene rendered black.</summary>
        [Test]
        public void WebGlQuality_HasNoMainLightShadows()
        {
            var mobile = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Mobile_RPAsset.asset"));
            Assert.IsFalse(mobile.FindProperty("m_MainLightShadowsSupported").boolValue);
        }

        [Test]
        public void EveryWeapon_HasAnIcon()
        {
            var config = LoadConfig();
            foreach (var w in config.armedWeapons.Append(config.fists))
                Assert.IsNotNull(w.icon, w.id);
        }
    }
}
