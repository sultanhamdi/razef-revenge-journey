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

        /// <summary>Spec 2026-11-17 §3.4: the player always faces the camera, so it runs backward and sideways too: idle plus
        /// eight runs, one per compass direction, and MoveRate scales the whole state with the actual speed.</summary>
        [Test]
        public void Player_LocomotionRunsInEightDirections()
        {
            var controller = (AnimatorController)PrefabOf("player").GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            foreach (var p in new[] { "MoveX", "MoveZ", "MoveRate" })
                Assert.IsTrue(controller.parameters.Any(x => x.name == p && x.type == AnimatorControllerParameterType.Float), $"parameter {p}");
            Assert.AreEqual(1f, controller.parameters.Single(x => x.name == "MoveRate").defaultFloat, "MoveRate starts at 1");
            var state = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Locomotion").state;
            Assert.IsTrue(state.speedParameterActive, "Locomotion speed follows a parameter");
            Assert.AreEqual("MoveRate", state.speedParameter);

            var tree = LocomotionOf("player");
            Assert.AreEqual(BlendTreeType.SimpleDirectional2D, tree.blendType);
            Assert.AreEqual("MoveX", tree.blendParameter);
            Assert.AreEqual("MoveZ", tree.blendParameterY);
            Assert.AreEqual(9, tree.children.Length, "idle + 8 directions");
            Assert.AreEqual(Vector2.zero, tree.children[0].position, "idle in the centre");
            var clips = tree.children.Select(c => c.motion != null ? c.motion.name : "").ToArray();
            Assert.IsFalse(clips.Any(c => c.Contains("BattleWalk")), $"the 0.4–0.75 m/s battle walks slid at run speed: [{string.Join(", ", clips)}]");
            for (int i = 0; i < 8; i++)
            {
                float compass = i * 45f;
                var nominal = new Vector2(Mathf.Sin(compass * Mathf.Deg2Rad), Mathf.Cos(compass * Mathf.Deg2Rad));
                Assert.IsTrue(tree.children.Skip(1).Any(c => Vector2.Angle(c.position, nominal) < 20f),
                    $"a run toward {compass}° in [{string.Join(", ", tree.children.Skip(1).Select(c => c.position))}]");
            }
        }

        /// <summary>No foot sliding: each run's planted feet carry the body at the player's base Move Speed (MoveRate 1)
        /// in the direction it sits at in the blend.</summary>
        [Test]
        public void Player_RunClipsCarryTheBodyAtMoveSpeed()
        {
            var player = Object.Instantiate(PrefabOf("player"));
            try
            {
                var driver = player.GetComponent<CharacterAnimator>();
                Assert.AreEqual(Razef.Stats.PlayerBase.MoveSpeed, driver.runSpeed, "clips are timed to the base Move Speed");
                foreach (var child in LocomotionOf("player").children.Skip(1))
                {
                    var gait = FootSpeed.Measure(driver.animator, player.transform, (AnimationClip)child.motion);
                    var carried = new Vector2(gait.Velocity.x, gait.Velocity.z) * child.timeScale;
                    Assert.AreEqual(driver.runSpeed, carried.magnitude, 0.1f * driver.runSpeed, $"{child.motion.name} ×{child.timeScale:0.00} speed");
                    Assert.Less(Vector2.Angle(carried, child.position), 5f, $"{child.motion.name} ×{child.timeScale:0.00} direction");
                }
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void MoveBlend_IsTheDirection_ShortenedOnlyBelowFullBlendSpeed()
        {
            var side = CharacterAnimator.MoveBlend(new Vector3(-5f, 0.3f, 0f));
            Assert.AreEqual(-1f, side.x, 1e-4f, "full left at run speed (height ignored)");
            Assert.AreEqual(0f, side.y, 1e-4f);
            Assert.AreEqual(0.5f, CharacterAnimator.MoveBlend(new Vector3(0f, 0f, 0.5f)).y, 1e-4f, "half way to the run at 0.5 m/s");
            Assert.AreEqual(Vector2.zero, CharacterAnimator.MoveBlend(Vector3.zero));
        }

        [TestCase(5f, 1f)]       // base Move Speed
        [TestCase(4f, 0.8f)]     // hammer, Move -20%
        [TestCase(7.475f, 1.495f)] // bow + Agility Draw, the fastest
        [TestCase(2.85f, 0.57f)] // spear + Phalanx Stance, the slowest
        [TestCase(20f, 1.6f)]    // dodge: capped
        [TestCase(0f, 1f)]       // standing: the idle plays at normal speed
        public void MoveRate_MatchesTheFeetToTheSpeed(float speed, float expected) =>
            Assert.AreEqual(expected, CharacterAnimator.MoveRate(speed, 5f), 1e-3f);

        [TestCase("vanguard")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Enemies_KeepSpeedBlend(string id)
        {
            var tree = LocomotionOf(id);
            Assert.AreEqual(BlendTreeType.Simple1D, tree.blendType, id);
            Assert.AreEqual("Speed", tree.blendParameter, id);
            var controller = (AnimatorController)PrefabOf(id).GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            Assert.IsFalse(controller.parameters.Any(x => x.name == "MoveX"), id);
            Assert.AreEqual(1, controller.layers.Length, $"{id}: one full-body layer");
            Assert.IsNull(PrefabOf(id).GetComponentInChildren<AimLook>(), $"{id}: only the player looks along the camera");
            Assert.IsFalse(controller.parameters.Any(x => x.name == "Grounded"), $"{id}: only the player jumps");
        }

        /// <summary>Spec 2026-11-19 §3.5: the player leaves the run for Airborne (rising/falling jump pose), lands through
        /// Land, and dodges in a Dodge pose with its feet off the floor.</summary>
        [Test]
        public void Player_JumpsLandsAndDodges()
        {
            var controller = (AnimatorController)PrefabOf("player").GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            Assert.IsTrue(controller.parameters.Any(x => x.name == "Grounded" && x.type == AnimatorControllerParameterType.Bool && x.defaultBool), "Grounded (true at start)");
            Assert.IsTrue(controller.parameters.Any(x => x.name == "VerticalSpeed" && x.type == AnimatorControllerParameterType.Float), "VerticalSpeed");
            Assert.IsTrue(controller.parameters.Any(x => x.name == "Dodging" && x.type == AnimatorControllerParameterType.Bool), "Dodging");

            var sm = controller.layers[0].stateMachine;
            AnimatorState State(string name) => sm.states.Select(s => s.state).SingleOrDefault(s => s.name == name);
            foreach (var name in new[] { "Airborne", "Land", "Dodge" }) Assert.IsNotNull(State(name), name);
            bool Has(AnimatorStateTransition t, string param, AnimatorConditionMode mode) => t.conditions.Any(c => c.parameter == param && c.mode == mode);

            Assert.IsTrue(State("Locomotion").transitions.Any(t => t.destinationState == State("Airborne") && Has(t, "Grounded", AnimatorConditionMode.IfNot)), "run → air");
            Assert.IsTrue(State("Airborne").transitions.Any(t => t.destinationState == State("Land") && Has(t, "Grounded", AnimatorConditionMode.If)), "air → land");
            Assert.IsTrue(sm.anyStateTransitions.Any(t => t.destinationState == State("Dodge") && Has(t, "Dodging", AnimatorConditionMode.If) && !t.canTransitionToSelf), "any → dodge");
            Assert.IsTrue(State("Dodge").transitions.Any(t => Has(t, "Dodging", AnimatorConditionMode.IfNot)), "dodge ends");
            Assert.IsInstanceOf<BlendTree>(State("Airborne").motion, "rising/falling blend");
        }

        /// <summary>Walking down a floor seam leaves the ground for a frame: that must not flash the jump pose.</summary>
        [Test]
        public void ShowAirborne_IgnoresAOneFrameStep()
        {
            Assert.IsFalse(CharacterAnimator.ShowAirborne(false, -2f, 0.02f, false), "one frame off a step");
            Assert.IsTrue(CharacterAnimator.ShowAirborne(false, 6f, 0.02f, false), "just jumped");
            Assert.IsTrue(CharacterAnimator.ShowAirborne(false, -5f, 0.15f, false), "falling");
            Assert.IsFalse(CharacterAnimator.ShowAirborne(true, 0f, 0f, false), "on the ground");
            Assert.IsFalse(CharacterAnimator.ShowAirborne(false, -1.5f, 0.18f, true), "the ground dodge's small hop is not a jump (no Dodge→Airborne→Land blip)");
        }

        /// <summary>The player keeps running while it swings, shoots or flinches: Attack and Hit play on an upper-body layer
        /// whose mask leaves the legs to the run; dying stays full body.</summary>
        [Test]
        public void Player_AttacksAndHitsPlayOnTheUpperBody()
        {
            var controller = (AnimatorController)PrefabOf("player").GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            Assert.AreEqual(2, controller.layers.Length, "base + upper body");
            var upper = controller.layers[1];
            Assert.AreEqual("UpperBody", upper.name);
            Assert.AreEqual(AnimatorLayerBlendingMode.Override, upper.blendingMode);
            Assert.AreEqual(1f, upper.defaultWeight);
            Assert.IsNotNull(upper.avatarMask, "mask");
            foreach (var part in new[] { AvatarMaskBodyPart.LeftLeg, AvatarMaskBodyPart.RightLeg, AvatarMaskBodyPart.Root, AvatarMaskBodyPart.LeftFootIK, AvatarMaskBodyPart.RightFootIK })
                Assert.IsFalse(upper.avatarMask.GetHumanoidBodyPartActive(part), $"{part} stays with the run");
            foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm })
                Assert.IsTrue(upper.avatarMask.GetHumanoidBodyPartActive(part), $"{part} attacks");

            string[] Names(AnimatorStateMachine m) => m.states.Select(s => s.state.name).ToArray();
            var top = Names(upper.stateMachine);
            Assert.AreEqual("Empty", upper.stateMachine.defaultState.name, "rests empty: the run shows through");
            Assert.IsNull(upper.stateMachine.defaultState.motion);
            CollectionAssert.IsSupersetOf(top, new[] { "Attack0", "Attack1", "Hit" });
            var bottom = Names(controller.layers[0].stateMachine);
            CollectionAssert.IsSupersetOf(bottom, new[] { "Locomotion", "Die" });
            Assert.IsFalse(bottom.Any(n => n.StartsWith("Attack") || n == "Hit"), $"base layer: [{string.Join(", ", bottom)}]");
            Assert.IsTrue(upper.stateMachine.anyStateTransitions.Any(t => t.destinationState.name == "Empty" && t.conditions.Any(c => c.parameter == "Dead")),
                "dying lets go of an attack in progress");
        }

        /// <summary>Spec 2026-12-11 §2: the guard rises from rest on Blocking, holds in a loop, plays a caught hit,
        /// and goes back to rest when Blocking is let go; all on the upper body, so the legs keep walking.</summary>
        [Test]
        public void Player_BlocksOnTheUpperBody()
        {
            var controller = (AnimatorController)PrefabOf("player").GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
            Assert.IsTrue(controller.parameters.Any(p => p.name == "Blocking" && p.type == AnimatorControllerParameterType.Bool), "Blocking");
            Assert.IsTrue(controller.parameters.Any(p => p.name == "BlockHit" && p.type == AnimatorControllerParameterType.Trigger), "BlockHit");
            var machine = controller.layers[1].stateMachine;
            AnimatorState State(string name) => machine.states.Select(s => s.state).First(s => s.name == name);
            var rest = machine.defaultState;
            var start = State("BlockStart");
            var hold = State("BlockHold");
            var caught = State("BlockHit");
            Assert.AreEqual("DefendStart", start.motion.name);
            Assert.AreEqual("DefendMaintain", hold.motion.name);
            Assert.IsTrue(((AnimationClip)hold.motion).isLooping, "the guard holds");
            Assert.AreEqual("DefendHit", caught.motion.name);
            Assert.IsTrue(rest.transitions.Any(t => t.destinationState == start && t.conditions.Any(c => c.parameter == "Blocking")), "raise from rest");
            Assert.IsTrue(hold.transitions.Any(t => t.destinationState == caught && t.conditions.Any(c => c.parameter == "BlockHit")), "caught hit");
            foreach (var s in new[] { start, hold, caught })
                Assert.IsTrue(s.transitions.Any(t => t.destinationState == rest && t.conditions.Any(c => c.parameter == "Blocking" && c.mode == AnimatorConditionMode.IfNot)), $"{s.name} lowers");
            Assert.IsFalse(machine.anyStateTransitions.Any(t => t.conditions.Any(c => c.parameter == "Blocking")), "no Any State: holding mustn't restart the raise");
        }

        [Test]
        public void Enemies_HaveNoBlockParameters()
        {
            foreach (var id in new[] { "vanguard", "shooter", "flanker" })
            {
                var controller = (AnimatorController)PrefabOf(id).GetComponent<CharacterAnimator>().animator.runtimeAnimatorController;
                Assert.IsFalse(controller.parameters.Any(p => p.name == "Blocking"), id);
            }
        }

        /// <summary>Spec 2026-12-06 §3.2: the clip reaches its impact frame exactly when the windup ends.</summary>
        [Test]
        public void SpeedToImpact_MatchesTheWindup()
        {
            Assert.AreEqual(2.333f, CharacterAnimator.SpeedToImpact(1f, 0.25f, 0.53f, 0.12f), 0.01f, "sword");
            Assert.AreEqual(1.828f, CharacterAnimator.SpeedToImpact(1.333f, 0f, 0.48f, 0.35f), 0.01f, "hammer");
            Assert.AreEqual(1.167f, CharacterAnimator.SpeedToImpact(0.667f, 0.55f, 0.90f, 0.2f), 0.01f, "spear");
        }

        [Test]
        public void SpeedToImpact_ClampsAndHandlesZero()
        {
            Assert.AreEqual(3f, CharacterAnimator.SpeedToImpact(1f, 0.25f, 0.53f, 0.05f), 1e-4f, "too short: capped, impact slightly late");
            Assert.AreEqual(3f, CharacterAnimator.SpeedToImpact(1f, 0.25f, 0.53f, 0f), 1e-4f, "no windup: no division by zero");
            Assert.AreEqual(0.5f, CharacterAnimator.SpeedToImpact(1f, 0.25f, 0.53f, 5f), 1e-4f, "too long: floor");
        }

        [Test]
        public void Player_HasThreeAttackClipsStartingAtTheirWindup()
        {
            var anim = PrefabOf("player").GetComponent<CharacterAnimator>();
            var controller = (AnimatorController)anim.animator.runtimeAnimatorController;
            var upper = controller.layers[1].stateMachine;
            string[] clips = { "Attack01", "Attack02Start", "Attack04" };
            float[] starts = { 0.25f, 0.55f, 0f };
            for (int i = 0; i < clips.Length; i++)
            {
                var state = upper.states.Select(s => s.state).FirstOrDefault(s => s.name == "Attack" + i);
                Assert.IsNotNull(state, "Attack" + i);
                Assert.AreEqual(clips[i], state.motion.name, "Attack" + i + " clip");
                var enter = upper.anyStateTransitions.Single(t => t.destinationState == state);
                Assert.AreEqual(starts[i], enter.offset, 1e-4f, "Attack" + i + " starts past its idle lead-in");
            }
            Assert.AreEqual(3, anim.attackClipLengths.Length);
            CollectionAssert.AreEqual(new[] { 0.25f, 0.55f, 0f }, anim.attackStart);
            CollectionAssert.AreEqual(new[] { 0.53f, 0.90f, 0.48f }, anim.attackImpact);
        }

        /// <summary>Enemies sync their attack clips to their windup impact frames via PlayAttackAt.</summary>
        [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")] [TestCase("dragon")]
        public void Enemy_AttacksHaveValidImpactTiming(string id)
        {
            var anim = PrefabOf(id).GetComponent<CharacterAnimator>();
            Assert.AreEqual(anim.attackClipLengths.Length, anim.attackStart.Length, id);
            Assert.AreEqual(anim.attackClipLengths.Length, anim.attackImpact.Length, id);
            for (int i = 0; i < anim.attackImpact.Length; i++)
            {
                Assert.GreaterOrEqual(anim.attackStart[i], 0f, $"{id}[{i}]");
                Assert.Greater(anim.attackImpact[i], anim.attackStart[i], $"{id}[{i}]");
                Assert.LessOrEqual(anim.attackImpact[i], 1f, $"{id}[{i}]");
            }
        }

        [Test]
        public void Player_ChestFollowsTheCamera()
        {
            var animator = PrefabOf("player").GetComponent<CharacterAnimator>().animator;
            var look = animator.GetComponent<AimLook>();
            Assert.IsNotNull(look, "AimLook on the model");
            Assert.AreEqual(1f, look.twistWeight, "the chest faces the camera");
        }

        /// <summary>The side run turns the hips ~68° right of the body's forward (+Z); thighs at ±X face straight ahead.</summary>
        [Test]
        public void HipYaw_IsMeasuredFromTheThighs()
        {
            Assert.AreEqual(0f, AimLook.HipYaw(new Vector3(-0.1f, 1f, 0f), new Vector3(0.1f, 1f, 0f), Vector3.forward), 1e-3f);
            var turned = Quaternion.Euler(0f, 68f, 0f);
            Assert.AreEqual(68f, AimLook.HipYaw(turned * new Vector3(-0.1f, 1f, 0f), turned * new Vector3(0.1f, 0.9f, 0f), Vector3.forward), 1e-3f,
                "+ = right, height ignored");
        }

        [Test]
        public void Twist_UndoesTheHipTurn_WithinItsLimit()
        {
            Assert.AreEqual(-68f, AimLook.TwistFor(68f, 1f, 80f), 1e-4f);
            Assert.AreEqual(34f, AimLook.TwistFor(-68f, 0.5f, 80f), 1e-4f);
            Assert.AreEqual(-80f, AimLook.TwistFor(120f, 1f, 80f), 1e-4f);
        }

        [Test]
        public void Lean_FollowsThePitch_WithinItsLimit()
        {
            var down30 = Quaternion.Euler(30f, 0f, 0f) * Vector3.forward;
            Assert.AreEqual(10.5f, AimLook.LeanFor(down30, 0.35f, 20f), 1e-3f, "looking down leans forward");
            Assert.AreEqual(-10.5f, AimLook.LeanFor(Quaternion.Euler(-30f, 0f, 0f) * Vector3.forward, 0.35f, 20f), 1e-3f, "looking up leans back");
            Assert.AreEqual(20f, AimLook.LeanFor(Vector3.down, 0.35f, 20f), 1e-3f, "capped");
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
            Assert.AreEqual(anim.attackClipLengths.Length, controller.layers.Sum(l => l.stateMachine.states.Count(s => s.state.name.StartsWith("Attack"))), $"{id}: one length per attack state");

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
        public void Enemy_HasAttackVfx_AndHitFlashRenderers(string id)
        {
            var prefab = PrefabOf(id);
            var attack = prefab.GetComponent<EnemyAttack>();
            Assert.IsNotEmpty(attack.bodies, id);
            Assert.IsTrue(attack.bodies.All(r => r is SkinnedMeshRenderer), id);

            var vfx = prefab.GetComponent<EnemyAttackVfx>();
            Assert.IsNotNull(vfx, $"{id}: EnemyAttackVfx");
            Assert.IsNotEmpty(vfx.chargeSockets, $"{id}: chargeSockets");
            Assert.IsTrue(vfx.chargeSockets.All(s => s != null), $"{id}: non-null chargeSockets");
            Assert.IsNotNull(vfx.glowMaterial, $"{id}: glowMaterial");
            if (id == "shooter")
            {
                Assert.IsNotNull(vfx.muzzleSocket, "shooter: StaffTip muzzleSocket");
                Assert.Greater(vfx.muzzleSocket.position.y, 2.0f, "shooter: StaffTip rests above head in Idle");
            }
            if (id == "dragon")
            {
                Assert.IsNotNull(vfx.muzzleSocket, "dragon: MouthTip");
                Assert.IsNotEmpty(vfx.secondarySockets, "dragon: wing sockets");
            }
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
