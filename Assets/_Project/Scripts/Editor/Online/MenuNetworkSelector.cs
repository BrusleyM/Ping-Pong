using System.Linq;
using Fusion;
using Fusion.Editor;
using PingPong.Gameplay;
using PingPong.Platform.Network;
using PingPong.Platform.Online;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PingPong.EditorTools.Online
{
    public static class MenuNetworkSelector
    {
        const string MenuScene = "Assets/_Project/Scenes/Menu.unity";
        const string SettingsAsset = "Assets/_Project/Settings/OnlineSettings.asset";
        static readonly string[] AssembliesWithNetworkTypes = { "PingPong.Platform.Online", "Meta.XR.MultiplayerBlocks.Fusion" };

        [MenuItem("Ping Pong/Network/Menu Plays Online (Photon)")]
        public static void PlayOnline()
        {
            WeaveEveryNetworkAssembly();
            Select(bootstrap =>
            {
                var online = GetOrAdd<PhotonNetworkMatch>(bootstrap.gameObject);
                Assign(online, "_settings", Settings());
                return online;
            });
        }

        [MenuItem("Ping Pong/Network/Menu Plays On Same Wi-Fi")]
        public static void PlayOnSameWifi() => Select(bootstrap => GetOrAdd<NgoNetworkMatch>(bootstrap.gameObject));

        static void Select(System.Func<NetworkBootstrap, Component> choose)
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var bootstrap = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<NetworkBootstrap>(true)).Single();
            Assign(bootstrap, "_network._component", choose(bootstrap));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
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
