using System.IO;
using MazeParty.CameraTools;
using MazeParty.Config;
using MazeParty.Player;
using MazeParty.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MazeParty.EditorTools
{
    public static class CreatePrototypeScene
    {
        private const string ScenePath = "Assets/_Project/Scenes/Playground.unity";
        private const string SettingsPath = "Assets/_Project/Config/MazePrototypeSettings.asset";

        [MenuItem("Tools/Maze Party/Create Prototype Scene")]
        public static void Create()
        {
            EnsureFolders();
            EditorSettings.enterPlayModeOptionsEnabled = false;
            GraphicsSettings.defaultRenderPipeline = null;

            MazePrototypeSettings settings = LoadOrCreateSettings();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Playground";

            CreateLighting();
            CreateMaze();
            Transform[] anchors = CreatePortalAnchors();
            GameObject player = CreatePlayer(
                "Local Prototype Player",
                new Vector3(-9f, 0.1f, 9f),
                new Color(0.12f, 0.52f, 0.95f),
                settings,
                anchors,
                addController: true);
            CreatePlayer(
                "Dummy Target Player",
                new Vector3(-8.4f, 0.1f, 7f),
                new Color(0.95f, 0.34f, 0.24f),
                settings,
                anchors,
                addController: false,
                visualScale: 1.25f);
            CreateCamera(settings, player);
            CreateDebugHud(player);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = player;
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            Directory.CreateDirectory("Assets/_Project/Config");
            Directory.CreateDirectory("Assets/_Project/Materials");
        }

        private static MazePrototypeSettings LoadOrCreateSettings()
        {
            MazePrototypeSettings settings = AssetDatabase.LoadAssetAtPath<MazePrototypeSettings>(SettingsPath);
            if (settings != null)
            {
                return settings;
            }

            settings = ScriptableObject.CreateInstance<MazePrototypeSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }

        private static void CreateLighting()
        {
            GameObject lightObject = new GameObject("Sun Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.ambientLight = new Color(0.52f, 0.57f, 0.62f);
        }

        private static void CreateMaze()
        {
            Material floorMaterial = CreateMaterial("Floor_Mat", new Color(0.22f, 0.29f, 0.25f));
            Material wallMaterial = CreateMaterial("Wall_Mat", new Color(0.62f, 0.66f, 0.70f));

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(26f, 0.1f, 26f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            CreateWall("Outer North", new Vector3(0f, 1.5f, 12f), new Vector3(26f, 3f, 0.4f), wallMaterial);
            CreateWall("Outer South", new Vector3(0f, 1.5f, -12f), new Vector3(26f, 3f, 0.4f), wallMaterial);
            CreateWall("Outer East", new Vector3(12f, 1.5f, 0f), new Vector3(0.4f, 3f, 26f), wallMaterial);
            CreateWall("Outer West", new Vector3(-12f, 1.5f, 0f), new Vector3(0.4f, 3f, 26f), wallMaterial);

            CreateWall("Maze Wall A", new Vector3(-6f, 1.5f, 3f), new Vector3(0.4f, 3f, 12f), wallMaterial);
            CreateWall("Maze Wall B", new Vector3(0f, 1.5f, -4f), new Vector3(12f, 3f, 0.4f), wallMaterial);
            CreateWall("Maze Wall C", new Vector3(5f, 1.5f, 4f), new Vector3(0.4f, 3f, 10f), wallMaterial);
            CreateWall("Maze Wall D", new Vector3(-1f, 1.5f, 6f), new Vector3(8f, 3f, 0.4f), wallMaterial);
            CreateWall("Maze Wall E", new Vector3(-7f, 1.5f, -7f), new Vector3(8f, 3f, 0.4f), wallMaterial);
        }

        private static void CreateWall(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Transform[] CreatePortalAnchors()
        {
            Vector3[] positions =
            {
                new Vector3(-9f, 0f, 9f),
                new Vector3(9f, 0f, 9f),
                new Vector3(-9f, 0f, -9f),
                new Vector3(9f, 0f, -9f),
                new Vector3(0f, 0f, 9f),
                new Vector3(8f, 0f, 0f)
            };

            Transform[] anchors = new Transform[positions.Length];
            GameObject parent = new GameObject("Portal Anchors");

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject anchor = new GameObject($"Portal Anchor {i + 1}");
                anchor.transform.SetParent(parent.transform);
                anchor.transform.position = positions[i];
                anchors[i] = anchor.transform;
            }

            return anchors;
        }

        private static GameObject CreatePlayer(
            string name,
            Vector3 position,
            Color color,
            MazePrototypeSettings settings,
            Transform[] anchors,
            bool addController)
        {
            return CreatePlayer(name, position, color, settings, anchors, addController, visualScale: 1f);
        }

        private static GameObject CreatePlayer(
            string name,
            Vector3 position,
            Color color,
            MazePrototypeSettings settings,
            Transform[] anchors,
            bool addController,
            float visualScale)
        {
            Material playerMaterial = CreateMaterial($"{name}_Mat", color);
            Material protectionMaterial = CreateMaterial("Protection_Mat", new Color(0.95f, 0.82f, 0.18f));

            GameObject root = new GameObject(name);
            root.transform.position = position;

            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual Pivot";
            visual.transform.SetParent(root.transform);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f) * visualScale;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = playerMaterial;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Protection Ring";
            ring.transform.SetParent(root.transform);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localScale = new Vector3(1.4f, 0.02f, 1.4f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRenderer = ring.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = protectionMaterial;
            ringRenderer.enabled = false;

            PrototypePlayerController movement = addController ? root.AddComponent<PrototypePlayerController>() : null;
            PrototypePlayerEffects effects = root.AddComponent<PrototypePlayerEffects>();

            if (movement != null)
            {
                SerializedObject movementObject = new SerializedObject(movement);
                movementObject.FindProperty("settings").objectReferenceValue = settings;
                movementObject.FindProperty("visualPivot").objectReferenceValue = visual.transform;
                movementObject.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject effectObject = new SerializedObject(effects);
            effectObject.FindProperty("settings").objectReferenceValue = settings;
            effectObject.FindProperty("visualPivot").objectReferenceValue = visual.transform;
            effectObject.FindProperty("statusRenderer").objectReferenceValue = ringRenderer;
            SerializedProperty anchorProperty = effectObject.FindProperty("portalAnchors");
            anchorProperty.arraySize = anchors.Length;
            for (int i = 0; i < anchors.Length; i++)
            {
                anchorProperty.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            }
            effectObject.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void CreateCamera(MazePrototypeSettings settings, GameObject player)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();

            PrototypeCameraController controller = cameraObject.AddComponent<PrototypeCameraController>();
            SerializedObject serializedObject = new SerializedObject(controller);
            serializedObject.FindProperty("settings").objectReferenceValue = settings;
            serializedObject.FindProperty("target").objectReferenceValue = player.GetComponent<PrototypePlayerController>();
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateDebugHud(GameObject player)
        {
            GameObject hudObject = new GameObject("Prototype Debug HUD");
            PrototypeDebugHud hud = hudObject.AddComponent<PrototypeDebugHud>();
            SerializedObject serializedObject = new SerializedObject(hud);
            serializedObject.FindProperty("playerEffects").objectReferenceValue = player.GetComponent<PrototypePlayerEffects>();
            serializedObject.FindProperty("playerController").objectReferenceValue = player.GetComponent<PrototypePlayerController>();
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material CreateMaterial(string name, Color color)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Diffuse");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                material.shader = shader;
                material.color = color;
                EditorUtility.SetDirty(material);
                return material;
            }

            material = new Material(shader);
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
