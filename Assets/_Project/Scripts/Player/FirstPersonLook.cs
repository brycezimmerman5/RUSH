using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// Mouse and gamepad look. Yaw turns the player body so movement follows the view; pitch tilts only the camera root.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonInput))]
    public class FirstPersonLook : MonoBehaviour
    {
        [Tooltip("Pitch pivot. Usually the parent of the player camera.")]
        [SerializeField] private Transform cameraRoot;

        [Header("Sensitivity")]
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField, Min(0f)] private float gamepadSensitivity = 180f;
        [SerializeField] private bool invertY;

        [Header("Limits & Smoothing")]
        [SerializeField, Range(1f, 89.9f)] private float maxPitch = 85f;
        [Tooltip("Seconds to settle on the target rotation. 0 gives raw, unfiltered aim.")]
        [SerializeField, Range(0f, 0.1f)] private float smoothTime;

        private FirstPersonInput input;
        private float targetYaw;
        private float targetPitch;
        private float yaw;
        private float pitch;

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Max(0f, value);
        }

        public float GamepadSensitivity
        {
            get => gamepadSensitivity;
            set => gamepadSensitivity = Mathf.Max(0f, value);
        }

        public bool InvertY
        {
            get => invertY;
            set => invertY = value;
        }

        public Transform CameraRoot => cameraRoot;

        private void Reset() => cameraRoot = FindDefaultCameraRoot(transform);

        private void Awake()
        {
            input = GetComponent<FirstPersonInput>();
            if (cameraRoot == null)
                cameraRoot = FindDefaultCameraRoot(transform);
            if (cameraRoot == null)
                Debug.LogError($"{nameof(FirstPersonLook)}: assign a camera root.", this);
        }

        private void Start()
        {
            float startPitch = cameraRoot != null ? Mathf.DeltaAngle(0f, cameraRoot.localEulerAngles.x) : 0f;
            SetRotation(transform.eulerAngles.y, startPitch);
        }

        private void Update()
        {
            if (cameraRoot == null)
                return;

            Vector2 look = input.Look;
            Vector2 delta = input.LookIsPointerDelta
                ? look * mouseSensitivity
                : look * (gamepadSensitivity * Time.unscaledDeltaTime);

            if (Time.timeScale <= 0f)
                delta = Vector2.zero;

            targetYaw += delta.x;
            targetPitch = Mathf.Clamp(targetPitch + (invertY ? delta.y : -delta.y), -maxPitch, maxPitch);

            if (smoothTime > 0f)
            {
                float t = 1f - Mathf.Exp(-Time.deltaTime / smoothTime);
                yaw = Mathf.Lerp(yaw, targetYaw, t);
                pitch = Mathf.Lerp(pitch, targetPitch, t);
            }
            else
            {
                yaw = targetYaw;
                pitch = targetPitch;
            }

            ApplyRotation();
        }

        /// <summary>Snaps the view to a yaw/pitch in degrees, e.g. after a respawn or teleport.</summary>
        public void SetRotation(float newYaw, float newPitch)
        {
            targetYaw = yaw = newYaw;
            targetPitch = pitch = Mathf.Clamp(newPitch, -maxPitch, maxPitch);
            ApplyRotation();
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraRoot != null)
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        internal static Transform FindDefaultCameraRoot(Transform player)
        {
            Camera cam = player.GetComponentInChildren<Camera>(true);
            if (cam == null)
                return null;
            return cam.transform.parent != null && cam.transform.parent != player ? cam.transform.parent : cam.transform;
        }
    }
}
