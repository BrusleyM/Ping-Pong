using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    public static class LevelPrefabs
    {
        public static void Edit(Scene scene, LevelPart level, Action<Scene> edit, params string[] editedParts)
        {
            var unknown = editedParts.Where(name => name != level.Name && !level.ContainsAny(new[] { name })).ToArray();
            if (unknown.Length > 0)
            {
                throw new ArgumentException($"{level.Name} has no part named {string.Join(", ", unknown)}", nameof(editedParts));
            }

            if (SceneObjects.Find(scene, level.Name) == null)
            {
                throw new ArgumentException($"{scene.name} has no {level.Name} to edit", nameof(scene));
            }

            var path = scene.path;
            try
            {
                Unpack(scene, level, editedParts);
                edit(scene);
                Layer(scene, level);
            }
            catch
            {
                Debug.LogError($"Editing {level.Name} failed and the scene was reloaded. Check git for partly written prefabs under {level.Folder}.");
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                throw;
            }
        }

        public static void Layer(Scene scene, LevelPart level)
        {
            Arrange(scene, level, null);
            var references = SceneReference.AllIn(scene);
            Save(scene, level, null, references);
            AssetDatabase.SaveAssets();
        }

        private static void Unpack(Scene scene, LevelPart part, string[] editedParts, bool isInsideEditedPart = false)
        {
            var isEdited = isInsideEditedPart || editedParts.Contains(part.Name);
            var found = SceneObjects.Find(scene, part.Name);
            if ((isEdited || part.ContainsAny(editedParts)) && found != null && !part.HasItsOwnPrefabAlready && IsInstanceOf(found.gameObject, part.PrefabPath))
            {
                PrefabUtility.UnpackPrefabInstance(found.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            }

            foreach (var child in part.Parts)
            {
                Unpack(scene, child, editedParts, isEdited);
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
            if (target == null || (!part.HasItsOwnPrefabAlready && IsInstanceOf(target.gameObject, part.PrefabPath)))
            {
                return;
            }

            foreach (var child in part.Parts)
            {
                Save(scene, child, target, references);
            }

            if (part.HasItsOwnPrefabAlready)
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(target.gameObject))
                {
                    throw new InvalidOperationException($"{part.Name} must be placed from its existing prefab");
                }

                return;
            }

            SetupHelpers.EnsureFolder(part.Folder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(target.gameObject, part.PrefabPath, InteractionMode.AutomatedAction);
            foreach (var reference in references)
            {
                reference.Restore(scene);
            }
        }

        private static Transform Locate(Scene scene, LevelPart part, Transform parent)
        {
            var direct = parent != null ? parent.Find(part.Name) : null;
            return direct != null ? direct : SceneObjects.Find(scene, part.Name, CanBeMoved);
        }

        private static bool CanBeMoved(Transform candidate) =>
            !PrefabUtility.IsPartOfPrefabInstance(candidate) || PrefabUtility.IsOutermostPrefabInstanceRoot(candidate.gameObject);

        private static bool IsInstanceOf(GameObject target, string prefabPath) =>
            PrefabUtility.IsAnyPrefabInstanceRoot(target) && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target) == prefabPath;

        private sealed class SceneReference
        {
            private Component _owner;
            private string _property;
            private UnityEngine.Object _target;
            private SceneAddress _ownerAddress;
            private SceneAddress _targetAddress;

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
                            references.Add(new SceneReference { _owner = owner, _property = property.propertyPath, _target = target, _ownerAddress = SceneAddress.Of(owner), _targetAddress = SceneAddress.Of(target) });
                        }
                    }
                }

                return references;
            }

            public void Restore(Scene scene)
            {
                if (_targetAddress == null && _target == null)
                {
                    return;
                }

                _owner = _owner != null ? _owner : _ownerAddress.FindIn(scene) as Component;
                _target = _target != null ? _target : _targetAddress?.FindIn(scene);
                if (_owner == null || _target == null)
                {
                    throw new InvalidOperationException($"Saving the level lost {_ownerAddress}.{_property}, which pointed at {_targetAddress}");
                }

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
