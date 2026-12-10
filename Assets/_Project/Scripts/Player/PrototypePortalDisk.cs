using MazeParty.Config;
using UnityEngine;

namespace MazeParty.Player
{
    public sealed class PrototypePortalDisk : MonoBehaviour
    {
        [SerializeField] private MazePrototypeSettings settings;

        private void Update()
        {
            float spinSpeed = settings != null ? settings.portalSpinDegreesPerSecond : 180f;
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        }
    }
}
