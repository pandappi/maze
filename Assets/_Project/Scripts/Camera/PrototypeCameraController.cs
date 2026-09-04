using MazeParty.Config;
using MazeParty.Player;
using UnityEngine;

namespace MazeParty.CameraTools
{
    public sealed class PrototypeCameraController : MonoBehaviour
    {
        [SerializeField] private MazePrototypeSettings settings;
        [SerializeField] private PrototypePlayerController target;

        private Vector3 velocity;

        private void LateUpdate()
        {
            if (settings == null || target == null)
            {
                return;
            }

            Vector3 desiredPosition = GetDesiredPosition();
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                settings.cameraSmoothSeconds);

            transform.LookAt(target.VisualPivot.position + Vector3.up * 0.8f);
        }

        private Vector3 GetDesiredPosition()
        {
            PrototypePlayerEffects effects = target.GetComponent<PrototypePlayerEffects>();
            bool aerial = effects != null
                && (effects.State == PrototypeActionState.LaunchRise
                    || effects.State == PrototypeActionState.LaunchObserve
                    || effects.State == PrototypeActionState.LaunchFall);

            if (aerial)
            {
                return target.transform.position
                    + Vector3.up * settings.aerialHeight
                    + Vector3.back * settings.aerialBackDistance;
            }

            return target.transform.position
                - target.transform.forward * settings.followDistance
                + Vector3.up * settings.followHeight;
        }
    }
}
