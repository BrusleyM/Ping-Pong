using NUnit.Framework;
using PingPong.Tutorial;
using TMPro;
using UnityEditor;
using UnityEngine;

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

        private TMP_Text ContinueLabel()
        {
            var view = _prompt.GetComponentInChildren<TutorialPromptView>(true);
            var button = new SerializedObject(view).FindProperty("_continueButton").objectReferenceValue as Component;
            return button.transform.Find("Label").GetComponent<TMP_Text>();
        }

        [Test]
        public void The_continue_label_stays_on_one_line()
        {
            Assert.AreEqual(TextWrappingModes.NoWrap, ContinueLabel().textWrappingMode);
        }

        [Test]
        public void The_continue_label_text_is_narrower_than_its_button()
        {
            var label = ContinueLabel();

            Assert.LessOrEqual(label.GetPreferredValues(label.text).x, label.rectTransform.rect.width + 0.5f);
        }
    }
}
