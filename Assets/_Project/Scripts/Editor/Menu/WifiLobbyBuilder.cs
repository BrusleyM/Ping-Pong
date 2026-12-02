using System.Collections.Generic;
using System.Linq;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Platform.Network;
using PingPong.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static PingPong.EditorTools.MenuUi;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class WifiLobbyBuilder
    {
        private static readonly MenuScreen[] OwnScreens = { MenuScreen.WifiLobby, MenuScreen.WifiHosting, MenuScreen.WifiStatus };

        [MenuItem("Ping Pong/Add Wi-Fi Lobby To Menu Scene")]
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
            var flow = canvas.GetComponentInChildren<MenuFlowPresenter>(true);
            var switcher = flow.GetComponent<MenuScreenSwitcher>();
            var friend = (PopButton)new SerializedObject(flow).FindProperty("_friend").objectReferenceValue;

            var networkObject = GetOrCreate("Network");
            var network = GetOrAdd<NgoNetworkMatch>(networkObject);
            var bootstrap = GetOrAdd<NetworkBootstrap>(networkObject);
            SetSeam(bootstrap, "_network", network);

            var lobby = Panel(canvas, "WifiLobby");
            var lobbyBack = BuildLobby(lobby.transform, out var host, out var roomTemplate, out var noRooms);
            var hosting = Panel(canvas, "WifiHosting");
            BuildHosting(hosting.transform, out var hostingRoom, out var cancel);
            var status = Panel(canvas, "WifiStatus");
            BuildStatus(status.transform, out var statusTitle, out var statusDetail, out var statusPrimary, out var statusBack);

            var presenterObject = GetOrCreate("WifiLobbyPresenter", canvas);
            RectOf(presenterObject);
            var presenter = GetOrAdd<WifiLobbyPresenter>(presenterObject);
            Set(presenter, "_switcher", switcher);
            var loader = MenuSceneBuilder.FindInScene(canvas.gameObject.scene, "SceneLoader");
            if (loader != null)
            {
                SetSeam(presenter, "_loader", loader.GetComponent<UnitySceneLoader>());
            }

            Set(presenter, "_host", host);
            Set(presenter, "_roomTemplate", roomTemplate);
            Set(presenter, "_noRooms", noRooms);
            Set(presenter, "_hostingRoom", hostingRoom);
            Set(presenter, "_cancelHosting", cancel);
            Set(presenter, "_statusTitle", statusTitle);
            Set(presenter, "_statusDetail", statusDetail);
            Set(presenter, "_statusPrimary", statusPrimary);
            Set(presenter, "_statusBack", statusBack);

            var panels = ReadPanels(switcher).Where(p => !OwnScreens.Contains(p.screen)).ToList();
            panels.Add((MenuScreen.WifiLobby, lobby));
            panels.Add((MenuScreen.WifiHosting, hosting));
            panels.Add((MenuScreen.WifiStatus, status));
            MenuSceneBuilder.WriteScreenPanels(switcher, panels);

            var links = ReadLinks(switcher).Where(l => l.button != null && l.button != friend && l.button != lobbyBack).ToList();
            links.Add((friend, MenuScreen.WifiLobby, false));
            links.Add((lobbyBack, MenuScreen.ChooseWho, true));
            MenuSceneBuilder.WriteLinks(switcher, links);
        }

        private static PopButton BuildLobby(Transform t, out PopButton host, out PopButton roomTemplate, out TMP_Text noRooms)
        {
            Heading(t, "SAME WI-FI", "Play a friend", "Host a room, or join one nearby.");
            var back = BackButton(t);
            host = Button(t, "Host", "Host a game", "ui_button_primary", new Vector2(-340f, -110f), new Vector2(520f, 220f), 62f, Color.white);
            Label(t, "RoomsLabel", "ROOMS NEARBY", 30f, false, Theme.Accent, new Vector2(340f, 60f), new Vector2(560f, 44f));
            var list = Rect(t, "Rooms", new Vector2(340f, -150f), new Vector2(560f, 400f));
            var layout = GetOrAdd<VerticalLayoutGroup>(list.gameObject);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            roomTemplate = Button(list, "RoomTemplate", "Room", "ui_button_secondary", Vector2.zero, new Vector2(560f, 96f), 44f, Color.white);
            roomTemplate.gameObject.SetActive(false);
            noRooms = Label(list, "NoRooms", "Looking for rooms...", 40f, false, new Color(1f, 1f, 1f, 0.75f), Vector2.zero, new Vector2(560f, 80f));
            return back;
        }

        private static void BuildHosting(Transform t, out TMP_Text room, out PopButton cancel)
        {
            Label(t, "Eyebrow", "HOSTING ON SAME WI-FI", 30f, false, Theme.Accent, new Vector2(0f, 330f), new Vector2(900f, 44f));
            Label(t, "Title", "Waiting for a player", 86f, true, Color.white, new Vector2(0f, 240f), new Vector2(1200f, 110f));
            room = Label(t, "Room", "Room 0000", 170f, true, Theme.Accent, new Vector2(0f, 30f), new Vector2(1200f, 220f));
            Label(t, "Sub", "Your friend picks this room", 44f, false, new Color(1f, 1f, 1f, 0.8f), new Vector2(0f, -110f), new Vector2(1100f, 60f));
            cancel = Button(t, "Cancel", "Cancel", "ui_button_tertiary", new Vector2(0f, -270f), new Vector2(380f, 104f), 48f, Color.white);
        }

        private static void BuildStatus(Transform t, out TMP_Text title, out TMP_Text detail, out PopButton primary, out PopButton back)
        {
            title = Label(t, "Title", "Could not connect", 90f, true, Color.white, new Vector2(0f, 150f), new Vector2(1300f, 120f));
            detail = Label(t, "Detail", "check the room and the Wi-Fi", 48f, false, Theme.Accent, new Vector2(0f, 30f), new Vector2(1200f, 70f));
            primary = Button(t, "Primary", "Try again", "ui_button_danger", new Vector2(0f, -120f), new Vector2(480f, 120f), 54f, Color.white);
            back = Button(t, "Back", "< Back", "ui_button_tertiary", new Vector2(0f, -270f), new Vector2(320f, 90f), 42f, Color.white);
        }

        internal static List<(MenuScreen screen, PanelPop panel)> ReadPanels(Component switcher)
        {
            var result = new List<(MenuScreen, PanelPop)>();
            var array = new SerializedObject(switcher).FindProperty("_panels");
            for (var i = 0; i < array.arraySize; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                var panel = (PanelPop)element.FindPropertyRelative("Panel").objectReferenceValue;
                if (panel != null)
                {
                    result.Add(((MenuScreen)element.FindPropertyRelative("Screen").enumValueIndex, panel));
                }
            }

            return result;
        }

        internal static List<(PopButton button, MenuScreen target, bool back)> ReadLinks(Component switcher)
        {
            var result = new List<(PopButton, MenuScreen, bool)>();
            var array = new SerializedObject(switcher).FindProperty("_links");
            for (var i = 0; i < array.arraySize; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                result.Add(((PopButton)element.FindPropertyRelative("Button").objectReferenceValue, (MenuScreen)element.FindPropertyRelative("Target").enumValueIndex, element.FindPropertyRelative("GoesBack").boolValue));
            }

            return result;
        }
    }
}
