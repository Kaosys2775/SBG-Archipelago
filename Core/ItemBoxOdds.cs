using System.Collections.Generic;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The real chances of an item box giving each item while boxes are restricted to the unlocked items. Locked items are
    /// taken out of the game's own item pool and the rest keep their relative weights, so the odds look like the lobby's
    /// (classic) odds and become exactly those once everything is unlocked. Pure logic with no game dependencies.
    /// </summary>
    internal static class ItemBoxOdds
    {
        private const float PERCENT_SCALE = 100f;

        /// <summary>
        /// The weights a box really rolls from.
        /// </summary>
        /// <param name="poolWeights">Every item's weight in the pool the box rolls from.</param>
        /// <param name="isAllowed">Whether each item is unlocked, in the same order.</param>
        /// <param name="fallbackWeights">
        /// Each item's weight over all the ordinary pools together, used when none of the unlocked items has any weight in
        /// this pool (the pool just does not contain them). Null for a pool with no fallback, such as the mobility boxes.
        /// </param>
        /// <returns>
        /// The weights of the unlocked items, taken from the pool when it has any and otherwise from the fallback, with
        /// every locked item at zero. All zeros means the box gives nothing.
        /// </returns>
        internal static IReadOnlyList<float> EffectiveWeights(
            IReadOnlyList<float> poolWeights, IReadOnlyList<bool> isAllowed, IReadOnlyList<float> fallbackWeights)
        {
            IReadOnlyList<float> own = Mask(poolWeights, isAllowed);
            if (own.Sum() > 0f || fallbackWeights == null)
            {
                return own;
            }

            return Mask(fallbackWeights, isAllowed);
        }

        /// <summary>
        /// One item's chance, in percent, out of a set of effective weights.
        /// </summary>
        internal static float PercentOf(IReadOnlyList<float> effectiveWeights, int index)
        {
            float total = effectiveWeights.Sum();
            return total <= 0f ? 0f : effectiveWeights[index] / total * PERCENT_SCALE;
        }

        private static IReadOnlyList<float> Mask(IReadOnlyList<float> weights, IReadOnlyList<bool> isAllowed)
        {
            return weights.Select((weight, index) => isAllowed[index] ? weight : 0f).ToList();
        }
    }
}
