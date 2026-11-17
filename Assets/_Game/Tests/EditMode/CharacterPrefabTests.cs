using System.Linq;
using NUnit.Framework;
using Razef.AI;
using Razef.Characters;
using Razef.Editor;
using Razef.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>GDD §6: the final release has no Unity primitives, and every character is an animated model.</summary>
    public class CharacterPrefabTests
    {
        static GameObject PrefabOf(string id) =>
            id == "player" ? AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath) : LoadEnemy(id).prefab;

        static bool IsBuiltinPrimitive(Mesh mesh) =>
            mesh != null && AssetDatabase.GetAssetPath(mesh) == "Library/unity default resources" &&
            new[] { "Cube", "Capsule", "Sphere", "Cylinder", "Quad", "Plane" }.Contains(mesh.name);

        [TestCase("player")] [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Character_HasNoPrimitives(string id)
        {
            var prefab = PrefabOf(id);
            foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                Assert.IsFalse(IsBuiltinPrimitive(f.sharedMesh), $"{id}: {f.name} is a {f.sharedMesh.name}");
        }

        static BlendTree LocomotionOf(string id)
        {
            var controller = (AnimatorController)PrefabOf(id).GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            var state = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Locomotion").state;
            return (BlendTree)state.motion;
        }

        /// <summary>Spec 2026-11-17 §3.4: the player always faces the camera, so it walks backward and sideways too.</summary>
        [Test]
        public void Player_LocomotionIs2DWithStrafes()
        {
            var controller = (AnimatorController)PrefabOf("player").GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            foreach (var p in new[] { "MoveX", "MoveZ" })
                Assert.IsTrue(controller.parameters.Any(x => x.name == p && x.type == AnimatorControllerParameterType.Float), $"parameter {p}");
            var tree = LocomotionOf("player");
            Assert.AreEqual(BlendTreeType.SimpleDirectional2D, tree.blendType);
            Assert.AreEqual("MoveX", tree.blendParameter);
            Assert.AreEqual("MoveZ", tree.blendParameterY);
            Assert.AreEqual(5, tree.children.Length);
            var clips = tree.children.Select(c => c.motion != null ? c.motion.name : "").ToArray();
            foreach (var clip in new[] { "BattleWalkBack", "BattleWalkLeft", "BattleWalkRight" })
                Assert.IsTrue(clips.Any(c => c.Contains(clip)), $"clip {clip} in [{string.Join(", ", clips)}]");
        }

        [TestCase("vanguard")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Enemies_KeepSpeedBlend(string id)
        {
            var tree = LocomotionOf(id);
            Assert.AreEqual(BlendTreeType.Simple1D, tree.blendType, id);
            Assert.AreEqual("Speed", tree.blendParameter, id);
            var controller = (AnimatorController)PrefabOf(id).GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            Assert.IsFalse(controller.parameters.Any(x => x.name == "MoveX"), id);
        }

        [TestCase("player")] [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Character_IsAnimatedUrpModel(string id)
        {
            var prefab = PrefabOf(id);
            var anim = prefab.GetComponent<CharacterAnimator>();
            Assert.IsNotNull(anim, $"{id}: CharacterAnimator");
            Assert.IsNotNull(anim.animator, $"{id}: animator");
            Assert.AreNotSame(prefab, anim.animator.gameObject, $"{id}: the animator sits on the model child, so a corpse can detach");
            Assert.IsFalse(anim.animator.applyRootMotion, $"{id}: no root motion (CharacterController/NavMeshAgent move the root)");

            var controller = anim.animator.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(controller, $"{id}: controller");
            foreach (var p in new[] { "Speed", "Attack", "AttackIndex", "AttackSpeed", "Hit", "Dead" })
                Assert.IsTrue(controller.parameters.Any(x => x.name == p), $"{id}: parameter {p}");
            Assert.IsTrue(controller.animationClips.All(c => c != null), $"{id}: every state has a clip");
            Assert.AreEqual(anim.attackClipLengths.Length, controller.layers[0].stateMachine.states.Count(s => s.state.name.StartsWith("Attack")), $"{id}: one length per attack state");

            var skins = anim.animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.IsNotEmpty(skins, $"{id}: skinned meshes");
            foreach (var m in skins.SelectMany(s => s.sharedMaterials))
            {
                Assert.IsNotNull(m, $"{id}: material");
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, $"{id}: {m.name}");
                Assert.IsNotNull(m.GetTexture("_BaseMap"), $"{id}: {m.name} texture");
                Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"), $"{id}: {m.name} emission (attack telegraph)");
            }
        }

        [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Enemy_TelegraphsOnTheModel(string id)
        {
            var attack = PrefabOf(id).GetComponent<EnemyAttack>();
            Assert.IsNotEmpty(attack.bodies, id);
            Assert.IsTrue(attack.bodies.All(r => r is SkinnedMeshRenderer), id);
        }

        [Test]
        public void Elite_IsRedderThanVanguard()
        {
            Color Tint(string id) => PrefabOf(id).GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.GetColor("_BaseColor");
            var plain = Tint("vanguard");
            var elite = Tint("vanguard_elite");
            Assert.Greater(elite.r - elite.g, plain.r - plain.g + 0.2f);
        }

        [Test]
        public void Player_HoldsWeaponsInItsHands()
        {
            var prefab = PrefabOf("player");
            var visual = prefab.GetComponent<PlayerWeaponVisual>();
            var animator = prefab.GetComponent<CharacterAnimator>().animator;
            Assert.IsTrue(visual.MainHandMount.IsChildOf(animator.GetBoneTransform(HumanBodyBones.RightHand)), "main hand");
            Assert.IsTrue(visual.OffHandMount.IsChildOf(animator.GetBoneTransform(HumanBodyBones.LeftHand)), "off hand");
            Assert.IsFalse(visual.proceduralMotion, "the attack animation moves the weapon, not the procedural swing");
        }

        [TestCase(1.0f, 0.5f, 2.0f)]
        [TestCase(2.0f, 0.4f, 3.0f)]
        [TestCase(0.5f, 2.0f, 0.5f)]
        public void AttackSpeed_FitsTheClipToTheAttack(float clip, float duration, float expected) =>
            Assert.AreEqual(expected, CharacterAnimator.SpeedToFit(clip, duration), 1e-4f);

        [Test]
        public void Corpse_DetachesAndPlaysDeath()
        {
            var root = Object.Instantiate(PrefabOf("vanguard")); // a plain instance, as LevelManager spawns enemies
            GameObject corpse = null;
            try
            {
                var anim = root.GetComponent<CharacterAnimator>();
                var model = anim.animator.gameObject;
                corpse = anim.LeaveCorpse();
                Assert.AreSame(model, corpse);
                Assert.IsNull(corpse.transform.parent, "detached from the enemy that is about to be destroyed");
                Assert.IsNotNull(corpse.GetComponent<Corpse>());
                Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, anim.animator.updateMode, "keeps dying while the end screen pauses");
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (corpse != null) Object.DestroyImmediate(corpse);
            }
        }
    }
}
