using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PingPong.GameFeel.EditorTools
{
    public static class StadiumPrefabs
    {
        public const string Folder = "Assets/_Project/Prefabs/Environment/Stadium";
        public const string StadiumPath = Folder + "/Stadium.prefab";
        public const string SectionFolder = Folder + "/Sections";
        public const string ItemFolder = Folder + "/Items";
        public const string GeneratedName = "Generated";
        public const string LightTowersName = "Light Towers";
        public const string LightTowerName = "Light Tower";
        public const string FanName = "Fan";
        public const string SeatName = "Seat";
        public const string SeatBackName = "Seat Back";
        public const string AdBoardName = "Ad Board";
        public const string PixelName = "Px";

        public static readonly string[] RepeatedItemNames = { FanName, SeatName, SeatBackName, AdBoardName, LightTowerName, PixelName };

        public static bool IsSharedStadium(GameObject stadium) =>
            PrefabUtility.IsPartOfPrefabInstance(stadium)
            && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(stadium) == StadiumPath;

        public static bool IsEditingSharedStadiumAsset(GameObject stadium) =>
            AssetDatabase.GetAssetPath(stadium) == StadiumPath
            || PrefabStageUtility.GetPrefabStage(stadium)?.assetPath == StadiumPath;

        public static GameObject Instantiate(UnityEngine.SceneManagement.Scene scene)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(StadiumPath);
            if (asset == null) throw new System.IO.FileNotFoundException("The shared stadium prefab is missing.", StadiumPath);
            return (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
        }

        public static void SaveAsLayeredPrefabs(GameObject stadium)
        {
            EnsureFolder(SectionFolder);
            EnsureFolder(ItemFolder);
            var sections = Children(stadium.transform.Find(GeneratedName));
            foreach (var section in sections)
            {
                foreach (var itemName in RepeatedItemNames) ShareOnePrefab(section, itemName);
                PrefabUtility.SaveAsPrefabAssetAndConnect(section.gameObject, $"{SectionFolder}/{section.name}.prefab", InteractionMode.AutomatedAction);
            }

            PrefabUtility.SaveAsPrefabAssetAndConnect(stadium, StadiumPath, InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();
        }

        static void ShareOnePrefab(Transform section, string itemName)
        {
            var items = section.GetComponentsInChildren<Transform>(true)
                .Where(t => t != section && t.name == itemName)
                .Select(t => t.gameObject)
                .ToList();
            if (items.Count == 0) return;

            var asset = PrefabUtility.SaveAsPrefabAsset(items[0], $"{ItemFolder}/{itemName}.prefab");
            var keepEachItemsOwnValues = new ConvertToPrefabInstanceSettings
            {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                recordPropertyOverridesOfMatches = true,
                componentsNotMatchedBecomesOverride = true,
                gameObjectsNotMatchedBecomesOverride = true,
                changeRootNameToAssetName = false,
                logInfo = false,
            };
            foreach (var item in items)
                PrefabUtility.ConvertToPrefabInstance(item, asset, keepEachItemsOwnValues, InteractionMode.AutomatedAction);
        }

        static List<Transform> Children(Transform parent) => parent.Cast<Transform>().ToList();

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
