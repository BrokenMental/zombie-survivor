using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieSurvivor
{
    internal static class RuntimeOptions
    {
        internal enum Quality { Automatic, Economy, Balanced, Detail }
        internal static Quality Selected { get; private set; }
        internal static Quality Effective { get; private set; }
        internal static bool Contrast { get; private set; }
        internal static bool Steady { get; private set; }
        internal static bool LargeText { get; private set; }
        internal static int LookSpeed { get; private set; }
        internal static bool Invert { get; private set; }
        internal static bool Metrics { get; private set; }
        internal static int PuffBudget => Effective == Quality.Economy ? 4 : Effective == Quality.Balanced ? 8 : 11;
        private static UniversalRenderPipelineAsset pipeline;
        private static float scale, shadow, lod;
        private static int vsync, rate, samples, lightLimit;
        private static int windowsFrameLimit;
        private static bool changed;
        private static string Key(string key) => $"Display.{Application.platform}.{key}";
        private static int Read(string key, int fallback = 0) => PlayerPrefs.GetInt(Key(key), fallback);

        internal static void Load()
        {
            windowsFrameLimit = 0;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline) { scale = pipeline.renderScale; shadow = pipeline.shadowDistance; samples = pipeline.msaaSampleCount; lightLimit = pipeline.maxAdditionalLightsCount; }
            lod = QualitySettings.lodBias;
            vsync = QualitySettings.vSyncCount;
            rate = Application.targetFrameRate;
            Selected = (Quality)Mathf.Clamp(Read("Quality"), 0, 3);
            Contrast = Read("Contrast") == 1;
            Steady = Read("Steady") == 1;
            LargeText = Read("Text") == 1;
            Invert = Read("Invert") == 1;
            LookSpeed = Mathf.Clamp(Read("Look", 2), 0, 4);
            Apply();
        }

        internal static void Change(int option)
        {
            switch (option)
            {
                case 0: Selected = (Quality)(((int)Selected + 1) % 4); Apply(); break;
                case 1: LargeText = !LargeText; break;
                case 2: Contrast = !Contrast; break;
                case 3: Steady = !Steady; break;
                case 4: LookSpeed = (LookSpeed + 1) % 5; break;
                case 5: Invert = !Invert; break;
                case 6: Metrics = !Metrics; return;
                default: return;
            }
            changed = true;
        }

        internal static void Save()
        {
            if (!changed || Application.isBatchMode || EncounterSession.AutomatedRun) return;
            PlayerPrefs.SetInt(Key("Quality"), (int)Selected);
            PlayerPrefs.SetInt(Key("Text"), LargeText ? 1 : 0);
            PlayerPrefs.SetInt(Key("Contrast"), Contrast ? 1 : 0);
            PlayerPrefs.SetInt(Key("Steady"), Steady ? 1 : 0);
            PlayerPrefs.SetInt(Key("Look"), LookSpeed);
            PlayerPrefs.SetInt(Key("Invert"), Invert ? 1 : 0);
            PlayerPrefs.Save();
            changed = false;
        }

        internal static void SetWindowsFrameLimit(int limit)
        {
            windowsFrameLimit = limit;
            // Set the cap before releasing sync. Leave the swap chain alone when nothing changed.
            int target = limit > 0 ? limit : -1;
            int sync = limit > 0 ? 0 : 1;
            if (Application.targetFrameRate != target) Application.targetFrameRate = target;
            if (QualitySettings.vSyncCount != sync) QualitySettings.vSyncCount = sync;
        }

        private static void Apply()
        {
            int memory = SystemInfo.systemMemorySize;
            int video = SystemInfo.graphicsMemorySize;
            bool windows = Application.platform == RuntimePlatform.WindowsPlayer;
            Effective = Selected != Quality.Automatic ? Selected :
                (memory > 0 && memory <= 4096) || (windows && video > 0 && video <= 2048) ? Quality.Economy :
                Application.isMobilePlatform || (memory > 0 && memory <= 8192)
                    || (windows && video > 0 && video <= 4096) ? Quality.Balanced : Quality.Detail;
            bool low = Effective == Quality.Economy, high = Effective == Quality.Detail;
            if (windows) SetWindowsFrameLimit(windowsFrameLimit);
            else
            {
                if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
                int target = low ? 30 : 60;
                if (Application.targetFrameRate != target) Application.targetFrameRate = target;
            }
            QualitySettings.lodBias = low ? .8f : high ? 1.2f : 1f;
            if (!pipeline) return;
            // Spatial coverage only. No previous-frame colour at moving silhouettes.
            int coverage = high ? 4 : low ? 1 : 2;
            if (windows && pipeline.msaaSampleCount != coverage) pipeline.msaaSampleCount = coverage;
            // Keep the local beam and street shadows on large surfaces spanning several lit rooms.
            if (windows) pipeline.maxAdditionalLightsCount = low ? lightLimit : 8;
            pipeline.renderScale = low ? .7f : high ? 1f : .9f;
            pipeline.shadowDistance = low ? 24f : high ? 95f : 56f;
        }

        internal static void Restore()
        {
            Save();
            if (pipeline) { pipeline.renderScale = scale; pipeline.shadowDistance = shadow; pipeline.msaaSampleCount = samples; pipeline.maxAdditionalLightsCount = lightLimit; }
            QualitySettings.lodBias = lod;
            QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = rate;
        }
    }
}
