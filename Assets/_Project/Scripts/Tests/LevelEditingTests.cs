using NUnit.Framework;
using PingPong.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PingPong.Tests
{
    public sealed class LevelEditingTests
    {
        const string Folder = "Assets/LevelEditingTestArea";

        static readonly LevelPart Level = LevelPart.Layer("TempLevel", Folder,
            LevelPart.Layer("TempUi", Folder,
                LevelPart.Layer("TempCanvas", Folder,
                    LevelPart.Layer("TempScreen", Folder)),
                LevelPart.Layer("TempMenu", Folder)),
            LevelPart.Layer("TempOutside", Folder));

        Scene _scene;

        [SetUp]
        public void SaveALayeredScene()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder("Assets", "LevelEditingTestArea");
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform level = Make("TempLevel", null);
            Transform ui = Make("TempUi", level);
            Transform canvas = Make("TempCanvas", ui);
            Transform screen = Make("TempScreen", canvas);
            Transform menu = Make("TempMenu", ui);
            Transform outside = Make("TempOutside", level);
            Button inside = MakeButton("Inside", screen);
            inside.targetGraphic = inside.GetComponent<Image>();
            MakeButton("FromOutside", outside).targetGraphic = inside.targetGraphic;
            MakeButton("FromSibling", menu).targetGraphic = inside.targetGraphic;
            MakeButton("ToOutside", canvas).targetGraphic = outside.GetComponentInChildren<Image>();
            EditorSceneManager.SaveScene(_scene, Folder + "/Temp.unity");
            LevelPrefabs.Layer(_scene, Level);
            EditorSceneManager.SaveScene(_scene);
        }

        [TearDown]
        public void RemoveTheTestArea()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void An_address_finds_the_replacement_of_a_destroyed_component()
        {
            Image original = Find("Inside").GetComponent<Image>();
            SceneAddress address = SceneAddress.Of(original);
            PrefabUtility.UnpackPrefabInstance(SceneObjects.Find(_scene, "TempLevel").gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(SceneObjects.Find(_scene, "Inside").gameObject);
            Image replacement = MakeButton("Inside", SceneObjects.Find(_scene, "TempScreen")).GetComponent<Image>();

            Assert.That(address.FindIn(_scene), Is.SameAs(replacement));
        }

        [Test]
        public void An_address_with_nothing_there_any_more_finds_nothing()
        {
            SceneAddress address = SceneAddress.Of(Find("Inside"));
            PrefabUtility.UnpackPrefabInstance(SceneObjects.Find(_scene, "TempLevel").gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            Object.DestroyImmediate(SceneObjects.Find(_scene, "Inside").gameObject);

            Assert.That(address.FindIn(_scene), Is.Null);
        }

        [TestCase("Inside")]
        [TestCase("FromOutside")]
        [TestCase("FromSibling")]
        public void Editing_a_layer_again_keeps_every_reference_into_it(string button)
        {
            LevelPrefabs.Edit(_scene, Level, _ => { }, "TempUi");

            Assert.That(Find(button).targetGraphic, Is.SameAs(Find("Inside").GetComponent<Image>()));
        }

        [Test]
        public void Editing_a_layer_again_keeps_references_leaving_it()
        {
            LevelPrefabs.Edit(_scene, Level, _ => { }, "TempUi");

            Assert.That(Find("ToOutside").targetGraphic, Is.SameAs(SceneObjects.Find(_scene, "TempOutside").GetComponentInChildren<Image>()));
        }

        Button Find(string name) => SceneObjects.Find(_scene, name).GetComponent<Button>();

        static Transform Make(string name, Transform parent)
        {
            var made = new GameObject(name, typeof(RectTransform));
            made.transform.SetParent(parent, false);
            return made.transform;
        }

        static Button MakeButton(string name, Transform parent)
        {
            Transform made = Make(name, parent);
            made.gameObject.AddComponent<Image>();
            return made.gameObject.AddComponent<Button>();
        }
    }
}
