using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// The connection state of the Archipelago client.
    /// </summary>
    internal enum ApConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
    }

    /// <summary>
    /// An item seen for the first time.
    /// </summary>
    internal readonly struct ReceivedItem
    {
        internal ReceivedItem(string name, ItemKind kind, string from)
        {
            Name = name;
            Kind = kind;
            From = from;
        }

        internal string Name { get; }

        internal ItemKind Kind { get; }

        internal string From { get; }
    }

    /// <summary>
    /// How far one win condition has got.
    /// </summary>
    internal readonly struct GoalProgress
    {
        internal GoalProgress(GoalType goal, int holesDone, int holesRequired, bool isMet, int? underParTotal = null)
        {
            Goal = goal;
            HolesDone = holesDone;
            HolesRequired = holesRequired;
            IsMet = isMet;
            UnderParTotal = underParTotal;
        }

        internal GoalType Goal { get; }

        /// <summary>Holes that count so far (finished well enough, finished at all, or with every check).</summary>
        internal int HolesDone { get; }

        /// <summary>Holes the goal needs.</summary>
        internal int HolesRequired { get; }

        /// <summary>Whether this goal is reached.</summary>
        internal bool IsMet { get; }

        /// <summary>For the total_under_par goal, the strokes under par of the best holes so far; otherwise null.</summary>
        internal int? UnderParTotal { get; }
    }

    /// <summary>
    /// The state of every win condition after a hole, and which of them that hole moved on.
    /// </summary>
    internal readonly struct GoalReport
    {
        internal GoalReport(IReadOnlyList<GoalProgress> goals, IReadOnlyList<GoalProgress> moved)
        {
            Goals = goals;
            Moved = moved;
        }

        /// <summary>Every chosen win condition.</summary>
        internal IReadOnlyList<GoalProgress> Goals { get; }

        /// <summary>The ones the hole just reported moved on.</summary>
        internal IReadOnlyList<GoalProgress> Moved { get; }

        /// <summary>True when every chosen win condition is met.</summary>
        internal bool AllMet => Goals != null && Goals.Count > 0 && Goals.All(goal => goal.IsMet);
    }

    /// <summary>
    /// Wrapper around the Archipelago network session: connect, disconnect, send location checks and track what
    /// has been received. All network work runs off the main thread so the game never freezes.
    ///
    /// Progress is stored per seed and slot (see <see cref="ApSave"/>): the unlock state is rebuilt from the full
    /// item list on every connection, while one-off effects fire only for items past the saved counter.
    /// </summary>
    internal sealed class ApClient
    {
        internal const string GAME_NAME = "Super Battle Golf";

        private readonly ApSaveStore store;
        private readonly object checkLock = new object();
        private readonly object itemLock = new object();
        private readonly HashSet<long> reportedLocations = new HashSet<long>();
        private readonly List<long> pendingLocations = new List<long>();
        // Checks handed to a send that has not finished yet. Without this, reporting a second check while the first
        // is still on its way would send the first one again.
        private readonly HashSet<long> inFlightLocations = new HashSet<long>();
        private readonly List<string> receivedItemNames = new List<string>();

        private ArchipelagoSession session;
        private DeathLinkService deathLinkService;
        private ApSave save;
        private int itemPosition;
        // True only while the items a late joiner already missed are being replayed after login.
        private bool skipBacklogEffects;
        private string ownSlotName;

        internal ApClient(ApSaveStore store)
        {
            this.store = store;
        }

        /// <summary>
        /// Raised on a network thread for an item seen for the first time (never for replays after a reconnect).
        /// Arguments: item name, kind, sending player.
        /// </summary>
        internal event Action<string, ItemKind, string> NewItemReceived;

        /// <summary>
        /// Raised on a network thread once per batch of items seen for the first time, after the per-item event.
        /// Used for the on-screen feed, which summarizes a big batch (such as the starting items) in one line.
        /// </summary>
        internal event Action<IReadOnlyList<ReceivedItem>> NewItemsReceived;

        /// <summary>
        /// Raised on a network thread when the player finds an item that belongs to another player.
        /// Arguments: item name, receiving player.
        /// </summary>
        internal event Action<string, string> ItemSentToOtherPlayer;

        /// <summary>
        /// Raised on a network thread when another player's DeathLink arrives. Arguments: source, cause.
        /// </summary>
        internal event Action<string, string> DeathLinkReceived;

        /// <summary>
        /// Raised on a network thread with the server's answer to a command the player sent, or a hint that concerns them.
        /// Arguments: the text, and whether it is a hint.
        /// </summary>
        internal event Action<string, bool> ServerReply;

        /// <summary>
        /// Raised on a network thread whenever the unlock state may have changed: items arrived, or a connection
        /// replaced it. Handlers that touch Unity objects must hand the work to the main thread.
        /// </summary>
        internal event Action UnlocksChanged;

        internal ApConnectionState State { get; private set; } = ApConnectionState.Disconnected;

        internal string StatusDetail { get; private set; } = "Not connected.";

        /// <summary>
        /// The seed's settings. Null until a login has succeeded or a previous session was restored.
        /// </summary>
        internal SlotSettings Settings { get; private set; }

        /// <summary>
        /// What the player has unlocked. Empty until items are received or a previous session is restored.
        /// </summary>
        internal UnlockState Unlocks { get; private set; } = new UnlockState();

        /// <summary>
        /// One line describing the connection and the current unlocks.
        /// </summary>
        internal string DescribeStatus()
        {
            string unlocks = Settings == null
                ? "no seed loaded"
                : Unlocks.Summary(Settings.StartingPowerCap, Settings.PowerCapIncrement);
            int queued;
            lock (checkLock)
            {
                queued = pendingLocations.Count;
            }

            return $"{State}: {StatusDetail} Unlocks: {unlocks}. Checks waiting to send: {queued}.";
        }

        /// <summary>
        /// Loads the most recent seed's settings, unlocks and queued checks so the mod keeps working offline
        /// after a game restart. Does nothing when there was no previous session.
        /// </summary>
        internal void RestoreLastSession()
        {
            ApSave last = store.LoadLastSession();
            if (last?.SlotData == null)
            {
                return;
            }

            try
            {
                Settings = SlotSettings.Parse(last.SlotData);
            }
            catch (InvalidOperationException exception)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Could not restore the last session ({last.Slot}): {exception.Message}");
                return;
            }

            save = last;
            ResetForSave(last, checkedOnServer: null);
            Unlocks = new UnlockState();
            receivedItemNames.AddRange(last.ReceivedItems);
            foreach (string name in last.ReceivedItems)
            {
                Unlocks.Apply(name);
            }

            StatusDetail = $"Not connected. Restored the last session for slot {last.Slot} (offline).";
            Plugin.Log.LogInfo($"[SBG-AP] {StatusDetail} {last.PendingLocations.Count} check(s) waiting to send.");
        }

        /// <summary>
        /// Connects and logs in without blocking the caller.
        /// </summary>
        /// <param name="server">Host and port, such as "localhost:38281" or "archipelago.gg:38281".</param>
        /// <param name="slotName">The player name from the YAML.</param>
        /// <param name="password">The server password, or empty for none.</param>
        internal void ConnectAsync(string server, string slotName, string password)
        {
            if (State != ApConnectionState.Disconnected)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Already {State}. Run apDisconnect first.");
                return;
            }

            State = ApConnectionState.Connecting;
            StatusDetail = $"Connecting to {server} as {slotName}...";
            Plugin.Log.LogInfo($"[SBG-AP] {StatusDetail}");
            Task.Run(() => ConnectAndLogin(server, slotName, password));
        }

        /// <summary>
        /// Closes the session, if any. Progress and queued checks stay saved for the next connection.
        /// </summary>
        internal void Disconnect()
        {
            // Mark the client disconnected first so the socket-closed callback knows this was intentional.
            ArchipelagoSession closing = session;
            session = null;
            deathLinkService = null;
            State = ApConnectionState.Disconnected;
            StatusDetail = "Not connected.";

            try
            {
                closing?.Socket.DisconnectAsync();
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Error while disconnecting: {exception.Message}");
            }
        }

        /// <summary>
        /// Reports a completed location. Sent at once when connected, otherwise queued (and saved) until the next
        /// login. A location is only ever reported once per seed.
        /// </summary>
        /// <param name="locationId">The Archipelago location ID.</param>
        internal void ReportLocation(long locationId)
        {
            lock (checkLock)
            {
                if (save == null || !reportedLocations.Add(locationId))
                {
                    return;
                }

                pendingLocations.Add(locationId);
                SavePendingLocations();
            }

            FlushPendingLocations();
        }

        /// <summary>
        /// Takes a finished hole into account for the win conditions, publishes their progress for the tracker, and tells
        /// the server when every one of them is met. What counts depends on each goal: holes finished well enough, a total
        /// under par over the best holes, or holes with every check. Call after the hole's checks have been reported.
        /// In a co-op lobby the host calls this for every player's finish, so the best result of any player counts.
        /// </summary>
        /// <param name="holeGlobalIndex">The hole's global index.</param>
        /// <param name="strokes">Strokes taken, including penalties.</param>
        /// <param name="par">The hole's par.</param>
        /// <returns>The state of every win condition, and which of them this hole moved on.</returns>
        internal GoalReport UpdateGoal(int holeGlobalIndex, int strokes, int par)
        {
            SlotSettings settings = Settings;
            IReadOnlyList<GoalProgress> before;
            IReadOnlyList<GoalProgress> after;
            lock (checkLock)
            {
                if (save == null || settings == null)
                {
                    return default;
                }

                before = ReadGoalsLocked(settings);
                if (ApplyHoleToGoalsLocked(settings, holeGlobalIndex, strokes, par))
                {
                    PersistSave();
                }

                after = ReadGoalsLocked(settings);
            }

            var moved = new List<GoalProgress>();
            for (int index = 0; index < after.Count; index++)
            {
                bool changed = after[index].HolesDone != before[index].HolesDone || after[index].UnderParTotal != before[index].UnderParTotal;
                if (changed)
                {
                    moved.Add(after[index]);
                }
            }

            var report = new GoalReport(after, moved);
            PublishGoalProgress(settings, after);
            if (report.AllMet)
            {
                SendGoalIfMet();
            }

            return report;
        }

        // Records the hole in the save for the goals that track results themselves. Returns whether the save changed.
        private bool ApplyHoleToGoalsLocked(SlotSettings settings, int hole, int strokes, int par)
        {
            bool changed = false;
            bool countsHoles = settings.Goals.Contains(GoalType.AllHoles) || settings.Goals.Contains(GoalType.HoleCount);
            if (countsHoles && ScoreRule.IsMet(settings.GoalScore, strokes, par) && !save.GoalHoles.Contains(hole))
            {
                save.GoalHoles.Add(hole);
                changed = true;
            }

            if (settings.Goals.Contains(GoalType.UnderParTotal))
            {
                int underPar = par - strokes;
                if (!save.HoleBestUnderPar.TryGetValue(hole, out int best) || underPar > best)
                {
                    save.HoleBestUnderPar[hole] = underPar;
                    changed = true;
                }
            }

            // The all_checks goal is worked out from the checks reported so far, which the caller has just updated.
            return changed;
        }

        // Callers hold checkLock.
        private IReadOnlyList<GoalProgress> ReadGoalsLocked(SlotSettings settings)
        {
            return settings.Goals.Select(goal => ReadGoalLocked(settings, goal)).ToList();
        }

        private GoalProgress ReadGoalLocked(SlotSettings settings, GoalType goal)
        {
            int required = settings.RequiredHolesFor(goal);
            switch (goal)
            {
                case GoalType.UnderParTotal:
                    int? total = GoalRule.BestHolesTotal(save.HoleBestUnderPar.Values, required);
                    int shown = total ?? GoalRule.BestHolesTotal(save.HoleBestUnderPar.Values, save.HoleBestUnderPar.Count) ?? 0;
                    bool met = total.HasValue && total.Value >= settings.GoalUnderPar;
                    return new GoalProgress(goal, save.HoleBestUnderPar.Count, required, met, shown);
                case GoalType.AllChecks:
                    int complete = settings.HolesWithLocations.Count(hole => settings.ExpectedLocationsFor(hole).All(reportedLocations.Contains));
                    return new GoalProgress(goal, complete, required, GoalRule.IsMet(complete, required));
                default:
                    int done = save.GoalHoles.Count;
                    return new GoalProgress(goal, done, required, GoalRule.IsMet(done, required));
            }
        }

        // Puts every goal's progress in Archipelago's data storage for the tracker. Only called after a hole, by whoever
        // reports the holes (the host in a lobby), so a teammate who reports nothing cannot overwrite it with an empty one.
        private void PublishGoalProgress(SlotSettings settings, IReadOnlyList<GoalProgress> goals)
        {
            ArchipelagoSession activeSession = session;
            if (activeSession == null || State != ApConnectionState.Connected || string.IsNullOrEmpty(settings.GoalProgressKey))
            {
                return;
            }

            string text = GoalProgressText.Join(goals.Select(goal => goal.Goal == GoalType.UnderParTotal
                ? GoalProgressText.Entry(goal.Goal, goal.UnderParTotal ?? 0, settings.GoalUnderPar, goal.IsMet)
                : GoalProgressText.Entry(goal.Goal, goal.HolesDone, goal.HolesRequired, goal.IsMet)));
            Task.Run(() =>
            {
                try
                {
                    activeSession.DataStorage[settings.GoalProgressKey] = text;
                }
                catch (Exception exception)
                {
                    Plugin.Log.LogWarning($"[SBG-AP] Could not publish the goal progress for the tracker: {exception.Message}");
                }
            });
        }

        // Safe to call any number of times: the server ignores a goal it already has. Called after each hole and on
        // every login, so a goal reached while offline is still delivered.
        private void SendGoalIfMet()
        {
            ArchipelagoSession activeSession = session;
            SlotSettings settings = Settings;
            bool isMet;
            lock (checkLock)
            {
                isMet = save != null && settings != null && settings.Goals.Count > 0
                    && ReadGoalsLocked(settings).All(goal => goal.IsMet);
            }

            if (activeSession == null || !isMet || State != ApConnectionState.Connected)
            {
                return;
            }

            Task.Run(() =>
            {
                try
                {
                    activeSession.SetGoalAchieved();
                    Plugin.Log.LogInfo("[SBG-AP] Goal reached; sent to the server.");
                }
                catch (Exception exception)
                {
                    Plugin.Log.LogError($"[SBG-AP] Could not send the goal; it will be retried on the next connection. Cause: {exception.Message}");
                }
            });
        }

        private void FlushPendingLocations()
        {
            ArchipelagoSession activeSession = session;
            if (State != ApConnectionState.Connected || activeSession == null)
            {
                Plugin.Log.LogInfo($"[SBG-AP] Not connected: {pendingLocations.Count} location check(s) saved until you connect.");
                return;
            }

            long[] toSend;
            lock (checkLock)
            {
                toSend = pendingLocations.Where(id => !inFlightLocations.Contains(id)).ToArray();
                inFlightLocations.UnionWith(toSend);
            }

            if (toSend.Length == 0)
            {
                return;
            }

            Task.Run(() => SendChecks(activeSession, toSend));
        }

        private void SendChecks(ArchipelagoSession activeSession, long[] locationIds)
        {
            try
            {
                activeSession.Locations.CompleteLocationChecks(locationIds);
                lock (checkLock)
                {
                    pendingLocations.RemoveAll(id => locationIds.Contains(id));
                    SavePendingLocations();
                }

                Plugin.Log.LogInfo($"[SBG-AP] Sent location check(s): {string.Join(", ", locationIds)}");
            }
            catch (Exception exception)
            {
                // They stay in the pending list (and the save), so the next connection retries them.
                Plugin.Log.LogError($"[SBG-AP] Could not send location check(s) {string.Join(", ", locationIds)}; "
                    + $"they will be retried on the next connection. Cause: {exception.Message}");
            }
            finally
            {
                lock (checkLock)
                {
                    inFlightLocations.ExceptWith(locationIds);
                }
            }
        }

        /// <summary>
        /// Broadcasts the player's own death to everyone else with DeathLink on. Does nothing when DeathLink is off
        /// in the seed or the client is not connected.
        /// </summary>
        /// <param name="cause">A short description of how the player died.</param>
        internal void SendDeathLink(string cause)
        {
            DeathLinkService service = deathLinkService;
            if (service == null || State != ApConnectionState.Connected)
            {
                return;
            }

            Task.Run(() =>
            {
                try
                {
                    service.SendDeathLink(new DeathLink(ownSlotName, cause));
                    Plugin.Log.LogInfo($"[SBG-AP] DeathLink sent: {cause}");
                }
                catch (Exception exception)
                {
                    Plugin.Log.LogWarning($"[SBG-AP] Could not send the DeathLink: {exception.Message}");
                }
            });
        }

        /// <summary>
        /// This player's own slot name, as DeathLink identifies senders. Empty before the first login.
        /// </summary>
        internal string OwnSlotName => ownSlotName ?? string.Empty;

        // Callers hold checkLock.
        private void SavePendingLocations()
        {
            save.PendingLocations = pendingLocations.ToList();
            PersistSave();
        }

        private void PersistSave()
        {
            try
            {
                store.Save(save);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError($"[SBG-AP] Could not write the save file for slot {save.Slot}. Progress is still on the "
                    + $"server. Cause: {exception.Message}");
            }
        }

        private void ConnectAndLogin(string server, string slotName, string password)
        {
            try
            {
                ArchipelagoSession newSession = ArchipelagoSessionFactory.CreateSession(server);
                newSession.Socket.SocketClosed += OnSocketClosed;

                LoginResult result = newSession.TryConnectAndLogin(
                    GAME_NAME,
                    slotName,
                    ItemsHandlingFlags.AllItems,
                    tags: new[] { "AP" },
                    password: string.IsNullOrEmpty(password) ? null : password,
                    requestSlotData: true);

                if (result is LoginSuccessful success)
                {
                    OnLoginSucceeded(newSession, slotName, success);
                    return;
                }

                var failure = (LoginFailure)result;
                Fail($"Login refused: {string.Join("; ", failure.Errors)}");
            }
            catch (Exception exception)
            {
                Fail($"Could not connect to {server}: {exception.Message}");
            }
        }

        private void OnLoginSucceeded(ArchipelagoSession newSession, string slotName, LoginSuccessful success)
        {
            SlotSettings settings;
            try
            {
                settings = SlotSettings.Parse(success.SlotData);
            }
            catch (InvalidOperationException exception)
            {
                RejectLogin(newSession, exception.Message);
                return;
            }

            string versionProblem = WorldVersionCheck.Check(settings.WorldVersion);
            if (versionProblem != null)
            {
                RejectLogin(newSession, versionProblem);
                return;
            }

            string seed = newSession.RoomState.Seed;
            ApSave existing = store.Load(seed, slotName);
            ApSave loaded = existing ?? new ApSave { Seed = seed, Slot = slotName };
            loaded.SlotData = new Dictionary<string, object>(success.SlotData);
            // A teammate joining a co-op game in progress should not get every old trap and filler at once.
            skipBacklogEffects = LateJoinPolicy.ShouldSkipBacklog(existing != null, newSession.Locations.AllLocationsChecked.Count);
            if (skipBacklogEffects)
            {
                Plugin.Log.LogInfo("[SBG-AP] Joining a game already in progress: items received so far will unlock things but not fire their one-off effects.");
            }

            lock (checkLock)
            {
                inFlightLocations.Clear();
            }

            ownSlotName = slotName;
            lock (itemLock)
            {
                // Unlocks are rebuilt from the full list the server is about to replay, so reconnecting is safe.
                Unlocks = new UnlockState();
                receivedItemNames.Clear();
                itemPosition = 0;
                save = loaded;
                Settings = settings;
            }

            ResetForSave(loaded, new HashSet<long>(newSession.Locations.AllLocationsChecked));
            session = newSession;
            State = ApConnectionState.Connected;
            StatusDetail = $"Connected as slot {success.Slot} ({slotName}), apworld {settings.WorldVersion}, "
                + $"score needed: {settings.ScoreNeeded}.";
            Plugin.Log.LogInfo($"[SBG-AP] {StatusDetail}");
            Plugin.Log.LogInfo("[SBG-AP] Co-op: everyone in the same lobby should connect to this same slot.");

            newSession.MessageLog.OnMessageReceived += OnLogMessage;
            EnableDeathLinkIfRequested(newSession, settings);

            // Subscribe first, then drain what already arrived, so no item falls between the two.
            newSession.Items.ItemReceived += OnItemReceived;
            ProcessReceivedItems(newSession.Items);
            skipBacklogEffects = false;
            // The seed may have changed even if no items arrived, so always let listeners re-read the state.
            UnlocksChanged?.Invoke();

            lock (checkLock)
            {
                PersistSave();
            }

            FlushPendingLocations();
            SendGoalIfMet();
        }

        private void EnableDeathLinkIfRequested(ArchipelagoSession newSession, SlotSettings settings)
        {
            if (!settings.DeathLink)
            {
                deathLinkService = null;
                return;
            }

            deathLinkService = newSession.CreateDeathLinkService();
            deathLinkService.OnDeathLinkReceived += link => DeathLinkReceived?.Invoke(link.Source, link.Cause);
            deathLinkService.EnableDeathLink();
            Plugin.Log.LogInfo("[SBG-AP] DeathLink is on for this seed.");
        }

        // Only the player's own finds that belong to someone else matter here; items for the player are announced
        // from the received-items list, which also covers items collected while the game was closed.
        private void OnLogMessage(LogMessage message)
        {
            // A hint is a kind of item message, so it is checked first: it must not be announced as "sent to".
            if (message is HintItemSendLogMessage hint)
            {
                if (hint.IsRelatedToActivePlayer)
                {
                    ServerReply?.Invoke(hint.ToString(), true);
                }

                return;
            }

            if (message is CommandResultLogMessage reply)
            {
                ServerReply?.Invoke(reply.ToString(), false);
                return;
            }

            if (message is ItemSendLogMessage sent && sent.IsSenderTheActivePlayer && !sent.IsReceiverTheActivePlayer)
            {
                ItemSentToOtherPlayer?.Invoke(sent.Item.ItemName, sent.Receiver.Name);
            }
        }

        /// <summary>
        /// Sends a chat line or command (such as "!hint Angle 45") to the Archipelago server.
        /// </summary>
        /// <param name="text">The line, exactly as the server should read it.</param>
        /// <returns>False when not connected, so nothing was sent.</returns>
        internal bool Say(string text)
        {
            ArchipelagoSession activeSession = session;
            if (activeSession == null || State != ApConnectionState.Connected)
            {
                return false;
            }

            Task.Run(() =>
            {
                try
                {
                    activeSession.Say(text);
                }
                catch (Exception exception)
                {
                    Plugin.Log.LogWarning($"[SBG-AP] Could not send '{text}': {exception.Message}");
                }
            });
            return true;
        }

        // Rebuilds the in-memory check queue from a save, skipping checks the server already has.
        private void ResetForSave(ApSave target, HashSet<long> checkedOnServer)
        {
            lock (checkLock)
            {
                reportedLocations.Clear();
                pendingLocations.Clear();
                if (checkedOnServer != null)
                {
                    reportedLocations.UnionWith(checkedOnServer);
                }

                foreach (long id in target.PendingLocations.Where(id => checkedOnServer == null || !checkedOnServer.Contains(id)))
                {
                    if (reportedLocations.Add(id))
                    {
                        pendingLocations.Add(id);
                    }
                }

                target.PendingLocations = pendingLocations.ToList();
            }
        }

        private void RejectLogin(ArchipelagoSession rejectedSession, string message)
        {
            try
            {
                rejectedSession.Socket.DisconnectAsync();
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Error while closing the rejected session: {exception.Message}");
            }

            Fail(message);
        }

        private void Fail(string message)
        {
            session = null;
            State = ApConnectionState.Disconnected;
            StatusDetail = message;
            Plugin.Log.LogError($"[SBG-AP] {message}");
        }

        private void OnItemReceived(ReceivedItemsHelper helper)
        {
            ProcessReceivedItems(helper);
        }

        // Runs on a network thread; BepInEx's logger is thread safe, game objects are not touched here.
        private void ProcessReceivedItems(IReceivedItemsHelper helper)
        {
            var newItems = new List<(string Name, ItemKind Kind, string From)>();
            bool anyReceived = false;
            lock (itemLock)
            {
                while (helper.Any())
                {
                    ItemInfo item = helper.DequeueItem();
                    anyReceived = true;
                    itemPosition++;
                    ItemKind kind = Unlocks.Apply(item.ItemName);
                    receivedItemNames.Add(item.ItemName);

                    if (kind == ItemKind.Unknown)
                    {
                        Plugin.Log.LogWarning($"[SBG-AP] Item #{itemPosition} '{item.ItemName}' is not recognised by this mod.");
                    }

                    if (itemPosition > save.ProcessedItemCount)
                    {
                        save.ProcessedItemCount = itemPosition;
                        if (!skipBacklogEffects)
                        {
                            newItems.Add((item.ItemName, kind, item.Player.ToString()));
                        }
                    }
                }

                if (newItems.Count > 0 || skipBacklogEffects)
                {
                    save.ReceivedItems = receivedItemNames.ToList();
                    lock (checkLock)
                    {
                        PersistSave();
                    }
                }
            }

            foreach ((string name, ItemKind kind, string from) in newItems)
            {
                Plugin.Log.LogInfo($"[SBG-AP] New item: {name} ({kind}) from {from}");
                NewItemReceived?.Invoke(name, kind, from);
            }

            if (newItems.Count > 0)
            {
                NewItemsReceived?.Invoke(newItems.Select(item => new ReceivedItem(item.Name, item.Kind, item.From)).ToList());
            }

            if (anyReceived)
            {
                UnlocksChanged?.Invoke();
            }
        }

        private void OnSocketClosed(string reason)
        {
            // Only an unexpected drop of a live connection matters. Closing during login is reported by the login
            // itself, and a deliberate disconnect has already set the state.
            if (State != ApConnectionState.Connected)
            {
                return;
            }

            session = null;
            State = ApConnectionState.Disconnected;
            StatusDetail = $"Connection closed: {reason}";
            Plugin.Log.LogWarning($"[SBG-AP] {StatusDetail}");
        }
    }
}
