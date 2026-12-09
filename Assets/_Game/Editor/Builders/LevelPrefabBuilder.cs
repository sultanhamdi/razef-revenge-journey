using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Levels;
using Razef.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Generates the Safe Room, Level 1–5 and Level 6 (boss) prefabs (design doc §6): the greybox gameplay layout, plus the
    /// hand-made art from <see cref="DressingPath"/> when it exists.</summary>
    public static class LevelPrefabBuilder
    {
        const string PrefabDir = "Assets/_Game/Prefabs/Levels";
        const string DressingDir = PrefabDir + "/Dressing";
        const string LevelDataDir = "Assets/_Game/Data/Levels";
        const string BlueOlive = "Assets/Blue Olive Studio/Magic Spellbook & Book Stand – Wizard Props/URP";
        const string DoorSlab = "Assets/DungeonModularPack/Prefabs/Wall_A.prefab"; // solid; Wall_B has an arch cut out

        /// <summary>A level's art: edited by hand, never written by this builder, nested into the level on every build.</summary>
        public static string DressingPath(string levelAsset) => $"{DressingDir}/{levelAsset}_Dressing.prefab";

        // Room interior: x −13..13, z −10..10. Walls 3 high, 1 thick. Door in the north wall, 3 wide.
        const float HalfX = 13f, HalfZ = 10f, WallHeight = 3f, DoorHeight = 12f, ObstacleHeight = 2f, DoorWidth = 3f;
        const float CoverOffset = 1.2f, MinCoverSide = 1.2f, MinCoverSpacing = 0.8f;
        static readonly Vector3 PlayerSpawn = new Vector3(0f, 0f, -8f);
        static readonly Vector3[] DefaultPatrol = { new Vector3(-10, 0, -6), new Vector3(10, 0, -6), new Vector3(10, 0, 7), new Vector3(-10, 0, 7) };

        struct Box
        {
            public Vector2 Center, Size;
            public Box(float x, float z, float sx, float sz) { Center = new Vector2(x, z); Size = new Vector2(sx, sz); }
            public bool Overlaps(Vector2 p, float margin) =>
                Mathf.Abs(p.x - Center.x) < Size.x * 0.5f + margin && Mathf.Abs(p.y - Center.y) < Size.y * 0.5f + margin;
            public Box Scaled(float k) => new Box(Center.x * k, Center.y * k, Size.x * k, Size.y * k);
        }

        struct Layout
        {
            public int Number;
            public string Asset;
            public Box[] Obstacles;
            public Vector3[] EnemySpawns;
            public Vector3 Altar;
            /// <summary>Room scale: the room, its obstacles, door and dressing grow by it, and so do the spawn, patrol and
            /// altar positions; characters, the altar and cover offsets keep their size. 0 means 1.</summary>
            public float Scale;
            public float K => Scale > 0f ? Scale : 1f;
        }

        static IEnumerable<Box> Mirror(params Box[] boxes)
        {
            foreach (var b in boxes)
            {
                yield return b;
                if (Mathf.Abs(b.Center.x) > 0.01f) yield return new Box(-b.Center.x, b.Center.y, b.Size.x, b.Size.y);
            }
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        static Layout[] Layouts() => new[]
        {
            new Layout { Number = 0, Asset = "Level_0_SafeRoom", Obstacles = new Box[0], EnemySpawns = new Vector3[0], Altar = V(0, 0) },
            // L1 The Basics — a couple of boxes, mostly open.
            new Layout { Number = 1, Asset = "Level_1", Altar = V(0, -5),
                Obstacles = Mirror(new Box(6, 2, 2, 2)).ToArray(),
                EnemySpawns = new[] { V(-5, 7), V(0, 8), V(5, 7) } },
            // L2 Introduction to Ranged — pillars around the centre.
            new Layout { Number = 2, Asset = "Level_2", Altar = V(0, -5),
                Obstacles = Mirror(new Box(3, 3, 1.5f, 1.5f), new Box(3, -1, 1.5f, 1.5f)).ToArray(),
                EnemySpawns = new[] { V(-7, 7), V(0, 8), V(7, 7) } },
            // L3 Tactical Cover — many partition walls.
            new Layout { Number = 3, Asset = "Level_3", Altar = V(0, -5),
                Obstacles = Mirror(new Box(8, 4, 5, 0.8f), new Box(4, 0, 0.8f, 4), new Box(9, -3, 4, 0.8f))
                    .Concat(new[] { new Box(0, 6, 6, 0.8f), new Box(0, -2, 4, 0.8f) }).ToArray(),
                EnemySpawns = new[] { V(-10, 7), V(10, 7), V(-3, 8), V(3, 8) } },
            // L4 The Ambush — simple mirror-symmetric maze.
            new Layout { Number = 4, Asset = "Level_4", Altar = V(0, -5),
                Obstacles = Mirror(new Box(4, 1, 0.8f, 10), new Box(8.5f, 2, 5, 0.8f), new Box(8.5f, -5, 5, 0.8f))
                    .Concat(new[] { new Box(0, 1, 2, 2) }).ToArray(),
                EnemySpawns = new[] { V(-9, 7), V(9, 7), V(0, 8), V(-6, 5), V(6, 5) } },
            // L5 The Final Swarm — corridor walls with a gap plus many pillars.
            new Layout { Number = 5, Asset = "Level_5", Altar = V(0, -5),
                Obstacles = Mirror(new Box(6, 4.5f, 0.8f, 7), new Box(6, -3.5f, 0.8f, 5),
                        new Box(9.5f, 5, 1.2f, 1.2f), new Box(9.5f, -4, 1.2f, 1.2f), new Box(2.5f, 3, 1.2f, 1.2f), new Box(2.5f, -2, 1.2f, 1.2f))
                    .ToArray(),
                EnemySpawns = new[] { V(-9.5f, 8), V(9.5f, 8), V(0, 8), V(-3, 6), V(3, 6) } },
            // L6 The Dragon's Lair (not in the GDD, design doc §18) — an open arena 1.5× the other rooms (39 × 30) for the
            // 5 m dragon; four pillars block the fire breath. Positions below are in the standard room and scale with it.
            new Layout { Number = 6, Asset = "Level_6", Altar = V(0, -5), Scale = 1.5f,
                Obstacles = Mirror(new Box(6, 3, 1.6f, 1.6f), new Box(6, -3.5f, 1.6f, 1.6f)).ToArray(),
                EnemySpawns = new[] { V(0, 6) } },
        };

        [MenuItem("Razef/Build/Levels")]
        static void BuildMenu() => BuildAll(true);

        [MenuItem("Razef/Build/Dungeon Theme")]
        public static void BuildDungeonTheme()
        {
            const string altarPath = PrefabDir + "/Altar.prefab";
            const string themePath = "Assets/_Game/Data/DungeonTheme.asset";
            const string configPath = "Assets/_Game/Data/GameConfig.asset";

            var altarRoot = new GameObject("AltarRoot");
            var altar = BuildAltar(altarRoot.transform);
            // Save the Altar child as its own prefab, then clean up temporary parent.
            var altarPrefab = PrefabUtility.SaveAsPrefabAsset(altar.gameObject, altarPath);
            Object.DestroyImmediate(altarRoot);

            var theme = AssetDatabase.LoadAssetAtPath<DungeonTheme>(themePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<DungeonTheme>();
                AssetDatabase.CreateAsset(theme, themePath);
            }

            theme.floorTiles = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Tile_A.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Tile_B.prefab"),
            };
            theme.wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Wall_A.prefab");
            theme.archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Arch_A.prefab");
            theme.cornerPillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Pillar_A.prefab");
            theme.torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Torch_A.prefab");
            theme.floorCandlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Candles_01.prefab");
            theme.floorCandlePrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Candles_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Candles_02.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Candles_03.prefab"),
            };
            theme.doorSlabPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Wall_A.prefab");

            theme.stonePillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Pillar_B.prefab");
            theme.partitionWallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonModularPack/Prefabs/Wall_C.prefab");
            theme.alchemyTablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Table_01.prefab");
            theme.bookshelfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Cupboard_Preset_01.prefab");
            theme.barrelClusterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Barrels_Preset_01.prefab");

            theme.altarPrefab = altarPrefab;
            theme.deadEndDecorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Candles_01.prefab");
            theme.trapVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/FX_FirePool.prefab");
            theme.corridorWallDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Blue/BannerHangingBlue.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/General/ChainD.prefab"),
            };
            theme.corridorFloorDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/General/BarrelD.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Barrels_Preset_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Treasure_Chest_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Inferno_World_Free/Prefabs/Props/Vase_001.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Inferno_World_Free/Prefabs/Rocks/StoneSmall_005.prefab"),
            };
            theme.roomEdgeDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Shelf_Preset_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Table_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Chair_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Furniture/Cupboard_Preset_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Barrels_Preset_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Treasure_Chest_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Inferno_World_Free/Prefabs/Props/Vase_001.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Inferno_World_Free/Prefabs/Rocks/StoneSmall_002.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Inferno_World_Free/Prefabs/Rocks/StoneSmall_005.prefab"),
            };
            theme.tabletopDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Books_Preset_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Book_02.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Scroll_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Glass_Jar_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Flask_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Potion_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Mortar_01.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Multistory Dungeons 2/Prefabs/Props/Books And Alchemy/Retort_Preset_01.prefab"),
            };
            theme.spikeTrapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Traps/SpikeTrapD.prefab");
            theme.swingTrapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Traps/SwingTrapD.prefab");
            theme.spearTrapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Traps/SpearD.prefab");
            theme.bladeTrapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Traps/Blade01D.prefab");
            theme.floorTrapDoorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Dungeon Pack/Prefabs/Traps/TrapDoor.prefab");
            EditorUtility.SetDirty(theme);

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
            if (config != null)
            {
                config.dungeonTheme = theme;
                EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();
        }

        public static void BuildAll(bool overwrite)
        {
            foreach (var layout in Layouts())
            {
                string path = $"{PrefabDir}/{layout.Asset}.prefab";
                if (overwrite || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) BuildLevel(layout, path);

                var def = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelDataDir}/{layout.Asset}.asset");
                if (def != null)
                {
                    def.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    EditorUtility.SetDirty(def);
                }
            }
            AssetDatabase.SaveAssets();
        }

        static void BuildLevel(Layout layout, string path)
        {
            var floorMat = GreyboxMaterials.Get("Floor", new Color(0.55f, 0.55f, 0.58f));
            var wallMat = GreyboxMaterials.Get("Wall", new Color(0.32f, 0.30f, 0.30f));
            var obstacleMat = GreyboxMaterials.Get("Obstacle", new Color(0.50f, 0.33f, 0.18f));

            var root = new GameObject(layout.Asset);
            var level = root.AddComponent<LevelRoot>();
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            level.navSurface = surface;

            float k = layout.K;
            level.cameraZoom = 1f + (k - 1f) * 0.5f; // pull back half as much as the room grew: the arena reads, characters stay readable
            var geometry = Child(root.transform, "Geometry", Vector3.zero);
            geometry.localScale = Vector3.one * k;
            Block(geometry, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(HalfX * 2f, 1f, HalfZ * 2f), floorMat, Layers.Default, walkable: true);
            Block(geometry, "Corridor", new Vector3(0f, -0.5f, HalfZ + 2f), new Vector3(DoorWidth, 1f, 3f), floorMat, Layers.Default, walkable: true);
            Wall(geometry, "Wall_S", new Vector3(0f, WallHeight / 2f, -HalfZ - 0.5f), new Vector3(HalfX * 2f + 2f, WallHeight, 1f), wallMat);
            Wall(geometry, "Wall_W", new Vector3(-HalfX - 0.5f, WallHeight / 2f, 0f), new Vector3(1f, WallHeight, HalfZ * 2f + 2f), wallMat);
            Wall(geometry, "Wall_E", new Vector3(HalfX + 0.5f, WallHeight / 2f, 0f), new Vector3(1f, WallHeight, HalfZ * 2f + 2f), wallMat);
            float segment = HalfX + 1f - DoorWidth / 2f;
            float segmentCenter = DoorWidth / 2f + segment / 2f;
            Wall(geometry, "Wall_N_L", new Vector3(-segmentCenter, WallHeight / 2f, HalfZ + 0.5f), new Vector3(segment, WallHeight, 1f), wallMat);
            Wall(geometry, "Wall_N_R", new Vector3(segmentCenter, WallHeight / 2f, HalfZ + 0.5f), new Vector3(segment, WallHeight, 1f), wallMat);
            Wall(geometry, "Wall_Corridor_L", new Vector3(-DoorWidth / 2f - 0.5f, WallHeight / 2f, HalfZ + 2f), new Vector3(1f, WallHeight, 3f), wallMat);
            Wall(geometry, "Wall_Corridor_R", new Vector3(DoorWidth / 2f + 0.5f, WallHeight / 2f, HalfZ + 2f), new Vector3(1f, WallHeight, 3f), wallMat);

            for (int i = 0; i < layout.Obstacles.Length; i++)
            {
                var b = layout.Obstacles[i];
                Wall(geometry, $"Obstacle_{i}", new Vector3(b.Center.x, ObstacleHeight / 2f, b.Center.y), new Vector3(b.Size.x, ObstacleHeight, b.Size.y), obstacleMat);
            }

            // The greybox keeps its colliders (Obstacle layer = sight, projectile and melee blockers); the art only replaces its look.
            var dressing = AssetDatabase.LoadAssetAtPath<GameObject>(DressingPath(layout.Asset));
            if (dressing != null)
            {
                foreach (var r in geometry.GetComponentsInChildren<Renderer>()) r.enabled = false;
                var art = (GameObject)PrefabUtility.InstantiatePrefab(dressing, root.transform);
                art.name = "Dressing";
                art.transform.localScale = Vector3.one * k;
                foreach (var light in art.GetComponentsInChildren<Light>(true)) light.range *= k; // a light's range ignores scale
            }

            level.exitDoor = BuildDoor(root.transform, layout.Number == 0, k);
            level.altarPoint = Child(root.transform, "AltarPoint", layout.Altar * k);
            level.altar = BuildAltar(level.altarPoint);
            level.playerSpawn = Child(root.transform, "PlayerSpawn", PlayerSpawn * k);

            var spawns = Child(root.transform, "EnemySpawns", Vector3.zero);
            level.enemySpawns = layout.EnemySpawns.Select((p, i) => Child(spawns, $"Spawn_{i}", p * k)).ToArray();

            var patrol = Child(root.transform, "PatrolPoints", Vector3.zero);
            level.patrolPoints = layout.Number == 0 ? new Transform[0] : DefaultPatrol.Select((p, i) => Child(patrol, $"Patrol_{i}", p * k)).ToArray();

            var covers = Child(root.transform, "CoverPoints", Vector3.zero);
            int coverIndex = 0;
            var hiddenMat = GreyboxMaterials.GetUnlit("Debug_CoverHidden", new Color(0.2f, 0.9f, 0.3f));
            var exposedMat = GreyboxMaterials.GetUnlit("Debug_CoverExposed", new Color(0.95f, 0.2f, 0.2f));
            foreach (var p in CoverPositions(layout.Obstacles.Select(b => b.Scaled(k)).ToArray(), k))
            {
                var cover = Child(covers, $"Cover_{coverIndex++}", new Vector3(p.x, 0f, p.y)).gameObject;
                cover.AddComponent<CoverPoint>();
                var marker = PrefabBuilder.Primitive(PrimitiveType.Sphere, "DebugMarker", cover.transform, new Vector3(0f, 0.25f, 0f),
                    Vector3.one * 0.4f, hiddenMat);
                marker.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marker.SetActive(false);
                var view = cover.AddComponent<Razef.DebugTools.CoverPointDebugView>();
                view.marker = marker.GetComponent<MeshRenderer>();
                view.hiddenMaterial = hiddenMat;
                view.exposedMaterial = exposedMat;
            }

            PrefabBuilder.Save(root, path);
        }

        /// <summary>One point 1.2 off the middle of every obstacle face that is at least 1.2 long, kept inside the room,
        /// clear of other obstacles and at least 0.8 from another cover point.</summary>
        static IEnumerable<Vector2> CoverPositions(Box[] obstacles, float roomScale)
        {
            var placed = new List<Vector2>();
            foreach (var p in RawCoverPositions(obstacles, roomScale))
            {
                if (placed.Any(q => Vector2.Distance(p, q) < MinCoverSpacing)) continue;
                placed.Add(p);
            }
            return placed;
        }

        static IEnumerable<Vector2> RawCoverPositions(Box[] obstacles, float roomScale)
        {
            foreach (var b in obstacles)
            {
                var candidates = new List<Vector2>();
                if (b.Size.y >= MinCoverSide)
                {
                    candidates.Add(b.Center + new Vector2(b.Size.x / 2f + CoverOffset, 0f));
                    candidates.Add(b.Center - new Vector2(b.Size.x / 2f + CoverOffset, 0f));
                }
                if (b.Size.x >= MinCoverSide)
                {
                    candidates.Add(b.Center + new Vector2(0f, b.Size.y / 2f + CoverOffset));
                    candidates.Add(b.Center - new Vector2(0f, b.Size.y / 2f + CoverOffset));
                }
                foreach (var c in candidates)
                {
                    if (Mathf.Abs(c.x) > HalfX * roomScale - 0.7f || Mathf.Abs(c.y) > HalfZ * roomScale - 0.7f) continue;
                    if (obstacles.Any(o => o.Overlaps(c, 0.5f))) continue;
                    yield return c;
                }
            }
        }

        static Door BuildDoor(Transform parent, bool startOpen, float roomScale)
        {
            var doorRoot = Child(parent, "ExitDoor", new Vector3(0f, 0f, HalfZ + 0.5f) * roomScale);
            doorRoot.localScale = Vector3.one * roomScale; // the panel's slide and pass zone are door-local, so they scale too
            var door = doorRoot.gameObject.AddComponent<Door>();
            var panel = Wall(doorRoot, "Panel", new Vector3(0f, DoorHeight / 2f, 0f), new Vector3(DoorWidth, DoorHeight, 0.5f),
                GreyboxMaterials.Get("Door", new Color(0.62f, 0.62f, 0.66f)));
            // The cube keeps blocking the doorway (Obstacle layer); a dungeon wall slab is what the player sees, sliding
            // into the floor with it. Wall_A is 4×4×0.2 with its pivot at the bottom-left.
            panel.GetComponent<Renderer>().enabled = false;
            var slab = Prop(DoorSlab, panel.transform, "Slab");
            slab.transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);
            slab.transform.localScale = new Vector3(0.25f, 0.25f, 5f);
            door.panel = panel.transform;
            door.startOpen = startOpen;
            door.openOffset = new Vector3(0f, -DoorHeight - 0.1f, 0f);
            door.passZone = new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(DoorWidth, 2f, 1.5f));
            AddCorridorCap(doorRoot);
            return door;
        }

        /// <summary>The door corridor (3 m long, door-local z 0..3) has no end wall. An invisible Obstacle box closes it
        /// behind the pass zone, so the over-the-shoulder camera can't back out of the level through an open door.
        /// Public so the hand-edited level prefabs can get it without a rebuild.</summary>
        public static void AddCorridorCap(Transform doorRoot)
        {
            var old = doorRoot.Find("CorridorCap");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var cap = Child(doorRoot, "CorridorCap", new Vector3(0f, DoorHeight * 0.5f, 3.25f));
            cap.gameObject.layer = Layers.Obstacle;
            cap.gameObject.AddComponent<BoxCollider>().size = new Vector3(DoorWidth + 2f, DoorHeight, 0.5f);
        }

        static Altar BuildAltar(Transform parent)
        {
            var altar = Child(parent, "Altar", Vector3.zero).gameObject.AddComponent<Altar>();
            altar.gameObject.layer = Layers.Obstacle;
            var collider = altar.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.95f, 0.14f);
            collider.size = new Vector3(3.2f, 1.9f, 1.25f);
            var navModifier = altar.gameObject.AddComponent<NavMeshModifier>();
            navModifier.overrideArea = true;
            navModifier.area = 1;
            var visual = Child(altar.transform, "Visual", Vector3.zero).gameObject;
            // GDD §6.4: a wooden lectern holding a giant open grimoire, flanked by candelabra, golden light rising.
            // Keep the altar orientation consistent with the Safe Room base design.
            var lectern = Prop($"{BlueOlive}/Magic Book-Stand.prefab", visual.transform, "Lectern");
            lectern.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            lectern.transform.localScale = Vector3.one * 1.35f;
            var book = Prop($"{BlueOlive}/Magic Book-Opened.prefab", visual.transform, "Grimoire");
            book.transform.localPosition = new Vector3(0f, 1.45f, 0.1f);
            book.transform.localRotation = Quaternion.Euler(0f, 90f, 330f);
            book.transform.localScale = Vector3.one * 1.35f;
            for (int side = -1; side <= 1; side += 2)
            {
                var candles = Prop($"{BlueOlive}/Floor Candle Holder.prefab", visual.transform, side < 0 ? "Candelabra_L" : "Candelabra_R");
                candles.transform.localPosition = new Vector3(side * 1.25f, 0f, 0.35f);
                candles.transform.localScale = Vector3.one * 0.8f;
            }

            var particles = new GameObject("Glow").AddComponent<ParticleSystem>();
            particles.transform.SetParent(visual.transform, false);
            particles.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            particles.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = particles.main;
            main.startColor = new Color(1f, 0.85f, 0.3f, 0.9f);
            main.startLifetime = 1.2f;
            main.startSpeed = 1.5f;
            main.startSize = 0.15f;
            main.loop = true;
            var emission = particles.emission;
            emission.rateOverTime = 15f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = 0.4f;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = BossBuilder.AdditiveGlow();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            altar.visual = visual;
            return altar;
        }

        /// <summary>A vendor prop as a nested prefab: no colliders (gameplay uses the greybox colliders and distances),
        /// and URP metallic copies of its materials.</summary>
        static GameObject Prop(string path, Transform parent, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            go.name = name;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.shader.name == "Universal Render Pipeline/Lit" ? CharacterBuilder.PropMaterial(m) : m).ToArray();
            return go;
        }

        static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        static GameObject Wall(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            Block(parent, name, position, size, material, Layers.Obstacle, walkable: false);

        static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, int layer, bool walkable)
        {
            var go = PrefabBuilder.Primitive(PrimitiveType.Cube, name, parent, position, size, material, keepCollider: true);
            go.layer = layer;
            go.isStatic = true;
            if (!walkable)
            {
                var modifier = go.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = 1; // Not Walkable
            }
            return go;
        }
    }
}
