using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Shared logical coordinates keep prototype controls readable on high-density phones.
    public readonly struct PrototypeGUI : IDisposable
    {
        private readonly Matrix4x4 previous;
        private readonly Rect previousArea;
        private static Rect drawingArea;
        private static GUIStyle heading;
        private static GUIStyle smallHeading;
        private static GUIStyle caption;
        private static GUIStyle dialogueSpeaker;
        private static GUIStyle dialogueHint;
        private static GUIStyle dialogueSkip;
        private static GUIStyle hudDetail;
        private static GUIStyle objectiveTitle;
        private static GUIStyle objectiveContext;
        private static GUIStyle objectiveTask;
        private static GUIStyle compactTask;
        private static GUIStyle vitalValue;
        private static GUIStyle statusText;
        private static GUIStyle promptText;
        private static GUIStyle pickupText;
        private static GUIStyle clock;
        private static GUIStyle helpKey;
        private static GUIStyle helpAction;
        private static GUIStyle hudAction;
        private static GUIStyle hudLongAction;
        private static GUIStyle interaction;
        private static GUIStyle hudStatus;
        private static readonly GUIContent HudContent = new GUIContent();
        private static GUIStyle selectedAction;
        private static GUIStyle action;
        private static GUIStyle compactAction;
        private static GUIStyle shortcutStyle;
        private static GUIStyle indicatorBadge;
        private static GUIStyle tooltip;
        private static Font koreanFont;
        internal const string EnterKeyLabel = "Enter";
        internal const string EscapeKeyLabel = "Esc";
        internal const string ControlKeyLabel = "Ctrl";
        internal const string ShiftKeyLabel = "Shift";
        internal const string SpaceKeyLabel = "Space";
        internal static readonly Color Backdrop = new Color(.04f, .045f, .05f, .14f);
        internal static readonly Color Accent = new Color(.93f, .94f, .95f);
        private static readonly Color ControlSurface = new Color(.12f, .13f, .14f, .20f);
        private static readonly Color ActiveSurface = new Color(.65f, .67f, .69f, .27f);
        private static readonly Color Border = new Color(.56f, .58f, .60f, .28f);
        private static readonly Color AccentBorder = new Color(Accent.r, Accent.g, Accent.b, .58f);
        private static readonly Color TextColor = new Color(.94f, .97f, 1f);
        private static Rect Safe
        {
            get
            {
                if (drawingArea.width > 0f) return drawingArea;
                Rect area = Screen.safeArea;
                return area.width > 0f ? area : new Rect(0, 0, Screen.width, Screen.height);
            }
        }
        private static float Scale => Mathf.Min(Safe.width / 480f, Safe.height / 360f);
        public static float Width => Safe.width / Scale;
        public static float Height => Safe.height / Scale;
        // The two hit areas share one background. Keep the same anchors across slot changes.
        internal static Rect WeaponPanel => Application.isMobilePlatform
            ? new Rect(Width - 112, Height - 100, 96, 84)
            : new Rect(Width - 92, Height - 94, 76, 60);
        public static Rect SwitchButton => new Rect(WeaponPanel.x, WeaponPanel.y, WeaponPanel.width,
            Application.isMobilePlatform ? 44 : 29);
        internal static Rect SupplyButton => Rect.MinMaxRect(WeaponPanel.x, SwitchButton.yMax, WeaponPanel.xMax, WeaponPanel.yMax);
        public static Rect RollButton => ActionButton(0);
        public static Rect SprintButton => ActionButton(1);
        public static Rect JumpButton => ActionButton(2);
        public static Rect CrouchButton => ActionButton(3);
        public static bool SingleRowControls => !Application.isMobilePlatform;

        private static Rect ActionButton(int fromRight)
        {
            Rect weapon = WeaponPanel;
            if (Application.isMobilePlatform)
                return new Rect(weapon.xMax - 52f - fromRight * 56f, weapon.y - 50f, 52f, 42f);
            float right = weapon.xMin - 4f;
            float top = weapon.yMax - 20f;
            const float width = 28f;
            return new Rect(right - width - fromRight * (width + 4f), top, width, 20f);
        }
        private static float UtilityBottom => RollButton.yMin;
        private static float MenuWidth => Application.isMobilePlatform ? 40f : 28f;
        public static Rect SettingsButton => new Rect(StatusPanel.xMax - MenuWidth, StatusPanel.y, MenuWidth, StatusPanel.height);
        public static Rect InventoryButton => new Rect(SettingsButton.xMin - MenuWidth - 4f, StatusPanel.y, MenuWidth, StatusPanel.height);
        public static Rect FlashlightButton => Application.isMobilePlatform
            ? new Rect(Width - 112f, UtilityBottom - 46f, 96f, 38f)
            : ActionButton(6);
        public static Rect DecoyButton => DecoyArea(true);
        internal static Rect DecoyArea(bool lamp) => Application.isMobilePlatform
            ? new Rect(Width - 200f, UtilityBottom - 46f, 84f, 38f)
            : ActionButton(lamp ? 7 : 4);
        private static Rect AboveUtility(Rect control)
        {
            control.height = Application.isMobilePlatform ? 32f : 20f;
            control.y -= control.height + 4f;
            return control;
        }
        public static Rect FlashlightMountButton => SingleRowControls ? ActionButton(4) : AboveUtility(FlashlightButton);
        public static Rect FlashlightStrengthButton => SingleRowControls ? ActionButton(5) : AboveUtility(DecoyButton);
        public static Rect StatusPanel => new Rect(16, 8, Width - 32, Application.isMobilePlatform ? 26f : 15f);
        internal static Rect VitalsPanel => new Rect(StatusPanel.x, StatusPanel.y,
            Application.isMobilePlatform ? Mathf.Clamp(Width - 226f, 240f, 300f)
                : Mathf.Clamp(Width - 184f, 196f, 224f), StatusPanel.height);
        public static Rect ObjectivePanel => Application.isMobilePlatform
            ? new Rect(Width * .5f - 67f, Height - 192f, 134f, 36f)
            : new Rect(StatusPanel.xMax - 134f, StatusPanel.yMax + 6f, 134f, 36f);
        public static float ShortcutRowHeight => RuntimeOptions.LargeText || Application.isMobilePlatform ? 13f : 11f;
        public static Rect ShortcutPanel(int rows)
        {
            Rect objective = ObjectivePanel;
            return new Rect(objective.x, objective.yMax + 4f, objective.width, 6f + rows * ShortcutRowHeight);
        }
        internal static Rect WeatherPanel
        {
            get
            {
                if (!Application.isMobilePlatform)
                    return new Rect(VitalsPanel.xMax, StatusPanel.y, 82f, StatusPanel.height);
                float left = VitalsPanel.xMax + 4f;
                float right = InventoryButton.xMin - 4f;
                float width = Mathf.Min(106f, right - left);
                return new Rect(right - width, StatusPanel.y, width, StatusPanel.height);
            }
        }
        public static Rect StatusClock => new Rect(WeatherPanel.xMax - 31f, StatusPanel.y, 27f, StatusPanel.height);
        public static Rect SkyTimeline => Rect.MinMaxRect(WeatherPanel.x + 5f, StatusPanel.y,
            StatusClock.xMin - 4f, StatusPanel.yMax);
        private static float SunSize => Application.isMobilePlatform ? 13f : 10f;
        private static float BadgeSize => Application.isMobilePlatform ? 9f : 7f;
        private const float BadgeOverlap = 2f;
        public static float SkyMarkerX(float elapsed)
        {
            Rect timeline = SkyTimeline;
            float end = timeline.xMax - (SunSize + BadgeSize - BadgeOverlap);
            return Mathf.Lerp(timeline.xMin, end, elapsed / EncounterSession.SurvivalDuration);
        }
        public static Rect SkyIconRect(float elapsed) => new Rect(SkyMarkerX(elapsed),
            StatusPanel.center.y - SunSize * .5f, SunSize, SunSize);
        public static Rect WeatherBadgeRect(Rect icon) => new Rect(icon.xMax - BadgeOverlap,
            icon.center.y - BadgeSize * .5f, BadgeSize, BadgeSize);
        internal static bool CompactMiniMap => Height < 460f;
        public static float MiniMapSize => CompactMiniMap ? 68f : 110f;
        public static Rect MiniMap => new Rect(StatusPanel.x, StatusPanel.yMax + 6f, MiniMapSize + 8f, MiniMapSize + 8f);
        public static Rect MapCloseButton => new Rect(Width * .5f - 82, (Height + FullMapSize) * .5f + 7, 164, 32);
        public static float FullMapSize => Mathf.Min(Width - 24f, Height - 96f);
        public PrototypeGUI(bool apply = true)
        {
            previous = GUI.matrix;
            // Match every control to the matrix for this pass. Input outside the pass reads the live area.
            previousArea = drawingArea;
            drawingArea = Safe;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Safe.x, Screen.height - Safe.yMax, 0), Quaternion.identity, new Vector3(Scale, Scale, 1));
        }
        public static Vector2 FromScreen(Vector2 point) => new Vector2((point.x - Safe.x) / Scale, (Safe.yMax - point.y) / Scale);
        public void Dispose()
        {
            drawingArea = previousArea;
            GUI.matrix = previous;
        }

        internal static GUIStyle Heading => heading ??= MakeStyle(18, FontStyle.Bold, TextColor);
        internal static GUIStyle SmallHeading => smallHeading ??= MakeStyle(14, FontStyle.Bold, TextColor);
        internal static GUIStyle Caption => caption ??= MakeStyle(12, FontStyle.Normal, new Color(.77f, .78f, .79f));
        internal static GUIStyle DialogueSpeaker => dialogueSpeaker ??= MakeStyle(10, FontStyle.Bold, TextColor);
        internal static GUIStyle DialogueHint => dialogueHint ??= HudStyle(6, FontStyle.Normal,
            new Color(.81f, .82f, .83f), TextAnchor.MiddleLeft);
        internal static GUIStyle DialogueSkip => dialogueSkip ??= HudStyle(6, FontStyle.Bold, TextColor);
        internal static GUIStyle HudDetail => hudDetail ??= HudStyle(9, FontStyle.Normal, TextColor, TextAnchor.MiddleLeft);
        internal static GUIStyle ObjectiveTitle => objectiveTitle ??= HudStyle(7, FontStyle.Bold, HudPaint.Amber, TextAnchor.MiddleLeft);
        internal static GUIStyle ObjectiveContext => objectiveContext ??= HudStyle(7, FontStyle.Normal, TextColor, TextAnchor.MiddleRight);
        internal static GUIStyle ObjectiveTask => objectiveTask ??= HudStyle(10, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
        internal static GUIStyle VitalValue => vitalValue ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
        internal static GUIStyle StatusText => statusText ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Bold, TextColor);
        internal static GUIStyle Clock => clock ??= HudStyle(8, FontStyle.Bold, TextColor);
        internal static GUIStyle HelpKey => helpKey ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Bold,
            Application.isMobilePlatform ? Accent : new Color32(255, 217, 149, 255), TextAnchor.MiddleRight);
        internal static GUIStyle HelpAction => helpAction ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Normal, TextColor, TextAnchor.MiddleLeft);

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
                indicatorBadge = MakeStyle(5, FontStyle.Bold, tint, TextAnchor.MiddleCenter);
                indicatorBadge.padding = new RectOffset();
                return indicatorBadge;
            }
        }
        private static GUIStyle Action => action ??= HudStyle(13, FontStyle.Bold, TextColor);
        private static GUIStyle SelectedAction => selectedAction ??= HudStyle(13, FontStyle.Bold, Accent);
        private static GUIStyle CompactAction => compactAction ??= HudStyle(8, FontStyle.Bold, TextColor);
        internal static void ShortcutHint(Rect button, string key)
        {
            if (Event.current.type != EventType.Repaint || Application.isMobilePlatform || string.IsNullOrEmpty(key)) return;
            key = SurvivorInput.Hint(key);
            shortcutStyle ??= HudStyle(4, FontStyle.Normal, new Color(.84f, .85f, .86f), TextAnchor.MiddleRight);
            float top = button.height <= 15f ? button.center.y - 3f : button.y + (button.height >= 24f ? 2f : .5f);
            Label(new Rect(button.x, top, button.width - 4f, 6f), key, shortcutStyle);
        }

        private static GUIStyle MakeStyle(int size, FontStyle weight, Color tint, TextAnchor align = TextAnchor.MiddleLeft,
            bool wordWrap = false)
        {
            var style = new GUIStyle(Application.isBatchMode ? GUIStyle.none : GUI.skin.label)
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
            if (Event.current.type == EventType.Repaint) HudPaint.Panel(rect, false, accent);
        }

        internal static void ObjectiveLabel(Rect rect, string text)
        {
            HudContent.text = text;
            var label = ObjectiveTask;
            if (label.CalcSize(HudContent).x > rect.width)
                label = compactTask ??= HudStyle(8, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            ShadowLabel(rect, HudContent, label);
        }

        internal static void Tooltip(string message, float maxWidth, float bottom)
        {
            tooltip ??= MakeStyle(Application.isMobilePlatform ? 9 : 7, FontStyle.Normal, TextColor, TextAnchor.MiddleCenter, wordWrap: true);
            const float padding = 4f;
            HudContent.text = message;
            float textWidth = Mathf.Min(Mathf.Ceil(tooltip.CalcSize(HudContent).x) + 1f, maxWidth - 2f * padding);
            float width = textWidth + 2f * padding;
            float height = Mathf.Max(14f, tooltip.CalcHeight(HudContent, textWidth) + 1f);
            var rect = new Rect((Width - width) * .5f, bottom - height, width, height);
            HudPaint.GuidancePanel(rect);
            ShadowLabel(new Rect(rect.x + padding, rect.y, textWidth, rect.height), HudContent, tooltip);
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
            Label(rect, text, selected ? SelectedAction : Action);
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
            HudPaint.Panel(rect, accent);
        }

        internal static void StatusControl(Rect rect, bool settings, string shortcut)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (rect.Contains(Event.current.mousePosition)) HudFrame(rect, true);
            Vector2 icon = rect.center;
            if (!Application.isMobilePlatform) icon.x -= settings ? 3f : 1.5f;
            HudPaint.MenuIcon(icon, settings);
            ShortcutHint(rect, shortcut);
        }

        internal static void ActionStrip(bool lamp, bool decoy)
        {
            if (Application.isMobilePlatform || Event.current.type != EventType.Repaint) return;
            int last = 3 + (lamp ? 3 : 0) + (decoy ? 1 : 0);
            HudPaint.GuidancePanel(Rect.MinMaxRect(ActionButton(last).x, RollButton.y, RollButton.xMax, RollButton.yMax));
            for (int index = 1; index <= last; index++)
                HudPaint.Divider(ActionButton(index).xMax + 2f, RollButton);
        }

        internal static void ActionKey(Rect rect, string text, string key, bool active = false, string status = null)
        {
            if (Application.isMobilePlatform) { HudControl(rect, text, active, key, status); return; }
            if (Event.current.type != EventType.Repaint) return;
            if (active || rect.Contains(Event.current.mousePosition)) HudFrame(rect, true);
            Label(new Rect(rect.x, rect.y, rect.width, 11), text, StatusText);
            Label(new Rect(rect.x, rect.y + 10, rect.width, 10), status ?? SurvivorInput.Hint(key), SmallKey);
        }

        private static GUIStyle smallKey;
        internal static GUIStyle SmallKey => smallKey ??= HudStyle(5, FontStyle.Bold, HudPaint.Amber);
        private static GUIStyle keyCaption;
        internal static GUIStyle KeyCaption => keyCaption ??= HudStyle(6, FontStyle.Bold, HudPaint.Amber);

        private static GUIStyle PromptText(string key) => key == "G"
            ? (pickupText ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft))
            : (promptText ??= HudStyle(Application.isMobilePlatform ? 7 : 6, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft));

        internal static float PromptWidth(string text, string key)
        {
            HudContent.text = text;
            return Mathf.Ceil(PromptText(key).CalcSize(HudContent).x) + 10f + BadgeWidth(key);
        }

        private static float BadgeWidth(string key) => Mathf.Max(8, SurvivorInput.Hint(key).Length * 4 + 2);

        internal static void PromptControl(Rect rect, string key, string text)
        {
            if (Application.isMobilePlatform)
            {
                HudControl(rect, text, true);
                return;
            }
            HudFrame(rect, true);
            float inset = Mathf.Max(2f, (rect.width - PromptWidth(text, key)) * .5f + 3f);
            var badge = new Rect(rect.x + inset, rect.center.y - 4f, BadgeWidth(key), 8f);
            Fill(badge, new Color(.01f, .05f, .09f, .45f));
            Label(badge, SurvivorInput.Hint(key), IndicatorBadge);
            var caption = Rect.MinMaxRect(badge.xMax + 3f, rect.y, rect.xMax - 2f, rect.yMax);
            Label(caption, text, PromptText(key));
        }

        internal static void HudControl(Rect rect, string text, bool accent = false, string shortcut = null, string status = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            HudFrame(rect, accent || rect.Contains(Event.current.mousePosition));
            hudAction ??= HudStyle(Application.isMobilePlatform ? 11 : 8, FontStyle.Bold, TextColor);
            HudContent.text = text;
            bool tiny = rect.height <= 16f;
            var label = tiny ? (interaction ??= HudStyle(6, FontStyle.Bold, TextColor)) : hudAction;
            if (!tiny && text.Length >= 4 && label.CalcSize(HudContent).x > rect.width - 4f)
                label = hudLongAction ??= HudStyle(Application.isMobilePlatform ? 9 : 6, FontStyle.Bold, TextColor);
            if (string.IsNullOrEmpty(status))
            {
                var textRect = rect;
                if (!Application.isMobilePlatform && shortcut != null) textRect.y += 1.5f;
                ShadowLabel(textRect, HudContent, label);
                ShortcutHint(rect, shortcut);
                return;
            }

            hudStatus ??= HudStyle(7, FontStyle.Normal, new Color(.89f, .90f, .91f));
            ShadowLabel(new Rect(rect.x, rect.center.y - 11f, rect.width, 12f), HudContent, label);
            Label(new Rect(rect.x, rect.center.y + 1f, rect.width, 10f), status, hudStatus);
        }

        internal static void Label(Rect rect, string text, GUIStyle label)
        {
            HudContent.text = text;
            ShadowLabel(rect, HudContent, label);
        }

        private static readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> enlarged = new();

        private static void ShadowLabel(Rect rect, GUIContent content, GUIStyle label)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (RuntimeOptions.LargeText && label.fontSize > 0 && label.fontSize < 16)
            {
                if (!enlarged.TryGetValue(label, out var larger))
                {
                    larger = new GUIStyle(label) { fontSize = label.fontSize + 2 };
                    enlarged[label] = larger;
                }
                if (larger.CalcSize(content).x <= rect.width && larger.lineHeight <= rect.height) label = larger;
            }
            Color before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, .85f);
            var shadow = rect;
            shadow.y += .65f;
            GUI.Label(shadow, content, label);
            GUI.color = before;
            GUI.Label(rect, content, label);
        }

        internal static void ControlLabel(Rect rect, string text, bool compact, string shortcut)
        {
            HudContent.text = text;
            ShadowLabel(rect, HudContent, compact ? CompactAction : Action);
            ShortcutHint(rect, shortcut);
        }
    }
}
