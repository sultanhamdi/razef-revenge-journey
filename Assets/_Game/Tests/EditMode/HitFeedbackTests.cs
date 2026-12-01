using NUnit.Framework;
using Razef.Editor;
using Razef.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-01 §3.1: where a hit came from (diamond on a ring round the crosshair, up = in front of the
    /// camera), how hard (red flash, camera shake), and a pulse when HP is low.</summary>
    public class HitFeedbackTests
    {
        static float Angle(Vector3 source, float yaw = 0f) => HitFeedbackMath.ScreenAngle(Vector3.zero, source, yaw).Value;

        [Test]
        public void ScreenAngle_FrontRightBehind()
        {
            Assert.AreEqual(0f, Angle(new Vector3(0, 0, 5)), 1e-3f, "in front: top");
            Assert.AreEqual(90f, Angle(new Vector3(5, 0, 0)), 1e-3f, "right");
            Assert.AreEqual(180f, Angle(new Vector3(0, 0, -5)), 1e-3f, "behind: bottom");
            Assert.AreEqual(0f, Angle(new Vector3(5, 0, 0), 90f), 1e-3f, "camera turned right: that source is now in front");
        }

        [Test]
        public void ScreenAngle_IgnoresPitchAndHeight() => Assert.AreEqual(90f, Angle(new Vector3(5, 3, 0)), 1e-3f);

        [Test]
        public void ScreenAngle_SourceOnThePlayer_IsNull() =>
            Assert.IsNull(HitFeedbackMath.ScreenAngle(Vector3.zero, new Vector3(0.05f, 1f, 0f), 0f));

        [Test]
        public void Intensity_ScalesWithDamage()
        {
            Assert.AreEqual(0.5f, HitFeedbackMath.Intensity(10f, 100f), 1e-4f);
            Assert.AreEqual(1f, HitFeedbackMath.Intensity(30f, 100f), 1e-4f);
            Assert.AreEqual(0f, HitFeedbackMath.Intensity(0f, 100f), 1e-4f);
        }

        [Test]
        public void LowHp_PulsesBelow30Percent()
        {
            for (float t = 0f; t < 1f; t += 0.1f) Assert.AreEqual(0f, HitFeedbackMath.LowHpAlpha(0.5f, t), 1e-4f);
            float min = 1f, max = 0f;
            for (float t = 0f; t < 1f; t += 0.05f)
            {
                float a = HitFeedbackMath.LowHpAlpha(0.2f, t);
                Assert.That(a, Is.InRange(0.15f - 1e-4f, 0.3f + 1e-4f));
                min = Mathf.Min(min, a); max = Mathf.Max(max, a);
            }
            Assert.Greater(max - min, 0.1f, "pulses");
        }

        [Test]
        public void Slot_ReusesNearbyDirection()
        {
            var angles = new[] { 10f, 200f, 0f, 0f };
            var life = new[] { 0.5f, 0.5f, 0f, 0f };
            Assert.AreEqual(0, HitFeedbackMath.SlotFor(25f, angles, life), "within 20° of a live slot");
            Assert.AreEqual(2, HitFeedbackMath.SlotFor(90f, angles, life), "a free slot");
            Assert.AreEqual(0, HitFeedbackMath.SlotFor(355f, angles, life), "wraps round 360");
        }

        [Test]
        public void GameUI_HasHitFeedback()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.PrefabPath);
            var view = prefab.GetComponent<GameUI>().hitFeedback;
            Assert.IsNotNull(view, "GameUI.hitFeedback");
            Assert.IsNotNull(view.vignette, "vignette");
            Assert.AreSame(UiTheme.Load().vignetteRed, view.vignette.sprite);
            Assert.IsFalse(view.vignette.raycastTarget, "never blocks clicks");
            Assert.AreEqual(4, view.indicators.Length);
            Assert.Less(view.transform.GetSiblingIndex(), prefab.GetComponent<GameUI>().hud.transform.GetSiblingIndex(), "the HUD draws on top");
        }
    }
}
