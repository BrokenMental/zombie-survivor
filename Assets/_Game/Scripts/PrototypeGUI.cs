using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Shared logical coordinates keep prototype controls readable on high-density phones.
    public readonly struct PrototypeGUI : IDisposable
    {
        private readonly Matrix4x4 previous;
        private static GUIStyle heading;
        private static GUIStyle caption;
        private static GUIStyle action;
        internal static readonly Color Accent = new Color(.98f, .70f, .39f);
        private static readonly Color PanelColor = new Color(.055f, .09f, .105f, .94f);
        private static readonly Color Edge = new Color(.35f, .54f, .54f, .88f);
        private static Rect Safe => Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
        private static float Scale => Mathf.Min(Safe.width / 480f, Safe.height / 360f);
        public static float Width => Safe.width / Scale;
        public static float Height => Safe.height / Scale;
        public static Rect SwitchButton => new Rect(Width - 132, Height - 94, 116, 64);
        public static Rect RollButton => new Rect(Width - 132, Height - 170, 116, 64);
        public static Rect SprintButton => new Rect(Width - 236, Height - 170, 92, 64);
        public static Rect JumpButton => new Rect(Width - 132, Height - 246, 116, 64);
        public static Rect SettingsButton => new Rect(Width - 112, 16, 96, 35);
        internal static bool CompactMiniMap => Height < 440f;
        public static Rect MiniMap => CompactMiniMap
            ? new Rect(Width - 128, 57, 112, 52)
            : new Rect(Width - 120, 61, 104, 126);
        public static Rect MapCloseButton => new Rect(Width * .5f - 82, (Height + FullMapSize) * .5f + 14, 164, 38);
        public static float FullMapSize => Mathf.Min(Width - 48f, Height - 118f);
        public PrototypeGUI(bool apply = true)
        {
            previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Safe.x, Screen.height - Safe.yMax, 0), Quaternion.identity, new Vector3(Scale, Scale, 1));
        }
        public static Vector2 FromScreen(Vector2 point) => new Vector2((point.x - Safe.x) / Scale, (Safe.yMax - point.y) / Scale);
        public void Dispose() => GUI.matrix = previous;

        internal static GUIStyle Heading => heading ??= MakeStyle(18, FontStyle.Bold, new Color(.95f, .95f, .87f));
        internal static GUIStyle Caption => caption ??= MakeStyle(13, FontStyle.Normal, new Color(.72f, .83f, .81f));
        private static GUIStyle Action => action ??= MakeStyle(15, FontStyle.Bold, new Color(.95f, .95f, .87f), TextAnchor.MiddleCenter);

        private static GUIStyle MakeStyle(int size, FontStyle weight, Color tint, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, alignment = align };
            style.normal.textColor = style.hover.textColor = style.active.textColor = tint;
            return style;
        }

        internal static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        internal static void Panel(Rect rect, bool accent = false)
        {
            Fill(rect, PanelColor);
            Fill(new Rect(rect.x, rect.y, rect.width, 1), Edge);
            Fill(new Rect(rect.x, rect.y, 3, rect.height), accent ? Accent : Edge);
        }

        internal static bool Button(Rect rect, string text, bool accent = false)
        {
            Panel(rect, accent || rect.Contains(Event.current.mousePosition));
            return GUI.Button(rect, text, Action);
        }

        internal static void Control(Rect rect, string text, bool accent = false)
        {
            Panel(rect, accent);
            GUI.Label(rect, text, Action);
        }
    }
}
