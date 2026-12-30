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
        // With an explicit comparison stage, leave all unrelated groups off.
        internal static readonly bool Edition = Array.IndexOf(Arguments, "-realism") < 0
            && (Application.platform == RuntimePlatform.WindowsPlayer
                || (Application.platform == RuntimePlatform.WindowsEditor && Array.IndexOf(Arguments, "-candidate") >= 0));
        // -realism 6 keeps the original pilot. -refine N adds the next N groups.
        internal static readonly int Refinement = Stage == 6 ? Read("-refine", 0, 8) : 0;
        internal static readonly bool Person = Edition || Stage >= 4;
        internal static readonly bool View = Edition || Stage >= 3;
        internal static readonly bool Linen = Edition || Refinement >= 2;
        internal static readonly bool Hardware = Edition || Refinement >= 2;
        // Use the previous Windows presentation as an independent performance reference.
        internal static readonly bool Finish = Edition && Array.IndexOf(Arguments, "-baseEdition") < 0;
        internal static readonly bool Surfaces = Finish && Array.IndexOf(Arguments, "-plainActors") < 0;
        internal static readonly bool Forms = Surfaces && Array.IndexOf(Arguments, "-baseForm") < 0;
        internal static readonly bool DistrictDetail = Finish && Array.IndexOf(Arguments, "-baseDistrict") < 0;
        internal static readonly bool SoftContact = DistrictDetail && Array.IndexOf(Arguments, "-noSoftContact") < 0;
        internal static readonly bool StreetLighting = DistrictDetail && Array.IndexOf(Arguments, "-noStreetLighting") < 0;
        private static readonly bool Street = DistrictDetail && Array.IndexOf(Arguments, "-baseStreet") < 0;
        internal static readonly bool Park = Street && Array.IndexOf(Arguments, "-noPark") < 0;
        internal static readonly bool Wear = Street && Array.IndexOf(Arguments, "-noWear") < 0;
        internal static readonly bool LampShadows = Street && StreetLighting && Array.IndexOf(Arguments, "-noLampShadows") < 0;
        internal static readonly bool DoorLight = Street && StreetLighting && Array.IndexOf(Arguments, "-noDoorLight") < 0;
        internal static readonly bool Lighting = Finish || Refinement >= 1;
        internal static readonly bool Facades = Finish || Refinement >= 2;
        internal static readonly bool Breeze = Finish || Refinement >= 8;
        // Per-effect switches let us compare the same camera frame without changing exposure.
        internal static readonly Vector4 ScreenEffects = new(
            Array.IndexOf(Arguments, "-noCavity") >= 0 ? 0 : SoftContact ? 2 : 1,
            Array.IndexOf(Arguments, "-noFocus") < 0 ? 1 : 0,
            Array.IndexOf(Arguments, "-noAir") < 0 ? 1 : 0,
            Array.IndexOf(Arguments, "-noShafts") < 0 ? 1 : 0);
        internal static readonly bool Materials = Refinement >= 2;
        internal static readonly bool Anatomy = Edition || Refinement >= 3;
        internal static readonly bool Motion = Edition || Refinement >= 4;
        internal static readonly bool Horde = Edition || Refinement >= 5;
        internal static readonly bool CameraWork = Edition || Refinement >= 6;
        internal static readonly bool Vehicles = Finish || Refinement >= 7;
        internal static readonly bool CarBody = Vehicles || Stage >= 6;
        internal static readonly bool Atmosphere = Refinement >= 8;
        internal static readonly bool Skeleton = Anatomy && Array.IndexOf(Arguments, "-humanoid") >= 0;
        internal static readonly float FillReduction = Stage >= 1 ? Read("-fillReduction", 25, 50) * .01f : 0f;
        internal static readonly bool Contacts = (Finish || Stage >= 1) && Array.IndexOf(Arguments, "-noContacts") < 0;
        internal static readonly bool SunShadows = Contacts && Array.IndexOf(Arguments, "-nearShadows") >= 0;
        internal static readonly float Lead = View ? Read("-leadCm", 10, 20) * .01f : 0f;
        internal static readonly float WallDelay = View ? Read("-wallMs", 100, 100) * .001f : .06f;
        private static readonly bool WalkerOnly = Array.IndexOf(Arguments, "-walkerOnly") >= 0;
        internal static bool Detailed(EnemySettings.EnemyKind kind) =>
            (Edition || Stage >= 5) && (!WalkerOnly || kind == EnemySettings.EnemyKind.Walker);

        private static int Read(string key, int fallback, int maximum)
        {
            int index = Array.IndexOf(Arguments, key);
            return index >= 0 && index + 1 < Arguments.Length && int.TryParse(Arguments[index + 1], out int value)
                ? Mathf.Clamp(value, 0, maximum) : fallback;
        }
    }
}
