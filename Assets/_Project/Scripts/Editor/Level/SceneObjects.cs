using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.EditorTools
{
    public static class SceneObjects
    {
        public static Transform Find(Scene scene, string name, Func<Transform, bool> accepts = null)
        {
            var pending = new Queue<Transform>(scene.GetRootGameObjects().Select(root => root.transform));
            while (pending.Count > 0)
            {
                var candidate = pending.Dequeue();
                if (candidate.name == name && (accepts == null || accepts(candidate)))
                {
                    return candidate;
                }

                foreach (Transform child in candidate)
                {
                    pending.Enqueue(child);
                }
            }

            return null;
        }
    }
}
