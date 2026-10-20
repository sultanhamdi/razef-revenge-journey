using System;
using Razef.AI;
using Razef.Combat;
using Razef.Levels;
using Razef.Player;
using UnityEngine;

namespace Razef.Core
{
    /// <summary>Swaps level prefabs in the single Game scene: bake NavMesh, place the player, spawn the squad.</summary>
    public class LevelManager : MonoBehaviour
    {
        public Transform container;

        public LevelRoot Current { get; private set; }
        public LevelDefinition Definition { get; private set; }
        public EnemySquad Squad { get; private set; }

        public event Action<LevelRoot> Loaded;

        public void Load(LevelDefinition definition, PlayerCombat player)
        {
            Unload();
            Definition = definition;

            var instance = Instantiate(definition.prefab, container != null ? container : transform);
            instance.name = definition.prefab.name;
            Current = instance.GetComponent<LevelRoot>();
            Current.BuildNavMesh();

            player.Controller.Teleport(Current.playerSpawn.position, Current.playerSpawn.rotation);
            Current.exitDoor.Bind(player.transform);
            Current.altar.Bind(player.Input, player.transform);

            Squad = instance.AddComponent<EnemySquad>();
            Squad.Initialize(Current);
            int spawnIndex = 0;
            foreach (var entry in definition.enemies)
            {
                for (int i = 0; i < entry.count; i++)
                {
                    var spawn = Current.enemySpawns[spawnIndex++ % Current.enemySpawns.Length];
                    var enemy = Instantiate(entry.enemy.prefab, spawn.position, Quaternion.LookRotation(Vector3.back), instance.transform);
                    enemy.name = $"{entry.enemy.prefab.name}_{spawnIndex}";
                    enemy.GetComponent<EnemyBrain>().Initialize(entry.enemy, Squad, Current, player);
                }
            }

            Loaded?.Invoke(Current);
        }

        public void Unload()
        {
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsInactive.Include))
                Destroy(p.gameObject);
            // Corpses are detached from the level so they outlive the enemy; they still belong to this room.
            foreach (var c in FindObjectsByType<Razef.Characters.Corpse>(FindObjectsInactive.Include))
                Destroy(c.gameObject);
            if (Current != null)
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
