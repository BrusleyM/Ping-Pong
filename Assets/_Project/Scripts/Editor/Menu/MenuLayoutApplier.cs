using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    internal static class MenuLayoutApplier
    {
        [MenuItem("Ping Pong/Apply Menu Layout")]
        internal static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var openBefore = EditorSceneManager.GetActiveScene().path;
            Rebuild(MenuSceneBuilder.MenuPath, MenuSceneBuilder.LayoutMenu);
            Rebuild(MenuSceneBuilder.GamePath, GameMenuBuilder.LayoutPauseMenu);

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
