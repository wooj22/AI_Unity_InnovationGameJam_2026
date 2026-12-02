using UnityEngine;

namespace NightmareTeddy.Effects
{
    internal static class ActorDepth
    {
        // Use a shared band on the Actors layer, below foreground wall overlays.
        private const int GroundOrder = -4096;
        private const int StepsPerUnit = 64;

        public static int OrderAt(float footY) =>
            Mathf.Clamp(GroundOrder - Mathf.RoundToInt(footY * StepsPerUnit), short.MinValue + 1, -1);
    }
}
