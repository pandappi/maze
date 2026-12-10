using UnityEngine;

namespace MazeParty.Polarity
{
    [CreateAssetMenu(menuName = "Polarity Maze/Prototype Settings")]
    public sealed class PolaritySettings : ScriptableObject
    {
        [Header("Player")]
        [Min(0.1f)] public float walkSpeed = 5f;
        [Min(0.1f)] public float sprintSpeed = 7f;
        [Min(0.1f)] public float groundAcceleration = 32f;
        [Min(0f)] public float airAcceleration = 4f;
        [Min(0.1f)] public float jumpHeight = 0.8f;
        [Min(0.1f)] public float cameraSensitivity = 0.16f;
        [Min(0.1f)] public float horizontalSpeedLimit = 15f;
        [Min(0.1f)] public float upwardSpeedLimit = 12f;
        [Min(0f)] public float hitProtection = 1.5f;
        [Min(0f)] public float landingRecovery = 0.3f;

        [Header("Weapon")]
        [Min(1)] public int ammoCapacity = 5;
        [Min(0.1f)] public float ammoRecharge = 3f;
        [Min(0f)] public float fireInterval = 0.4f;
        [Min(0.1f)] public float shotSpeed = 20f;
        [Min(0f)] public float shotGravity = 9.81f;
        [Min(0.01f)] public float shotRadius = 0.12f;
        [Min(0.1f)] public float shotLifetime = 4f;
        [Min(1)] public int activeFieldsPerPlayer = 4;

        [Header("Fields")]
        [Min(0.1f)] public float fieldRadius = 2.5f;
        [Min(0.1f)] public float fieldLifetime = 4f;
        [Range(0.03f, 0.4f)] public float fieldOpacity = 0.12f;
        [Min(0f)] public float repulsion = 17f;
        [Min(0f)] public float groundRepulsionLift = 7f;
        [Min(0.1f)] public float selfLaunchStepRadius = 0.9f;
        [Min(0f)] public float selfLaunchSpeedMultiplier = 1.5f;
        [Min(0f)] public float selfLaunchLift = 10f;
        [Min(0f)] public float attraction = 8f;
        [Min(0f)] public float attractionCoast = 0.24f;
        [Min(0f)] public float keyRepulsion = 12f;
        [Min(0f)] public float keyAttraction = 3f;
        [Range(0f, 1f)] public float slowdown = 0.35f;
        [Min(0f)] public float slowdownDuration = 0.8f;

        [Header("Round")]
        [Min(0f)] public float firstExplore = 20f;
        [Min(0f)] public float nextExplore = 15f;
        [Min(0f)] public float announcement = 5f;
        [Min(1f)] public float roundDuration = 600f;
        [Min(1f)] public float keyDuration = 75f;
        [Min(1f)] public float lastKeyDuration = 60f;
        [Min(0.1f)] public float keyPickupRadius = 0.8f;
        [Min(0.1f)] public float exitRadius = 1.9f;
        [Min(0f)] public float keyPickupProtection = 0.75f;
        [Min(0f)] public float keyDropLock = 0.5f;
        [Min(0f)] public float keyImpulseMultiplier = 1.3f;
        [Min(0f)] public float stationCooldown = 20f;
    }
}
