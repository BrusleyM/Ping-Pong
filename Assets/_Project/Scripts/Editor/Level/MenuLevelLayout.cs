using static PingPong.EditorTools.LevelPart;

namespace PingPong.EditorTools
{
    public static class MenuLevelLayout
    {
        public const string Folder = "Assets/_Project/Prefabs/Levels/Menu";
        private const string Environment = Folder + "/Environment";
        private const string PlayerSpace = Folder + "/PlayerSpace";
        private const string Ui = Folder + "/UI";
        private const string Screens = Ui + "/Screens";
        private const string Systems = Folder + "/Systems";

        public static readonly LevelPart Level = Layer("MenuLevel", Folder,
            Layer("Environment", Folder,
                Layer("Directional Light", Environment),
                ExistingPrefab("MenuRoom")),
            Layer("PlayerSpace", Folder,
                Layer("Player", PlayerSpace,
                    ExistingPrefab("[BuildingBlock] Camera Rig"),
                    Layer("[BuildingBlock] Passthrough", PlayerSpace)),
                ExistingPrefab("HeadTracking"),
                ExistingPrefab("ViewHeight")),
            Layer("UI", Folder,
                Layer("MenuCanvas", Ui,
                    Layer("MainMenu", Screens),
                    Layer("ChooseWhere", Screens),
                    Layer("ChooseWho", Screens),
                    Layer("ChooseDifficulty", Screens),
                    Layer("Settings", Screens),
                    Layer("Profile", Screens),
                    Layer("Lobby", Screens),
                    Layer("LobbyHosting", Screens),
                    Layer("LobbyStatus", Screens),
                    Layer("LobbyVisibility", Screens),
                    Layer("LobbyCode", Screens),
                    Layer("Confirm", Screens),
                    Layer("Toast", Screens)),
                Layer("PreviewStage", Ui,
                    ExistingPrefab("Character")),
                ExistingPrefab("Pointable Canvas Module")),
            Layer("Systems", Folder,
                ExistingPrefab("SettingsApplier"),
                ExistingPrefab("SceneLoader")));

        public static readonly LevelPart Network = Layer("Network", Systems);
    }
}
