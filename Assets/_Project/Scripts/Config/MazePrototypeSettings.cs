using UnityEngine;

namespace MazeParty.Config
{
    [CreateAssetMenu(menuName = "Maze Party/Prototype Settings")]
    public sealed class MazePrototypeSettings : ScriptableObject
    {
        [Header("Ground Movement")]
        [Min(0f)] public float moveSpeed = 4.5f;
        [Min(0f)] public float sprintMultiplier = 1.25f;
        [Min(0f)] public float turnSpeed = 720f;
        public float gravity = -24f;

        [Header("Launch")]
        [Min(0f)] public float launchHeight = 12f;
        [Min(0f)] public float launchGravity = 24f;
        [Min(0f)] public float landingRecoverySeconds = 0.1f;
        [Min(0f)] public float spinDegreesPerSecond = 900f;
        [Min(0f)] public float landingProtectionSeconds = 1.2f;

        [Header("Black Hole")]
        [Min(0f)] public float sinkSeconds = 0.6f;
        [Min(0f)] public float hiddenSeconds = 0.2f;
        [Min(0f)] public float portalDiskRadius = 1.1f;
        [Min(0f)] public float portalSpinDegreesPerSecond = 180f;

        [Header("Camera")]
        [Min(0f)] public float followDistance = 5.6f;
        [Min(0f)] public float followHeight = 0.85f;
        [Min(0f)] public float aerialHeight = 24f;
        [Min(0f)] public float aerialBackDistance = 4f;
        [Min(0f)] public float cameraSmoothSeconds = 0.12f;
        [Min(0f)] public float mouseSensitivity = 0.55f;
        public float minCameraPitch = -58f;
        public float maxCameraPitch = 8f;
        [Min(0f)] public float cameraCollisionRadius = 0.28f;
        [Min(0f)] public float cameraCollisionPadding = 0.18f;
    }
}
