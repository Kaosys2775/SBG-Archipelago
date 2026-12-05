using System;
using System.Collections.Generic;

using Mirror;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Handles the consumable filler items ("Consumable: Coffee" and so on): puts that item straight into the player's
    /// inventory. If the inventory is full or no hole is being played (the lobby does not count), the grant waits until
    /// it can happen. A grant waiting when the game closes is not kept; it is only filler. The older plain "Item Box
    /// Pickup" item, which rolled a random item, is still understood.
    /// </summary>
    internal static class FillerGrants
    {
        private const float RETRY_SECONDS = 0.5f;

        // The item each waiting grant gives; null means a random roll like an item box.
        private static readonly Queue<ItemType?> Pending = new Queue<ItemType?>();
        private static float nextAttemptTime;

        /// <summary>
        /// Adds one grant to the queue. Main thread only.
        /// </summary>
        /// <param name="itemName">The filler item received, such as "Consumable: Coffee".</param>
        internal static void Enqueue(string itemName)
        {
            string typeName = ItemNames.ConsumableType(itemName);
            ItemType? wanted = typeName != null && Enum.TryParse(typeName, out ItemType parsed) ? parsed : (ItemType?)null;
            Pending.Enqueue(wanted);
            nextAttemptTime = 0f;
        }

        /// <summary>
        /// Tries to hand out waiting grants. Call every frame from the main thread; it rate limits itself.
        /// </summary>
        internal static void Tick()
        {
            if (Pending.Count == 0 || Time.unscaledTime < nextAttemptTime)
            {
                return;
            }

            nextAttemptTime = Time.unscaledTime + RETRY_SECONDS;
            if (!TryGetInventoryReadyForItem(out PlayerInventory inventory))
            {
                return;
            }

            // A named consumable gives exactly that item, even if boxes cannot give it yet. The plain pickup makes the same
            // roll an item box makes, so it follows the same odds (and the unlocked-only filter).
            ItemType itemType = Pending.Peek()
                ?? SingletonNetworkBehaviour<MatchSetupRules>.Instance.itemSpawnerSettings.GetRandomItemFor(GameManager.LocalPlayerInfo);
            if (itemType == ItemBoxGate.NOTHING)
            {
                // No item box item is unlocked yet, so the pickup has nothing to give. It is used up, like a box would be.
                Pending.Dequeue();
                ApOverlay.Show("Item Box Pickup: you have no item box items unlocked yet, so it gave nothing.", FeedTone.Item);
                return;
            }

            if (!GameManager.AllItems.TryGetItemData(itemType, out ItemData itemData) || !inventory.ServerTryAddItem(itemType, itemData.MaxUses))
            {
                Plugin.Log.LogWarning($"[SBG-AP] Could not add {itemType} to the inventory; will try again.");
                return;
            }

            Pending.Dequeue();
            ApOverlay.Show($"You got {itemData.LocalizedName.GetLocalizedString()}.", FeedTone.Item);
            Plugin.Log.LogInfo($"[SBG-AP] Filler granted {itemType}. {Pending.Count} more waiting.");
        }

        // Only while a hole is being played (not the lobby, which is the driving range), on the host, with a free inventory slot.
        private static bool TryGetInventoryReadyForItem(out PlayerInventory inventory)
        {
            inventory = null;
            PlayerInfo localPlayer = GameManager.LocalPlayerInfo;
            if (!NetworkServer.active || localPlayer == null || localPlayer.Inventory == null)
            {
                return false;
            }

            if (!PlayState.IsHoleUnderWay || !localPlayer.Inventory.HasSpaceForItem(out _))
            {
                return false;
            }

            inventory = localPlayer.Inventory;
            return true;
        }
    }
}
