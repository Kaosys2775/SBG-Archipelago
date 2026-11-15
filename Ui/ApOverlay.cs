using System.Collections.Generic;

using UnityEngine;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ui
{
    /// <summary>
    /// A small, unobtrusive message list at the top of the screen. The game has no free-text notification feed, so
    /// this draws its own with Unity's immediate-mode GUI, which needs no assets.
    /// </summary>
    internal sealed class ApOverlay : MonoBehaviour
    {
        private const float REFERENCE_SCREEN_HEIGHT = 1080f;
        private const float PANEL_WIDTH = 560f;
        private const float TOP_MARGIN = 18f;
        private const float LINE_PADDING = 8f;
        private const float ROW_GAP = 4f;
        private const float FADE_SECONDS = 0.6f;
        private const float DEFAULT_SECONDS = 6f;
        private const float REPEAT_SUPPRESS_SECONDS = 12f;
        private const int FONT_SIZE = 15;
        private const int MAX_VISIBLE = 4;

        private static ApOverlay instance;

        private readonly List<Entry> entries = new List<Entry>();
        private readonly Dictionary<string, float> lastShownByKey = new Dictionary<string, float>();
        private GUIStyle labelStyle;

        private static readonly Color HoleColor = new Color(0.35f, 0.88f, 0.4f);
        private static readonly Color ItemColor = new Color(0.4f, 0.8f, 1f);
        private static readonly Color TrapColor = new Color(1f, 0.38f, 0.38f);
        private static readonly Color SentColor = new Color(0.8f, 0.62f, 1f);
        private static readonly Color GoalColor = new Color(1f, 0.82f, 0.25f);
        private static readonly Color BuffColor = new Color(0.3f, 0.95f, 0.8f);
        private static readonly Color HintColor = new Color(1f, 0.6f, 0.85f);
        private const float ACCENT_WIDTH = 5f;

        private struct Entry
        {
            public FeedTone Tone;
            public string Text;
            public float ExpiresAt;
            public float Seconds;
        }

        private void Awake()
        {
            instance = this;
        }

        /// <summary>
        /// Shows a message. Main thread only; use <see cref="Core.MainThread"/> from other threads.
        /// </summary>
        internal static void Show(string text, FeedTone tone = FeedTone.Info, float seconds = DEFAULT_SECONDS)
        {
            if (instance == null)
            {
                return;
            }

            instance.entries.Add(new Entry { Text = text, Tone = tone, Seconds = seconds, ExpiresAt = Time.unscaledTime + seconds });
            if (instance.entries.Count > MAX_VISIBLE)
            {
                instance.entries.RemoveAt(0);
            }
        }

        /// <summary>
        /// Shows a message unless the same key was shown very recently. Used for conditions that are re-checked
        /// often, like a menu refresh, so the player is not spammed.
        /// </summary>
        internal static void ShowOnce(string key, string text, FeedTone tone = FeedTone.Info, float seconds = DEFAULT_SECONDS)
        {
            if (instance == null)
            {
                return;
            }

            if (instance.lastShownByKey.TryGetValue(key, out float shownAt) && Time.unscaledTime - shownAt < REPEAT_SUPPRESS_SECONDS)
            {
                return;
            }

            instance.lastShownByKey[key] = Time.unscaledTime;
            Show(text, tone, seconds);
        }

        private static Color ColorFor(FeedTone tone)
        {
            switch (tone)
            {
                case FeedTone.Hole:
                    return HoleColor;
                case FeedTone.Item:
                    return ItemColor;
                case FeedTone.Trap:
                    return TrapColor;
                case FeedTone.Sent:
                    return SentColor;
                case FeedTone.Goal:
                    return GoalColor;
                case FeedTone.Buff:
                    return BuffColor;
                case FeedTone.Hint:
                    return HintColor;
                default:
                    return Color.white;
            }
        }

        private void OnGUI()
        {
            entries.RemoveAll(entry => Time.unscaledTime >= entry.ExpiresAt);
            if (entries.Count == 0)
            {
                return;
            }

            labelStyle = labelStyle ?? new GUIStyle(GUI.skin.box)
            {
                fontSize = FONT_SIZE,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                richText = false,
            };

            float scale = Screen.height / REFERENCE_SCREEN_HEIGHT;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float x = (Screen.width / scale - PANEL_WIDTH) / 2f;
            float y = TOP_MARGIN;

            foreach (Entry entry in entries)
            {
                float remaining = entry.ExpiresAt - Time.unscaledTime;
                float alpha = Mathf.Clamp01(remaining / FADE_SECONDS);
                Color tone = ColorFor(entry.Tone);

                var content = new GUIContent(entry.Text);
                float height = labelStyle.CalcHeight(content, PANEL_WIDTH - LINE_PADDING * 2f) + LINE_PADDING * 2f;

                GUI.color = new Color(1f, 1f, 1f, alpha);
                labelStyle.normal.textColor = tone;
                GUI.Box(new Rect(x, y, PANEL_WIDTH, height), content, labelStyle);

                GUI.color = new Color(tone.r, tone.g, tone.b, alpha);
                GUI.DrawTexture(new Rect(x, y, ACCENT_WIDTH, height), Texture2D.whiteTexture);
                y += height + ROW_GAP;
            }

            GUI.color = Color.white;
        }
    }
}
