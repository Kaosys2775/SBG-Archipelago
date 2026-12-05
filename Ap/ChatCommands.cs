using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Archipelago commands typed in the game's chat or the console. They go to the Archipelago server instead of the
    /// lobby, and "!hint" accepts friendly names (see <see cref="HintResolver"/>). Main thread only.
    /// </summary>
    internal static class ChatCommands
    {
        /// <summary>
        /// Handles a line the player typed.
        /// </summary>
        /// <returns>True when it was an Archipelago command and has been dealt with, so it must not be sent as chat.</returns>
        internal static bool TryHandle(string message)
        {
            if (!ChatCommand.TryParse(message, out string command, out string arguments) || Plugin.Client.Settings == null)
            {
                return false;
            }

            if (Plugin.Client.State != ApConnectionState.Connected)
            {
                ChatReplies.Show("Not connected to Archipelago, so that command was not sent. Use apConnect in the console.", false);
                return true;
            }

            string toSend = ChatCommand.IsHint(command) && arguments.Length > 0 ? ResolveHint(arguments) : message.Trim();
            if (toSend != null)
            {
                Plugin.Client.Say(toSend);
            }

            return true;
        }

        // The "!hint <exact item name>" line to send, or null after telling the player what was wrong.
        private static string ResolveHint(string arguments)
        {
            SlotSettings settings = Plugin.Client.Settings;
            var context = new HintContext(
                settings.HoleAccessItems, settings.IncludedCourses.ToList(), settings.UnlockMode == UnlockMode.WholeCourses, settings.HoleBoxItems);
            HintResolution resolution = HintResolver.Resolve(arguments, context);
            if (resolution.IsResolved && Plugin.Client.HasReceivedItem(resolution.ItemName))
            {
                // The server has nothing to say about an item you already hold (a starting hole, for one), so say so here.
                ChatReplies.Show($"You already have {Friendly(resolution.ItemName)}, so there is nothing to hint.", false);
                return null;
            }

            if (resolution.IsResolved)
            {
                return "!hint " + resolution.ItemName;
            }

            if (resolution.IsAmbiguous)
            {
                ChatReplies.Show("Which one? " + string.Join(" | ", resolution.Choices.Select(Friendly)), false);
                return null;
            }

            ChatReplies.Show(ChatCommand.HINT_USAGE, false);
            return null;
        }

        // "Hole Access: Coast 3 - Cove" reads better as "Coast 3 - Cove"; "Item Box: Airhorn" as "Airhorn".
        private static string Friendly(string itemName)
        {
            int colon = itemName.IndexOf(": ", System.StringComparison.Ordinal);
            return colon < 0 ? itemName : itemName.Substring(colon + 2);
        }
    }
}
