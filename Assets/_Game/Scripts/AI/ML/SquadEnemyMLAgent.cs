using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.AI.ML
{
    /// <summary>Cooperative PPO steering agent shared by Vanguard, Shooter, and Flanker.
    /// Runs in two modes:
    /// - <c>trainingMode = true</c>: trains inside a parallel <see cref="SquadTrainingCoordinator"/> arena.
    /// - <c>trainingMode = false</c>: runs in-game with <c>BehaviorType.InferenceOnly</c> (.onnx), outputting
    ///   DDA-modulated world steering directions consumed by NavMesh-safe FSM states.</summary>
    public class SquadEnemyMLAgent : Agent
    {
        [Header("Mode & Role")]
        public bool trainingMode;
        public EnemyArchetype archetype = EnemyArchetype.Flanker;

        [Header("Training References (only when trainingMode = true)")]
        public SquadTrainingCoordinator coordinator;
        public float trainingMoveSpeed = 6f;
        public float trainingAttackRange = 1.5f;
        public float trainingAttackCooldown = 1.0f;
        public float trainingDamage = 18f;
        public float trainingMaxHp = 40f;

        [Header("Reward Tuning")]
        public float stepPenalty = -0.001f;
        public float clumpPenalty = -0.005f;
        public float clumpDistance = 1.8f;

        readonly float[] obsBuffer = new float[CombatObservationMath.SquadObservationSize];
        BehaviorParameters behaviorParams;
        EnemyBrain brain;

        Vector3 trainingVelocity;
        float trainingHp;
        float attackCooldownLeft;
        float ddaNoisePhase;
        float prevGoalDist;
        bool hasPrevGoalDist;

        /// <summary>Latest world-space steering direction produced by the neural policy (modulated by DDA Skill).</summary>
        public Vector3 DesiredWorldDirection { get; private set; }

        /// <summary>True when a trained .onnx model is attached and active for in-game inference.</summary>
        public bool IsInferenceActive =>
            !trainingMode
            && enabled
            && behaviorParams != null
            && behaviorParams.Model != null
            && behaviorParams.BehaviorType != BehaviorType.HeuristicOnly;

        public bool IsTrainingDead => trainingMode && trainingHp <= 0f;

        public override void Initialize()
        {
            behaviorParams = GetComponent<BehaviorParameters>();
            brain = GetComponent<EnemyBrain>();
            ddaNoisePhase = Random.Range(0f, 100f);
        }

        public override void OnEpisodeBegin()
        {
            if (!trainingMode) return;
            if (coordinator != null)
                coordinator.EnsureInitialized();
            else
                ResetForSquadEpisode();
        }

        public void ResetForSquadEpisode()
        {
            trainingHp = trainingMaxHp;
            trainingVelocity = Vector3.zero;
            attackCooldownLeft = 0f;
            DesiredWorldDirection = Vector3.zero;
            hasPrevGoalDist = false;

            float half = coordinator != null ? coordinator.arenaHalfSize - 1f : 6f;
            float spawnDist = archetype == EnemyArchetype.Shooter ? Random.Range(6f, 9f) : Random.Range(3.5f, 6f);
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 center = coordinator != null && coordinator.dummyPlayer != null
                ? coordinator.dummyPlayer.transform.localPosition
                : Vector3.zero;

            Vector3 pos = new Vector3(
                Mathf.Clamp(center.x + Mathf.Cos(angle) * spawnDist, -half, half),
                0.5f,
                Mathf.Clamp(center.z + Mathf.Sin(angle) * spawnDist, -half, half));
            transform.localPosition = pos;
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            if (trainingMode)
                CollectTrainingObservations(sensor);
            else
                CollectGameObservations(sensor);
        }

        void CollectTrainingObservations(VectorSensor sensor)
        {
            var dummy = coordinator != null ? coordinator.dummyPlayer : null;
            if (dummy == null)
            {
                for (int i = 0; i < CombatObservationMath.SquadObservationSize; i++) sensor.AddObservation(0f);
                return;
            }

            bool hasAlly = coordinator.TryGetNearestAlly(this, out Vector3 allyPos);
            bool busyOrOpening = coordinator.IsPlayerBusyWithOther(this) || dummy.InOpening;

            CombatObservationMath.FillSquadObservations(
                obsBuffer,
                transform.position,
                trainingVelocity,
                trainingMoveSpeed,
                attackCooldownLeft <= 0f,
                dummy.transform.position,
                dummy.transform.forward,
                hasAlly,
                allyPos,
                busyOrOpening);

            for (int i = 0; i < obsBuffer.Length; i++) sensor.AddObservation(obsBuffer[i]);
        }

        void CollectGameObservations(VectorSensor sensor)
        {
            if (brain == null || brain.Definition == null || brain.Player == null)
            {
                for (int i = 0; i < CombatObservationMath.SquadObservationSize; i++) sensor.AddObservation(0f);
                return;
            }

            var ctx = brain.LastContext;
            var snap = ctx.Player;
            Vector3 selfVel = brain.Motor != null && brain.Motor.Agent != null ? brain.Motor.Agent.velocity : Vector3.zero;
            bool hasAlly = TryGetNearestGameAlly(out Vector3 allyPos);
            bool busyOrOpening = ctx.PlayerBusyWithOther || snap.InOpening;

            CombatObservationMath.FillSquadObservations(
                obsBuffer,
                transform.position,
                selfVel,
                brain.Definition.moveSpeed,
                brain.AttackReady,
                snap.Position,
                snap.Forward,
                hasAlly,
                allyPos,
                busyOrOpening);

            for (int i = 0; i < obsBuffer.Length; i++) sensor.AddObservation(obsBuffer[i]);
        }

        bool TryGetNearestGameAlly(out Vector3 allyPos)
        {
            allyPos = Vector3.zero;
            if (brain == null || brain.Squad == null) return false;
            var members = brain.Squad.Members;
            float bestSq = float.PositiveInfinity;
            bool found = false;
            Vector3 self = transform.position;
            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m == null || m == brain || m.Health.IsDead) continue;
                Vector3 d = m.transform.position - self;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    allyPos = m.transform.position;
                    found = true;
                }
            }
            return found;
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            float moveRight = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
            float moveForward = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

            if (!trainingMode)
            {
                if (brain == null || brain.Player == null) return;
                Vector3 playerFwd = brain.LastContext.Player.Forward;
                Vector3 rawDir = CombatObservationMath.LocalActionToWorldDirection(moveRight, moveForward, playerFwd);
                float noise = Mathf.Sin(Time.time * 2.7f + ddaNoisePhase);
                DesiredWorldDirection = CombatObservationMath.ApplyDdaSteeringModulation(rawDir, brain.Difficulty.Skill, noise);
                return;
            }

            StepTrainingAction(moveRight, moveForward);
        }

        void StepTrainingAction(float moveRight, float moveForward)
        {
            if (IsTrainingDead || coordinator == null || coordinator.dummyPlayer == null) return;

            var dummy = coordinator.dummyPlayer;
            float dt = Time.fixedDeltaTime;
            if (attackCooldownLeft > 0f) attackCooldownLeft = Mathf.Max(0f, attackCooldownLeft - dt);

            Vector3 worldDir = CombatObservationMath.LocalActionToWorldDirection(moveRight, moveForward, dummy.transform.forward);
            trainingVelocity = worldDir * trainingMoveSpeed;

            Vector3 nextLocal = transform.localPosition + trainingVelocity * dt;
            nextLocal.y = 0.5f;

            // Boundary check (scaled per FixedUpdate tick so wall grazing doesn't drown combat rewards)
            float limit = coordinator.arenaHalfSize;
            if (Mathf.Abs(nextLocal.x) > limit || Mathf.Abs(nextLocal.z) > limit)
            {
                AddReward(-0.02f);
                nextLocal.x = Mathf.Clamp(nextLocal.x, -limit + 0.2f, limit - 0.2f);
                nextLocal.z = Mathf.Clamp(nextLocal.z, -limit + 0.2f, limit - 0.2f);
                trainingVelocity = Vector3.zero;
            }
            transform.localPosition = nextLocal;

            if (worldDir.sqrMagnitude > 1e-4f)
                transform.localRotation = Quaternion.LookRotation(worldDir, Vector3.up);

            // Step penalty encourages decisive movement
            AddReward(stepPenalty);

            // Cooperative anti-clumping penalty
            bool hasAlly = coordinator.TryGetNearestAlly(this, out Vector3 allyPos);
            if (hasAlly)
            {
                Vector3 toAlly = allyPos - transform.position;
                toAlly.y = 0f;
                if (toAlly.magnitude < clumpDistance)
                    AddReward(clumpPenalty);
            }

            EvaluateRoleCombat(dummy, hasAlly, allyPos);
        }

        void EvaluateRoleCombat(SimulatedPlayerDummy dummy, bool hasAlly, Vector3 allyPos)
        {
            Vector3 fromPlayer = transform.position - dummy.transform.position;
            fromPlayer.y = 0f;
            float dist = fromPlayer.magnitude;
            bool isBehind = FlankMath.IsBehind(dummy.transform.position, dummy.transform.forward, transform.position, 90f);
            bool playerDistracted = coordinator.IsPlayerBusyWithOther(this);

            switch (archetype)
            {
                case EnemyArchetype.Flanker:
                {
                    // Potential-based shaping toward 1.2m behind dummy player (anti-reward-hacking: delta cancels if oscillating)
                    Vector3 behindPoint = dummy.transform.position - dummy.transform.forward * 1.2f;
                    Vector3 toGoal = behindPoint - transform.position;
                    toGoal.y = 0f;
                    float goalDist = toGoal.magnitude;
                    if (hasPrevGoalDist)
                        AddReward(Mathf.Clamp((prevGoalDist - goalDist) * 0.15f, -0.05f, 0.05f));
                    prevGoalDist = goalDist;
                    hasPrevGoalDist = true;

                    if (dummy.IsInFrontalDangerCone(transform.localPosition) && !dummy.InOpening)
                    {
                        AddReward(-0.03f);
                    }
                    else
                    {
                        if (attackCooldownLeft <= 0f && dist <= trainingAttackRange && isBehind)
                        {
                            attackCooldownLeft = trainingAttackCooldown;
                            float pincerBonus = 0f;
                            if (hasAlly)
                            {
                                Vector3 allyFromPlayer = allyPos - dummy.transform.position;
                                allyFromPlayer.y = 0f;
                                if (allyFromPlayer.sqrMagnitude > 1e-4f && fromPlayer.sqrMagnitude > 1e-4f
                                    && Vector3.Dot(fromPlayer.normalized, allyFromPlayer.normalized) < -0.3f)
                                    pincerBonus = 0.4f;
                            }
                            AddReward(1.5f + pincerBonus);
                            coordinator.NotifyBackstabScored(this);
                            coordinator.NotifyDummyDamaged(this, trainingDamage * 1.5f);
                        }
                    }
                    break;
                }

                case EnemyArchetype.Vanguard:
                {
                    // Potential-based shaping: hold 2.8m vs dangerous melee, close to 1.4m during opening/ranged/distracted
                    float desiredRadius = (dummy.IsMelee && !dummy.InOpening && !playerDistracted) ? 2.8f : 1.4f;
                    float ringError = Mathf.Abs(dist - desiredRadius);
                    if (hasPrevGoalDist)
                        AddReward(Mathf.Clamp((prevGoalDist - ringError) * 0.12f, -0.05f, 0.05f));
                    prevGoalDist = ringError;
                    hasPrevGoalDist = true;

                    if (attackCooldownLeft <= 0f && dist <= trainingAttackRange)
                    {
                        attackCooldownLeft = trainingAttackCooldown;
                        float timingBonus = (dummy.InOpening || playerDistracted || !dummy.IsMelee) ? 1.2f : 0.6f;
                        AddReward(timingBonus);
                        coordinator.NotifyDummyDamaged(this, trainingDamage);
                    }
                    break;
                }

                case EnemyArchetype.Shooter:
                    if (dist < 3.5f)
                    {
                        AddReward(-0.02f); // Punish letting melee player get too close
                    }
                    else if (dist >= 6.5f && dist <= 11.5f)
                    {
                        AddReward(0.004f);
                        if (attackCooldownLeft <= 0f)
                        {
                            attackCooldownLeft = trainingAttackCooldown;
                            float crossfire = playerDistracted ? 0.3f : 0f;
                            AddReward(0.6f + crossfire);
                            coordinator.NotifyDummyDamaged(this, trainingDamage);
                        }
                    }
                    break;
            }
        }

        public void OnHitByDummyPlayer(float damage)
        {
            if (!trainingMode || IsTrainingDead) return;
            trainingHp -= damage;
            AddReward(archetype == EnemyArchetype.Shooter ? -0.9f : -0.6f);
            if (trainingHp <= 0f)
                AddReward(-0.4f);
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuous = actionsOut.ContinuousActions;
            float h = 0f;
            float v = 0f;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) h = -1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) h = 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) v = -1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) v = 1f;
            }

            Vector3 playerFwd = coordinator != null && coordinator.dummyPlayer != null
                ? coordinator.dummyPlayer.transform.forward
                : Vector3.forward;
            Vector2 local = CombatObservationMath.WorldDirectionToLocalAction(new Vector3(h, 0f, v), playerFwd);
            continuous[0] = local.x;
            continuous[1] = local.y;
        }
    }
}
