using System;

namespace BallBlastMania.Data
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    public static class DifficultyExtensions
    {
        public static string Label(this Difficulty d) => d switch
        {
            Difficulty.Easy => "Easy",
            Difficulty.Medium => "Medium",
            Difficulty.Hard => "Hard",
            _ => "Medium"
        };

        public static float BallSpeedMultiplier(this Difficulty d) => d switch
        {
            Difficulty.Easy => 0.7f,
            Difficulty.Medium => 1.0f,
            Difficulty.Hard => 1.3f,
            _ => 1.0f
        };

        public static float SpawnIntervalSeconds(this Difficulty d) => d switch
        {
            Difficulty.Easy => 3.0f,
            Difficulty.Medium => 2.0f,
            Difficulty.Hard => 1.2f,
            _ => 2.0f
        };

        public static float HpMultiplier(this Difficulty d) => d switch
        {
            Difficulty.Easy => 0.5f,
            Difficulty.Medium => 1.0f,
            Difficulty.Hard => 1.5f,
            _ => 1.0f
        };

        public static int MaxBallsOnScreen(this Difficulty d) => d switch
        {
            Difficulty.Easy => 5,
            Difficulty.Medium => 7,
            Difficulty.Hard => 10,
            _ => 7
        };
    }

    public enum CannonType
    {
        Classic,
        Bronze,
        Silver,
        Gold,
        Ruby,
        Emerald,
        Sapphire,
        Diamond,
        Platinum,
        Obsidian,
        Phoenix,
        Cosmic
    }

    public enum PowerUpType
    {
        TripleShot,
        RapidFire,
        Shield,
        Freeze,
        Magnet,
        MegaBlast
    }

    public enum LevelType
    {
        Normal,
        SnakeChain,
        Boss,
        Rain,
        Armored,
        MiniBossDuo,
        SpeedRush,
        GoldenWave,
        TetrisDrop,
        SplitFrenzy,
        MixedWave,
        BouncyChaos,
        Growing,
        Zigzag,
        MeteorShower,
        Titan,
        GravityPulse,
        Pinball,
        Duel,
        BossSpawner,
        FerrisWheel,
        BombChain,
        PendulumSwing,
        ShieldGates,
        PinataBonus
    }

    public enum FormationType
    {
        Random,
        VFormation,
        Line,
        Snake,
        Wave,
        Diagonal,
        Cluster,
        Pincer,
        Cascade,
        Diamond
    }

    public enum UpgradeCategory
    {
        Dps,
        FireRate,
        BulletStreams,
        CritChance,
        BulletSpeed,
        CoinValue
    }

    public enum AppScreenState
    {
        MainMenu,
        LevelSelect,
        Cannons,
        Settings,
        Playing,
        Paused,
        GameOver,
        LevelComplete
    }

    public enum GameThemeId
    {
        SpaceDark,
        NeonCyber,
        SunsetForge,
        RoyalGold
    }

    public enum BallArchetype
    {
        PaintedStone,
        ArmoredGranite,
        GoldOre,
        GemCrystal,
        SpikedBomb,
        FrostIce,
        NeonGyro,
        BossTitanV2
    }
}
