using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Locks the lobby's item odds list while the seed restricts item boxes, and greys out the item types the player
    /// has not unlocked. This only changes how the list looks and whether its sliders can be edited; the boxes
    /// themselves are controlled by <see cref="ItemBoxGate"/>, so the odds the host chose are never overwritten.
    /// </summary>
    internal static class ItemOddsGate
    {
        private const float LOCKED_ALPHA = 0.35f;
        // The pause menu tile's third child is the marker the game shows when the odds differ from the default.
        private const int MODIFIED_MARKER_CHILD = 2;
        private const string ITEM_NAME_COLOR = "#b05d39";
        // The colours the game's own tooltip uses: green when raised, red when lowered, dark when the usual, grey at zero.
        private const string RAISED_COLOR = "#4E9444";
        private const string LOWERED_COLOR = "#DB4654";
        private const string SAME_COLOR = "#312F2F";
        private const string LOCKED_COLOR = "#96928F";
        private const float PERCENT_SCALE = 100f;
        private const float DIFFERENCE_TOLERANCE = 0.5f;

        // Only touch groups this class created, so the game's own CanvasGroups keep working as designed.
        private static readonly HashSet<CanvasGroup> CreatedByGate = new HashSet<CanvasGroup>();

        /// <summary>
        /// Re-applies the greying to the open lobby settings, if there are any.
        /// </summary>
        internal static void RefreshAll()
        {
            if (SingletonNetworkBehaviour<MatchSetupRules>.HasInstance)
            {
                Apply(SingletonNetworkBehaviour<MatchSetupRules>.Instance);
            }

            if (SingletonBehaviour<PauseMenu>.HasInstance && PauseMenu.IsPaused && SingletonNetworkBehaviour<MatchSetupRules>.HasInstance)
            {
                // The game rebuilds its tooltips here, and the postfix on it then applies the restriction again.
                SingletonBehaviour<PauseMenu>.Instance.UpdateItemProbabilites();
            }
        }

        /// <summary>
        /// Makes the pause menu's item probability tiles show what a box really gives while some items are locked: locked
        /// items greyed out at 0%, and the unlocked ones sharing each pool in proportion to their usual weights. Runs
        /// after the game has filled in its own tooltips, and leaves them alone once everything is unlocked.
        /// </summary>
        internal static void ApplyToPauseMenu(PauseMenu menu)
        {
            // The mobility boxes use this mod's own pool while a seed is live, so the tiles are always rewritten then.
            bool adjust = UnlockGate.IsActive;
            CreatedByGate.RemoveWhere(group => group == null);
            MatchSetupRules rules = SingletonNetworkBehaviour<MatchSetupRules>.Instance;
            Dictionary<int, IReadOnlyList<float>> effective = adjust ? EffectiveWeightsPerPool(rules) : null;

            for (int index = 0; index < menu.allItemProbabilities.Length; index++)
            {
                GameObject tile = menu.allItemProbabilities[index];
                ItemData item = GameManager.AllItems.GetItemAtIndex(index);
                SetTileState(tile, adjust, ItemBoxGate.IsAllowed(item.Type));
                if (adjust)
                {
                    bool changed = RegisterTooltip(menu, rules, tile, new TileItem(index, item), effective);
                    tile.transform.GetChild(MODIFIED_MARKER_CHILD).gameObject.SetActive(changed);
                }
            }
        }

        // Pool 0 is "ahead of ball", 1 to 4 the position based pools, 5 the mobility boxes and 6 the jump boxes; the same order
        // the game lists.
        private static readonly int[] PoolIndices = { 1, 2, 3, 4, 6, 5, 0 };

        // The mobility and jump boxes have their own pool and no fallback; the others fall back on each other.
        private const int MOBILITY_POOL = 5;
        private const int JUMP_POOL = 6;
        private const int LAST_POSITION_POOL = 4;
        // A key for the custom solo pool in the table of effective weights; the game's pools are 0 to 6.
        private const int SOLO_POOL = -1;
        private static readonly int[] OrdinaryPools = { 0, 1, 2, 3, 4 };

        // An item together with its position in the pause menu's list.
        private readonly struct TileItem
        {
            internal TileItem(int index, ItemData data)
            {
                Index = index;
                Data = data;
            }

            internal int Index { get; }

            internal ItemData Data { get; }
        }

        // What a box really rolls from in every pool, for every item in the game's list order (see ItemBoxOdds).
        private static Dictionary<int, IReadOnlyList<float>> EffectiveWeightsPerPool(MatchSetupRules rules)
        {
            List<ItemType> types = Enumerable.Range(0, GameManager.AllItems.Count).Select(index => GameManager.AllItems.GetItemAtIndex(index).Type).ToList();
            List<bool> allowed = types.Select(ItemBoxGate.IsAllowed).ToList();
            List<float> ordinarySums = types.Select(type => OrdinaryPools.Sum(pool => rules.GetWeight(pool, type))).ToList();

            var result = new Dictionary<int, IReadOnlyList<float>>();
            foreach (int pool in PoolIndices)
            {
                List<float> own = types.Select(type => pool == MOBILITY_POOL ? CustomItemPools.MobilityWeight(type) : rules.GetWeight(pool, type)).ToList();
                bool isOwnSpawner = pool == MOBILITY_POOL || pool == JUMP_POOL;
                result[pool] = ItemBoxOdds.EffectiveWeights(own, allowed, isOwnSpawner ? null : ordinarySums);
            }

            if (Plugin.Client.Settings.SoloItemPool == 0)
            {
                IReadOnlyList<float> solo = CustomItemPools.SoloWeights(rules.itemSpawnerSettings);
                result[SOLO_POOL] = ItemBoxOdds.EffectiveWeights(solo, allowed, ordinarySums);
            }

            return result;
        }

        // Writes the tooltip in the game's own format. Returns whether any pool differs from the default odds.
        private static bool RegisterTooltip(
            PauseMenu menu, MatchSetupRules rules, GameObject tile, TileItem tileItem, Dictionary<int, IReadOnlyList<float>> effective)
        {
            ItemData item = tileItem.Data;
            string text = $"<color={ITEM_NAME_COLOR}>{item.LocalizedName.GetLocalizedString()}</color>\n";
            bool changed = false;
            foreach (int pool in PoolIndices)
            {
                float percent = ItemBoxOdds.PercentOf(effective[pool], tileItem.Index);
                float defaultPercent = rules.GetDefaultItemFactor(pool, item.Type) * PERCENT_SCALE;
                bool differs = Mathf.Abs(percent - defaultPercent) > DIFFERENCE_TOLERANCE;
                changed |= differs;
                string color = percent <= 0f ? LOCKED_COLOR : !differs ? SAME_COLOR : percent > defaultPercent ? RAISED_COLOR : LOWERED_COLOR;
                text += $"<color={color}>{percent:0}% {menu.itemPoolLocStrings[pool]}</color>\n";
            }

            if (PlayState.IsHoleUnderWay && PlayState.IsOnlyPlayerInMatch && effective.ContainsKey(SOLO_POOL))
            {
                float soloPercent = ItemBoxOdds.PercentOf(effective[SOLO_POOL], tileItem.Index);
                text += $"<color={(soloPercent <= 0f ? LOCKED_COLOR : SAME_COLOR)}>{soloPercent:0}% playing alone (custom odds)</color>\n";
            }
            else if (PlayState.IsHoleUnderWay && PlayState.IsOnlyPlayerInMatch && Plugin.Client.Settings.SoloItemPool > 1)
            {
                // Alone, the player is always "in the lead"; the seed has item boxes use a better pool instead.
                int pool = Mathf.Clamp(Plugin.Client.Settings.SoloItemPool, 1, LAST_POSITION_POOL);
                text += $"<color={LOCKED_COLOR}>Playing alone: boxes use the {menu.itemPoolLocStrings[pool]} odds</color>\n";
            }

            menu.itemProbabilityTooltip.RegisterTooltip(tile.GetComponent<RectTransform>(), text);
            return changed;
        }

        private static void SetTileState(GameObject tile, bool restricted, bool unlocked)
        {
            CanvasGroup group = tile.GetComponent<CanvasGroup>();
            if (group == null && restricted)
            {
                group = tile.AddComponent<CanvasGroup>();
                CreatedByGate.Add(group);
            }

            if (group != null && CreatedByGate.Contains(group))
            {
                group.alpha = restricted && !unlocked ? LOCKED_ALPHA : 1f;
            }
        }

        /// <summary>
        /// Dims the odds row of every locked item type and makes it uneditable; restores rows that are now unlocked.
        /// </summary>
        internal static void Apply(MatchSetupRules rules)
        {
            if (rules == null || rules.itemOrder == null)
            {
                return;
            }

            CreatedByGate.RemoveWhere(group => group == null);
            int rowCount = Mathf.Min(rules.spawnChanceSliders.Count, rules.itemOrder.Length);
            for (int index = 0; index < rowCount; index++)
            {
                SliderOption slider = rules.spawnChanceSliders[index];
                if (slider == null)
                {
                    continue;
                }

                // While restricted the boxes follow these odds with the locked items taken out, so they are not editable
                // (a host edit would stop them resembling the classic odds); the rows of locked items are also dimmed.
                bool restricted = ItemBoxGate.IsRestricted;
                bool dimmed = restricted && !ItemBoxGate.IsAllowed(rules.itemOrder[index]);
                SetRowState(FindRow(slider, rules.itemsParent), restricted, dimmed);
            }
        }

        // The slider sits inside a row that is a direct child of the items list.
        private static Transform FindRow(SliderOption slider, Transform itemsParent)
        {
            Transform row = slider.transform;
            while (row.parent != null && row.parent != itemsParent)
            {
                row = row.parent;
            }

            return row;
        }

        private static void SetRowState(Transform row, bool uneditable, bool dimmed)
        {
            CanvasGroup group = row.GetComponent<CanvasGroup>();
            if (group != null && !CreatedByGate.Contains(group))
            {
                return;
            }

            if (uneditable && group == null)
            {
                group = row.gameObject.AddComponent<CanvasGroup>();
                CreatedByGate.Add(group);
            }

            if (group == null)
            {
                return;
            }

            group.alpha = dimmed ? LOCKED_ALPHA : 1f;
            group.interactable = !uneditable;
        }
    }
}
