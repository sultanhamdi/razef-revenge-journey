using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.Player;
using Razef.Stats;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-08: over the shoulder, melee swings show as a trail that follows the weapon's tip, the hammer
    /// marks its area with a thin ground ring, and the greybox AttackFlash is gone.</summary>
    public class WeaponTrailTests
    {
        [Test]
        public void TipPoint_IsTheFarEndOfTheLongestAxis()
        {
            // A blade along +Z from the hand: the tip is its far end.
            AssertVec(new Vector3(0f, 0f, 1.2f), WeaponTrail.TipPoint(new Bounds(new Vector3(0f, 0f, 0.6f), new Vector3(0.1f, 0.2f, 1.2f))));
            // A hammer hanging down: the head is the low end.
            AssertVec(new Vector3(0f, -1.2f, 0f), WeaponTrail.TipPoint(new Bounds(new Vector3(0f, -0.5f, 0f), new Vector3(0.1f, 1.4f, 0.2f))));
        }

        [Test]
        public void Trail_ShinesOnlyDuringTheSwing()
        {
            // From 40% of the windup (no trail while the arm draws back) to 0.08 s after the impact.
            Assert.IsFalse(WeaponTrail.IsEmitting(0.03f, 0.12f), "drawing back");
            Assert.IsTrue(WeaponTrail.IsEmitting(0.05f, 0.12f), "swinging");
            Assert.IsTrue(WeaponTrail.IsEmitting(0.19f, 0.12f), "follow-through");
            Assert.IsFalse(WeaponTrail.IsEmitting(0.21f, 0.12f), "done");
            Assert.IsTrue(WeaponTrail.IsEmitting(0.40f, 0.35f), "hammer slam follow-through");
            Assert.IsFalse(WeaponTrail.IsEmitting(0.10f, 0.35f), "hammer raised");
        }

        [Test]
        public void GroundRing_PointsLieOnTheRadius()
        {
            var points = GroundRing.Points(3.5f, 48);
            Assert.AreEqual(48, points.Length);
            foreach (var p in points)
            {
                Assert.AreEqual(0f, p.y, 1e-5f);
                Assert.AreEqual(3.5f, new Vector2(p.x, p.z).magnitude, 1e-4f);
            }
        }

        /// <summary>A steel-grey sword lifted toward white drew a white trail, lost against a white dummy and a light floor:
        /// the trail keeps the weapon's hue but is always bright and coloured.</summary>
        [Test]
        public void TrailTint_IsBrightAndColoured()
        {
            foreach (var id in new[] { "fists", "sword", "spear", "hammer" })
            {
                Color.RGBToHSV(PlayerWeaponVisual.TrailTint(LoadWeapon(id).color), out float h, out float sat, out float v);
                Assert.GreaterOrEqual(sat, 0.45f - 1e-4f, id + " saturation");
                Assert.AreEqual(1f, v, 1e-4f, id + " brightness");
                Color.RGBToHSV(LoadWeapon(id).color, out float h0, out _, out _);
                Assert.AreEqual(h0, h, 1e-3f, id + " keeps the weapon's hue");
            }
        }

        [TestCase(4.5f, 1.0f, 0.7778f)]
        [TestCase(7.875f, 1.0f, 1.5278f)]
        [TestCase(1.0f, 2.0f, 0.2f)]
        public void SpearBeam_EndsAtTheRange(float range, float tipForward, float expected) =>
            Assert.AreEqual(expected, PlayerWeaponVisual.SpearReachScale(range, tipForward), 1e-3f);

        [Test]
        public void SwordAndFists_UseTrailsNotFlatVfx()
        {
            Assert.IsNull(LoadWeapon("sword").attackVfxPrefab, "sword: the trail replaces the flat slash");
            Assert.IsNull(LoadWeapon("fists").attackVfxPrefab, "fists: the trail replaces the claw swipe");
            Assert.IsNotNull(LoadWeapon("spear").attackVfxPrefab, "spear keeps its thrust beam");
            Assert.IsNotNull(LoadWeapon("hammer").attackVfxPrefab, "hammer keeps its ground hit");
        }

        [Test]
        public void AttackFlash_IsGone()
        {
            Assert.IsNull(typeof(PlayerCombat).Assembly.GetType("Razef.Combat.AttackFlash"), "greybox AttackFlash class");
            Assert.IsNull(typeof(PlayerCombat).GetField("flashMaterial"), "PlayerCombat.flashMaterial");
        }

        [Test]
        public void Player_TrailMaterialIsSolidUrp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath);
            var material = prefab.GetComponent<PlayerWeaponVisual>().TrailMaterial;
            Assert.IsNotNull(material, "trail material on the prefab (no Shader.Find in builds)");
            StringAssert.StartsWith("Universal Render Pipeline/", material.shader.name);
            // A soft-dot texture stretched along a trail leaves only a faint blob; the streak is a solid colour.
            Assert.IsNull(material.GetTexture("_BaseMap"), "no texture");
            // Alpha blend, so a light streak still shows on a light floor.
            Assert.AreEqual((int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, (int)material.GetFloat("_DstBlend"), "alpha blend");
        }

        /// <summary>Step 1 fixed M_VFX_Additive by hand (premultiply without its keyword drew squares); the builder must
        /// make the same additive material, or a rebuild brings the squares back.</summary>
        [Test]
        public void VfxBuilder_AdditiveMaterialIsTrulyAdditive()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(VFXBuilder.VfxMatDir + "/M_VFX_Additive.mat");
            var copy = new Material(material);
            try
            {
                VFXBuilder.SetBlend(copy, additive: true);
                Assert.AreEqual(2f, copy.GetFloat("_Blend"), "URP Additive");
                Assert.AreEqual((int)UnityEngine.Rendering.BlendMode.One, (int)copy.GetFloat("_DstBlend"));
                Assert.IsFalse(copy.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [TestCase("fists", true, true)]
        [TestCase("sword", true, false)]
        [TestCase("spear", true, false)]
        [TestCase("hammer", true, false)]
        [TestCase("bow", false, false)]
        [TestCase("staff", false, false)]
        public void MeleeWeapons_HaveTrailsAtTheirTips(string id, bool main, bool off)
        {
            var go = new GameObject("Player_Test");
            try
            {
                var combat = go.AddComponent<PlayerCombat>();
                var visual = go.AddComponent<PlayerWeaponVisual>();
                visual.Init();
                combat.Initialize(new Razef.Progression.PlayerBuild(LoadWeapon(id)));
                Assert.AreEqual(main, TrailOn(visual.CurrentMainVisual), id + " main hand");
                Assert.AreEqual(off, TrailOn(visual.CurrentOffVisual), id + " off hand");
                if (main)
                {
                    var trail = visual.CurrentMainVisual.GetComponentInChildren<TrailRenderer>();
                    Assert.IsFalse(trail.emitting, "dark until a swing");
                    Assert.Greater(Vector3.Distance(trail.transform.position, visual.MainHandMount.position), id == "fists" ? 0f : 0.4f,
                        "at the tip, not the hand");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Review I2: the weapons are rotated in the hand (sword/spear 65°, hammer 35°), so a box in the hand's
        /// space put the tip beside the blade. The tip must lie on the weapon's own long axis.</summary>
        [TestCase("sword")]
        [TestCase("spear")]
        [TestCase("hammer")]
        public void TrailTip_LiesOnTheWeaponsLongAxis(string id)
        {
            var go = new GameObject("Player_Test");
            try
            {
                var combat = go.AddComponent<PlayerCombat>();
                var visual = go.AddComponent<PlayerWeaponVisual>();
                visual.Init();
                combat.Initialize(new Razef.Progression.PlayerBuild(LoadWeapon(id)));
                var model = visual.CurrentMainVisual.transform;
                var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                Vector3 e = mesh.extents;
                Vector3 axis = e.x >= e.y && e.x >= e.z ? Vector3.right : e.y >= e.z ? Vector3.up : Vector3.forward;
                // The long axis through the mesh centre, in world space.
                var meshT = model.GetComponentInChildren<MeshFilter>().transform;
                Vector3 c = meshT.TransformPoint(mesh.center), dir = meshT.TransformDirection(axis).normalized;
                Vector3 tip = visual.CurrentMainVisual.GetComponentInChildren<WeaponTrail>().transform.position;
                float offAxis = Vector3.Cross(tip - c, dir).magnitude;
                Assert.Less(offAxis, 0.05f, id + ": tip distance from the weapon's long axis (m)");
                Assert.Greater(Vector3.Distance(tip, visual.MainHandMount.position), Vector3.Distance(c, visual.MainHandMount.position),
                    id + ": the far end from the grip");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void DualWield_LightsBothSwords()
        {
            var go = new GameObject("Player_Test");
            try
            {
                var combat = go.AddComponent<PlayerCombat>();
                var visual = go.AddComponent<PlayerWeaponVisual>();
                visual.Init();
                var build = new Razef.Progression.PlayerBuild(LoadWeapon("sword"));
                build.AddBuff(LoadBuff("dual_wield"));
                combat.Initialize(build);
                Assert.IsTrue(TrailOn(visual.CurrentOffVisual), "second sword");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(false, 3.5f)]
        [TestCase(true, 7.0f)]
        public void HammerSlam_SmallBurstAtTheHead_AndRingAtTheAoeRadius(bool earthquake, float radius)
        {
            var go = new GameObject("Player_Test");
            try
            {
                var combat = go.AddComponent<PlayerCombat>();
                var visual = go.AddComponent<PlayerWeaponVisual>();
                visual.Init();
                var build = new Razef.Progression.PlayerBuild(LoadWeapon("hammer"));
                if (earthquake) build.AddBuff(LoadBuff("earthquake"));
                combat.Initialize(build);

                visual.OnAttackExecuted(AttackType.Radial, 1.5f);

                var ring = Object.FindObjectsByType<GroundRing>().Single();
                Assert.AreEqual(radius, ring.Radius, 1e-3f, "ring marks the AoE");
                Assert.Less(Vector3.Distance(ring.transform.position, go.transform.position + Vector3.up * 0.05f), 1e-3f, "ring around the player");
                var burst = GameObject.Find(LoadWeapon("hammer").attackVfxPrefab.name + "(Clone)");
                Assert.IsNotNull(burst, "ground hit");
                Assert.LessOrEqual(burst.transform.localScale.x, 1f, "burst no longer covers the screen");
                Assert.AreEqual(go.transform.position.y + 0.05f, burst.transform.position.y, 1e-3f, "on the floor");
                var head = visual.CurrentMainVisual.GetComponentInChildren<WeaponTrail>().transform.position;
                Assert.Less(Vector2.Distance(new Vector2(head.x, head.z), new Vector2(burst.transform.position.x, burst.transform.position.z)), 1e-3f,
                    "under the hammer head");
            }
            finally
            {
                foreach (var ring in Object.FindObjectsByType<GroundRing>()) Object.DestroyImmediate(ring.gameObject);
                var burst = GameObject.Find(LoadWeapon("hammer").attackVfxPrefab.name + "(Clone)");
                if (burst != null) Object.DestroyImmediate(burst);
                Object.DestroyImmediate(go);
            }
        }

        static bool TrailOn(GameObject visual) =>
            visual != null && visual.GetComponentInChildren<WeaponTrail>() != null && visual.GetComponentInChildren<TrailRenderer>() != null;

        static void AssertVec(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 1e-4f, $"{expected} vs {actual}");
    }
}
