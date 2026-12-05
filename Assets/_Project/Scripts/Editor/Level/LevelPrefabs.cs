using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    public static class LevelPrefabs
    {
        public static void Edit(Scene scene, LevelPart level, Action<Scene> edit)
        {
            Unpack(scene, level);
            edit(scene);
            Layer(scene, level);
        }

        public static void Layer(Scene scene, LevelPart level)
        {
            var references = SceneReference.AllIn(scene);
            Arrange(scene, level, null);
            Save(scene, level, null, references);
            AssetDatabase.SaveAssets();
        }

        private static void Unpack(Scene scene, LevelPart part)
        {
            var found = SceneObjects.Find(scene, part.Name);
            if (found != null && !part.HasItsOwnPrefabAlready && IsInstanceOf(found.gameObject, part.PrefabPath))
            {
                PrefabUtility.UnpackPrefabInstance(found.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            }

            foreach (var child in part.Parts)
            {
                Unpack(scene, child);
            }
        }

        private static void Arrange(Scene scene, LevelPart part, Transform parent)
        {
            var target = Locate(scene, part, parent);
            if (target == null)
            {
                if (part.Parts.Length == 0)
                {
                    return;
                }

                target = new GameObject(part.Name).transform;
                SceneManager.MoveGameObjectToScene(target.gameObject, scene);
            }

            if (parent != null && target.parent != parent)
            {
                target.SetParent(parent, true);
            }

            foreach (var child in part.Parts)
            {
                Arrange(scene, child, target);
            }
        }

        private static void Save(Scene scene, LevelPart part, Transform parent, List<SceneReference> references)
        {
            var target = Locate(scene, part, parent);
            if (target == null)
            {
                return;
            }

            foreach (var child in part.Parts)
            {
                Save(scene, child, target, references);
            }

            if (part.HasItsOwnPrefabAlready)
            {
                return;
            }

            EnsureFolder(part.Folder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(target.gameObject, part.PrefabPath, InteractionMode.AutomatedAction);
            foreach (var reference in references)
            {
                reference.Restore();
            }
        }

        private static Transform Locate(Scene scene, LevelPart part, Transform parent)
        {
            var direct = parent != null ? parent.Find(part.Name) : null;
            return direct != null ? direct : SceneObjects.Find(scene, part.Name);
        }

        private static bool IsInstanceOf(GameObject target, string prefabPath) =>
            PrefabUtility.IsAnyPrefabInstanceRoot(target) && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target) == prefabPath;

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private sealed class SceneReference
        {
            private Component _owner;
            private string _property;
            private UnityEngine.Object _target;

            public static List<SceneReference> AllIn(Scene scene)
            {
                var references = new List<SceneReference>();
                foreach (var owner in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Component>(true)))
                {
                    if (owner == null || owner is Transform)
                    {
                        continue;
                    }

                    var property = new SerializedObject(owner).GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference
                            || property.propertyPath.StartsWith("m_GameObject")
                            || property.propertyPath.StartsWith("m_Prefab")
                            || property.propertyPath.StartsWith("m_Corresponding"))
                        {
                            continue;
                        }

                        var target = property.objectReferenceValue;
                        if (target != null && !EditorUtility.IsPersistent(target))
                        {
                            references.Add(new SceneReference { _owner = owner, _property = property.propertyPath, _target = target });
                        }
                    }
                }

                return references;
            }

            public void Restore()
            {
                var serialized = new SerializedObject(_owner);
                var property = serialized.FindProperty(_property);
                if (property.objectReferenceValue == _target)
                {
                    return;
                }

                property.objectReferenceValue = _target;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
