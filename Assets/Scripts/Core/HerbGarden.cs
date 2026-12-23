using System;
using PhamNhanVanDao.Items;

namespace PhamNhanVanDao.Core
{
    [Serializable]
    internal sealed class HerbGarden
    {
        internal const int Plots = 5, Yield = 3, Cost = 3;
        internal const int GrowMs = 30000, BrewMs = 6000;
        internal static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // Zero gives both existing and new characters a ripe first crop.
        // -1 is fallow. Positive times survive leaving the scene or the game.
        public long[] readyAt = new long[Plots];
        public long brewUntil;
        internal bool Brewing => brewUntil > 0;

        internal void Validate()
        {
            if (readyAt?.Length != Plots) Array.Resize(ref readyAt, Plots);
            long now = Now;
            for (int i = 0; i < Plots; ++i)
                readyAt[i] = Math.Clamp(readyAt[i], -1, now + GrowMs);
            brewUntil = Math.Clamp(brewUntil, 0, now + BrewMs);
        }

        internal enum Crop { Empty, Sprout, Leaf, Ripe }

        internal Crop Stage(int i, long now)
        {
            long remaining = readyAt[i] - now;
            if (readyAt[i] < 0) return Crop.Empty;
            if (remaining <= 0) return Crop.Ripe;
            return remaining > GrowMs/2 ? Crop.Sprout : Crop.Leaf;
        }

        private static int Limit(string id) => ItemBook.Find(id)?.maxStack ?? 0;

        internal bool CanHarvest(Inventory bag) => bag.Count(Inventory.LinhThao) <= Limit(Inventory.LinhThao) - Yield;
        internal bool RoomForPill(Inventory bag) => bag.Count(Inventory.KhinhThanDan) < Limit(Inventory.KhinhThanDan);

        internal bool Tend(int i, Inventory bag, long now)
        {
            switch (Stage(i, now))
            {
                case Crop.Empty:
                    readyAt[i] = now + GrowMs;
                    return true;
                case Crop.Ripe:
                    if (!CanHarvest(bag)) return false;
                    bag.Add(Inventory.LinhThao, Yield, Limit(Inventory.LinhThao));
                    readyAt[i] = -1;
                    return true;
                default:
                    return false;
            }
        }

        internal bool CanBrew(Inventory bag) => !Brewing && bag.Count(Inventory.LinhThao) >= Cost && RoomForPill(bag);

        internal bool StartBrew(Inventory bag, long now)
        {
            if (!CanBrew(bag)) return false;
            bag.Remove(Inventory.LinhThao, Cost);
            brewUntil = now + BrewMs;
            return true;
        }

        internal bool FinishBrew(Inventory bag, long now)
        {
            if (!Brewing || now < brewUntil || !RoomForPill(bag)) return false;
            brewUntil = 0;
            bag.Add(Inventory.KhinhThanDan, 1, Limit(Inventory.KhinhThanDan));
            return true;
        }
    }
}
