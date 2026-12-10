using UnityEditor;
using UnityEditor.SceneManagement;

namespace MazeParty.EditorTools
{
    internal static class OpenPolarityLab
    {
        private const string ScenePath = "Assets/_Project/Scenes/PolarityLab.unity";

        [MenuItem("Tools/Polarity Maze/Open Polarity Lab")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Polarity Lab", "Stop Play mode before opening Polarity Lab.", "OK");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }
    }
}
