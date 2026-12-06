using System.Collections.Generic;
using System.Linq;
using Framework;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Presentation;
using PingPong.Tutorial;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PingPong.EditorTools.MenuUi;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class GameMenuBuilder
    {
        private const float CanvasMetres = 0.9f;

        private static readonly string[] PauseMenuParts = { "UI", "PlayerSpace", "Systems" };
        private static readonly string[] WiredParts = PauseMenuParts.Concat(new[] { "GameStarter", "TeamColouring" }).ToArray();

        internal const string PauseMenuRoot = "PauseMenu";
        internal const string PauseMenuCanvasRoot = "PauseMenuCanvas";

        [MenuItem("Ping Pong/Build Game Menus")]
        internal static void Build()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MenuAssetsBuilder.Build();
            Theme = MenuAssetsBuilder.Theme;
            var scene = EditorSceneManager.OpenScene(MenuSceneBuilder.GamePath, OpenSceneMode.Single);
            LevelPrefabs.Edit(scene, GameLevelLayout.Level, Wire, WiredParts);
            EditorSceneManager.SaveScene(scene, MenuSceneBuilder.GamePath);
            Debug.Log("Ping Pong: Game menus built.");
        }

        internal static void LayoutPauseMenu(Scene scene) => LevelPrefabs.Edit(scene, GameLevelLayout.Level, BuildPauseMenu, PauseMenuParts);

        private static void Wire(Scene scene)
        {
            var modes = FindOnly<GameModeController>(scene);
            var grip = FindOnly<PaddleGrip>(scene);

            Shelve(scene, "ModeMenuMeta");

            var starter = GetOrAdd<GameStarter>(GetOrCreate("GameStarter"));
            Set(starter, "_modes", modes);
            var applier = GetOrAdd<SettingsApplier>(GetOrCreate("SettingsApplier"));
            Set(applier, "_paddleGrip", grip);

            var colouring = GetOrAdd<TeamColouring>(GetOrCreate("TeamColouring"));
            Set(colouring, "_theme", Theme);
            Set(colouring, "_playerHandle", HandleOf(grip.transform));
            Set(colouring, "_opponentHandle", HandleOf(SceneObjects.Find(scene, "AIPaddle")));

            BuildPauseMenu(scene);
            WireTutorial(scene);
        }

        [MenuItem("Ping Pong/Wire Game Tutorial")]
        internal static void WireGameTutorial()
        {
            var scene = EditorSceneManager.OpenScene(MenuSceneBuilder.GamePath, OpenSceneMode.Single);
            LevelPrefabs.Edit(scene, GameLevelLayout.Level, WireTutorial, "UI", "Systems");
            EditorSceneManager.SaveScene(scene, MenuSceneBuilder.GamePath);
            Debug.Log("Ping Pong: Game tutorial wired.");
        }

        private static void WireTutorial(Scene scene)
        {
            var tutorial = SceneObjects.Find(scene, "Tutorial");
            tutorial.gameObject.SetActive(true);
            var director = tutorial.GetComponentInChildren<TutorialDirector>(true);
            Set(director, "_modes", FindOnly<GameModeController>(scene));
            Set(director, "_match", FindOnly<MatchController>(scene));
            Set(director, "_paddle", FindOnly<PaddleGrip>(scene));
            SetSeam(director, "_loader", SceneObjects.Find(scene, "SceneLoader").GetComponent<UnitySceneLoader>());
            var prompt = tutorial.GetComponentInChildren<TutorialPromptView>(true);
            Set(prompt, "_ownZone", SceneObjects.Find(scene, "OwnZone").gameObject);
            Set(prompt, "_opponentZone", SceneObjects.Find(scene, "OpponentZone").gameObject);
        }

        private static Renderer HandleOf(Transform paddle) =>
            paddle.GetComponentsInChildren<Renderer>(true).FirstOrDefault(renderer => renderer.name == "HandleMesh");

        private static T FindOnly<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        private static void Shelve(Scene scene, string name)
        {
            var target = SceneObjects.Find(scene, name);
            if (target != null)
            {
                target.gameObject.SetActive(false);
            }
        }

        private static Vector2 Below(PopButton above, float height) => new Vector2(0f, Under(RectOf(above.gameObject), Theme.SmallGap, height));

        private static void BuildPauseMenu(Scene scene)
        {
            var modes = FindOnly<GameModeController>(scene);
            var head = SceneObjects.Find(scene, "CenterEyeAnchor");
            var loader = GetOrAdd<UnitySceneLoader>(GetOrCreate("SceneLoader"));
            var controller = GetOrCreate(PauseMenuRoot);
            var canvasObject = GetOrCreate(PauseMenuCanvasRoot);
            var canvas = GetOrAdd<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            GetOrAdd<UnityEngine.UI.GraphicRaycaster>(canvasObject);
            var rect = (RectTransform)canvasObject.transform;
            rect.sizeDelta = new Vector2(1600f, 900f);
            rect.localScale = Vector3.one * (CanvasMetres / 1600f);

            Cover(rect, "Backdrop");
            ModeMenuBuilder.AddCanvasTemplate(canvas, "ISDK_RayCanvasInteraction", ModeMenuBuilder.RayCanvasTemplateGuid);
            ModeMenuBuilder.AddCanvasTemplate(canvas, "ISDK_PokeCanvasInteraction", ModeMenuBuilder.PokeCanvasTemplateGuid);

            var panels = new List<(MenuScreen screen, PanelPop panel)>();
            var links = new List<(PopButton button, MenuScreen target, bool back)>();

            var pause = Panel(rect, "Pause");
            var t = pause.transform;
            var heading = Heading(t, MenuText.PauseEyebrow(true), MenuText.PauseHeading(true), string.Empty);
            var pauseEyebrow = t.Find("Eyebrow").GetComponent<TMP_Text>();
            var pauseHeading = heading.GetComponent<TMP_Text>();
            const float resumeHeight = 110f;
            const float rowHeight = 92f;
            const float quitHeight = 64f;
            var resume = Button(t, "Resume", "Resume", "ui_button_primary", new Vector2(0f, Under(heading, Theme.SmallGap, resumeHeight)), new Vector2(560f, resumeHeight), 60f, Color.white);
            var restart = Button(t, "Restart", "Restart", "ui_button_secondary", Below(resume, rowHeight), new Vector2(460f, rowHeight), 48f, Color.white);
            var hasAlignTable = t.Find("AlignTable") != null;
            var toggleSize = new Vector2(hasAlignTable ? 390f : 460f, rowHeight);
            var toggleOffset = Vector2.right * (hasAlignTable ? (toggleSize.x + Theme.SmallGap) * 0.5f : 0f);
            var passthrough = Button(t, "Passthrough", "Passthrough: OFF", "ui_button_secondary", Below(restart, rowHeight) - toggleOffset, toggleSize, 38f, Color.white);
            if (hasAlignTable)
            {
                Rect(t, "AlignTable", Below(restart, rowHeight) + toggleOffset, toggleSize);
            }

            var settings = Button(t, "Settings", "Settings", "ui_button_secondary", Below(passthrough, rowHeight), new Vector2(460f, rowHeight), 48f, Color.white);
            var quit = Button(t, "QuitToMenu", "Quit to main menu", "ui_button_tertiary", Below(settings, quitHeight), new Vector2(380f, quitHeight), 30f, Color.white);
            const float voiceWidth = 300f;
            var voiceOffset = Vector2.right * ((RectOf(quit.gameObject).sizeDelta.x + voiceWidth) * 0.5f + Theme.SmallGap);
            var quitRow = RectOf(quit.gameObject).anchoredPosition;
            var microphone = Button(t, "Microphone", "Mic: ON", "ui_button_secondary", quitRow - voiceOffset, new Vector2(voiceWidth, quitHeight), 30f, Color.white);
            var friendVoice = Button(t, "FriendVoice", "Friend: heard", "ui_button_secondary", quitRow + voiceOffset, new Vector2(voiceWidth, quitHeight), 30f, Color.white);
            panels.Add((MenuScreen.Pause, pause));
            links.Add((settings, MenuScreen.Settings, false));

            var settingsPanel = MenuSceneBuilder.BuildSettings(rect, out var settingsBack);
            panels.Add((MenuScreen.Settings, settingsPanel));
            links.Add((settingsBack, MenuScreen.Pause, true));

            var over = Panel(rect, "GameOver");
            var o = over.transform;
            var resultEyebrow = Label(o, "Eyebrow", MenuText.MatchOver, 30f, false, Theme.Accent, new Vector2(0f, 330f), new Vector2(900f, 44f));
            var resultTitle = Label(o, "Result", "You win!", 120f, true, Theme.Accent, new Vector2(0f, Under(resultEyebrow.rectTransform, Theme.SmallGap, 150f)), new Vector2(1200f, 150f));
            var resultScore = Label(o, "Score", "11 : 7", 90f, true, Color.white, new Vector2(0f, Under(resultTitle.rectTransform, Theme.SmallGap, 110f)), new Vector2(900f, 110f));
            var again = Button(o, "PlayAgain", MenuText.PlayAgain, "ui_button_primary", new Vector2(0f, Under(resultScore.rectTransform, Theme.SmallGap, 120f)), new Vector2(560f, 120f), 60f, Color.white);
            var change = Button(o, "ChangeDifficulty", "Change difficulty", "ui_button_secondary", Below(again, 100f), new Vector2(520f, 100f), 46f, Color.white);
            var main = Button(o, "MainMenu", "Main menu", "ui_button_tertiary", Below(change, 72f), new Vector2(320f, 72f), 34f, Color.white);
            panels.Add((MenuScreen.GameOver, over));

            var confirm = MenuSceneBuilder.BuildConfirm(rect);

            var switcher = GetOrAdd<MenuScreenSwitcher>(controller);
            MenuSceneBuilder.WriteScreenPanels(switcher, panels);
            MenuSceneBuilder.WriteLinks(switcher, links);

            var presenter = GetOrAdd<PauseMenuPresenter>(controller);
            Set(presenter, "_modes", modes);
            Set(presenter, "_switcher", switcher);
            Set(presenter, "_root", canvasObject);
            var placer = GetOrAdd<EyeHeightPlacer>(canvasObject);
            Set(placer, "_eyes", head);
            Set(placer, "_target", canvasObject.transform);
            SetF(placer, "_distanceInFront", 0.75f);
            SetF(placer, "_heightOffset", -0.05f);
            SetEnum(placer, "_facing", (int)PlacementFacing.SameAsViewDirection);
            Set(presenter, "_placer", placer);
            ViewHeightSetup.Wire(canvasObject.scene, modes, canvasObject, placer);
            Set(presenter, "_pauseEyebrow", pauseEyebrow);
            Set(presenter, "_pauseHeading", pauseHeading);
            Set(presenter, "_resume", resume);
            Set(presenter, "_restart", restart);
            Set(presenter, "_passthrough", passthrough);
            Set(presenter, "_passthroughState", passthrough.GetComponentInChildren<TMP_Text>(true));
            Set(presenter, "_quitToMenu", quit);
            Set(presenter, "_microphone", microphone);
            Set(presenter, "_microphoneState", microphone.GetComponentInChildren<TMP_Text>(true));
            Set(presenter, "_friendVoice", friendVoice);
            Set(presenter, "_friendVoiceState", friendVoice.GetComponentInChildren<TMP_Text>(true));
            Set(presenter, "_playAgain", again);
            Set(presenter, "_playAgainLabel", again.GetComponentInChildren<TMP_Text>(true));
            Set(presenter, "_changeDifficulty", change);
            Set(presenter, "_mainMenu", main);
            Set(presenter, "_resultEyebrow", resultEyebrow);
            Set(presenter, "_resultTitle", resultTitle);
            Set(presenter, "_resultScore", resultScore);
            Set(presenter, "_confirm", confirm);
            SetSeam(presenter, "_loader", loader);
            canvasObject.SetActive(false);
        }
    }
}
