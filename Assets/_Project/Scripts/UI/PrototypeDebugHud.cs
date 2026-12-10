using MazeParty.Player;
using UnityEngine;

namespace MazeParty.UI
{
    public sealed class PrototypeDebugHud : MonoBehaviour
    {
        [SerializeField] private PrototypePlayerEffects playerEffects;
        [SerializeField] private PrototypePlayerController playerController;

        private bool moveForward;
        private bool moveBack;
        private bool moveLeft;
        private bool moveRight;
        private int clickCount;
        private string lastAction = "Ready";

        private void Awake()
        {
            if (playerEffects == null)
            {
                playerEffects = FindFirstObjectByType<PrototypePlayerEffects>();
            }

            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PrototypePlayerController>();
            }
        }

        private void Update()
        {
            if (playerController == null)
            {
                return;
            }

            Vector2 input = Vector2.zero;
            if (moveLeft)
            {
                input.x -= 1f;
            }

            if (moveRight)
            {
                input.x += 1f;
            }

            if (moveBack)
            {
                input.y -= 1f;
            }

            if (moveForward)
            {
                input.y += 1f;
            }

            playerController.SetHudMoveInput(input);
        }

        private void OnGUI()
        {
            const int width = 260;
            const int height = 330;
            GUILayout.BeginArea(new Rect(16, 16, width, height), GUI.skin.box);
            GUILayout.Label("Maze Party Prototype");
            GUILayout.Label("WASD: Move   B: Black hole");

            if (playerEffects == null)
            {
                GUILayout.Label("Player not connected.");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"State: {playerEffects.State}");
            GUILayout.Label($"Clicks: {clickCount}");
            GUILayout.Label($"Last: {lastAction}");
            if (playerController != null)
            {
                Vector3 position = playerController.Position;
                GUILayout.Label($"Pos: {position.x:0.0}, {position.y:0.0}, {position.z:0.0}");
            }

            DrawMoveButtons();

            if (GUILayout.Button("Black Hole Move"))
            {
                clickCount++;
                lastAction = "Black Hole";
                playerEffects.TryBlackHoleMove();
            }

            GUILayout.EndArea();
        }

        private void DrawMoveButtons()
        {
            GUILayout.Space(6);
            if (playerController == null)
            {
                GUILayout.Label("Move buttons not connected.");
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Space(72);
            moveForward = GUILayout.RepeatButton("Forward", GUILayout.Width(100));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            moveLeft = GUILayout.RepeatButton("Left", GUILayout.Width(80));
            GUILayout.Space(12);
            moveRight = GUILayout.RepeatButton("Right", GUILayout.Width(80));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Space(72);
            moveBack = GUILayout.RepeatButton("Back", GUILayout.Width(100));
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Step Forward"))
            {
                clickCount++;
                lastAction = "Step Forward";
                playerController.DebugStep(Vector2.up);
            }

            if (GUILayout.Button("Step Back"))
            {
                clickCount++;
                lastAction = "Step Back";
                playerController.DebugStep(Vector2.down);
            }
            GUILayout.EndHorizontal();
        }
    }
}
