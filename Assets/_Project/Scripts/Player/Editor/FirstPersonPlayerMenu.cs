using UnityEditor;
using UnityEngine;

namespace Rush.Player.Editor
{
    internal static class FirstPersonPlayerMenu
    {
        private const float EyeHeight = 1.68f;

        /// <summary>
        /// Builds Player > CameraRoot > Camera in the open scene. Reuses the scene's Main Camera when it isn't
        /// already parented, so URP camera data and post-processing settings carry over.
        /// </summary>
        [MenuItem("GameObject/RUSH/First-Person Player", false, 10)]
        private static void CreatePlayer(MenuCommand command)
        {
            var player = new GameObject("Player") { tag = "Player" };
            Undo.RegisterCreatedObjectUndo(player, "Create First-Person Player");
            GameObjectUtility.SetParentAndAlign(player, command.context as GameObject);
            if (command.context == null && SceneView.lastActiveSceneView != null)
                player.transform.position = SceneView.lastActiveSceneView.pivot;

            var cameraRoot = new GameObject("CameraRoot").transform;
            Undo.RegisterCreatedObjectUndo(cameraRoot.gameObject, "Create First-Person Player");
            cameraRoot.SetParent(player.transform, false);
            cameraRoot.localPosition = new Vector3(0f, EyeHeight, 0f);

            Camera cam = Camera.main;
            if (cam != null && cam.transform.parent == null && cam.GetComponentInParent<FirstPersonMotor>() == null)
            {
                Undo.SetTransformParent(cam.transform, cameraRoot, "Create First-Person Player");
                Undo.RecordObject(cam.transform, "Create First-Person Player");
            }
            else
            {
                var cameraObject = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create First-Person Player");
                cameraObject.transform.SetParent(cameraRoot, false);
                cam = cameraObject.GetComponent<Camera>();
                if (Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length > 1)
                    Object.DestroyImmediate(cameraObject.GetComponent<AudioListener>());
            }

            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 75f;

            Undo.AddComponent<CharacterController>(player);
            Undo.AddComponent<FirstPersonInput>(player);
            var look = Undo.AddComponent<FirstPersonLook>(player);
            var motor = Undo.AddComponent<FirstPersonMotor>(player);
            Undo.AddComponent<FirstPersonBodyView>(player);

            var audioSource = Undo.AddComponent<AudioSource>(player);
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            Undo.AddComponent<FootstepAudio>(player);

            if (cam.GetComponent<FirstPersonCameraEffects>() == null)
                Undo.AddComponent<FirstPersonCameraEffects>(cam.gameObject);

            AssignReference(look, "cameraRoot", cameraRoot);
            AssignReference(motor, "cameraRoot", cameraRoot);

            Selection.activeGameObject = player;
        }

        private static void AssignReference(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
