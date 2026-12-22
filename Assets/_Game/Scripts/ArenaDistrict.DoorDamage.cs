using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private readonly Dictionary<(float width, float height, float pivot, int stage, bool glass), Mesh> damagedPanels = new();

        public sealed partial class BuildingDoor
        {
            internal const int StrikeDamage = MaxHealth / 3;
            internal bool HasOpening { get; private set; }
            internal bool IsDamaged => Health > 0 && Health < MaxHealth;
            internal Vector3 Normal => hinge.forward;
            internal Vector3 Passage => hinge.TransformPoint(panelCenter);
            private ArenaDistrict owner;
            private Vector3 panelCenter, panelSize;
            private MeshFilter panel;
            private Mesh intact;
            private Transform glazing;
            private BoxCollider[] rim;

            private void RememberPanel(ArenaDistrict district)
            {
                owner = district;
                panelCenter = blocker.center;
                panelSize = blocker.size;
                panel = hinge.GetComponent<MeshFilter>();
                intact = panel.sharedMesh;
                if (hinge.childCount > 0) glazing = hinge.GetChild(0);
            }

            private void ShowDamage()
            {
                int stage = HasOpening ? 3 : Health <= StrikeDamage ? 2 : 1;
                var key = (panelSize.x, panelSize.y, panelCenter.x, stage, glazing != null);
                if (!owner.damagedPanels.TryGetValue(key, out var mesh))
                {
                    mesh = owner.KeepDistrict(ArenaModels.DamagedPanel(panelSize, panelCenter.x, stage, glazing != null));
                    owner.damagedPanels.Add(key, mesh);
                }
                panel.sharedMesh = mesh;
                if (glazing != null) glazing.gameObject.SetActive(false);
            }

            private void MakeOpening()
            {
                HasOpening = true;
                // A standing capsule cannot pass under this lintel. The crouched traversal and sight rays fit.
                float edge = ArenaModels.BreachEdge(panelSize.x);
                float top = panelSize.y - ArenaModels.BreachTop;
                blocker.size = new Vector3(panelSize.x, top, panelSize.z);
                blocker.center = new Vector3(panelCenter.x, panelSize.y - top * .5f, 0);
                rim ??= new[] { hinge.gameObject.AddComponent<BoxCollider>(), hinge.gameObject.AddComponent<BoxCollider>(),
                    hinge.gameObject.AddComponent<BoxCollider>() };
                for (int i = 0; i < 3; i++)
                {
                    var piece = rim[i];
                    piece.size = i < 2 ? new Vector3(edge, ArenaModels.BreachTop, panelSize.z)
                        : new Vector3(panelSize.x, ArenaModels.BreachSill, panelSize.z);
                    piece.center = i < 2 ? new Vector3(panelCenter.x + (i == 0 ? -1 : 1) * (panelSize.x - edge) * .5f,
                        ArenaModels.BreachTop * .5f, 0) : new Vector3(panelCenter.x, ArenaModels.BreachSill * .5f, 0);
                    piece.enabled = true;
                }
            }

            private void RestorePanel()
            {
                HasOpening = false;
                blocker.center = panelCenter;
                blocker.size = panelSize;
                if (rim != null) foreach (var piece in rim) piece.enabled = false;
                panel.sharedMesh = intact;
                if (glazing != null) glazing.gameObject.SetActive(true);
            }
        }
    }

    internal static partial class ArenaModels
    {
        internal const float BreachTop = 1.72f, BreachSill = .18f;
        internal static float BreachEdge(float width) => Mathf.Max(.05f, (width - 1.08f) * .5f);

        internal static Mesh DamagedPanel(Vector3 size, float center, int stage, bool glass)
        {
            var m = new ModelBuilder();
            float w = size.x, h = size.y, edge = BreachEdge(w);
            var trim = glass ? Paint.Denim : Paint.Rust;
            var torn = glass ? Paint.Silver : Paint.Amber;
            float low = stage == 3 ? BreachSill : stage == 2 ? .61f : .95f;
            float high = stage == 3 ? BreachTop : stage == 2 ? 1.54f : 1.31f;
            float gap = stage == 3 ? w - 2 * edge : w * (stage == 2 ? .49f : .17f);
            float width = (w - gap) * .5f;
            m.Box(center, low * .5f, 0, w - .03f, low - .01f, .104f, trim, .01f);
            m.Box(center, (h + high) * .5f, 0, w - .03f, h - high - .015f, .104f, trim, .01f);
            // Retain the kick plate and the surviving top edge of the inset panel.
            float plate = Mathf.Min(.21f, low * .62f);
            m.RoundedBox(center, .035f + plate * .5f, 0, w - .13f, plate, .116f, Paint.Steel, .009f);
            float inset = Mathf.Min(1.84f, h - .14f) - high;
            if (inset > .065f)
                m.Box(center, high + inset * .5f, 0, w - .32f, inset - .02f, .119f, Paint.Navy, .008f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = center + sign * (w - width) * .5f;
                m.Box(x, (low + high) * .5f, 0, width - .02f, high - low, .104f, trim, .008f);
                m.Box(center + sign * (w * .5f - .036f), h * .5f, 0, .036f, h - .035f, .114f, Paint.Boots, .008f);
                for (int j = 0; j < 7; j++)
                {
                    float length = (.024f + ((j * 5 + sign + 2) % 7) * .012f) * (stage == 3 ? .58f : 1f);
                    var tooth = new Vector3(center + sign * gap * .5f, low + (j + .5f) * (high - low) / 7f, 0);
                    int start = m.VertexCount;
                    m.Box(tooth.x - sign * length * .32f, tooth.y, 0, length, (high - low) / 8f, .09f,
                        j % 3 == 0 ? torn : trim, .006f);
                    m.RotateFrom(start, tooth, Quaternion.Euler(0, 0, sign * (j % 2 == 0 ? 15f : -19f)));
                }
                for (int j = 0; j < 9; j++)
                {
                    float x1 = center + gap * ((j + .5f) / 9 - .5f);
                    float len = .035f + ((j * 7 + sign + 2) % 9) * (stage == 3 ? .005f : .014f);
                    float y = sign > 0 ? high : low;
                    int start = m.VertexCount;
                    m.Box(x1, y - sign * len * .36f, 0,
                        gap / 9.15f, len, .081f, j % 4 == 0 ? torn : trim, .005f);
                    m.RotateFrom(start, new Vector3(x1, y, 0), Quaternion.Euler(0, 0, (j % 3 - 1) * 18f));
                }
                for (int k = 0; k < 3; k++)
                {
                    float y = sign > 0 ? high : low;
                    float run = Mathf.Min(.24f, (sign > 0 ? h - high : low) * .66f);
                    float crackX = center + gap * (.32f * (k - 1));
                    int start = m.VertexCount;
                    m.Box(crackX, y + sign * run * .5f, 0, .012f, run, .124f, Paint.Boots);
                    m.RotateFrom(start, new Vector3(crackX, y, 0), Quaternion.Euler(0, 0, sign * (k == 1 ? 23f : -34f)));
                }
            }
            if (stage != 3)
            {
                m.RoundedBox(center + w * .5f - .12f, .98f, 0f, .06f, .13f, .158f, Paint.Boots, .015f);
                m.RoundedBox(center + w * .5f - .12f, 1f, 0f, .046f, .046f, .20f, Paint.Amber, .01f);
            }
            return m.Build("Damaged door " + stage);
        }
    }
}
