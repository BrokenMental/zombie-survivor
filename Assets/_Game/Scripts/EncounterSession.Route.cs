using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private Rect actionRect, lootRect;
        public Rect InteractionButton => actionRect;
        public Rect PickupButton => lootRect;
        private bool routeReceived;
        private float routeDisplay, reminderRemaining;
        private Vector3 routeFix;

        private void ReceiveRoute()
        {
            routeReceived = true;
            reminderRemaining = 300f;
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
            routeDisplay -= seconds;
            reminderRemaining -= seconds;
            if (reminderRemaining <= 0)
            {
                float overdue = -reminderRemaining;
                ReceiveRoute();
                reminderRemaining -= overdue % 300f;
            }
        }

        private void DrawRouteMessage(float width, float height, bool cinematic)
        {
            float size = Mathf.Min(cinematic ? 144f : 105f, Mathf.Min(height * .33f, width - 32f));
            Rect mini = PrototypeGUI.MiniMap;
            float top = cinematic ? 75f : mini.yMax + 5f;
            var panel = new Rect(cinematic ? (width - size) * .5f - 6f : mini.x, top, size + 12f, size + 36f);
            if (panel.yMax > height - 35f) panel.y = height - 35f - panel.height;
            HudPaint.DialoguePanel(panel);
            PrototypeGUI.Label(new Rect(panel.x, panel.y + 2, panel.width, 14), "대사관 · 대피 위치", PrototypeGUI.Clock);
            explorationMap.DrawAttachment(new Rect(panel.x + 6, panel.y + 17, size, size), routeFix, RescuePoint);
            PrototypeGUI.Label(new Rect(panel.x, panel.yMax - 18, panel.width, 16), "청록점 수신지 · 깃발 목적지", PrototypeGUI.Clock);
        }

        private Rect ObjectPrompt(Vector3 target, string prompt, string key, Rect other)
        {
            if (string.IsNullOrEmpty(prompt)) return default;
            Vector3 screen = ArenaCamera.WorldToScreenPoint(target);
            Vector2 p = screen.z > 0 ? PrototypeGUI.FromScreen(screen)
                : new Vector2(PrototypeGUI.Width * .5f, PrototypeGUI.Height * .60f);
            float w = Mathf.Max(84f, PrototypeGUI.PromptWidth(prompt, key) + 6f);
            float h = Application.isMobilePlatform ? 36f : 17f;
            var box = new Rect(Mathf.Clamp(p.x - w * .5f, 4, PrototypeGUI.Width - w - 4),
                Mathf.Clamp(p.y - h - 13, 44, PrototypeGUI.Height - h - 72), w, h);
            if (box.Overlaps(PrototypeGUI.MiniMap) || (routeDisplay > 0 && box.xMin < PrototypeGUI.MiniMap.x + 120))
                box.x = PrototypeGUI.MiniMap.x + 121;
            if (box.Overlaps(PrototypeGUI.ObjectivePanel) || (ShowsMovementHelp && box.Overlaps(KeyboardPanel)))
                box.x = Mathf.Min(PrototypeGUI.ObjectivePanel.x, KeyboardPanel.x) - w - 3;
            if (box.Overlaps(other)) box.y = other.y > 47 + h ? other.y - h - 3 : other.yMax + 3;
            return box;
        }
    }
}
