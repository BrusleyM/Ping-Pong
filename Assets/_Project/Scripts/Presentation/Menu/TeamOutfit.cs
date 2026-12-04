using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    public static class TeamOutfit
    {
        public static void Wear(Renderer[] renderers, TeamColour team, Material red, Material blue)
        {
            var material = team == TeamColour.Red ? red : blue;
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
