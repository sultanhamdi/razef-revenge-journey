using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Audio;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class AudioTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            GameAudio.ResetStatics();
        }

        AudioClip Clip(string name)
        {
            var c = AudioClip.Create(name, 441, 1, 44100, false);
            created.Add(c);
            return c;
        }

        [Test]
        public void SoundSet_Pick_NeverRepeatsTheLastClip()
        {
            var set = new SoundSet { clips = new[] { Clip("a"), Clip("b"), Clip("c") } };
            var rng = new System.Random(7);
            AudioClip last = null;
            for (int i = 0; i < 60; i++)
            {
                var next = set.Pick(rng);
                Assert.AreNotSame(last, next, $"pick {i}");
                last = next;
            }
            Assert.AreSame(set.clips[0], new SoundSet { clips = new[] { set.clips[0] } }.Pick(rng), "one clip repeats");
            Assert.IsNull(new SoundSet().Pick(rng), "empty set");
        }

        [Test]
        public void FootstepCounter_StepsEveryStride()
        {
            var steps = new FootstepCounter(1.6f);
            Assert.IsFalse(steps.Advance(0.5f));
            Assert.IsFalse(steps.Advance(0.5f));
            Assert.IsFalse(steps.Advance(0.5f));
            Assert.IsTrue(steps.Advance(0.5f), "2.0 walked");
            Assert.IsFalse(steps.Advance(1.0f), "0.4 carried + 1.0");
            Assert.IsTrue(steps.Advance(0.3f), "1.7");
            steps.Stop();
            Assert.IsFalse(steps.Advance(1.5f), "standing still restarts the stride");
        }

        [Test]
        public void MusicFader_CrossfadesOverItsDuration()
        {
            var fade = new MusicFader(1f);
            fade.Begin();
            fade.Tick(0.5f);
            Assert.AreEqual(0.5f, fade.Incoming, 1e-4f);
            Assert.AreEqual(0.5f, fade.Outgoing, 1e-4f);
            fade.Tick(0.75f);
            Assert.AreEqual(1f, fade.Incoming, 1e-4f);
            Assert.AreEqual(0f, fade.Outgoing, 1e-4f);
            Assert.IsTrue(fade.Done);
        }

        [Test]
        public void Library_HasEveryTrackAndSound()
        {
            var lib = GameAudio.Library;
            Assert.IsNotNull(lib, "Resources/AudioLibrary");
            Assert.AreEqual("Memoraphile - Spooky Dungeon", lib.menuMusic != null ? lib.menuMusic.name : null, "menu + victory music");
            Assert.AreEqual("dungeon_ambient_1", lib.ambience != null ? lib.ambience.name : null, "in-game ambience");
            foreach (var (name, set) in lib.Sets())
                Assert.IsTrue(set != null && set.clips != null && set.clips.Length > 0 && set.clips.All(c => c != null), name);

            var config = LoadConfig();
            foreach (var w in config.armedWeapons.Append(config.fists))
            {
                var attack = lib.AttackFor(w);
                Assert.IsTrue(attack != null && attack.clips.Length > 0, $"attack sound for {w.id}");
            }
        }

        [TestCase("hammer", null, "light_impact")]
        [TestCase("hammer", "lightweight_alloy", "light_impact")]
        [TestCase("hammer", "berserker_smash", "heavy_impact")]
        [TestCase("hammer", "earthquake", "heavy_impact")]
        [TestCase("staff", null, "light charge")]
        [TestCase("staff", "overcharge", "overcharge")]
        public void AttackSoundFollowsEquippedBuffs(string weapon, string buff, string clip)
        {
            var build = new Razef.Progression.PlayerBuild(LoadWeapon(weapon));
            if (buff != null) build.AddBuff(LoadBuff(buff));
            var lib = GameAudio.Library;
            var sound = lib.AttackForBuild(build);
            Assert.AreEqual(clip, sound.clips.Single().name);
            Assert.Greater(sound.endSeconds, sound.startSeconds);
            Assert.Less(sound.endSeconds, sound.clips[0].length);
            Assert.AreEqual("boom", lib.staffExplosion.clips.Single().name);
        }

        /// <summary>Seconds from the start of a sound's window to its loudest 20 ms.</summary>
        static float LoudestAfterStart(SoundSet set)
        {
            var clip = set.clips[0];
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            int window = clip.frequency / 50, start = Mathf.RoundToInt(set.startSeconds * clip.frequency);
            int end = Mathf.Min(clip.samples, Mathf.RoundToInt(set.endSeconds * clip.frequency));
            float best = -1f;
            int bestAt = start;
            for (int i = start; i + window <= end; i += window)
            {
                double sum = 0;
                for (int k = i; k < i + window; k++) sum += data[k * clip.channels] * data[k * clip.channels];
                if (sum > best) { best = (float)sum; bestAt = i; }
            }
            return (bestAt - start) / (float)clip.frequency;
        }

        /// <summary>Seconds from the window start to the first 5 ms block within 80% of the window's loudest peak.</summary>
        static float FirstAttackAfterStart(SoundSet set)
        {
            var clip = set.clips[0];
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            int block = clip.frequency / 200, start = Mathf.RoundToInt(set.startSeconds * clip.frequency);
            int end = Mathf.Min(clip.samples, Mathf.RoundToInt(set.endSeconds * clip.frequency));
            float max = 0f;
            for (int k = start; k < end; k++) max = Mathf.Max(max, Mathf.Abs(data[k * clip.channels]));
            for (int i = start; i + block <= end; i += block)
                for (int k = i; k < i + block; k++)
                    if (Mathf.Abs(data[k * clip.channels]) >= 0.8f * max) return (i - start) / (float)clip.frequency;
            return float.MaxValue;
        }

        /// <summary>The plain hammer sound starts on its thud, HammerLead before the hit lands (to cover the audio
        /// buffer); it used to start at the swing and thud 0.2 s before the hammer reached the floor. The heavy one plays at the swing: its thud comes after a
        /// build-up as long as the hammer's windup.</summary>
        [Test]
        public void HammerThudLandsWithTheHit()
        {
            var lib = GameAudio.Library;
            var plain = lib.AttackForBuild(new Razef.Progression.PlayerBuild(LoadWeapon("hammer")));
            Assert.IsTrue(GameSounds.HammerSoundAtImpact(plain, lib));
            Assert.That(FirstAttackAfterStart(plain), Is.InRange(0f, 0.02f), "plain: the thud starts as the sound starts");
            float windup = LoadWeapon("hammer").windup;
            Assert.AreEqual(windup - GameSounds.HammerLead, GameSounds.HammerSoundDelay(windup), 1e-5f);
            Assert.That(GameSounds.HammerLead, Is.InRange(0.03f, 0.08f), "starts just ahead of the hit, for the audio buffer");
            Assert.AreEqual(0f, GameSounds.HammerSoundDelay(0.01f), "never negative");

            Assert.IsFalse(GameSounds.HammerSoundAtImpact(lib.heavyHammer, lib));
            Assert.AreEqual(LoadWeapon("hammer").windup, LoudestAfterStart(lib.heavyHammer), 0.05f,
                "heavy: thud one windup after the swing starts");
        }

        [Test]
        public void Tracks_Stream_EffectsLoadUpFront()
        {
            var lib = GameAudio.Library;
            foreach (var clip in new[] { lib.menuMusic, lib.ambience })
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.AreEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType, clip.name);
                Assert.IsTrue(importer.loadInBackground, clip.name);
            }
            var footstep = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(lib.footstep.clips[0]));
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, footstep.defaultSampleSettings.loadType);
        }

        [Test]
        public void Settings_SetMusicAndEffectVolumes()
        {
            var settings = new GameSettings(new MemorySettingsStore(), false, 1280, 720, 0) { MusicVolume = 0.3f, SfxVolume = 0.6f };
            float master = AudioListener.volume;
            try
            {
                SettingsApplier.Apply(settings);
                Assert.AreEqual(0.3f, GameAudio.MusicVolume, 1e-4f);
                Assert.AreEqual(0.6f, GameAudio.SfxVolume, 1e-4f);
            }
            finally
            {
                AudioListener.volume = master;
                Razef.Localization.Loc.Set(Razef.Localization.Language.Id);
            }
        }

        [Test]
        public void MenuList_PlaysMoveAndSubmit()
        {
            var root = new GameObject("AudioMenu", typeof(RectTransform));
            created.Add(root);
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            created.Add(theme);
            MenuButtonItem Item(string name)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                var item = go.AddComponent<MenuButtonItem>();
                item.theme = theme;
                item.label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                item.label.transform.SetParent(go.transform, false);
                return item;
            }
            var list = root.AddComponent<MenuList>();
            list.items = new List<MenuItemView> { Item("A"), Item("B") };
            list.SelectFirst();

            GameAudio.ResetStatics();
            list.Step(+1);
            Assert.AreSame(GameAudio.Library.uiMove, GameAudio.LastPlayed, "move");
            list.Submit();
            Assert.AreSame(GameAudio.Library.uiSubmit, GameAudio.LastPlayed, "submit");
        }
    }
}
