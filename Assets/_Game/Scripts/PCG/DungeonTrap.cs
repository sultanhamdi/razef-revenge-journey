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

        const float Rise = 0.23f, Sink = 0.26f;
        float travel;
        readonly System.Collections.Generic.HashSet<PlayerCombat> occupants = new System.Collections.Generic.HashSet<PlayerCombat>();
        readonly System.Collections.Generic.HashSet<Health> hitPlayers = new System.Collections.Generic.HashSet<Health>();

        State state;
        float stateTimer;
        DungeonTrapKind kind;
        BoxCollider trigger;
        Transform activeVisual;
        Transform trapDoors;
        Light warningLight;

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

            // Both demo components launch a coroutine in Awake, even if disabled.
            if (kind == DungeonTrapKind.Spikes || kind == DungeonTrapKind.TrapDoor)
            {
                var demo = visual.GetComponent(kind == DungeonTrapKind.Spikes ? "SpikeTrapDemo" : "TrapDoorDemo");
                if (demo != null)
                {
                    if (Application.isPlaying) Destroy(demo);
                    else DestroyImmediate(demo);
                }
                var animator = visual.GetComponentInChildren<Animator>(true);
                if (animator != null) animator.enabled = false;
            }

            switch (kind)
            {
                case DungeonTrapKind.TrapDoor:
                    // The authored motion opens into a pit. Here a solid floor sits under the hinges.
                    trapDoors = visual.transform;
                    break;
                case DungeonTrapKind.Spikes:
                    // Keep the floor plate at ground level and extend only the retracted spears.
                    foreach (Transform spike in visual.transform)
                        spike.localPosition += Vector3.up * 2.1f;
                    break;
                case DungeonTrapKind.Swing:
                    visual.transform.localScale = new Vector3(0.64f, 1f, 1f);
                    visual.transform.localPosition = Vector3.up * 2.39f;
                    break;
                case DungeonTrapKind.Spear:
                    visual.transform.localPosition = Vector3.up * 0.96f;
                    break;
                case DungeonTrapKind.Blade:
                    visual.transform.localPosition = Vector3.up * 1.5f;
                    break;
            }

            activeVisual = visualRoot.transform;
            // Cover the tallest point of the assembled prefab, including off-centre pivots.
            travel = 0.02f;
            foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                travel = Mathf.Max(travel, renderer.bounds.max.y - transform.position.y + 0.02f);
            activeVisual.localPosition = Vector3.down * travel;
        }

        internal static float Lift(float elapsed, float duration)
        {
            float fraction = Mathf.Min(elapsed / Rise, (duration - elapsed) / Sink);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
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
                    stateTimer -= deltaTime;
                    float elapsed = activeDuration - stateTimer;
                    float lift = Lift(elapsed, activeDuration);
                    SetLift(lift);
                    if (lift >= 1f) DamageOccupants();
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
                SetLift(0f);
                activeVisual.gameObject.SetActive(true);
            }
        }

        void SetLift(float lift)
        {
            if (activeVisual == null) return;
            activeVisual.localPosition = Vector3.down * (travel * (1f - lift));
            if (trapDoors == null) return;
            foreach (Transform leaf in trapDoors)
                leaf.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(leaf.localPosition.x) * 32f * lift);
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
    }
}
