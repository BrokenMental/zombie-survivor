using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private Rect actionRect, lootRect;
        public Rect InteractionButton => actionRect;
        public Rect PickupButton => lootRect;
        private bool routeReceived;
        private float routeDisplay;
        private Vector3 routeFix;

        private void ReceiveRoute()
        {
            routeReceived = true;
            routeDisplay = 9f;
            routeFix = Player.transform.position;
        }

        private void TickRoute(float seconds)
        {
            if (!routeReceived)
            {
                if (CurrentTheme != ArenaDistrict.Theme.SeasidePromenade) ReceiveRoute();
                return;
            }
            routeDisplay = Mathf.Max(0f, routeDisplay - seconds);
        }

        private void DrawRouteMessage(float width, float height, bool cinematic)
        {
            Rect mini = PrototypeGUI.MiniMap;
            float size = cinematic ? 124 : 88;
            float w = size + 20, h = size + 82;
            float x = cinematic ? (width - w) * .5f : mini.x;
            float y = cinematic ? (height - 86 - h + 30) * .5f : mini.yMax + 16;
            Color rim = new Color32(131, 158, 172, 255);
            Color black = new Color32(8, 13, 20, 255);
            Color aqua = new Color32(106, 230, 202, 255);
            Rect Local(float dx, float dy, float width, float height) => new Rect(x + dx, y + dy, width, height);

            // Body, power key, glass, speaker and home indicator.
            HudPaint.Round(Local(1, 2, w, h), new Color32(0, 0, 0, 92), 13);
            HudPaint.Round(Local(w - 1, 38, 2, 17), rim, 1);
            HudPaint.Round(Local(0, 0, w, h), rim, 13);
            HudPaint.Round(Local(1, 1, w - 2, h - 2), black, 12);
            HudPaint.Round(Local(4, 4, w - 8, h - 8), new Color32(22, 39, 51, 255), 10);
            for (int i = 0; i < 4; i++)
                HudPaint.Round(Local(13 + i * 2, 9 - i, 1.4f, 1 + i), rim, .4f);
            HudPaint.Round(Local(w - 22, 7, 9, 4), rim, 1, border: .6f);
            HudPaint.Round(Local(w - 21, 8, 5, 2), aqua, .5f);
            HudPaint.Round(Local(w - 12.5f, 8, 1, 2), rim, .5f);
            HudPaint.Round(Local(w / 2 - 12, 6, 24, 4), black, 2);
            HudPaint.Dot(new Vector2(x + w / 2 + 8, y + 8), 2, rim);
            HudPaint.Round(Local(w / 2 - 12, h - 9, 24, 1.5f), rim, .75f);

            // Sender and the attached map use the same location fix as the original message.
            HudPaint.Dot(new Vector2(x + 17, y + 21), 14, aqua);
            HudPaint.Round(Local(13, 18, 8, 5), black, 1);
            PrototypeGUI.Segment(new Vector2(x + 15, y + 22), new Vector2(x + 15, y + 24.5f), black, 1.5f);
            PrototypeGUI.Label(Local(27, 14, w - 54, 14), "대사관 구조팀", PrototypeGUI.StatusText);
            PrototypeGUI.Label(Local(w - 26, 14, 17, 14), "수신", PrototypeGUI.KeyCaption);
            HudPaint.Round(Local(8, 31, w - 16, 24), new Color32(32, 78, 83, 255), 5);
            PrototypeGUI.Label(Local(8, 32, w - 16, 10), "대피 위치를 보냅니다", PrototypeGUI.StatusText);
            PrototypeGUI.Label(Local(8, 43, w - 16, 10), "깃발로 이동하세요", PrototypeGUI.KeyCaption);
            explorationMap.DrawAttachment(Local(10, 58, size, size), routeFix, RescuePoint);
            float row = h - 18;
            HudPaint.Dot(new Vector2(x + w / 2 - 35, y + row), 5, Color.cyan);
            PrototypeGUI.Label(Local(w / 2 - 30, row - 6, 27, 12), "수신지", PrototypeGUI.StatusText);
            HudPaint.MapIcon(new Vector2(x + w / 2 + 7, y + row), 10, ExplorationMap.Icon.Destination, false);
            PrototypeGUI.Label(Local(w / 2 + 13, row - 6, 27, 12), "목적지", PrototypeGUI.StatusText);
        }

        private Rect ObjectPrompt(Vector3 target, string prompt, string key, Rect other)
        {
            if (string.IsNullOrEmpty(prompt)) return default;
            Vector3 screen = ArenaCamera.WorldToScreenPoint(target);
            Vector2 p = screen.z > 0 ? PrototypeGUI.FromScreen(screen)
                : new Vector2(PrototypeGUI.Width * .5f, PrototypeGUI.Height * .60f);
            bool compact = !Application.isMobilePlatform && !RuntimeOptions.LargeText;
            float w = Mathf.Max(compact ? 52f : 84f, PrototypeGUI.PromptWidth(prompt, key) + (compact ? 2f : 6f));
            float h = Application.isMobilePlatform ? 36f : compact ? 14f : 17f;
            var box = new Rect(Mathf.Clamp(p.x - w * .5f, 4, PrototypeGUI.Width - w - 4),
                Mathf.Clamp(p.y - h - 13, 44, PrototypeGUI.Height - h - 72), w, h);
            if (box.Overlaps(PrototypeGUI.MiniMap) || (routeDisplay > 0 && box.xMin < PrototypeGUI.MiniMap.x + 120))
                box.x = PrototypeGUI.MiniMap.x + 121;
            if (box.Overlaps(PrototypeGUI.WeaponPanel) || box.Overlaps(PrototypeGUI.ObjectivePanel) || (ShowsMovementHelp && box.Overlaps(KeyboardPanel)))
                box.x = Mathf.Min(PrototypeGUI.ObjectivePanel.x, KeyboardPanel.x) - w - 3;
            if (box.Overlaps(other)) box.y = other.y > 47 + h ? other.y - h - 3 : other.yMax + 3;
            return box;
        }
    }
}
