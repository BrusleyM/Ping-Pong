using Fusion;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using PingPong.Platform.Online;
using UnityEditor;
using UnityEngine;

namespace PingPong.EditorTools.Online
{
    public static class OnlineVoiceRigBuilder
    {
        const string Folder = "Assets/_Project/Prefabs/Online";
        const string SpeakerPath = Folder + "/OnlineVoiceSpeaker.prefab";
        const string SessionPath = Folder + "/OnlineSession.prefab";
        const string SettingsAsset = "Assets/_Project/Settings/OnlineSettings.asset";

        [MenuItem("Ping Pong/Network/Build Online Voice")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Online");
            OnlineVoiceRig session = BuildSession(BuildSpeaker());
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<OnlineSettings>(SettingsAsset));
            settings.FindProperty("_sessionPrefab").objectReferenceValue = session;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static GameObject BuildSpeaker()
        {
            var root = new GameObject("OnlineVoiceSpeaker");
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            root.AddComponent<Speaker>();
            return Save(root, SpeakerPath);
        }

        static OnlineVoiceRig BuildSession(GameObject speaker)
        {
            var root = new GameObject("OnlineSession");
            root.AddComponent<NetworkRunner>();
            var recorder = root.AddComponent<Recorder>();
            var client = root.AddComponent<FusionVoiceClient>();
            var rig = root.AddComponent<OnlineVoiceRig>();
            Write(recorder, "recordingEnabled", property => property.boolValue = false);
            Write(recorder, "recordWhenJoined", property => property.boolValue = false);
            Write(recorder, "voiceDetection", property => property.boolValue = true);
            Write(recorder, "microphoneType", property => property.enumValueIndex = (int)Recorder.MicType.Photon);
            Write(client, "usePrimaryRecorder", property => property.boolValue = true);
            Write(client, "primaryRecorder", property => property.objectReferenceValue = recorder);
            Write(client, "speakerPrefab", property => property.objectReferenceValue = speaker);
            Write(rig, "_client", property => property.objectReferenceValue = client);
            Write(rig, "_recorder", property => property.objectReferenceValue = recorder);
            return Save(root, SessionPath).GetComponent<OnlineVoiceRig>();
        }

        static void Write(Object target, string name, System.Action<SerializedProperty> set)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name) ?? throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field {name}.");
            set(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Save(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
