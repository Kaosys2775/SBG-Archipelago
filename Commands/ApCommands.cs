using System.Linq;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

namespace SbgArchipelago.Commands
{
    /// <summary>
    /// Game console commands. The console registers every [CCommand] static method it finds in any loaded
    /// assembly, and a duplicate name breaks the whole console, so every name here is prefixed "ap".
    /// The console splits a command line on spaces, so a password cannot contain a space when typed here;
    /// set such a password in the config file instead.
    /// </summary>
    internal static class ApCommands
    {
        [CCommand("apDumpHoles", "Write every hole (global index, course, name, par) to BepInEx/config/SBG-Archipelago/holes.json", false, false)]
        private static void ApDumpHoles()
        {
            string path = HoleCatalog.Export();
            if (path == null)
            {
                UnityEngine.Debug.Log("[SBG-AP] No holes loaded yet. Open the course menu or enter a hole, then run apDumpHoles again.");
                return;
            }

            UnityEngine.Debug.Log($"[SBG-AP] Wrote {HoleCatalog.ReadHoles().Count} holes to {path}");
        }

        [CCommand("apConnect", "Connect to Archipelago: apConnect [server:port] [slot] [password]. Missing values come from the config file.", false, false)]
        private static void ApConnect(string server = "", string slot = "", string password = "")
        {
            string resolvedServer = string.IsNullOrWhiteSpace(server) ? Plugin.Server.Value : server;
            string resolvedSlot = string.IsNullOrWhiteSpace(slot) ? Plugin.SlotName.Value : slot;
            string resolvedPassword = string.IsNullOrEmpty(password) ? Plugin.Password.Value : password;

            if (string.IsNullOrWhiteSpace(resolvedSlot))
            {
                UnityEngine.Debug.Log("[SBG-AP] No slot name. Use: apConnect <server:port> <slot> [password], or set SlotName in the config file.");
                return;
            }

            Plugin.Client.ConnectAsync(resolvedServer, resolvedSlot, resolvedPassword);
            UnityEngine.Debug.Log($"[SBG-AP] Connecting to {resolvedServer} as {resolvedSlot}. Run apStatus to see the result.");
        }

        [CCommand("apDisconnect", "Disconnect from the Archipelago server.", false, false)]
        private static void ApDisconnect()
        {
            Plugin.Client.Disconnect();
            UnityEngine.Debug.Log("[SBG-AP] Disconnected.");
        }

        [CCommand("apEnforce", "Turn the Archipelago restrictions on or off for this session: apEnforce [on|off]", false, false)]
        private static void ApEnforce(string state = "")
        {
            string argument = state.Trim().ToLowerInvariant();
            if (argument == "on" || argument == "off")
            {
                UnlockGate.SetEnabledForSession(argument == "on");
            }
            else if (argument.Length > 0)
            {
                UnityEngine.Debug.Log("[SBG-AP] Unknown argument. Use: apEnforce on, apEnforce off, or apEnforce to show the state.");
                return;
            }

            // The match setup menu greys out locked holes, so it needs to catch up with the new setting.
            MatchSetupGate.RefreshAll();
            UnityEngine.Debug.Log($"[SBG-AP] Restrictions are {(UnlockGate.IsEnabled ? "ON" : "OFF")} for this session "
                + $"(config default: {(Plugin.EnforceUnlocks.Value ? "on" : "off")})"
                + $"{(Plugin.Client.HasLiveSeed ? string.Empty : ". No seed is connected, so nothing is restricted yet")}.");
        }

        [CCommand("apTracker", "Open or close the in-game tracker (the Overview, Holes and Hints tabs next to Achievements).", false, false)]
        private static void ApTracker()
        {
            Ui.ApTrackerHotkey.Toggle();
        }

        [CCommand("apPower", "Show the power cap and the game's overcharge settings.", false, false)]
        private static void ApPower()
        {
            string cap = UnlockGate.IsActive
                ? $"{UnlockGate.PowerCapPercent}% (shots scaled by {UnlockGate.PowerCapFraction:0.00})"
                : $"NOT applied: seed connected = {Plugin.Client.HasLiveSeed}, restrictions on = {UnlockGate.IsEnabled}";
            UnityEngine.Debug.Log($"[SBG-AP] Power cap: {cap}. Game overcharge: charge can reach "
                + $"{1f + GameManager.GolfSettings.MaxSwingOvercharge:0.###}x of a full bar "
                + $"(MaxSwingOvercharge = {GameManager.GolfSettings.MaxSwingOvercharge:0.###}). "
                + $"Swing Power rule as read by gameplay: {MatchSetupRules.GetValue(MatchSetupRules.Rule.SwingPower):0.###}.");
        }

        [CCommand("apTest", "Play-test a hole with fixed aiming and power: apTest <angles|free> [powerCap], e.g. apTest 0,60 20. apTest off ends it.", false, false)]
        private static void ApTest(string angles = "", string powerCap = "100")
        {
            string argument = angles.Trim().ToLowerInvariant();
            if (argument == "off" || argument.Length == 0)
            {
                bool wasTesting = UnlockGate.TestProfile != null;
                UnlockGate.TestProfile = null;
                UnityEngine.Debug.Log(wasTesting
                    ? "[SBG-AP] Test profile off. Your seed's unlocks apply again."
                    : "[SBG-AP] No test profile is set. Use: apTest <angles|free> [powerCap], for example apTest 0,60 20.");
                return;
            }

            if (!int.TryParse(powerCap, out int cap))
            {
                UnityEngine.Debug.Log("[SBG-AP] The power cap must be a whole number from 1 to 100.");
                return;
            }

            if (!TestProfile.TryParse(argument, cap, out TestProfile profile, out string error))
            {
                UnityEngine.Debug.Log($"[SBG-AP] {error}");
                return;
            }

            UnlockGate.TestProfile = profile;
            string warning = UnlockGate.IsActive ? string.Empty : " Warning: no seed is loaded or restrictions are off, so nothing is applied yet.";
            UnityEngine.Debug.Log($"[SBG-AP] Testing with {profile.Describe()}. Play the hole, then run apTestResult pass or fail.{warning}");
        }

        [CCommand("apTestResult", "Record the play-test of the current hole: apTestResult <pass|fail> [note]", false, false)]
        private static void ApTestResult(string result = "", string note = "")
        {
            string argument = result.Trim().ToLowerInvariant();
            if (argument != "pass" && argument != "fail")
            {
                UnityEngine.Debug.Log("[SBG-AP] Use: apTestResult pass [note] or apTestResult fail [note].");
                return;
            }

            if (UnlockGate.TestProfile == null)
            {
                UnityEngine.Debug.Log("[SBG-AP] No test profile is set. Run apTest <angles|free> [powerCap] first.");
                return;
            }

            int hole = CourseManager.CurrentHoleGlobalIndex;
            if (hole < 0 || SingletonBehaviour<DrivingRangeManager>.HasInstance)
            {
                UnityEngine.Debug.Log("[SBG-AP] Run this while you are in a real hole (not the driving range or a menu).");
                return;
            }

            string path = HoleTestLog.Append(hole, UnlockGate.TestProfile, argument == "pass", note);
            UnityEngine.Debug.Log($"[SBG-AP] Recorded hole {hole}: {argument} with {UnlockGate.TestProfile.Describe()}. File: {path}");
        }

        [CCommand("apEffect", "Fire a trap or buff on yourself to try it, during a hole: apEffect <name>, e.g. apEffect inversecontrols. apEffect alone lists them.", false, false)]
        private static void ApEffect(string name = "")
        {
            string wanted = name.Replace(" ", string.Empty).ToLowerInvariant();
            var kinds = (TrapKind[])System.Enum.GetValues(typeof(TrapKind));
            foreach (TrapKind kind in kinds)
            {
                if (TrapKinds.DisplayName(kind).Replace(" ", string.Empty).ToLowerInvariant() == wanted)
                {
                    Traps.TrapRunner.Enqueue(kind, "the console");
                    UnityEngine.Debug.Log($"[SBG-AP] Queued {TrapKinds.DisplayName(kind)}. It fires while you are playing a hole.");
                    return;
                }
            }

            string known = string.Join(", ", System.Linq.Enumerable.Select(kinds, kind => TrapKinds.DisplayName(kind).Replace(" ", string.Empty).ToLowerInvariant()));
            UnityEngine.Debug.Log($"[SBG-AP] Unknown effect '{name}'. Use one of: {known}");
        }

        [CCommand("apHint", "Ask Archipelago where an item is: apHint power | angle 45 | free aim | dive | jump | hole cove | box airhorn", false, false)]
        private static void ApHint(string a = "", string b = "", string c = "", string d = "", string e = "")
        {
            // The console splits on spaces, so the words are put back together.
            string words = string.Join(" ", new[] { a, b, c, d, e }.Where(word => !string.IsNullOrEmpty(word)));
            if (words.Length == 0)
            {
                UnityEngine.Debug.Log($"[SBG-AP] {ChatCommand.HINT_USAGE}");
                return;
            }

            if (!ChatCommands.TryHandle("!hint " + words))
            {
                UnityEngine.Debug.Log("[SBG-AP] No seed is loaded, so there is nothing to hint about. Use apConnect first.");
            }
        }

        [CCommand("apStatus", "Show the Archipelago connection status.", false, false)]
        private static void ApStatus()
        {
            UnityEngine.Debug.Log($"[SBG-AP] {Plugin.Client.DescribeStatus()}");
        }
    }
}
