using System;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// Tells Archipelago commands typed in the game's chat (such as "!hint power") from ordinary chat. Pure logic with no
    /// game dependencies.
    /// </summary>
    internal static class ChatCommand
    {
        private const char COMMAND_PREFIX = '!';
        private const string HINT = "hint";

        /// <summary>
        /// The text players are shown when a hint request could not be understood.
        /// </summary>
        internal const string HINT_USAGE =
            "Hint what? Try: !hint power, !hint angle 45, !hint free aim, !hint dive, !hint jump, !hint hole cove, "
            + "!hint coast 3, or !hint box airhorn.";

        /// <summary>
        /// Splits a chat message into a command and its arguments.
        /// </summary>
        /// <param name="message">What the player typed.</param>
        /// <param name="command">The command without the "!", in lower case.</param>
        /// <param name="arguments">Everything after the command, trimmed.</param>
        /// <returns>True when the message is a command, that is, starts with "!" followed by a word.</returns>
        internal static bool TryParse(string message, out string command, out string arguments)
        {
            command = string.Empty;
            arguments = string.Empty;
            string text = (message ?? string.Empty).Trim();
            if (text.Length < 2 || text[0] != COMMAND_PREFIX || char.IsWhiteSpace(text[1]))
            {
                return false;
            }

            int split = text.IndexOf(' ');
            command = (split < 0 ? text.Substring(1) : text.Substring(1, split - 1)).ToLowerInvariant();
            arguments = split < 0 ? string.Empty : text.Substring(split + 1).Trim();
            return true;
        }

        /// <summary>
        /// Whether a parsed command is the hint command that takes friendly item names.
        /// </summary>
        internal static bool IsHint(string command)
        {
            return string.Equals(command, HINT, StringComparison.Ordinal);
        }
    }
}
