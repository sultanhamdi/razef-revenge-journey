using Razef.Combat;
using Razef.Player;
using UnityEngine;

namespace Razef.PCG
{
    public enum DungeonTrapKind
    {
        Spikes,
        Swing,
        Spear,
        Blade,
        TrapDoor
    }

    [System.Serializable]
    public struct DungeonTrapPlacement
    {
        public Vector2Int cell;
        public Vector2Int forward;
        public DungeonTrapKind kind;
    }

    /// <summary>A telegraphed PCG hazard that never blocks the player's path.</summary>
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public class DungeonTrap : MonoBehaviour
    {
        public float damage = 8f;
        public float warningDuration = 0.65f;
        public float activeDuration = 1f;
        public float cooldown = 1.1f;
        public DungeonTrapKind Kind => kind;

        enum State
        {
            Idle,
            Warning,
            Active,
            Cooldown
        }

        const float SpikeHeight = 2.1f;
        readonly System.Collections.Generic.HashSet<PlayerCombat> occupants = new System.Collections.Generic.HashSet<PlayerCombat>();
        readonly System.Collections.Generic.HashSet<Health> hitPlayers = new System.Collections.Generic.HashSet<Health>();

        State state;
        float stateTimer;
        DungeonTrapKind kind;
        BoxCollider trigger;
        Transform activeVisual;
        Animator activeAnimator;
        Light warningLight;
        bool closeTriggerSent;
        bool hasOpenTrigger;
        bool hasCloseTrigger;

        void Awake()
        {
            ConfigurePhysics();
            EnsureWarningLight();
        }

        void ConfigurePhysics()
        {
            trigger = GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(2.8f, 2f, 2.8f);

            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
        }

        void EnsureWarningLight()
        {
            if (warningLight != null) return;
            var warning = new GameObject("TrapWarning");
            warning.transform.SetParent(transform, false);
            warning.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            warningLight = warning.AddComponent<Light>();
            warningLight.type = LightType.Point;
            warningLight.color = new Color(1f, 0.38f, 0.08f);
            warningLight.range = 3.5f;
            warningLight.intensity = 0f;
            warningLight.shadows = LightShadows.None;
        }

        public void Configure(DungeonTrapKind trapKind, GameObject activePrefab)
        {
            ConfigurePhysics();
            EnsureWarningLight();
            kind = trapKind;
            if (activePrefab == null) return;

            var visualRoot = new GameObject("ActiveVisual");
            visualRoot.transform.SetParent(transform, false);
            visualRoot.SetActive(false);
            var visual = Instantiate(activePrefab, visualRoot.transform, false);
            visual.name = "Hazard";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            DisableVisualColliders(visual);

            activeAnimator = visual.GetComponentInChildren<Animator>(true);
            hasOpenTrigger = HasAnimatorTrigger(activeAnimator, "open");
            hasCloseTrigger = HasAnimatorTrigger(activeAnimator, "close");

            if (kind == DungeonTrapKind.Spikes)
            {
                var demo = visual.GetComponent("SpikeTrapDemo");
                if (demo != null)
                {
                    if (Application.isPlaying) Destroy(demo);
                    else DestroyImmediate(demo);
                }
                visual.transform.localPosition = Vector3.up * SpikeHeight;
            }
            else if (kind == DungeonTrapKind.Swing)
            {
                visual.transform.localPosition = Vector3.up * 2.4f;
            }
            else if (kind == DungeonTrapKind.Spear)
            {
                visual.transform.localPosition = Vector3.up * 1.35f;
            }
            else if (kind == DungeonTrapKind.Blade)
            {
                visual.transform.localPosition = Vector3.up * 1.5f;
            }

            activeVisual = visualRoot.transform;
        }

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerCombat>();
            if (player == null || player.Health == null || player.Health.IsDead) return;
            occupants.Add(player);
            if (state == State.Idle || state == State.Cooldown && stateTimer <= 0f)
                BeginWarning();
        }

        void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<PlayerCombat>();
            if (player == null) return;
            occupants.Remove(player);
            if (occupants.Count == 0 && state == State.Warning)
                ResetTrap();
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            float deltaTime = Time.deltaTime;

            switch (state)
            {
                case State.Warning:
                    stateTimer -= deltaTime;
                    warningLight.intensity = 0.8f + Mathf.PingPong(Time.time * 4f, 1.5f);
                    if (stateTimer <= 0f) ActivateTrap();
                    break;
                case State.Active:
                    DamageOccupants();
                    stateTimer -= deltaTime;
                    if (hasCloseTrigger && activeAnimator != null && stateTimer <= 0.35f && !closeTriggerSent)
                    {
                        activeAnimator.SetTrigger("close");
                        closeTriggerSent = true;
                    }
                    if (stateTimer <= 0f)
                    {
                        if (activeVisual != null) activeVisual.gameObject.SetActive(false);
                        state = State.Cooldown;
                        stateTimer = cooldown;
                        warningLight.intensity = 0f;
                    }
                    break;
                case State.Cooldown:
                    stateTimer -= deltaTime;
                    if (stateTimer <= 0f)
                    {
                        state = State.Idle;
                        if (occupants.Count > 0) BeginWarning();
                    }
                    break;
            }
        }

        void BeginWarning()
        {
            state = State.Warning;
            stateTimer = warningDuration;
            hitPlayers.Clear();
            if (activeVisual != null) activeVisual.gameObject.SetActive(false);
        }

        void ActivateTrap()
        {
            state = State.Active;
            stateTimer = activeDuration;
            if (activeVisual != null)
            {
                activeVisual.gameObject.SetActive(true);
                if (hasOpenTrigger && activeAnimator != null)
                    activeAnimator.SetTrigger("open");
            }
            closeTriggerSent = false;
            DamageOccupants();
        }

        /// <summary>Whether this kind of trap hurts a player who is (<paramref name="playerGrounded"/>) or isn't on the
        /// ground. Only the floor trap can be jumped (spec 2026-11-19 §3.3); the others strike at body height.</summary>
        public static bool Hits(DungeonTrapKind kind, bool playerGrounded) => playerGrounded || kind != DungeonTrapKind.TrapDoor;

        void DamageOccupants()
        {
            foreach (var player in occupants)
            {
                if (player == null || player.Health == null || player.Health.IsDead) continue;
                var controller = player.GetComponent<PlayerController>();
                if (!Hits(kind, controller == null || controller.IsGrounded)) continue; // in the air: may still land in it while active
                if (!hitPlayers.Add(player.Health)) continue;

                player.Health.ApplyDamage(new DamageInfo
                {
                    Amount = damage,
                    SourcePosition = transform.position,
                    Instigator = gameObject,
                    FromArea = true
                });
            }
        }

        void ResetTrap()
        {
            state = State.Idle;
            stateTimer = 0f;
            warningLight.intensity = 0f;
        }

        static void DisableVisualColliders(GameObject visual)
        {
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
        }

        static bool HasAnimatorTrigger(Animator animator, string parameter)
        {
            if (animator == null) return false;
            foreach (var item in animator.parameters)
                if (item.type == AnimatorControllerParameterType.Trigger && item.name == parameter)
                    return true;
            return false;
        }
    }
}

