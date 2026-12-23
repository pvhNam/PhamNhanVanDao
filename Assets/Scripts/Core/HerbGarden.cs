using System;
using PhamNhanVanDao.Player;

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

        internal bool Tend(int i, HeroBag bag, long now)
        {
            switch (Stage(i, now))
            {
                case Crop.Empty:
                    readyAt[i] = now + GrowMs;
                    return true;
                case Crop.Ripe:
                    if (bag.herbs > int.MaxValue - Yield) return false;
                    bag.herbs += Yield;
                    readyAt[i] = -1;
                    return true;
                default:
                    return false;
            }
        }

        internal bool CanBrew(HeroBag bag) => !Brewing && bag.herbs >= Cost && bag.pills < int.MaxValue;

        internal bool StartBrew(HeroBag bag, long now)
        {
            if (!CanBrew(bag)) return false;
            bag.herbs -= Cost;
            brewUntil = now + BrewMs;
            return true;
        }

        internal bool FinishBrew(HeroBag bag, long now)
        {
            if (!Brewing || now < brewUntil || bag.pills == int.MaxValue) return false;
            brewUntil = 0;
            ++bag.pills;
            return true;
        }
    }
}
