using System.Linq;

namespace PingPong.EditorTools
{
    public sealed class LevelPart
    {
        public const string SharedFolder = "Assets/_Project/Prefabs/Shared";

        private LevelPart(string name, string folder, LevelPart[] parts, string sharedPath = null)
        {
            SharedPath = sharedPath;
            Name = name;
            Folder = folder;
            Parts = parts;
        }

        public string Name { get; }

        public string Folder { get; }

        public LevelPart[] Parts { get; }

        public bool HasItsOwnPrefabAlready => Folder == null;

        public string SharedPath { get; }

        public string PrefabPath => $"{Folder}/{Name}.prefab";

        public bool ContainsAny(string[] names) => Parts.Any(part => names.Contains(part.Name) || part.ContainsAny(names));

        public static LevelPart Layer(string name, string folder, params LevelPart[] parts) => new LevelPart(name, folder, parts);

        public static LevelPart SharedPrefab(string name) => new LevelPart(name, null, new LevelPart[0], $"{SharedFolder}/{name}.prefab");

        public static LevelPart ExistingPrefab(string name) => new LevelPart(name, null, new LevelPart[0]);
    }
}
