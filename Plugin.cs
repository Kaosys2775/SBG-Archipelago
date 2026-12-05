using System.Collections.Generic;
using System.IO;

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;
using SbgArchipelago.Traps;
using SbgArchipelago.Ui;

namespace SbgArchipelago
{
    /// <summary>
    /// Archipelago multiworld integration for Super Battle Golf.
    /// </summary>
    [BepInPlugin(GUID, NAME, VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "com.sbg.archipelago";
        public const string NAME = "SBG-Archipelago";
        public const string VERSION = "0.11.0";

        private const string SECTION_CONNECTION = "Connection";
        private const string SECTION_GENERAL = "General";
        private const string DEFAULT_SERVER = "localhost:38281";
        private const string DEFAULT_TRACKER_HOTKEY = "F8";
        // Items from the start inventory are sent by the server rather than a player.
        private const string SERVER_SENDER_NAME = "Server";
        private const int MAX_FEED_LINES_PER_BATCH = 4;
        private const string SAVE_FOLDER = "SBG-Archipelago";
        private const string SAVES_SUBFOLDER = "saves";

        internal static ManualLogSource Log;
        internal static Plugin Instance;
        internal static ApClient Client;
        internal static ConfigEntry<string> Server;
        internal static ConfigEntry<string> SlotName;
        internal static ConfigEntry<string> Password;
        internal static ConfigEntry<bool> EnforceUnlocks;
        internal static ConfigEntry<string> TrackerHotkey;

        private void Awake()
        {
            Log = base.Logger;
            Instance = this;
            Client = new ApClient(new ApSaveStore(Path.Combine(Paths.ConfigPath, SAVE_FOLDER, SAVES_SUBFOLDER)));
            Client.RestoreLastSession();

            Server = Config.Bind(SECTION_CONNECTION, "Server", DEFAULT_SERVER,
                "Archipelago server address and port, for example localhost:38281 or archipelago.gg:38281.");
            SlotName = Config.Bind(SECTION_CONNECTION, "SlotName", "",
                "Your player name exactly as written in your YAML.");
            Password = Config.Bind(SECTION_CONNECTION, "Password", "",
                "Server password. Leave empty if the server has none.");

            EnforceUnlocks = Config.Bind(SECTION_GENERAL, "EnforceUnlocks", true,
                "Restrict the game to what you have unlocked in the loaded Archipelago seed. Turn off to play normally "
                + "while the mod is installed. The console command 'apEnforce on|off' overrides this for the current "
                + "session only and never changes this file.");

            TrackerHotkey = Config.Bind(SECTION_GENERAL, "TrackerHotkey", DEFAULT_TRACKER_HOTKEY,
                "The key that opens the Archipelago tracker (the Archipelago button of the Achievements menu). "
                + "Use a Unity Input System key name such as F8, Tab or Backquote.");

            gameObject.AddComponent<ApOverlay>();
            gameObject.AddComponent<ApTrackerHotkey>();
            // Unlock changes arrive on a network thread, but the menu may only be touched from the main one.
            Client.UnlocksChanged += () => MainThread.Post(MatchSetupGate.RefreshAll);
            Client.UnlocksChanged += () => MainThread.Post(ApTrackerTab.RefreshAll);
            Client.HintsChanged += () => MainThread.Post(ApTrackerTab.RefreshAll);
            Client.NewItemReceived += OnNewItemReceived;
            Client.NewItemsReceived += items => MainThread.Post(() => ShowReceivedItems(items));
            Client.CheckSent += (location, item, receiver, isForSelf) => MainThread.Post(ApTrackerTab.RefreshAll);
            Client.CheckSent += (location, item, receiver, isForSelf) => MainThread.Post(
                () => ApOverlay.Show(FeedText.ForCheck(location, item, receiver, isForSelf), isForSelf ? FeedTone.Info : FeedTone.Sent));
            Client.DeathLinkReceived += (source, cause) => MainThread.Post(() => DeathLinkHandler.OnReceived(source, cause));
            Client.ServerReply += (text, isHint) => MainThread.Post(() => ChatReplies.Show(text, isHint));

            var harmony = new Harmony(GUID);
            harmony.PatchAll();

            Log.LogInfo($"[SBG-AP] {NAME} v{VERSION} loaded.");
        }

        // Shows what just arrived. A big batch (the starting items when you first connect) becomes one line.
        private static void ShowReceivedItems(IReadOnlyList<ReceivedItem> items)
        {
            SlotSettings settings = Client.Settings;
            int powerCap = settings == null ? 0 : Client.Unlocks.PowerCapPercent(settings.StartingPowerCap, settings.PowerCapIncrement);

            var lines = new List<KeyValuePair<string, FeedTone>>();
            foreach (ReceivedItem item in items)
            {
                bool isFromSelf = item.From == Client.OwnSlotName || item.From == SERVER_SENDER_NAME;
                string text = FeedText.ForReceived(item.Kind, item.Name, item.From, isFromSelf, LevelAfter(item.Kind, settings, powerCap));
                if (text != null)
                {
                    lines.Add(new KeyValuePair<string, FeedTone>(text, FeedText.ToneFor(item.Kind)));
                }
            }

            if (lines.Count > MAX_FEED_LINES_PER_BATCH)
            {
                ApOverlay.Show(FeedText.ForBatch(lines.Count), FeedTone.Item);
                return;
            }

            foreach (KeyValuePair<string, FeedTone> line in lines)
            {
                ApOverlay.Show(line.Key, line.Value);
            }
        }

        // The number a progressive item's message shows: the cap, top speed or wind steps reached so far.
        private static int LevelAfter(ItemKind kind, SlotSettings settings, int powerCap)
        {
            if (settings == null)
            {
                return 0;
            }

            switch (kind)
            {
                case ItemKind.PowerCap:
                    return powerCap;
                case ItemKind.PlayerSpeed:
                    return RuleLimits.SpeedCapPercent(Client.Unlocks.PlayerSpeedSteps, settings.PlayerSpeedIncrement, settings.MaxPlayerSpeed);
                case ItemKind.Wind:
                    return Client.Unlocks.WindSteps;
                default:
                    return 0;
            }
        }

        // Runs on a network thread, so anything that touches the game is handed to the main thread.
        private static void OnNewItemReceived(string itemName, ItemKind kind, string sender)
        {
            if (kind == ItemKind.Filler)
            {
                MainThread.Post(() => FillerGrants.Enqueue(itemName));
            }
            else if ((kind == ItemKind.Trap || kind == ItemKind.Buff) && TrapKinds.TryFromItemName(itemName, out TrapKind effect))
            {
                MainThread.Post(() => TrapRunner.Enqueue(effect, sender));
            }
            else if (kind == ItemKind.Trap || kind == ItemKind.Buff)
            {
                Log.LogWarning($"[SBG-AP] '{itemName}' is an effect this mod has nothing for; ignored.");
            }
        }

        private void Update()
        {
            FillerGrants.Tick();
            TrapRunner.Tick();
            MainThread.Drain(exception => Log.LogError($"[SBG-AP] A queued main-thread action failed: {exception}"));
        }

        private void OnDestroy()
        {
            Client?.Disconnect();
        }
    }
}
