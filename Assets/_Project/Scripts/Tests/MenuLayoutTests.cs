using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PingPong.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PingPong.Tests
{
    [TestFixture("Assets/_Project/Scenes/Menu.unity", "MenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game.unity", "PauseMenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game_GameFeel.unity", "PauseMenuCanvas")]
    [TestFixture("Assets/_Project/Scenes/Game_Online.unity", "PauseMenuCanvas")]
    public sealed class MenuLayoutTests
    {
        const float Tolerance = 0.5f;
        const string CardSprite = "ui_panel_inner";

        readonly string _scenePath;
        readonly string _canvasName;
        Scene _scene;
        RectTransform _canvas;
        UiTheme _theme;

        public MenuLayoutTests(string scenePath, string canvasName)
        {
            _scenePath = scenePath;
            _canvasName = canvasName;
        }

        [OneTimeSetUp]
        public void OpenScene()
        {
            _theme = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/_Project/Settings/UiTheme.asset");
            _scene = EditorSceneManager.OpenPreviewScene(_scenePath);
            _canvas = (RectTransform)_scene.GetRootGameObjects().Single(root => root.name == _canvasName).transform;
        }

        [OneTimeTearDown]
        public void CloseScene() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void EveryElementStaysInsideItsPanelByTheMinimumMargin()
        {
            var offenders = new List<string>();
            foreach (var graphic in _canvas.GetComponentsInChildren<Graphic>(true))
            {
                var rect = graphic.rectTransform;
                if (CoversThePanel(rect) || IsArrangedAtRuntime(rect) || rect.GetComponentsInParent<Slider>(true).Any(slider => slider.transform != rect))
                {
                    continue;
                }

                var card = CardAround(rect);
                var allowed = card != null ? Shrink(BoundsOf(card), _theme.CardPadding) : Shrink(new Rect(_theme.PanelSize * -0.5f, _theme.PanelSize), _theme.OuterMargin);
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
            var screens = _canvas.GetComponentsInChildren<Selectable>(true)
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
                        if (gap < _theme.SmallGap - Tolerance)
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
            foreach (var slider in _canvas.GetComponentsInChildren<Slider>(true))
            {
                var track = ((RectTransform)slider.transform).rect.height;

                Assert.That(slider.handleRect.rect.size, Is.EqualTo(new Vector2(track, track)), PathOf(slider.transform));
            }
        }

        [Test]
        public void SliderFillsHaveEndsNoLargerThanTheirHeightSoTheyStayRound()
        {
            foreach (var slider in _canvas.GetComponentsInChildren<Slider>(true))
            {
                var fill = slider.fillRect.GetComponent<Image>();
                var end = fill.sprite.border.x / fill.pixelsPerUnitMultiplier;

                Assert.That(end, Is.LessThanOrEqualTo(slider.fillRect.rect.height * 0.5f + Tolerance), PathOf(slider.transform));
            }
        }

        [Test]
        public void ListsFilledAtRuntimeHaveRoomForEveryEntry()
        {
            foreach (var group in _canvas.GetComponentsInChildren<VerticalLayoutGroup>(true))
            {
                var heights = group.name switch
                {
                    "Levels" => Enumerable.Repeat(HeightOf(group, "LevelTemplate"), _theme.Difficulties.Length),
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
            foreach (var keyboard in _canvas.GetComponentsInChildren<NicknameKeyboard>(true))
            {
                var grid = keyboard.GetComponent<GridLayoutGroup>();
                var keys = new SerializedObject(keyboard).FindProperty("_letters").stringValue.Length + 2;
                var columns = grid.constraintCount;
                var rows = Mathf.CeilToInt(keys / (float)columns);
                var needed = Vector2.Scale(grid.cellSize, new Vector2(columns, rows)) + Vector2.Scale(grid.spacing, new Vector2(columns - 1, rows - 1));
                var area = ((RectTransform)grid.transform).rect.size;

                Assert.That(needed.x, Is.LessThanOrEqualTo(area.x + Tolerance));
                Assert.That(needed.y, Is.LessThanOrEqualTo(area.y + Tolerance));
                Assert.That(Mathf.Min(grid.spacing.x, grid.spacing.y), Is.GreaterThanOrEqualTo(_theme.SmallGap));
            }
        }

        static float HeightOf(Component list, string template) => ((RectTransform)list.transform.Find(template)).rect.height;

        bool CoversThePanel(RectTransform rect) => rect.rect.size == _theme.PanelSize;

        bool IsArrangedAtRuntime(RectTransform rect) => rect.parent.GetComponentInParent<LayoutGroup>(true) != null;

        RectTransform CardAround(RectTransform rect)
        {
            for (var parent = rect.parent; parent != _canvas; parent = parent.parent)
            {
                if (parent.TryGetComponent(out Image image) && image.sprite != null && image.sprite.name == CardSprite)
                {
                    return (RectTransform)parent;
                }
            }

            return null;
        }

        Rect BoundsOf(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var local = corners.Select(corner => (Vector2)_canvas.InverseTransformPoint(corner)).ToList();
            return Rect.MinMaxRect(local.Min(p => p.x), local.Min(p => p.y), local.Max(p => p.x), local.Max(p => p.y));
        }

        static Rect Shrink(Rect rect, float by) => Rect.MinMaxRect(rect.xMin + by, rect.yMin + by, rect.xMax - by, rect.yMax - by);

        string PathOf(Transform part) => part == _canvas ? _canvasName : PathOf(part.parent) + "/" + part.name;
    }
}
