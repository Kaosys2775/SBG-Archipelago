using System;
using System.Collections.Concurrent;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Runs work on Unity's main thread. Network callbacks arrive on other threads, and Unity objects (menus,
    /// overlays) may only be touched from the main one. The plugin drains the queue every frame.
    /// </summary>
    internal static class MainThread
    {
        private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();

        /// <summary>
        /// Queues an action to run on the next frame. Safe to call from any thread.
        /// </summary>
        internal static void Post(Action action)
        {
            Pending.Enqueue(action);
        }

        /// <summary>
        /// Runs everything queued so far. Call from the main thread only.
        /// </summary>
        /// <param name="onError">Called with any exception an action throws, so one failure cannot block the rest.</param>
        internal static void Drain(Action<Exception> onError)
        {
            while (Pending.TryDequeue(out Action action))
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    onError(exception);
                }
            }
        }
    }
}
