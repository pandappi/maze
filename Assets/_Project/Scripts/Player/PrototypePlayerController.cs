using MazeParty.Config;
using UnityEngine;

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

        public bool CanMove => effects == null || effects.CanMove;
        public Transform VisualPivot => visualPivot == null ? transform : visualPivot;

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
            if (settings == null || !CanMove)
            {
                return;
            }

            MoveFromKeyboard();
            ApplyGravity();
        }

        private void MoveFromKeyboard()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);

            if (input.sqrMagnitude <= 0.001f)
            {
                return;
            }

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

            float multiplier = Input.GetKey(KeyCode.LeftShift) ? settings.sprintMultiplier : 1f;
            characterController.Move(move * (settings.moveSpeed * multiplier * Time.deltaTime));

            Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                settings.turnSpeed * Time.deltaTime);
        }

        private void ApplyGravity()
        {
            if (characterController.isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
            }

            verticalVelocity.y += settings.gravity * Time.deltaTime;
            characterController.Move(verticalVelocity * Time.deltaTime);
        }
    }
}
