using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// DeathLink: when the player is eliminated, tell everyone else; when someone else's DeathLink arrives, send the
    /// player back to the start of the hole. All of this only happens if the seed has DeathLink on.
    /// </summary>
    internal static class DeathLinkHandler
    {
        private const float COOLDOWN_SECONDS = 5f;
        private const float SUPPRESS_SEND_AFTER_RECEIVE_SECONDS = 8f;
        // The respawn target for a received DeathLink: the tee (or the last checkpoint), the closest thing to dying.
        private const RespawnTarget RESPAWN_TARGET = RespawnTarget.TeeOrCheckpoint;

        private static readonly DeathLinkPolicy Policy = new DeathLinkPolicy(COOLDOWN_SECONDS, SUPPRESS_SEND_AFTER_RECEIVE_SECONDS);

        /// <summary>
        /// Called when the local player has been eliminated from a hole. Main thread only.
        /// </summary>
        /// <param name="reasonText">A short description, such as "fell into the water".</param>
        internal static void OnLocalPlayerEliminated(string reasonText)
        {
            SlotSettings settings = Plugin.Client.Settings;
            if (settings == null || !settings.DeathLink || !Policy.TryAcceptSend(Time.unscaledTime))
            {
                return;
            }

            Plugin.Client.SendDeathLink($"{Plugin.Client.OwnSlotName} {reasonText}");
        }

        /// <summary>
        /// Called for a DeathLink from another player. Main thread only.
        /// </summary>
        internal static void OnReceived(string source, string cause)
        {
            // A death does nothing in the menu or the driving range; it is dropped rather than saved up, so it
            // cannot ambush the player at the start of their next hole.
            PlayerGolfer golfer = PlayState.GetLocalGolferInPlay();
            if (golfer == null)
            {
                Plugin.Log.LogInfo($"[SBG-AP] DeathLink from {source} ignored: you are not in the middle of a hole.");
                return;
            }

            if (!Policy.TryAcceptReceived(Time.unscaledTime, source, Plugin.Client.OwnSlotName))
            {
                return;
            }

            bool started = golfer.PlayerInfo.Movement.TryBeginRespawn(isRestart: false, RESPAWN_TARGET, immediate: true);
            string description = string.IsNullOrEmpty(cause) ? $"{source} died" : cause;
            Plugin.Log.LogInfo($"[SBG-AP] DeathLink from {source}: {description} (respawn started: {started}).");
            ApOverlay.Show($"DeathLink! {description}", FeedTone.Trap);
        }
    }
}
