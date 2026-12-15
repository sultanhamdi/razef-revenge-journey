using System.Linq;
using Razef.Audio;
using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>Sets the import settings of the audio under Assets/_Game/Audio and fills Resources/AudioLibrary
    /// (design doc §16). Only empty slots are filled: a clip swapped in the Inspector survives a rebuild.</summary>
    public static class AudioBuilder
    {
        const string AudioDir = "Assets/_Game/Audio";
        const string MusicPath = AudioDir + "/Music/Memoraphile - Spooky Dungeon.wav";
        const string AmbiencePath = AudioDir + "/Ambience/dungeon_ambient_1.ogg";
        const string SfxDir = AudioDir + "/SFX/Kenney RPG";
        public const string LibraryPath = "Assets/_Game/Resources/AudioLibrary.asset";

        [MenuItem("Razef/Build/Audio")]
        public static void BuildAll()
        {
            ImportTrack(MusicPath);
            ImportTrack(AmbiencePath);
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxDir })) ImportEffect(AssetDatabase.GUIDToAssetPath(guid));

            BuilderUtil.EnsureFolder(System.IO.Path.GetDirectoryName(LibraryPath));
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            if (lib.menuMusic == null) lib.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (lib.ambience == null) lib.ambience = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);

            Fill(lib.footstep, 0.35f, 0.08f, Range("footstep0", 0, 9));
            Fill(lib.dash, 0.6f, 0.08f, "cloth1", "cloth2", "cloth3", "cloth4");
            Fill(lib.playerHurt, 0.9f, 0.05f, "dropLeather");
            Fill(lib.block, 0.8f, 0.08f, "metalPot1", "metalPot2", "metalPot3");
            Fill(lib.guardBreak, 1f, 0.03f, "metalLatch");
            Fill(lib.weaponSwap, 0.7f, 0.06f, "drawKnife1", "drawKnife2", "drawKnife3");
            Fill(lib.enemyHit, 0.7f, 0.1f, "chop");
            Fill(lib.enemyDeath, 0.8f, 0.05f, "bookPlace1", "bookPlace2", "bookPlace3");
            Fill(lib.doorUnlock, 0.8f, 0f, "metalLatch");
            Fill(lib.doorPass, 0.7f, 0.03f, "doorOpen_1", "doorOpen_2");
            Fill(lib.grimoireOpen, 0.9f, 0f, "bookOpen");
            Fill(lib.cardMove, 0.5f, 0.05f, "bookFlip1", "bookFlip2", "bookFlip3");
            Fill(lib.cardPick, 0.8f, 0f, "bookClose");
            Fill(lib.uiMove, 0.35f, 0.03f, "metalClick");
            Fill(lib.uiSubmit, 0.6f, 0.03f, "beltHandle1", "beltHandle2");

            lib.attacks = lib.attacks ?? new AudioLibrary.WeaponSound[0];
            Attack(lib, "fists", 0.7f, "handleSmallLeather", "handleSmallLeather2");
            Attack(lib, "sword", 0.8f, "drawKnife1", "drawKnife2", "drawKnife3");
            Attack(lib, "spear", 0.8f, "knifeSlice", "knifeSlice2");
            Attack(lib, "bow", 0.7f, "clothBelt", "clothBelt2");
            FillWindow(AttackSlot(lib, "hammer"), "hammer sfx/light_impact.mp3", 0.98f, 0.25f, 1.98f); // starts on the thud's first attack: plays just before the impact
            FillWindow(AttackSlot(lib, "staff"), "magic_staf sfx/light charge.wav", 0.65f, 0.072f, 0.705f);
            FillWindow(lib.heavyHammer, "hammer sfx/heavy_impact.wav", 0.87f, 0.605f, 6.38f);
            FillWindow(lib.overcharge, "magic_staf sfx/overcharge.mp3", 0.65f, 1f, 4.6f);
            FillWindow(lib.staffExplosion, "magic_staf sfx/boom.mp3", 0.48f, 0.017f, 2.43f);

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
        }

        static string[] Range(string prefix, int from, int to) =>
            Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        static void Attack(AudioLibrary lib, string weaponId, float volume, params string[] clips)
            => Fill(AttackSlot(lib, weaponId), volume, 0.06f, clips);

        static void FillWindow(SoundSet set, string file, float volume, float start, float end)
        {
            if (set.clips != null && set.clips.Length > 0) return;
            string path = $"{AudioDir}/SFX/{file}";
            ImportEffect(path);
            set.clips = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(path) };
            set.volume = volume;
            set.pitchJitter = 0f;
            set.startSeconds = start;
            set.endSeconds = end;
        }

        static SoundSet AttackSlot(AudioLibrary lib, string weaponId)
        {
            var entry = lib.attacks.FirstOrDefault(a => a != null && a.weaponId == weaponId);
            if (entry == null)
            {
                entry = new AudioLibrary.WeaponSound { weaponId = weaponId };
                lib.attacks = lib.attacks.Append(entry).ToArray();
            }
            return entry.sound;
        }

        static void Fill(SoundSet set, float volume, float pitchJitter, params string[] clipNames)
        {
            if (set.clips != null && set.clips.Length > 0) return;
            set.clips = clipNames.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxDir}/{n}.ogg")).ToArray();
            set.volume = volume;
            set.pitchJitter = pitchJitter;
        }

        /// <summary>Long loops stream from disk instead of sitting decompressed in memory (the WAV is 6 MB).</summary>
        static void ImportTrack(string path) => Import(path, AudioClipLoadType.Streaming, 0.5f, mono: false);

        /// <summary>Short effects decompress on load so they start without a hitch.</summary>
        static void ImportEffect(string path) => Import(path, AudioClipLoadType.DecompressOnLoad, 0.7f, mono: true);

        static void Import(string path, AudioClipLoadType loadType, float quality, bool mono)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
            var s = importer.defaultSampleSettings;
            bool preload = loadType == AudioClipLoadType.DecompressOnLoad;
            if (importer.forceToMono == mono && importer.loadInBackground && s.loadType == loadType && s.preloadAudioData == preload &&
                s.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Approximately(s.quality, quality)) return;
            s.loadType = loadType;
            s.preloadAudioData = preload;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = quality;
            importer.defaultSampleSettings = s;
            importer.forceToMono = mono;
            importer.loadInBackground = true;
            importer.SaveAndReimport();
        }
    }
}
