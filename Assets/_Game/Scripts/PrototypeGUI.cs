using System;
using UnityEngine;

namespace ZombieSurvivor
{
    // Shared logical coordinates keep prototype controls readable on high-density phones.
    public readonly struct PrototypeGUI : IDisposable
    {
        private readonly Matrix4x4 previous;
        private static Rect Safe => Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
        private static float Scale => Mathf.Min(Safe.width / 480f, Safe.height / 360f);
        public static float Width => Safe.width / Scale;
        public static float Height => Safe.height / Scale;
        public static Rect SwitchButton => new Rect(Width - 132, Height - 94, 116, 64);
        public static Rect RollButton => new Rect(Width - 132, Height - 170, 116, 64);
        public static Rect JumpButton => new Rect(Width - 132, Height - 246, 116, 64);
        public static Rect SettingsButton => new Rect(Width - 112, 16, 96, 35);
        public PrototypeGUI(bool apply = true)
        {
            previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Safe.x, Screen.height - Safe.yMax, 0), Quaternion.identity, new Vector3(Scale, Scale, 1));
        }
        public static Vector2 FromScreen(Vector2 point) => new Vector2((point.x - Safe.x) / Scale, (Safe.yMax - point.y) / Scale);
        public void Dispose() => GUI.matrix = previous;
    }
}
