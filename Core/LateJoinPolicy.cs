namespace SbgArchipelago.Core
{
    /// <summary>
    /// A teammate who joins a co-op game that is already under way has no save of their own. Replaying every item the
    /// slot ever got would fire all the old traps and filler on them at once, so those one-off effects are skipped.
    /// Their unlocks are still rebuilt from the full item list. Pure logic with no game dependencies.
    /// </summary>
    internal static class LateJoinPolicy
    {
        /// <summary>
        /// Whether the items already received should count as "seen" rather than as new.
        /// </summary>
        /// <param name="hasSaveForThisSeedAndSlot">True when this machine has played this slot before.</param>
        /// <param name="locationsAlreadyChecked">How many locations the server already has checked for the slot.</param>
        /// <returns>True for a machine joining a game that has already made progress.</returns>
        internal static bool ShouldSkipBacklog(bool hasSaveForThisSeedAndSlot, int locationsAlreadyChecked)
        {
            return !hasSaveForThisSeedAndSlot && locationsAlreadyChecked > 0;
        }
    }
}
