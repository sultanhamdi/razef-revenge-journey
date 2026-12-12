using System.Collections.Generic;
using System.Linq;
using Razef.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Character models for the player and enemies (design doc §17): URP copies of the vendor materials, one
    /// Animator Controller per character, and the model instance PrefabBuilder puts under each prefab. Vendor files are
    /// read, never changed (except loop flags on clips that must loop).</summary>
    public static class CharacterBuilder
    {
        const string MaterialDir = "Assets/_Game/Art/Materials/Characters";
        const string ControllerDir = "Assets/_Game/Art/Animators";
        const string Wizard = "Assets/WizardPolyArt";
        const string Lich = "Assets/Mini Legion Lich PBR HP Polyart";
        const string Goblin = "Assets/Goblins -characters with animations/Goblins -characters with animations/models";
        const string Giant = "Assets/Kevin Iglesias/Characters/Humanoid Giant";
        const string Dragons = "Assets/FourEvilDragonsHP";

        /// <summary>A clip inside a model file.</summary>
        struct Clip
        {
            public string File, Name;
            public Clip(string file, string name) { File = file; Name = name; }
        }

        class Art
        {
            public string Model;              // FBX or vendor prefab to instance
            public string Texture;            // base map for the URP material (null: copy the vendor materials)
            public Color Tint = Color.white;
            public float HeightScale = 1f;    // model height relative to the hitbox height
            public Clip Idle, Walk, Run, Hit, Die;
            /// <summary>Player only (spec 2026-11-19 §3.5): rising and falling jump poses, the landing, and the dodge pose.</summary>
            public Clip JumpUp, JumpAir, JumpEnd, DodgePose;
            /// <summary>Player only (spec 2026-12-11 §2): raising the guard, holding it, and a hit caught on it.</summary>
            public Clip DefendStart, DefendHold, DefendHit;
            /// <summary>Set for the player only: it faces the camera, so it also runs back and sideways (2D blend).</summary>
            public Move[] Moves;
            public Clip[] Attacks;
            /// <summary>Player only (spec 2026-12-06 §3.2): per attack clip, the normalized time it starts at (skipping
            /// the idle lead-in) and the time the hand or weapon reaches the target. Empty: start at 0, fit to the duration.</summary>
            public float[] AttackStart, AttackImpact;
        }

        /// <summary>One run clip of the player's camera-facing locomotion; its direction and timing are measured from its
        /// feet (<see cref="FootSpeed"/>). <see cref="Reverse"/> plays it backward: a forward run becomes a backpedal.</summary>
        struct Move
        {
            public Clip Clip;
            public bool Reverse;
            public Move(Clip clip, bool reverse = false) { Clip = clip; Reverse = reverse; }
        }

        static Clip W(string name) => new Clip($"{Wizard}/Animations/{name}.fbx", name);
        static Clip L(string file, string name) => new Clip($"{Lich}/Animations/Lich/{file}.fbx", name);
        static Clip G(string name) => new Clip($"{Goblin}/goblin.fbx", name);
        static Clip D(string file, string name) => new Clip($"{Dragons}/Animations/DragonTerrorBringer/{file}.fbx", name);
        static Clip K(string file) => new Clip($"{Giant}/Animations/{file}.fbx", "Giant@" + System.IO.Path.GetFileName(file).Replace("Giant@", ""));
        const string GiantRun = "Movement/Run/Giant@Run01 - ";

        static Art ArtFor(string id)
        {
            var golem = new Art
            {
                Model = $"{Giant}/Prefabs/URP/URP - Giant01 - Golem.prefab",
                HeightScale = 1.15f,
                Idle = K("Giant@Idle01"), Walk = K("Movement/Walk/Giant@Walk01 - Forward"), Run = K("Movement/Run/Giant@Run01 - Forward"),
                Attacks = new[] { K("Combat/Giant@UnarmedAttack01") },
                AttackStart = new[] { 0.10f }, AttackImpact = new[] { 0.55f },
                Hit = K("Combat/Giant@Damage01"),
                Die = L("Die", "die"), // the giant pack has no death; humanoid clips retarget
            };
            switch (id)
            {
                case "player":
                    return new Art
                    {
                        Model = $"{Wizard}/Mesh/PolyArtWizardMesh.fbx", Texture = $"{Wizard}/Textures/ForStandardShader/polyArtTex.png",
                        Idle = W("Idle01"), Walk = W("WalkForward"), Run = W("BattleRunForward"),
                        // The wizard pack only walks sideways and back (0.4–0.75 m/s); the humanoid giant's runs retarget.
                        Moves = new[]
                        {
                            new Move(W("BattleRunForward")), new Move(W("BattleRunForward"), reverse: true),
                            new Move(K(GiantRun + "Left")), new Move(K(GiantRun + "Right")),
                            new Move(K(GiantRun + "ForwardLeft")), new Move(K(GiantRun + "ForwardRight")),
                            new Move(K(GiantRun + "ForwardRight"), reverse: true), new Move(K(GiantRun + "ForwardLeft"), reverse: true),
                        },
                        // WeaponDefinition.attackAnimation: 0 slash (fists, sword), 1 thrust (spear, bow, staff), 2 ground slam (hammer).
                        Attacks = new[] { W("Attack01"), W("Attack02Start"), W("Attack04") },
                        AttackStart = new[] { 0.25f, 0.55f, 0f }, AttackImpact = new[] { 0.53f, 0.90f, 0.48f },
                        JumpUp = W("JumpUp"), JumpAir = W("JumpAir"), JumpEnd = W("JumpEnd"), DodgePose = W("JumpUp"),
                        Hit = W("GetHit"), Die = W("Die"),
                        DefendStart = W("DefendStart"), DefendHold = W("DefendMaintain"), DefendHit = W("DefendHit"),
                    };
                case "vanguard":
                    return golem;
                case "vanguard_elite":
                    golem.Tint = new Color(1f, 0.42f, 0.36f);
                    return golem;
                case "shooter":
                    return new Art
                    {
                        Model = $"{Lich}/Meshes/FreeLich.fbx", Texture = $"{Lich}/Textures/freeUV.png",
                        HeightScale = 0.85f, // its hood and shoulders measure tall: this keeps it a little under the golem
                        Idle = L("Idle", "idle"), Walk = L("Walk", "walk"), Run = L("Run", "run"),
                        Attacks = new[] { L("Attack01", "attack01") },
                        AttackStart = new[] { 0.0f }, AttackImpact = new[] { 0.50f },
                        Hit = L("GetHit", "GetHit"), Die = L("Die", "die"),
                    };
                case "dragon":
                    return new Art
                    {
                        Model = $"{Dragons}/Prefab/DragonTerrorBringer/Red.prefab", Texture = $"{Dragons}/Texture/DragonTerrorBringer/RedHP.png",
                        HeightScale = 1.75f, // its bounds include the raised wings: this makes the body about 5 m tall over the 5 m hitbox
                        Idle = D("idle01", "Idle01"), Walk = D("walk", "Walk"), Run = D("Run", "Run"),
                        // Index = AreaStrike.animIndex / BossTuning.roarAnimIndex: claw, breath, wing gust, phase-2 roar.
                        Attacks = new[] { D("AttackWingClaw", "Claw Attack"), D("Flame Attack", "Flame Attack"), D("Defend", "Defend"), D("scream", "Scream") },
                        AttackStart = new[] { 0.0f, 0.0f, 0.0f, 0.0f }, AttackImpact = new[] { 0.40f, 0.30f, 0.48f, 0.30f },
                        Hit = D("GetHit", "Get Hit"), Die = D("die", "Die"),
                    };
                case "flanker":
                    return new Art
                    {
                        Model = $"{Goblin}/prefab/goblin.prefab",
                        Idle = G("idle"), Walk = G("walk"), Run = G("run"),
                        // Attack0: overhead chop (side strike); Attack1: horizontal cross-slash (backstab).
                        Attacks = new[] { G("attack_1"), G("attack_2") },
                        AttackStart = new[] { 0.10f, 0.10f }, AttackImpact = new[] { 0.50f, 0.50f },
                        Hit = G("hit"), Die = G("dead"),
                    };
            }
            throw new System.ArgumentException("No character art for " + id);
        }

        /// <summary>Instances <paramref name="id"/>'s model as the "Model" child of <paramref name="root"/>, scaled to
        /// <paramref name="height"/>, and adds a <see cref="CharacterAnimator"/> to the root.</summary>
        public static CharacterAnimator AddModel(GameObject root, string id, float height, float runSpeed)
        {
            var art = ArtFor(id);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(art.Model);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

            var animator = model.GetComponent<Animator>();
            float natural = NaturalHeight(model, animator);
            model.transform.localScale = Vector3.one * (height * art.HeightScale / natural);

            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skin.sharedMaterials = skin.sharedMaterials.Select(m => Material(id, m, art)).ToArray();

            var attacks = art.Attacks.Select(LoadClip).ToArray();
            animator.runtimeAnimatorController = Controller(id, art, attacks, runSpeed, animator, root.transform);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var driver = root.AddComponent<CharacterAnimator>();
            driver.animator = animator;
            driver.runSpeed = runSpeed;
            driver.attackClipLengths = attacks.Select(c => c.length).ToArray();
            driver.attackStart = art.AttackStart ?? new float[0];
            driver.attackImpact = art.AttackImpact ?? new float[0];
            return driver;
        }

        /// <summary>Standing height in model units: humanoids measure to the top of the head bone, others use bounds.</summary>
        static float NaturalHeight(GameObject model, Animator animator)
        {
            float baseY = model.transform.position.y;
            if (animator != null && animator.isHuman)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) return (head.position.y - baseY) * 1.12f;
            }
            var bounds = new Bounds();
            bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any ? bounds.max.y - baseY : 1f;
        }

        /// <summary>URP Lit copy of <paramref name="vendor"/> (or of the art's texture), with emission enabled so
        /// EnemyAttack can light it up during a windup.</summary>
        const float RestingGlow = 0.005f;

        static Material Material(string id, Material vendor, Art art)
        {
            string name = art.Texture != null ? id : $"{id}_{(vendor != null ? vendor.name : "mat")}";
            string path = $"{MaterialDir}/M_Char_{Sanitize(name)}.mat";
            BuilderUtil.EnsureFolder(MaterialDir);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = mat == null;
            if (create) mat = new Material(shader);
            else mat.shader = shader;

            Texture tex = art.Texture != null ? LoadTexture(art.Texture) : vendor != null ? vendor.mainTexture : null;
            Color baseColor = art.Texture == null && vendor != null && vendor.HasProperty("_BaseColor") ? vendor.GetColor("_BaseColor") : Color.white;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", baseColor * art.Tint);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.SetFloat("_Metallic", 0f);
            // URP turns _EMISSION off for a pure black emission, so the resting glow is just above black (invisible).
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(RestingGlow, RestingGlow, RestingGlow));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            if (create) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>URP Lit (metallic workflow) copy of a vendor prop material, in Art/Materials/Props. Avoids the
        /// specular-setup shader variant some packs use, which turned pink after an out-of-memory shader compile.</summary>
        public static Material PropMaterial(Material vendor)
        {
            if (vendor == null) return null;
            const string dir = "Assets/_Game/Art/Materials/Props";
            BuilderUtil.EnsureFolder(dir);
            string path = $"{dir}/M_Prop_{Sanitize(vendor.name)}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = mat == null;
            if (create) mat = new Material(shader);
            else mat.shader = shader;
            mat.SetTexture("_BaseMap", vendor.mainTexture);
            mat.SetColor("_BaseColor", vendor.HasProperty("_BaseColor") ? vendor.GetColor("_BaseColor") : Color.white);
            if (vendor.HasProperty("_BumpMap") && vendor.GetTexture("_BumpMap") != null)
            {
                mat.SetTexture("_BumpMap", vendor.GetTexture("_BumpMap"));
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_WorkflowMode", 1f);
            mat.DisableKeyword("_SPECULAR_SETUP");
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.25f);
            if (create) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture LoadTexture(string path) =>
            AssetDatabase.LoadAssetAtPath<Texture>(path) ?? throw new System.InvalidOperationException("Texture not found: " + path);

        static string Sanitize(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());

        static AnimationClip LoadClip(Clip c)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(c.File).OfType<AnimationClip>()
                .FirstOrDefault(x => x.name == c.Name && !x.name.StartsWith("__preview"));
            if (clip == null) throw new System.InvalidOperationException($"Clip {c.Name} not found in {c.File}");
            return clip;
        }

        /// <summary>Locomotion clips must loop; some vendor clips are imported as one-shots.</summary>
        static AnimationClip Looping(Clip c)
        {
            var clip = LoadClip(c);
            if (clip.isLooping) return clip;
            var importer = (ModelImporter)AssetImporter.GetAtPath(c.File);
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var ca in clips) if (ca.name == c.Name) ca.loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return LoadClip(c);
        }

        static BlendTree SpeedBlend(AnimatorController ctrl, Art art, float runSpeed)
        {
            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            tree.AddChild(Looping(art.Idle), 0f);
            tree.AddChild(Looping(art.Walk), runSpeed * 0.45f);
            tree.AddChild(Looping(art.Run), runSpeed);
            return tree;
        }

        /// <summary>The player's camera-facing locomotion (spec 2026-11-17 §3.4): the local move direction (MoveX, MoveZ,
        /// length 0..1) picks one of eight runs, each placed at the direction its feet carry the body and timed so they
        /// carry it at <paramref name="runSpeed"/>; <c>MoveRate</c> (= actual speed / runSpeed) scales the whole state, so
        /// the feet match any speed (weapon Move modifiers, buffs) instead of sliding.</summary>
        static BlendTree Directional(AnimatorController ctrl, Art art, float runSpeed, Animator animator, Transform root)
        {
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "MoveRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var tree = new BlendTree { name = "Locomotion", blendParameter = "MoveX", blendParameterY = "MoveZ", blendType = BlendTreeType.SimpleDirectional2D, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            tree.AddChild(Looping(art.Idle), Vector2.zero);
            var scales = new List<float> { 1f };
            foreach (var move in art.Moves)
            {
                var clip = Looping(move.Clip);
                var gait = FootSpeed.Measure(animator, root, clip);
                var velocity = new Vector2(gait.Velocity.x, gait.Velocity.z);
                if (velocity.magnitude < 0.1f) throw new System.InvalidOperationException($"{clip.name}: its feet don't move the body");
                float sign = move.Reverse ? -1f : 1f;
                tree.AddChild(clip, velocity.normalized * sign);
                scales.Add(sign * runSpeed / velocity.magnitude);
            }
            var children = tree.children;
            for (int i = 0; i < children.Length; i++) children[i].timeScale = scales[i];
            tree.children = children;
            return tree;
        }

        /// <summary>Locomotion blend (Speed), one Attack state per clip (AttackIndex, sped by AttackSpeed), Hit and Die.
        /// The player, which moves while it fights, plays Attack and Hit on an <see cref="UpperBodyLayer"/> so its legs
        /// keep running. Rebuilt in place so the controller keeps its GUID.</summary>
        static AnimatorController Controller(string id, Art art, AnimationClip[] attacks, float runSpeed, Animator animator, Transform root)
        {
            BuilderUtil.EnsureFolder(ControllerDir);
            string path = $"{ControllerDir}/AC_{Sanitize(id)}.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            while (ctrl.layers.Length > 1) ctrl.RemoveLayer(ctrl.layers.Length - 1);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o is BlendTree || o is AnimatorState || o is AnimatorStateTransition
                         || o is AvatarMask || (o is AnimatorStateMachine m && m != sm)))
                Object.DestroyImmediate(sub, true);
            ctrl.parameters = new AnimatorControllerParameter[0];
            sm.states = new ChildAnimatorState[0];
            sm.anyStateTransitions = new AnimatorStateTransition[0];
            sm.entryTransitions = new AnimatorTransition[0];

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackIndex", AnimatorControllerParameterType.Int);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            var locomotion = sm.AddState("Locomotion", new Vector3(300, 0));
            if (art.Moves != null)
            {
                locomotion.motion = Directional(ctrl, art, runSpeed, animator, root);
                locomotion.speedParameterActive = true;
                locomotion.speedParameter = "MoveRate";
            }
            else locomotion.motion = SpeedBlend(ctrl, art, runSpeed);
            sm.defaultState = locomotion;

            // Where attacks and hits play, and the state they return to.
            var actions = sm;
            var rest = locomotion;
            if (art.Moves != null)
            {
                actions = UpperBodyLayer(ctrl);
                rest = actions.defaultState;
            }

            for (int i = 0; i < attacks.Length; i++)
            {
                var attack = actions.AddState("Attack" + i, new Vector3(600, 80 * i));
                attack.motion = attacks[i];
                attack.speedParameterActive = true;
                attack.speedParameter = "AttackSpeed";
                var enter = actions.AddAnyStateTransition(attack);
                enter.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                enter.AddCondition(AnimatorConditionMode.Equals, i, "AttackIndex");
                enter.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
                Quick(enter, 0.06f);
                if (art.AttackStart != null && i < art.AttackStart.Length) enter.offset = art.AttackStart[i];
                enter.canTransitionToSelf = true;
                Back(attack, rest);
            }

            var hit = actions.AddState("Hit", new Vector3(300, 200));
            hit.motion = LoadClip(art.Hit);
            var toHit = actions.AddAnyStateTransition(hit);
            toHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(toHit, 0.05f);
            toHit.canTransitionToSelf = false;
            Back(hit, rest);

            if (actions != sm && art.DefendStart.File != null) Block(ctrl, actions, rest, hit, art);

            if (actions != sm)
            {
                // Dying is full body (base layer): an attack or hit still playing up here lets go at once.
                var toRest = actions.AddAnyStateTransition(rest);
                toRest.AddCondition(AnimatorConditionMode.If, 0, "Dead");
                Quick(toRest, 0.1f);
                toRest.canTransitionToSelf = false;
            }

            var die = sm.AddState("Die", new Vector3(300, 300));
            die.motion = LoadClip(art.Die);
            var toDie = sm.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0, "Dead");
            Quick(toDie, 0.1f);
            toDie.canTransitionToSelf = false;

            if (art.JumpUp.File != null) JumpAndDodge(ctrl, sm, locomotion, art);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>The player's guard on the upper-body layer (spec 2026-12-11 §2): Blocking raises it (from rest or a
        /// hit), BlockStart settles into the looping BlockHold, BlockHit plays a caught hit and goes back to holding, and
        /// letting go of Blocking returns to rest. Plain transitions, not Any State, so holding doesn't restart the raise.</summary>
        static void Block(AnimatorController ctrl, AnimatorStateMachine actions, AnimatorState rest, AnimatorState hit, Art art)
        {
            ctrl.AddParameter("Blocking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("BlockHit", AnimatorControllerParameterType.Trigger);

            var start = actions.AddState("BlockStart", new Vector3(900, 0));
            start.motion = LoadClip(art.DefendStart);
            var hold = actions.AddState("BlockHold", new Vector3(900, 80));
            hold.motion = Looping(art.DefendHold);
            var caught = actions.AddState("BlockHit", new Vector3(900, 160));
            caught.motion = LoadClip(art.DefendHit);

            foreach (var from in new[] { rest, hit })
            {
                var raise = from.AddTransition(start);
                raise.AddCondition(AnimatorConditionMode.If, 0, "Blocking");
                Quick(raise, 0.08f);
            }
            var settle = start.AddTransition(hold);
            settle.hasExitTime = true;
            settle.exitTime = 0.9f;
            settle.duration = 0.1f;
            var back = caught.AddTransition(hold);
            back.hasExitTime = true;
            back.exitTime = 0.85f;
            back.duration = 0.1f;
            foreach (var from in new[] { start, hold })
            {
                var take = from.AddTransition(caught);
                take.AddCondition(AnimatorConditionMode.If, 0, "BlockHit");
                Quick(take, 0.04f);
            }
            foreach (var from in new[] { start, hold, caught })
            {
                var lower = from.AddTransition(rest);
                lower.AddCondition(AnimatorConditionMode.IfNot, 0, "Blocking");
                Quick(lower, 0.12f);
            }
        }

        /// <summary>The player's jump and dodge on the base layer (spec 2026-11-19 §3.5): Airborne blends the rising and
        /// falling poses by VerticalSpeed (−1..1), Land plays the landing (left early when running on), and Dodge holds
        /// a feet-up pose while the dash lasts. Grounded/VerticalSpeed/Dodging come from CharacterAnimator.</summary>
        static void JumpAndDodge(AnimatorController ctrl, AnimatorStateMachine sm, AnimatorState locomotion, Art art)
        {
            ctrl.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Dodging", AnimatorControllerParameterType.Bool);

            var tree = new BlendTree { name = "Airborne", blendParameter = "VerticalSpeed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            tree.AddChild(Looping(art.JumpAir), -1f);
            tree.AddChild(Looping(art.JumpUp), 1f);
            var airborne = sm.AddState("Airborne", new Vector3(300, -120));
            airborne.motion = tree;
            var land = sm.AddState("Land", new Vector3(560, -120));
            land.motion = LoadClip(art.JumpEnd);
            var dodge = sm.AddState("Dodge", new Vector3(40, -120));
            dodge.motion = LoadClip(art.DodgePose);

            var takeOff = locomotion.AddTransition(airborne);
            takeOff.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            takeOff.AddCondition(AnimatorConditionMode.IfNot, 0, "Dodging");
            Quick(takeOff, 0.1f);

            var touchDown = airborne.AddTransition(land);
            touchDown.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Quick(touchDown, 0.05f);

            var settle = land.AddTransition(locomotion);
            settle.hasExitTime = true;
            settle.exitTime = 0.6f;
            settle.duration = 0.15f;
            var runOn = land.AddTransition(locomotion); // running on: don't let the landing pose slide the feet
            runOn.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
            Quick(runOn, 0.1f);
            var jumpAgain = land.AddTransition(airborne);
            jumpAgain.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            Quick(jumpAgain, 0.05f);

            var startDodge = sm.AddAnyStateTransition(dodge);
            startDodge.AddCondition(AnimatorConditionMode.If, 0, "Dodging");
            startDodge.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(startDodge, 0.05f);
            startDodge.canTransitionToSelf = false;
            var dodgeToRun = dodge.AddTransition(locomotion);
            dodgeToRun.AddCondition(AnimatorConditionMode.IfNot, 0, "Dodging");
            dodgeToRun.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Quick(dodgeToRun, 0.1f);
            var dodgeToAir = dodge.AddTransition(airborne);
            dodgeToAir.AddCondition(AnimatorConditionMode.IfNot, 0, "Dodging");
            dodgeToAir.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            Quick(dodgeToAir, 0.1f);
        }

        /// <summary>Humanoid parts the player's attacks and hits move: everything above the hips. The legs (and the body
        /// root that carries them) stay with the run, so it keeps running while it swings or shoots.</summary>
        public static bool IsUpperBody(AvatarMaskBodyPart part) =>
            part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
            part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
            part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;

        /// <summary>An override layer masked to <see cref="IsUpperBody"/>, resting in an empty state (which lets the base
        /// layer show through).</summary>
        static AnimatorStateMachine UpperBodyLayer(AnimatorController ctrl)
        {
            var mask = new AvatarMask { name = "UpperBody" };
            for (var part = (AvatarMaskBodyPart)0; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, IsUpperBody(part));
            AssetDatabase.AddObjectToAsset(mask, ctrl);

            ctrl.AddLayer("UpperBody");
            var layers = ctrl.layers;
            var layer = layers[layers.Length - 1];
            layer.avatarMask = mask;
            layer.defaultWeight = 1f;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = layers;

            var machine = layer.stateMachine;
            machine.defaultState = machine.AddState("Empty", new Vector3(300, 0));
            return machine;
        }

        static void Quick(AnimatorStateTransition t, float duration)
        {
            t.hasExitTime = false;
            t.duration = duration;
        }

        static void Back(AnimatorState from, AnimatorState to)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = 0.9f;
            t.duration = 0.12f;
        }

        /// <summary>Puts a weapon mount on <paramref name="bone"/>, oriented like the character root while the model
        /// stands in its idle pose, so a weapon's hold offset/rotation (tuned on a root-aligned mount) still fits.</summary>
        public static Transform BoneMount(GameObject root, CharacterAnimator driver, HumanBodyBones bone, string name, string idleOf)
        {
            var animator = driver.animator;
            var hand = animator.GetBoneTransform(bone);
            var idle = LoadClip(ArtFor(idleOf).Idle);
            Quaternion local;
            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(animator.gameObject, idle, 0f);
                AnimationMode.EndSampling();
                local = Quaternion.Inverse(hand.rotation) * root.transform.rotation;
            }
            finally { AnimationMode.StopAnimationMode(); }

            var mount = new GameObject(name).transform;
            mount.SetParent(hand, false);
            mount.localPosition = Vector3.zero;
            mount.localRotation = local;
            // Undo the model's scale so weapon sizes stay as tuned on the unscaled root.
            var s = hand.lossyScale;
            mount.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            return mount;
        }
    }
}
