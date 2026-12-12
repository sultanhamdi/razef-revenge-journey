using System.Reflection;
using NUnit.Framework;
using Razef.Combat;
using Razef.Core;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>The player's arrows and orbs fly along the crosshair in 3D; enemy bolts stay level as before.</summary>
    public class ProjectileTests
    {
        static Vector3 LaunchedForward(Vector3 dir, bool keepPitch)
        {
            var go = new GameObject("ProjectileUnderTest");
            try
            {
                var p = go.AddComponent<Projectile>();
                p.Launch(Vector3.zero, dir, new ProjectileSpec { Team = Team.Player, Speed = 10f, MaxDistance = 10f, KeepPitch = keepPitch });
                return go.transform.forward;
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PlayerShot_KeepsItsPitch()
        {
            var f = LaunchedForward(new Vector3(0f, 0.6f, 0.8f), keepPitch: true);
            Assert.AreEqual(0.6f, f.y, 1e-4f);
            Assert.AreEqual(0.8f, f.z, 1e-4f);
        }

        /// <summary>Floors (Default layer) stop a shot; the steep sides of Default props don't, as before.</summary>
        [TestCase(0f, 1f, 0f, true)]       // flat floor
        [TestCase(0f, 0.8f, 0.6f, true)]   // ramp ~37°
        [TestCase(0f, 0.5f, 0.866f, false)] // 60° slope: a side, not ground
        [TestCase(1f, 0f, 0f, false)]      // vertical side of a prop
        [TestCase(0f, -1f, 0f, false)]     // underside
        public void GroundSurface_StopsAShot(float x, float y, float z, bool stops) =>
            Assert.AreEqual(stops, Projectile.IsGround(new Vector3(x, y, z)));

        [Test]
        public void EnemyShot_StaysLevel()
        {
            var f = LaunchedForward(new Vector3(0f, 0.6f, 0.8f), keepPitch: false);
            Assert.AreEqual(0f, f.y, 1e-4f);
            Assert.AreEqual(1f, f.z, 1e-4f);
        }

        [Test]
        public void ProjectileBlocksTheDungeonFloor()
        {
            var go = new GameObject("ProjectileUnderTest");
            try
            {
                var projectile = go.AddComponent<Projectile>();
                projectile.Launch(Vector3.zero, Vector3.forward, new ProjectileSpec { Team = Team.Player });
                var mask = (int)typeof(Projectile)
                    .GetField("blockMask", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(projectile);
                Assert.AreNotEqual(0, mask & Layers.Mask(Layers.Default), "floor colliders block shots");
                Assert.AreNotEqual(0, mask & Layers.Mask(Layers.Obstacle), "walls and props block shots");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void MagicStaffProjectile_LightsItsPathWhileFlying()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Projectiles/MagicOrbProjectile.prefab");
            Assert.IsNotNull(prefab);
            var projectileObject = Object.Instantiate(prefab);
            try
            {
                var projectile = projectileObject.GetComponent<Projectile>();
                Assert.IsTrue(projectile.illuminateWhileFlying);
                projectile.Launch(Vector3.zero, Vector3.forward, new ProjectileSpec
                {
                    Team = Team.Player,
                    Speed = 10f,
                    MaxDistance = 10f,
                });
                var flightLight = projectile.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(flightLight);
                Assert.IsTrue(flightLight.enabled);
                Assert.Greater(flightLight.range, 0f);
                Assert.Greater(flightLight.intensity, 0f);
            }
            finally { Object.DestroyImmediate(projectileObject); }
        }
    }
}
