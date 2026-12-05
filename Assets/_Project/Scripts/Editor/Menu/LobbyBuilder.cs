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
    internal static class LobbyBuilder
    {
        private static readonly Vector2 KeySize = new Vector2(190f, 90f);
        private static readonly MenuScreen[] OwnScreens = { MenuScreen.Lobby, MenuScreen.LobbyHosting, MenuScreen.LobbyStatus, MenuScreen.LobbyVisibility, MenuScreen.LobbyCode };

        [MenuItem("Ping Pong/Add Lobby To Menu Scene")]
        internal static void AddToOpenMenuScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            LoadTheme();
            LevelPrefabs.Edit(scene, MenuLevelLayout.Level, edited => AddTo((RectTransform)SceneObjects.Find(edited, "MenuCanvas")), "UI");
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
            SetSeam(bootstrap, "_local", network);
            MenuNetworkWiring.AnnounceLocalPlayWired(bootstrap);

            var lobby = Panel(canvas, "Lobby");
            var lobbyBack = BuildLobby(lobby.transform, out var host, out var enterCode, out var roomTemplate, out var noRooms);
            var hosting = Panel(canvas, "LobbyHosting");
            BuildHosting(hosting.transform, out var hostingRoom, out var cancel);
            var status = Panel(canvas, "LobbyStatus");
            BuildStatus(status.transform, out var statusTitle, out var statusDetail, out var statusPrimary, out var statusBack);
            var visibility = Panel(canvas, "LobbyVisibility");
            var visibilityBack = BuildVisibility(visibility.transform, out var hostPublic, out var hostPrivate);

            var presenterObject = GetOrCreate("LobbyPresenter", canvas);
            RectOf(presenterObject);
            var presenter = GetOrAdd<LobbyPresenter>(presenterObject);
            var codePanel = GetOrAdd<RoomCodePanel>(presenterObject);
            var code = Panel(canvas, "LobbyCode");
            var codeBack = BuildCodeEntry(code.transform, codePanel);

            Set(presenter, "_switcher", switcher);
            var loader = SceneObjects.Find(canvas.gameObject.scene, "SceneLoader");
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
            Set(presenter, "_lobbyEyebrow", TextOf(lobby.transform, "Eyebrow"));
            Set(presenter, "_lobbyTitle", TextOf(lobby.transform, "Title"));
            Set(presenter, "_lobbyHint", TextOf(lobby.transform, "Sub"));
            Set(presenter, "_roomsHeading", TextOf(lobby.transform, "RoomsLabel"));
            Set(presenter, "_enterCode", enterCode);
            Set(presenter, "_hostPublic", hostPublic);
            Set(presenter, "_hostPrivate", hostPrivate);
            Set(presenter, "_codePanel", codePanel);
            Set(presenter, "_hostingEyebrow", TextOf(hosting.transform, "Eyebrow"));
            Set(presenter, "_hostingHint", TextOf(hosting.transform, "Sub"));

            var panels = ReadPanels(switcher).Where(p => !OwnScreens.Contains(p.screen)).ToList();
            panels.Add((MenuScreen.Lobby, lobby));
            panels.Add((MenuScreen.LobbyVisibility, visibility));
            panels.Add((MenuScreen.LobbyCode, code));
            panels.Add((MenuScreen.LobbyHosting, hosting));
            panels.Add((MenuScreen.LobbyStatus, status));
            MenuSceneBuilder.WriteScreenPanels(switcher, panels);

            var links = ReadLinks(switcher).Where(l => l.button != null && l.button != friend && l.button != lobbyBack && l.button != visibilityBack && l.button != codeBack).ToList();
            links.Add((friend, MenuScreen.Lobby, false));
            links.Add((lobbyBack, MenuScreen.ChooseWho, true));
            links.Add((visibilityBack, MenuScreen.Lobby, true));
            links.Add((codeBack, MenuScreen.Lobby, true));
            MenuSceneBuilder.WriteLinks(switcher, links);
        }

        private static PopButton BuildLobby(Transform t, out PopButton host, out PopButton enterCode, out PopButton roomTemplate, out TMP_Text noRooms)
        {
            var heading = Heading(t, "SAME WI-FI", "Play a friend", "Host a room, or join one nearby.");
            var back = BackButton(t);
            var rooms = Label(t, "RoomsLabel", "ROOMS NEARBY", 30f, false, Theme.Accent, new Vector2(340f, Under(heading, Theme.SmallGap, 44f)), new Vector2(560f, 44f)).rectTransform;
            var listHeight = BottomOf(rooms) - Theme.SmallGap + InnerHalf.y;
            var listY = Under(rooms, Theme.SmallGap, listHeight);
            var actions = Rect(t, "Actions", new Vector2(-340f, listY), new Vector2(520f, listHeight));
            var column = GetOrAdd<VerticalLayoutGroup>(actions.gameObject);
            column.spacing = Theme.RowGap;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = column.childControlHeight = false;
            column.childForceExpandWidth = column.childForceExpandHeight = false;
            host = Button(actions, "Host", "Host a game", "ui_button_primary", Vector2.zero, new Vector2(520f, 180f), 62f, Color.white);
            enterCode = Button(actions, "EnterCode", "Enter code", "ui_button_secondary", Vector2.zero, new Vector2(520f, 140f), 52f, Color.white);
            var list = Rect(t, "Rooms", new Vector2(340f, listY), new Vector2(560f, listHeight));
            var layout = GetOrAdd<VerticalLayoutGroup>(list.gameObject);
            layout.spacing = Theme.SmallGap;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            roomTemplate = Button(list, "RoomTemplate", "Room", "ui_button_secondary", Vector2.zero, new Vector2(560f, 92f), 44f, Color.white);
            roomTemplate.gameObject.SetActive(false);
            noRooms = Label(list, "NoRooms", "Looking for rooms...", 40f, false, new Color(1f, 1f, 1f, 0.75f), Vector2.zero, new Vector2(560f, 80f));
            return back;
        }

        private static PopButton BuildVisibility(Transform t, out PopButton everyone, out PopButton friendOnly)
        {
            Heading(t, "HOST ONLINE", "Who can join?", string.Empty);
            var choice = new Vector2(480f, 190f);
            everyone = Button(t, "Public", "Public", "ui_button_primary", new Vector2(-280f, -60f), choice, 66f, Color.white);
            friendOnly = Button(t, "Private", "Private", "ui_button_secondary", new Vector2(280f, -60f), choice, 66f, Color.white);
            var noteY = Under(RectOf(everyone.gameObject), Theme.SmallGap, 60f);
            Label(t, "PublicNote", "Listed for anyone to join", 36f, false, new Color(1f, 1f, 1f, 0.8f), new Vector2(-280f, noteY), new Vector2(500f, 60f));
            Label(t, "PrivateNote", "Friends join with your code", 36f, false, new Color(1f, 1f, 1f, 0.8f), new Vector2(280f, noteY), new Vector2(500f, 60f));
            return BackButton(t);
        }

        private static PopButton BuildCodeEntry(Transform t, RoomCodePanel panel)
        {
            var heading = Heading(t, "PRIVATE ROOM", "Enter code", string.Empty);
            var slots = Label(t, "Slots", MenuText.CodeSlots(string.Empty), 80f, true, Theme.Accent, new Vector2(0f, Under(heading, Theme.SmallGap, 98f)), new Vector2(900f, 98f));
            var firstRow = Under(slots.rectTransform, Theme.SmallGap, KeySize.y);
            var digits = new PopButton[10];
            for (var digit = 1; digit <= 9; digit++)
            {
                digits[digit] = Key(t, digit.ToString(), (digit - 1) % 3, (digit - 1) / 3, firstRow, "ui_button_secondary");
            }

            var erase = Key(t, "Del", 0, 3, firstRow, "ui_button_tertiary");
            digits[0] = Key(t, "0", 1, 3, firstRow, "ui_button_secondary");
            var join = Key(t, "Join", 2, 3, firstRow, "ui_button_primary");

            Set(panel, "_slots", slots);
            Set(panel, "_erase", erase);
            Set(panel, "_join", join);
            var serialized = new SerializedObject(panel);
            var keys = serialized.FindProperty("_digitKeys");
            keys.arraySize = digits.Length;
            for (var i = 0; i < digits.Length; i++)
            {
                keys.GetArrayElementAtIndex(i).objectReferenceValue = digits[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return BackButton(t);
        }

        private static PopButton Key(Transform t, string label, int column, int row, float firstRow, string sprite)
        {
            var position = new Vector2((column - 1) * (KeySize.x + Theme.SmallGap), firstRow - row * (KeySize.y + Theme.SmallGap));
            return Button(t, "Key " + label, label, sprite, position, KeySize, 48f, Color.white);
        }

        private static TMP_Text TextOf(Transform panel, string name) => panel.GetComponentsInChildren<TMP_Text>(true).First(text => text.name == name);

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
