using Razef.Combat;
using Razef.Core;
using Razef.Levels;
using Razef.Player;
using Razef.Stats;
using UnityEngine;

namespace Razef.Audio
{
    /// <summary>The in-game soundtrack and gameplay sounds (design doc §16): listens to the GameManager, the player
    /// and the current level, and asks <see cref="GameAudio"/> to play. Added by GameManager.</summary>
    public class GameSounds : MonoBehaviour
    {
        const float Stride = 1.6f;

        GameManager game;
        PlayerController controller;
        readonly FootstepCounter steps = new FootstepCounter(Stride);
        RunPhase phase;
        int kills;
        Door door;
        bool doorWasOpen;
        float hammerIn = -1f;
        SoundSet hammerSet;

        static AudioLibrary Lib => GameAudio.Library;

        public void Bind(GameManager manager)
        {
            game = manager;
            controller = game.Player.GetComponent<PlayerController>();
            game.Player.CastStarted += OnCast;
            game.Player.AttackStarted += OnSwing;
            game.Player.AttackCancelled += OnAttackCancelled;
            game.Player.AttackExecuted += OnAttack;
            game.Player.DamageDealt += OnDamageDealt;
            game.Player.Health.Damaged += OnPlayerDamaged;
            game.Player.Swapped += OnSwapped;
            if (game.Player.Block != null) game.Player.Block.GuardBroken += OnGuardBroken;
            if (controller != null) { controller.Dodged += OnDodged; controller.Landed += OnLanded; }
            game.PhaseChanged += OnPhaseChanged;
            if (Lib != null) GameAudio.PlayMusic(Lib.ambience, Lib.ambienceVolume);
        }

        void OnDestroy()
        {
            if (game == null) return;
            if (game.Player != null)
            {
                game.Player.CastStarted -= OnCast;
                game.Player.AttackStarted -= OnSwing;
                game.Player.AttackCancelled -= OnAttackCancelled;
                GameAudio.CancelCharge();
                game.Player.AttackExecuted -= OnAttack;
                game.Player.DamageDealt -= OnDamageDealt;
                if (game.Player.Health != null) game.Player.Health.Damaged -= OnPlayerDamaged;
                game.Player.Swapped -= OnSwapped;
                if (game.Player.Block != null) game.Player.Block.GuardBroken -= OnGuardBroken;
            }
            if (controller != null) { controller.Dodged -= OnDodged; controller.Landed -= OnLanded; }
            game.PhaseChanged -= OnPhaseChanged;
        }

        void OnCast(float duration)
        {
            if (Lib == null || game.Build.Weapon.id != "staff") return;
            var set = Lib.AttackForBuild(game.Build);
            // Place the crest of each recording at projectile release, including cast delay modifiers.
            float rise = set == Lib.overcharge ? 1.45f : 0.34f;
            GameAudio.PlayCharge(set, Mathf.Clamp(rise / duration, 0.65f, 2f));
        }

        /// <summary>The plain hammer sound starts on its thud, so it plays when the hit lands; the heavy one builds up for
        /// about one windup before its thud, so it plays when the swing starts (after any charge).</summary>
        public static bool HammerSoundAtImpact(SoundSet set, AudioLibrary lib) => set != lib.heavyHammer;

        /// <summary>How far ahead of the impact the plain hammer sound starts. Unity's audio buffer (1024 × 4 samples)
        /// delays what you hear by a few tens of milliseconds, so a sound started on the impact frame lands late.</summary>
        public const float HammerLead = 0.05f;

        /// <summary>Seconds from the swing to the plain hammer sound: the windup minus <see cref="HammerLead"/>.</summary>
        public static float HammerSoundDelay(float windup) => Mathf.Max(0f, windup - HammerLead);

        void OnSwing(AttackType type, float cooldown)
        {
            if (Lib == null || game.Build.Weapon.id != HammerCharge.WeaponId) return;
            var set = Lib.AttackForBuild(game.Build);
            if (!HammerSoundAtImpact(set, Lib)) { GameAudio.Play(set); return; }
            hammerSet = set;
            hammerIn = HammerSoundDelay(game.Player.CurrentAttack.Windup);
            if (hammerIn <= 0f) PlayHammer();
        }

        void PlayHammer()
        {
            hammerIn = -1f;
            if (hammerSet != null) GameAudio.Play(hammerSet);
        }

        /// <summary>A dodge, death or weapon change mid-windup drops the hit, and with it the hammer sound.</summary>
        void OnAttackCancelled()
        {
            GameAudio.CancelCharge();
            hammerIn = -1f;
        }

        void OnAttack(AttackType type, float cooldown)
        {
            if (Lib == null) return;
            if (game.Build.Weapon.id == HammerCharge.WeaponId)
            {
                // Normally already played HammerLead before this; a still-pending one plays now.
                if (hammerIn >= 0f) PlayHammer();
                return;
            }
            if (type == AttackType.MagicProjectile && game.Build.Weapon.id == "staff"
                && game.Build.Stats.CastDelay > 0f)
            {
                GameAudio.ReleaseCharge();
                return;
            }
            GameAudio.Play(Lib.AttackForBuild(game.Build));
        }
        void OnDamageDealt(float _) { if (Lib != null) GameAudio.Play(Lib.enemyHit); }
        void OnPlayerDamaged(DamageInfo info, float dealt)
        {
            if (Lib == null) return;
            if (info.Blocked) GameAudio.Play(Lib.block); // a caught hit clangs, even when the guard took it all
            else if (dealt > 0f) GameAudio.Play(Lib.playerHurt);
        }

        void OnGuardBroken() { if (Lib != null) GameAudio.Play(Lib.guardBreak); }
        void OnSwapped() { if (Lib != null) GameAudio.Play(Lib.weaponSwap); }
        /// <summary>Footsteps play while moving on the ground, using the animation's "really in the air" filter
        /// (<see cref="Razef.Characters.CharacterAnimator.ShowAirborne"/>), so a one-frame step off a floor seam doesn't
        /// reset the stride.</summary>
        public static bool Walking(bool dodging, bool grounded, float verticalSpeed, float airTime, float speed) =>
            !dodging && speed > 0.1f && !Razef.Characters.CharacterAnimator.ShowAirborne(grounded, verticalSpeed, airTime, false);

        void OnDodged() { if (Lib != null) GameAudio.Play(Lib.dash); }
        void OnLanded() { if (Lib != null) GameAudio.Play(Lib.footstep); }

        void OnPhaseChanged(RunPhase to)
        {
            var from = phase;
            phase = to;
            if (Lib == null) return;
            if (from == RunPhase.Choosing && to != RunPhase.Choosing) GameAudio.Play(Lib.cardPick);
            switch (to)
            {
                case RunPhase.Combat:
                    GameAudio.Play(Lib.doorPass);
                    GameAudio.PlayMusic(Lib.ambience, Lib.ambienceVolume);
                    break;
                case RunPhase.Choosing:
                    GameAudio.Play(Lib.grimoireOpen);
                    break;
                case RunPhase.Victory:
                    GameAudio.PlayMusic(Lib.menuMusic, Lib.menuMusicVolume);
                    break;
                case RunPhase.GameOver:
                    GameAudio.StopMusic();
                    break;
            }
        }

        void Update()
        {
            if (game == null || Lib == null) return;

            if (hammerIn >= 0f && (hammerIn -= Time.deltaTime) <= 0f) PlayHammer();

            if (game.Kills > kills) GameAudio.Play(Lib.enemyDeath);
            kills = game.Kills;

            // A new room brings a new door: only an open that happens in this room counts as "unlocked".
            var current = game.levelManager != null && game.levelManager.Current != null ? game.levelManager.Current.exitDoor : null;
            if (current != door)
            {
                door = current;
                doorWasOpen = door != null && door.IsOpen;
            }
            else if (door != null)
            {
                if (door.IsOpen && !doorWasOpen) GameAudio.Play(Lib.doorUnlock);
                doorWasOpen = door.IsOpen;
            }

            bool walking = controller != null && Time.timeScale > 0f &&
                Walking(controller.IsDodging, controller.IsGrounded, controller.VerticalSpeed, controller.AirTime, controller.Velocity.magnitude);
            if (!walking) steps.Stop();
            else if (steps.Advance(controller.Velocity.magnitude * Time.deltaTime)) GameAudio.Play(Lib.footstep);
        }
    }
}
