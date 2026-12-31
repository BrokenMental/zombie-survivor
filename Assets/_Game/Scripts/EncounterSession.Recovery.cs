using System.IO;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private CheckpointStore checkpoints;
        private bool ShowContinue => State == SessionState.Ready && WaitingForQuakeReaction && checkpoints?.Latest != null;

        // The Windows capture runner sets run_<tag> before this component's Start.
        // An AfterSceneLoad callback cannot clear a store that has yet to be opened.
        internal static readonly bool AutomatedRun = System.Array.Exists(System.Environment.GetCommandLineArgs(),
            arg => arg == "-zs-no-save" || arg == "-zs-night-bench" ||
                arg.StartsWith("run_", System.StringComparison.Ordinal));

        private void InitStorage()
        {
            // Editor and automated runs must never replace the player's local progress.
            if (Application.isEditor || Application.isBatchMode || AutomatedRun) return;
            checkpoints = new CheckpointStore(Path.Combine(Application.persistentDataPath, "Checkpoints"));
            shelters = new CheckpointStore(Path.Combine(Application.persistentDataPath, "Shelters"),
                Resources.Load<CampaignSettings>("Homecoming"));
        }

        private void RecordArrival(bool intro)
        {
            if (checkpoints == null || district == null) return;
            var data = new ArrivalCheckpoint
            {
                theme = CurrentTheme, start = district.StartPosition, destination = RescuePoint,
                received = routeReceived, intro = intro
            };
            inventory.Capture(data);
            if (!checkpoints.Write(data)) ShowInteractionTooltip("체크포인트 저장 실패 · 저장 공간과 버전을 확인하세요");
        }

        private void ContinueArrival()
        {
            var data = checkpoints?.Latest;
            if (data == null || !data.Valid()) return;
            CurrentTheme = data.theme;
            inventory.Restore(data);
            routeReceived = data.received;
            ResetEncounter(true, data.intro, true, data);
            if (IntroPlaying) lightsOnRemaining = LightsOnDuration;
        }

        private void DrawContinue(float width, float height)
        {
            var data = checkpoints.Latest;
            var panel = new Rect(width * .5f - 154, height * .5f - 94, 308, 188);
            HudPaint.DialoguePanel(panel);
            PrototypeGUI.Label(new Rect(panel.x + 20, panel.y + 13, 268, 26), ArenaDistrict.ThemeName(data.theme), PrototypeGUI.Heading);
            PrototypeGUI.Label(new Rect(panel.x + 20, panel.y + 42, 268, 20),
                checkpoints.Unavailable ? "상위 버전 기록 보호 중 · 저장 불가" :
                checkpoints.Recovered ? "이전 기록에서 복구했습니다" : "구역에 도착했을 때의 소지품으로 시작합니다", PrototypeGUI.HudDetail);
            if (PrototypeGUI.Button(new Rect(panel.x + 20, panel.y + 71, 268, 42), OptionText.Continue, true,
                shortcut: PrototypeGUI.EnterKeyLabel)) { ContinueArrival(); return; }
            if (PrototypeGUI.Button(new Rect(panel.x + 20, panel.y + 124, 268, 40), "새로 시작", shortcut: "R"))
                StartNewEscape();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetDisplayPacing();
            if (!focused && !Application.isBatchMode && !Application.isEditor) SuspendGame();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SuspendGame();
        }

        private void SuspendGame()
        {
            if (Audio == null) return;
            if (IsRunning) OpenSettings();
            RuntimeOptions.Save();
            Audio.SavePreferences();
        }
    }
}
