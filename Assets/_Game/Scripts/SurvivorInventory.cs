using System.Collections.Generic;

namespace ZombieSurvivor
{
    internal enum InventoryItem { Battery, Medkit, Decoy, Cloth, Brochure, RoomKey, Bag, Outfit }

    internal sealed class SurvivorInventory
    {
        internal const int Columns = 4;
        private readonly List<InventoryItem> items = new();
        private readonly List<InventoryItem> progress = new();
        internal IReadOnlyList<InventoryItem> Items => items;
        internal IReadOnlyList<InventoryItem> Progress => progress;
        private int bags;
        internal bool HasBag => bags > 0;
        internal int Capacity => (1 + bags) * Columns;
        internal bool IsFull => items.Count >= Capacity;

        internal bool TryCollect(InventoryItem item)
        {
            switch (item)
            {
                case InventoryItem.Bag:
                    bags++;
                    return true;
                case InventoryItem.Outfit:
                case InventoryItem.RoomKey:
                    if (!progress.Contains(item)) progress.Add(item);
                    return true;
                default:
                    if (IsFull) return false;
                    items.Add(item);
                    return true;
            }
        }

        internal bool HasProgress(InventoryItem item) => progress.Contains(item);
        internal int Count(InventoryItem item)
        {
            int count = 0;
            foreach (var carried in items)
                if (carried == item) count++;
            return count;
        }

        internal int IndexOf(InventoryItem item) => items.IndexOf(item);
        internal void ConsumeAt(int index) => items.RemoveAt(index);

        internal void Reset()
        {
            bags = 0;
            items.Clear();
            progress.Clear();
        }

        internal static string Name(InventoryItem item) => item switch
        {
            InventoryItem.Battery => "건전지",
            InventoryItem.Medkit => "응급 키트",
            InventoryItem.Decoy => "소음 유인기",
            InventoryItem.Outfit => "외출복",
            InventoryItem.Cloth => "천 조각",
            InventoryItem.Brochure => "호텔 안내 책자",
            InventoryItem.RoomKey => "501호 객실 키",
            InventoryItem.Bag => "가방",
            _ => string.Empty
        };
    }
}
