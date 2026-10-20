using System.Collections.Generic;
using Razef.Combat;
using Razef.Levels;
using Razef.Player;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Utility AI + FSM (design doc §7.2): every 0.2 s it gathers a <see cref="UtilityContext"/>, scores the
    /// archetype's actions and switches the FSM to the winner (with hysteresis); the active state ticks every frame.</summary>
    [RequireComponent(typeof(Health), typeof(EnemyPerception), typeof(EnemyMotor))]
    [RequireComponent(typeof(EnemyAttack))]
    public class EnemyBrain : MonoBehaviour
    {
        public const float DecisionInterval = 0.2f;
        const float ChestHeight = 1.2f;

        IUtilityScorer scorer;
        Dictionary<ActionId, EnemyState> states;
        EnemyState state;
        float nextDecision;
        CoverFatigueTracker coverFatigue;

        public Vector3 PlayerChest => Player.transform.position + Vector3.up * ChestHeight;

        /// <summary>Flanker hit-and-run: added to the flank angle and flipped (+20°/−20°) after every backstab.</summary>
        public float FlankAngleOffset { get; private set; }

        public void FlipFlankOffset() => FlankAngleOffset = FlankAngleOffset > 0f ? -20f : 20f;

        float fleeBlockedUntil = float.NegativeInfinity;

        /// <summary>Called by FleeState when every escape direction is off the NavMesh (cornered): Flee scores 0 for a
        /// while so the Shooter falls back to shooting instead of freezing.</summary>
        public void BlockFlee(float seconds) => fleeBlockedUntil = Time.time + seconds;

        public EnemyDefinition Definition { get; private set; }
        public EnemySquad Squad { get; private set; }
        public LevelRoot Level { get; private set; }
        public PlayerCombat Player { get; private set; }
        public Health Health { get; private set; }
        public EnemyPerception Perception { get; private set; }
        public EnemyMotor Motor { get; private set; }
        public EnemyAttack Attack { get; private set; }
        public EnemyMemory Memory { get; } = new EnemyMemory();
        public ActionScores Scores { get; } = new ActionScores();
        public ActionId CurrentAction { get; private set; } = ActionId.Patrol;
        public UtilityContext LastContext { get; private set; }
        public string StateLabel => state?.Label ?? "IDLE";
        public string TargetLabel => state?.Target ?? "None";
        public bool AttackReady => Definition != null && !Attack.IsBusy && Time.time - Attack.LastAttackTime >= Definition.attackCooldown;

        void Awake()
        {
            Health = GetComponent<Health>();
            Perception = GetComponent<EnemyPerception>();
            Motor = GetComponent<EnemyMotor>();
            Attack = GetComponent<EnemyAttack>();
        }

        public void Initialize(EnemyDefinition definition, EnemySquad squad, LevelRoot level, PlayerCombat player)
        {
            Definition = definition;
            Squad = squad;
            Level = level;
            Player = player;

            Health.team = Team.Enemy;
            Health.Initialize(definition.maxHP);
            Perception.Configure(definition.fovAngle, definition.viewDistance);
            Motor.Configure(definition.moveSpeed);
            Attack.Configure(player.Health);

            scorer = CreateScorer(definition.archetype);
            states = CreateStates(definition.archetype);
            coverFatigue = new CoverFatigueTracker(definition.tuning.coverSafeDuration, definition.tuning.peekDuration);
            squad.Register(this);
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;

            SwitchTo(ActionId.Patrol);
            nextDecision = Time.time + Random.Range(0f, DecisionInterval); // stagger squad decisions
        }

        public static IUtilityScorer CreateScorer(EnemyArchetype archetype) => archetype switch
        {
            EnemyArchetype.Shooter => new ShooterScorer(),
            EnemyArchetype.Flanker => new FlankerScorer(),
            _ => new VanguardScorer(),
        };

        Dictionary<ActionId, EnemyState> CreateStates(EnemyArchetype archetype)
        {
            var map = new Dictionary<ActionId, EnemyState>
            {
                [ActionId.Patrol] = new PatrolState(this),
                [ActionId.Search] = new SearchState(this),
            };
            switch (archetype)
            {
                case EnemyArchetype.Vanguard:
                    map[ActionId.Chase] = new ChaseState(this);
                    map[ActionId.Attack] = new MeleeAttackState(this);
                    break;
                case EnemyArchetype.Shooter:
                    map[ActionId.Shoot] = new ShootState(this);
                    map[ActionId.TakeCover] = new TakeCoverState(this);
                    map[ActionId.Flee] = new FleeState(this);
                    break;
                case EnemyArchetype.Flanker:
                    map[ActionId.FlankPosition] = new FlankState(this);
                    map[ActionId.Backstab] = new BackstabState(this);
                    break;
            }
            return map;
        }

        void Update()
        {
            if (Definition == null || Health.IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (Time.time >= nextDecision)
            {
                nextDecision = Time.time + DecisionInterval;
                Decide();
            }
            state?.Tick(dt);
        }

        void Decide()
        {
            float now = Time.time;
            var tuning = Definition.tuning;
            var snapshot = Player.GetSnapshot();
            bool playerAlive = !Player.Health.IsDead;

            bool sees = playerAlive && Perception.Evaluate(Player.transform.position + Vector3.up * ChestHeight);
            if (sees)
            {
                Memory.Record(snapshot.Position, now);
                Squad.ReportSighting(snapshot.Position, now);
            }
            bool squadSighting = Squad.TryGetRecentSighting(now, tuning.squadShareWindow, out var shared);
            if (!sees && squadSighting) Memory.Record(shared, now);

            Vector3 toPlayer = snapshot.Position - transform.position;
            toPlayer.y = 0f;
            Vector3 toEnemy = -toPlayer;

            var context = BuildContext(new UtilityContext
            {
                CanSeePlayer = sees,
                IsAware = playerAlive && (sees || Perception.ForcedAware(now) || squadSighting),
                HasMemory = playerAlive && Memory.HasMemory(now, tuning.memoryDuration),
                DistanceToPlayer = toPlayer.magnitude,
                SelfHpPercent = Health.Percent,
                AttackRange = Definition.attackRange,
                Player = snapshot,
                PlayerApproaching = toEnemy.sqrMagnitude > 1e-4f && Vector3.Dot(snapshot.Velocity, toEnemy.normalized) > 0.5f,
                InAttackRange = toPlayer.magnitude <= Definition.attackRange,
                HasAttackToken = Squad.Tokens.CanAcquire(this),
                AttackReady = AttackReady,
                IsBehindPlayer = FlankMath.IsBehind(snapshot.Position, snapshot.Forward, transform.position, tuning.backstabMinAngle),
            });
            LastContext = context;

            Scores.Clear();
            scorer.Score(context, tuning, Scores);

            if (Attack.IsBusy) return; // never abandon a swing mid-windup
            var next = UtilitySelector.Pick(Scores, CurrentAction, tuning.hysteresis);
            if (next != CurrentAction) SwitchTo(next);
        }

        /// <summary>Archetype-specific context fields.</summary>
        UtilityContext BuildContext(UtilityContext context)
        {
            if (Definition.archetype == EnemyArchetype.Shooter)
            {
                coverFatigue.Update(CurrentAction == ActionId.TakeCover && Motor.HasArrived(), Time.time);
                context.CoverFatigued = coverFatigue.Fatigued;
                context.HasValidCover = context.IsAware && Squad.HasCover(this, PlayerChest);
                context.FleeBlocked = Time.time < fleeBlockedUntil;
            }
            return context;
        }

        void SwitchTo(ActionId id)
        {
            if (!states.TryGetValue(id, out var next))
            {
                id = ActionId.Patrol;
                next = states[ActionId.Patrol];
            }
            state?.Exit();
            CurrentAction = id;
            state = next;
            state.Enter();
        }

        void OnDamaged(DamageInfo info, float amount)
        {
            Perception.NotifyDamaged(Time.time);
            if (Player == null) return;
            Memory.Record(Player.transform.position, Time.time);
            Motor.FaceImmediate(Player.transform.position);
        }

        void OnDied(Health _)
        {
            state?.Exit();
            state = null;
            Attack.Cancel();
            Motor.Stop();
            Squad.Tokens.Release(this);
            Squad.ReleaseCover(this);
            Squad.Unregister(this);
            var model = GetComponent<Razef.Characters.CharacterAnimator>();
            if (model != null) model.LeaveCorpse();
            // Not a delayed Destroy: the last kill can open the end screen (timeScale 0), which would freeze the delay.
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Health == null) return;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }
    }
}
