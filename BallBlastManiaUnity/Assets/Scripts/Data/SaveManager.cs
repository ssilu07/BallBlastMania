using System;
using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.Data
{
    public static class SaveManager
    {
        private static readonly int[] DailyRewards = { 50, 75, 100, 150, 200, 300, 500 };

        public static int CurrentLevel
        {
            get => PlayerPrefs.GetInt("bb_current_level", 1);
            set { PlayerPrefs.SetInt("bb_current_level", Mathf.Max(1, value)); PlayerPrefs.Save(); }
        }

        public static int BestOverallScore
        {
            get => PlayerPrefs.GetInt("bb_best_overall_score", 0);
            private set { PlayerPrefs.SetInt("bb_best_overall_score", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int TotalStars
        {
            get => PlayerPrefs.GetInt("bb_total_stars", 0);
            set { PlayerPrefs.SetInt("bb_total_stars", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static void AddStars(int amount) => TotalStars += Mathf.Max(0, amount);

        public static int TotalCoins
        {
            get => PlayerPrefs.GetInt("bb_total_coins", 0);
            set { PlayerPrefs.SetInt("bb_total_coins", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static void AddCoins(int amount) => TotalCoins += Mathf.Max(0, amount);

        public static bool SpendCoins(int amount)
        {
            if (TotalCoins < amount) return false;
            TotalCoins -= amount;
            return true;
        }

        public static CannonType SelectedCannon
        {
            get
            {
                string name = PlayerPrefs.GetString("bb_selected_cannon", CannonType.Classic.ToString());
                return Enum.TryParse(name, out CannonType parsed) ? parsed : CannonType.Classic;
            }
            set { PlayerPrefs.SetString("bb_selected_cannon", value.ToString()); PlayerPrefs.Save(); }
        }

        public static bool IsCannonUnlocked(CannonType cannon)
        {
            if (cannon == CannonType.Classic) return true;
            return PlayerPrefs.GetInt($"bb_cannon_unlocked_{cannon}", 0) == 1;
        }

        public static void ForceUnlockCannon(CannonType cannon)
        {
            if (IsCannonUnlocked(cannon)) return;
            PlayerPrefs.SetInt($"bb_cannon_unlocked_{cannon}", 1);
            PlayerPrefs.Save();
        }

        public static bool UnlockCannon(CannonType cannon)
        {
            if (IsCannonUnlocked(cannon)) return true;
            var (_, _, conditionMet) = GetUnlockProgress(cannon);
            if (conditionMet)
            {
                ForceUnlockCannon(cannon);
                return true;
            }
            var spec = CannonDatabase.Get(cannon);
            if (TotalStars < spec.StarCost) return false;
            TotalStars -= spec.StarCost;
            PlayerPrefs.SetInt($"bb_cannon_unlocked_{cannon}", 1);
            PlayerPrefs.Save();
            return true;
        }

        // =========================================================================
        // CAREER / ACHIEVEMENT / UPGRADE MILESTONE TRACKING FOR CANNON UNLOCKS
        // =========================================================================
        public static int TotalBallsBlasted
        {
            get => PlayerPrefs.GetInt("bb_stat_balls_blasted", 0);
            private set { PlayerPrefs.SetInt("bb_stat_balls_blasted", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
        public static void AddBallsBlasted(int count) { if (count > 0) TotalBallsBlasted += count; }

        public static int BestComboAchieved
        {
            get => PlayerPrefs.GetInt("bb_stat_best_combo", 0);
            private set { PlayerPrefs.SetInt("bb_stat_best_combo", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
        public static void RecordCombo(int combo) { if (combo > BestComboAchieved) BestComboAchieved = combo; }

        public static int BossesDefeated
        {
            get => PlayerPrefs.GetInt("bb_stat_bosses_defeated", 0);
            private set { PlayerPrefs.SetInt("bb_stat_bosses_defeated", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
        public static void AddBossDefeated() => BossesDefeated += 1;

        public static int PowerUpsUsed
        {
            get => PlayerPrefs.GetInt("bb_stat_powerups_used", 0);
            private set { PlayerPrefs.SetInt("bb_stat_powerups_used", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
        public static void AddPowerUpUsed() => PowerUpsUsed += 1;

        public static int TotalUpgradesPurchased
        {
            get => PlayerPrefs.GetInt("bb_stat_total_upgrades", 0);
            private set { PlayerPrefs.SetInt("bb_stat_total_upgrades", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int MaxDpsUpgradeLevel
        {
            get => PlayerPrefs.GetInt("bb_stat_max_dps", 0);
            private set { PlayerPrefs.SetInt("bb_stat_max_dps", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int MaxFireRateUpgradeLevel
        {
            get => PlayerPrefs.GetInt("bb_stat_max_fire", 0);
            private set { PlayerPrefs.SetInt("bb_stat_max_fire", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static (int current, int target, bool met) GetUnlockProgress(CannonType cannon)
        {
            var spec = CannonDatabase.Get(cannon);
            int target = Mathf.Max(0, spec.UnlockTarget);
            int current = spec.UnlockType switch
            {
                CannonUnlockType.FreeStarter => 1,
                CannonUnlockType.ReachLevel => CurrentLevel,
                CannonUnlockType.TotalBallsBlasted => TotalBallsBlasted,
                CannonUnlockType.MaxComboAchieved => BestComboAchieved,
                CannonUnlockType.BossesDefeated => BossesDefeated,
                CannonUnlockType.UpgradeDpsLevel => Mathf.Max(MaxDpsUpgradeLevel, GetCannonUpgrades(SelectedCannon).DpsLevel),
                CannonUnlockType.UpgradeFireRate => Mathf.Max(MaxFireRateUpgradeLevel, GetCannonUpgrades(SelectedCannon).FireRateLevel),
                CannonUnlockType.TotalUpgrades => TotalUpgradesPurchased,
                CannonUnlockType.PowerUpsCollected => PowerUpsUsed,
                _ => 0
            };
            bool met = spec.UnlockType == CannonUnlockType.FreeStarter || current >= target;
            return (Mathf.Min(current, Mathf.Max(1, target)), target, met);
        }

        public static List<CannonType> CheckAndAutoUnlockCannons()
        {
            var newlyUnlocked = new List<CannonType>();
            foreach (var ct in CannonDatabase.AllCannons)
            {
                if (IsCannonUnlocked(ct)) continue;
                var (_, _, met) = GetUnlockProgress(ct);
                if (met)
                {
                    PlayerPrefs.SetInt($"bb_cannon_unlocked_{ct}", 1);
                    newlyUnlocked.Add(ct);
                }
            }
            if (newlyUnlocked.Count > 0) PlayerPrefs.Save();
            return newlyUnlocked;
        }

        public static CannonUpgrades GetCannonUpgrades(CannonType cannon)
        {
            string key = $"bb_upg_{cannon}";
            return new CannonUpgrades
            {
                DpsLevel = PlayerPrefs.GetInt($"{key}_dps", 0),
                FireRateLevel = PlayerPrefs.GetInt($"{key}_fire", 0),
                BulletStreamsLevel = PlayerPrefs.GetInt($"{key}_streams", 0),
                CritChanceLevel = PlayerPrefs.GetInt($"{key}_crit", 0),
                BulletSpeedLevel = PlayerPrefs.GetInt($"{key}_speed", 0),
                CoinValueLevel = PlayerPrefs.GetInt("bb_upg_global_coin_val", 0)
            };
        }

        public static void SaveCannonUpgrades(CannonType cannon, CannonUpgrades upg)
        {
            string key = $"bb_upg_{cannon}";
            PlayerPrefs.SetInt($"{key}_dps", upg.DpsLevel);
            PlayerPrefs.SetInt($"{key}_fire", upg.FireRateLevel);
            PlayerPrefs.SetInt($"{key}_streams", upg.BulletStreamsLevel);
            PlayerPrefs.SetInt($"{key}_crit", upg.CritChanceLevel);
            PlayerPrefs.SetInt($"{key}_speed", upg.BulletSpeedLevel);
            PlayerPrefs.SetInt("bb_upg_global_coin_val", upg.CoinValueLevel);
            PlayerPrefs.Save();
        }

        public static bool TryPurchaseUpgrade(CannonType cannon, UpgradeCategory cat, out CannonUpgrades updated)
        {
            updated = GetCannonUpgrades(cannon);
            int? cost = CannonUpgrades.GetCost(cat, updated.GetLevelFor(cat));
            if (!cost.HasValue || !SpendCoins(cost.Value)) return false;
            updated = updated.WithUpgrade(cat);
            SaveCannonUpgrades(cannon, updated);
            TotalUpgradesPurchased += 1;
            if (updated.DpsLevel > MaxDpsUpgradeLevel) MaxDpsUpgradeLevel = updated.DpsLevel;
            if (updated.FireRateLevel > MaxFireRateUpgradeLevel) MaxFireRateUpgradeLevel = updated.FireRateLevel;
            return true;
        }

        public static int GetHighScore(int level) => PlayerPrefs.GetInt($"bb_hs_{level}", 0);

        public static bool SaveHighScore(int level, int score)
        {
            if (score > GetHighScore(level))
            {
                PlayerPrefs.SetInt($"bb_hs_{level}", score);
            }
            bool isNewBest = score > 0 && score > BestOverallScore;
            if (isNewBest)
            {
                BestOverallScore = score;
            }
            else
            {
                PlayerPrefs.Save();
            }
            return isNewBest;
        }

        public static int GetLevelStars(int level) => PlayerPrefs.GetInt($"bb_stars_{level}", 0);
        public static void SaveLevelStars(int level, int stars)
        {
            if (stars > GetLevelStars(level))
            {
                PlayerPrefs.SetInt($"bb_stars_{level}", stars);
                PlayerPrefs.Save();
            }
        }

        public static bool SoundEnabled
        {
            get => PlayerPrefs.GetInt("bb_sound", 1) == 1;
            set { PlayerPrefs.SetInt("bb_sound", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ReduceShake
        {
            get => PlayerPrefs.GetInt("bb_reduce_shake", 0) == 1;
            set { PlayerPrefs.SetInt("bb_reduce_shake", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool VibrationEnabled
        {
            get => PlayerPrefs.GetInt("bb_vibration", 1) == 1;
            set { PlayerPrefs.SetInt("bb_vibration", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static GameThemeId SelectedTheme
        {
            get
            {
                string val = PlayerPrefs.GetString("bb_theme", GameThemeId.SpaceDark.ToString());
                return Enum.TryParse(val, out GameThemeId parsed) ? parsed : GameThemeId.SpaceDark;
            }
            set { PlayerPrefs.SetString("bb_theme", value.ToString()); PlayerPrefs.Save(); }
        }

        private static long TodayStamp()
        {
            var now = DateTime.Now;
            return now.Year * 10000L + now.DayOfYear;
        }

        public static int DailyStreak
        {
            get => PlayerPrefs.GetInt("bb_daily_streak", 0);
            private set { PlayerPrefs.SetInt("bb_daily_streak", value); PlayerPrefs.Save(); }
        }

        private static long LastClaimDay
        {
            get => long.TryParse(PlayerPrefs.GetString("bb_last_claim", "0"), out long v) ? v : 0L;
            set { PlayerPrefs.SetString("bb_last_claim", value.ToString()); PlayerPrefs.Save(); }
        }

        public static int GetDailyRewardAmount()
        {
            if (LastClaimDay == TodayStamp()) return 0;
            return DailyRewards[DailyStreak % DailyRewards.Length];
        }

        public static int ClaimDailyReward()
        {
            long today = TodayStamp();
            if (LastClaimDay == today) return 0;

            var yest = DateTime.Now.AddDays(-1);
            long yestStamp = yest.Year * 10000L + yest.DayOfYear;
            if (LastClaimDay != yestStamp) DailyStreak = 0;

            int day = DailyStreak % DailyRewards.Length;
            int reward = DailyRewards[day];
            AddCoins(reward);
            if (day == DailyRewards.Length - 1) AddStars(1);

            DailyStreak++;
            LastClaimDay = today;
            return reward;
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
