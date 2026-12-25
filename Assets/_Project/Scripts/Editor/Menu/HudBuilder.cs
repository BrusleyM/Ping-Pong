using PingPong.Presentation;
using PingPong.Tutorial;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PingPong.EditorTools.MenuUi;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class HudBuilder
    {
        internal const string ScoreboardPrefabPath = "Assets/_Project/Prefabs/UI/Scoreboard.prefab";
        internal const string MatchPrefabPath = "Assets/_Project/Prefabs/Match.prefab";

        internal const string TutorialPrefabPath = "Assets/_Project/Prefabs/Tutorial/Tutorial.prefab";

        private const float BoardMetres = 1.8f;
        private const float BoardPixels = 1200f;
        private const float BannerCopyWidth = 1160f;
        private static readonly Vector2 ContinueSize = new Vector2(280f, 110f);
        private static readonly Vector2 BackToMenuSize = new Vector2(440f, 110f);
        private const float BannerCopyMinimumWidth = 560f;
        private const float WrongZoneAlpha = 0.45f;
        private const string RightZoneMaterialPath = "Assets/_Project/Materials/ReturnZone.mat";
        private const string WrongZoneMaterialPath = "Assets/_Project/Materials/ReturnZoneWrong.mat";
        private const float WrappedTitleHeight = 130f;
        private const float WrappedTitleMinimumShare = 0.6f;

        [MenuItem("Ping Pong/Build HUD")]
        internal static void Build()
        {
            Theme = AssetDatabase.LoadAssetAtPath<UiTheme>(MenuAssetsBuilder.ThemePath);
            HudSprites.Build(Theme);
            EditPrefab(ScoreboardPrefabPath, BuildScoreboard);
            EditPrefab(MatchPrefabPath, root => BuildBanner(root.GetComponentInChildren<MatchBanner>(true)));
            AssetDatabase.SaveAssets();
            Debug.Log("Ping Pong: HUD built.");
        }

        [MenuItem("Ping Pong/Build Tutorial Prompt")]
        internal static void BuildTutorialPromptPanel()
        {
            Theme = AssetDatabase.LoadAssetAtPath<UiTheme>(MenuAssetsBuilder.ThemePath);
            EditPrefab(TutorialPrefabPath, root => BuildTutorialPrompt(root.GetComponentInChildren<TutorialPromptView>(true)));
            AssetDatabase.SaveAssets();
            Debug.Log("Ping Pong: Tutorial prompt built.");
        }

        private static void BuildScoreboard(GameObject root)
        {
            var board = root.transform.Find("Board");
            Clear(board);
            board.localScale = Vector3.one;
            var canvas = WorldCanvas(board, "Canvas", new Vector2(BoardPixels, 400f), BoardMetres / BoardPixels);

            var local = BuildPlate(canvas, "LocalPlate", new Vector2(-310f, 0f), false);
            var opponent = BuildPlate(canvas, "OpponentPlate", new Vector2(310f, 0f), true);
            var net = Picture(canvas, "Net", null, Vector2.zero, HudLayout.NetSize);
            net.sprite = MenuAssetsBuilder.SpriteAt(HudSprites.ScoreNet);
            net.type = Image.Type.Simple;
            Round(canvas, "NetBall", new Vector2(-6f, 138f), 26f, Theme.Accent);

            var scoreboard = root.GetComponent<MatchScoreboard>();
            Set(scoreboard, "_theme", Theme);
            Set(scoreboard, "_localFill", local.fill);
            Set(scoreboard, "_localBorder", local.border);
            Set(scoreboard, "_localName", local.name);
            Set(scoreboard, "_localScore", local.score);
            Set(scoreboard, "_localServe", local.serve);
            Set(scoreboard, "_opponentFill", opponent.fill);
            Set(scoreboard, "_opponentBorder", opponent.border);
            Set(scoreboard, "_opponentName", opponent.name);
            Set(scoreboard, "_opponentLevel", opponent.level);
            Set(scoreboard, "_opponentScore", opponent.score);
            Set(scoreboard, "_opponentServe", opponent.serve);
        }

        private static (Image fill, Image border, TMP_Text name, TMP_Text level, TMP_Text score, GameObject serve) BuildPlate(Transform canvas, string name, Vector2 position, bool withLevel)
        {
            var plate = Rect(canvas, name, position, HudLayout.PlateSize);
            var fill = Picture(plate, "Fill", HudSprites.PlateFill, Vector2.zero, HudLayout.PlateSize);
            var border = Picture(plate, "Border", HudSprites.PlateOutline, Vector2.zero, HudLayout.PlateSize);

            var row = Rect(plate, "NameRow", new Vector2(-283f + 34f + 150f, 121f), new Vector2(300f, 50f));
            var layout = GetOrAdd<HorizontalLayoutGroup>(row.gameObject);
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.spacing = 11f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var title = Label(row, "Name", "PLAYER", 38f, false, Color.white, Vector2.zero, new Vector2(100f, 46f), TextAlignmentOptions.BottomLeft);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI level = null;
            if (withLevel)
            {
                level = Label(row, "Level", string.Empty, 22f, false, new Color(1f, 1f, 1f, 0.85f), Vector2.zero, new Vector2(100f, 30f), TextAlignmentOptions.BottomLeft);
                level.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var score = Label(plate, "Score", "0", 190f, false, Color.white, new Vector2(0f, -45f), new Vector2(500f, 230f));
            score.characterSpacing = -6f;
            score.textWrappingMode = TextWrappingModes.NoWrap;

            var serve = Picture(plate, "Serve", HudSprites.ServePill, new Vector2(283f - 34f - 85f, 121f), HudLayout.ServePillSize);
            Round(serve.transform, "Ball", new Vector2(-52f, 3f), 24f, Color.white);
            Label(serve.transform, "Label", "SERVE", 22f, false, Theme.Ink, new Vector2(14f, 3f), new Vector2(100f, 34f));
            return (fill, border, title, level, score, serve.gameObject);
        }

        internal readonly struct BannerFace
        {
            internal BannerFace(RectTransform visual, Image fill, Image border, Image icon, TextMeshProUGUI title, TextMeshProUGUI reason)
            {
                Visual = visual;
                Fill = fill;
                Border = border;
                Icon = icon;
                Title = title;
                Reason = reason;
            }

            internal RectTransform Visual { get; }
            internal Image Fill { get; }
            internal Image Border { get; }
            internal Image Icon { get; }
            internal TextMeshProUGUI Title { get; }
            internal TextMeshProUGUI Reason { get; }
        }

        internal static BannerFace BuildBannerFace(Transform parent, float widthMetres, float titleSize, float reasonSize, bool wrapTitle)
        {
            var canvas = WorldCanvas(parent, "Canvas", new Vector2(1600f, 300f), NetSignLayout.CanvasScale(widthMetres));
            var visual = Rect(canvas, "Visual", Vector2.zero, HudLayout.BannerSize);
            var fill = Picture(visual, "Fill", HudSprites.BannerFill, Vector2.zero, HudLayout.BannerSize);
            var border = Picture(visual, "Border", HudSprites.BannerOutline, Vector2.zero, HudLayout.BannerSize);

            var group = Rect(visual, "Group", Vector2.zero, HudLayout.BannerSize);
            var horizontal = GetOrAdd<HorizontalLayoutGroup>(group.gameObject);
            horizontal.childAlignment = TextAnchor.MiddleCenter;
            horizontal.spacing = 40f;
            horizontal.padding = new RectOffset(64, 64, 24, 24);
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = false;

            var icon = Picture(group, "Icon", null, Vector2.zero, new Vector2(HudLayout.IconSize, HudLayout.IconSize));
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            var iconSize = GetOrAdd<LayoutElement>(icon.gameObject);
            iconSize.preferredWidth = iconSize.preferredHeight = HudLayout.IconSize;

            var copy = Rect(group, "Copy", Vector2.zero, new Vector2(400f, 160f));
            var vertical = GetOrAdd<VerticalLayoutGroup>(copy.gameObject);
            vertical.childAlignment = TextAnchor.MiddleLeft;
            vertical.spacing = 6f;
            vertical.childControlWidth = vertical.childControlHeight = true;
            vertical.childForceExpandWidth = vertical.childForceExpandHeight = false;
            var title = Label(copy, "Title", "You score", titleSize, true, Theme.Ink, Vector2.zero, new Vector2(400f, 100f), TextAlignmentOptions.Left);
            title.textWrappingMode = wrapTitle ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            var reason = Label(copy, "Reason", "not returned", reasonSize, false, Theme.Ink, Vector2.zero, new Vector2(400f, 52f), TextAlignmentOptions.Left);
            reason.textWrappingMode = TextWrappingModes.NoWrap;
            if (wrapTitle)
            {
                var copySize = GetOrAdd<LayoutElement>(copy.gameObject);
                copySize.preferredWidth = BannerCopyWidth;
                copySize.minWidth = BannerCopyMinimumWidth;
                GetOrAdd<LayoutElement>(title.gameObject).preferredHeight = WrappedTitleHeight;
                title.enableAutoSizing = true;
                title.fontSizeMax = titleSize;
                title.fontSizeMin = titleSize * WrappedTitleMinimumShare;
            }

            return new BannerFace(visual, fill, border, icon, title, reason);
        }

        private static void BuildTutorialPrompt(TutorialPromptView prompt)
        {
            Clear(prompt.transform);
            var face = BuildBannerFace(prompt.transform, NetSignLayout.PromptWidthMetres, 52f, 40f, true);
            NetSignLayout.PlacePrompt(prompt.transform);
            face.Title.text = TutorialText.GrabPaddle;
            face.Reason.text = new StepPosition(1, 10).Label;
            face.Icon.sprite = MenuAssetsBuilder.SpriteAt(HudSprites.BallIcon);
            BannerLooks.Neutral(Theme).Apply(face.Fill, face.Border, face.Title, face.Reason);
            var group = face.Visual.Find("Group");
            var continueButton = FaceButton(group, "Continue", "Continue", ContinueSize);
            var backToMenuButton = FaceButton(group, "BackToMenu", "Back to menu", BackToMenuSize);
            var canvas = face.Visual.parent.GetComponent<Canvas>();
            GetOrAdd<GraphicRaycaster>(canvas.gameObject);
            ModeMenuBuilder.AddCanvasInteraction(canvas);
            SetArray(prompt, "_interactionSurfaces", new Object[]
            {
                canvas.transform.Find(ModeMenuBuilder.RayInteractionName).gameObject,
                canvas.transform.Find(ModeMenuBuilder.PokeInteractionName).gameObject,
            });
            foreach (var surface in new[] { ModeMenuBuilder.RayInteractionName, ModeMenuBuilder.PokeInteractionName })
            {
                canvas.transform.Find(surface).gameObject.SetActive(false);
            }
            Set(prompt, "_continueButton", continueButton);
            Set(prompt, "_backToMenuButton", backToMenuButton);
            Set(prompt, "_wrongZoneMaterial", WrongZoneMaterial());
            Set(prompt, "_visual", face.Visual);
            Set(prompt, "_text", face.Title);
            Set(prompt, "_stepLabel", face.Reason);
            face.Visual.gameObject.SetActive(false);
        }

        private static PopButton FaceButton(Transform group, string name, string label, Vector2 size)
        {
            var button = Button(group, name, label, "ui_button_primary", Vector2.zero, size, 44f, Color.white);
            FitOnOneLine(button.transform.Find("Label").GetComponent<TMP_Text>());
            var layout = GetOrAdd<LayoutElement>(button.gameObject);
            layout.minWidth = size.x;
            layout.preferredWidth = size.x;
            layout.preferredHeight = size.y;
            button.gameObject.SetActive(false);
            return button;
        }

        private static Material WrongZoneMaterial()
        {
            var wrong = AssetDatabase.LoadAssetAtPath<Material>(WrongZoneMaterialPath);
            var right = AssetDatabase.LoadAssetAtPath<Material>(RightZoneMaterialPath);
            if (wrong == null)
            {
                wrong = new Material(right);
                AssetDatabase.CreateAsset(wrong, WrongZoneMaterialPath);
            }

            wrong.CopyPropertiesFromMaterial(right);
            var red = new Color(Theme.Danger.r, Theme.Danger.g, Theme.Danger.b, WrongZoneAlpha);
            wrong.SetColor("_BaseColor", red);
            wrong.SetColor("_Color", red);
            EditorUtility.SetDirty(wrong);
            return wrong;
        }

        private static void BuildBanner(MatchBanner banner)
        {
            Clear(banner.transform);
            var face = BuildBannerFace(banner.transform, NetSignLayout.BannerWidthMetres, HudLayout.BannerTitlePixels, NetSignLayout.BannerReasonPixels, false);
            NetSignLayout.PlaceBanner(banner);
            var visual = face.Visual;
            var fill = face.Fill;
            var border = face.Border;
            var icon = face.Icon;
            var title = face.Title;
            var reason = face.Reason;

            var confetti = Rect(visual, "Confetti", Vector2.zero, HudLayout.BannerSize);
            Dot(confetti, "Dot1", new Vector2(-690f, 90f), 28f, Theme.Primary);
            Dot(confetti, "Dot2", new Vector2(-560f, -95f), 22f, Theme.Secondary);
            Dot(confetti, "Dot3", new Vector2(660f, 95f), 30f, new Color32(0xFF, 0x75, 0x3D, 0xFF));
            Dot(confetti, "Dot4", new Vector2(540f, -100f), 24f, Theme.Primary);
            Dot(confetti, "Dot5", new Vector2(-220f, 112f), 22f, new Color32(0x8F, 0x62, 0xD7, 0xFF));
            Dot(confetti, "Dot6", new Vector2(230f, -112f), 26f, Theme.SuccessDark);

            if (HudSprites.BannerIcons.Length != System.Enum.GetValues(typeof(PingPong.Core.BannerKind)).Length)
            {
                throw new System.InvalidOperationException("There must be one banner icon per banner kind, in the same order.");
            }

            var icons = new Sprite[HudSprites.BannerIcons.Length];
            for (var i = 0; i < icons.Length; i++)
            {
                icons[i] = MenuAssetsBuilder.SpriteAt(HudSprites.BannerIcons[i]);
            }

            Set(banner, "_theme", Theme);
            Set(banner, "_visual", visual);
            Set(banner, "_fill", fill);
            Set(banner, "_border", border);
            Set(banner, "_icon", icon);
            Set(banner, "_title", title);
            Set(banner, "_reason", reason);
            Set(banner, "_confetti", confetti.gameObject);
            SetArray(banner, "_icons", icons);
            visual.gameObject.SetActive(false);
        }

        private static void Dot(Transform parent, string name, Vector2 position, float size, Color colour) => Round(parent, name, position, size, colour);

        private static Image Round(Transform parent, string name, Vector2 position, float size, Color colour)
        {
            var image = Picture(parent, name, "ui_round", position, new Vector2(size, size), colour);
            image.type = Image.Type.Simple;
            return image;
        }

        private static RectTransform WorldCanvas(Transform parent, string name, Vector2 pixels, float metresPerPixel)
        {
            var go = GetOrCreate(name, parent);
            var canvas = GetOrAdd<Canvas>(go);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = HudLayout.DrawOverRoomGlassOrder;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var rect = (RectTransform)go.transform;
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.sizeDelta = pixels;
            rect.localScale = Vector3.one * metresPerPixel;
            return rect;
        }

        private static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}
