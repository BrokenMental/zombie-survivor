using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private bool changingDisplay;
        private int windowWidth, windowHeight;

        private void ReadDisplayMode(Keyboard keyboard)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer || changingDisplay ||
                keyboard == null || !keyboard.f11Key.wasPressedThisFrame) return;
            StartCoroutine(ChangeDisplay(keyboard.shiftKey.isPressed));
        }

        // Use the refresh rate of the display that actually contains this window.
        // Exclusive mode can fail on a secondary monitor or a composited desktop.
        private System.Collections.IEnumerator ChangeDisplay(bool exclusive)
        {
            changingDisplay = true;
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
                Screen.SetResolution(screen.width, screen.height, exclusive ?
                    FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow, screen.refreshRate);
                yield return new WaitForSecondsRealtime(.6f);
                if (exclusive && (Screen.fullScreenMode != FullScreenMode.ExclusiveFullScreen ||
                    Mathf.Abs((float)(Screen.currentResolution.refreshRateRatio.value - screen.refreshRate.value)) > .5f))
                {
                    Screen.SetResolution(screen.width, screen.height, FullScreenMode.FullScreenWindow, screen.refreshRate);
                    ShowInteractionTooltip("전용 모드 미지원 · 테두리 없는 전체 화면 사용");
                }
            }
            yield return new WaitForSecondsRealtime(.35f);
            changingDisplay = false;
        }
    }
}
