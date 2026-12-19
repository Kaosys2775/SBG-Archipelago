using System;
using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Which item types the item boxes may give right now, and how one is chosen.
    ///
    /// While item boxes are restricted, the game rolls from its own item pool as usual, and a roll that lands on a locked
    /// item is redone among the unlocked items of that same pool, in proportion to their weights. So the odds keep the
    /// shape of the lobby's (classic) odds, and are exactly the game's own once everything is unlocked.
    /// </summary>
    internal static class ItemBoxGate
    {
        // What a box gives when none of the items in its pool are unlocked: nothing. The seed's starting_box_items says
        // which items (Coffee by default) are unlocked from the start, and may be empty.
        internal const ItemType NOTHING = ItemType.None;

        internal static bool IsRestricted =>
            UnlockGate.IsActive && Plugin.Client.Settings.ItemBoxMode == ItemBoxMode.UnlockedOnly;

        /// <summary>
        /// Whether a box (or the filler item) may give this item type.
        /// </summary>
        internal static bool IsAllowed(ItemType itemType)
        {
            string name = itemType.ToString();
            return !IsRestricted
                || !Plugin.Client.Settings.LockableBoxTypes.Contains(name)
                || Plugin.Client.Unlocks.IsBoxItemUnlocked(name);
        }

        /// <summary>
        /// True when every item type is unlocked, so restricting boxes changes nothing.
        /// </summary>
        internal static bool AreAllUnlocked =>
            Enum.GetValues(typeof(ItemType)).Cast<ItemType>().All(itemType => itemType == ItemType.None || IsAllowed(itemType));

        /// <summary>
        /// Picks again from one item pool, among the item types the player may use, in proportion to their weights.
        /// When none of the unlocked items is in that pool (a pool does not hold every item) the other ordinary pools are
        /// used, so an unlocked item can always be had from an ordinary box. Gives <see cref="NOTHING"/> only when no
        /// unlocked item is in any pool a box of that kind can draw from.
        /// </summary>
        /// <param name="spawner">The spawner settings the box belongs to (ordinary boxes or the mobility boxes).</param>
        /// <param name="pool">The pool the game chose for this box.</param>
        /// <param name="roll">A random number from 0 (inclusive) to 1 (exclusive).</param>
        internal static ItemType PickAllowed(ItemSpawnerSettings spawner, ItemPool pool, float roll)
        {
            List<ItemType> types = AllItemTypes();
            var allowed = types.Select(IsAllowed).ToList();
            var poolWeights = types.Select(pool.GetSpawnChanceWeight).ToList();
            // The mobility and jump boxes hold few items; with none of them unlocked they give what the ordinary boxes would.
            ItemSpawnerSettings fallbackSpawner = IsMobilitySpawner(spawner) || IsJumpSpawner(spawner)
                ? SingletonNetworkBehaviour<MatchSetupRules>.Instance.itemSpawnerSettings
                : spawner;
            IReadOnlyList<float> fallback = OrdinaryPoolsWeights(fallbackSpawner, types);
            IReadOnlyList<float> effective = ItemBoxOdds.EffectiveWeights(poolWeights, allowed, fallback);

            var weighted = types.Select((type, index) => new KeyValuePair<ItemType, float>(type, effective[index])).ToList();
            return ItemBoxRoll.Pick(weighted, _ => true, roll, NOTHING);
        }

        /// <summary>
        /// Every item type a box can give, in the game's order.
        /// </summary>
        internal static List<ItemType> AllItemTypes()
        {
            return Enum.GetValues(typeof(ItemType)).Cast<ItemType>().Where(itemType => itemType != ItemType.None).ToList();
        }

        internal static bool IsMobilitySpawner(ItemSpawnerSettings spawner)
        {
            return SingletonNetworkBehaviour<MatchSetupRules>.HasInstance
                && spawner == SingletonNetworkBehaviour<MatchSetupRules>.Instance.mobilityItemSpawnerSettings;
        }

        private static bool IsJumpSpawner(ItemSpawnerSettings spawner)
        {
            return SingletonNetworkBehaviour<MatchSetupRules>.HasInstance
                && spawner == SingletonNetworkBehaviour<MatchSetupRules>.Instance.jumpItemSpawnerSettings;
        }

        // Each item's weight added up over the ahead-of-ball pool and every position pool of the same spawner.
        private static IReadOnlyList<float> OrdinaryPoolsWeights(ItemSpawnerSettings spawner, List<ItemType> types)
        {
            var pools = spawner.ItemPools.Select(data => data.pool).ToList();
            if (spawner.AheadOfBallItemPool != null)
            {
                pools.Add(spawner.AheadOfBallItemPool);
            }

            return types.Select(type => pools.Sum(candidate => candidate.GetSpawnChanceWeight(type))).ToList();
        }
    }
}
