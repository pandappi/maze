using MazeParty.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeParty.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypePlayerController : MonoBehaviour
    {
        [SerializeField] private MazePrototypeSettings settings;
        [SerializeField] private Transform visualPivot;

        private CharacterController characterController;
        private PrototypePlayerEffects effects;
        private Vector3 verticalVelocity;
        private Vector2 hudMoveInput;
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

        public bool CanMove => effects == null || effects.CanMove;
        public Transform VisualPivot => visualPivot == null ? transform : visualPivot;

        public Vector3 Position => transform.position;

        public void SetHudMoveInput(Vector2 input)
        {
            hudMoveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void DebugStep(Vector2 input)
        {
            if (!CanMove)
            {
                return;
            }

            Move(input, 1.5f);
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            effects = GetComponent<PrototypePlayerEffects>();

            if (visualPivot == null)
            {
                visualPivot = transform;
            }
        }

        private void Update()
        {
            if (!CanMove)
            {
                return;
            }

            MoveFromKeyboard();
            ApplyGravity();
        }

        private void MoveFromKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            Vector2 input = Vector2.zero;
            if (keyboard.aKey.isPressed)
            {
                input.x -= 1f;
            }

            if (keyboard.dKey.isPressed)
            {
                input.x += 1f;
            }

            if (keyboard.sKey.isPressed)
            {
                input.y -= 1f;
            }

            if (keyboard.wKey.isPressed)
            {
                input.y += 1f;
            }

            input += hudMoveInput;
            input = Vector2.ClampMagnitude(input, 1f);

            if (input.sqrMagnitude <= 0.001f)
            {
                return;
            }

            MazePrototypeSettings activeSettings = RuntimeSettings;
            float multiplier = keyboard.leftShiftKey.isPressed ? activeSettings.sprintMultiplier : 1f;
            Move(input, activeSettings.moveSpeed * multiplier * Time.deltaTime);
        }

        private void Move(Vector2 input, float distance)
        {
            Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 move = forward * input.y + right * input.x;
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            if (characterController != null && characterController.enabled)
            {
                characterController.Move(move * distance);
            }
            else
            {
                transform.position += move * distance;
            }

            Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                RuntimeSettings.turnSpeed * Time.deltaTime);
        }

        private void ApplyGravity()
        {
            if (characterController.isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
            }

            verticalVelocity.y += RuntimeSettings.gravity * Time.deltaTime;
            characterController.Move(verticalVelocity * Time.deltaTime);
        }
    }
}
