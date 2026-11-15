using System.Text;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The short messages shown in the on-screen feed. Pure text logic with no game dependencies.
    /// </summary>
    internal static class FeedText
    {
        /// <summary>
        /// The message for an item that has just been received.
        /// </summary>
        /// <param name="kind">What kind of item it is.</param>
        /// <param name="itemName">The item's name.</param>
        /// <param name="sender">The player who found it.</param>
        /// <param name="isFromSelf">True when the player found it in their own world.</param>
        /// <param name="powerCapPercent">The power cap after this item, used for power cap items.</param>
        /// <returns>
        /// The text, or null for items that announce themselves some other way: the filler item says what it gave
        /// when it is handed over, and a trap says what it did when it fires.
        /// </returns>
        internal static string ForReceived(ItemKind kind, string itemName, string sender, bool isFromSelf, int powerCapPercent)
        {
            string text;
            switch (kind)
            {
                case ItemKind.HoleAccess:
                    text = $"Hole unlocked: {ItemNames.HoleFromAccessItem(itemName)}";
                    break;
                case ItemKind.Course:
                    text = $"Course unlocked: {ItemNames.CourseFromAccessItem(itemName)}";
                    break;
                case ItemKind.Angle:
                    ItemNames.TryParseAngle(itemName, out int angle);
                    text = $"Aim angle unlocked: {angle}°";
                    break;
                case ItemKind.FreeAim:
                    text = "Free Aim unlocked: aim at any angle";
                    break;
                case ItemKind.PowerCap:
                    text = $"Power cap raised to {powerCapPercent}%";
                    break;
                case ItemKind.Dive:
                    text = "Dive unlocked";
                    break;
                case ItemKind.Jump:
                    text = "Jump unlocked";
                    break;
                case ItemKind.BoxItem:
                    text = $"Item boxes can now give: {FriendlyItemType(ItemNames.BoxItemType(itemName))}";
                    break;
                case ItemKind.Filler:
                case ItemKind.Trap:
                case ItemKind.Buff:
                    return null;
                default:
                    text = $"Received: {itemName}";
                    break;
            }

            return isFromSelf ? text : $"{text} (from {sender})";
        }

        /// <summary>
        /// The colour group for a received item's message: holes and courses, other unlocks, and traps each differ.
        /// </summary>
        internal static FeedTone ToneFor(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.HoleAccess:
                case ItemKind.Course:
                    return FeedTone.Hole;
                case ItemKind.Trap:
                    return FeedTone.Trap;
                case ItemKind.Filler:
                    return FeedTone.Info;
                case ItemKind.Buff:
                    return FeedTone.Buff;
                default:
                    return FeedTone.Item;
            }
        }

        /// <summary>
        /// The message for an item the player found that belongs to somebody else.
        /// </summary>
        internal static string ForSent(string itemName, string receiver)
        {
            return $"Sent {itemName} to {receiver}";
        }

        /// <summary>
        /// The message after another hole counted towards the goal, such as "Goal: 12 of 81 holes at par or better".
        /// </summary>
        internal static string ForGoalProgress(int holesDone, int holesRequired, ScoreNeeded goalScore)
        {
            return $"Goal: {holesDone} of {holesRequired} holes{DescribeGoalScore(goalScore)}";
        }

        /// <summary>
        /// The message after a goal that is not "holes at a score" moved on.
        /// </summary>
        /// <param name="goal">Which goal the seed has.</param>
        /// <param name="holesDone">Holes counted so far.</param>
        /// <param name="holesRequired">Holes the goal needs.</param>
        /// <param name="underParTotal">For the total_under_par goal, the strokes under par of the best holes so far.</param>
        /// <param name="goalUnderPar">For the total_under_par goal, the strokes under par it asks for.</param>
        /// <param name="goalScore">For the hole goals, how well a hole must be played.</param>
        internal static string ForGoalProgress(
            GoalType goal, int holesDone, int holesRequired, int? underParTotal, int goalUnderPar, ScoreNeeded goalScore)
        {
            switch (goal)
            {
                case GoalType.UnderParTotal:
                    return $"Goal: {FormatUnderPar(underParTotal ?? 0)} of -{goalUnderPar} over your best {holesRequired} holes "
                        + $"({holesDone} played)";
                case GoalType.AllChecks:
                    return $"Goal: {holesDone} of {holesRequired} holes with every check";
                default:
                    return ForGoalProgress(holesDone, holesRequired, goalScore);
            }
        }

        // 3 strokes under par is written "-3"; over par is "+2".
        private static string FormatUnderPar(int strokesUnderPar)
        {
            return strokesUnderPar > 0 ? $"-{strokesUnderPar}" : strokesUnderPar < 0 ? $"+{-strokesUnderPar}" : "E";
        }

        /// <summary>
        /// The message when the goal has been reached.
        /// </summary>
        internal static string ForGoalComplete()
        {
            return "Goal complete! Every win condition is met.";
        }

        private static string DescribeGoalScore(ScoreNeeded goalScore)
        {
            switch (goalScore)
            {
                case ScoreNeeded.Par:
                    return " at par or better";
                case ScoreNeeded.Birdie:
                    return " under par";
                case ScoreNeeded.Eagle:
                    return " at eagle or better";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// One line standing in for many items that arrived together (the starting items when you first connect).
        /// </summary>
        internal static string ForBatch(int itemCount)
        {
            return $"Received {itemCount} items. Your unlocks are up to date.";
        }

        /// <summary>
        /// "RocketLauncher" becomes "Rocket Launcher".
        /// </summary>
        internal static string FriendlyItemType(string enumName)
        {
            var builder = new StringBuilder();
            for (int index = 0; index < enumName.Length; index++)
            {
                if (index > 0 && char.IsUpper(enumName[index]) && char.IsLower(enumName[index - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(enumName[index]);
            }

            return builder.ToString();
        }
    }
}
