using System;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace ZombieSurvivor
{
    // Development builds only. Reports application frame intervals, not GPU timings.
    public sealed class DevelopmentMetrics : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Debug.isDebugBuild)
                new GameObject("Development Metrics").AddComponent<DevelopmentMetrics>();
        }
        private EncounterSession session;
        private readonly List<float> frames = new List<float>(4096);
        private float nextReport;
        private int peakEnemies;
        private EncounterSession.SessionState lastState;
        private bool stress;
        private bool soak;
        private bool nightBench;
        private string benchCapturePath;

        private IEnumerator Start()
        {
            yield return null;
            session = FindAnyObjectByType<EncounterSession>();
            nextReport = Time.realtimeSinceStartup + 30;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-zs-night-bench") nightBench = true;
                else if (args[i] == "-zs-bench-capture" && i + 1 < args.Length) benchCapturePath = args[++i];
            }
            if (nightBench)
            {
                yield return RunNightBench();
                yield break;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                stress = intent.Call<bool>("getBooleanExtra", "zs_stress", false);
                soak = intent.Call<bool>("getBooleanExtra", "zs_soak", false);
            }
#endif
            if (stress)
            {
                session.Restart();
                session.Weapons.SuppressAttacksForBenchmark = true;
                session.Advance(120);
                session.enabled = false;
                session.PlayerHealth.ResetHealth(1000000000, 0);
                Debug.Log("ZS_STRESS development-only: frozen session clock, attacks disabled, high health, target 100 enemies");
            }
            else if (soak)
            {
                session.Restart();
                session.PlayerHealth.ResetHealth(1000000000, 0);
                Debug.Log("ZS_SOAK development-only: high health for real-time 180-second lifecycle verification; not a balance test");
            }
        }
        private void Update()
        {
            if (session == null) return;
            if (stress)
                while (session.ActiveCount < 100)
                    if (!session.TrySpawn()) break;
            if (session.IsRunning)
            {
                frames.Add(Time.unscaledDeltaTime * 1000);
                peakEnemies = Mathf.Max(peakEnemies, session.ActiveCount);
            }
            if (Time.realtimeSinceStartup >= nextReport || session.State != lastState)
            {
                if (frames.Count > 0)
                {
                    frames.Sort();
                    float sum = 0;
                    foreach (float frame in frames) sum += frame;
                    float p95 = frames[Mathf.Min(frames.Count - 1, Mathf.FloorToInt(frames.Count * .95f))];
                    Debug.Log($"ZS_METRICS stress={stress} soak={soak} state={session.State} elapsed={session.Elapsed:F2} hp={session.PlayerHealth.Current} kills={session.Kills} enemies={session.ActiveCount} spawned={session.SpawnedCount} deferred={session.DeferredSpawns} peakEnemies={peakEnemies} samples={frames.Count} meanMs={sum / frames.Count:F2} p95Ms={p95:F2} memoryMB={Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F1}");
                    frames.Clear();
                    peakEnemies = 0;
                }
                lastState = session.State;
                nextReport = Time.realtimeSinceStartup + 30;
            }
        }

        private IEnumerator RunNightBench()
        {
            AudioListener.pause = true;
            session.StartNewEscape();
            yield return null;
            session.SkipIntro();
            yield return new WaitForSeconds(.4f);

            var player = session.Player;
            player.transform.SetPositionAndRotation(new Vector3(17.2f, 1.025f, -3.5f), Quaternion.identity);
            Physics.SyncTransforms();
            var follow = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : null;
            if (follow != null)
            {
                follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                follow.SnapToTarget();
            }

            // Set night time (135s), disable attacks, keep player alive at low HP (20/100) to inspect low-HP HUD warning.
            typeof(EncounterSession).GetProperty("Elapsed")?.SetValue(session, 135f);
            typeof(EncounterSession).GetField("biteVignetteCompleted",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(session, true);
            if (session.Weapons != null) session.Weapons.SuppressAttacksForBenchmark = true;
            session.PlayerHealth.ResetHealth(100, 999f);
            session.PlayerHealth.TakeDamage(80);
            yield return null;

            for (int attempt = 0; attempt < 260 && session.ActiveCount < 100; attempt++)
                session.TrySpawn();

            // Warm up 15 frames so GPU/CPU timings stabilize.
            for (int i = 0; i < 15; i++) yield return null;

            var timings = new FrameTiming[1];
            var frameMs = new List<float>(90);
            double cpuSum = 0d, gpuSum = 0d;
            int timingSamples = 0;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                frameMs.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    cpuSum += timings[0].cpuFrameTime;
                    gpuSum += timings[0].gpuFrameTime;
                    timingSamples++;
                }
                if (i == 45 && !string.IsNullOrEmpty(benchCapturePath))
                    yield return CaptureFrameRgb(benchCapturePath);
            }

            frameMs.Sort();
            float sum = 0f;
            foreach (float ms in frameMs) sum += ms;
            float avg = sum / frameMs.Count;
            float p95 = frameMs[Mathf.Clamp((int)(frameMs.Count * .95f), 0, frameMs.Count - 1)];
            double cpuAvg = timingSamples > 0 ? cpuSum / timingSamples : 0d;
            double gpuAvg = timingSamples > 0 ? gpuSum / timingSamples : 0d;
            float memMB = Profiler.GetTotalAllocatedMemoryLong() / 1048576f;
            Debug.Log($"ZS_NIGHT_BENCH res={Screen.width}x{Screen.height} frames={frameMs.Count} enemies={session.ActiveCount} avgMs={avg:F2} p95Ms={p95:F2} cpuMs={cpuAvg:F2} gpuMs={gpuAvg:F2} timingSamples={timingSamples} memMB={memMB:F1}");
            Application.Quit(0);
        }

        private static IEnumerator CaptureFrameRgb(string path)
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            tex.Apply(false, false);
            var raw = tex.GetRawTextureData();
            Destroy(tex);
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Create(path))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(w);
                bw.Write(h);
                bw.Write(raw);
            }
            Debug.Log($"ZS_NIGHT_BENCH_CAPTURE path={path} size={w}x{h} bytes={raw.Length}");
        }
    }
}
