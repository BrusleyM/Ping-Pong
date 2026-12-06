using NUnit.Framework;
using PingPong.Tutorial;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PingPong.Tests
{
    public class TutorialPromptLayoutTests
    {
        private const string TutorialPrefabPath = "Assets/_Project/Prefabs/Tutorial/Tutorial.prefab";

        private const float AuthoredContinueWidth = 280f;

        private GameObject _prompt;

        [SetUp]
        public void SetUp()
        {
            _prompt = PrefabUtility.LoadPrefabContents(TutorialPrefabPath);
        }

        [TearDown]
        public void TearDown()
        {
            PrefabUtility.UnloadPrefabContents(_prompt);
        }

        private Component ContinueButton()
        {
            var view = _prompt.GetComponentInChildren<TutorialPromptView>(true);
            return new SerializedObject(view).FindProperty("_continueButton").objectReferenceValue as Component;
        }

        private TMP_Text LaidOutContinueLabel()
        {
            var button = ContinueButton();
            for (var node = button.transform; node != null; node = node.parent)
            {
                node.gameObject.SetActive(true);
            }

            var group = button.transform.parent.GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(group);
            return button.transform.Find("Label").GetComponent<TMP_Text>();
        }

        [Test]
        public void The_continue_label_stays_on_one_line()
        {
            Assert.AreEqual(TextWrappingModes.NoWrap, LaidOutContinueLabel().textWrappingMode);
        }

        [Test]
        public void The_banner_layout_does_not_squeeze_the_continue_button_below_its_authored_width()
        {
            var button = ContinueButton();
            LaidOutContinueLabel();

            Assert.GreaterOrEqual(((RectTransform)button.transform).rect.width, AuthoredContinueWidth);
        }

        [Test]
        public void The_continue_label_text_fits_inside_its_button_once_laid_out()
        {
            var label = LaidOutContinueLabel();

            Assert.LessOrEqual(label.GetPreferredValues(label.text).x, label.rectTransform.rect.width);
        }
    }
}
