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
        [Min(0f)] public float launchRiseSeconds = 0.55f;
        [Min(0f)] public float launchObserveSeconds = 1.5f;
        [Min(0f)] public float launchFallSeconds = 0.65f;
        [Min(0f)] public float landingRecoverySeconds = 0.1f;
        [Min(0f)] public float launchSpinTurns = 2f;
        [Min(0f)] public float landingProtectionSeconds = 1.2f;

        [Header("Black Hole")]
        [Min(0f)] public float sinkSeconds = 0.6f;
        [Min(0f)] public float hiddenSeconds = 0.2f;
        [Min(0f)] public float portalFallHeight = 7f;
        [Min(0f)] public float portalFallSeconds = 0.6f;

        [Header("Camera")]
        [Min(0f)] public float followDistance = 6.5f;
        [Min(0f)] public float followHeight = 4f;
        [Min(0f)] public float aerialHeight = 24f;
        [Min(0f)] public float aerialBackDistance = 4f;
        [Min(0f)] public float cameraSmoothSeconds = 0.12f;
    }
}
