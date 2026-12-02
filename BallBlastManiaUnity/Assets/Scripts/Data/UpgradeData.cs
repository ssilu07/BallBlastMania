using UnityEngine;

namespace BallBlastMania.Data
{
    public struct CannonUpgrades
    {
        public int DpsLevel;
        public int FireRateLevel;
        public int BulletStreamsLevel;
        public int CritChanceLevel;
        public int BulletSpeedLevel;
        public int CoinValueLevel;

        public float DamageMultiplier => 1.0f + DpsLevel * 0.55f;
        public float FireInterval => Mathf.Max(0.035f, 0.18f / (1f + FireRateLevel * 0.12f));
        public int BulletStreams => 1 + BulletStreamsLevel;
        public float CritChance => 0.08f + CritChanceLevel * 0.02f;
        public float BulletSpeedMultiplier => 1.0f + BulletSpeedLevel * 0.15f;
        public float CoinValueMultiplier => 1.0f + CoinValueLevel * 0.25f;

        private static readonly int[] DpsCosts = { 15, 30, 55, 90, 140, 200, 280, 400, 550, 750 };
        private static readonly int[] FireRateCosts = { 20, 40, 70, 110, 170, 250, 350, 480, 650, 850 };
        private static readonly int[] StreamsCosts = { 50, 130, 280, 500, 850 };
        private static readonly int[] CritChanceCosts = { 60, 120, 200, 300, 430, 600, 800, 1100 };
        private static readonly int[] BulletSpeedCosts = { 80, 150, 250, 380, 530, 720, 950, 1250 };
        private static readonly int[] CoinValueCosts = { 20, 45, 80, 130, 195, 280, 390, 530, 720, 960 };

        public static string GetDisplayName(UpgradeCategory cat) => cat switch
        {
            UpgradeCategory.Dps => "FIRE POWER",
            UpgradeCategory.FireRate => "FIRE SPEED",
            UpgradeCategory.BulletStreams => "STREAMS",
            UpgradeCategory.CritChance => "CRIT CHANCE",
            UpgradeCategory.BulletSpeed => "BULLET SPEED",
            UpgradeCategory.CoinValue => "COIN VALUE",
            _ => cat.ToString().ToUpper()
        };

        public static int GetMaxLevel(UpgradeCategory cat) => cat switch
        {
            UpgradeCategory.Dps => 50,
            UpgradeCategory.FireRate => 50,
            UpgradeCategory.BulletStreams => 5,
            UpgradeCategory.CritChance => 8,
            UpgradeCategory.BulletSpeed => 8,
            UpgradeCategory.CoinValue => 50,
            _ => 10
        };

        public int GetLevelFor(UpgradeCategory cat) => cat switch
        {
            UpgradeCategory.Dps => DpsLevel,
            UpgradeCategory.FireRate => FireRateLevel,
            UpgradeCategory.BulletStreams => BulletStreamsLevel,
            UpgradeCategory.CritChance => CritChanceLevel,
            UpgradeCategory.BulletSpeed => BulletSpeedLevel,
            UpgradeCategory.CoinValue => CoinValueLevel,
            _ => 0
        };

        public CannonUpgrades WithUpgrade(UpgradeCategory cat)
        {
            var copy = this;
            int max = GetMaxLevel(cat);
            switch (cat)
            {
                case UpgradeCategory.Dps: copy.DpsLevel = Mathf.Min(DpsLevel + 1, max); break;
                case UpgradeCategory.FireRate: copy.FireRateLevel = Mathf.Min(FireRateLevel + 1, max); break;
                case UpgradeCategory.BulletStreams: copy.BulletStreamsLevel = Mathf.Min(BulletStreamsLevel + 1, max); break;
                case UpgradeCategory.CritChance: copy.CritChanceLevel = Mathf.Min(CritChanceLevel + 1, max); break;
                case UpgradeCategory.BulletSpeed: copy.BulletSpeedLevel = Mathf.Min(BulletSpeedLevel + 1, max); break;
                case UpgradeCategory.CoinValue: copy.CoinValueLevel = Mathf.Min(CoinValueLevel + 1, max); break;
            }
            return copy;
        }

        public string GetStatText(UpgradeCategory cat) => cat switch
        {
            UpgradeCategory.Dps => $"x{DamageMultiplier:0.0}",
            UpgradeCategory.FireRate => $"{1f / FireInterval:0.0}/s",
            UpgradeCategory.BulletStreams => $"{BulletStreams}",
            UpgradeCategory.CritChance => $"{Mathf.RoundToInt(CritChance * 100f)}%",
            UpgradeCategory.BulletSpeed => $"x{BulletSpeedMultiplier:0.00}",
            UpgradeCategory.CoinValue => $"x{CoinValueMultiplier:0.00}",
            _ => ""
        };

        public static int? GetCost(UpgradeCategory cat, int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= GetMaxLevel(cat)) return null;
            int[] table = cat switch
            {
                UpgradeCategory.Dps => DpsCosts,
                UpgradeCategory.FireRate => FireRateCosts,
                UpgradeCategory.BulletStreams => StreamsCosts,
                UpgradeCategory.CritChance => CritChanceCosts,
                UpgradeCategory.BulletSpeed => BulletSpeedCosts,
                UpgradeCategory.CoinValue => CoinValueCosts,
                _ => null
            };
            if (table == null) return null;
            if (currentLevel < table.Length) return table[currentLevel];
            int extra = currentLevel - table.Length + 1;
            int scaled = Mathf.RoundToInt(table[table.Length - 1] * Mathf.Pow(1.16f, extra));
            return Mathf.Max(table[table.Length - 1] + extra * 120, (scaled / 10) * 10);
        }
    }

    public struct GameStats
    {
        public float TimePlayed;
        public int BallsDestroyed;
        public int MaxCombo;
        public int BulletsFired;
        public int BulletsHit;

        public int Accuracy => BulletsFired > 0
            ? Mathf.Min(100, Mathf.RoundToInt((float)BulletsHit / BulletsFired * 100f))
            : 0;

        public string TimeFormatted
        {
            get
            {
                int secs = Mathf.FloorToInt(TimePlayed);
                int mins = secs / 60;
                int rem = secs % 60;
                return mins > 0 ? $"{mins}m {rem}s" : $"{rem}s";
            }
        }
    }
}
