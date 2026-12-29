using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Opt in for a single comparison run. Never persist experimental values to PlayerPrefs.
    internal static class VisualTrial
    {
        private static readonly string[] Arguments = Environment.GetCommandLineArgs();
        internal static readonly int Stage = Application.platform == RuntimePlatform.WindowsPlayer
            || Application.platform == RuntimePlatform.WindowsEditor ? Read("-realism", 0, 6) : 0;
        // -realism 6 keeps the original pilot. -refine N adds the next N groups.
        internal static readonly int Refinement = Stage == 6 ? Read("-refine", 0, 8) : 0;
        internal static readonly bool Lighting = Refinement >= 1;
        internal static readonly bool Materials = Refinement >= 2;
        internal static readonly bool Anatomy = Refinement >= 3;
        internal static readonly bool Motion = Refinement >= 4;
        internal static readonly bool Horde = Refinement >= 5;
        internal static readonly bool CameraWork = Refinement >= 6;
        internal static readonly bool Vehicles = Refinement >= 7;
        internal static readonly bool Atmosphere = Refinement >= 8;
        internal static readonly bool Skeleton = Anatomy && Array.IndexOf(Arguments, "-humanoid") >= 0;
        internal static readonly float FillReduction = Stage >= 1 ? Read("-fillReduction", 25, 50) * .01f : 0f;
        internal static readonly bool Contacts = Stage >= 1 && Array.IndexOf(Arguments, "-noContacts") < 0;
        internal static readonly bool SunShadows = Contacts && Array.IndexOf(Arguments, "-nearShadows") >= 0;
        internal static readonly float Lead = Stage >= 3 ? Read("-leadCm", 10, 20) * .01f : 0f;
        internal static readonly float WallDelay = Stage >= 3 ? Read("-wallMs", 100, 100) * .001f : .06f;
        private static readonly bool WalkerOnly = Array.IndexOf(Arguments, "-walkerOnly") >= 0;
        internal static bool Detailed(EnemySettings.EnemyKind kind) =>
            Stage >= 5 && (!WalkerOnly || kind == EnemySettings.EnemyKind.Walker);

        private static int Read(string key, int fallback, int maximum)
        {
            int index = Array.IndexOf(Arguments, key);
            return index >= 0 && index + 1 < Arguments.Length && int.TryParse(Arguments[index + 1], out int value)
                ? Mathf.Clamp(value, 0, maximum) : fallback;
        }
    }
}
