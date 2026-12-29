using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    public static class BuildWindows
    {
        public static void Build() => BuildRelease("Builds/Windows-Polish");
        public static void BuildEdition() => BuildRelease("Builds/Windows-Edition");

        private static void BuildRelease(string dir)
        {
            Directory.CreateDirectory(dir);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Arena.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(dir, "ZombieSurvivor.exe"),
                options = BuildOptions.None
            });
            Debug.Log($"WINDOWS BUILD {result.summary.result} bytes={result.summary.totalSize}");
            if (result.summary.result != BuildResult.Succeeded)
                throw new Exception($"Windows build failed: {result.summary.result}");
        }

        public static void BuildDevelopmentBench()
        {
            string dir = "Builds/Windows-DevBench";
            Directory.CreateDirectory(dir);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Arena.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(dir, "ZombieSurvivor.exe"),
                options = BuildOptions.Development
            });
            Debug.Log($"WINDOWS DEV BENCH BUILD {result.summary.result} bytes={result.summary.totalSize}");
            if (result.summary.result != BuildResult.Succeeded)
                throw new Exception($"Windows dev bench build failed: {result.summary.result}");
        }
    }
}
