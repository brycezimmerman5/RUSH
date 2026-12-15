using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// Head bob synced to footsteps, a spring-damped dip on landing, and a sprint FOV kick.
    /// Lives on the player camera and only offsets its local position and field of view.
    /// </summary>
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraEffects : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [Tooltip("Optional. When set, the bob follows its stride so the camera dips on each footstep sound.")]
        [SerializeField] private FootstepAudio footsteps;

        [Header("Head Bob")]
        [SerializeField] private bool headBob = true;
        [SerializeField, Min(0f)] private float verticalAmplitude = 0.04f;
        [SerializeField, Min(0f)] private float horizontalAmplitude = 0.025f;
        [SerializeField, Min(0f)] private float sprintAmplitudeMultiplier = 1.4f;
        [SerializeField, Min(0f)] private float crouchAmplitudeMultiplier = 0.6f;
        [Tooltip("Metres per step when no FootstepAudio is assigned.")]
        [SerializeField, Min(0.1f)] private float fallbackStepDistance = 2f;
        [SerializeField, Min(0.1f)] private float bobBlendSpeed = 10f;

        [Header("Landing")]
        [SerializeField] private bool landingDip = true;
        [Tooltip("Metres of dip per m/s of impact speed.")]
        [SerializeField, Min(0f)] private float dipPerImpactSpeed = 0.012f;
        [SerializeField, Min(0f)] private float maxDip = 0.2f;
        [SerializeField, Min(1f)] private float springStiffness = 120f;
        [SerializeField, Min(0f)] private float springDamping = 16f;

        [Header("Field of View")]
        [SerializeField] private bool sprintFov = true;
        [SerializeField, Range(0f, 30f)] private float sprintFovIncrease = 8f;
        [SerializeField, Min(0.1f)] private float fovBlendSpeed = 8f;

        private Camera cam;
        private Vector3 baseLocalPosition;
        private float bobPhase;
        private float bobWeight;
        private float dipOffset;
        private float dipVelocity;
        private float fovOffset;

        /// <summary>FOV with no effects applied. Set this from graphics settings instead of writing to the camera directly.</summary>
        public float BaseFieldOfView { get; set; }

        private void Reset()
        {
            motor = GetComponentInParent<FirstPersonMotor>();
            footsteps = GetComponentInParent<FootstepAudio>();
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (motor == null)
                motor = GetComponentInParent<FirstPersonMotor>();
            if (footsteps == null)
                footsteps = GetComponentInParent<FootstepAudio>();
            if (motor == null)
            {
                Debug.LogError($"{nameof(FirstPersonCameraEffects)}: needs a {nameof(FirstPersonMotor)} in a parent.", this);
                enabled = false;
                return;
            }

            baseLocalPosition = transform.localPosition;
            BaseFieldOfView = cam.fieldOfView;
        }

        private void OnEnable()
        {
            if (motor != null)
                motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor == null)
                return;
            motor.Landed -= OnLanded;
            transform.localPosition = baseLocalPosition;
            cam.fieldOfView = BaseFieldOfView;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            transform.localPosition = baseLocalPosition + UpdateBob(dt) + Vector3.up * UpdateDip(dt);
            cam.fieldOfView = BaseFieldOfView + UpdateFov(dt);
        }

        private Vector3 UpdateBob(float dt)
        {
            float speed = motor.HorizontalSpeed;
            float targetWeight = headBob && motor.IsGrounded ? Mathf.Clamp01(speed / Mathf.Max(motor.WalkSpeed, 0.01f)) : 0f;
            bobWeight = Mathf.Lerp(bobWeight, targetWeight, 1f - Mathf.Exp(-bobBlendSpeed * dt));

            if (footsteps != null && footsteps.isActiveAndEnabled)
                bobPhase = footsteps.StrideCycle * 2f * Mathf.PI;
            else if (motor.IsGrounded)
                bobPhase = Mathf.Repeat(bobPhase + speed * dt / fallbackStepDistance * Mathf.PI, 2f * Mathf.PI);

            if (bobWeight < 0.001f)
                return Vector3.zero;

            float multiplier = motor.IsCrouching ? crouchAmplitudeMultiplier : motor.IsSprinting ? sprintAmplitudeMultiplier : 1f;
            float amount = bobWeight * multiplier;
            // Lowest point at phase 0 and π, which is where FootstepAudio plays each step.
            float vertical = -Mathf.Cos(bobPhase * 2f) * verticalAmplitude * amount;
            float horizontal = Mathf.Sin(bobPhase) * horizontalAmplitude * amount;
            return new Vector3(horizontal, vertical, 0f);
        }

        private float UpdateDip(float dt)
        {
            float acceleration = -springStiffness * dipOffset - springDamping * dipVelocity;
            dipVelocity += acceleration * dt;
            dipOffset += dipVelocity * dt;
            return dipOffset;
        }

        private float UpdateFov(float dt)
        {
            float target = sprintFov && motor.IsSprinting && motor.IsMoving ? sprintFovIncrease : 0f;
            fovOffset = Mathf.Lerp(fovOffset, target, 1f - Mathf.Exp(-fovBlendSpeed * dt));
            return fovOffset;
        }

        private void OnLanded(float impactSpeed)
        {
            if (!landingDip)
                return;
            float dip = Mathf.Min(impactSpeed * dipPerImpactSpeed, maxDip);
            // A downward kick lets the spring produce a smooth dip and recovery instead of a one-frame snap.
            dipVelocity -= dip * Mathf.Sqrt(springStiffness) * 1.6f;
        }
    }
}
