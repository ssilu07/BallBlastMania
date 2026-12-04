using System.Globalization;
using System.Runtime.InteropServices;
using BallBlastMania.Core;
using BallBlastMania.Data;
using BallBlastMania.Visuals;
using UnityEngine;

namespace BallBlastMania.UI
{
    /// <summary>
    /// Event-driven bridge forwarding discrete GameManager events to the WebGL Arcade UI shell.
    /// Zero per-frame polling: pushes updates only when state/score/coins/progress actually change.
    /// </summary>
    public class WebGLUiBridge : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void BallBlast_EmitUiEvent(string eventName, string payloadJson);
#else
        private static void BallBlast_EmitUiEvent(string eventName, string payloadJson) { }
#endif

        private GameManager _game;

        public void Initialize(GameManager game)
        {
            _game = game;
            _game.OnScreenStateChanged += HandleStateChanged;
            _game.OnScoreChanged += HandleScoreChanged;
            _game.OnCoinsChanged += HandleCoinsChanged;
            _game.OnProgressChanged += HandleProgressChanged;
            _game.OnPowerUpChanged += HandlePowerUpChanged;
            _game.OnCoinCollectedViewport += HandleCoinViewport;
            _game.OnRunEnded += HandleRunEnded;
            _game.OnMetaStateChanged += EmitFullSnapshot;
            _game.OnMidRunPerkOffer += HandleMidRunPerkOffer;
            _game.OnMidRunPerkApplied += _ => BallBlast_EmitUiEvent("perkClosed", "{}");

            EmitFullSnapshot();
        }

        private void HandleMidRunPerkOffer(MidRunPerk a, MidRunPerk b)
        {
            string json = $"{{\"a\":\"{a}\",\"b\":\"{b}\"}}";
            BallBlast_EmitUiEvent("perkOffer", json);
        }

        public void EmitFullSnapshot()
        {
            if (_game == null) return;
            var cannon = SaveManager.SelectedCannon;
            var spec = CannonDatabase.Get(cannon);
            var upg = SaveManager.GetCannonUpgrades(cannon);

            int speedLvl = upg.FireRateLevel;
            int powerLvl = upg.DpsLevel;
            int coinLvl = upg.CoinValueLevel;

            int? speedCost = CannonUpgrades.GetCost(UpgradeCategory.FireRate, speedLvl);
            int? powerCost = CannonUpgrades.GetCost(UpgradeCategory.Dps, powerLvl);
            int? coinCost = CannonUpgrades.GetCost(UpgradeCategory.CoinValue, coinLvl);

            int lvl = (_game.ScreenState != AppScreenState.MainMenu && _game.CurrentLevelConfig.LevelNumber > 0)
                ? _game.CurrentLevelConfig.LevelNumber
                : SaveManager.CurrentLevel;
            var cfg = LevelDatabase.GetLevel(lvl);
            string diffLabel = LevelDatabase.GetDifficulty(lvl).Label();
            string modeBadge = LevelDatabase.GetLevelTypeBadge(cfg.LevelType);

            string themeName = Arena3DEnvironment.GetThemeDisplayName(SaveManager.SelectedTheme);

            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"screen\":\"{0}\",\"level\":{1},\"difficulty\":\"{2}\",\"mode\":\"{3}\",\"bestScore\":{4},\"totalCoins\":{5},\"totalStars\":{6},\"cannonName\":\"{7}\",\"cannonBonus\":\"{8}\",\"soundEnabled\":{9},\"reduceShake\":{10},\"themeName\":\"{23}\",\"upgrades\":{{\"fireSpeed\":{{\"level\":{11},\"max\":{12},\"cost\":{13},\"stat\":\"{14}\"}},\"firePower\":{{\"level\":{15},\"max\":{16},\"cost\":{17},\"stat\":\"{18}\"}},\"coinValue\":{{\"level\":{19},\"max\":{20},\"cost\":{21},\"stat\":\"{22}\"}}}}}}",
                _game.ScreenState,
                lvl,
                Escape(diffLabel),
                Escape(modeBadge),
                SaveManager.BestOverallScore,
                SaveManager.TotalCoins,
                SaveManager.TotalStars,
                Escape(spec.DisplayName),
                Escape(spec.BonusDescription),
                SaveManager.SoundEnabled ? "true" : "false",
                SaveManager.ReduceShake ? "true" : "false",
                speedLvl, CannonUpgrades.GetMaxLevel(UpgradeCategory.FireRate), speedCost.HasValue ? speedCost.Value : -1, Escape(upg.GetStatText(UpgradeCategory.FireRate)),
                powerLvl, CannonUpgrades.GetMaxLevel(UpgradeCategory.Dps), powerCost.HasValue ? powerCost.Value : -1, Escape(upg.GetStatText(UpgradeCategory.Dps)),
                coinLvl, CannonUpgrades.GetMaxLevel(UpgradeCategory.CoinValue), coinCost.HasValue ? coinCost.Value : -1, Escape(upg.GetStatText(UpgradeCategory.CoinValue)),
                Escape(themeName)
            );
            BallBlast_EmitUiEvent("snapshot", json);
        }

        private void HandleStateChanged(AppScreenState state)
        {
            EmitFullSnapshot();
        }

        private void HandleScoreChanged(int score, int comboMult)
        {
            BallBlast_EmitUiEvent("score", $"{{\"score\":{score},\"combo\":{comboMult}}}");
        }

        private void HandleCoinsChanged(int runCoins, int totalCoins)
        {
            BallBlast_EmitUiEvent("coins", $"{{\"runCoins\":{runCoins},\"totalCoins\":{totalCoins}}}");
        }

        private void HandleProgressChanged(float progress, bool hasBoss, float bossRatio)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"progress\":{0:0.000},\"hasBoss\":{1},\"bossRatio\":{2:0.000}}}",
                progress, hasBoss ? "true" : "false", bossRatio);
            BallBlast_EmitUiEvent("progress", json);
        }

        private void HandlePowerUpChanged(string label, float remaining, float maxDuration)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"label\":\"{0}\",\"remaining\":{1:0.00},\"max\":{2:0.00}}}",
                Escape(label), remaining, maxDuration);
            BallBlast_EmitUiEvent("powerup", json);
        }

        private void HandleCoinViewport(float nx, float ny, int value)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"nx\":{0:0.000},\"ny\":{1:0.000},\"value\":{2}}}",
                nx, ny, value);
            BallBlast_EmitUiEvent("coinArc", json);
        }

        private void HandleRunEnded(GameManager.RunResultData res)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"isVictory\":{0},\"level\":{1},\"score\":{2},\"bestScore\":{3},\"isNewBest\":{4},\"coinsEarned\":{5},\"starsEarned\":{6},\"maxCombo\":{7},\"accuracy\":{8},\"ballsDestroyed\":{9}}}",
                res.IsVictory ? "true" : "false",
                res.Level,
                res.Score,
                res.BestScore,
                res.IsNewBest ? "true" : "false",
                res.CoinsEarned,
                res.StarsEarned,
                res.Stats.MaxCombo,
                res.Stats.Accuracy,
                res.Stats.BallsDestroyed);
            BallBlast_EmitUiEvent("runEnded", json);
            EmitFullSnapshot();
        }

        public void EmitUpgradePop(string categoryKey)
        {
            BallBlast_EmitUiEvent("upgraded", $"{{\"category\":\"{Escape(categoryKey)}\"}}");
            EmitFullSnapshot();
        }

        public void EmitLevelsCatalog(int maxLevel = 30)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("{\"levels\":[");
            for (int i = 1; i <= maxLevel; i++)
            {
                if (i > 1) sb.Append(',');
                var cfg = LevelDatabase.GetLevel(i);
                string diff = LevelDatabase.GetDifficulty(i).Label();
                string mode = LevelDatabase.GetLevelTypeBadge(cfg.LevelType);
                string desc = cfg.LevelType switch
                {
                    LevelType.SnakeChain => $"{cfg.BallCount}-Seg Snake (Neon+Gem)",
                    LevelType.GoldenWave => $"{cfg.BallCount} Gold Ore Balls (3x Coins)",
                    LevelType.Armored => $"{cfg.BallCount} Iron-Band Granite",
                    LevelType.TetrisDrop => $"{cfg.BallCount} Block Rows",
                    LevelType.MeteorShower => $"{cfg.BallCount} Spiked Bomb Meteors",
                    LevelType.Rain => $"{cfg.BallCount} Fast Crystal Drops",
                    LevelType.Pinball => $"{cfg.BallCount} Neon Gyro Ricochet",
                    LevelType.GravityPulse => $"{cfg.BallCount} Antigravity Neon Gyros",
                    LevelType.Boss => "Titan Boss V2",
                    LevelType.MiniBossDuo => "Twin Mini Bosses",
                    LevelType.BossSpawner => "Boss Core + Minions",
                    LevelType.Titan => "Giant Titan Boss V2",
                    LevelType.SplitFrenzy => "Giant 3-Way Splitter",
                    LevelType.MixedWave => $"{cfg.BallCount} Mixed 3D Balls",
                    LevelType.SpeedRush => $"{cfg.BallCount} Spiked Speed Rush",
                    LevelType.Growing => $"{cfg.BallCount} Growing Frost/Crystal",
                    LevelType.Zigzag => $"{cfg.BallCount} Weaving Zigzag Balls",
                    LevelType.BouncyChaos => $"{cfg.BallCount} Super-Bounce Spiked",
                    LevelType.Duel => $"{cfg.BallCount} Escalating 1v1 Duel",
                    LevelType.FerrisWheel => $"{cfg.BallCount}-Ball Rotating Orbit Wheel",
                    LevelType.BombChain => $"{cfg.BallCount} Chain-Explosion Bomb Balls",
                    LevelType.PendulumSwing => $"{cfg.BallCount} Swinging Pendulum Balls",
                    LevelType.ShieldGates => $"{cfg.BallCount} Balls + Moving Shield Gates",
                    LevelType.PinataBonus => "Giant Coin Piñata Jackpot!",
                    LevelType.MultiplierGates => "Shoot x2 / x3 Floating Multiplier Gates!",
                    LevelType.DominoBarrels => "TNT, Cryo & Tesla Chain Barrels!",
                    LevelType.PortalRicochet => "Wormhole Portals + Neon Bumpers!",
                    LevelType.CrystalPyramid => "28-Cube Crystal Shatter Coin Bonus!",
                    LevelType.PhaseBoss => "3-Phase Shield + Laser Titan Boss!",
                    _ => $"{cfg.BallCount} Balls ({cfg.FormationType})"
                };

                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{{\"level\":{0},\"mode\":\"{1}\",\"difficulty\":\"{2}\",\"desc\":\"{3}\",\"hp\":{4},\"isBoss\":{5}}}",
                    i, Escape(mode), Escape(diff), Escape(desc), cfg.BaseHp, cfg.IsBoss ? "true" : "false");
            }
            sb.Append("]}");
            BallBlast_EmitUiEvent("levelsCatalog", sb.ToString());
        }

        private static string Escape(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
