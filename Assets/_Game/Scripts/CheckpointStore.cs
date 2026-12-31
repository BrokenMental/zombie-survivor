using System;
using System.IO;
using UnityEngine;

namespace ZombieSurvivor
{
    // This is the state on arrival, before this district's pickups, enemies or timers have advanced.
    [Serializable]
    internal sealed class ArrivalCheckpoint
    {
        // JsonUtility expands a null nested class into a zero-filled object.
        // An explicit discriminator also keeps pre-campaign version 1 saves readable.
        public bool isShelter;
        public ShelterProgress shelter;
        public int version;
        public long revision;
        public ArenaDistrict.Theme theme;
        public Vector3 start;
        public Vector3 destination;
        public bool received;
        public bool intro;
        public int bags;
        public Clothing owned, worn;
        public InventoryItem[] items, progress;

        internal bool Valid()
        {
            if (version != 1 || revision <= 0 || revision == long.MaxValue
                || !Enum.IsDefined(typeof(ArenaDistrict.Theme), theme) || (intro && theme != ArenaDistrict.Theme.SeasidePromenade)
                || bags < 0 || bags > 1024 || (owned & ~(Clothing)15) != 0 || (worn & ~owned) != 0
                || items == null || items.Length > (bags + 1) * SurvivorInventory.Columns
                || progress == null || progress.Length > 1 || (progress.Length > 0 && progress[0] != InventoryItem.RoomKey))
                return false;
            foreach (var item in items)
                if (!Enum.IsDefined(typeof(InventoryItem), item) || item is InventoryItem.Bag or InventoryItem.RoomKey
                    or InventoryItem.Cap or InventoryItem.Shoes or InventoryItem.Outfit
                    or InventoryItem.ShopKey or InventoryItem.HouseKey) return false;
            var size = ArenaDistrict.SizeFor(theme);
            bool Inside(Vector3 p) => Mathf.Abs(p.x) <= size.x / 2 && Mathf.Abs(p.z) <= size.y / 2 && Mathf.Abs(p.y) < 50;
            return Inside(start) && Inside(destination);
        }
    }

    internal sealed class CheckpointStore
    {
        private readonly string folder;
        private readonly CampaignSettings rules;
        private bool Accept(ArrivalCheckpoint data) => data != null && data.Valid()
            && (rules == null ? !data.isShelter : data.isShelter && data.shelter != null && data.shelter.Valid(rules));
        private int currentSlot = -1;
        private bool newerFormat;
        internal ArrivalCheckpoint Latest { get; private set; }
        internal bool Recovered { get; private set; }
        internal bool Unavailable { get; private set; }
        private string FileName(int slot) => Path.Combine(folder, $"arrival-{slot}.json");

        internal CheckpointStore(string directory) : this(directory, null) { }

        internal CheckpointStore(string directory, CampaignSettings rules)
        {
            this.rules = rules;
            folder = directory;
            for (int slot = 0; slot < 2; slot++)
            {
                try
                {
                    string file = FileName(slot);
                    if (!File.Exists(file)) continue;
                    if (new FileInfo(file).Length > 65536) { Unavailable = true; continue; }
                    var data = JsonUtility.FromJson<ArrivalCheckpoint>(File.ReadAllText(file));
                    if (data != null && data.version > 1) newerFormat = true;
                    if (!Accept(data)) { Unavailable = true; continue; }
                    if (Latest != null && Latest.revision >= data.revision) continue;
                    Latest = data;
                    currentSlot = slot;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Unavailable = true;
                }
            }
            Recovered = Latest != null && Unavailable;
            if (Recovered && !newerFormat) Unavailable = false;
        }

        // Write only the inactive slot. A crash during the write leaves the last good arrival untouched.
        internal bool Write(ArrivalCheckpoint data)
        {
            if (newerFormat) return false;
            data.version = 1;
            data.revision = (Latest?.revision ?? 0) + 1;
            if (!Accept(data)) return false;
            int slot = currentSlot == 0 ? 1 : 0;
            try
            {
                Directory.CreateDirectory(folder);
                string json = JsonUtility.ToJson(data);
                using (var stream = new FileStream(FileName(slot), FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.ReadAllText(FileName(slot)) != json) return false;
                currentSlot = slot;
                Latest = data;
                Unavailable = Recovered = false;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Checkpoint unavailable ({ex.GetType().Name})");
                return false;
            }
        }
    }
}
