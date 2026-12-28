using System.Linq;
using NUnit.Framework;
using Razef.Core;
using Razef.Editor;
using Razef.Levels;
using Razef.PCG;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>The props the team modelled in Blender: the armillary sphere and the mana crystals.</summary>
    public class HandmadePropsTests
    {
        GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        static string[] Prefabs => HandmadePropBuilder.CrystalPaths
            .Append(HandmadePropBuilder.ArmillaryPath)
            .Append(HandmadePropBuilder.BrazierPath)
            .ToArray();

        [TestCaseSource(nameof(Prefabs))]
        public void Prefab_UsesOurOwnModelAndMaterials(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                StringAssert.StartsWith(HandmadePropBuilder.ModelDir, AssetDatabase.GetAssetPath(f.sharedMesh));
            foreach (var m in prefab.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials))
            {
                StringAssert.StartsWith("Assets/_Game/Art/Materials/Props/", AssetDatabase.GetAssetPath(m));
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
            }
        }

        /// <summary>Each ring's pivot pins are its farthest points, and must stay put in the ring outside while it turns.</summary>
        [Test]
        public void Armillary_RingsTurnAboutTheirPins()
        {
            go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HandmadePropBuilder.ArmillaryPath));
            var spin = go.GetComponent<ArmillarySpin>();
            Assert.AreEqual(3, spin.rings.Length);
            foreach (var r in spin.rings)
            {
                var far = r.ring.GetComponent<MeshFilter>().sharedMesh.vertices.OrderByDescending(v => v.sqrMagnitude).First();
                Assert.Greater(Mathf.Abs(Vector3.Dot(far.normalized, r.axis)), 0.99f, r.ring.name);
                var before = r.ring.localRotation;
                spin.Advance(1f);
                Assert.Greater(Quaternion.Angle(before, r.ring.localRotation), 5f, r.ring.name + " turns");
            }
            Assert.AreEqual(spin.rings[0].ring, spin.rings[1].ring.parent);
            Assert.AreEqual(spin.rings[1].ring, spin.rings[2].ring.parent);
        }

        [TestCase(12345)] [TestCase(804)] [TestCase(-52)] [TestCase(7)]
        public void Dungeon_PlacesThemClearOfTrapsDoorsAndTheAltar(int seed)
        {
            go = new GameObject("TestDungeonGenerator");
            var gen = go.AddComponent<DungeonGenerator>();
            Assert.IsTrue(gen.GenerateDungeon(TestData.LoadConfig().dungeonTheme, seed));
            Physics.SyncTransforms();
            var props = gen.transform.Find("GeneratedDungeon/HandmadeProps").Cast<Transform>().ToArray();

            var armillary = props.Single(p => p.GetComponent<ArmillarySpin>() != null);
            var safe = gen.RoomRoots.Single(r => r.levelIndex == 0);
            Assert.IsTrue(safe.roomBounds.Contains(armillary.position), "in the Safe Room");
            Assert.That(Vector3.Distance(armillary.position, safe.altarPoint.position), Is.InRange(2.5f, 5f), "beside the altar");
            Assert.Greater(Vector3.Distance(armillary.position, safe.playerSpawn.position), 2f);
            var view = (safe.altarPoint.position - safe.playerSpawn.position).normalized;
            Assert.Greater(Vector3.Cross(view, armillary.position - safe.altarPoint.position).magnitude, 1.4f, "not hidden behind the altar on entry");

            Assert.GreaterOrEqual(props.Count(p => p.name.StartsWith("KristalMana_Besar")), 1, "large crystals");
            Assert.GreaterOrEqual(props.Count(p => p.name.StartsWith("KristalMana_Sedang") || p.name.StartsWith("KristalMana_Kecil")), 1, "smaller crystals");
            var braziers = props.Where(p => p.name.StartsWith("TungkuApi")).ToArray();
            Assert.AreEqual(4, braziers.Length, "two pairs of braziers flanking Level 5 exit and Boss Arena entrance");
            var preBoss = gen.RoomRoots.Single(r => r.levelIndex == 5);
            var boss = gen.RoomRoots.Single(r => r.levelIndex == 6);
            Assert.AreEqual(2, braziers.Count(b => Vector3.Distance(b.position, preBoss.exitDoor.transform.position) <= 5.5f), "flanking Level 5 exit to boss");
            Assert.AreEqual(2, braziers.Count(b => Vector3.Distance(b.position, boss.entranceDoor.transform.position) <= 5.5f), "flanking Boss Arena entrance");

            var traps = gen.GetComponentsInChildren<DungeonTrap>(true).Select(t => t.GetComponent<BoxCollider>().bounds).ToArray();
            foreach (var p in props)
            {
                Assert.AreEqual(Layers.Obstacle, p.gameObject.layer, p.name);
                var b = p.GetComponent<BoxCollider>().bounds;
                Assert.AreEqual(0f, b.min.y, 0.03f, p.name + " stands on the floor");
                Assert.IsFalse(traps.Any(t => t.Intersects(b)), p.name + " overlaps a trap");
            }
        }
    }
}
