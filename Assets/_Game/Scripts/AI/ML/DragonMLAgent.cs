using System.Collections.Generic;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.AI.ML
{
    /// <summary>Discrete-action PPO tactical policy for the Level 6 Boss Dragon (0=Chase, 1=Claw, 2=FireBreath,
    /// 3=WingGust) with <see cref="WriteDiscreteActionMask"/> so moves on cooldown are never selected.
    /// Supports both lightweight parallel duel training and in-game Inference Only mode with DDA modulation.</summary>
    public class DragonMLAgent : Agent
    {
        public const int ActionChase = 0;
        public const int ActionClaw = 1;
        public const int ActionBreath = 2;
        public const int ActionGust = 3;

        [Header("Mode")]
        public bool trainingMode;

        [Header("Training References (only when trainingMode = true)")]
        public SimulatedPlayerDummy dummyPlayer;
        public float arenaHalfSize = 11f;
        public float maxHp = 220f;
        public float moveSpeed = 3.5f;
        public float clawRange = 4.5f;
        public float breathRange = 10f;
        public float gustRange = 6f;
        public float clawCooldown = 1.6f;
        public float breathCooldown = 4.0f;
        public float gustCooldown = 5.0f;
        public float stepPenalty = -0.002f;

        readonly float[] obsBuffer = new float[CombatObservationMath.DragonObservationSize];
        readonly List<Transform> singleThreat = new List<Transform>(1);
        BehaviorParameters behaviorParams;
        EnemyBrain brain;

        float currentHp;
        float clawCdLeft, breathCdLeft, gustCdLeft;
        float busyLeft;
        int lastChosenAction;

        /// <summary>Latest tactical <see cref="ActionId"/> recommended by the trained .onnx policy.</summary>
        public ActionId RecommendedAction { get; private set; } = ActionId.Chase;

        public bool IsInferenceActive =>
            !trainingMode
            && enabled
            && behaviorParams != null
            && behaviorParams.Model != null
            && behaviorParams.BehaviorType != BehaviorType.HeuristicOnly;

        public override void Initialize()
        {
            behaviorParams = GetComponent<BehaviorParameters>();
            brain = GetComponent<EnemyBrain>();
            singleThreat.Clear();
            singleThreat.Add(transform);
        }

        public override void OnEpisodeBegin()
        {
            if (!trainingMode) return;
            currentHp = maxHp;
            clawCdLeft = breathCdLeft = gustCdLeft = busyLeft = 0f;
            lastChosenAction = ActionChase;

            if (dummyPlayer != null)
            {
                dummyPlayer.maxHp = 100f;
                dummyPlayer.arenaHalfSize = arenaHalfSize - 1f;
                dummyPlayer.ResetDummy(4f, true);
            }

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(3f, 9f);
            Vector3 center = dummyPlayer != null ? dummyPlayer.transform.localPosition : Vector3.zero;
            transform.localPosition = new Vector3(
                Mathf.Clamp(center.x + Mathf.Cos(angle) * dist, -arenaHalfSize + 1f, arenaHalfSize - 1f),
                0.5f,
                Mathf.Clamp(center.z + Mathf.Sin(angle) * dist, -arenaHalfSize + 1f, arenaHalfSize - 1f));
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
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
            if (dummyPlayer == null)
            {
                for (int i = 0; i < CombatObservationMath.DragonObservationSize; i++) sensor.AddObservation(0f);
                return;
            }

            Vector3 toPlayer = dummyPlayer.transform.localPosition - transform.localPosition;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            float angle = toPlayer.sqrMagnitude > 1e-4f
                ? Vector3.SignedAngle(transform.localRotation * Vector3.forward, toPlayer, Vector3.up)
                : 0f;
            float hpPct = Mathf.Clamp01(currentHp / maxHp);

            CombatObservationMath.FillDragonObservations(
                obsBuffer,
                dist,
                angle,
                hpPct,
                hpPct < 0.5f,
                clawCdLeft <= 0f,
                breathCdLeft <= 0f,
                gustCdLeft <= 0f,
                dummyPlayer.HpPercent,
                dummyPlayer.IsMelee,
                dummyPlayer.Damage);

            for (int i = 0; i < obsBuffer.Length; i++) sensor.AddObservation(obsBuffer[i]);
        }

        void CollectGameObservations(VectorSensor sensor)
        {
            if (brain == null || brain.Definition == null || brain.Player == null)
            {
                for (int i = 0; i < CombatObservationMath.DragonObservationSize; i++) sensor.AddObservation(0f);
                return;
            }

            var ctx = brain.LastContext;
            Vector3 toPlayer = ctx.Player.Position - transform.position;
            toPlayer.y = 0f;
            float angle = toPlayer.sqrMagnitude > 1e-4f
                ? Vector3.SignedAngle(transform.forward, toPlayer, Vector3.up)
                : 0f;

            CombatObservationMath.FillDragonObservations(
                obsBuffer,
                ctx.DistanceToPlayer,
                angle,
                ctx.SelfHpPercent,
                brain.Enraged,
                ctx.ClawReady,
                ctx.BreathReady,
                ctx.GustReady,
                ctx.Player.HpPercent,
                ctx.Player.IsMelee,
                ctx.Player.Damage);

            for (int i = 0; i < obsBuffer.Length; i++) sensor.AddObservation(obsBuffer[i]);
        }

        public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
        {
            if (trainingMode)
            {
                if (clawCdLeft > 0f || busyLeft > 0f) actionMask.SetActionEnabled(0, ActionClaw, false);
                if (breathCdLeft > 0f || busyLeft > 0f) actionMask.SetActionEnabled(0, ActionBreath, false);
                if (gustCdLeft > 0f || busyLeft > 0f) actionMask.SetActionEnabled(0, ActionGust, false);
                return;
            }

            if (brain == null || brain.Definition == null) return;
            var ctx = brain.LastContext;
            if (!ctx.CanSeePlayer || !ctx.ClawReady || ctx.DistanceToPlayer > ctx.ClawRange)
                actionMask.SetActionEnabled(0, ActionClaw, false);
            if (!ctx.CanSeePlayer || !ctx.BreathReady || ctx.DistanceToPlayer > ctx.BreathRange)
                actionMask.SetActionEnabled(0, ActionBreath, false);
            if (!ctx.CanSeePlayer || !ctx.GustReady || ctx.DistanceToPlayer > ctx.GustRange)
                actionMask.SetActionEnabled(0, ActionGust, false);
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            int act = actions.DiscreteActions[0];
            lastChosenAction = act;

            if (!trainingMode)
            {
                RecommendedAction = MapAction(act);
                // DDA modulation: at low DDA skill, occasionally hesitate with Chase so struggling players get breathing room
                if (brain != null && RecommendedAction != ActionId.Chase)
                {
                    float softenChance = (1f - Mathf.Clamp01(brain.Difficulty.Skill)) * 0.2f;
                    if (Random.value < softenChance) RecommendedAction = ActionId.Chase;
                }
                return;
            }

            StepTrainingAction(act);
        }

        void StepTrainingAction(int act)
        {
            if (dummyPlayer == null) return;
            float dt = Time.fixedDeltaTime;

            clawCdLeft = Mathf.Max(0f, clawCdLeft - dt);
            breathCdLeft = Mathf.Max(0f, breathCdLeft - dt);
            gustCdLeft = Mathf.Max(0f, gustCdLeft - dt);
            busyLeft = Mathf.Max(0f, busyLeft - dt);

            bool enraged = currentHp < maxHp * 0.5f;
            float cdScale = enraged ? 0.7f : 1f;

            // Step simulated player duel
            dummyPlayer.StepSimulation(dt, singleThreat, out var struck, out float playerDmg);
            if (struck == transform)
            {
                currentHp -= playerDmg;
                AddReward(-0.25f);
                if (currentHp <= 0f)
                {
                    AddReward(-1.0f);
                    EndEpisode();
                    return;
                }
            }

            Vector3 toPlayer = dummyPlayer.transform.localPosition - transform.localPosition;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (dist > 1e-4f)
            {
                Quaternion desired = Quaternion.LookRotation(toPlayer / dist, Vector3.up);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, desired, 260f * dt);
            }

            AddReward(stepPenalty);

            if (busyLeft > 0f) return;

            switch (act)
            {
                case ActionChase:
                    if (dist > clawRange * 0.7f && dist > 1e-4f)
                    {
                        Vector3 next = transform.localPosition + (toPlayer / dist) * (moveSpeed * dt);
                        next.x = Mathf.Clamp(next.x, -arenaHalfSize, arenaHalfSize);
                        next.z = Mathf.Clamp(next.z, -arenaHalfSize, arenaHalfSize);
                        next.y = 0.5f;
                        transform.localPosition = next;
                    }
                    break;

                case ActionClaw:
                    clawCdLeft = clawCooldown * cdScale;
                    busyLeft = 0.45f;
                    if (dist <= clawRange)
                    {
                        float lowHpBonus = (1f - dummyPlayer.HpPercent) * 0.25f;
                        AddReward(0.45f + lowHpBonus);
                        if (dummyPlayer.TakeDamage(22f)) { AddReward(1.0f); EndEpisode(); }
                    }
                    else AddReward(-0.25f);
                    break;

                case ActionBreath:
                    breathCdLeft = breathCooldown * cdScale;
                    busyLeft = 0.7f;
                    if (dist <= breathRange)
                    {
                        float rangedBonus = !dummyPlayer.IsMelee ? 0.35f : 0f;
                        float midRangeBonus = dist > clawRange ? 0.2f : 0f;
                        AddReward(0.4f + rangedBonus + midRangeBonus);
                        if (dummyPlayer.TakeDamage(enraged ? 24f : 18f)) { AddReward(1.0f); EndEpisode(); }
                    }
                    else AddReward(-0.3f);
                    break;

                case ActionGust:
                    gustCdLeft = gustCooldown * cdScale;
                    busyLeft = 0.55f;
                    if (dist <= gustRange)
                    {
                        float meleeThreatBonus = dummyPlayer.IsMelee && dummyPlayer.Damage >= 22f ? 0.45f : 0f;
                        AddReward(0.3f + meleeThreatBonus);
                        // Knock dummy player back
                        if (dist > 1e-4f)
                        {
                            Vector3 pushed = dummyPlayer.transform.localPosition + (toPlayer / dist) * 3.2f;
                            pushed.x = Mathf.Clamp(pushed.x, -arenaHalfSize + 1f, arenaHalfSize - 1f);
                            pushed.z = Mathf.Clamp(pushed.z, -arenaHalfSize + 1f, arenaHalfSize - 1f);
                            dummyPlayer.transform.localPosition = pushed;
                        }
                        if (dummyPlayer.TakeDamage(10f)) { AddReward(1.0f); EndEpisode(); }
                    }
                    else AddReward(-0.3f);
                    break;
            }
        }

        public static ActionId MapAction(int actionIndex) => actionIndex switch
        {
            ActionClaw => ActionId.DragonClaw,
            ActionBreath => ActionId.FireBreath,
            ActionGust => ActionId.WingGust,
            _ => ActionId.Chase,
        };

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var discrete = actionsOut.DiscreteActions;
            int act = ActionChase;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.isPressed) act = ActionClaw;
                else if (Keyboard.current.digit2Key.isPressed) act = ActionBreath;
                else if (Keyboard.current.digit3Key.isPressed) act = ActionGust;
            }
            discrete[0] = act;
        }
    }
}
