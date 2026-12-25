using System.Linq;
using Fusion;
using Fusion.Editor;
using PingPong.Gameplay;
using PingPong.Platform.Online;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools.Online
{
    public static class OnlineMenuWiring
    {
        const string MenuScene = "Assets/_Project/Scenes/Menu.unity";
        const string SettingsAsset = "Assets/_Project/Settings/OnlineSettings.asset";
        static readonly string[] AssembliesWithNetworkTypes = { "PingPong.Platform.Online", "Meta.XR.MultiplayerBlocks.Fusion" };

        [MenuItem("Ping Pong/Network/Add Online Play To Menu Scene")]
        public static void AddOnlinePlay()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            LevelPrefabs.Edit(scene, MenuLevelLayout.Network, edited => Wire(OnlyBootstrapIn(edited)), MenuLevelLayout.Network.Name);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static NetworkBootstrap OnlyBootstrapIn(Scene scene) => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<NetworkBootstrap>(true)).Single();

        [InitializeOnLoadMethod]
        static void WireOnlinePlayWheneverTheMenuIsBuilt() => MenuNetworkWiring.LocalPlayWired += Wire;

        static void Wire(NetworkBootstrap bootstrap)
        {
            WeaveEveryNetworkAssembly();
            var online = GetOrAdd<PhotonNetworkMatch>(bootstrap.gameObject);
            Assign(online, "_settings", Settings());
            Assign(bootstrap, "_online._component", online);
        }

        static T GetOrAdd<T>(GameObject owner) where T : Component => owner.TryGetComponent(out T existing) ? existing : owner.AddComponent<T>();

        static void Assign(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static OnlineSettings Settings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<OnlineSettings>(SettingsAsset);
            if (settings != null) return settings;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsAsset));
            AssetDatabase.Refresh();
            settings = ScriptableObject.CreateInstance<OnlineSettings>();
            AssetDatabase.CreateAsset(settings, SettingsAsset);
            AssetDatabase.SaveAssets();
            return settings;
        }

        static void WeaveEveryNetworkAssembly()
        {
            NetworkProjectConfig config = NetworkProjectConfig.Global;
            string[] missing = AssembliesWithNetworkTypes.Except(config.AssembliesToWeave).ToArray();
            if (missing.Length == 0) return;
            config.AssembliesToWeave = config.AssembliesToWeave.Concat(missing).ToArray();
            NetworkProjectConfigUtilities.SaveGlobalConfig(config);
        }
    }
}
