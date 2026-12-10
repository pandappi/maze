using MazeParty.Config;
using MazeParty.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeParty.CameraTools
{
    public sealed class PrototypeCameraController : MonoBehaviour
    {
        [SerializeField] private MazePrototypeSettings settings;
        [SerializeField] private PrototypePlayerController target;

        private Vector3 velocity;
        private float yaw = 0f;
        private float pitch = -10f;
        private MazePrototypeSettings RuntimeSettings
        {
            get
            {
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<MazePrototypeSettings>();
                }

                return settings;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            MazePrototypeSettings activeSettings = RuntimeSettings;
            UpdateRotationInput(activeSettings);

            Vector3 focusPosition = target.VisualPivot.position + Vector3.up * 0.8f;
            Vector3 desiredPosition = GetDesiredPosition(focusPosition);
            desiredPosition = ResolveCameraObstruction(focusPosition, desiredPosition);
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                activeSettings.cameraSmoothSeconds);

            transform.LookAt(focusPosition);
        }

        private void UpdateRotationInput(MazePrototypeSettings activeSettings)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * activeSettings.mouseSensitivity;
            pitch -= delta.y * activeSettings.mouseSensitivity;
            pitch = Mathf.Clamp(pitch, activeSettings.minCameraPitch, activeSettings.maxCameraPitch);
        }

        private Vector3 GetDesiredPosition(Vector3 focusPosition)
        {
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = orbit * new Vector3(0f, 0f, -RuntimeSettings.followDistance);
            offset.y += RuntimeSettings.followHeight;
            return focusPosition + offset;
        }

        private Vector3 ResolveCameraObstruction(Vector3 focusPosition, Vector3 desiredPosition)
        {
            Vector3 toCamera = desiredPosition - focusPosition;
            float distance = toCamera.magnitude;
            if (distance <= 0.001f)
            {
                return desiredPosition;
            }

            Vector3 direction = toCamera / distance;
            float radius = RuntimeSettings.cameraCollisionRadius;
            RaycastHit[] hits = Physics.SphereCastAll(
                focusPosition,
                radius,
                direction,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider != null && hit.collider.transform.IsChildOf(target.transform))
                {
                    continue;
                }

                return focusPosition + direction * Mathf.Max(0.4f, hit.distance - RuntimeSettings.cameraCollisionPadding);
            }

            return desiredPosition;
        }
    }
}
