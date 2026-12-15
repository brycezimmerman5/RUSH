using System;
using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// CharacterController-based movement with acceleration curves, air control, coyote time, jump buffering,
    /// variable jump height, ground snapping, crouching with headroom checks, wall sliding and rigidbody pushing.
    /// Assumes the transform pivot sits at the player's feet.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(FirstPersonInput))]
    public class FirstPersonMotor : MonoBehaviour
    {
        [Header("Speed")]
        [SerializeField, Min(0f)] private float walkSpeed = 4.5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 7.5f;
        [SerializeField, Min(0f)] private float crouchSpeed = 2.25f;
        [Tooltip("Speed multiplier when moving straight backwards. Blends in with how far back the input points.")]
        [SerializeField, Range(0.1f, 1f)] private float backwardSpeedMultiplier = 0.8f;
        [Tooltip("Only sprint while moving forward.")]
        [SerializeField] private bool sprintRequiresForward = true;

        [Header("Acceleration")]
        [Tooltip("m/s² when speeding up on the ground.")]
        [SerializeField, Min(0f)] private float groundAcceleration = 30f;
        [Tooltip("m/s² when slowing down on the ground, including releasing sprint.")]
        [SerializeField, Min(0f)] private float groundDeceleration = 38f;
        [Tooltip("m/s² of steering while airborne.")]
        [SerializeField, Min(0f)] private float airAcceleration = 10f;
        [Tooltip("m/s² of drag while airborne with no input. Keep low to preserve jump momentum.")]
        [SerializeField, Min(0f)] private float airDeceleration = 1f;

        [Header("Jump & Gravity")]
        [SerializeField, Min(0f)] private float jumpHeight = 1.15f;
        [SerializeField, Min(0.01f)] private float gravity = 22f;
        [Tooltip("Extra gravity while falling, for a snappier arc.")]
        [SerializeField, Min(1f)] private float fallGravityMultiplier = 1.5f;
        [Tooltip("Extra gravity while rising after jump is released, giving short hops on a tap.")]
        [SerializeField, Min(1f)] private float jumpCutGravityMultiplier = 2f;
        [SerializeField, Min(0f)] private float maxFallSpeed = 50f;
        [Tooltip("Seconds after leaving a ledge during which a jump still counts.")]
        [SerializeField, Range(0f, 0.3f)] private float coyoteTime = 0.12f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [SerializeField, Range(0f, 0.3f)] private float jumpBufferTime = 0.15f;

        [Header("Crouch")]
        [SerializeField, Min(0.5f)] private float standingHeight = 1.8f;
        [SerializeField, Min(0.5f)] private float crouchHeight = 1.0f;
        [Tooltip("Distance from the top of the capsule down to the eyes.")]
        [SerializeField, Min(0f)] private float eyeOffsetFromTop = 0.12f;
        [Tooltip("Higher is faster. Exponential blend rate for the height change.")]
        [SerializeField, Min(0.1f)] private float crouchTransitionSpeed = 12f;
        [Tooltip("Press to toggle instead of hold.")]
        [SerializeField] private bool toggleCrouch;

        [Header("Ground & Collision")]
        [Tooltip("Layers the player stands on, bumps its head on and checks for headroom. Exclude the player's own layer if it has one.")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0f)] private float groundProbeDistance = 0.1f;
        [Tooltip("Max drop the player sticks to when walking off steps or down slopes instead of going airborne.")]
        [SerializeField, Min(0f)] private float groundSnapDistance = 0.45f;
        [Tooltip("Downward speed applied while grounded so the controller stays in contact.")]
        [SerializeField, Min(0f)] private float groundStickSpeed = 2f;
        [Tooltip("Airborne time required before Landed fires, so stepping down stairs doesn't count as landing.")]
        [SerializeField, Min(0f)] private float minAirTimeForLanding = 0.12f;
        [Tooltip("Force in newtons applied to non-kinematic rigidbodies the player walks into. 0 disables pushing.")]
        [SerializeField, Min(0f)] private float pushForce = 400f;

        [Header("References")]
        [Tooltip("Moved up and down to follow eye height when crouching. Usually the parent of the player camera.")]
        [SerializeField] private Transform cameraRoot;

        public event Action Jumped;
        /// <summary>Raised on touchdown with the downward impact speed in m/s.</summary>
        public event Action<float> Landed;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving => HorizontalSpeed > 0.1f;
        public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;
        public float HorizontalSpeed => horizontalVelocity.magnitude;
        public float CurrentHeight { get; private set; }
        /// <summary>0 when standing, 1 when fully crouched.</summary>
        public float CrouchAmount => Mathf.InverseLerp(standingHeight, crouchHeight, CurrentHeight);
        public Collider GroundCollider { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float CrouchSpeed => crouchSpeed;
        public Transform CameraRoot => cameraRoot;

        private const float ProbeLift = 0.05f;

        private readonly Collider[] overlapBuffer = new Collider[16];
        private CharacterController controller;
        private FirstPersonInput input;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float airTime;
        private bool isJumping;
        private bool crouchToggled;
        private float standingEyeHeight;

        private void Reset()
        {
            cameraRoot = FirstPersonLook.FindDefaultCameraRoot(transform);
            var cc = GetComponent<CharacterController>();
            cc.height = standingHeight;
            cc.center = new Vector3(0f, standingHeight * 0.5f, 0f);
            cc.radius = 0.35f;
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;
        }

        private void OnValidate()
        {
            crouchHeight = Mathf.Min(crouchHeight, standingHeight);
            sprintSpeed = Mathf.Max(sprintSpeed, walkSpeed);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<FirstPersonInput>();
            if (cameraRoot == null)
                cameraRoot = FirstPersonLook.FindDefaultCameraRoot(transform);

            // A non-zero minimum move distance swallows small per-frame moves and makes grounding flicker.
            controller.minMoveDistance = 0f;
            controller.stepOffset = Mathf.Min(controller.stepOffset, crouchHeight - controller.radius);
            standingEyeHeight = standingHeight - eyeOffsetFromTop;
            SetHeight(standingHeight);
        }

        /// <summary>
        /// Standing eye height in metres above the feet. Crouch lowers the camera by the same amount the capsule shrinks.
        /// </summary>
        public void SetStandingEyeHeight(float eyeHeight)
        {
            standingEyeHeight = Mathf.Max(0.05f, eyeHeight);
            if (controller != null)
                SetHeight(CurrentHeight > 0f ? CurrentHeight : standingHeight);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            UpdateCrouch(dt);
            UpdateHorizontalVelocity(dt);
            bool jumped = UpdateVerticalVelocity(dt);
            Move(dt, jumped);
        }

        /// <summary>Moves the player instantly, clearing velocity. Use for spawns and teleports.</summary>
        public void Teleport(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            airTime = 0f;
            isJumping = false;
            Physics.SyncTransforms();
            UpdateGround();
        }

        private void UpdateCrouch(float dt)
        {
            if (input.CrouchPressed)
                crouchToggled = !crouchToggled;

            bool wantsCrouch = toggleCrouch ? crouchToggled : input.CrouchHeld;
            if (wantsCrouch)
                IsCrouching = true;
            else if (IsCrouching && HasHeadroom())
                IsCrouching = false;

            float targetHeight = IsCrouching ? crouchHeight : standingHeight;
            if (!Mathf.Approximately(CurrentHeight, targetHeight))
            {
                float t = 1f - Mathf.Exp(-crouchTransitionSpeed * dt);
                float next = Mathf.Lerp(CurrentHeight, targetHeight, t);
                if (Mathf.Abs(next - targetHeight) < 0.005f)
                    next = targetHeight;
                SetHeight(next);
            }
        }

        private void UpdateHorizontalVelocity(float dt)
        {
            Vector2 move = input.Move;
            bool hasInput = move.sqrMagnitude > 0.01f;

            bool canSprint = input.SprintHeld && hasInput && !IsCrouching && (!sprintRequiresForward || move.y > 0.1f);
            IsSprinting = IsGrounded ? canSprint : IsSprinting && canSprint;

            float targetSpeed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            if (move.y < 0f)
                targetSpeed *= Mathf.Lerp(1f, backwardSpeedMultiplier, -move.y / Mathf.Max(move.magnitude, 0.0001f));

            Vector3 wishDirection = transform.right * move.x + transform.forward * move.y;
            Vector3 targetVelocity = wishDirection * targetSpeed;

            float rate;
            if (IsGrounded)
            {
                bool speedingUp = hasInput && targetVelocity.sqrMagnitude >= horizontalVelocity.sqrMagnitude
                                           && Vector3.Dot(targetVelocity, horizontalVelocity) >= 0f;
                rate = speedingUp ? groundAcceleration : groundDeceleration;
            }
            else
            {
                rate = hasInput ? airAcceleration : airDeceleration;
                // Steering in the air shouldn't bleed off momentum carried from a sprint jump.
                if (hasInput && horizontalVelocity.magnitude > targetSpeed)
                    targetVelocity = wishDirection.normalized * horizontalVelocity.magnitude;
            }

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * dt);
        }

        private bool UpdateVerticalVelocity(float dt)
        {
            if (IsGrounded)
                coyoteTimer = coyoteTime;
            else
                coyoteTimer -= dt;

            jumpBufferTimer = input.JumpPressed ? jumpBufferTime : jumpBufferTimer - dt;

            if (jumpBufferTimer > 0f && coyoteTimer > 0f && !isJumping && HasHeadroomToJump())
            {
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                isJumping = true;
                IsGrounded = false;
                crouchToggled = false;
                Jumped?.Invoke();
                return true;
            }

            if (IsGrounded)
            {
                verticalVelocity = -groundStickSpeed;
                return false;
            }

            float g = gravity;
            if (verticalVelocity < 0f)
                g *= fallGravityMultiplier;
            else if (isJumping && !input.JumpHeld)
                g *= jumpCutGravityMultiplier;

            verticalVelocity = Mathf.Max(verticalVelocity - g * dt, -maxFallSpeed);
            return false;
        }

        private void Move(float dt, bool jumped)
        {
            bool wasGrounded = IsGrounded;

            Vector3 horizontal = horizontalVelocity;
            if (wasGrounded && !jumped)
                horizontal = AlignToGround(horizontal);

            CollisionFlags flags = controller.Move((horizontal + Vector3.up * verticalVelocity) * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;

            UpdateGround();

            if (wasGrounded && !IsGrounded && !jumped)
                SnapToGround();

            if (IsGrounded)
            {
                if (!wasGrounded)
                {
                    float impactSpeed = Mathf.Max(0f, -verticalVelocity);
                    isJumping = false;
                    if (airTime >= minAirTimeForLanding)
                        Landed?.Invoke(impactSpeed);
                    verticalVelocity = -groundStickSpeed;
                }
                airTime = 0f;
            }
            else
            {
                airTime += dt;
            }
        }

        private Vector3 AlignToGround(Vector3 velocity)
        {
            float speed = velocity.magnitude;
            if (speed < 0.0001f)
                return velocity;
            return Vector3.ProjectOnPlane(velocity, GroundNormal).normalized * speed;
        }

        private void UpdateGround()
        {
            float distance = controller.skinWidth + groundProbeDistance;
            if (verticalVelocity <= 0.01f && ProbeGround(distance, out RaycastHit hit))
            {
                IsGrounded = true;
                GroundCollider = hit.collider;
                GroundNormal = hit.normal;
            }
            else if (verticalVelocity <= 0.01f && controller.isGrounded && !ProbeGround(distance, out _, requireWalkable: false))
            {
                // Standing on an edge the sphere probe misses, e.g. the lip of a ledge.
                IsGrounded = true;
                GroundCollider = null;
                GroundNormal = Vector3.up;
            }
            else
            {
                IsGrounded = false;
                GroundCollider = null;
                GroundNormal = Vector3.up;
            }
        }

        private void SnapToGround()
        {
            if (!ProbeGround(groundSnapDistance, out _))
                return;

            controller.Move(Vector3.down * groundSnapDistance);
            UpdateGround();
        }

        private bool ProbeGround(float distance, out RaycastHit hit, bool requireWalkable = true)
        {
            float radius = controller.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (controller.radius + ProbeLift);
            bool found = Physics.SphereCast(origin, radius, Vector3.down, out hit, distance + ProbeLift + (controller.radius - radius),
                collisionMask, QueryTriggerInteraction.Ignore);

            if (!found)
                return false;
            return !requireWalkable || Vector3.Angle(hit.normal, Vector3.up) <= controller.slopeLimit + 0.5f;
        }

        private bool HasHeadroom() => IsSpaceFree(CurrentHeight, standingHeight);

        private bool HasHeadroomToJump()
        {
            float height = IsCrouching && !input.CrouchHeld ? standingHeight : CurrentHeight;
            return IsSpaceFree(CurrentHeight, height + 0.05f);
        }

        /// <summary>True when the capsule section between <paramref name="fromHeight"/> and <paramref name="toHeight"/> above the feet is clear.</summary>
        private bool IsSpaceFree(float fromHeight, float toHeight)
        {
            float radius = controller.radius * 0.9f;
            Vector3 bottom = transform.position + Vector3.up * Mathf.Max(radius, fromHeight - radius);
            Vector3 top = transform.position + Vector3.up * Mathf.Max(radius, toHeight - radius);
            if (top.y <= bottom.y)
                return true;

            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlapBuffer, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlapBuffer[i];
                if (other != controller && !other.transform.IsChildOf(transform))
                    return false;
            }
            return true;
        }

        private void SetHeight(float height)
        {
            CurrentHeight = height;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);

            if (cameraRoot != null)
            {
                Vector3 local = cameraRoot.localPosition;
                float crouchDrop = standingHeight - height;
                local.y = Mathf.Max(0.05f, standingEyeHeight - crouchDrop);
                cameraRoot.localPosition = local;
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Walls and too-steep slopes: drop the velocity component pushing into them so the player slides
            // along instead of building up speed that releases when the contact ends.
            float wallThreshold = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            if (hit.normal.y < wallThreshold)
            {
                Vector3 wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                float into = Vector3.Dot(horizontalVelocity, wallNormal);
                if (into < 0f)
                    horizontalVelocity -= wallNormal * into;
            }

            Rigidbody body = hit.collider.attachedRigidbody;
            if (pushForce <= 0f || body == null || body.isKinematic || hit.moveDirection.y < -0.3f)
                return;

            Vector3 pushDirection = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up).normalized;
            float speedFactor = Mathf.Clamp01(HorizontalSpeed / Mathf.Max(walkSpeed, 0.01f));
            // Contacts arrive once per frame but forces accumulate per physics step, so scale to stay frame-rate independent.
            float frameScale = Time.deltaTime / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            body.AddForceAtPosition(pushDirection * (pushForce * speedFactor * frameScale), hit.point, ForceMode.Force);
        }

        private void OnDrawGizmosSelected()
        {
            var cc = controller != null ? controller : GetComponent<CharacterController>();
            if (cc == null)
                return;

            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Vector3 origin = transform.position + Vector3.up * cc.radius;
            Gizmos.DrawWireSphere(origin + Vector3.down * (cc.skinWidth + groundProbeDistance), cc.radius * 0.95f);
        }
    }
}
