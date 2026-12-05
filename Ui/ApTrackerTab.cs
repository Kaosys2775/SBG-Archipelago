using System;
using System.Collections.Generic;
using System.Linq;

using HarmonyLib;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

using SbgArchipelago.Ap;
using SbgArchipelago.Core;

namespace SbgArchipelago.Ui
{
    /// <summary>
    /// The Archipelago tracker inside the game's own Achievements menu. The menu gets a row of tabs, copied from the game's
    /// own tab strip: Achievements (the menu as it was), then Overview, Holes and Hints. The tracker's rows are made from the
    /// menu's own entry template, so they look like the game's. What the rows say comes from <see cref="TrackerModel"/>.
    /// </summary>
    internal static class ApTrackerTab
    {
        private const string TAB_OBJECT_NAME = "ApTrackerTab";
        private const string TITLE_TAB_NAME = "Tab";
        private const string HEADER_FORMAT = "<b>{0}</b>";
        private const float TAB_GAP = 16f;
        private const float SELECTED_TILT_DEGREES = 2f;
        private const float FALLBACK_TAB_HEIGHT_FRACTION = 0.055f;

        // Index 0 is the achievements themselves; the others are the tracker's pages, in order.
        private static readonly string[] TabLabels = { "Achievements", "Overview", "Holes", "Hints" };
        private static readonly TrackerView[] Pages = { TrackerView.Overview, TrackerView.Holes, TrackerView.Hints };

        private sealed class MenuState
        {
            // The selectable tabs, copied from the game's own tab strip. Empty when the game has no strip to copy yet.
            internal readonly List<Button> Tabs = new List<Button>();
            internal Color SelectedColor;
            internal Color UnselectedColor;

            // Used only when there is no tab strip to copy: a copy of the Back button that opens the overview.
            internal GameObject FallbackButton;
            internal TextMeshProUGUI Label;
            internal Text LegacyLabel;

            internal readonly List<GameObject> Rows = new List<GameObject>();

            // The page showing, or null while the menu shows the achievements.
            internal TrackerView? Current;
            internal TrackerView LastPage = TrackerView.Overview;

            internal bool HasTabStrip => Tabs.Count > 0;

            internal void SetLabel(string text)
            {
                if (Label != null)
                {
                    Label.text = text;
                }

                if (LegacyLabel != null)
                {
                    LegacyLabel.text = text;
                }
            }
        }

        private static readonly Dictionary<AchievementMenu, MenuState> States = new Dictionary<AchievementMenu, MenuState>();

        /// <summary>
        /// True while the menu is showing the tracker, so the game does not redraw the achievements over it.
        /// </summary>
        internal static bool IsShowing(AchievementMenu menu)
        {
            return menu != null && States.TryGetValue(menu, out MenuState state) && state.Current.HasValue;
        }

        /// <summary>
        /// Adds the tabs to a menu, once. A failure only costs the tabs, never the menu.
        /// </summary>
        internal static void Attach(AchievementMenu menu)
        {
            try
            {
                if (menu == null || States.ContainsKey(menu))
                {
                    return;
                }

                States[menu] = CreateTabs(menu);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Could not add the Archipelago tabs to the achievements menu: {exception}");
                LogHierarchy(menu);
            }
        }

        /// <summary>
        /// Forgets a menu that was destroyed.
        /// </summary>
        internal static void Forget(AchievementMenu menu)
        {
            States.Remove(menu);
        }

        /// <summary>
        /// Rebuilds the page that is showing, after an unlock, check or hint changed.
        /// </summary>
        internal static void RefreshAll()
        {
            foreach (AchievementMenu menu in States.Keys.Where(candidate => candidate != null && IsShowing(candidate)).ToList())
            {
                Show(menu, States[menu].Current);
            }
        }

        /// <summary>
        /// Finds the game's achievements menu, which is inactive until the player opens it.
        /// </summary>
        internal static AchievementMenu FindMenu()
        {
            return Resources.FindObjectsOfTypeAll<AchievementMenu>().FirstOrDefault(menu => menu.gameObject.scene.IsValid());
        }

        /// <summary>
        /// Opens the tracker on the page last used (the overview the first time), or goes back to the achievements.
        /// </summary>
        internal static void Show(AchievementMenu menu, bool showTracker)
        {
            if (menu == null || !States.TryGetValue(menu, out MenuState state))
            {
                return;
            }

            Show(menu, showTracker ? state.LastPage : (TrackerView?)null);
        }

        /// <summary>
        /// Switches a menu to one tracker page, or back to the achievements when the page is null. The menu must be open.
        /// </summary>
        internal static void Show(AchievementMenu menu, TrackerView? page)
        {
            if (menu == null || !States.TryGetValue(menu, out MenuState state))
            {
                return;
            }

            if (page.HasValue && !state.HasTabStrip)
            {
                TryUpgradeToTabStrip(menu, state);
            }

            ClearRows(state);
            state.Current = page;
            if (page.HasValue)
            {
                state.LastPage = page.Value;
            }

            ShowSelectedTab(state, page);
            if (page.HasValue)
            {
                foreach (AchievementEntryUi entry in menu.achievementEntries.Values)
                {
                    entry.gameObject.SetActive(false);
                }

                BuildRows(menu, state, page.Value);
                return;
            }

            menu.UpdateAchievements();
        }

        /// <summary>
        /// Puts the menu back on the achievements, so it opens there next time.
        /// </summary>
        internal static void ResetView(AchievementMenu menu)
        {
            if (IsShowing(menu))
            {
                Show(menu, (TrackerView?)null);
            }
        }

        internal static bool IsTrackerOpen()
        {
            AchievementMenu menu = FindMenu();
            return menu != null && menu.gameObject.activeInHierarchy && IsShowing(menu);
        }

        // Writes what the menu is made of to the log, so tabs that cannot be built can be fixed from the log alone.
        private static void LogHierarchy(AchievementMenu menu)
        {
            try
            {
                Plugin.Log.LogInfo($"[SBG-AP] Achievements menu: exit button = {(menu.exitMenuButton == null ? "null" : menu.exitMenuButton.name)}, "
                    + $"root = {(menu.root == null ? "null" : menu.root.name)}, template = {(menu.template == null ? "null" : menu.template.name)}.");
                Transform start = menu.exitMenuButton != null ? menu.exitMenuButton.transform : menu.transform;
                foreach (Transform child in start.GetComponentsInChildren<Transform>(true))
                {
                    string components = string.Join(", ", child.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
                    Plugin.Log.LogInfo($"[SBG-AP]   {child.name}: {components}");
                }
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"[SBG-AP] Could not list the achievements menu: {exception.Message}");
            }
        }

        private static MenuState CreateTabs(AchievementMenu menu)
        {
            if (menu.exitMenuButton == null)
            {
                throw new InvalidOperationException("the menu has no exit button to copy");
            }

            var state = new MenuState();
            if (!TryBuildTabStrip(menu, state))
            {
                BuildFallbackButton(menu, state);
            }

            return state;
        }

        // The game's own tabs (Lobby, Courses, Rules in the match setup) are a MenuTabs strip. Copying one of its buttons
        // gives tabs that look and sound the same, with the same highlight when selected.
        private static MenuTabs FindTabTemplate()
        {
            return Resources.FindObjectsOfTypeAll<MenuTabs>().FirstOrDefault(
                strip => strip.gameObject.scene.IsValid() && strip.tabButtons != null && strip.tabButtons.Length > 0 && strip.tabButtons[0] != null);
        }

        private static bool TryBuildTabStrip(AchievementMenu menu, MenuState state)
        {
            MenuTabs template = FindTabTemplate();
            if (template == null)
            {
                Plugin.Log.LogInfo("[SBG-AP] No tab strip found in the scene to copy; using a plain button for the Archipelago tracker for now.");
                return false;
            }

            Button source = template.tabButtons[0];
            for (int index = 0; index < TabLabels.Length; index++)
            {
                int tabIndex = index;
                Action onClick = () => Show(menu, tabIndex == 0 ? (TrackerView?)null : Pages[tabIndex - 1]);
                state.Tabs.Add(CloneTab(source, menu.transform, "ApTab" + TabLabels[index], TabLabels[index], onClick));
            }

            state.SelectedColor = template.textSelectionColor;
            Color[] colors = template.textColors;
            state.UnselectedColor = colors != null && colors.Length > 0 ? colors[colors.Length > 1 ? 1 : 0] : Color.white;
            PlaceTabStrip(menu, state);
            ShowSelectedTab(state, state.Current);
            Plugin.Log.LogInfo("[SBG-AP] Added the Achievements, Overview, Holes and Hints tabs to the achievements menu.");
            return true;
        }

        private static Button CloneTab(Button source, Transform parent, string objectName, string label, Action onClick)
        {
            GameObject clone = UnityEngine.Object.Instantiate(source.gameObject, parent);
            clone.name = objectName;
            RemoveLocalization(clone);
            var button = clone.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => onClick());
            TMP_Text text = clone.transform.childCount > 1 ? clone.transform.GetChild(1).GetComponent<TMP_Text>() : null;
            (text ?? clone.GetComponentInChildren<TMP_Text>(true)).text = label;
            return button;
        }

        // A localized label would put the original text back whenever the language changes.
        private static void RemoveLocalization(GameObject root)
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null && behaviour.GetType().Name.Contains("Localize"))
                {
                    UnityEngine.Object.Destroy(behaviour);
                }
            }
        }

        // The menu already has a tab of its own at the top-left of the notepad, drawn just before the notepad. The new tabs
        // take its place and height, share the width of the list, and sit right after it in draw order, so they layer exactly
        // as it does. Without such a tab they go above the top-left of the list. World positions are used so the result does
        // not depend on how the menu is anchored.
        private static void PlaceTabStrip(AchievementMenu menu, MenuState state)
        {
            Image titleTab = FindTitleTab(menu);
            var listCorners = new Vector3[4];
            ListRect(menu).GetWorldCorners(listCorners);
            float availableWidth = listCorners[2].x - listCorners[1].x;

            Vector3 bottomLeft;
            float height;
            float maxWidth;
            Transform parent = menu.transform;
            int siblingIndex = -1;
            if (titleTab != null)
            {
                var corners = new Vector3[4];
                titleTab.rectTransform.GetWorldCorners(corners);
                bottomLeft = corners[0];
                height = corners[2].y - corners[0].y;
                maxWidth = corners[2].x - corners[0].x;
                parent = titleTab.transform.parent;
                siblingIndex = titleTab.transform.GetSiblingIndex();
            }
            else
            {
                height = Screen.height * FALLBACK_TAB_HEIGHT_FRACTION;
                maxWidth = availableWidth;
                bottomLeft = listCorners[1] + new Vector3(0f, TAB_GAP, 0f);
            }

            if (height <= 0f || maxWidth <= 0f)
            {
                throw new InvalidOperationException("the tab row has no size to copy");
            }

            float gap = TAB_GAP * menu.transform.lossyScale.x;
            float width = Mathf.Min(maxWidth, (availableWidth - gap * (state.Tabs.Count - 1)) / state.Tabs.Count);
            float x = bottomLeft.x;
            for (int index = 0; index < state.Tabs.Count; index++)
            {
                var rect = state.Tabs[index].GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.localScale = Vector3.one;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = Vector2.zero;
                rect.sizeDelta = new Vector2(width / rect.lossyScale.x, height / rect.lossyScale.y);
                rect.position = new Vector3(x, bottomLeft.y, bottomLeft.z);
                if (siblingIndex >= 0)
                {
                    rect.SetSiblingIndex(siblingIndex + 1 + index);
                }
                else
                {
                    rect.SetAsLastSibling();
                }

                FitLabel(state.Tabs[index]);
                x += width + gap;
            }

            Plugin.Log.LogInfo($"[SBG-AP] Tabs placed {(titleTab != null ? "on the menu's own tab row" : "above the list")}: "
                + $"{state.Tabs.Count} x {width:0}x{height:0} at {bottomLeft}.");
        }

        private static Image FindTitleTab(AchievementMenu menu)
        {
            return menu.GetComponentsInChildren<Image>(true).FirstOrDefault(
                image => image.name == TITLE_TAB_NAME
                    && !image.transform.IsChildOf(menu.root)
                    && image.GetComponentInParent<Button>() == null);
        }

        private static RectTransform ListRect(AchievementMenu menu)
        {
            ScrollRect scroll = menu.root.GetComponentInParent<ScrollRect>();
            return scroll != null ? scroll.GetComponent<RectTransform>() : (RectTransform)menu.root;
        }

        private static void FitLabel(Button tab)
        {
            foreach (TMP_Text label in tab.GetComponentsInChildren<TMP_Text>(true))
            {
                label.enableAutoSizing = true;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = 1f;
            }
        }

        // Selected tab: highlight shown, label in the selection colour and tilted the other way, as the game's strip does.
        private static void ShowSelectedTab(MenuState state, TrackerView? page)
        {
            if (!state.HasTabStrip)
            {
                state.SetLabel(page.HasValue ? TabLabels[0] : "Archipelago");
                return;
            }

            int selected = page.HasValue ? Array.IndexOf(Pages, page.Value) + 1 : 0;
            for (int index = 0; index < state.Tabs.Count; index++)
            {
                SetTabSelected(state, state.Tabs[index], index == selected);
            }
        }

        private static void SetTabSelected(MenuState state, Button tab, bool isSelected)
        {
            Transform transform = tab.transform;
            if (transform.childCount > 0)
            {
                transform.GetChild(0).gameObject.SetActive(isSelected);
            }

            TMP_Text label = transform.childCount > 1 ? transform.GetChild(1).GetComponent<TMP_Text>() : null;
            if (label != null)
            {
                label.color = isSelected ? state.SelectedColor : state.UnselectedColor;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, isSelected ? SELECTED_TILT_DEGREES : -SELECTED_TILT_DEGREES);
        }

        // With no tab strip to copy, a copy of the Back button next to the Back button does the job.
        private static void BuildFallbackButton(AchievementMenu menu, MenuState state)
        {
            Button exit = menu.exitMenuButton;
            GameObject clone = UnityEngine.Object.Instantiate(exit.gameObject, exit.transform.parent);
            clone.name = TAB_OBJECT_NAME;
            RemoveLocalization(clone);
            var button = clone.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => Show(menu, !IsShowing(menu)));
            state.FallbackButton = clone;
            state.Label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            state.LegacyLabel = clone.GetComponentInChildren<Text>(true);
            state.SetLabel("Archipelago");
            PlaceBeside(exit, clone);
        }

        // Called when the tracker is opened: the game's tab strip may exist by now even if it did not at start-up.
        private static void TryUpgradeToTabStrip(AchievementMenu menu, MenuState state)
        {
            if (FindTabTemplate() == null)
            {
                return;
            }

            if (state.FallbackButton != null)
            {
                UnityEngine.Object.Destroy(state.FallbackButton);
                state.FallbackButton = null;
                state.Label = null;
                state.LegacyLabel = null;
            }

            TryBuildTabStrip(menu, state);
        }

        // In a layout group the new button takes its place by itself; otherwise it goes just to the left of Back.
        private static void PlaceBeside(Button exit, GameObject tab)
        {
            if (exit.transform.parent.GetComponent<LayoutGroup>() != null)
            {
                return;
            }

            var exitRect = exit.GetComponent<RectTransform>();
            var tabRect = tab.GetComponent<RectTransform>();
            tabRect.anchoredPosition = exitRect.anchoredPosition + new Vector2(-(exitRect.rect.width + TAB_GAP), 0f);
        }

        private static void ClearRows(MenuState state)
        {
            foreach (GameObject row in state.Rows)
            {
                if (row != null)
                {
                    UnityEngine.Object.Destroy(row);
                }
            }

            state.Rows.Clear();
        }

        private static void BuildRows(AchievementMenu menu, MenuState state, TrackerView page)
        {
            foreach (TrackerRow row in CollectRows(page))
            {
                AchievementEntryUi entry = UnityEngine.Object.Instantiate(menu.template, menu.root);
                entry.gameObject.SetActive(true);
                Fill(entry, row, menu.settings);
                state.Rows.Add(entry.gameObject);
            }
        }

        private static IReadOnlyList<TrackerRow> CollectRows(TrackerView page)
        {
            ApClient client = Plugin.Client;
            SlotSettings settings = client.Settings;
            if (settings == null)
            {
                return new List<TrackerRow>
                {
                    new TrackerRow(TrackerRowKind.Info, "Not connected", "Use apConnect <address:port> <slot> in the console.", 0, 0),
                };
            }

            return TrackerModel.Build(
                page, settings, client.Unlocks, client.IsLocationChecked, MatchSetupGate.IsHoleUnlocked, client.ReadGoals(), client.Hints);
        }

        private static void Fill(AchievementEntryUi entry, TrackerRow row, AchievementMenuSettings settings)
        {
            if (row.Kind == TrackerRowKind.Progress)
            {
                entry.Initialize(default(AchievementId), row.Title, row.Detail, null, row.IsDone, false, true, row.Current, row.Required, settings);
                entry.icon.enabled = false;
                return;
            }

            entry.title.text = row.Kind == TrackerRowKind.Header ? string.Format(HEADER_FORMAT, row.Title) : row.Title;
            entry.description.text = row.Detail;
            entry.icon.enabled = false;
            entry.progress.enabled = false;
            entry.emblem.enabled = false;
            entry.checkbox.enabled = false;
            entry.progressBar.enabled = false;
            entry.progressBarStripes.enabled = false;
            entry.progressBarBackground.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(AchievementMenu), "Awake")]
    internal static class PatchAchievementMenuAwake
    {
        private static void Postfix(AchievementMenu __instance)
        {
            ApTrackerTab.Attach(__instance);
        }
    }

    // While the tracker is showing, the game must not redraw the achievements underneath it.
    [HarmonyPatch(typeof(AchievementMenu), "UpdateAchievements")]
    internal static class PatchAchievementMenuUpdate
    {
        private static bool Prefix(AchievementMenu __instance)
        {
            return !ApTrackerTab.IsShowing(__instance);
        }
    }

    // Leaving through the menu's own Back button should open on the achievements next time.
    [HarmonyPatch(typeof(AchievementMenu), "ExitMenu")]
    internal static class PatchAchievementMenuExit
    {
        private static void Prefix(AchievementMenu __instance)
        {
            ApTrackerTab.ResetView(__instance);
        }
    }

    [HarmonyPatch(typeof(AchievementMenu), "OnDestroy")]
    internal static class PatchAchievementMenuDestroy
    {
        private static void Postfix(AchievementMenu __instance)
        {
            ApTrackerTab.Forget(__instance);
        }
    }
}
