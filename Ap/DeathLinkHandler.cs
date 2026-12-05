using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// DeathLink: when a player in the host's lobby is eliminated, tell everyone else; when a DeathLink arrives, end the
    /// match for the lobby, as if the host had pressed Cancel Match. Players on the same slot, in this lobby or in another
    /// one, are all reached this way. Only the host acts. All of this only happens if the seed has DeathLink on.
    /// </summary>
    internal static class DeathLinkHandler
    {
        private const float COOLDOWN_SECONDS = 5f;
        private const float SUPPRESS_SEND_AFTER_RECEIVE_SECONDS = 8f;
        private static readonly DeathLinkPolicy Policy = new DeathLinkPolicy(COOLDOWN_SECONDS, SUPPRESS_SEND_AFTER_RECEIVE_SECONDS);

        private static bool IsDeathLinkOn =>
            Plugin.Client.Settings != null && Plugin.Client.Settings.DeathLink && Plugin.Client.State == ApConnectionState.Connected;

        /// <summary>
        /// Called on the host when a golfer in its lobby has been eliminated from a hole. Main thread only. With other
        /// players in the lobby the match ends for all of them, so nobody is left playing after the link has gone out.
        /// </summary>
        /// <param name="playerName">Who was eliminated.</param>
        /// <param name="reasonText">A short description, such as "fell into the water".</param>
        internal static void OnPlayerEliminated(string playerName, string reasonText)
        {
            if (!IsDeathLinkOn || !Policy.TryAcceptSend(Time.unscaledTime))
            {
                return;
            }

            Plugin.Client.SendDeathLink($"{playerName} {reasonText}");
            if (!PlayState.IsOnlyPlayerInMatch)
            {
                // Not now: the game is still in the middle of handling the elimination.
                MainThread.Post(EndMatch);
            }
        }

        /// <summary>
        /// Called for a DeathLink from another player. Main thread only.
        /// </summary>
        internal static void OnReceived(string source, string cause)
        {
            // A death does nothing in the menu or the driving range; it is dropped rather than saved up, so it
            // cannot ambush the player at the start of their next hole.
            if (!IsDeathLinkOn || PlayState.GetLocalGolferInPlay() == null)
            {
                Plugin.Log.LogInfo($"[SBG-AP] DeathLink from {source} ignored: you are not in the middle of a hole.");
                return;
            }

            if (!Policy.TryAcceptReceived(Time.unscaledTime))
            {
                return;
            }

            string description = string.IsNullOrEmpty(cause) ? $"{source} died" : cause;
            Plugin.Log.LogInfo($"[SBG-AP] DeathLink from {source}: {description}. Ending the match.");
            ApOverlay.Show($"DeathLink! {description}. Back to the driving range.", FeedTone.Trap);
            EndMatch();
        }

        // The same steps as the host confirming Cancel Match in the lobby menu.
        private static void EndMatch()
        {
            if (SingletonNetworkBehaviour<MatchSetupMenu>.HasInstance)
            {
                SingletonNetworkBehaviour<MatchSetupMenu>.Instance.SetEnabled(false);
            }

            PauseMenu.Unpause();
            CourseManager.EndCourse();
        }
    }
}
