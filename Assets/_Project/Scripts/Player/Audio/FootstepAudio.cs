using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// Plays footsteps by distance travelled on the ground, plus jump and landing sounds.
    /// Picks clips from the <see cref="FootstepSurface"/> under the player, or the default set.
    /// </summary>
    [DefaultExecutionOrder(10)]
    [DisallowMultipleComponent]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [Tooltip("Defaults to an AudioSource on this GameObject, adding a 2D one if there is none.")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Used on surfaces without a FootstepSurface.")]
        [SerializeField] private FootstepSoundSet defaultSounds;

        [Header("Stride (metres per step)")]
        [SerializeField, Min(0.1f)] private float walkStepDistance = 1.9f;
        [SerializeField, Min(0.1f)] private float sprintStepDistance = 2.6f;
        [SerializeField, Min(0.1f)] private float crouchStepDistance = 1.2f;
        [Tooltip("Below this speed the stride resets, so the first step after stopping comes quickly.")]
        [SerializeField, Min(0f)] private float minSpeed = 0.5f;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float walkVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float sprintVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.7f;
        [Tooltip("Impact speed in m/s that plays the landing at full volume.")]
        [SerializeField, Min(0.1f)] private float hardLandingSpeed = 12f;

        private float distanceSinceStep;
        private int stepCount;
        private int lastFootstepIndex = -1;
        private int lastJumpIndex = -1;
        private int lastLandingIndex = -1;

        /// <summary>Progress through a left-right stride cycle in [0, 1). Steps land at 0 and 0.5.</summary>
        public float StrideCycle { get; private set; }

        public FootstepSoundSet DefaultSounds
        {
            get => defaultSounds;
            set => defaultSounds = value;
        }

        private void Reset()
        {
            motor = GetComponentInParent<FirstPersonMotor>();
            audioSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (motor == null)
                motor = GetComponentInParent<FirstPersonMotor>();
            if (audioSource == null && !TryGetComponent(out audioSource))
                audioSource = CreateAudioSource();
            if (motor == null)
            {
                Debug.LogError($"{nameof(FootstepAudio)}: needs a {nameof(FirstPersonMotor)}.", this);
                enabled = false;
            }
        }

        private AudioSource CreateAudioSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void OnEnable()
        {
            if (motor == null)
                return;
            motor.Jumped += OnJumped;
            motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor == null)
                return;
            motor.Jumped -= OnJumped;
            motor.Landed -= OnLanded;
        }

        private void Update()
        {
            if (!motor.IsGrounded)
                return;

            float stepDistance = CurrentStepDistance();
            float speed = motor.HorizontalSpeed;

            if (speed < minSpeed)
            {
                distanceSinceStep = stepDistance * 0.5f;
            }
            else
            {
                distanceSinceStep += speed * Time.deltaTime;
                if (distanceSinceStep >= stepDistance)
                {
                    distanceSinceStep = Mathf.Min(distanceSinceStep - stepDistance, stepDistance * 0.5f);
                    stepCount++;
                    PlayFootstep();
                }
            }

            StrideCycle = ((stepCount & 1) + Mathf.Clamp01(distanceSinceStep / stepDistance)) * 0.5f;
        }

        private float CurrentStepDistance() =>
            motor.IsCrouching ? crouchStepDistance : motor.IsSprinting ? sprintStepDistance : walkStepDistance;

        private float CurrentStepVolume() =>
            motor.IsCrouching ? crouchVolume : motor.IsSprinting ? sprintVolume : walkVolume;

        private void PlayFootstep()
        {
            FootstepSoundSet set = ResolveSounds();
            if (set != null)
                Play(set, FootstepSoundSet.Pick(set.Footsteps, ref lastFootstepIndex), CurrentStepVolume());
        }

        private void OnJumped()
        {
            FootstepSoundSet set = ResolveSounds();
            if (set != null)
                Play(set, FootstepSoundSet.Pick(set.Jumps, ref lastJumpIndex), jumpVolume);
        }

        private void OnLanded(float impactSpeed)
        {
            distanceSinceStep = 0f;

            FootstepSoundSet set = ResolveSounds();
            if (set == null)
                return;

            float volume = Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(impactSpeed / hardLandingSpeed));
            AudioClip clip = FootstepSoundSet.Pick(set.Landings, ref lastLandingIndex);
            if (clip == null)
                clip = FootstepSoundSet.Pick(set.Footsteps, ref lastFootstepIndex);
            Play(set, clip, volume);
        }

        private FootstepSoundSet ResolveSounds()
        {
            Collider ground = motor.GroundCollider;
            if (ground != null)
            {
                FootstepSurface surface = ground.GetComponentInParent<FootstepSurface>();
                if (surface != null && surface.Sounds != null)
                    return surface.Sounds;
            }
            return defaultSounds;
        }

        private void Play(FootstepSoundSet set, AudioClip clip, float volume)
        {
            if (clip == null)
                return;
            audioSource.pitch = set.RandomPitch();
            audioSource.PlayOneShot(clip, volume * set.RandomVolume());
        }
    }
}
