using SbgArchipelago.Core;

namespace SbgArchipelago.Ui
{
    /// <summary>
    /// Shows the answers to Archipelago commands to the player who typed them: a line in the game's chat window (which keeps a
    /// history, and is local so the rest of the lobby never sees it) and, for hints, an on-screen message too.
    /// Main thread only.
    /// </summary>
    internal static class ChatReplies
    {
        private const string TAG_COLOR = "#6FD6FF";

        /// <summary>
        /// Shows one reply.
        /// </summary>
        /// <param name="text">The reply, without markup.</param>
        /// <param name="isHint">True for a hint, which is also put on screen.</param>
        internal static void Show(string text, bool isHint)
        {
            if (SingletonBehaviour<TextChatUi>.HasInstance)
            {
                TextChatUi.ShowMessage($"<color={TAG_COLOR}>[AP]</color> {GameManager.RichTextNoParse(text)}");
            }

            if (isHint)
            {
                ApOverlay.Show(text, FeedTone.Hint);
            }
        }
    }
}
