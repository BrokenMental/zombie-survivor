using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Small shared textures for IMGUI. Only the destination rectangles change during play.
    internal static class HudPaint
    {
        private static Texture2D glass, activeGlass, life, energy, exhausted, heart, bolt, halo;
        internal static readonly Color Coral = new Color32(255, 112, 128, 255);
        internal static readonly Color Silver = new Color32(232, 235, 238, 255);
        internal static readonly Color Amber = new Color32(255, 192, 94, 255);
        private static readonly Color Rim = new Color32(220, 224, 228, 32);
        private static readonly Color ActiveRim = new Color32(240, 243, 246, 105);
        private static readonly Color Track = new Color32(68, 71, 75, 240);
        private static readonly Color AfterHit = new Color32(255, 196, 162, 224);

        private static Texture2D Create(string name, int width, int height, Func<float, float, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = sample((x + .5f) / width, 1f - (y + .5f) / height);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static readonly System.Collections.Generic.Dictionary<Clothing, Texture2D> clothingIcons = new();

        internal static void ClothingIcon(Rect rect, Clothing piece, bool owned, bool worn)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!clothingIcons.TryGetValue(piece, out var texture) || texture == null)
            {
                texture = Create(piece.ToString(), 64, 64, (x, y) =>
                {
                    float dx = Mathf.Abs(x - .5f);
                    bool ink = piece switch
                    {
                        Clothing.Cap => (new Vector2(x - .43f, y - .60f).sqrMagnitude < .116f && y < .59f)
                            || (x > .09f && x < .94f && y >= .63f && y < .73f),
                        Clothing.Jacket => y > .13f && y < .89f && dx > .022f && dx > .23f - y
                            && (dx < .23f || (dx < .33f + .12f * y && dx > .23f + .09f * y && y < .78f)),
                        Clothing.Trousers => y > .1f && y < .9f && dx < .26f + .06f * y
                            && dx > .13f * (y - .24f) && Mathf.Abs(y - .216f) > .02f,
                        Clothing.Shoes => x > .08f && x < .92f && y < .81f &&
                            ((y > .73f) || (y < .69f && y > Mathf.Clamp(.61f * x + .14f, .27f, .57f))),
                        _ => false
                    };
                    return ink ? Color.white : Color.clear;
                });
                clothingIcons[piece] = texture;
            }
            Color tint = worn ? Silver : owned ? Color.white : new Color(.52f, .60f, .68f);
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true, 0f, tint, 0f, 0f);
        }

        private static Texture2D Surface(string name, Color top, Color bottom) =>
            Create(name, 2, 32, (_, y) => Color.Lerp(top, bottom, y));

        private static Texture2D Ribbon(string name, Color start, Color end) =>
            Create(name, 64, 12, (x, y) =>
            {
                Color tint = Color.Lerp(start, end, x);
                tint = Color.Lerp(tint, Color.black, .15f * y * y);
                return Color.Lerp(tint, Color.white, .31f * Mathf.Clamp01(1f - y * 2.8f));
            });

        private static void Prepare()
        {
            if (glass != null) return;
            glass = Surface("HUD slate", new Color32(26, 29, 32, 78), new Color32(10, 12, 15, 116));
            activeGlass = Surface("HUD selected", new Color32(86, 90, 94, 124), new Color32(36, 39, 43, 148));
            life = Ribbon("Health", new Color32(235, 46, 99, 255), new Color32(255, 143, 114, 255));
            energy = Ribbon("Stamina", new Color32(154, 160, 167, 255), new Color32(244, 246, 248, 255));
            exhausted = Ribbon("Exhaustion", new Color32(249, 116, 53, 255), Amber);
            halo = Create("Meter light", 64, 16, (x, y) =>
            {
                float edge = Mathf.Clamp01(Mathf.Min(x, 1f - x) * 12f);
                float light = Mathf.Max(0f, 1f - 2f * Mathf.Abs(y - .5f));
                return new Color(1f, 1f, 1f, edge * light * light * .34f);
            });
            heart = Create("Heart", 48, 48, (x, y) =>
            {
                // Two circular lobes meet tangent sides down to the point.
                float dx = Mathf.Abs(x - .5f);
                float distance = y < dx + .11f
                    ? new Vector2(dx - .21f, y - .32f).magnitude - .27f
                    : (dx + y - .912f) * .7071f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - distance * 44f));
            });
            bolt = Create("Bolt", 48, 48, (x, y) =>
            {
                float upper = Mathf.Max(Mathf.Max(.66f - x - .91f * y, x + .32f * y - .75f), y - .57f);
                float lower = Mathf.Max(Mathf.Max(.57f - x - .32f * y, x + .91f * y - 1.25f), .43f - y);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - Mathf.Min(upper, lower) * 36f));
            });
        }

        private static Texture2D backpack, gear;

        internal static void MenuIcon(Vector2 center, bool settings)
        {
            // Signed distances leave clean edges at fractional UI scales.
            if (!backpack) backpack = Create("Backpack", 72, 72, (x, y) =>
            {
                float Box(float cy, float width, float height, float radius)
                {
                    Vector2 q = new Vector2(Mathf.Abs(x - .5f) - width + radius, Mathf.Abs(y - cy) - height + radius);
                    return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                }
                float body = Mathf.Abs(Box(.57f, .32f, .35f, .14f)) - .036f;
                float loop = Mathf.Abs(Box(.17f, .13f, .09f, .07f)) - .032f;
                float pocket = Mathf.Abs(Box(.69f, .205f, .11f, .045f)) - .029f;
                float seam = Mathf.Max(Mathf.Abs(y - .423f) - .028f, Mathf.Abs(x - .5f) - .13f);
                return new Color(1, 1, 1, Mathf.Clamp01(.5f - 72f * Mathf.Min(Mathf.Min(body, loop), Mathf.Min(pocket, seam))));
            });
            if (!gear) gear = Create("Settings", 72, 72, (x, y) =>
            {
                x -= .5f;
                y -= .5f;
                float r = Mathf.Sqrt(x * x + y * y);
                float teeth = Mathf.Clamp01(.5f + Mathf.Cos(8f * Mathf.Atan2(y, x)) * 1.5f);
                float distance = Mathf.Max(r - .36f - .105f * teeth, .169f - r);
                return new Color(1, 1, 1, Mathf.Clamp01(.5f - distance * 72f));
            });
            float size = Application.isMobilePlatform ? 19 : 10;
            GUI.DrawTexture(new Rect(center.x - size / 2, center.y - size / 2, size, size), settings ? gear : backpack);
        }

        internal static void Release()
        {
            UnityEngine.Object.Destroy(backpack);
            UnityEngine.Object.Destroy(gear);
            UnityEngine.Object.Destroy(glass);
            UnityEngine.Object.Destroy(activeGlass);
            UnityEngine.Object.Destroy(life);
            UnityEngine.Object.Destroy(energy);
            UnityEngine.Object.Destroy(exhausted);
            UnityEngine.Object.Destroy(halo);
            UnityEngine.Object.Destroy(heart);
            UnityEngine.Object.Destroy(bolt);
            glass = activeGlass = life = energy = exhausted = heart = bolt = halo = null;
        }

        internal static void Round(Rect rect, Color tint, float radius, Texture texture = null, float border = 0f)
        {
            if (rect.width <= 0f) return;
            GUI.DrawTexture(rect, texture ?? Texture2D.whiteTexture, ScaleMode.StretchToFill, true,
                0f, tint, border, Mathf.Min(radius, rect.width * .5f));
        }

        internal static void Divider(float x, Rect panel) =>
            PrototypeGUI.Fill(new Rect(x, panel.y + 4f, .6f, panel.height - 8f), new Color32(204, 221, 232, 72));

        internal static void GuidancePanel(Rect rect)
        {
            if (Application.isMobilePlatform)
            {
                PrototypeGUI.HudFrame(rect, false);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            Round(rect, new Color(.045f, .05f, .055f, RuntimeOptions.Contrast ? .96f : .68f), 6f);
            Round(rect, new Color32(226, 230, 234, 48), 6f, border: .5f);
        }

        internal static void FocusRing(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            Round(rect, Silver, 6f, border: 1f);
        }

        internal static void SettingsBackdrop(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            Round(rect, new Color(.045f, .05f, .055f, RuntimeOptions.Contrast ? 1f : .95f), 6f);
            Round(rect, ActiveRim, 6f, border: .5f);
        }

        internal static void DialoguePanel(Rect rect, float? footerTop = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            Round(rect, new Color(.045f, .05f, .055f, RuntimeOptions.Contrast ? .97f : .80f), 6f);
            if (footerTop.HasValue)
                PrototypeGUI.Fill(new Rect(rect.x + 7f, footerTop.Value, rect.width - 14f, .5f), Rim);
            Round(rect, Rim, 6f, border: .5f);
        }

        internal static void Panel(Rect rect, bool active, bool highlight = false)
        {
            Prepare();
            float radius = Mathf.Min(6f, rect.height * .28f);
            if (RuntimeOptions.Contrast) Round(rect, new Color(.03f, .04f, .05f, .97f), radius);
            else Round(rect, Color.white, radius, active ? activeGlass : glass);
            Round(rect, active || highlight ? ActiveRim : Rim, radius, border: .5f);
        }

        internal static void Vital(Rect bar, Vector2 icon, bool health, float fraction,
            float trail, bool warning, float pulse)
        {
            Color tint = health ? Coral : warning ? Amber : Silver;
            float size = (Application.isMobilePlatform ? 9f : 7f) + pulse;
            Round(new Rect(icon.x - size * .5f, icon.y - size * .5f, size, size),
                Color.Lerp(tint, Color.white, pulse * .45f), 0f, health ? heart : bolt);
            float radius = bar.height * .5f;
            Round(bar, Track, radius);
            var fill = bar;
            if (trail > fraction)
            {
                fill.width *= trail;
                Round(fill, AfterHit, radius);
            }
            fill.width = bar.width * Mathf.Clamp01(fraction);
            if (fill.width > 0f)
            {
                Round(new Rect(fill.x - 4f, fill.y - 4f, fill.width + 8f, fill.height + 8f), tint, 0f, halo);
                Round(fill, Color.white, radius, health ? life : warning ? exhausted : energy);
            }
            for (int i = 1; i <= 3; i++)
                PrototypeGUI.Fill(new Rect(bar.x + bar.width * i * .25f, bar.y + 1f, .7f, bar.height - 1f),
                    new Color(.025f, .06f, .12f, .36f));
        }

        // Small pictograms avoid depending on a system emoji font in the player.
        internal static void MapIcon(Vector2 p, float size, ExplorationMap.Icon icon, bool active)
        {
            Prepare();
            var ink = new Color32(9, 24, 35, 240);
            bool flag = icon == ExplorationMap.Icon.Destination;
            float u = size / (flag ? 20f : 16f);
            void Part(float x, float y, float w, float h, Color color, float radius = 0f) =>
                Round(new Rect(p.x + x * u, p.y + y * u, w * u, h * u), color, radius * u);
            if (!flag) Dot(p, size, ink);
            switch (icon)
            {
                case ExplorationMap.Icon.Power:
                    Round(new Rect(p.x - size * .43f, p.y - size * .43f, size * .86f, size * .86f),
                        active ? Silver : Amber, 0f, bolt);
                    break;
                case ExplorationMap.Icon.Chest:
                    Part(-6, -5, 12, 10, Amber, 2);
                    Part(-4, -4, 8, 8, new Color32(169, 84, 39, 255), 1);
                    Part(-6, -1, 12, 1.5f, ink);
                    Part(-1.5f, -1, 3, 3, Amber);
                    break;
                case ExplorationMap.Icon.Destination:
                    Part(-5, -6, 2, 12, Color.white);
                    Part(-3, -6, 8, 6, new Color32(255, 76, 65, 255), 1);
                    break;
                case ExplorationMap.Icon.Wardrobe:
                    Part(-5, -6, 10, 12, new Color32(222, 170, 128, 255), 1);
                    Part(-.6f, -6, 1.2f, 12, ink);
                    Part(-3, -1, 6, 2, Color.white);
                    break;
                case ExplorationMap.Icon.Bag:
                    Part(-2, -7, 4, 3, Color.white, 1);
                    Part(-5, -5, 10, 11, new Color32(89, 170, 243, 255), 3);
                    Part(-3, 0, 6, 4, Color.white, 1);
                    break;
            }
        }

        internal static void Dot(Vector2 center, float diameter, Color tint)
        {
            float radius = diameter * .5f;
            Round(new Rect(center.x - radius, center.y - radius, diameter, diameter), tint, radius);
        }

        internal static void Meter(Rect rect, float fraction, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            float radius = rect.height * .5f;
            Round(rect, new Color(.065f, .07f, .075f, .88f), radius);
            float edge = Mathf.Min(1f, rect.height * .22f);
            rect = new Rect(rect.x + edge, rect.y + edge, (rect.width - edge * 2f) * Mathf.Clamp01(fraction), rect.height - edge * 2f);
            Round(rect, tint, radius - edge);
        }
    }
}
