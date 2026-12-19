using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Shared logical coordinates keep prototype controls readable on high-density phones.
    public readonly struct PrototypeGUI : IDisposable
    {
        private readonly Matrix4x4 previous;
        private static GUIStyle heading;
        private static GUIStyle smallHeading;
        private static GUIStyle caption;
        private static GUIStyle hudDetail;
        private static GUIStyle hudAction;
        private static GUIStyle hudLongAction;
        private static GUIStyle hudStatus;
        private static readonly GUIContent HudContent = new GUIContent();
        private static GUIStyle selectedAction;
        private static GUIStyle action;
        private static GUIStyle compactAction;
        private static GUIStyle shortcutStyle;
        private static GUIStyle indicatorBadge;
        private static GUIStyle tooltip;
        private static Font koreanFont;
        internal const string EnterKeyLabel = "엔터";
        internal const string EscapeKeyLabel = "esc";
        internal const string ControlKeyLabel = "컨트롤";
        internal const string ShiftKeyLabel = "시프트";
        internal const string SpaceKeyLabel = "스페이스바";
        internal static readonly Color Backdrop = new Color(.027f, .043f, .067f, .36f);
        internal static readonly Color Accent = new Color(.35f, .89f, .81f);
        private static readonly Color Surface = new Color(.043f, .070f, .105f, .62f);
        private static readonly Color ControlSurface = new Color(.064f, .108f, .150f, .22f);
        private static readonly Color ActiveSurface = new Color(.060f, .183f, .200f, .31f);
        private static readonly Color Border = new Color(.36f, .47f, .55f, .44f);
        private static readonly Color AccentBorder = new Color(Accent.r, Accent.g, Accent.b, .58f);
        private static readonly Color TextColor = new Color(.94f, .97f, 1f);
        private static Rect Safe => Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
        private static float Scale => Mathf.Min(Safe.width / 480f, Safe.height / 360f);
        public static float Width => Safe.width / Scale;
        public static float Height => Safe.height / Scale;
        public static Rect SwitchButton => new Rect(Width - 132, Height - 68, 116, 52);
        public static Rect RollButton => ActionButton(0);
        public static Rect SprintButton => ActionButton(1);
        public static Rect JumpButton => ActionButton(2);
        public static Rect CrouchButton => ActionButton(3);
        public static Rect PickupButton => BottomInteraction(1);
        public static Rect InteractionButton => BottomInteraction(0);
        public static bool SingleRowControls => !Application.isMobilePlatform && Width >= 620f;
        private static Rect BottomInteraction(int fromRight)
        {
            float right = SingleRowControls ? CrouchButton.xMin : SwitchButton.xMin;
            float x = right - 112f * (fromRight + 1);
            if (!SingleRowControls && !Application.isMobilePlatform && fromRight == 1)
                x = Mathf.Min(x, Width * .5f - 146f);
            return new Rect(x, SwitchButton.yMax - 44f, 104f, 44f);
        }

        private static Rect ActionButton(int fromRight)
        {
            Rect weapon = SwitchButton;
            if (SingleRowControls)
                return new Rect(weapon.xMin - 52f * (fromRight + 1), weapon.yMax - 44f, 48f, 44f);
            return new Rect(weapon.xMax - 52f - fromRight * 56f, weapon.y - 50f, 52f, 42f);
        }
        private static float UtilityBottom => SingleRowControls ? SwitchButton.yMin : RollButton.yMin;
        public static Rect SettingsButton => new Rect(StatusPanel.xMax - 48f, StatusPanel.y, 48f, StatusPanel.height);
        public static Rect InventoryButton => new Rect(SettingsButton.xMin - 52f, StatusPanel.y, 48f, StatusPanel.height);
        public static Rect FlashlightButton => new Rect(Width - 112f, UtilityBottom - 46f, 96f, 38f);
        public static Rect FlashlightMountButton => new Rect(Width - 100f, FlashlightButton.yMin - 36f, 84f, 32f);
        public static Rect FlashlightStrengthButton => new Rect(Width - 188f, FlashlightButton.yMin - 36f, 84f, 32f);
        public static Rect DecoyButton => new Rect(Width - 200f, UtilityBottom - 46f, 84f, 38f);
        public static Rect StatusPanel => new Rect(16, 10, Width - 32, 34);
        public static Rect StatusClock => new Rect(InventoryButton.xMin - 36f, StatusPanel.y, 32f, StatusPanel.height);
        public static Rect SkyTimeline => Rect.MinMaxRect(StatusPanel.x + 237f, StatusPanel.y,
            StatusClock.xMin - 5f, StatusPanel.yMax);
        public static float SkyMarkerX(float elapsed)
        {
            Rect timeline = SkyTimeline;
            return Mathf.Lerp(timeline.xMin, timeline.xMax - 35f, elapsed / EncounterSession.SurvivalDuration);
        }
        internal static bool CompactMiniMap => Height < 460f;
        public static float MiniMapSize => CompactMiniMap ? 94f : 128f;
        public static Rect MiniMap => new Rect(StatusPanel.x, StatusPanel.yMax + 6f, MiniMapSize + 8f, MiniMapSize + 8f);
        public static Rect MapCloseButton => new Rect(Width * .5f - 82, (Height + FullMapSize) * .5f + 7, 164, 32);
        public static float FullMapSize => Mathf.Min(Width - 24f, Height - 96f);
        public PrototypeGUI(bool apply = true)
        {
            previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Safe.x, Screen.height - Safe.yMax, 0), Quaternion.identity, new Vector3(Scale, Scale, 1));
        }
        public static Vector2 FromScreen(Vector2 point) => new Vector2((point.x - Safe.x) / Scale, (Safe.yMax - point.y) / Scale);
        public void Dispose() => GUI.matrix = previous;

        internal static GUIStyle Heading => heading ??= MakeStyle(18, FontStyle.Bold, TextColor);
        internal static GUIStyle SmallHeading => smallHeading ??= MakeStyle(14, FontStyle.Bold, TextColor);
        internal static GUIStyle Caption => caption ??= MakeStyle(12, FontStyle.Normal, new Color(.70f, .77f, .83f));
        internal static GUIStyle HudDetail => hudDetail ??= HudStyle(9, FontStyle.Normal, TextColor, TextAnchor.MiddleLeft);

        private static GUIStyle HudStyle(int size, FontStyle weight, Color tint, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var style = MakeStyle(size, weight, tint, align);
            // The skin's label padding otherwise clips both rows in small controls.
            style.padding = new RectOffset();
            return style;
        }
        internal static GUIStyle IndicatorBadge
        {
            get
            {
                if (indicatorBadge != null) return indicatorBadge;
                Color tint = Accent;
                tint.a = .94f;
                indicatorBadge = MakeStyle(8, FontStyle.Bold, tint, TextAnchor.MiddleCenter);
                indicatorBadge.padding = new RectOffset();
                return indicatorBadge;
            }
        }
        private static GUIStyle Action => action ??= HudStyle(13, FontStyle.Bold, TextColor);
        private static GUIStyle SelectedAction => selectedAction ??= HudStyle(13, FontStyle.Bold, Accent);
        private static GUIStyle CompactAction => compactAction ??= HudStyle(8, FontStyle.Bold, TextColor);
        internal static GUIStyle Shortcut => shortcutStyle ??= HudStyle(5, FontStyle.Normal, new Color(.84f, .91f, .95f));

        private static GUIStyle MakeStyle(int size, FontStyle weight, Color tint, TextAnchor align = TextAnchor.MiddleLeft,
            bool wordWrap = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = koreanFont ??= Resources.Load<Font>("NanumGothic-Regular"),
                fontSize = size, fontStyle = weight, alignment = align, clipping = TextClipping.Clip, wordWrap = wordWrap
            };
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
            DrawSurface(rect, Surface, accent ? AccentBorder : Border);
        }

        internal static void Tooltip(string message, float screenWidth, float bottom)
        {
            tooltip ??= MakeStyle(12, FontStyle.Normal, TextColor, TextAnchor.MiddleCenter, wordWrap: true);
            const float padding = 12f;
            var content = new GUIContent(message);
            float textWidth = Mathf.Min(tooltip.CalcSize(content).x, screenWidth - 2f * (padding + 16f));
            float width = textWidth + 2f * padding;
            float height = Mathf.Max(28f, tooltip.CalcHeight(content, textWidth) + 10f);
            var rect = new Rect((screenWidth - width) * .5f, bottom - height, width, height);
            Panel(rect);
            GUI.Label(new Rect(rect.x + padding, rect.y, textWidth, rect.height), content, tooltip);
        }

        internal static void Segment(Vector2 start, Vector2 end, Color color, float thickness = 1.4f)
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            Vector2 delta = end - start;
            // Position the segment in logical coordinates before applying the screen scale.
            var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            GUI.matrix = matrix * Matrix4x4.TRS(start, rotation, Vector3.one);
            Fill(new Rect(0f, -thickness * .5f, delta.magnitude, thickness), color);
            GUI.matrix = matrix;
        }

        internal static void Choice(Rect rect, string text, bool selected)
        {
            ControlFrame(rect, selected);
            GUI.Label(rect, text, selected ? SelectedAction : Action);
        }

        private static void DrawSurface(Rect rect, Color color, Color frame)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 7f);
            Fill(new Rect(rect.x + 7f, rect.y + 1f, rect.width - 14f, 1f), frame);
        }

        internal static bool Button(Rect rect, string text, bool accent = false, bool compact = false, string shortcut = null)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Control(rect, text, accent || hover, compact, shortcut);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        internal static void Control(Rect rect, string text, bool accent = false, bool compact = false, string shortcut = null)
        {
            ControlFrame(rect, accent);
            ControlLabel(rect, text, compact, shortcut);
        }

        internal static void ControlFrame(Rect rect, bool accent)
        {
            Color frame = accent ? AccentBorder : Border;
            frame.a *= .55f;
            DrawSurface(rect, accent ? ActiveSurface : ControlSurface, frame);
        }

        internal static void HudFrame(Rect rect, bool accent)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color background = accent ? new Color(.04f, .19f, .21f, .83f) : new Color(.04f, .085f, .13f, .76f);
            float radius = Mathf.Min(11f, rect.height * .32f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, background, 0f, radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, accent ? AccentBorder : Border, 1f, radius);
        }

        internal static void HudControl(Rect rect, string text, bool accent = false, string shortcut = null, string status = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            HudFrame(rect, accent);
            hudAction ??= HudStyle(11, FontStyle.Bold, TextColor);
            HudContent.text = text;
            var label = hudAction;
            if (text.Length > 4 && label.CalcSize(HudContent).x > rect.width - 6f)
                label = hudLongAction ??= HudStyle(9, FontStyle.Bold, TextColor);
            if (string.IsNullOrEmpty(shortcut) && string.IsNullOrEmpty(status))
            {
                GUI.Label(rect, HudContent, label);
                return;
            }
            bool showStatus = !string.IsNullOrEmpty(status);
            var detail = showStatus ? (hudStatus ??= HudStyle(9, FontStyle.Normal, new Color(.78f, .90f, .94f))) : Shortcut;
            float height = showStatus ? 12f : 8f;
            float top = rect.center.y - (16f + height) * .5f;
            GUI.Label(new Rect(rect.x, top, rect.width, 16f), HudContent, label);
            GUI.Label(new Rect(rect.x, top + 16f, rect.width, height), showStatus ? status : shortcut, detail);
        }

        internal static void ControlLabel(Rect rect, string text, bool compact, string shortcut)
        {
            GUIStyle label = compact ? CompactAction : Action;
            if (string.IsNullOrEmpty(shortcut))
            {
                GUI.Label(rect, text, label);
                return;
            }
            float nameHeight = Mathf.Ceil(label.lineHeight) + 2f;
            float shortcutHeight = Mathf.Ceil(Shortcut.lineHeight) + 2f;
            float top = rect.center.y - (nameHeight + shortcutHeight) * .5f;
            GUI.Label(new Rect(rect.x, top, rect.width, nameHeight), text, label);
            GUI.Label(new Rect(rect.x, top + nameHeight, rect.width, shortcutHeight), shortcut, Shortcut);
        }
    }
}
