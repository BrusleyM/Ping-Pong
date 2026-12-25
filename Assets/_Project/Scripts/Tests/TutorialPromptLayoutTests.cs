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

        private Component ButtonOf(string field)
        {
            var view = _prompt.GetComponentInChildren<TutorialPromptView>(true);
            return new SerializedObject(view).FindProperty(field).objectReferenceValue as Component;
        }

        private TMP_Text LaidOutLabel(Component button)
        {
            for (var node = button.transform; node != null; node = node.parent)
            {
                node.gameObject.SetActive(true);
            }

            var group = button.transform.parent.GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(group);
            return button.transform.Find("Label").GetComponent<TMP_Text>();
        }

        [TestCase("_continueButton", 280f)]
        [TestCase("_backToMenuButton", 440f)]
        public void A_prompt_button_keeps_its_authored_width_and_its_label_stays_on_one_line_inside_it(string field, float authoredWidth)
        {
            var button = ButtonOf(field);
            var label = LaidOutLabel(button);

            Assert.GreaterOrEqual(((RectTransform)button.transform).rect.width, authoredWidth);
            Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode);
            Assert.LessOrEqual(label.GetPreferredValues(label.text).x, label.rectTransform.rect.width);
        }
    }
}
