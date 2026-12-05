using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    internal static class MenuLayoutApplier
    {
        private static readonly string[] GameScenes =
        {
            MenuSceneBuilder.GamePath,
            "Assets/_Project/Scenes/Game_GameFeel.unity",
            "Assets/_Project/Scenes/Game_Online.unity"
        };

        [MenuItem("Ping Pong/Apply Menu Layout")]
        internal static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var openBefore = EditorSceneManager.GetActiveScene().path;
            Rebuild(MenuSceneBuilder.MenuPath, MenuSceneBuilder.LayoutMenu);
            foreach (var path in GameScenes)
            {
                Rebuild(path, GameMenuBuilder.BuildPauseMenu);
            }

            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(openBefore))
            {
                EditorSceneManager.OpenScene(openBefore, OpenSceneMode.Single);
            }

            Debug.Log("Ping Pong: Menu layout applied.");
        }

        private static void Rebuild(string path, System.Action<Scene> build)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            MenuUi.LoadTheme();
            build(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
