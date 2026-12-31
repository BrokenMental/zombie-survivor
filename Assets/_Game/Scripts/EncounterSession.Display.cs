using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private bool changingDisplay;
        private int windowWidth, windowHeight;
        private DisplayPacing pacing;
        private int measuredHz;
        private double nextRefreshCheck;

        // DisplayInfo can retain the saved desktop mode after a temporary Windows mode change.
        internal static RefreshRate ActiveRefresh(RefreshRate current, RefreshRate saved)
            => current.denominator != 0 && current.value > 1 ? current : saved;

        internal struct DisplayPacing
        {
            private int displayHz, frames, nearSixty;
            private double started, previous;
            private bool tried;
            internal int Limit { get; private set; }

            // Only try once per focused display session. A GPU-bound game may not benefit.
            internal void Observe(double now, int hz)
            {
                if (hz < 100 || hz != displayHz)
                {
                    this = new DisplayPacing { displayHz = hz, started = now, previous = now };
                    return;
                }
                if (tried && Limit == 0) return;
                double interval = now - previous;
                previous = now;
                frames++;
                if (interval >= .0155 && interval <= .0179) nearSixty++;
                double elapsed = now - started;
                if (elapsed < 1) return;

                double fps = frames / elapsed;
                if (Limit != 0)
                {
                    if (fps < 75) Limit = 0;
                }
                else if (fps >= 57 && fps <= 63 && nearSixty * 5 >= frames * 4)
                {
                    tried = true;
                    Limit = hz;
                }
                started = now;
                frames = nearSixty = 0;
            }
        }

        private void ResetDisplayPacing()
        {
            if (pacing.Limit != 0) RuntimeOptions.SetWindowsFrameLimit(0);
            pacing = default;
            nextRefreshCheck = 0;
        }

        private void UpdateDisplayPacing()
        {
            if (!Application.isFocused || changingDisplay || Screen.fullScreenMode != FullScreenMode.FullScreenWindow)
            {
                ResetDisplayPacing();
                return;
            }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= nextRefreshCheck)
            {
                var current = Screen.currentResolution.refreshRateRatio;
                measuredHz = current.denominator == 0 ? 0 : Mathf.RoundToInt((float)current.value);
                nextRefreshCheck = now + .5;
            }
            int prior = pacing.Limit;
            pacing.Observe(now, measuredHz);
            if (prior != pacing.Limit) RuntimeOptions.SetWindowsFrameLimit(pacing.Limit);
        }

        private void ReadDisplayMode(Keyboard keyboard)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) return;
            UpdateDisplayPacing();
            if (changingDisplay || keyboard == null || !keyboard.f11Key.wasPressedThisFrame) return;
            StartCoroutine(ChangeDisplay(keyboard.shiftKey.isPressed));
        }

        // Use the refresh rate of the display that actually contains this window.
        // Exclusive mode can fail on a secondary monitor or a composited desktop.
        private System.Collections.IEnumerator ChangeDisplay(bool exclusive)
        {
            changingDisplay = true;
            ResetDisplayPacing();
            var screen = Screen.mainWindowDisplayInfo;
            if (!Screen.fullScreen)
            {
                windowWidth = Screen.width;
                windowHeight = Screen.height;
            }
            if (!exclusive && Screen.fullScreen)
            {
                Screen.SetResolution(Mathf.Min(windowWidth > 0 ? windowWidth : 1280, screen.workArea.width),
                    Mathf.Min(windowHeight > 0 ? windowHeight : 720, screen.workArea.height), FullScreenMode.Windowed);
            }
            else
            {
                var refresh = ActiveRefresh(Screen.currentResolution.refreshRateRatio, screen.refreshRate);
                Screen.SetResolution(screen.width, screen.height, exclusive ?
                    FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow, refresh);
                yield return new WaitForSecondsRealtime(.6f);
                if (exclusive && (Screen.fullScreenMode != FullScreenMode.ExclusiveFullScreen ||
                    Mathf.Abs((float)(Screen.currentResolution.refreshRateRatio.value - refresh.value)) > .5f))
                {
                    Screen.SetResolution(screen.width, screen.height, FullScreenMode.FullScreenWindow, refresh);
                    ShowInteractionTooltip("전용 모드 미지원 · 테두리 없는 전체 화면 사용");
                }
            }
            yield return new WaitForSecondsRealtime(.35f);
            changingDisplay = false;
        }
    }
}
