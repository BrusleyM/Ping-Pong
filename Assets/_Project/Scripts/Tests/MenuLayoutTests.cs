using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PingPong.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PingPong.Tests
{
    public abstract class MenuCanvasFixture
    {
        protected const float Tolerance = 0.5f;
        const string CardSprite = "ui_panel_inner";
        const string CoverSprite = "ui_panel_large";

        readonly string _scenePath;
        readonly string _canvasName;
        Scene _scene;

        protected MenuCanvasFixture(string scenePath, string canvasName)
        {
            _scenePath = scenePath;
            _canvasName = canvasName;
        }

        protected RectTransform Canvas { get; private set; }

        protected UiTheme Theme { get; private set; }

        [OneTimeSetUp]
        public void OpenScene()
        {
            Theme = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/_Project/Settings/UiTheme.asset");
            _scene = EditorSceneManager.OpenPreviewScene(_scenePath);
            Canvas = (RectTransform)_scene.GetRootGameObjects().Single(root => root.name == _canvasName).transform;
        }

        [OneTimeTearDown]
        public void CloseScene() => EditorSceneManager.ClosePreviewScene(_scene);

        protected void AssertFits(TMP_Text label, string text)
        {
            var box = label.rectTransform.rect.size;
            var needed = label.GetPreferredValues(text, box.x, 0f);

            Assert.That(needed.x, Is.LessThanOrEqualTo(box.x + Tolerance), text);
            Assert.That(needed.y, Is.LessThanOrEqualTo(box.y + Tolerance), text);
        }

        protected bool CoversThePanel(Graphic graphic) => graphic is Image image && image.sprite != null && image.sprite.name == CoverSprite && image.rectTransform.rect.size == Theme.PanelSize && BoundsOf(image.rectTransform).center == Vector2.zero;

        protected bool IsArrangedAtRuntime(RectTransform rect) => rect.parent.GetComponentInParent<LayoutGroup>(true) != null;

        protected RectTransform CardAround(RectTransform rect)
        {
            for (var parent = rect.parent; parent != Canvas; parent = parent.parent)
            {
                if (parent.TryGetComponent(out Image image) && image.sprite != null && image.sprite.name == CardSprite)
                {
                    return (RectTransform)parent;
                }
            }

            return null;
        }

        protected Rect BoundsOf(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var local = corners.Select(corner => (Vector2)Canvas.InverseTransformPoint(corner)).ToList();
            return Rect.MinMaxRect(local.Min(p => p.x), local.Min(p => p.y), local.Max(p => p.x), local.Max(p => p.y));
        }

        protected static Rect Shrink(Rect rect, float by) => Rect.MinMaxRect(rect.xMin + by, rect.yMin + by, rect.xMax - by, rect.yMax - by);

        protected string PathOf(Transform part) => part == Canvas ? _canvasName : PathOf(part.parent) + "/" + part.name;
    }

    [TestFixture("Assets/_Project/Scenes/Menu.unity", "MenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game.unity", "PauseMenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game_GameFeel.unity", "PauseMenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game_Online.unity", "PauseMenuCanvas")]
    public sealed class MenuLayoutTests : MenuCanvasFixture
    {
        public MenuLayoutTests(string scenePath, string canvasName) : base(scenePath, canvasName)
        {
        }

        [Test]
        public void EveryElementStaysInsideItsPanelByTheMinimumMargin()
        {
            var offenders = new List<string>();
            foreach (var graphic in Canvas.GetComponentsInChildren<Graphic>(true))
            {
                var rect = graphic.rectTransform;
                if (CoversThePanel(graphic) || IsArrangedAtRuntime(rect) || rect.GetComponentInParent<ToastPresenter>(true) != null || rect.GetComponentsInParent<Slider>(true).Any(slider => slider.transform != rect))
                {
                    continue;
                }

                var card = CardAround(rect);
                var allowed = card != null ? Shrink(BoundsOf(card), Theme.CardPadding) : Shrink(new Rect(Theme.PanelSize * -0.5f, Theme.PanelSize), Theme.OuterMargin);
                var bounds = BoundsOf(rect);
                if (bounds.xMin < allowed.xMin - Tolerance || bounds.xMax > allowed.xMax + Tolerance || bounds.yMin < allowed.yMin - Tolerance || bounds.yMax > allowed.yMax + Tolerance)
                {
                    offenders.Add($"{PathOf(rect)} {bounds} leaves {allowed}");
                }
            }

            Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
        }

        [Test]
        public void InteractablesOnTheSameScreenAreAtLeastTheSmallGapApart()
        {
            var offenders = new List<string>();
            var screens = Canvas.GetComponentsInChildren<Selectable>(true)
                .Where(selectable => !IsArrangedAtRuntime((RectTransform)selectable.transform))
                .GroupBy(selectable => selectable.GetComponentInParent<PanelPop>(true));
            foreach (var screen in screens)
            {
                var all = screen.Select(selectable => (RectTransform)selectable.transform).ToList();
                for (var i = 0; i < all.Count; i++)
                {
                    for (var j = i + 1; j < all.Count; j++)
                    {
                        var a = BoundsOf(all[i]);
                        var b = BoundsOf(all[j]);
                        var gap = Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax));
                        if (gap < Theme.SmallGap - Tolerance)
                        {
                            offenders.Add($"{PathOf(all[i])} and {PathOf(all[j])} are {gap} apart");
                        }
                    }
                }
            }

            Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
        }

        [Test]
        public void SliderHandlesAreAsTallAndWideAsTheirTrack()
        {
            foreach (var slider in Canvas.GetComponentsInChildren<Slider>(true))
            {
                var track = ((RectTransform)slider.transform).rect.height;

                Assert.That(slider.handleRect.rect.size, Is.EqualTo(new Vector2(track, track)), PathOf(slider.transform));
            }
        }

        [Test]
        public void SliderFillsHaveEndsNoLargerThanTheirHeightSoTheyStayRound()
        {
            foreach (var slider in Canvas.GetComponentsInChildren<Slider>(true))
            {
                var fill = slider.fillRect.GetComponent<Image>();
                var end = fill.sprite.border.x / fill.pixelsPerUnitMultiplier;

                Assert.That(end, Is.LessThanOrEqualTo(slider.fillRect.rect.height * 0.5f + Tolerance), PathOf(slider.transform));
            }
        }

        [Test]
        public void EveryRaycastTargetOfAnInteractableIsAtLeastTheMinimumTargetSize()
        {
            foreach (var selectable in Canvas.GetComponentsInChildren<Selectable>(true))
            {
                var targets = selectable.GetComponentsInChildren<Graphic>(true).Where(graphic => graphic.raycastTarget).ToList();

                Assert.That(targets, Is.Not.Empty, PathOf(selectable.transform));
                foreach (var target in targets)
                {
                    var size = target.rectTransform.rect.size - new Vector2(target.raycastPadding.x + target.raycastPadding.z, target.raycastPadding.y + target.raycastPadding.w);
                    Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(Theme.MinTargetSize - Tolerance), PathOf(target.transform));
                }
            }
        }

        [Test]
        public void TheHeadingsOfAMatchThatCannotPauseFitInsideTheirBoxes()
        {
            var pause = Canvas.Find("Pause");
            if (pause == null)
            {
                Assert.That(Canvas.name, Is.EqualTo("MenuCanvas"));
                return;
            }

            AssertFits(pause.Find("Eyebrow").GetComponent<TMP_Text>(), MenuText.PauseEyebrow(false));
            AssertFits(pause.Find("Title").GetComponent<TMP_Text>(), MenuText.PauseHeading(false));
        }

        [Test]
        public void EveryWrittenTextFitsInsideItsBox()
        {
            var offenders = new List<string>();
            foreach (var text in Canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                var box = text.rectTransform.rect.size;
                var needed = text.GetPreferredValues(text.text, box.x, 0f);
                if (needed.x > box.x + Tolerance || needed.y > box.y + Tolerance)
                {
                    offenders.Add($"{PathOf(text.transform)} needs {needed} in {box}");
                }
            }

            Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
        }
    }

    public sealed class MainMenuScreenLayoutTests : MenuCanvasFixture
    {
        public MainMenuScreenLayoutTests() : base("Assets/_Project/Scenes/Menu.unity", "MenuCanvas")
        {
        }

        [Test]
        public void EveryToastMessageFitsInsideTheToast()
        {
            var label = Canvas.GetComponentInChildren<ToastPresenter>(true).GetComponentInChildren<TMP_Text>(true);

            foreach (var message in MenuText.ToastMessages)
            {
                AssertFits(label, message);
            }
        }

        [Test]
        public void TheToastSitsOutsideThePanelSoItNeverCoversAButton()
        {
            var toast = (RectTransform)Canvas.GetComponentInChildren<ToastPresenter>(true).transform;

            Assert.That(BoundsOf(toast).yMax, Is.LessThanOrEqualTo(Theme.PanelSize.y * -0.5f - Theme.SmallGap + Tolerance));
        }

        [Test]
        public void ListsFilledAtRuntimeHaveRoomForEveryEntry()
        {
            var groups = Canvas.GetComponentsInChildren<VerticalLayoutGroup>(true);

            Assert.That(groups.Select(group => group.name), Is.SupersetOf(new[] { "Levels", "Rooms", "Actions" }));
            foreach (var group in groups)
            {
                var heights = group.name switch
                {
                    "Levels" => Enumerable.Repeat(HeightOf(group, "LevelTemplate"), Theme.Difficulties.Length),
                    "Rooms" => Enumerable.Repeat(HeightOf(group, "RoomTemplate"), LobbyPresenter.MostRooms),
                    _ => group.transform.Cast<RectTransform>().Select(child => child.rect.height)
                };
                var entries = heights.ToList();

                Assert.That(entries.Sum() + group.spacing * (entries.Count - 1), Is.LessThanOrEqualTo(((RectTransform)group.transform).rect.height + Tolerance), PathOf(group.transform));
            }
        }

        [Test]
        public void TheKeyboardGridHoldsEveryKeyInsideItsArea()
        {
            var keyboards = Canvas.GetComponentsInChildren<NicknameKeyboard>(true);

            Assert.That(keyboards, Is.Not.Empty);
            foreach (var keyboard in keyboards)
            {
                var grid = keyboard.GetComponent<GridLayoutGroup>();
                var keys = new SerializedObject(keyboard).FindProperty("_letters").stringValue.Length + 2;
                var columns = grid.constraintCount;
                var rows = Mathf.CeilToInt(keys / (float)columns);
                var needed = Vector2.Scale(grid.cellSize, new Vector2(columns, rows)) + Vector2.Scale(grid.spacing, new Vector2(columns - 1, rows - 1));
                var area = ((RectTransform)grid.transform).rect.size;

                Assert.That(needed.x, Is.LessThanOrEqualTo(area.x + Tolerance));
                Assert.That(needed.y, Is.LessThanOrEqualTo(area.y + Tolerance));
                Assert.That(Mathf.Min(grid.spacing.x, grid.spacing.y), Is.GreaterThanOrEqualTo(Theme.SmallGap));
            }
        }

        static float HeightOf(Component list, string template) => ((RectTransform)list.transform.Find(template)).rect.height;
    }
}
