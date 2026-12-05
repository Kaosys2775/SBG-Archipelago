namespace SbgArchipelago.Ap
{
    /// <summary>
    /// One hint the slot has, with every name already resolved, for the in-game tracker.
    /// </summary>
    internal sealed class HintEntry
    {
        internal HintEntry(string itemName, string locationName, string findingPlayer, string receivingPlayer, string entrance, bool isFound)
        {
            ItemName = itemName;
            LocationName = locationName;
            FindingPlayer = findingPlayer;
            ReceivingPlayer = receivingPlayer;
            Entrance = entrance;
            IsFound = isFound;
        }

        internal string ItemName { get; }

        internal string LocationName { get; }

        internal string FindingPlayer { get; }

        internal string ReceivingPlayer { get; }

        /// <summary>The entrance to take to reach the location, or empty when there is none.</summary>
        internal string Entrance { get; }

        internal bool IsFound { get; }
    }
}
