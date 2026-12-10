using UnityEngine;

namespace MazeParty.Polarity
{
    public sealed partial class PolarityPrototype
    {
        private Font hudFont;
        private GUIStyle hudText;
        private GUIStyle hudLetter;
        private GUIStyle hudObjective;

        private void DrawPlayHud(bool client)
        {
            if (hudText == null)
            {
                hudFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 18);
                hudText = new GUIStyle(GUI.skin.label) { font = hudFont, fontSize = 15, alignment = TextAnchor.MiddleLeft };
                hudText.normal.textColor = Color.white;
                hudLetter = new GUIStyle(hudText) { fontSize = 29, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                hudObjective = new GUIStyle(hudText) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }

            RoundPhase phase = client ? clientPhase : round.Phase;
            bool hasKey = client ? clientHasKey : round.Key?.Holder == local;
            bool grounded = client ? clientGrounded : local.Grounded;
            bool tumbled = client ? clientTumbling : local.Tumbled;
            bool north = local.Pole == Pole.North;
            int ammo = client ? clientAmmo : local.Ammo;
            bool last = phase == RoundPhase.LastAnnouncement || phase == RoundPhase.LastActive;
            int capacity = last ? 1 : settings.ammoCapacity;
            float phaseLeft = client ? clientPhaseLeft : round.PhaseEnds - now;
            string prompt = client ? clientPrompt : round.Prompt(local, now);
            bool trainingLane = !randomMaze && local.Feet.z < -3f && !hasKey;
            bool hasTarget = client ? clientHasTarget : round.HasTarget;
            Pole keyPole = client ? clientKeyPole : round.TargetPole;

            Color panel = new Color(0.045f, 0.075f, 0.10f, 0.92f);
            Color poleColor = north ? new Color(1f, 0.40f, 0.46f) : new Color(0.37f, 0.72f, 1f);
            Fill(new Rect(16f, 16f, 176f, 54f), panel);
            Fill(new Rect(16f, 16f, 4f, 54f), poleColor);
            GUI.Label(new Rect(24f, 16f, 40f, 54f), north ? "N" : "S", hudLetter);
            GUI.Label(new Rect(70f, 18f, 114f, 28f), north ? "내 극 · 왼쪽 클릭" : "내 극 · 오른쪽 클릭", hudText);
            float pipWidth = 100f / capacity;
            for (int i = 0; i < capacity; i++)
            {
                Fill(new Rect(72f + i * pipWidth, 52f, pipWidth - 3f, 5f), i < ammo ? poleColor : Color.gray);
            }

            string action;
            if (tumbled) action = "공중 회전 중 · 착지 후 조작 가능";
            else if (!string.IsNullOrEmpty(prompt)) action = prompt;
            else if (hasKey) action = "열쇠를 들고 출구로";
            else if (last) action = $"마지막 열쇠  ·  {Mathf.CeilToInt(phaseLeft)}초";
            else if (trainingLane && !grounded) action = "난간 너머 열쇠를 향해 이동하세요";
            else if (trainingLane && stepReady) action = "W로 노란 원을 밟아 난간을 넘으세요";
            else if (trainingLane) action = "앞쪽 바닥 화살표에 내 극을 쏘세요";
            else if (phase == RoundPhase.Explore) action = "미로에서 출구를 찾으세요";
            else if (phase == RoundPhase.Announcement) action = $"열쇠 도착까지 {Mathf.CeilToInt(phaseLeft)}초";
            else action = $"{PoleName(keyPole)}극 열쇠를 확보하세요";
            float width = Mathf.Min(Screen.width - 24f, Mathf.Max(205f, hudObjective.CalcSize(new GUIContent(action)).x + 34f));
            Rect goal = new Rect((Screen.width - width) * 0.5f, Screen.height - 65f, width, 48f);
            Fill(goal, panel);
            GUI.Label(goal, action, hudObjective);

            GUI.Label(new Rect(Screen.width * 0.5f - 12f, Screen.height * 0.5f - 12f, 24f, 24f), "+", reticle);
            if (hasTarget) Indicator(client ? clientKeyDirection : indicatedKey, "KEY", Color.yellow, 0f);
            if (opponent.Feet.y > 3f) Indicator(opponent.Center, "^", Color.red, 23f);
            DrawKnownExits(hasKey);
            if (showDiagnostics)
            {
                float remaining = client ? clientRoundLeft : round.RoundEnds - now;
                bool spent = client ? clientAirShotUsed : local.AirShotUsed;
                GUILayout.BeginArea(new Rect(16f, 79f, 245f, 120f), GUI.skin.box);
                GUILayout.Label($"{(randomMaze ? "Maze" : "Training")}   #{seed}");
                GUILayout.Label($"{phase}   {phaseLeft:0}s   /   Round {remaining:0}s");
                GUILayout.Label($"{(grounded ? "Grounded" : tumbled ? "Tumbling" : "Airborne")}   /   Air shot {(spent ? "used" : "ready")}");
                GUILayout.Label($"Ammo {ammo}/{capacity}   ·   F3 to hide");
                GUILayout.EndArea();
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
