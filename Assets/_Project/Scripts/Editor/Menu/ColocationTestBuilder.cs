using System.Linq;
using Framework;
using Meta.XR.BuildingBlocks;
using PingPong.Core;
using PingPong.Platform.Meta;
using PingPong.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static PingPong.EditorTools.MenuUi;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class ColocationTestBuilder
    {
        private const string MarkerPath = "Assets/_Project/Prefabs/General/AlignmentMarker.prefab";
        private const string MarkerMaterialPath = "Assets/_Project/Materials/AlignmentMarker.mat";

        [MenuItem("Ping Pong/Add Colocation Test To Menu Scene")]
        internal static void AddToOpenMenuScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var canvas = (RectTransform)MenuSceneBuilder.FindInScene(scene, "MenuCanvas");
            Theme = MenuAssetsBuilder.Theme != null ? MenuAssetsBuilder.Theme : AssetDatabase.LoadAssetAtPath<UiTheme>(MenuAssetsBuilder.ThemePath);
            AddTo(canvas);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static void AddTo(RectTransform canvas)
        {
            var scene = canvas.gameObject.scene;
            var rig = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<OVRCameraRig>(true)).FirstOrDefault(r => r != null);
            var layer = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<OVRPassthroughLayer>(true)).FirstOrDefault(l => l != null);
            if (rig == null || layer == null)
            {
                Debug.LogWarning("Colocation test needs a camera rig and a passthrough layer in the menu scene.");
                return;
            }

            var host = GetOrCreate("Colocation");
            var anchors = GetOrAdd<SharedSpatialAnchorCore>(host);
            var alignment = GetOrAdd<MetaRoomAlignment>(host);
            Set(alignment, "_anchors", anchors);
            Set(alignment, "_playSpace", rig.transform.parent);
            var headTracking = MenuSceneBuilder.FindInScene(scene, "HeadTracking");
            if (headTracking != null)
            {
                SetSeam(alignment, "_tracking", headTracking.GetComponent<MetaHeadTracking>());
            }

            Set(alignment, "_marker", Marker());

            var passthrough = GetOrAdd<MetaPassthrough>(host);
            Set(passthrough, "_layer", layer);
            SetArray(passthrough, "_cameras", rig.GetComponentsInChildren<Camera>(true));
            var environment = MenuSceneBuilder.FindInScene(scene, "Environment");
            SetArray(passthrough, "_hideInPassthrough", environment != null ? new Object[] { environment.gameObject } : new Object[0]);

            var panel = Panel(canvas, "ColocationTest");
            Heading(panel.transform, "SAME ROOM TEST", "Line up headsets", string.Empty);
            var back = BackButton(panel.transform);
            var share = Button(panel.transform, "Share", "Share", "ui_button_primary", new Vector2(-300f, 20f), new Vector2(480f, 200f), 62f, Color.white);
            var find = Button(panel.transform, "Find", "Find", "ui_button_secondary", new Vector2(300f, 20f), new Vector2(480f, 200f), 62f, Color.white);
            var status = Label(panel.transform, "Status", "One headset presses Share, then the other presses Find.", 44f, false, Color.white, new Vector2(0f, -190f), new Vector2(1200f, 140f));

            var lobby = canvas.Find("WifiLobby");
            var open = Button(lobby, "LineUp", "Line up headsets (test)", "ui_button_tertiary", new Vector2(-340f, -300f), new Vector2(520f, 90f), 36f, Color.white);

            var flow = canvas.GetComponentInChildren<MenuFlowPresenter>(true);
            var switcher = flow.GetComponent<MenuScreenSwitcher>();
            var presenterObject = GetOrCreate("ColocationTestPresenter", canvas);
            RectOf(presenterObject);
            var presenter = GetOrAdd<ColocationTestPresenter>(presenterObject);
            Set(presenter, "_switcher", switcher);
            SetSeam(presenter, "_alignment", alignment);
            SetSeam(presenter, "_passthrough", passthrough);
            Set(presenter, "_share", share);
            Set(presenter, "_find", find);
            Set(presenter, "_status", status);
            Set(presenter, "_placer", canvas.GetComponent<EyeHeightPlacer>());

            var panels = WifiLobbyBuilder.ReadPanels(switcher).Where(p => p.screen != MenuScreen.ColocationTest).ToList();
            panels.Add((MenuScreen.ColocationTest, panel));
            MenuSceneBuilder.WriteScreenPanels(switcher, panels);

            var links = WifiLobbyBuilder.ReadLinks(switcher).Where(l => l.button != null && l.button != open && l.button != back).ToList();
            links.Add((open, MenuScreen.ColocationTest, false));
            links.Add((back, MenuScreen.WifiLobby, true));
            MenuSceneBuilder.WriteLinks(switcher, links);
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Marker()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(MarkerPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Theme.Accent };
            AssetDatabase.CreateAsset(material, MarkerMaterialPath);
            var root = new GameObject("AlignmentMarker");
            Part(root.transform, "Post", PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(0.04f, 0.5f, 0.04f), material);
            Part(root.transform, "Pointer", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.25f), new Vector3(0.04f, 0.04f, 0.5f), material);
            Part(root.transform, "Cap", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), new Vector3(0.1f, 0.1f, 0.1f), material);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, MarkerPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Part(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
