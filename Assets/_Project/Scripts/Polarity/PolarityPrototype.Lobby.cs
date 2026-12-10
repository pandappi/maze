using UnityEngine;

namespace MazeParty.Polarity
{
    public sealed partial class PolarityPrototype
    {
        private const string CrewPreference = "PolarityMaze.Crew";
        private CrewMember selectedMember;
        private GameObject lobby;
        private Transform podiumModel;
        private float modelYaw;
        private bool lobbyNetwork;
        private Camera lobbyCamera;
        private CameraClearFlags playClearFlags;
        private Color playBackground;
        private bool playOrthographic;
        private float playOrthoSize;
        private Material podiumMaterial;
        private Material rimMaterial;
        private GUIStyle lobbyText;
        private GUIStyle lobbyTitle;
        private GUIStyle lobbyButton;
        private GUIStyle lobbySmall;
        private static readonly Color Forest = new(0.12f, 0.24f, 0.20f);
        private static readonly Color Paper = new(0.97f, 0.94f, 0.85f);
        private static readonly Color Ink = new(0.13f, 0.19f, 0.16f);
        private static readonly Color Brass = new(0.87f, 0.71f, 0.42f);

        private void OpenLobby()
        {
            ClearRound();
            SetInputCaptured(false);
            if (lobby != null) return;
            lobby = new GameObject("Expedition lobby");
            lobby.transform.SetParent(transform, false);
            lobbyCamera = GetComponentInChildren<Camera>();
            playClearFlags = lobbyCamera.clearFlags;
            playBackground = lobbyCamera.backgroundColor;
            playOrthographic = lobbyCamera.orthographic;
            playOrthoSize = lobbyCamera.orthographicSize;
            lobbyCamera.clearFlags = CameraClearFlags.SolidColor;
            lobbyCamera.backgroundColor = new Color(0.19f, 0.31f, 0.28f);
            lobbyCamera.orthographic = true;
            lobbyCamera.orthographicSize = 1.68f;
            Vector3 focus = Vector3.up * 1.03f;
            lobbyCamera.transform.position = focus + new Vector3(0f, 0.75f, 5.4f);
            lobbyCamera.transform.LookAt(focus);
            Shader solid = Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
                ? "Unlit/Color" : "Universal Render Pipeline/Unlit");
            podiumMaterial = new Material(solid) { color = new Color(0.37f, 0.45f, 0.34f) };
            rimMaterial = new Material(solid) { color = Brass };
            PolarityArena.Piece("Display plinth", PrimitiveType.Cylinder, lobby.transform,
                Vector3.down * 0.10f, new Vector3(1.85f, 0.10f, 1.85f), podiumMaterial);
            PolarityArena.Piece("Brass rim", PrimitiveType.Cylinder, lobby.transform,
                Vector3.down * 0.16f, new Vector3(1.86f, 0.012f, 1.86f), rimMaterial);
            SetLobbyModel(selectedMember);
            UpdateLobbyPreview();
        }

        private void CloseLobby()
        {
            if (lobby == null) return;
            lobbyCamera.clearFlags = playClearFlags;
            lobbyCamera.backgroundColor = playBackground;
            lobbyCamera.orthographic = playOrthographic;
            lobbyCamera.orthographicSize = playOrthoSize;
            lobby.SetActive(false);
            Destroy(lobby);
            Destroy(podiumMaterial);
            Destroy(rimMaterial);
            podiumModel = null;
            lobby = null;
            lobbyNetwork = false;
        }

        private void SetLobbyModel(CrewMember member)
        {
            if (podiumModel != null)
            {
                podiumModel.gameObject.SetActive(false);
                Destroy(podiumModel.gameObject);
            }
            selectedMember = member;
            podiumModel = Instantiate(PolarityCrew.Prefab(member), lobby.transform, false).transform;
            modelYaw = -14f;
        }

        private void SelectMember(CrewMember member)
        {
            if (member == selectedMember || lan?.Running == true) return;
            SetLobbyModel(member);
            PlayerPrefs.SetInt(CrewPreference, (int)member);
            PlayerPrefs.Save();
        }

        private void UpdateLobbyPreview()
        {
            float aspect = lobbyCamera.aspect;
            bool narrow = aspect < 1.05f;
            lobbyCamera.orthographicSize = narrow ? 2.60f : 1.68f;
            Vector3 centre = lobbyCamera.transform.right * (narrow ? 0f : -0.39f * lobbyCamera.orthographicSize * aspect);
            if (narrow) centre.y = 0.88f;
            lobby.transform.position = centre;
            podiumModel.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
        }

        private void LobbyStyles()
        {
            if (lobbyText != null) return;
            hudFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 20);
            lobbyText = new GUIStyle(GUI.skin.label) { font = hudFont, fontSize = 20, alignment = TextAnchor.MiddleLeft };
            lobbyText.normal.textColor = Ink;
            lobbyTitle = new GUIStyle(lobbyText) { fontSize = 38, fontStyle = FontStyle.Bold };
            lobbyButton = new GUIStyle(lobbyText) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };
            lobbySmall = new GUIStyle(lobbyText) { fontSize = 15 };
        }

        private void LobbyLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        private bool LobbyButton(Rect rect, string text, Color background, Color foreground)
        {
            bool hover = rect.Contains(Event.current.mousePosition) && GUI.enabled;
            Fill(rect, hover ? Color.Lerp(background, Brass, 0.18f) : background);
            LobbyLabel(rect, text, lobbyButton, foreground);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawLobby()
        {
            LobbyStyles();
            float scale = Mathf.Min(Screen.width / 760f, Screen.height / 490f);
            scale = Mathf.Clamp(scale, 0.45f, 1.35f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;
            bool narrow = w / h < 1.05f;
            float panelWidth = narrow ? w : Mathf.Clamp(w * 0.39f, 312f, 440f);
            float x = w - panelWidth;
            float y = narrow ? Mathf.Max(50f, h - 350f) : 0f;
            Fill(new Rect(x, y, panelWidth, h - y), Paper);
            Fill(new Rect(x, y, narrow ? panelWidth : 3f, narrow ? 3f : h), Brass);
            LobbyLabel(new Rect(24f, 15f, 240f, 34f), "POLARITY MAZE", lobbyText, Paper);
            float contentTop = narrow ? y + 12f : Mathf.Max(12f, (h - 395f) * 0.5f);
            float left = x + 20f, width = panelWidth - 40f;
            bool networkBusy = lan?.Running == true;
            if (!lobbyNetwork && !networkBusy)
            {
                LobbyLabel(new Rect(left, contentTop, width, 36f), "탐험대 로비", lobbyText, Forest);
                LobbyLabel(new Rect(left, contentTop + 37f, width, 55f), PolarityCrew.Names[(int)selectedMember], lobbyTitle, Ink);
                LobbyLabel(new Rect(left, contentTop + 92f, width, 28f), PolarityCrew.Outfits[(int)selectedMember], lobbySmall, Forest);
                float buttonWidth = (width - 12f) / 3f;
                for (int i = 0; i < PolarityCrew.Names.Length; i++)
                {
                    bool active = i == (int)selectedMember;
                    Rect card = new Rect(left + i * (buttonWidth + 6f), contentTop + 130f, buttonWidth, 47f);
                    if (LobbyButton(card, PolarityCrew.Names[i], active ? Forest : new Color(0.87f, 0.86f, 0.78f), active ? Paper : Ink))
                        SelectMember((CrewMember)i);
                }
                if (LobbyButton(new Rect(left, contentTop + 204f, width, 46f), "훈련장 입장", Forest, Paper)) StartRound(false);
                if (LobbyButton(new Rect(left, contentTop + 257f, width, 37f), "랜덤 미로", new Color(0.86f, 0.86f, 0.77f), Ink)) StartRound(true);
                if (LobbyButton(new Rect(left, contentTop + 301f, width, 37f), "2인 LAN 플레이", new Color(0.86f, 0.86f, 0.77f), Ink)) lobbyNetwork = true;
            }
            else
            {
                LobbyLabel(new Rect(left, contentTop + 6f, width, 55f), "2인 LAN", lobbyTitle, Ink);
                if (!networkBusy)
                {
                    if (LobbyButton(new Rect(left, contentTop + 78f, width, 45f), "방 만들기", Forest, Paper)) StartLan(true);
                    LobbyLabel(new Rect(left, contentTop + 132f, width, 30f), "호스트 IPv4 주소", lobbySmall, Forest);
                    address = GUI.TextField(new Rect(left, contentTop + 163f, width, 33f), address, 20);
                    if (LobbyButton(new Rect(left, contentTop + 207f, width, 40f), "참가하기", Forest, Paper)) StartLan(false);
                }
                LobbyLabel(new Rect(left, contentTop + (networkBusy ? 86f : 250f), width, 48f), connectionMessage, lobbySmall, Ink);
                if (LobbyButton(new Rect(left, contentTop + 307f, width, 36f), networkBusy ? "연결 취소" : "캐릭터 선택으로", Brass, Ink))
                {
                    if (networkBusy) StopLan();
                    connectionMessage = string.Empty;
                    lobbyNetwork = false;
                }
            }

            Rect view = narrow ? new Rect(0f, 50f, w, y - 50f) : new Rect(0f, 50f, x, h - 50f);
            if (lobby != null)
            {
                if (Event.current.type == EventType.MouseDrag && Event.current.button == 0 && view.Contains(Event.current.mousePosition))
                {
                    modelYaw -= Event.current.delta.x * 0.9f;
                    Event.current.Use();
                }
                LobbyLabel(new Rect(24f, view.yMax - 37f, view.width - 40f, 28f), "드래그해서 회전", lobbySmall, Paper);
            }
            GUI.matrix = previous;
        }
    }
}
