using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class TeamColouring : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private UiTheme _theme;
        [SerializeField] private Renderer _playerHandle;
        [SerializeField] private Renderer _opponentHandle;
        [SerializeField] private Renderer[] _remotePlayerParts = new Renderer[0];

        private void Start()
        {
            var team = AppServices.LocalTeam;
            Tint(_playerHandle, _theme.ColourOf(team));
            var opponentColour = _theme.ColourOf(TeamColours.Opposite(team));
            Tint(_opponentHandle, opponentColour);
            foreach (var part in _remotePlayerParts)
            {
                Tint(part, opponentColour);
            }
        }

        private static void Tint(Renderer renderer, Color colour)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColor, colour);
            renderer.SetPropertyBlock(block);
        }
    }
}
