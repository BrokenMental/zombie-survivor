using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    internal static class AudioCredits
    {
        [PostProcessBuild]
        private static void IncludeCredits(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows) return;
            const string file = "AUDIO_CREDITS.txt";
            File.Copy(Path.Combine(Application.dataPath, "..", "docs", file),
                Path.Combine(Path.GetDirectoryName(buildPath), file), overwrite: true);
        }
    }
}
