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
    public class EnemyBrain : MonoBehaviour, IStaggerReceiver
    {
        public const float DecisionInterval = 0.2f;
        const float ChestHeight = 1.2f;

        IUtilityScorer scorer;
        Dictionary<ActionId, EnemyState> states;
        EnemyState state;
        float nextDecision;
        CoverFatigueTracker coverFatigue;
        readonly Stagger stagger = new Stagger();
        bool staggered;

        /// <summary>Off balance (the fists' third hit, spec 2026-12-12 ciri khas §5): drops its swing and its squad token
        /// and stands still for a moment. The dragon is too big for it.</summary>
        public bool IsStaggered => staggered;

        public void Stagger(float seconds)
        {
            if (Definition == null || Health.IsDead || Definition.archetype == EnemyArchetype.Dragon) return;
            if (!stagger.TryStart(Time.time, seconds)) return;
            staggered = true;
            FeintUntil = float.NegativeInfinity;
            Attack.Cancel();
            SwitchTo(ActionId.Patrol); // leaving the old state gives its attack token back
            Motor.Stop();
            Razef.Characters.StaggerWobble.Play(gameObject, seconds);
        }

        public Vector3 PlayerChest => Player.transform.position + Vector3.up * ChestHeight;

        /// <summary>Flanker hit-and-run: added to the flank angle and flipped (+20°/−20°) after every backstab.</summary>
        public float FlankAngleOffset { get; private set; }

        public void FlipFlankOffset() => FlankAngleOffset = FlankAngleOffset > 0f ? -20f : 20f;

        float fleeBlockedUntil = float.NegativeInfinity;

        BossCooldowns bossCooldowns;
        BossPhase bossPhase;

        /// <summary>Dragon phase 2 (design doc §18): below half HP it strikes faster and its breath leaves fire pools.</summary>
        public bool Enraged => bossPhase != null && bossPhase.Enraged;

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
        public ML.SquadEnemyMLAgent SquadMLAgent { get; private set; }
        public ML.DragonMLAgent DragonMLAgent { get; private set; }
        public bool HasActiveMLPolicy =>
            (SquadMLAgent != null && SquadMLAgent.IsInferenceActive)
            || (DragonMLAgent != null && DragonMLAgent.IsInferenceActive);
        public string MLPolicyLabel =>
            DragonMLAgent != null && DragonMLAgent.IsInferenceActive ? "AI: ML-AGENT (PPO)"
            : SquadMLAgent != null && SquadMLAgent.IsInferenceActive ? "AI: ML-AGENT (PPO · COOP)"
            : null;
        public EnemyMemory Memory { get; } = new EnemyMemory();
        public ActionScores Scores { get; } = new ActionScores();
        public ActionId CurrentAction { get; private set; } = ActionId.Patrol;
        public UtilityContext LastContext { get; private set; }
        public string StateLabel => staggered ? "STAGGER" : state?.Label ?? "IDLE";
        public string TargetLabel => state?.Target ?? "None";
        public bool AttackReady => Definition != null && !Attack.IsBusy && Time.time - Attack.LastAttackTime >= Definition.attackCooldown * Difficulty.CooldownScale;

        /// <summary>DDA modifiers this enemy was spawned with (design doc §7.5).</summary>
        public DifficultyModifiers Difficulty { get; private set; } = DifficultyModifiers.Neutral;
        public float ScaledDamage => Definition.damage * Difficulty.DamageScale;
        public float ScaledWindup => Definition.windup * Difficulty.WindupScale;

        /// <summary>Flanker hit-and-run: after a strike it backs off until this time before circling in again.</summary>
        public float RetreatUntil { get; private set; } = float.NegativeInfinity;
        public bool Retreating => Time.time < RetreatUntil;
        float flankingSince;
        float baitHoldingSince = float.PositiveInfinity;
        const float BaitPatienceSeconds = 1.6f;

        /// <summary>Flanker feint (design doc §7.6): a fake lunge with the attack glow, to bait the player's dodge.</summary>
        public float FeintUntil { get; private set; } = float.NegativeInfinity;
        public bool Feinting => Time.time < FeintUntil;
        public bool FeintDone { get; private set; }
        const float FeintSeconds = 0.5f;
        const float AfterFeintRetreat = 0.7f;

        public void OnBackstabbed()
        {
            FlipFlankOffset();
            RetreatUntil = Time.time + Definition.tuning.retreatSeconds;
            FeintDone = false;
        }

        /// <summary>Called by FlankState when the feint lunge ends: break off before the real strike.</summary>
        public void EndFeint()
        {
            FeintUntil = float.NegativeInfinity;
            Attack.ShowTelegraph(false);
            RetreatUntil = Time.time + AfterFeintRetreat;
        }

        /// <summary>The tactician's orders for this enemy (design doc §7.6).</summary>
        public EnemySquad.SquadOrder Order => Squad != null ? Squad.OrderOf(this) : default;
        public SquadTactic SquadTactic => Squad != null ? Squad.Tactic : SquadTactic.Press;

        void Awake()
        {
            Health = GetComponent<Health>();
            Perception = GetComponent<EnemyPerception>();
            Motor = GetComponent<EnemyMotor>();
            Attack = GetComponent<EnemyAttack>();
            SquadMLAgent = GetComponent<ML.SquadEnemyMLAgent>();
            DragonMLAgent = GetComponent<ML.DragonMLAgent>();
        }

        public void Initialize(EnemyDefinition definition, EnemySquad squad, LevelRoot level, PlayerCombat player,
            DifficultyModifiers? difficulty = null)
        {
            Definition = definition;
            Difficulty = difficulty ?? DifficultyModifiers.Neutral;
            Squad = squad;
            Level = level;
            Player = player;

            Health.team = Team.Enemy;
            Health.Initialize(definition.maxHP);
            Perception.Configure(definition.fovAngle, definition.viewDistance);
            Motor.Configure(definition.moveSpeed, definition.knockbackScale);
            Attack.Configure(player.Health);

            scorer = CreateScorer(definition.archetype);
            states = CreateStates(definition.archetype);
            coverFatigue = new CoverFatigueTracker(definition.tuning.coverSafeDuration, definition.tuning.peekDuration);
            if (definition.archetype == EnemyArchetype.Dragon)
            {
                bossCooldowns = new BossCooldowns();
                bossPhase = new BossPhase(definition.boss.phase2Threshold);
            }
            squad.Register(this);
            if (definition.archetype != EnemyArchetype.Dragon && GetComponent<EnemyIntentCue>() == null)
                gameObject.AddComponent<EnemyIntentCue>();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;

            SwitchTo(ActionId.Patrol);
            nextDecision = Time.time + Random.Range(0f, DecisionInterval); // stagger squad decisions
        }

        public static IUtilityScorer CreateScorer(EnemyArchetype archetype) => archetype switch
        {
            EnemyArchetype.Shooter => new ShooterScorer(),
            EnemyArchetype.Flanker => new FlankerScorer(),
            EnemyArchetype.Dragon => new DragonScorer(),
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
                    map[ActionId.Reposition] = new RepositionState(this);
                    map[ActionId.Chase] = new ChaseState(this);
                    map[ActionId.Attack] = new MeleeAttackState(this);
                    break;
                case EnemyArchetype.Shooter:
                    map[ActionId.Reposition] = new RepositionState(this);
                    map[ActionId.Shoot] = new ShootState(this);
                    map[ActionId.TakeCover] = new TakeCoverState(this);
                    map[ActionId.Flee] = new FleeState(this);
                    break;
                case EnemyArchetype.Flanker:
                    map[ActionId.Reposition] = new RepositionState(this);
                    map[ActionId.FlankPosition] = new FlankState(this);
                    map[ActionId.Backstab] = new BackstabState(this);
                    break;
                case EnemyArchetype.Dragon:
                    map[ActionId.Chase] = new BossChaseState(this);
                    map[ActionId.DragonClaw] = new BossStrikeState(this, BossMove.Claw);
                    map[ActionId.FireBreath] = new BossStrikeState(this, BossMove.FireBreath);
                    map[ActionId.WingGust] = new BossStrikeState(this, BossMove.WingGust);
                    break;
            }
            return map;
        }

        void Update()
        {
            if (Definition == null || Health.IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (staggered)
            {
                if (stagger.IsActive(Time.time)) return;
                staggered = false;
                SwitchTo(ActionId.Patrol);
                nextDecision = Time.time;
            }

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
            var order = Squad.OrderOf(this);
            // Staggered engagement (§7.6): squad reports only count once the tactician released this member.
            bool squadSighting = Squad.TryGetRecentSighting(now, tuning.squadShareWindow, out var shared) && now >= order.EngageAt;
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
                HasAttackToken = Squad.Tokens.CanAcquire(this, now),
                AttackReady = AttackReady,
                IsBehindPlayer = FlankMath.IsBehind(snapshot.Position, snapshot.Forward, transform.position, tuning.backstabMinAngle),
                Tactic = Squad.Tactic,
                Role = order.Role,
                HasSlot = order.HasSlot,
                Slot = order.Slot,
                PlayerTargetingMe = order.Targeted,
                PlayerBusyWithOther = Squad.PlayerBusyWithOther(this),
            });
            LastContext = context;

            Scores.Clear();
            scorer.Score(context, tuning, Scores);

            if (Attack.IsBusy) return; // never abandon a swing mid-windup
            var next = UtilitySelector.Pick(Scores, CurrentAction, tuning.hysteresis);
            if (Definition.archetype == EnemyArchetype.Dragon && context.IsAware
                && DragonMLAgent != null && DragonMLAgent.IsInferenceActive)
            {
                next = DragonMLAgent.RecommendedAction;
            }
            if (next != CurrentAction) SwitchTo(next);
        }

        /// <summary>Archetype-specific context fields.</summary>
        UtilityContext BuildContext(UtilityContext context)
        {
            if (Definition.archetype == EnemyArchetype.Vanguard)
            {
                bool waitingInBait = context.IsAware
                    && context.DistanceToPlayer <= Definition.attackRange + context.Player.Reach + 1.5f
                    && VanguardScorer.ShouldHold(context, Definition.tuning);
                if (!waitingInBait || CurrentAction == ActionId.Attack)
                    baitHoldingSince = Time.time;
                context.BaitPatienceExpired = waitingInBait && (Time.time - baitHoldingSince >= BaitPatienceSeconds);
            }
            if (Definition.archetype == EnemyArchetype.Shooter)
            {
                coverFatigue.Update(CurrentAction == ActionId.TakeCover && Motor.HasArrived(), Time.time);
                context.CoverFatigued = coverFatigue.Fatigued;
                context.HasValidCover = context.IsAware && Squad.HasCover(this, PlayerChest);
                context.FleeBlocked = Time.time < fleeBlockedUntil;
            }
            if (Definition.archetype == EnemyArchetype.Flanker)
            {
                if (CurrentAction != ActionId.FlankPosition || Retreating || Feinting) flankingSince = Time.time;
                context.FlankPatienceExpired = Time.time - flankingSince >= Definition.tuning.flankPatience;
                // Patience ran out with no opening: maybe feint first to bait a dodge (§7.6). Higher DDA skill feints more.
                if (context.FlankPatienceExpired && !FeintDone && context.IsAware)
                {
                    FeintDone = true;
                    if (Random.value < Squad.Tuning.feintChance * Squad.Skill)
                    {
                        FeintUntil = Time.time + FeintSeconds;
                        flankingSince = Time.time;
                        context.FlankPatienceExpired = false;
                    }
                }
                context.FeintDone = FeintDone;
                context.Retreating = Retreating || Feinting;
            }
            if (Definition.archetype == EnemyArchetype.Dragon)
            {
                var boss = Definition.boss;
                context.ClawReady = bossCooldowns.Ready(BossMove.Claw, Time.time);
                context.BreathReady = bossCooldowns.Ready(BossMove.FireBreath, Time.time);
                context.GustReady = bossCooldowns.Ready(BossMove.WingGust, Time.time);
                context.ClawRange = boss.claw.range;
                context.BreathRange = boss.breath.range;
                context.GustRange = boss.gust.range;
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

        /// <summary>Starts a dragon strike if its cooldown allows; phase 2 shortens windup and cooldown, and the breath
        /// leaves fire pools along its cone.</summary>
        public void TryBossMove(BossMove move)
        {
            if (bossCooldowns == null || Attack.IsBusy || !bossCooldowns.Ready(move, Time.time)) return;
            var boss = Definition.boss;
            var strike = boss.For(move);
            bool enraged = Enraged;
            bossCooldowns.Use(move, Time.time, strike.cooldown * (enraged ? boss.phase2CooldownScale : 1f));
            System.Action<Vector3, Vector3> landed = null;
            if (enraged && move == BossMove.FireBreath && boss.firePoolPrefab != null)
                landed = (origin, forward) => SpawnFirePools(origin, forward, strike.range);
            Attack.StartArea(strike, enraged ? boss.phase2WindupScale : 1f, landed);
        }

        void SpawnFirePools(Vector3 origin, Vector3 forward, float range)
        {
            var boss = Definition.boss;
            for (int i = 0; i < boss.firePools; i++)
            {
                Vector3 at = origin + forward * (range * (i + 1f) / (boss.firePools + 0.5f));
                at.y = origin.y;
                var pool = Instantiate(boss.firePoolPrefab, at, Quaternion.identity, transform.parent);
                pool.GetComponent<FirePool>().Init(Player.Health, gameObject, boss.firePoolRadius, boss.firePoolDps, boss.firePoolSeconds);
            }
        }

        void OnDamaged(DamageInfo info, float amount)
        {
            if (bossPhase != null && !Health.IsDead && bossPhase.Update(Health.Percent))
                Attack.Roar(Definition.boss.roarSeconds, Definition.boss.roarAnimIndex);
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
