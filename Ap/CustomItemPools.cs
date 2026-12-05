using System.Collections.Generic;
using System.Linq;

using HarmonyLib;

using SbgArchipelago.Core;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// The two item pools this mod supplies in place of the game's: the mobility boxes (the four items they held in earlier
    /// versions of the game) and the pool item boxes use when the player is alone (every item, with the seed's odds).
    /// Each is an <see cref="ItemPool"/> made at run time, so the game's own roll and the unlocked-only re-roll both use it.
    /// </summary>
    internal static class CustomItemPools
    {
        // What the mobility boxes held before game 1.4.0, each equally likely.
        private static readonly ItemType[] MobilityItems = { ItemType.SpringBoots, ItemType.Coffee, ItemType.GolfCart, ItemType.RocketDriver };
        private const float MOBILITY_WEIGHT = 25f;

        private static ItemPool mobilityPool;
        private static ItemPool soloPool;
        private static string soloKey;

        /// <summary>
        /// The mobility pool: Spring Boots, Coffee, Golf Cart and Rocket Driver.
        /// </summary>
        internal static ItemPool MobilityPool
        {
            get
            {
                if (mobilityPool == null)
                {
                    mobilityPool = Build(MobilityItems.Select(item => new KeyValuePair<ItemType, float>(item, MOBILITY_WEIGHT)));
                }

                return mobilityPool;
            }
        }

        /// <summary>
        /// The odds of an item in the mobility pool, in percent.
        /// </summary>
        internal static float MobilityWeight(ItemType item)
        {
            return MobilityItems.Contains(item) ? MOBILITY_WEIGHT : 0f;
        }

        /// <summary>
        /// The weight of every item in the custom solo pool, in the order of <see cref="ItemBoxGate.AllItemTypes"/>.
        /// </summary>
        internal static IReadOnlyList<float> SoloWeights(ItemSpawnerSettings spawner)
        {
            List<ItemType> types = ItemBoxGate.AllItemTypes();
            List<IReadOnlyList<float>> pools = spawner.ItemPools
                .Select(data => (IReadOnlyList<float>)types.Select(data.pool.GetSpawnChanceWeight).ToList())
                .ToList();
            return SoloPoolWeights.Compute(pools, types.Select(type => type.ToString()).ToList(), Plugin.Client.Settings.SoloItemWeights);
        }

        /// <summary>
        /// The custom solo pool for these spawner settings, or null when its weights leave nothing to roll.
        /// </summary>
        internal static ItemPool GetSoloPool(ItemSpawnerSettings spawner)
        {
            IReadOnlyList<float> weights = SoloWeights(spawner);
            string key = string.Join(",", weights.Select(weight => weight.ToString("0.###")));
            if (soloPool != null && key == soloKey)
            {
                return soloPool;
            }

            List<ItemType> types = ItemBoxGate.AllItemTypes();
            IEnumerable<KeyValuePair<ItemType, float>> chances = types
                .Select((type, index) => new KeyValuePair<ItemType, float>(type, weights[index]))
                .Where(pair => pair.Value > 0f);
            soloPool = chances.Any() ? Build(chances) : null;
            soloKey = key;
            return soloPool;
        }

        // The item list is a private serialized field, so it is set by reflection, then the totals are worked out.
        private static ItemPool Build(IEnumerable<KeyValuePair<ItemType, float>> weights)
        {
            ItemPool pool = ScriptableObject.CreateInstance<ItemPool>();
            pool.name = "SBG-Archipelago pool";
            ItemPool.ItemSpawnChance[] chances = weights
                .Select(pair => new ItemPool.ItemSpawnChance { item = pair.Key, spawnChanceWeight = pair.Value })
                .ToArray();
            AccessTools.Field(typeof(ItemPool), "spawnChances").SetValue(pool, chances);
            pool.UpdateTotalWeight();
            return pool;
        }
    }
}
