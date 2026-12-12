using System.Collections.Generic;
using Razef.AI;
using Razef.Combat;
using Razef.Levels;
using Razef.Stats;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Generates every gameplay data asset from the values in docs/razef-design.md.</summary>
    public static class DataAssetBuilder
    {
        const string WeaponDir = "Assets/_Game/Data/Weapons";
        const string BuffDir = "Assets/_Game/Data/Buffs";
        const string IconsDir = "Assets/_Game/Textures/Icons";

        const string EnemyDir = "Assets/_Game/Data/Enemies";
        const string LevelDir = "Assets/_Game/Data/Levels";
        const string ConfigPath = "Assets/_Game/Data/GameConfig.asset";

        [MenuItem("Razef/Build/Data Assets")]
        static void BuildMenu()
        {
            BuildWeaponsAndBuffs(true);
            BuildEnemiesLevelsConfig(true);
        }

        public static void BuildEnemiesLevelsConfig(bool overwrite)
        {
            var enemies = new Dictionary<string, EnemyDefinition>();
            void Enemy(string id, string asset, string name, EnemyArchetype archetype, bool elite,
                float hp, float damage, float speed, float range, float fov, float view, float cooldown, float windup,
                float projectileSpeed, float scale, Color color)
            {
                var e = BuilderUtil.LoadOrCreate<EnemyDefinition>($"{EnemyDir}/Enemy_{asset}.asset", overwrite, out var existing);
                if (e == null) { enemies[id] = existing; return; }
                e.id = id;
                e.displayName = name;
                e.archetype = archetype;
                e.isElite = elite;
                e.maxHP = hp;
                e.damage = damage;
                e.moveSpeed = speed;
                e.attackRange = range;
                e.fovAngle = fov;
                e.viewDistance = view;
                e.attackCooldown = cooldown;
                e.windup = windup;
                e.projectileSpeed = projectileSpeed;
                e.scale = scale;
                e.color = color;
                e.tuning = new UtilityTuning(); // regenerate from code defaults (design doc §7.3)
                EditorUtility.SetDirty(e);
                enemies[id] = e;
            }

            // Design doc §7.1.
            Enemy("vanguard", "Vanguard", "Vanguard", EnemyArchetype.Vanguard, false,
                60f, 15f, 3.5f, 2f, 110f, 12f, 1.5f, 0.4f, 0f, 1.15f, new Color(0.85f, 0.20f, 0.20f));
            Enemy("vanguard_elite", "VanguardElite", "Vanguard Elite", EnemyArchetype.Vanguard, true,
                120f, 20f, 3.5f, 2f, 110f, 12f, 1.5f, 0.4f, 0f, 1.3f, new Color(0.50f, 0.05f, 0.08f));
            Enemy("shooter", "Shooter", "Shooter", EnemyArchetype.Shooter, false,
                40f, 10f, 4f, 12f, 90f, 18f, 1.2f, 0f, 12f, 1f, new Color(0.95f, 0.85f, 0.20f));
            Enemy("flanker", "Flanker", "Flanker", EnemyArchetype.Flanker, false,
                30f, 12f, 6f, 1.5f, 140f, 12f, 1.0f, 0.2f, 0f, 0.8f, new Color(0.60f, 0.25f, 0.80f));

            // Level 6 boss (design doc §18). Not in the GDD: every number here is [Asumsi], tuned against a late-game build.
            // attackRange/cooldown/windup mirror the claw; the strikes themselves live in `boss`. Scale 2.5: a 5 m hitbox
            // (radius 1.25) under a model about 5 m tall; the strike ranges grew with it, in an arena 1.5× the others.
            Enemy("dragon", "Dragon", "Naga", EnemyArchetype.Dragon, true,
                700f, 22f, 3f, 4.5f, 360f, 60f, 1.6f, 0.5f, 0f, 2.5f, new Color(0.85f, 0.30f, 0.10f));
            if (enemies["dragon"] is EnemyDefinition dragon && overwrite)
            {
                dragon.knockbackScale = 0.15f;
                var old = dragon.boss ?? new BossTuning();
                dragon.boss = new BossTuning
                {
                    claw = new AreaStrike { damage = 22f, range = 4.5f, angle = 120f, windup = 0.5f, cooldown = 1.6f, animIndex = 0, vfx = old.claw?.vfx },
                    breath = new AreaStrike { damage = 18f, range = 10f, angle = 60f, windup = 0.9f, cooldown = 4f, animIndex = 1, vfx = old.breath?.vfx },
                    gust = new AreaStrike { damage = 10f, range = 6f, angle = 360f, windup = 0.6f, cooldown = 5f, knockback = 12f, animIndex = 2, vfx = old.gust?.vfx },
                    firePoolPrefab = old.firePoolPrefab,
                };
                EditorUtility.SetDirty(dragon);
            }

            var levels = new List<LevelDefinition>();
            void Level(int number, string asset, string name, params (string id, int count)[] composition)
            {
                var l = BuilderUtil.LoadOrCreate<LevelDefinition>($"{LevelDir}/{asset}.asset", overwrite, out var existing);
                if (l == null) { levels.Add(existing); return; }
                l.levelNumber = number;
                l.displayName = name;
                var list = new List<EnemyEntry>();
                foreach (var (id, count) in composition) list.Add(new EnemyEntry { enemy = enemies[id], count = count });
                l.enemies = list.ToArray();
                EditorUtility.SetDirty(l);
                levels.Add(l);
            }

            // Design doc §6 / GDD §4.
            Level(0, "Level_0_SafeRoom", "Safe Room");
            Level(1, "Level_1", "The Basics", ("vanguard", 3));
            Level(2, "Level_2", "Introduction to Ranged", ("vanguard", 2), ("shooter", 1));
            Level(3, "Level_3", "Tactical Cover", ("vanguard", 1), ("shooter", 3));
            Level(4, "Level_4", "The Ambush", ("vanguard", 2), ("shooter", 1), ("flanker", 2));
            Level(5, "Level_5", "The Final Swarm", ("vanguard_elite", 2), ("shooter", 2), ("flanker", 1));
            Level(6, "Level_6", "The Dragon's Lair", ("dragon", 1)); // not in the GDD (design doc §18)

            var config = BuilderUtil.LoadOrCreate<Razef.Core.GameConfig>(ConfigPath, overwrite, out _);
            if (config != null)
            {
                WeaponDefinition W(string asset) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{WeaponDir}/Weapon_{asset}.asset");
                config.levels = levels.ToArray();
                config.fists = W("Fists");
                config.armedWeapons = new[] { W("Sword"), W("Bow"), W("Spear"), W("Hammer"), W("Staff") };
                config.clearHealPercent = 0.3f;
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
        }

        public static void BuildWeaponsAndBuffs(bool overwrite)
        {
            var buffs = new Dictionary<string, BuffDefinition>();
            void Buff(string id, string asset, string name, string benefit, string tradeoff, bool unique, params StatModifier[] mods)
            {
                var path = $"{BuffDir}/Buff_{asset}.asset";
                var b = BuilderUtil.LoadOrCreate<BuffDefinition>(path, overwrite, out var existing);
                if (b == null) { buffs[id] = existing; return; }
                b.id = id;
                b.displayName = name;
                b.benefitText = benefit;
                b.tradeoffText = tradeoff;
                b.isUniqueEffect = unique;
                b.modifiers = mods;
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsDir}/Buffs/icon_buff_{id}.png");
                if (icon != null) b.icon = icon;
                EditorUtility.SetDirty(b);
                buffs[id] = b;
            }

            // Design doc §5.2.
            Buff("bloodthirsty", "Bloodthirsty", "Bloodthirsty", "Lifesteal +5%", "Max HP ×0,7", false,
                M(StatType.Lifesteal, ModifierOp.Add, 0.05f), M(StatType.MaxHP, ModifierOp.Multiply, 0.7f));
            Buff("dual_wield", "DualWield", "Dual Wield", "Jeda serangan ×0,5", "Defense −40 poin", false,
                M(StatType.AttackCooldown, ModifierOp.Multiply, 0.5f), M(StatType.Defense, ModifierOp.Add, -0.40f));
            Buff("heavy_blade", "HeavyBlade", "Heavy Blade", "Damage ×1,7", "Move ×0,75", false,
                M(StatType.Damage, ModifierOp.Multiply, 1.7f), M(StatType.MoveMultiplier, ModifierOp.Multiply, 0.75f));
            Buff("spread_shot", "SpreadShot", "Spread Shot", "3 proyektil", "Damage ×0,5", true,
                M(StatType.ProjectileCount, ModifierOp.Set, 3f), M(StatType.Damage, ModifierOp.Multiply, 0.5f));
            Buff("sniper_string", "SniperString", "Sniper String", "Damage ×2,5", "Jeda serangan ×1,6", false,
                M(StatType.Damage, ModifierOp.Multiply, 2.5f), M(StatType.AttackCooldown, ModifierOp.Multiply, 1.6f));
            Buff("agility_draw", "AgilityDraw", "Agility Draw", "Move ×1,3", "Damage ×0,7", false,
                M(StatType.MoveMultiplier, ModifierOp.Multiply, 1.3f), M(StatType.Damage, ModifierOp.Multiply, 0.7f));
            Buff("phalanx_stance", "PhalanxStance", "Phalanx Stance", "Defense +60 poin", "Move ×0,6", false,
                M(StatType.Defense, ModifierOp.Add, 0.60f), M(StatType.MoveMultiplier, ModifierOp.Multiply, 0.6f));
            Buff("long_reach", "LongReach", "Long Reach", "Range ×1,75", "Jeda serangan ×1,3", false,
                M(StatType.Range, ModifierOp.Multiply, 1.75f), M(StatType.AttackCooldown, ModifierOp.Multiply, 1.3f));
            Buff("lightning_thrust", "LightningThrust", "Lightning Thrust", "Jeda serangan ×0,3", "Damage ×0,6", false,
                M(StatType.AttackCooldown, ModifierOp.Multiply, 0.3f), M(StatType.Damage, ModifierOp.Multiply, 0.6f));
            Buff("earthquake", "Earthquake", "Earthquake", "Radius AoE ×2,0", "Damage ×0,6", false,
                M(StatType.AoERadius, ModifierOp.Multiply, 2.0f), M(StatType.Damage, ModifierOp.Multiply, 0.6f));
            Buff("berserker_smash", "BerserkerSmash", "Berserker Smash", "Damage ×2,2", "Defense −50 poin", false,
                M(StatType.Damage, ModifierOp.Multiply, 2.2f), M(StatType.Defense, ModifierOp.Add, -0.50f));
            Buff("lightweight_alloy", "LightweightAlloy", "Lightweight Alloy", "Penalti Move Palu dihapus (Move normal)", "Knockback = 0", true,
                M(StatType.MovePercent, ModifierOp.Set, 0f), M(StatType.Knockback, ModifierOp.Set, 0f));
            Buff("overcharge", "Overcharge", "Overcharge", "Damage ×2,0", "Jeda cast +1,0 s", false,
                M(StatType.Damage, ModifierOp.Multiply, 2.0f), M(StatType.CastDelay, ModifierOp.Add, 1.0f));
            Buff("mana_shield", "ManaShield", "Mana Shield", "Defense +50 poin", "Damage ×0,6", false,
                M(StatType.Defense, ModifierOp.Add, 0.50f), M(StatType.Damage, ModifierOp.Multiply, 0.6f));
            Buff("homing_missile", "HomingMissile", "Homing Missile", "Proyektil mengejar target (45°)", "Damage ×0,6", true,
                M(StatType.HomingAngle, ModifierOp.Set, 45f), M(StatType.Damage, ModifierOp.Multiply, 0.6f));

            void Weapon(string id, string asset, string name, Color color, AttackType type,
                float damage, float cooldown, float range, float move, float defense,
                float aoe = 0f, float castDelay = 0f, float knockback = 0f, float projectileSpeed = 0f,
                float arc = 0f, float pierceWidth = 0f, float spread = 0f, bool unarmed = false, string[] buffIds = null,
                string attackVfx = null, string hitVfx = null, string projectileAsset = null,
                float windup = 0f, int anim = 0, float hitStop = 0f, float hitShake = 0f, bool leftHand = false)
            {
                var path = $"{WeaponDir}/Weapon_{asset}.asset";
                var w = BuilderUtil.LoadOrCreate<WeaponDefinition>(path, overwrite, out _);
                if (w == null) return;
                w.id = id;
                w.displayName = name;
                w.color = color;
                w.attackType = type;
                w.damage = damage;
                w.attackCooldown = cooldown;
                w.range = range;
                w.movePercent = move;
                w.defense = defense;
                w.aoeRadius = aoe;
                w.castDelay = castDelay;
                w.knockback = knockback;
                w.projectileSpeed = projectileSpeed;
                w.arcAngle = arc;
                w.pierceWidth = pierceWidth;
                w.spreadAngle = spread;
                w.isUnarmed = unarmed;
                w.windup = windup;
                w.attackAnimation = anim;
                w.hitStop = hitStop; // spec 2026-12-08 konfirmasi kena §3.4
                w.hitShake = hitShake;
                w.heldInLeftHand = leftHand; // spec 2026-12-08 pose busur §2.2
                GameObject ResolveVfx(string pathOrName)
                {
                    if (string.IsNullOrEmpty(pathOrName)) return null;
                    if (pathOrName.EndsWith(".prefab"))
                    {
                        var p = AssetDatabase.LoadAssetAtPath<GameObject>(pathOrName);
                        if (p != null) return p;
                    }
                    var direct = AssetDatabase.LoadAssetAtPath<GameObject>(pathOrName);
                    if (direct != null) return direct;
                    return AssetDatabase.LoadAssetAtPath<GameObject>($"{VFXBuilder.VfxPrefabDir}/{pathOrName}.prefab");
                }

                w.attackVfxPrefab = ResolveVfx(attackVfx);
                w.hitVfxPrefab = ResolveVfx(hitVfx);
                if (!string.IsNullOrEmpty(projectileAsset))
                {
                    var pGo = AssetDatabase.LoadAssetAtPath<GameObject>(projectileAsset);
                    if (pGo != null) w.projectilePrefab = pGo.GetComponent<Projectile>();
                }
                var list = new List<BuffDefinition>();
                foreach (var b in buffIds ?? new string[0]) list.Add(buffs[b]);
                w.buffs = list.ToArray();
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsDir}/Weapons/icon_weapon_{id}.png");
                if (icon != null) w.icon = icon;
                EditorUtility.SetDirty(w);
            }

            // Design doc §3.2 (Tinju) and §4.
            Weapon("fists", "Fists", "Tinju", new Color(0.95f, 0.78f, 0.62f), AttackType.MeleeArc,
                damage: 10f, cooldown: 0.4f, range: 1.5f, move: 0f, defense: 0f, arc: 90f, unarmed: true,
                attackVfx: null, // swing trail instead (spec 2026-12-08)
                hitVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Plain/CFXR4 Sword Hit PLAIN (Cross).prefab",
                windup: 0.10f, anim: 0, hitStop: 0.03f);
            Weapon("sword", "Sword", "Pedang", new Color(0.80f, 0.82f, 0.88f), AttackType.MeleeArc,
                damage: 15f, cooldown: 0.5f, range: 2.5f, move: 0f, defense: 0.10f, arc: 90f,
                buffIds: new[] { "bloodthirsty", "dual_wield", "heavy_blade" },
                attackVfx: null, // swing trail instead (spec 2026-12-08)
                hitVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Plain/CFXR4 Sword Hit PLAIN (Cross).prefab",
                windup: 0.12f, anim: 0, hitStop: 0.05f);
            Weapon("bow", "Bow", "Panah", new Color(0.35f, 0.75f, 0.35f), AttackType.Projectile,
                damage: 18f, cooldown: 0.6f, range: WeaponDefinition.UnlimitedRange, move: 0.15f, defense: -0.15f, projectileSpeed: 35f, spread: 30f,
                buffIds: new[] { "spread_shot", "sniper_string", "agility_draw" },
                attackVfx: null,
                hitVfx: "Assets/Free Slash VFX/Prefabs/Impact.prefab",
                projectileAsset: "Assets/_Game/Prefabs/Projectiles/ArrowProjectile.prefab",
                windup: 0.10f, anim: 1, leftHand: true);
            Weapon("spear", "Spear", "Tombak", new Color(0.95f, 0.55f, 0.20f), AttackType.Pierce,
                damage: 18f, cooldown: 0.8f, range: 4.5f, move: -0.05f, defense: 0f, pierceWidth: 1f,
                buffIds: new[] { "phalanx_stance", "long_reach", "lightning_thrust" },
                attackVfx: "Assets/_Game/Prefabs/VFX/VFX_SpearThrust_Clean.prefab",
                hitVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Fire/CFXR4 Sword Hit FIRE (Cross).prefab",
                windup: 0.20f, anim: 1, hitStop: 0.05f);
            Weapon("hammer", "Hammer", "Palu", new Color(0.45f, 0.45f, 0.50f), AttackType.Radial,
                damage: 30f, cooldown: 1.5f, range: 3.5f, move: -0.20f, defense: 0.20f, aoe: 3.5f, knockback: 8f,
                buffIds: new[] { "earthquake", "berserker_smash", "lightweight_alloy" },
                attackVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab",
                hitVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR Hit D 3D (Yellow).prefab",
                windup: 0.35f, anim: 2, hitStop: 0.09f, hitShake: 0.08f);
            Weapon("staff", "Staff", "Tongkat Sihir", new Color(0.60f, 0.40f, 0.95f), AttackType.MagicProjectile,
                damage: 25f, cooldown: 1.0f, range: WeaponDefinition.UnlimitedRange, move: 0f, defense: 0f, aoe: 2.5f, castDelay: 0.2f, projectileSpeed: 12f,
                buffIds: new[] { "overcharge", "mana_shield", "homing_missile" },
                attackVfx: null,
                hitVfx: "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR Explosion 1.prefab",
                projectileAsset: VFXBuilder.MagicOrbPath,
                anim: 1);

            AssetDatabase.SaveAssets();
        }

        static StatModifier M(StatType stat, ModifierOp op, float value) =>
            new StatModifier { stat = stat, op = op, value = value };
    }
}
