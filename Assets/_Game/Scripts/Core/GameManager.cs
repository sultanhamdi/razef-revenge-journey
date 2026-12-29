using System;
using System.Collections.Generic;
using System.Linq;
using Razef.AI;
using Razef.Combat;
using Razef.Levels;
using Razef.PCG;
using Razef.Player;
using Razef.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Razef.Core
{
    /// <summary>Runs the loop (design doc §2): owns the player, the build and the <see cref="GameFlow"/>, and reacts to
    /// phase changes by loading levels, healing, opening doors/altars and raising events for the UI.</summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public const string SafeRoomTitle = "Pilih Senjata Awal";
        public const string MathGateTitle = "MathGate · Altar Grimoire";

        public GameConfig config;
        public LevelManager levelManager;
        public CameraFollow cameraFollow;

        readonly System.Random rng = new System.Random();
        List<ChoiceOption> pendingOptions;
        LevelRoot boundLevel;
        LevelRoot trackedNextRoom;
        EnemySquad boundSquad;
        bool isDebugJumping;

        public GameFlow Flow { get; private set; }
        public PlayerBuild Build { get; private set; }
        public PlayerCombat Player { get; private set; }
        public float PlayTime { get; private set; }
        public int Kills { get; private set; }
        public ChoiceRequest? PendingChoice { get; private set; }
        /// <summary>Dynamic Difficulty Adjustment (design doc §7.5): measured per combat room, applied to the next.</summary>
        public DifficultyDirector Difficulty { get; private set; }

        /// <summary>The living boss of the current level (the Level 6 dragon), or null.</summary>
        public EnemyBrain Boss => boundSquad == null ? null
            : boundSquad.Members.FirstOrDefault(m => m != null && m.Definition != null && m.Definition.archetype == EnemyArchetype.Dragon);
        /// <summary>The player's saved settings (Pengaturan), applied on Awake and edited from the pause menu.</summary>
        public Razef.UI.GameSettings Settings { get; private set; }

        public event Action<ChoiceRequest> ChoiceRequested;
        public event Action<RunSummary> RunEnded;
        public event Action<RunPhase> PhaseChanged;

        void Awake()
        {
            Time.timeScale = 1f;
            Settings = Razef.UI.SettingsApplier.LoadSaved();
            Razef.UI.SettingsApplier.Apply(Settings);
            Razef.UI.SettingsApplier.ApplyDebugOnStart(Settings);
            Player = Instantiate(config.playerPrefab).GetComponent<PlayerCombat>();
            Build = new PlayerBuild(config.fists);
            Player.Initialize(Build);
            Player.Health.Died += OnPlayerDied;
            Player.Controller.FellOut += OnPlayerFellOut;
            Difficulty = new DifficultyDirector(config.difficulty);
            Player.Health.Damaged += OnPlayerDamaged;
            if (cameraFollow != null)
            {
                cameraFollow.target = Player.transform;
                Player.Controller.AimCamera = cameraFollow.GetComponent<Camera>();
                var fader = cameraFollow.GetComponent<OcclusionFader>();
                if (fader == null) fader = cameraFollow.gameObject.AddComponent<OcclusionFader>();
                fader.target = Player.transform;
            }

            Flow = new GameFlow();
            Flow.PhaseChanged += OnPhaseChanged;
            gameObject.AddComponent<Razef.Audio.GameSounds>().Bind(this);
            gameObject.AddComponent<Razef.DebugTools.DungeonMinimapDebugView>().Bind(this);

            if (config.uiPrefab != null)
                Instantiate(config.uiPrefab).GetComponent<Razef.UI.GameUI>().Bind(this);
        }

        void Start() => Flow.Reset();

        void Update()
        {
            if (!Flow.IsTerminal) PlayTime += Time.deltaTime;
            // Works while paused too (timeScale 0) so the AI's state can be inspected mid-fight.
            if (Player.Input.ToggleDebugPressed) Razef.DebugTools.AIDebugMode.Toggle();
            HandleDebugShortcuts();
        }

        void HandleDebugShortcuts()
        {
            if (!Razef.DebugTools.AIDebugMode.Enabled || Flow.IsTerminal || Time.timeScale <= 0f) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) DebugJumpToLevel(0);
            else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) DebugJumpToLevel(1);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) DebugJumpToLevel(2);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) DebugJumpToLevel(3);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) DebugJumpToLevel(4);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) DebugJumpToLevel(5);
            else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) DebugJumpToLevel(6);
            else if (kb.leftBracketKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)
                DebugJumpToLevel(Mathf.Max(0, Flow.LevelIndex - 1));
            else if (kb.rightBracketKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame)
                DebugJumpToLevel(Mathf.Min(GameFlow.FinalLevel, Flow.LevelIndex + 1));
            else if (kb.kKey.wasPressedThisFrame)
                DebugKillAllEnemies();
        }

        /// <summary>Resolve "level cleared" only after every Update and coroutine of the frame has run, so a hit that
        /// kills the player later in the same frame still means Game Over (not a heal or a Victory).</summary>
        void LateUpdate()
        {
            if (Flow.ClearPending) Flow.CommitPendingClear(Player.Health.IsDead);
        }

        void OnPlayerFellOut()
        {
            if (cameraFollow != null) cameraFollow.SnapPivot();
        }

        void OnDestroy()
        {
            if (Flow != null) Flow.PhaseChanged -= OnPhaseChanged;
            if (Player != null)
            {
                Player.Health.Died -= OnPlayerDied;
                Player.Controller.FellOut -= OnPlayerFellOut;
                Player.Health.Damaged -= OnPlayerDamaged;
            }
            UnbindLevel();
        }

        void OnPhaseChanged(RunPhase from, RunPhase to)
        {
            // Only celebrate a confirmed clear. Returning from the altar must not restart it.
            if (from == RunPhase.Combat && (to == RunPhase.Cleared || to == RunPhase.Victory) && boundLevel != null)
                foreach (var brazier in boundLevel.GetComponentsInChildren<PillarBrazier>(true))
                    brazier.Celebrate();

            switch (to)
            {
                case RunPhase.SafeRoom:
                    if (isDebugJumping && levelManager.IsConnectedDungeon)
                    {
                        LoadLevel(0);
                        TrackNextRoomEntry();
                    }
                    else if (from != RunPhase.Choosing)
                    {
                        Difficulty.Reset();
                        StartRunDungeon();
                    }
                    break;
                case RunPhase.Combat:
                    levelManager.Difficulty = Difficulty.Modifiers;
                    levelManager.SquadTuning = config.squad;
                    Difficulty.BeginRoom(Time.time);
                    if (Player.Block != null) Player.Block.Refill(); // a fresh guard each level (spec 2026-12-11 §2)
                    LoadLevel(Flow.LevelIndex);
                    break;
                case RunPhase.Cleared:
                    if (from == RunPhase.Combat)
                    {
                        Difficulty.EndRoom(Time.time, Player.Health.Max);
                        Player.Health.HealPercentOfMax(config.clearHealPercent);
                    }
                    TrackNextRoomEntry();
                    break;
                case RunPhase.Choosing:
                    RequestChoice();
                    break;
                case RunPhase.Victory:
                case RunPhase.GameOver:
                    Player.Controller.SnapToGround(); // the end screen stops time: don't leave the body mid-jump
                    RunEnded?.Invoke(BuildSummary());
                    break;
            }
            RefreshDoorAndAltar();
            PhaseChanged?.Invoke(to);
        }

        void StartRunDungeon()
        {
            UnbindLevel();
            if (config.dungeonTheme != null)
            {
                levelManager.BuildConnectedDungeon(config, Player);
                BindCurrentRoom(snapCamera: true);
                TrackNextRoomEntry();
            }
            else
            {
                LoadLevel(0);
            }
        }

        void LoadLevel(int index)
        {
            UnbindLevel();
            if (levelManager.IsConnectedDungeon)
            {
                levelManager.ActivateRoom(index, config.levels[index], Player);
                BindCurrentRoom(snapCamera: false);
            }
            else
            {
                levelManager.Load(config.levels[index], Player);
                BindCurrentRoom(snapCamera: true);
            }
        }

        void BindCurrentRoom(bool snapCamera)
        {
            boundLevel = levelManager.Current;
            boundSquad = levelManager.Squad;
            if (boundLevel != null)
            {
                if (!levelManager.IsConnectedDungeon && boundLevel.exitDoor != null)
                    boundLevel.exitDoor.PlayerPassed += OnDoorPassed;
                if (boundLevel.altar != null)
                    boundLevel.altar.Interacted += OnAltarInteracted;
            }
            if (boundSquad != null)
            {
                boundSquad.AllDead += OnAllEnemiesDead;
                boundSquad.EnemyDied += OnEnemyDied;
            }
            if (cameraFollow != null && boundLevel != null)
            {
                cameraFollow.zoom = boundLevel.cameraZoom;
                if (snapCamera) cameraFollow.SnapToTarget();
            }
        }

        void TrackNextRoomEntry()
        {
            UntrackNextRoom();
            if (!levelManager.IsConnectedDungeon) return;
            int nextIndex = Flow.LevelIndex + 1;
            if (nextIndex >= levelManager.Rooms.Count) return;

            trackedNextRoom = levelManager.Rooms[nextIndex];
            trackedNextRoom.PlayerEntered += OnNextRoomEntered;
            trackedNextRoom.TrackPlayerEntry(Player.transform);
        }

        void UntrackNextRoom()
        {
            if (trackedNextRoom == null) return;
            trackedNextRoom.PlayerEntered -= OnNextRoomEntered;
            trackedNextRoom.StopTrackingPlayerEntry();
            trackedNextRoom = null;
        }

        void OnNextRoomEntered(LevelRoot _)
        {
            if (!Flow.DoorShouldBeOpen || trackedNextRoom == null
                || trackedNextRoom.levelIndex != Flow.LevelIndex + 1)
                return;
            UntrackNextRoom();
            Flow.OnDoorPassed();
        }

        void UnbindLevel()
        {
            UntrackNextRoom();
            if (boundLevel != null)
            {
                if (boundLevel.exitDoor != null) boundLevel.exitDoor.PlayerPassed -= OnDoorPassed;
                if (boundLevel.altar != null) boundLevel.altar.Interacted -= OnAltarInteracted;
            }
            if (boundSquad != null)
            {
                boundSquad.AllDead -= OnAllEnemiesDead;
                boundSquad.EnemyDied -= OnEnemyDied;
            }
            boundLevel = null;
            boundSquad = null;
        }

        void RefreshDoorAndAltar()
        {
            if (boundLevel == null) return;
            bool open = Flow.DoorShouldBeOpen;
            boundLevel.SetDoorsOpen(open);
            if (levelManager.IsConnectedDungeon && Flow.LevelIndex + 1 < levelManager.Rooms.Count)
            {
                var nextEntrance = levelManager.Rooms[Flow.LevelIndex + 1].entranceDoor;
                if (nextEntrance != null)
                {
                    if (open) nextEntrance.Open();
                    else nextEntrance.Close();
                }
            }
            if (boundLevel.altar != null) boundLevel.altar.SetAvailable(Flow.AltarAvailable);
        }

        void RequestChoice()
        {
            bool safeRoom = Flow.LevelIndex == 0;
            pendingOptions = safeRoom
                ? ChoiceGenerator.ForSafeRoom(config.armedWeapons, rng)
                : ChoiceGenerator.ForMathGate(Build, config.armedWeapons, rng);
            var request = new ChoiceRequest
            {
                Title = safeRoom ? SafeRoomTitle : MathGateTitle,
                Threat = safeRoom ? "" : ThreatEstimate.Format(config.levels[Flow.LevelIndex + 1]),
                ThreatInfo = safeRoom ? (ThreatSummary?)null : ThreatEstimate.Summarize(config.levels[Flow.LevelIndex + 1]),
                Options = pendingOptions,
            };
            PendingChoice = request;
            if (ChoiceRequested != null) ChoiceRequested.Invoke(request);
            else Debug.Log($"[GameManager] {request.Title} | {request.Threat} | {string.Join(" / ", pendingOptions.Select(o => o.DisplayName))}");
        }

        public void SubmitChoice(ChoiceOption option)
        {
            if (Flow.Phase != RunPhase.Choosing || pendingOptions == null || !pendingOptions.Contains(option)) return;
            Build.Apply(option);
            pendingOptions = null;
            PendingChoice = null;
            Flow.OnChoiceMade();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        /// <summary>"Menu Utama" from the pause menu or the end screen.</summary>
        public void GoToMainMenu() => Razef.UI.SceneFlow.LoadMainMenu();

        public RunSummary BuildSummary() => new RunSummary
        {
            PlayTime = PlayTime,
            Kills = Kills,
            WeaponName = Razef.Localization.Loc.WeaponName(Build.Weapon),
            BuffNames = Build.Buffs.Select(Razef.Localization.Loc.BuffName).ToArray(),
            Victory = Flow.Phase == RunPhase.Victory,
            BareHandRun = Flow.Phase == RunPhase.Victory && !Build.EverArmed,
        };

        void OnDoorPassed() => Flow.OnDoorPassed();
        void OnAltarInteracted() => Flow.OnAltarInteracted();
        void OnAllEnemiesDead() => Flow.OnAllEnemiesDead();
        void OnEnemyDied(EnemyBrain _) => Kills++;
        void OnPlayerDied(Health _) => Flow.OnPlayerDied();
        void OnPlayerDamaged(DamageInfo _, float amount) => Difficulty.RecordDamage(amount);

        // ---- Scripted checks (Unity MCP) ----

        public void DebugKillAllEnemies()
        {
            if (levelManager.Squad == null) return;
            foreach (var brain in levelManager.Squad.Members.ToList())
                brain.Health.ApplyDamage(new DamageInfo { Amount = 1e6f });
            // Scripted checks may read the phase before the next LateUpdate runs.
            if (Flow.ClearPending) Flow.CommitPendingClear(Player.Health.IsDead);
        }

        public void DebugInteractAltar() => Flow.OnAltarInteracted();

        public void DebugPassDoor()
        {
            if (levelManager.IsConnectedDungeon && Flow.DoorShouldBeOpen && Flow.LevelIndex + 1 < levelManager.Rooms.Count)
            {
                var next = levelManager.Rooms[Flow.LevelIndex + 1];
                Player.Controller.Teleport(next.playerSpawn.position, next.playerSpawn.rotation);
            }
            Flow.OnDoorPassed();
        }

        /// <summary>Debug-only (F1): jumps directly to any level (0 = Safe Room, 1–5 = Combat, 6 = Boss Arena)
        /// and teleports the player cleanly into that room.</summary>
        public void DebugJumpToLevel(int targetLevel)
        {
            if (Flow == null || Flow.IsTerminal || config == null || config.levels == null || config.levels.Length == 0)
                return;
            int clamped = Mathf.Clamp(targetLevel, 0, Mathf.Min(GameFlow.FinalLevel, config.levels.Length - 1));

            // Close any previous room's doors and clear lingering enemies before switching rooms.
            UnbindLevel();
            levelManager.ClearCurrentRoomEntities();
            if (levelManager.IsConnectedDungeon)
                foreach (var r in levelManager.Rooms)
                    r.SetDoorsOpen(false);

            isDebugJumping = true;
            try
            {
                Flow.DebugJumpToLevel(clamped);
            }
            finally
            {
                isDebugJumping = false;
            }

            if (levelManager.Current != null && levelManager.Current.playerSpawn != null)
            {
                Player.Controller.Teleport(levelManager.Current.playerSpawn.position, levelManager.Current.playerSpawn.rotation);
                if (cameraFollow != null) cameraFollow.SnapToTarget();
            }
        }
    }
}
