using System;
using System.Collections.Generic;
using Razef.AI;
using Razef.Combat;
using Razef.Levels;
using Razef.PCG;
using Razef.Player;
using UnityEngine;

namespace Razef.Core
{
    /// <summary>Manages both the connected BSP procedural dungeon (Game scene) and single-level loading (AISandbox/tests).</summary>
    public class LevelManager : MonoBehaviour
    {
        public Transform container;
        public DungeonGenerator dungeonGenerator;

        public LevelRoot Current { get; private set; }
        public LevelDefinition Definition { get; private set; }
        public EnemySquad Squad { get; private set; }
        /// <summary>DDA modifiers given to the next squad spawned (design doc §7.5); set by GameManager.</summary>
        public DifficultyModifiers Difficulty { get; set; } = DifficultyModifiers.Neutral;
        /// <summary>Squad Tactician constants (design doc §7.6); set by GameManager from GameConfig.</summary>
        public SquadTuning SquadTuning { get; set; }
        public IReadOnlyList<LevelRoot> Rooms => dungeonGenerator != null ? dungeonGenerator.RoomRoots : (IReadOnlyList<LevelRoot>)Array.Empty<LevelRoot>();
        public bool IsConnectedDungeon => dungeonGenerator != null && dungeonGenerator.RoomRoots.Count > 0;

        public event Action<LevelRoot> Loaded;

        public void BuildConnectedDungeon(GameConfig config, PlayerCombat player, int? seedOverride = null)
        {
            Unload();
            if (dungeonGenerator == null)
            {
                var parent = container != null ? container : transform;
                dungeonGenerator = parent.GetComponent<DungeonGenerator>() ?? parent.gameObject.AddComponent<DungeonGenerator>();
            }

            if (!dungeonGenerator.GenerateDungeon(config.dungeonTheme, seedOverride))
                return;

            var safeRoom = dungeonGenerator.RoomRoots[0];
            Current = safeRoom;
            Definition = config.levels[0];

            player.Controller.Teleport(safeRoom.playerSpawn.position, safeRoom.playerSpawn.rotation);
            BindRoomInteractions(safeRoom, player);
            Loaded?.Invoke(Current);
        }

        public void ActivateRoom(int levelIndex, LevelDefinition definition, PlayerCombat player)
        {
            if (dungeonGenerator == null || levelIndex < 0 || levelIndex >= dungeonGenerator.RoomRoots.Count)
                return;

            Definition = definition;
            Current = dungeonGenerator.RoomRoots[levelIndex];
            BindRoomInteractions(Current, player);
            SpawnSquad(Current, definition, player);
            Loaded?.Invoke(Current);
        }

        /// <summary>Debug-only: destroys living enemies, projectiles, and corpses in the current room before jumping.</summary>
        public void ClearCurrentRoomEntities()
        {
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsInactive.Include))
                Destroy(p.gameObject);
            foreach (var c in FindObjectsByType<Razef.Characters.Corpse>(FindObjectsInactive.Include))
                Destroy(c.gameObject);
            if (Squad != null)
            {
                foreach (var brain in Squad.Members)
                    if (brain != null) Destroy(brain.gameObject);
                Destroy(Squad);
                Squad = null;
            }
        }

        public void Load(LevelDefinition definition, PlayerCombat player)
        {
            Unload();
            Definition = definition;

            var instance = Instantiate(definition.prefab, container != null ? container : transform);
            instance.name = definition.prefab.name;
            Current = instance.GetComponent<LevelRoot>();
            Current.BuildNavMesh();

            player.Controller.Teleport(Current.playerSpawn.position, Current.playerSpawn.rotation);
            BindRoomInteractions(Current, player);
            SpawnSquad(Current, definition, player);

            Loaded?.Invoke(Current);
        }

        static void BindRoomInteractions(LevelRoot room, PlayerCombat player)
        {
            if (room.exitDoor != null) room.exitDoor.Bind(player.transform);
            if (room.entranceDoor != null) room.entranceDoor.Bind(player.transform);
            if (room.doors != null)
                foreach (var d in room.doors)
                    if (d != null) d.Bind(player.transform);
            if (room.altar != null) room.altar.Bind(player.Input, player.transform);
        }

        void SpawnSquad(LevelRoot room, LevelDefinition definition, PlayerCombat player)
        {
            Squad = room.gameObject.GetComponent<EnemySquad>() ?? room.gameObject.AddComponent<EnemySquad>();
            Squad.Initialize(room);
            Squad.Tokens.Gap = Difficulty.TokenGap;
            Squad.Skill = Difficulty.Skill;
            if (SquadTuning != null) Squad.Tuning = SquadTuning;
            int spawnIndex = 0;
            if (definition.enemies == null || room.enemySpawns == null || room.enemySpawns.Length == 0) return;

            foreach (var entry in definition.enemies)
            {
                for (int i = 0; i < entry.count; i++)
                {
                    var spawn = room.enemySpawns[spawnIndex++ % room.enemySpawns.Length];
                    Vector3 spawnPos = spawn.position;
                    if (UnityEngine.AI.NavMesh.SamplePosition(spawnPos, out var navHit, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
                        spawnPos = navHit.position;
                    var enemy = Instantiate(entry.enemy.prefab, spawnPos, Quaternion.LookRotation(Vector3.back), room.transform);
                    enemy.name = $"{entry.enemy.prefab.name}_{spawnIndex}";
                    var navAgent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (navAgent != null && navAgent.enabled && !navAgent.isOnNavMesh)
                        navAgent.Warp(spawnPos);
                    enemy.GetComponent<EnemyBrain>().Initialize(entry.enemy, Squad, room, player, Difficulty);
                }
            }
        }

        public void Unload()
        {
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsInactive.Include))
                Destroy(p.gameObject);
            // Corpses are detached from the level so they outlive the enemy; they still belong to this room.
            foreach (var c in FindObjectsByType<Razef.Characters.Corpse>(FindObjectsInactive.Include))
                Destroy(c.gameObject);

            if (dungeonGenerator != null && dungeonGenerator.RoomRoots.Count > 0)
            {
                dungeonGenerator.ClearDungeon();
            }
            else if (Current != null)
            {
                if (Current.navSurface != null) Current.navSurface.RemoveData();
                Destroy(Current.gameObject);
            }
            Current = null;
            Squad = null;
            Definition = null;
        }
    }
}
