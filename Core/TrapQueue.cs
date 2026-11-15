using System.Collections.Generic;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// One trap waiting to fire.
    /// </summary>
    internal struct PendingTrap
    {
        internal TrapKind Kind;
        internal string Sender;
        internal int Attempts;
    }

    /// <summary>
    /// Holds received traps until they can fire: one at a time, spaced out, in the order they arrived, and only
    /// while the game is in a state where a trap makes sense. Pure logic with no game dependencies; use from one
    /// thread only.
    /// </summary>
    internal sealed class TrapQueue
    {
        private readonly List<PendingTrap> pending = new List<PendingTrap>();
        private readonly float secondsBetweenTraps;
        private readonly int maxAttempts;
        private float nextAllowedTime;

        /// <param name="secondsBetweenTraps">Minimum gap between two traps firing.</param>
        /// <param name="maxAttempts">How many times a trap that could not be applied is retried before it is dropped.</param>
        internal TrapQueue(float secondsBetweenTraps, int maxAttempts)
        {
            this.secondsBetweenTraps = secondsBetweenTraps;
            this.maxAttempts = maxAttempts;
        }

        internal int Count => pending.Count;

        /// <summary>
        /// Adds a trap to the back of the queue.
        /// </summary>
        internal void Enqueue(TrapKind kind, string sender)
        {
            pending.Add(new PendingTrap { Kind = kind, Sender = sender });
        }

        /// <summary>
        /// Takes the next trap if one is waiting, the game is ready, and enough time has passed since the last one.
        /// </summary>
        /// <param name="now">The current time in seconds.</param>
        /// <param name="canFireNow">Whether the game is in a state where a trap may fire.</param>
        /// <param name="trap">The trap to fire.</param>
        /// <returns>True when a trap was taken.</returns>
        internal bool TryTakeNext(float now, bool canFireNow, out PendingTrap trap)
        {
            trap = default;
            if (pending.Count == 0 || !canFireNow || now < nextAllowedTime)
            {
                return false;
            }

            trap = pending[0];
            pending.RemoveAt(0);
            nextAllowedTime = now + secondsBetweenTraps;
            return true;
        }

        /// <summary>
        /// Puts a trap that could not be applied back at the front for another try.
        /// </summary>
        /// <returns>False when it has been tried too many times and was dropped instead.</returns>
        internal bool Requeue(PendingTrap trap)
        {
            trap.Attempts++;
            if (trap.Attempts >= maxAttempts)
            {
                return false;
            }

            pending.Insert(0, trap);
            return true;
        }
    }
}
