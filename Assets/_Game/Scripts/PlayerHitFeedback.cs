using System;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class PlayerHitFeedback : IDisposable
    {
        private const float FlashDuration = .38f;
        private readonly AudioSource audio;
        private readonly AudioClip impact;
        private readonly Texture2D vignette;
        private float flashUntil;

        internal PlayerHitFeedback(GameObject owner)
        {
            audio = owner.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            impact = CreateImpact();
            vignette = CreateVignette();
        }

        internal void Play()
        {
            flashUntil = Time.unscaledTime + FlashDuration;
            audio.PlayOneShot(impact, .75f);
        }

        internal void Reset()
        {
            flashUntil = 0;
            audio.Stop();
        }

        internal void Draw()
        {
            float strength = (flashUntil - Time.unscaledTime) / FlashDuration;
            if (strength <= 0 || Event.current.type != EventType.Repaint) return;
            Color tint = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, strength);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette);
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

        private static AudioClip CreateImpact()
        {
            const int rate = 24000;
            var samples = new float[rate / 5];
            var noise = new System.Random(37);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float thud = Mathf.Sin(2f * Mathf.PI * (128f * t - 168f * t * t)) * Mathf.Exp(-28f * t);
                float crack = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-120f * t);
                samples[i] = Mathf.Clamp01(t * 650f) * (.72f * thud + .3f * crack);
            }
            var clip = AudioClip.Create("Player hit", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(audio);
            UnityEngine.Object.Destroy(impact);
            UnityEngine.Object.Destroy(vignette);
        }
    }
}
