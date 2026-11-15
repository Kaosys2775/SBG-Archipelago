using HarmonyLib;

using SbgArchipelago.Ap;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Every line a player sends from the chat box goes through <c>TextChatManager.SendChatMessage</c>. While a seed is
    /// loaded, a line that starts with "!" is an Archipelago command (such as "!hint power"): it goes to the Archipelago
    /// server and is not sent to the lobby. Everything else chats as usual.
    /// </summary>
    [HarmonyPatch(typeof(TextChatManager), nameof(TextChatManager.SendChatMessage))]
    internal static class PatchChatCommands
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static bool Prefix(string message)
        {
            return !ChatCommands.TryHandle(message);
        }
    }
}
