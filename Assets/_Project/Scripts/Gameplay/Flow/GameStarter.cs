using UnityEngine;

namespace PingPong.Gameplay
{
    public sealed class GameStarter : MonoBehaviour
    {
        [SerializeField] private GameModeController _modes;

        private void Start()
        {
            if (AppServices.PendingOnline.HasValue)
            {
                var role = AppServices.PendingOnline.Value;
                AppServices.PendingOnline = null;
                if (_modes.ContinueOnline(role)) return;
            }

            if (AppServices.PendingTutorial)
            {
                _modes.StartSolo(MatchRequests.TutorialAiLevel, new[] { _modes.LocalPlayer }, steadyAi: true);
                return;
            }

            var defaultLevel = _modes.AI != null ? _modes.AI.Level : 0;
            var request = MatchRequests.Resolve(AppServices.PendingMatch, defaultLevel, AppServices.Profile.Current);
            AppServices.PendingMatch = null;
            _modes.StartSolo(request.AiLevel);
        }
    }
}
