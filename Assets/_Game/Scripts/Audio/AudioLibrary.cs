using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Stats;
using Razef.Progression;
using UnityEngine;

namespace Razef.Audio
{
    /// <summary>Which clip plays for what (design doc §16). Lives in Resources so both scenes reach it. AudioBuilder
    /// fills only empty slots, so clips swapped in the Inspector survive a rebuild.</summary>
    [CreateAssetMenu(menuName = "Razef/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class WeaponSound
        {
            public string weaponId;
            public SoundSet sound = new SoundSet();
        }

        [Header("Music (Musik volume)")]
        [Tooltip("Main menu and Victory.")] public AudioClip menuMusic;
        [Range(0f, 1f)] public float menuMusicVolume = 0.7f;
        [Tooltip("Safe Room and every level.")] public AudioClip ambience;
        [Range(0f, 1f)] public float ambienceVolume = 0.8f;

        [Header("Player (Efek volume)")]
        public SoundSet footstep = new SoundSet();
        public SoundSet dash = new SoundSet();
        public SoundSet playerHurt = new SoundSet();
        [Tooltip("A hit caught on the guard (spec 2026-12-11 §2).")] public SoundSet block = new SoundSet();
        [Tooltip("A hit the stamina couldn't pay for breaks the guard.")] public SoundSet guardBreak = new SoundSet();
        [Tooltip("The reserve weapon is taken in hand (Q / RB, spec 2026-12-11 §4).")] public SoundSet weaponSwap = new SoundSet();

        [Header("Combat")]
        [Tooltip("One per weapon id (fists, sword, bow, spear, hammer, staff).")] public WeaponSound[] attacks = new WeaponSound[0];
        public SoundSet heavyHammer = new SoundSet();
        public SoundSet overcharge = new SoundSet();
        public SoundSet staffExplosion = new SoundSet();
        public SoundSet enemyHit = new SoundSet();
        public SoundSet enemyDeath = new SoundSet();

        [Header("Level")]
        [Tooltip("The exit door unlocks (room cleared, or the Safe Room).")] public SoundSet doorUnlock = new SoundSet();
        [Tooltip("Walking through the door into the next room.")] public SoundSet doorPass = new SoundSet();
        [Tooltip("The Altar Grimoire opens a choice panel.")] public SoundSet grimoireOpen = new SoundSet();

        [Header("UI")]
        public SoundSet cardMove = new SoundSet();
        public SoundSet cardPick = new SoundSet();
        public SoundSet uiMove = new SoundSet();
        public SoundSet uiSubmit = new SoundSet();

        public SoundSet AttackFor(WeaponDefinition weapon) =>
            weapon == null ? null : attacks?.FirstOrDefault(a => a != null && a.weaponId == weapon.id)?.sound;

        public SoundSet AttackForBuild(PlayerBuild build)
        {
            if (build.Weapon.id == "hammer" && build.Buffs.Any(b => b.id == "earthquake" || b.id == "berserker_smash"))
                return heavyHammer;
            if (build.Weapon.id == "staff" && build.Buffs.Any(b => b.id == "overcharge"))
                return overcharge;
            return AttackFor(build.Weapon);
        }

        /// <summary>Every single-purpose sound slot, by field name (weapon attacks are in <see cref="attacks"/>).</summary>
        public IEnumerable<(string Name, SoundSet Set)> Sets()
        {
            yield return (nameof(footstep), footstep);
            yield return (nameof(dash), dash);
            yield return (nameof(playerHurt), playerHurt);
            yield return (nameof(block), block);
            yield return (nameof(guardBreak), guardBreak);
            yield return (nameof(weaponSwap), weaponSwap);
            yield return (nameof(heavyHammer), heavyHammer);
            yield return (nameof(overcharge), overcharge);
            yield return (nameof(staffExplosion), staffExplosion);
            yield return (nameof(enemyHit), enemyHit);
            yield return (nameof(enemyDeath), enemyDeath);
            yield return (nameof(doorUnlock), doorUnlock);
            yield return (nameof(doorPass), doorPass);
            yield return (nameof(grimoireOpen), grimoireOpen);
            yield return (nameof(cardMove), cardMove);
            yield return (nameof(cardPick), cardPick);
            yield return (nameof(uiMove), uiMove);
            yield return (nameof(uiSubmit), uiSubmit);
        }
    }
}
