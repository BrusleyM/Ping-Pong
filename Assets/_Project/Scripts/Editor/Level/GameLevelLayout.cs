using static PingPong.EditorTools.LevelPart;

namespace PingPong.EditorTools
{
    public static class GameLevelLayout
    {
        public const string Folder = "Assets/_Project/Prefabs/Levels/Game";
        private const string Gameplay = Folder + "/Gameplay";
        private const string PlayerSpace = Folder + "/PlayerSpace";
        private const string Ui = Folder + "/UI";
        private const string Screens = Ui + "/Screens";
        private const string Systems = Folder + "/Systems";

        public static readonly LevelPart Level = Layer("GameLevel", Folder,
            Layer("Environment", Folder,
                ExistingPrefab("Stadium"),
                ExistingPrefab("Table_Tennis"),
                SharedPrefab("Directional Light")),
            Layer("Gameplay", Folder,
                ExistingPrefab("Match"),
                Layer("Opponent Body", Gameplay),
                Layer("GameStarter", Gameplay),
                Layer("Game Feel", Gameplay),
                Layer("TableAlignment", Gameplay),
                Layer("RemotePlayer", Gameplay)),
            Layer("PlayerSpace", Folder,
                Layer("Player", PlayerSpace,
                    SharedPrefab("[BuildingBlock] Camera Rig")),
                Layer("Platform", PlayerSpace),
                SharedPrefab("HeadTracking"),
                SharedPrefab("ViewHeight")),
            Layer("UI", Folder,
                Layer("PauseMenuCanvas", Ui,
                    Layer("Pause", Screens),
                    Layer("Settings", Screens),
                    Layer("GameOver", Screens),
                    Layer("Confirm", Screens)),
                Layer("PauseMenu", Ui),
                ExistingPrefab("ModeMenuMeta"),
                SharedPrefab("Pointable Canvas Module"),
                ExistingPrefab("Tutorial")),
            Layer("Systems", Folder,
                SharedPrefab("SettingsApplier"),
                SharedPrefab("SceneLoader"),
                Layer("TeamColouring", Systems)));
    }
}
