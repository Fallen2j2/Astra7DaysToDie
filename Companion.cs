using Astra.Sdk;
using UnityEngine;

namespace Astra7DaysToDie
{
    /// <summary>
    /// Where she stands: the foundation's own follower, except while the player asked her to WAIT
    /// (<see cref="FrameContext.Hold"/>: she keeps her place, obeys gravity, and turns toward them) —
    /// and the way back to following when they ask her to come.
    /// <para>Nothing here touches the game's world: she still walks on the game's colliders, which the
    /// foundation reads, and no zombie can see or reach her.</para>
    /// </summary>
    sealed class Companion : IBrain
    {
        /// <summary>What the player last asked of her: <c>"follow"</c> or <c>"stay"</c>.</summary>
        public string Mode { get; private set; } = "follow";

        /// <summary>Take the request (<c>follow</c>, <c>stay</c>, <c>come</c>): come is a follow now.</summary>
        public void Tell(string to) => Mode = to == "stay" ? "stay" : "follow";

        /// <summary>What she is doing, for the Link context.</summary>
        public string Doing(float distanceFromPlayer)
        {
            if (Mode == "stay") return "staying";
            return distanceFromPlayer > 3.5f ? "walking_to_you" : "idle";
        }

        public void Step(FrameContext f)
        {
            if (Mode != "stay" || f.Player == null)
            {
                f.Default.Step(f);
                return;
            }
            f.Hold(f.Player.Value.Feet);
        }
    }
}
