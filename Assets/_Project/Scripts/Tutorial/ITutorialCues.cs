namespace PingPong.Tutorial
{
    public interface ITutorialCues
    {
        void ShowPrompt(string text);
        void HidePrompt();
        void ShowZones(TableZones zones);
        void HideZones();
    }
}
