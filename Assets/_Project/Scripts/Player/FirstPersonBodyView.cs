using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// Puts the first-person camera on the body model's eyes, a short step forward of the face.
    /// The head stays on the mesh so the shadow and the body stay intact.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonMotor))]
    [RequireComponent(typeof(FirstPersonLook))]
    public class FirstPersonBodyView : MonoBehaviour
    {
        [Tooltip("How far up the head, from the neck joint to the crown, the eyes sit.")]
        [SerializeField, Range(0.2f, 0.9f)] private float eyeAlongHead = 0.5f;
        [Tooltip("Metres to push the camera forward from the eyes, clear of the face.")]
        [SerializeField, Min(0f)] private float forwardOffset = 0.15f;

        private FirstPersonMotor motor;
        private FirstPersonLook look;
        private Transform head;
        private bool placed;

        private void Awake()
        {
            motor = GetComponent<FirstPersonMotor>();
            look = GetComponent<FirstPersonLook>();
        }

        private void LateUpdate()
        {
            if (placed)
                return;

            if (head == null)
                head = FindNamed(transform, "mixamorig:Head");
            if (head == null)
                return;

            PlaceCamera();
            placed = true;
        }

        private void PlaceCamera()
        {
            Transform crown = FindNamed(head, "mixamorig:HeadTop_End");
            Vector3 eye = crown != null ? Vector3.Lerp(head.position, crown.position, eyeAlongHead) : head.position;
            Vector3 localEye = transform.InverseTransformPoint(eye);
            motor.SetStandingEyeHeight(localEye.y);

            Transform cameraRoot = look.CameraRoot;
            if (cameraRoot == null)
                return;

            Vector3 local = cameraRoot.localPosition;
            local.x = localEye.x;
            local.z = localEye.z + forwardOffset;
            cameraRoot.localPosition = local;

            Camera view = cameraRoot.GetComponentInChildren<Camera>();
            if (view != null)
                view.nearClipPlane = 0.05f;
        }

        private static Transform FindNamed(Transform root, string boneName)
        {
            Transform[] bones = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i].name == boneName)
                    return bones[i];
            }

            return null;
        }
    }
}
