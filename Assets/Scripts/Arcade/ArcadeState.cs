using System;

namespace DungeonSkills.Arcade
{
    /// <summary>One upgrade in the Gem Clicker.</summary>
    public class ClickerUpgrade
    {
        public string Name, Description;
        public double BaseCost, CostGrowth;
        /// <summary>Chips per click added per level.</summary>
        public double ClickAdd;
        /// <summary>Chips per second added per level.</summary>
        public double RateAdd;
        /// <summary>Multiplies click power per level (Golden Touch).</summary>
        public double ClickMult = 1;
        /// <summary>Multiplies all production per level (Overclock).</summary>
        public double AllMult = 1;
        public int MaxLevel = 9999;
    }

    /// <summary>
    /// The Arcade's incremental game. Chips come from clicking the gem and from idle
    /// producers (which also earn while you're away, at half rate for up to 8 hours).
    /// Chips buy upgrades, scratch-off cards, or convert into coins at a low rate.
    /// Rebirthing resets chips and upgrades for permanent Prestige Shards (+10% each).
    /// </summary>
    [Serializable]
    public class ArcadeState
    {
        public const double ChipsPerCoin = 2000;
        public const double RebirthMinimum = 1e7;
        public const double OfflineHours = 8;

        public double Chips;
        public double TotalEarned;
        /// <summary>Earned since the last rebirth (for shard calculation).</summary>
        public double EarnedThisLife;
        public int[] Levels = new int[Upgrades.Length];
        public int Shards;
        public int Rebirths;
        public long LastSeenUnix;
        public int CardsScratched;
        public double BestScratchWin;

        public static readonly ClickerUpgrade[] Upgrades =
        {
            new ClickerUpgrade { Name = "Sharper Pick", Description = "+1 chip per click", BaseCost = 15, CostGrowth = 1.15, ClickAdd = 1 },
            new ClickerUpgrade { Name = "Miner Mole", Description = "+0.3 chips/s", BaseCost = 25, CostGrowth = 1.15, RateAdd = 0.3 },
            new ClickerUpgrade { Name = "Steam Drill", Description = "+3 chips/s", BaseCost = 300, CostGrowth = 1.15, RateAdd = 3 },
            new ClickerUpgrade { Name = "Excavator", Description = "+20 chips/s", BaseCost = 3500, CostGrowth = 1.15, RateAdd = 20 },
            new ClickerUpgrade { Name = "Gem Factory", Description = "+140 chips/s", BaseCost = 45000, CostGrowth = 1.15, RateAdd = 140 },
            new ClickerUpgrade { Name = "Crystal Reactor", Description = "+1,000 chips/s", BaseCost = 650000, CostGrowth = 1.15, RateAdd = 1000 },
            new ClickerUpgrade { Name = "Void Engine", Description = "+8,000 chips/s", BaseCost = 1.2e7, CostGrowth = 1.15, RateAdd = 8000 },
            new ClickerUpgrade { Name = "Golden Touch", Description = "x2 click power", BaseCost = 500, CostGrowth = 12, ClickMult = 2, MaxLevel = 15 },
            new ClickerUpgrade { Name = "Overclock", Description = "x1.5 all production", BaseCost = 20000, CostGrowth = 9, AllMult = 1.5, MaxLevel = 20 },
        };

        void EnsureLevels()
        {
            if (Levels == null || Levels.Length != Upgrades.Length)
            {
                var old = Levels ?? new int[0];
                Levels = new int[Upgrades.Length];
                Array.Copy(old, Levels, Math.Min(old.Length, Levels.Length));
            }
        }

        public int Level(int i) { EnsureLevels(); return Levels[i]; }

        public double Cost(int i) => Math.Ceiling(Upgrades[i].BaseCost * Math.Pow(Upgrades[i].CostGrowth, Level(i)));

        double ShardMult => 1 + 0.1 * Shards;

        double AllMult
        {
            get
            {
                double m = ShardMult;
                for (int i = 0; i < Upgrades.Length; i++) m *= Math.Pow(Upgrades[i].AllMult, Level(i));
                return m;
            }
        }

        public double ClickPower
        {
            get
            {
                double add = 1, mult = 1;
                for (int i = 0; i < Upgrades.Length; i++)
                {
                    add += Upgrades[i].ClickAdd * Level(i);
                    mult *= Math.Pow(Upgrades[i].ClickMult, Level(i));
                }
                // Clicks also get 2% of your idle rate, so clicking stays worth it.
                return add * mult * AllMult + PerSecondBase * AllMult * 0.02;
            }
        }

        double PerSecondBase
        {
            get
            {
                double r = 0;
                for (int i = 0; i < Upgrades.Length; i++) r += Upgrades[i].RateAdd * Level(i);
                return r;
            }
        }

        public double PerSecond => PerSecondBase * AllMult;

        public void Earn(double amount)
        {
            if (amount <= 0 || double.IsNaN(amount) || double.IsInfinity(amount)) return;
            Chips += amount;
            TotalEarned += amount;
            EarnedThisLife += amount;
        }

        public bool Spend(double amount)
        {
            if (Chips < amount) return false;
            Chips -= amount;
            return true;
        }

        public bool Buy(int i)
        {
            EnsureLevels();
            if (Levels[i] >= Upgrades[i].MaxLevel || !Spend(Cost(i))) return false;
            Levels[i]++;
            return true;
        }

        public int ShardsOnRebirth => EarnedThisLife < RebirthMinimum ? 0 : (int)Math.Floor(Math.Sqrt(EarnedThisLife / 1e6));

        public void Rebirth()
        {
            int gain = ShardsOnRebirth;
            if (gain <= 0) return;
            Shards += gain;
            Rebirths++;
            Chips = 0;
            EarnedThisLife = 0;
            Levels = new int[Upgrades.Length];
        }

        /// <summary>Offline earnings since <see cref="LastSeenUnix"/>: half rate, at most 8 hours. Returns chips earned.</summary>
        public double CollectOffline(long nowUnix)
        {
            if (LastSeenUnix <= 0) { LastSeenUnix = nowUnix; return 0; }
            double seconds = Math.Min(OfflineHours * 3600, Math.Max(0, nowUnix - LastSeenUnix));
            LastSeenUnix = nowUnix;
            double gain = PerSecond * seconds * 0.5;
            Earn(gain);
            return gain;
        }

        /// <summary>Chips into coins at <see cref="ChipsPerCoin"/>:1. Returns coins.</summary>
        public int ExchangeToCoins(double chips)
        {
            int coins = (int)Math.Floor(Math.Min(chips, Chips) / ChipsPerCoin);
            if (coins <= 0) return 0;
            Chips -= coins * ChipsPerCoin;
            return coins;
        }

        public static string Format(double v)
        {
            if (v < 1000) return v < 10 ? v.ToString("0.#") : Math.Floor(v).ToString("0");
            string[] units = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
            int u = -1;
            while (v >= 1000 && u < units.Length - 1) { v /= 1000; u++; }
            return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0") + units[u];
        }
    }
}
