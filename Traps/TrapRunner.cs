using SbgArchipelago.Ap;
using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Traps
{
    /// <summary>
    /// Fires received traps one at a time, only while the local player is actually playing a hole. A trap that
    /// arrives at any other time (in the menu, on the driving range, after finishing a hole) waits for the next hole.
    /// Waiting traps are not kept if the game closes; a trap is only a nuisance, not progress.
    /// </summary>
    internal static class TrapRunner
    {
        private const float SECONDS_BETWEEN_TRAPS = 4f;
        private const int MAX_ATTEMPTS = 3;

        private static readonly TrapQueue Queue = new TrapQueue(SECONDS_BETWEEN_TRAPS, MAX_ATTEMPTS);

        /// <summary>
        /// Adds a trap to the queue. Main thread only.
        /// </summary>
        internal static void Enqueue(TrapKind kind, string sender)
        {
            Queue.Enqueue(kind, sender);
            Plugin.Log.LogInfo($"[SBG-AP] Trap queued: {TrapKinds.DisplayName(kind)} from {sender}. {Queue.Count} waiting.");
        }

        /// <summary>
        /// Fires the next trap if it is time. Call every frame from the main thread.
        /// </summary>
        internal static void Tick()
        {
            TrapState.Tick();
            if (Queue.Count == 0)
            {
                return;
            }

            PlayerGolfer golfer = PlayState.GetLocalGolferInPlay();
            if (!Queue.TryTakeNext(Time.unscaledTime, golfer != null, out PendingTrap trap))
            {
                return;
            }

            bool applied = TrapEffects.Apply(trap.Kind, golfer);
            if (applied)
            {
                bool isBuff = TrapKinds.IsBuff(trap.Kind);
                ApOverlay.Show(
                    $"{TrapKinds.DisplayName(trap.Kind)}{(isBuff ? " buff" : " trap")}! Sent by {trap.Sender}.",
                    isBuff ? FeedTone.Buff : FeedTone.Trap);
                Plugin.Log.LogInfo($"[SBG-AP] Trap fired: {TrapKinds.DisplayName(trap.Kind)} from {trap.Sender}.");
                return;
            }

            bool kept = Queue.Requeue(trap);
            Plugin.Log.LogWarning($"[SBG-AP] The {TrapKinds.DisplayName(trap.Kind)} trap could not be applied"
                + (kept ? "; trying again." : " after several tries, so it was dropped."));
        }
    }
}
