namespace SbgArchipelago.Core
{
    /// <summary>
    /// Decides which DeathLinks to act on and which of the player's own deaths to broadcast, so a death does not
    /// bounce back and forth between players or flood the room. Pure logic with no game dependencies; use from one
    /// thread only.
    /// </summary>
    internal sealed class DeathLinkPolicy
    {
        private readonly float cooldownSeconds;
        private readonly float suppressSendAfterReceiveSeconds;
        private float nextAcceptedReceiveTime;
        private float nextAllowedSendTime;

        /// <param name="cooldownSeconds">Minimum gap between two DeathLinks being acted on, and between two being sent.</param>
        /// <param name="suppressSendAfterReceiveSeconds">
        /// How long after acting on a received DeathLink the player's own deaths are not sent. Being respawned by a
        /// DeathLink can look like a death of its own, and sending that would bounce it straight back.
        /// </param>
        internal DeathLinkPolicy(float cooldownSeconds, float suppressSendAfterReceiveSeconds)
        {
            this.cooldownSeconds = cooldownSeconds;
            this.suppressSendAfterReceiveSeconds = suppressSendAfterReceiveSeconds;
        }

        /// <summary>
        /// Whether to act on a received DeathLink.
        /// </summary>
        /// <param name="now">The current time in seconds.</param>
        /// <param name="source">Who sent it.</param>
        /// <param name="ownName">This player's own slot name.</param>
        /// <returns>False for the player's own DeathLink coming back, and for ones arriving too soon after the last.</returns>
        internal bool TryAcceptReceived(float now, string source, string ownName)
        {
            if (source == ownName || now < nextAcceptedReceiveTime)
            {
                return false;
            }

            nextAcceptedReceiveTime = now + cooldownSeconds;
            float suppressedUntil = now + suppressSendAfterReceiveSeconds;
            if (suppressedUntil > nextAllowedSendTime)
            {
                nextAllowedSendTime = suppressedUntil;
            }

            return true;
        }

        /// <summary>
        /// Whether to broadcast the player's own death.
        /// </summary>
        /// <param name="now">The current time in seconds.</param>
        internal bool TryAcceptSend(float now)
        {
            if (now < nextAllowedSendTime)
            {
                return false;
            }

            nextAllowedSendTime = now + cooldownSeconds;
            return true;
        }
    }
}
