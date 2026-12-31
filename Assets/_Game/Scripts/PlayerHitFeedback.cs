using System;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class PlayerHitFeedback : IDisposable
    {
        private const float FlashDuration = .38f;
        private readonly Texture2D vignette = CreateVignette();
        private float flashUntil, previousHit;
        private bool repeated;

        internal void Play()
        {
            repeated = previousHit > 0f && Time.unscaledTime - previousHit < 1.35f;
            previousHit = Time.unscaledTime;
            flashUntil = previousHit + FlashDuration;
        }

        internal void Reset() => previousHit = flashUntil = 0;

        internal void Draw()
        {
            float strength = (flashUntil - Time.unscaledTime) / FlashDuration;
            if (strength <= 0 || Event.current.type != EventType.Repaint) return;
            // A short onset and a longer eased tail keep consecutive hits legible.
            strength = Mathf.SmoothStep(0f, 1f, strength) * Mathf.SmoothStep(0f, 1f, (1f - strength) * 10f);
            Color tint = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, RuntimeOptions.Steady ? strength * .35f : strength);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette);
            if (repeated && !RuntimeOptions.Steady)
            {
                GUI.color = new Color(1f, .74f, .48f, strength * .58f);
                GUI.DrawTexture(new Rect(-4, -4, Screen.width + 8, Screen.height + 8), vignette);
            }
            GUI.color = tint;
        }

        private static Texture2D CreateVignette()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Player damage vignette",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Max(Mathf.Abs(x * 2f / (size - 1) - 1f), Mathf.Abs(y * 2f / (size - 1) - 1f));
                    float opacity = Mathf.SmoothStep(0, .8f, Mathf.InverseLerp(.48f, 1f, edge));
                    pixels[y * size + x] = new Color32(185, 14, 24, (byte)(opacity * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        public void Dispose() => UnityEngine.Object.Destroy(vignette);
    }
}
