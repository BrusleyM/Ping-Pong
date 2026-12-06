namespace PingPong.Tutorial
{
    public interface ITutorialCues
    {
        void ShowPrompt(string text, StepPosition position);
        void HidePrompt();
        void ShowZones(TableZones zones);
        void HideZones();
    }
}
