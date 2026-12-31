using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    // Only rebind gameplay actions. Keep navigation, movement and accessibility shortcuts available.
    internal static class ActionBindings
    {
        private static readonly Key[] defaults = { Key.F, Key.G, Key.X, Key.LeftCtrl, Key.C, Key.Space, Key.Z };
        private static readonly string[] labels = { "F", "G", "X", "Ctrl", "C", "Space", "Z" };
        private static readonly Key[] keys = (Key[])defaults.Clone();
        private static readonly string[] names = (string[])labels.Clone();
        internal static int Count => keys.Length;
        internal static string Name(int slot) => names[slot];
        private static string Preference(int index) => $"ActionKey.{index}";

        internal static bool ThrowShortcutAvailable => System.Array.IndexOf(keys, Key.B) < 0;

        internal static Key Resolve(Key action)
        {
            int i = System.Array.IndexOf(defaults, action);
            return i < 0 ? action : keys[i];
        }

        internal static string Label(string action)
        {
            int i = System.Array.IndexOf(labels, action);
            return i < 0 ? action : names[i];
        }

        internal static void Load()
        {
            Reset();
            if (Application.isBatchMode) return;
            for (int i = 0; i < Count; i++)
                // An older profile may already use Z. Keep the swapped key in the new slot.
                Assign(i, (Key)PlayerPrefs.GetInt(Preference(i), (int)keys[i]));
        }

        internal static void Save()
        {
            if (Application.isBatchMode || EncounterSession.AutomatedRun) return;
            for (int i = 0; i < Count; i++) PlayerPrefs.SetInt(Preference(i), (int)keys[i]);
            PlayerPrefs.Save();
        }

        internal static void Reset()
        {
            System.Array.Copy(defaults, keys, Count);
            System.Array.Copy(labels, names, Count);
        }

        internal static bool Assign(int slot, Key key)
        {
            if (key == Key.RightCtrl) key = Key.LeftCtrl;
            if (key != Key.Space && key != Key.LeftCtrl && (key < Key.A || key > Key.Z
                || key is Key.W or Key.A or Key.S or Key.D or Key.Q or Key.E or Key.I
                or Key.M or Key.L or Key.J or Key.K or Key.T or Key.R)) return false;
            int previous = System.Array.IndexOf(keys, key);
            if (previous >= 0 && previous != slot)
            {
                keys[previous] = keys[slot];
                names[previous] = names[slot];
            }
            keys[slot] = key;
            names[slot] = key == Key.LeftCtrl ? "Ctrl" : key.ToString();
            return true;
        }
    }
}
