namespace SbgArchipelago.Core
{
    /// <summary>
    /// Decides which DeathLinks to act on and which of the player's own deaths to broadcast, so a death does not bounce
    /// back and forth between players or flood the room. use from one thread only.
    /// </summary>
    internal sealed class DeathLinkPolicy
    {
        // The server sends a DeathLink back to the client that sent it. The library drops an exact copy, this is the backstop.
        private const float ECHO_WINDOW_SECONDS = 3f;

        private readonly float cooldownSeconds;
        private readonly float suppressSendAfterReceiveSeconds;
        private float nextAcceptedReceiveTime;
        private float nextAllowedSendTime;
        private float lastSendTime = float.NegativeInfinity;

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
        /// <returns>
        /// False for our own DeathLink coming back and for ones arriving too soon after the last. A link from the slot's
        /// own name is accepted at any other time: it comes from a teammate or another lobby on the same slot.
        /// </returns>
        internal bool TryAcceptReceived(float now)
        {
            if (now - lastSendTime < ECHO_WINDOW_SECONDS || now < nextAcceptedReceiveTime)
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
        internal bool TryAcceptSend(float now)
        {
            if (now < nextAllowedSendTime)
            {
                return false;
            }

            nextAllowedSendTime = now + cooldownSeconds;
            lastSendTime = now;
            return true;
        }
    }
}
