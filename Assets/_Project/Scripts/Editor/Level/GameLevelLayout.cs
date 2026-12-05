using static PingPong.EditorTools.LevelPart;

namespace PingPong.EditorTools
{
    public static class GameLevelLayout
    {
        public const string Folder = "Assets/_Project/Prefabs/Levels/Game";
        private const string Environment = Folder + "/Environment";
        private const string Gameplay = Folder + "/Gameplay";
        private const string PlayerSpace = Folder + "/PlayerSpace";
        private const string Ui = Folder + "/UI";
        private const string Screens = Ui + "/Screens";
        private const string Systems = Folder + "/Systems";

        public static readonly LevelPart Level = Layer("GameLevel", Folder,
            Layer("Environment", Folder,
                ExistingPrefab("Stadium"),
                ExistingPrefab("Table_Tennis"),
                Layer("Directional Light", Environment)),
            Layer("Gameplay", Folder,
                ExistingPrefab("Match"),
                Layer("Opponent Body", Gameplay),
                Layer("GameStarter", Gameplay),
                Layer("Game Feel", Gameplay),
                Layer("TableAlignment", Gameplay),
                Layer("RemotePlayer", Gameplay)),
            Layer("PlayerSpace", Folder,
                Layer("Player", PlayerSpace,
                    ExistingPrefab("[BuildingBlock] Camera Rig")),
                Layer("Platform", PlayerSpace),
                ExistingPrefab("HeadTracking"),
                ExistingPrefab("ViewHeight")),
            Layer("UI", Folder,
                Layer("PauseMenuCanvas", Ui,
                    Layer("Pause", Screens),
                    Layer("Settings", Screens),
                    Layer("GameOver", Screens),
                    Layer("Confirm", Screens)),
                Layer("PauseMenu", Ui),
                ExistingPrefab("ModeMenuMeta"),
                ExistingPrefab("Pointable Canvas Module"),
                ExistingPrefab("Tutorial")),
            Layer("Systems", Folder,
                ExistingPrefab("SettingsApplier"),
                ExistingPrefab("SceneLoader"),
                Layer("TeamColouring", Systems)));
    }
}
