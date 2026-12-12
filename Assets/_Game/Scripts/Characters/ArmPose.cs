using Razef.Combat;
using Razef.Player;
using Razef.Stats;
using UnityEngine;

namespace Razef.Characters
{
    /// <summary>Procedural arm poses on top of the attack clips (spec 2026-12-08 pose busur dan tebasan pedang): the bow
    /// held upright in the left hand, raised toward the crosshair with the string drawn to the right hand, and the sword
    /// swept sideways across the front. Two-bone IK after the Animator, AimLook and TurnInPlace. Its time runs at the
    /// Animator's speed, so the hit-stop freezes it too. Sits on the player's model.</summary>
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(Animator))]
    public class ArmPose : MonoBehaviour
    {
        /// <summary>The bow arm reaches this fraction of its length toward the aim (nearly straight, so the bow stands
        /// clear of the big hood the camera looks past).</summary>
        public const float BowReach = 0.97f;
        /// <summary>The bow leans its top limb this far to the right (degrees), the way archers cant it. Steep enough that
        /// the top limb comes out right of the hood, where the camera over the right shoulder sees it (the grip and the
        /// lower limb stay behind the body).</summary>
        public const float BowCant = 45f;
        /// <summary>Archer's stance: the torso turns this far (degrees, left shoulder forward) while the bow is up, so the
        /// wide shoulders and hood no longer hide the bow from the camera behind.</summary>
        public const float BowStance = 60f;
        /// <summary>The bow hand rides this far above the shoulder's aim line (m), lifting the bow's top over the hood.</summary>
        public const float BowLift = 0.12f;
        /// <summary>Where the slack string rests between the bow and the draw anchor (0 = at the bow).</summary>
        const float RestDraw = 0.35f;
        /// <summary>How far the nocked arrow's head sticks out past the bow grip (m); shots leave from there.</summary>
        public const float ArrowHead = 0.15f;
        const float LifeBlend = 0.2f;
        const float StringWidth = 0.012f;
        static readonly Color StringColor = new Color(0.93f, 0.88f, 0.75f, 1f);

        Animator animator;
        PlayerCombat combat;
        PlayerController player;
        PlayerWeaponVisual visual;
        Health health;
        AimLook aimLook;
        Transform lUpper, lLower, lHand, rUpper, rLower, rHand;
        Transform[] spine;
        float armLength;
        float life = 1f;
        bool posed;
        Quaternion lastWritten;

        readonly BowDraw bow = new BowDraw();
        float slashElapsed = -1f, slashWindup, slashSide = 1f;
        float spearElapsed = -1f, spearWindup;

        GameObject boundVisual;
        bool bowReady;
        Vector3 bowLimb, bowFront, bowTipTop, bowTipBottom; // in the bow model's space
        LineRenderer bowString;
        Transform nockedArrow;
        float arrowMeshLength = 1f, arrowMeshCenter;

        /// <summary>The bow's raise and draw (scripted checks).</summary>
        public BowDraw Bow => bow;
        /// <summary>Seconds into the current sword slash, or −1.</summary>
        public float SlashElapsed => slashElapsed;
        /// <summary>Where an arrow leaves the bow: the nocked arrow's tip, or just ahead of the grip. Null without a bow.</summary>
        public Vector3? ArrowSpawn { get; private set; }

        void Awake()
        {
            animator = GetComponent<Animator>();
            combat = GetComponentInParent<PlayerCombat>();
            player = GetComponentInParent<PlayerController>();
            visual = GetComponentInParent<PlayerWeaponVisual>();
            health = GetComponentInParent<Health>();
            aimLook = GetComponent<AimLook>();
            lUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            lHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            spine = System.Array.FindAll(new[]
            {
                animator.GetBoneTransform(HumanBodyBones.Spine), animator.GetBoneTransform(HumanBodyBones.Chest),
                animator.GetBoneTransform(HumanBodyBones.UpperChest),
            }, b => b != null);
            if (rUpper != null && rLower != null && rHand != null)
                armLength = Vector3.Distance(rUpper.position, rLower.position) + Vector3.Distance(rLower.position, rHand.position);
            if (combat != null)
            {
                combat.AttackStarted += OnAttackStarted;
                combat.AttackExecuted += OnAttackExecuted;
                combat.AttackCancelled += OnAttackCancelled;
                combat.WeaponEquipped += OnWeaponEquipped;
            }
        }

        void OnDestroy()
        {
            if (combat != null)
            {
                combat.AttackStarted -= OnAttackStarted;
                combat.AttackExecuted -= OnAttackExecuted;
                combat.AttackCancelled -= OnAttackCancelled;
                combat.WeaponEquipped -= OnWeaponEquipped;
            }
            if (bowString != null) Destroy(bowString.gameObject);
            if (nockedArrow != null) Destroy(nockedArrow.gameObject);
        }

        WeaponDefinition Weapon => combat != null && combat.Build != null ? combat.Build.Weapon : null;

        void OnWeaponEquipped(WeaponDefinition _)
        {
            bow.OnCancelled();
            slashElapsed = -1f;
            spearElapsed = -1f;
        }

        void OnAttackStarted(AttackType type, float cooldown)
        {
            var weapon = Weapon;
            if (weapon == null) return;
            var plan = combat.CurrentAttack;
            float windup = plan.Windup;
            bool thrust = !weapon.isUnarmed && plan.ComboStep == SwordCombo.Finisher; // the sword's finisher thrusts like the spear (spec 2026-12-11 §3)
            if (weapon.heldInLeftHand) bow.OnShotStarted(windup);
            else if (type == AttackType.MeleeArc && !weapon.isUnarmed && !thrust)
            {
                slashElapsed = 0f;
                slashWindup = windup;
                slashSide = plan.ComboStep == 2 ? -1f : 1f; // the second hit slashes back
            }
            else if (type == AttackType.Pierce || thrust)
            {
                spearElapsed = 0f;
                spearWindup = windup;
            }
        }

        void OnAttackExecuted(AttackType type, float cooldown)
        {
            if (Weapon != null && Weapon.heldInLeftHand) bow.OnReleased();
        }

        void OnAttackCancelled()
        {
            bow.OnCancelled();
            if (slashElapsed >= 0f) slashElapsed = Mathf.Max(slashElapsed, SwordSlash.End(slashWindup));
            if (spearElapsed >= 0f) spearElapsed = Mathf.Max(spearElapsed, Mathf.Max(spearWindup, 0.05f) + SpearThrust.Hold);
        }

        void LateUpdate()
        {
            // Paused too: the Animator poses the bones again even at timeScale 0, so skipping would drop the pose behind
            // the pause menu. The timers just don't move (dt 0).
            if (player == null || rHand == null || lHand == null || armLength <= 0f) return;
            // When the Animator didn't pose the bones again, the arm still holds last frame's IK and a new spine twist
            // would add to the last one. Only this component writes that pose, so finding it unchanged means no new pose.
            if (posed && rUpper.localRotation == lastWritten) return;
            float dt = Time.deltaTime * animator.speed; // the hit-stop (Animator.speed 0) holds the pose too
            bool alive = health == null || !health.IsDead;
            life = Mathf.MoveTowards(life, alive ? 1f : 0f, Time.deltaTime / LifeBlend);

            var weapon = Weapon;
            var held = visual != null ? visual.CurrentMainVisual : null;
            if (held != boundVisual) Bind(held, weapon);

            if (weapon != null && weapon.heldInLeftHand && bowReady) PoseBow(dt, alive);
            else
            {
                ArrowSpawn = null;
                ShowBowExtras(false);
            }

            if (slashElapsed >= 0f) PoseSlash(dt, held);
            if (spearElapsed >= 0f) PoseSpear(dt, held);
            posed = Posing;
            lastWritten = rUpper.localRotation;
        }

        /// <summary>This frame moved the arms (and maybe twisted the spine).</summary>
        bool Posing => (bowReady && Weapon != null && Weapon.heldInLeftHand && bow.Raise * life > 0f) || slashElapsed >= 0f || spearElapsed >= 0f;

        // ---------- bow ----------

        void PoseBow(float dt, bool alive)
        {
            bow.Tick(dt, alive && combat.IsAiming, alive && combat.IsDrawing ? combat.DrawFraction : (float?)null);
            float raise = Smooth(bow.Raise) * life;
            Vector3 up = Vector3.up;
            Vector3 aim = player.AimForward.sqrMagnitude > 1e-6f ? player.AimForward.normalized : player.transform.forward;
            Vector3 flat = Vector3.ProjectOnPlane(aim, up);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : player.transform.forward;
            Vector3 right = Vector3.Cross(up, flat).normalized;

            // Archer's stance: the torso turns side-on, left shoulder toward the target.
            if (raise > 0f && spine.Length > 0)
            {
                var step = Quaternion.AngleAxis(BowStance * raise / spine.Length, up);
                foreach (var bone in spine) bone.rotation = step * bone.rotation;
                if (aimLook != null) aimLook.SpineChanged();
            }
            // Bow arm straight out from the left shoulder toward the aim; the string drawn back under the chin.
            Vector3 bowHand = lUpper.position + aim * (BowReach * armLength) + up * BowLift;
            Vector3 anchor = rUpper.position + up * 0.15f + (lUpper.position - rUpper.position) * 0.25f;
            Vector3 rest = Vector3.Lerp(bowHand, anchor, RestDraw);

            if (raise > 0f)
            {
                TwoBoneIK.Solve(lUpper, lLower, lHand, bowHand, lUpper.position - right * 0.3f - up * 0.3f, raise);
                Vector3 drawHand = Vector3.Lerp(rest, anchor, bow.Draw);
                TwoBoneIK.Solve(rUpper, rLower, rHand, drawHand, rUpper.position + right * 0.35f + up * 0.05f - flat * 0.2f, raise);
            }

            // The bow: at rest in its right-hand hold (it swings with the hand), raised it moves to the left hand,
            // upright with its front toward the aim.
            var bowT = boundVisual.transform;
            bowT.SetLocalPositionAndRotation(visual.HoldPosition, visual.HoldRotation);
            if (raise > 0f)
            {
                Vector3 raisedUp = Quaternion.AngleAxis(-BowCant, aim) * Vector3.ProjectOnPlane(up, aim).normalized;
                Quaternion raised = Facing(aim, raisedUp);
                bowT.SetPositionAndRotation(Vector3.Lerp(bowT.position, lHand.position, raise), Quaternion.Slerp(bowT.rotation, raised, raise));
            }

            Vector3 top = bowT.TransformPoint(bowTipTop), bottom = bowT.TransformPoint(bowTipBottom);
            float draw = bow.Draw * raise;
            Vector3 nock = BowDraw.Nock(top, bottom, rHand.position, draw);
            bowString.gameObject.SetActive(true);
            bowString.SetPosition(0, top);
            bowString.SetPosition(1, nock);
            bowString.SetPosition(2, bottom);

            // The arrow lies from the string through the grip, its head a little past the bow.
            bool nocked = bow.ArrowNocked && raise > 0.5f;
            Vector3 along = bowT.position - nock;
            Vector3 arrowDir = along.sqrMagnitude > 1e-4f ? along.normalized : aim;
            if (nockedArrow != null)
            {
                nockedArrow.gameObject.SetActive(nocked);
                if (nocked)
                {
                    float length = along.magnitude + ArrowHead;
                    nockedArrow.localScale = Vector3.one * (length / arrowMeshLength);
                    nockedArrow.rotation = Quaternion.FromToRotation(Vector3.up, arrowDir);
                    nockedArrow.position = nock + arrowDir * (length * 0.5f) - nockedArrow.rotation * (Vector3.up * arrowMeshCenter * nockedArrow.localScale.y);
                }
            }
            ArrowSpawn = bowT.position + arrowDir * ArrowHead;
        }

        /// <summary>A rotation turning the bow model's front to <paramref name="front"/> and its limbs to <paramref name="limbUp"/>.</summary>
        Quaternion Facing(Vector3 front, Vector3 limbUp) =>
            Quaternion.LookRotation(front, limbUp) * Quaternion.Inverse(Quaternion.LookRotation(bowFront, bowLimb));

        void Bind(GameObject held, WeaponDefinition weapon)
        {
            boundVisual = held;
            bowReady = false;
            ShowBowExtras(false);
            if (held == null || weapon == null || !weapon.heldInLeftHand) return;
            var mf = held.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;

            // Bow geometry in the model's own space: limbs along the longest axis, the grip at the pivot bulging toward
            // the front, the limb tips (where the string ties) on the far side of the bounds.
            Bounds b = mf.sharedMesh.bounds;
            var toModel = held.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Vector3 e = b.extents;
            int limbAxis = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
            int depthAxis = -1;
            for (int i = 0; i < 3; i++)
                if (i != limbAxis && (depthAxis < 0 || e[i] > e[depthAxis])) depthAxis = i;
            Vector3 limb = Vector3.zero, front = Vector3.zero;
            limb[limbAxis] = 1f;
            front[depthAxis] = b.center[depthAxis] <= 0f ? 1f : -1f;
            Vector3 tipTop = b.center, tipBottom = b.center;
            tipTop[limbAxis] += e[limbAxis];
            tipBottom[limbAxis] -= e[limbAxis];
            tipTop[depthAxis] -= front[depthAxis] * e[depthAxis];
            tipBottom[depthAxis] -= front[depthAxis] * e[depthAxis];
            bowLimb = toModel.MultiplyVector(limb).normalized;
            bowFront = toModel.MultiplyVector(front).normalized;
            bowTipTop = toModel.MultiplyPoint3x4(tipTop);
            bowTipBottom = toModel.MultiplyPoint3x4(tipBottom);

            if (bowString == null)
            {
                var go = new GameObject("BowString");
                bowString = go.AddComponent<LineRenderer>();
                bowString.useWorldSpace = true;
                bowString.positionCount = 3;
                bowString.widthMultiplier = StringWidth;
                bowString.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bowString.receiveShadows = false;
                bowString.startColor = bowString.endColor = StringColor;
                if (visual != null && visual.TrailMaterial != null) bowString.sharedMaterial = visual.TrailMaterial;
            }
            if (nockedArrow == null) nockedArrow = BuildArrow(weapon);
            bowReady = true;
        }

        Transform BuildArrow(WeaponDefinition weapon)
        {
            var source = weapon.projectilePrefab != null ? weapon.projectilePrefab.GetComponentInChildren<MeshFilter>() : null;
            if (source == null || source.sharedMesh == null) return null;
            var go = new GameObject("NockedArrow");
            go.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            var sr = source.GetComponent<MeshRenderer>();
            if (sr != null) r.sharedMaterials = sr.sharedMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bounds b = source.sharedMesh.bounds; // the arrow mesh lies along its Y axis
            arrowMeshLength = Mathf.Max(b.size.y, 1e-4f);
            arrowMeshCenter = b.center.y;
            go.SetActive(false);
            return go.transform;
        }

        void ShowBowExtras(bool on)
        {
            if (bowString != null && bowString.gameObject.activeSelf != on) bowString.gameObject.SetActive(on);
            if (nockedArrow != null && !on && nockedArrow.gameObject.activeSelf) nockedArrow.gameObject.SetActive(false);
        }

        // ---------- sword ----------

        void PoseSlash(float dt, GameObject held)
        {
            slashElapsed += dt;
            if (SwordSlash.IsDone(slashElapsed, slashWindup))
            {
                slashElapsed = -1f;
                if (held != null && visual != null)
                    held.transform.SetLocalPositionAndRotation(visual.HoldPosition, visual.HoldRotation);
                return;
            }
            float w = SwordSlash.Weight(slashElapsed, slashWindup) * life;
            float angle = SwordSlash.Angle(slashElapsed, slashWindup) * slashSide;
            Vector3 up = Vector3.up;
            Vector3 flat = Vector3.ProjectOnPlane(player.AimForward, up);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : player.transform.forward;
            Vector3 right = Vector3.Cross(up, flat).normalized;

            // The body turns with the swing, then the arm follows its arc.
            if (spine.Length > 0)
            {
                var step = Quaternion.AngleAxis(angle * SwordSlash.BodyTwist * w / spine.Length, up);
                foreach (var bone in spine) bone.rotation = step * bone.rotation;
                if (aimLook != null) aimLook.SpineChanged();
            }
            Vector3 chest = (lUpper.position + rUpper.position) * 0.5f - up * 0.1f;
            Vector3 dir = Quaternion.AngleAxis(angle, up) * flat;
            Vector3 hand = chest + dir * (SwordSlash.Reach * armLength);
            TwoBoneIK.Solve(rUpper, rLower, rHand, hand, rUpper.position + right * 0.25f - up * 0.35f - flat * 0.15f, w);

            // The blade points out from the chest along the arc, so its tip (and trail) sweeps wide in front.
            if (held == null || visual == null) return;
            held.transform.SetLocalPositionAndRotation(visual.HoldPosition, visual.HoldRotation);
            var tip = held.GetComponentInChildren<WeaponTrail>();
            if (tip == null) return;
            Vector3 blade = tip.transform.position - held.transform.position;
            if (blade.sqrMagnitude < 1e-6f) return;
            Vector3 want = (dir + up * 0.15f).normalized;
            held.transform.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(blade, want), w) * held.transform.rotation;
        }

        // ---------- spear ----------

        /// <summary>The thrust clip points the blade at the floor: turn the spear level toward the aim, about its grip.</summary>
        void PoseSpear(float dt, GameObject held)
        {
            spearElapsed += dt;
            if (held == null || visual == null) { spearElapsed = -1f; return; }
            held.transform.SetLocalPositionAndRotation(visual.HoldPosition, visual.HoldRotation);
            if (SpearThrust.IsDone(spearElapsed, spearWindup)) { spearElapsed = -1f; return; }
            float w = SpearThrust.Weight(spearElapsed, spearWindup) * life;
            var tip = held.GetComponentInChildren<WeaponTrail>();
            if (tip == null || w <= 0f) return;
            Vector3 blade = tip.transform.position - held.transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(player.AimForward, Vector3.up);
            if (blade.sqrMagnitude < 1e-6f || flat.sqrMagnitude < 1e-6f) return;
            held.transform.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(blade, flat.normalized), w) * held.transform.rotation;
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
