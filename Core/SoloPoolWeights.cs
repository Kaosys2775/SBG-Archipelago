using System;
using System.Collections.Generic;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The odds of the custom pool item boxes use when the player is alone: every item, starting from the average of
    /// the game's own pools, with the seed's own weights on top.
    /// </summary>
    internal static class SoloPoolWeights
    {
        private const float PERCENT = 100f;

        /// <summary>
        /// Works out one weight per item type.
        /// </summary>
        /// <param name="gamePools">The game's pools, each listing a weight per item in the order of <paramref name="typeNames"/>.</param>
        /// <param name="overrides">The seed's weights by item type name. A weight replaces the average; 0 removes the item.</param>
        /// <returns>One weight per item type, in percent-like units: the pools' average adds up to about 100.</returns>
        internal static IReadOnlyList<float> Compute(
            IReadOnlyList<IReadOnlyList<float>> gamePools, IReadOnlyList<string> typeNames, IReadOnlyDictionary<string, int> overrides)
        {
            var weights = new float[typeNames.Count];
            List<IReadOnlyList<float>> usable = gamePools.Where(pool => pool.Sum() > 0f).ToList();
            foreach (IReadOnlyList<float> pool in usable)
            {
                float total = pool.Sum();
                for (int index = 0; index < weights.Length && index < pool.Count; index++)
                {
                    weights[index] += pool[index] / total * PERCENT / usable.Count;
                }
            }

            if (overrides == null)
            {
                return weights;
            }

            foreach (KeyValuePair<string, int> pair in overrides)
            {
                int index = IndexOf(typeNames, pair.Key);
                if (index >= 0)
                {
                    weights[index] = Math.Max(0, pair.Value);
                }
            }

            return weights;
        }

        private static int IndexOf(IReadOnlyList<string> typeNames, string name)
        {
            for (int index = 0; index < typeNames.Count; index++)
            {
                if (string.Equals(typeNames[index], name, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
