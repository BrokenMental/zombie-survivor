using System.Collections.Generic;

namespace ZombieSurvivor
{
    internal enum InventoryItem
    {
        Battery, Medkit, Decoy, Cloth, Brochure, RoomKey, Bag, Outfit, Cap, Shoes, Fuel, Water, Snack,
        ShopKey, HouseKey, TraumaKit, RepairKit, Stone
    }

    [System.Flags]
    internal enum Clothing { None = 0, Cap = 1, Jacket = 2, Trousers = 4, Shoes = 8 }

    internal sealed class SurvivorInventory
    {
        internal const int Columns = 4;
        internal static bool CanUse(InventoryItem item) =>
            item is InventoryItem.Battery or InventoryItem.Medkit or InventoryItem.Decoy or InventoryItem.Water
                or InventoryItem.Snack or InventoryItem.TraumaKit or InventoryItem.Stone;
        private readonly List<InventoryItem> items = new();
        private readonly List<InventoryItem> progress = new();
        internal IReadOnlyList<InventoryItem> Items => items;
        internal IReadOnlyList<InventoryItem> Progress => progress;
        internal Clothing Owned { get; private set; }
        internal Clothing Worn { get; private set; }

        internal bool Toggle(Clothing piece)
        {
            if (piece == Clothing.None || (Owned & piece) != piece) return false;
            Worn ^= piece;
            return true;
        }

        private int bags;
        internal bool HasBag => bags > 0;
        internal bool HasSpareBag => bags > 1;
        internal int Capacity => (1 + bags) * Columns;
        internal bool IsFull => items.Count >= Capacity;

        internal bool TryCollect(InventoryItem item)
        {
            switch (item)
            {
                case InventoryItem.Bag:
                    bags++;
                    return true;
                case InventoryItem.Cap:
                case InventoryItem.Shoes:
                case InventoryItem.Outfit:
                    Clothing pieces = Pieces(item);
                    Owned |= pieces;
                    Worn |= pieces;
                    return true;
                case InventoryItem.RoomKey:
                case InventoryItem.ShopKey:
                case InventoryItem.HouseKey:
                    if (!progress.Contains(item)) progress.Add(item);
                    return true;
                default:
                    if (IsFull) return false;
                    items.Add(item);
                    return true;
            }
        }

        internal static Clothing Pieces(InventoryItem item) => item switch
        {
            InventoryItem.Cap => Clothing.Cap,
            InventoryItem.Shoes => Clothing.Shoes,
            InventoryItem.Outfit => Clothing.Jacket | Clothing.Trousers,
            _ => Clothing.None
        };

        internal bool CanRemoveBag => bags > 0 && items.Count <= Capacity - Columns;

        internal bool Release(InventoryItem item, int slot)
        {
            if (item == InventoryItem.Bag)
            {
                if (!CanRemoveBag) return false;
                bags--;
                return true;
            }
            var pieces = Pieces(item);
            if (pieces != Clothing.None)
            {
                if ((Owned & pieces) != pieces) return false;
                Owned &= ~pieces;
                Worn &= ~pieces;
                return true;
            }
            if (progress.Remove(item)) return true;
            if (slot < 0 || slot >= items.Count || items[slot] != item) return false;
            items.RemoveAt(slot);
            return true;
        }

        // Both items occupy one general slot, including when the bag is full.
        internal bool ExchangeBattery() => ExchangeSupply(InventoryItem.Battery, InventoryItem.TraumaKit);

        internal bool ExchangeSupply(InventoryItem payment, InventoryItem reward)
        {
            int slot = items.IndexOf(payment);
            if (slot < 0) return false;
            items[slot] = reward;
            return true;
        }

        internal bool HasProgress(InventoryItem item) => progress.Contains(item);
        internal void LeaveDistrict()
        {
            progress.Remove(InventoryItem.ShopKey);
            progress.Remove(InventoryItem.HouseKey);
        }
        internal int Count(InventoryItem item)
        {
            int count = 0;
            foreach (var carried in items)
                if (carried == item) count++;
            return count;
        }

        internal int IndexOf(InventoryItem item) => items.IndexOf(item);
        internal void ConsumeAt(int index) => items.RemoveAt(index);

        internal void Capture(ArrivalCheckpoint data)
        {
            data.bags = bags;
            data.owned = Owned;
            data.worn = Worn;
            data.items = items.ToArray();
            data.progress = progress.ToArray();
        }

        internal void Restore(ArrivalCheckpoint data)
        {
            Reset();
            bags = data.bags;
            Owned = data.owned;
            Worn = data.worn;
            items.AddRange(data.items);
            progress.AddRange(data.progress);
        }

        internal void Reset()
        {
            Owned = Worn = Clothing.None;
            bags = 0;
            items.Clear();
            progress.Clear();
        }

        internal static string Name(InventoryItem item) => item switch
        {
            InventoryItem.Battery => "건전지",
            InventoryItem.Fuel => "연료통",
            InventoryItem.RepairKit => "수리 공구",
            InventoryItem.Water => "생수",
            InventoryItem.Snack => "간식",
            InventoryItem.ShopKey => "23번 상점 키",
            InventoryItem.HouseKey => "5번 주택 키",
            InventoryItem.TraumaKit => "특수 구급함",
            InventoryItem.Medkit => "응급 키트",
            InventoryItem.Decoy => "소음 유인기",
            InventoryItem.Stone => "돌멩이",
            InventoryItem.Cap => "야구 모자",
            InventoryItem.Shoes => "운동화",
            InventoryItem.Outfit => "외출복",
            InventoryItem.Cloth => "천 조각",
            InventoryItem.Brochure => "호텔 안내 책자",
            InventoryItem.RoomKey => "501호 객실 키",
            InventoryItem.Bag => "가방",
            _ => string.Empty
        };
    }
}
