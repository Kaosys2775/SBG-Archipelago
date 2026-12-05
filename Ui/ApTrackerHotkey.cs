using System;
using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

namespace SbgArchipelago.Ui
{
    /// <summary>
    /// Opens the Archipelago tracker, on the same tab of the achievements menu the button shows, from a key or the
    /// apTracker console command. In a match it pauses first, as the pause menu is where the achievements menu lives.
    /// </summary>
    internal sealed class ApTrackerHotkey : MonoBehaviour
    {
        private static ApTrackerHotkey instance;

        private void Awake()
        {
            instance = this;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Enum.TryParse(Plugin.TrackerHotkey.Value, true, out Key key) || key == Key.None)
            {
                return;
            }

            if (keyboard[key].wasPressedThisFrame)
            {
                Toggle();
            }
        }

        internal static void Toggle()
        {
            if (instance == null)
            {
                return;
            }

            AchievementMenu menu = ApTrackerTab.FindMenu();
            if (menu != null && ApTrackerTab.IsTrackerOpen())
            {
                menu.gameObject.SetActive(false);
                return;
            }

            instance.StartCoroutine(instance.OpenRoutine());
        }

        // The pause menu needs a frame to build itself before the achievements menu inside it can be switched on.
        private IEnumerator OpenRoutine()
        {
            if (!PauseMenu.IsPaused)
            {
                PauseMenu.Pause();
            }

            yield return null;
            AchievementMenu menu = ApTrackerTab.FindMenu();
            if (menu == null)
            {
                ApOverlay.Show("The achievements menu was not found, so the tracker cannot open.");
                yield break;
            }

            menu.gameObject.SetActive(true);
            yield return null;
            if (!menu.gameObject.activeInHierarchy)
            {
                ApOverlay.Show("Open the pause menu, then Achievements, and press the Archipelago button.");
                yield break;
            }

            ApTrackerTab.Show(menu, true);
        }
    }
}
