using System.Text;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// The short messages shown in the on-screen feed.
    /// </summary>
    internal static class FeedText
    {
        /// <summary>
        /// The message for an item that has just been received.
        /// </summary>
        /// <param name="isFromSelf">True when the player found it in their own world.</param>
        /// <param name="level">The value after this item for progressive items: the power cap or top speed in percent,
        /// or the number of wind settings unlocked.</param>
        /// <returns>
        /// The text, or null for items that announce themselves some other way: the filler item says what it gave
        /// when it is handed over, and a trap says what it did when it fires.
        /// </returns>
        internal static string ForReceived(ItemKind kind, string itemName, string sender, bool isFromSelf, int level)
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
                    text = $"Power cap raised to {level}%";
                    break;
                case ItemKind.PlayerSpeed:
                    text = $"Player speed can now go up to {level}%";
                    break;
                case ItemKind.Wind:
                    text = $"Wind setting unlocked: {WindName(level)}";
                    break;
                case ItemKind.Overcharge:
                    text = "Overcharge Control found: you can turn overcharge sidespin off";
                    break;
                case ItemKind.BoxLock:
                    text = $"Item boxes unlocked: {ItemNames.BoxLockTarget(itemName)}";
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

        // The wind setting the Nth Progressive Wind item unlocks (Low is always available).
        private static string WindName(int unlockedSteps)
        {
            switch (unlockedSteps)
            {
                case 1:
                    return "Off";
                case 2:
                    return "Moderate";
                case 3:
                    return "High";
                default:
                    return "Escalating";
            }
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
        /// The message when a check is sent. An item for the player themselves is announced separately when it
        /// arrives, so only an item for somebody else names it here.
        /// </summary>
        /// <param name="isForSelf">True when the item is for this slot.</param>
        internal static string ForCheck(string locationName, string itemName, string receiver, bool isForSelf)
        {
            return isForSelf
                ? $"Check sent: {locationName}"
                : $"Check sent: {locationName} - {itemName} for {receiver}";
        }

        /// <summary>
        /// The message when a hole is finished but the seed's score requirement was not met, so no check was sent.
        /// </summary>
        internal static string ForNoCheck(ScoreNeeded needed)
        {
            string requirement;
            switch (needed)
            {
                case ScoreNeeded.Par:
                    requirement = "par or better";
                    break;
                case ScoreNeeded.Birdie:
                    requirement = "a birdie or better";
                    break;
                case ScoreNeeded.Eagle:
                    requirement = "an eagle or better";
                    break;
                default:
                    requirement = "a finished hole";
                    break;
            }

            return $"No check for this hole: this seed needs {requirement} (score_needed)";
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
