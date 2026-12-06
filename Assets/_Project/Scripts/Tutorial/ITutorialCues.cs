namespace PingPong.Tutorial
{
    public interface ITutorialCues
    {
        void ShowPrompt(string text, StepPosition position);
        void ShowContinue();
        void HidePrompt();
        void ShowZones(TableZones zones);
        void HideZones();
        void FlagWrong(TableHalf half);
    }
}
