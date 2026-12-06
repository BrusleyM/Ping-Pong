using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    public sealed class SceneAddress
    {
        private readonly (string name, int amongNamesakes)[] _path;
        private readonly Type _componentType;
        private readonly int _amongSameType;

        private SceneAddress((string, int)[] path, Type componentType, int amongSameType)
        {
            _path = path;
            _componentType = componentType;
            _amongSameType = amongSameType;
        }

        public static SceneAddress Of(UnityEngine.Object target)
        {
            if (target is GameObject made)
            {
                return new SceneAddress(PathTo(made.transform), null, 0);
            }

            if (!(target is Component component))
            {
                return null;
            }

            var type = component.GetType();
            var sameType = component.gameObject.GetComponents(type).Where(other => other.GetType() == type).ToList();
            return new SceneAddress(PathTo(component.transform), type, sameType.IndexOf(component));
        }

        public UnityEngine.Object FindIn(Scene scene)
        {
            Transform found = null;
            foreach (var (name, amongNamesakes) in _path)
            {
                found = ChildrenOf(found, scene).Where(candidate => candidate.name == name).ElementAtOrDefault(amongNamesakes);
                if (found == null)
                {
                    return null;
                }
            }

            if (_componentType == null)
            {
                return found.gameObject;
            }

            return found.GetComponents(_componentType).Where(other => other.GetType() == _componentType).ElementAtOrDefault(_amongSameType);
        }

        public override string ToString() => string.Join("/", _path.Select(step => step.name)) + (_componentType == null ? string.Empty : " (" + _componentType.Name + ")");

        private static (string, int)[] PathTo(Transform target)
        {
            var path = new Stack<(string, int)>();
            for (var current = target; current != null; current = current.parent)
            {
                var siblings = ChildrenOf(current.parent, current.gameObject.scene);
                path.Push((current.name, siblings.Where(sibling => sibling.name == current.name).ToList().IndexOf(current)));
            }

            return path.ToArray();
        }

        private static IEnumerable<Transform> ChildrenOf(Transform parentOrNull, Scene scene)
        {
            return parentOrNull != null
                ? parentOrNull.Cast<Transform>()
                : scene.GetRootGameObjects().Select(root => root.transform);
        }
    }
}
