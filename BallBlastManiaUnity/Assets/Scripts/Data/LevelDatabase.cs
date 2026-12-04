using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.Data
{
    public struct LevelConfig
    {
        public int LevelNumber;
        public int BallCount;
        public int BaseHp;
        public float BallSpeed;
        public float BallRadiusMin;
        public float BallRadiusMax;
        public FormationType FormationType;
        public LevelType LevelType;
        public bool IsBoss;
        public float SpeedMultiplier;
        public string ChapterName;
        public bool HasBonusGates;
        public bool HasBonusBarrels;
        public bool HasBonusPortals;
    }

    public struct FormationSlot
    {
        public float XFraction;
        public float DelaySeconds;
        public float VelocityXBias;
    }

    public static class LevelDatabase
    {
        private static readonly FormationType[] NonRandomFormations =
        {
            FormationType.VFormation, FormationType.Line, FormationType.Snake,
            FormationType.Wave, FormationType.Diagonal, FormationType.Cluster,
            FormationType.Pincer, FormationType.Cascade, FormationType.Diamond
        };

        public static FormationType GetFormationType(int level)
        {
            if (level <= 1) return FormationType.Random;
            if (level == 2) return FormationType.VFormation;
            return NonRandomFormations[(level - 2) % NonRandomFormations.Length];
        }

        public static List<FormationSlot> GenerateSlots(FormationType type, int count)
        {
            var list = new List<FormationSlot>(count);
            for (int i = 0; i < count; i++)
            {
                switch (type)
                {
                    case FormationType.Random:
                        list.Add(new FormationSlot { XFraction = 0f, DelaySeconds = i * 0.4f });
                        break;
                    case FormationType.VFormation:
                        float vOff = (i % 2 == 0) ? 0.3f - (i / 2) * 0.06f : 0.7f + (i / 2) * 0.06f;
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(vOff, 0.1f, 0.9f), DelaySeconds = i * 0.35f });
                        break;
                    case FormationType.Line:
                        float lx = 0.15f + (0.7f * i / Mathf.Max(1, count - 1));
                        list.Add(new FormationSlot { XFraction = lx, DelaySeconds = i * 0.5f });
                        break;
                    case FormationType.Snake:
                        float sx = (i % 2 == 0) ? 0.2f + (i % 4) * 0.1f : 0.8f - (i % 4) * 0.1f;
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(sx, 0.1f, 0.9f), DelaySeconds = i * 0.4f, VelocityXBias = (i % 2 == 0) ? 50f : -50f });
                        break;
                    case FormationType.Wave:
                        float wx = 0.5f + 0.3f * Mathf.Sin(i * 0.8f);
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(wx, 0.1f, 0.9f), DelaySeconds = i * 0.35f });
                        break;
                    case FormationType.Diagonal:
                        float dx = 0.1f + 0.8f * i / Mathf.Max(1, count - 1);
                        list.Add(new FormationSlot { XFraction = dx, DelaySeconds = i * 0.3f, VelocityXBias = 30f });
                        break;
                    case FormationType.Cluster:
                        float[] centers = { 0.25f, 0.5f, 0.75f };
                        float jitter = (i * 0.03f) % 0.1f;
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(centers[i % 3] + jitter, 0.1f, 0.9f), DelaySeconds = (i / 3) * 0.6f });
                        break;
                    case FormationType.Pincer:
                        float px = (i % 2 == 0) ? 0.1f + i * 0.04f : 0.9f - i * 0.04f;
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(px, 0.1f, 0.9f), DelaySeconds = i * 0.3f, VelocityXBias = (i % 2 == 0) ? 80f : -80f });
                        break;
                    case FormationType.Cascade:
                        int row = i / 3;
                        int col = i % 3;
                        list.Add(new FormationSlot { XFraction = 0.2f + col * 0.3f, DelaySeconds = row * 0.8f + col * 0.15f });
                        break;
                    case FormationType.Diamond:
                        float phase = (float)i / Mathf.Max(1, count);
                        float dmx = 0.5f + 0.3f * Mathf.Cos(phase * 2f * Mathf.PI);
                        float delay = Mathf.Max(0.2f, 0.3f + 0.2f * Mathf.Sin(phase * 2f * Mathf.PI));
                        list.Add(new FormationSlot { XFraction = Mathf.Clamp(dmx, 0.1f, 0.9f), DelaySeconds = i * delay });
                        break;
                }
            }
            return list;
        }

        public static List<Vector2> GenerateSnakePath(float arenaWidth, float ballCount, float ballRadius)
        {
            // High-resolution continuous S-curve winding path for smooth slithering (zero jerky teleports)
            float usableHalfW = arenaWidth * 0.5f - (ballRadius + 0.35f);
            const float stepDist = 0.14f;
            float descentPerSweep = Mathf.Max(1.05f, ballRadius * 2.15f);

            int totalPoints = Mathf.RoundToInt(ballCount * 24 + 900);
            var points = new List<Vector2>(totalPoints);

            float y = 10.6f;
            float phase = -Mathf.PI * 0.5f; // starts on left edge
            float x = -usableHalfW;
            points.Add(new Vector2(x, y));

            for (int i = 1; i < totalPoints; i++)
            {
                // Advance horizontal sweep & smooth vertical descent along sine curve
                float dPhase = stepDist / Mathf.Max(1.5f, usableHalfW);
                phase += dPhase;
                x = Mathf.Sin(phase) * usableHalfW;
                y -= (descentPerSweep * dPhase) / Mathf.PI;
                if (y < 0.75f) y = 0.75f;
                points.Add(new Vector2(x, y));
            }
            return points;
        }

        public static Difficulty GetDifficulty(int level)
        {
            if (level <= 10) return Difficulty.Easy;
            if (level <= 25) return Difficulty.Medium;
            return Difficulty.Hard;
        }

        public static int CalculateStars(int level, int score)
        {
            int threshold = level * 8 + 20;
            if (score >= threshold * 3) return 3;
            if (score >= threshold * 2) return 2;
            if (score >= threshold) return 1;
            return 0;
        }

        public static string GetLevelTypeBadge(LevelType type) => type switch
        {
            LevelType.Boss => "BOSS",
            LevelType.Rain => "METEOR RAIN",
            LevelType.GoldenWave => "GOLD RUSH",
            LevelType.Armored => "ARMORED",
            LevelType.MiniBossDuo => "DUO BOSS",
            LevelType.SpeedRush => "SPEED RUSH",
            LevelType.TetrisDrop => "BLOCK DROP",
            LevelType.SplitFrenzy => "SPLIT FRENZY",
            LevelType.MixedWave => "MIXED WAVE",
            LevelType.BouncyChaos => "BOUNCY CHAOS",
            LevelType.Growing => "GROWING",
            LevelType.Zigzag => "ZIGZAG",
            LevelType.MeteorShower => "METEORS",
            LevelType.Titan => "TITAN BOSS",
            LevelType.GravityPulse => "GRAVITY PULSE",
            LevelType.Pinball => "PINBALL",
            LevelType.Duel => "DUEL",
            LevelType.BossSpawner => "SPAWNER BOSS",
            LevelType.SnakeChain => "SNAKE CHAIN",
            LevelType.FerrisWheel => "FERRIS WHEEL",
            LevelType.BombChain => "BOMB CHAIN",
            LevelType.PendulumSwing => "PENDULUM",
            LevelType.ShieldGates => "SHIELD GATES",
            LevelType.PinataBonus => "PIÑATA BONUS",
            LevelType.MultiplierGates => "x2 / x3 GATES",
            LevelType.DominoBarrels => "TNT CHAINS",
            LevelType.PortalRicochet => "PORTAL RICOCHET",
            LevelType.CrystalPyramid => "CRYSTAL SHATTER",
            LevelType.PhaseBoss => "3-PHASE BOSS",
            _ => "ARCADE"
        };

        private static readonly string[] ChapterNames =
        {
            "CH 1 • SUNNY CANYON",
            "CH 2 • NEON CYBER",
            "CH 3 • VOLCANIC FORGE",
            "CH 4 • ROYAL CITADEL",
            "CH 5 • GRAVITY RIFT",
            "CH 6 • HYPER CIRCUIT",
            "CH 7 • SHADOW REALM",
            "CH 8 • PLASMA STORM",
            "CH 9 • DRAGON CORE",
            "CH 10 • QUANTUM ENDGAME"
        };

        public static string GetChapterName(int level)
        {
            int chIdx = Mathf.Max(0, (level - 1) / 5);
            if (chIdx < ChapterNames.Length) return ChapterNames[chIdx];
            return $"PRESTIGE CH {chIdx + 1}";
        }

        private static (LevelType type, bool gates, bool barrels, bool portals) GetProductionLevelPlan(int n)
        {
            // 50 Hand-Crafted Production Levels (10 Chapters x 5 Levels) + Infinite Prestige (Lv 51 -> Infinity!)
            if (n <= 50)
            {
                return n switch
                {
                    // Ch 1 (1-5): Sunny Canyon — All 5 Signature Viral Modes!
                    1  => (LevelType.MultiplierGates, false, false, false),
                    2  => (LevelType.DominoBarrels,   false, false, false),
                    3  => (LevelType.CrystalPyramid,  false, false, false),
                    4  => (LevelType.PortalRicochet,  false, false, false),
                    5  => (LevelType.PhaseBoss,       false, false, false),

                    // Ch 2 (6-10): Neon Cyber
                    6  => (LevelType.FerrisWheel,     false, false, false),
                    7  => (LevelType.SnakeChain,      false, false, false),
                    8  => (LevelType.DominoBarrels,   true,  false, false),
                    9  => (LevelType.Pinball,         false, false, false),
                    10 => (LevelType.MiniBossDuo,     false, false, false),

                    // Ch 3 (11-15): Volcanic Forge
                    11 => (LevelType.PendulumSwing,   false, false, false),
                    12 => (LevelType.Armored,         true,  false, false),
                    13 => (LevelType.CrystalPyramid,  false, false, false),
                    14 => (LevelType.MeteorShower,    false, true,  false),
                    15 => (LevelType.PhaseBoss,       false, false, false),

                    // Ch 4 (16-20): Royal Citadel
                    16 => (LevelType.ShieldGates,     false, false, false),
                    17 => (LevelType.PortalRicochet,  false, true,  false),
                    18 => (LevelType.GoldenWave,      true,  false, false),
                    19 => (LevelType.TetrisDrop,      false, false, false),
                    20 => (LevelType.BossSpawner,     false, false, false),

                    // Ch 5 (21-25): Gravity Rift
                    21 => (LevelType.GravityPulse,    false, false, false),
                    22 => (LevelType.SplitFrenzy,     true,  false, false),
                    23 => (LevelType.PinataBonus,     false, false, false),
                    24 => (LevelType.BombChain,       false, false, false),
                    25 => (LevelType.Titan,           false, false, false),

                    // Ch 6 (26-30): Hyper Circuit
                    26 => (LevelType.SpeedRush,       true,  false, false),
                    27 => (LevelType.Zigzag,          false, true,  false),
                    28 => (LevelType.CrystalPyramid,  false, false, false),
                    29 => (LevelType.Duel,            true,  false, false),
                    30 => (LevelType.PhaseBoss,       true,  false, false),

                    // Ch 7 (31-35): Shadow Realm
                    31 => (LevelType.SnakeChain,      false, false, true),
                    32 => (LevelType.BouncyChaos,     false, true,  false),
                    33 => (LevelType.GoldenWave,      false, true,  false),
                    34 => (LevelType.Growing,         true,  false, false),
                    35 => (LevelType.MiniBossDuo,     true,  false, false),

                    // Ch 8 (36-40): Plasma Storm
                    36 => (LevelType.Rain,            true,  false, false),
                    37 => (LevelType.FerrisWheel,     false, true,  false),
                    38 => (LevelType.CrystalPyramid,  false, false, false),
                    39 => (LevelType.ShieldGates,     false, false, true),
                    40 => (LevelType.BossSpawner,     true,  false, false),

                    // Ch 9 (41-45): Dragon Core
                    41 => (LevelType.TetrisDrop,      false, true,  false),
                    42 => (LevelType.PendulumSwing,   true,  false, false),
                    43 => (LevelType.PinataBonus,     false, false, false),
                    44 => (LevelType.MixedWave,       false, false, true),
                    45 => (LevelType.Titan,           false, true,  false),

                    // Ch 10 (46-50): Quantum Endgame
                    46 => (LevelType.PortalRicochet,  true,  false, false),
                    47 => (LevelType.DominoBarrels,   true,  false, false),
                    48 => (LevelType.CrystalPyramid,  false, false, false),
                    49 => (LevelType.SplitFrenzy,     false, true,  false),
                    _  => (LevelType.PhaseBoss,       true,  false, false)
                };
            }

            // Infinite Prestige Mode (Level 51 -> 100 -> 1000+ -> Endless!)
            int chapter = (n - 1) / 5; // 10, 11, 12...
            int slot = (n - 1) % 5 + 1; // 1..5
            bool bonusGates = (chapter % 2 == 0 && slot != 3);
            bool bonusBarrels = (chapter % 3 == 1 && slot != 3 && slot != 5);
            bool bonusPortals = (chapter % 3 == 2 && slot == 2);

            LevelType mode = slot switch
            {
                1 => (chapter % 4) switch { 0 => LevelType.MultiplierGates, 1 => LevelType.FerrisWheel, 2 => LevelType.Armored, _ => LevelType.SpeedRush },
                2 => (chapter % 4) switch { 0 => LevelType.DominoBarrels, 1 => LevelType.PortalRicochet, 2 => LevelType.SnakeChain, _ => LevelType.GravityPulse },
                3 => (chapter % 3 == 0) ? LevelType.CrystalPyramid : (chapter % 3 == 1 ? LevelType.PinataBonus : LevelType.GoldenWave),
                4 => (chapter % 4) switch { 0 => LevelType.ShieldGates, 1 => LevelType.TetrisDrop, 2 => LevelType.PendulumSwing, _ => LevelType.MeteorShower },
                _ => (chapter % 4) switch { 0 => LevelType.PhaseBoss, 1 => LevelType.MiniBossDuo, 2 => LevelType.BossSpawner, _ => LevelType.Titan }
            };
            return (mode, bonusGates, bonusBarrels, bonusPortals);
        }

        public static LevelConfig GetLevel(int number)
        {
            int n = Mathf.Max(1, number);
            var (mode, gates, barrels, portals) = GetProductionLevelPlan(n);
            LevelConfig cfg = BuildConfigForMode(n, mode);
            cfg.ChapterName = GetChapterName(n);
            cfg.HasBonusGates = gates;
            cfg.HasBonusBarrels = barrels;
            cfg.HasBonusPortals = portals;
            return cfg;
        }

        private static LevelConfig BuildConfigForMode(int n, LevelType mode)
        {
            return mode switch
            {
                    LevelType.MultiplierGates => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 3 ? 5 : Mathf.Min(12, 5 + n / 3),
                        BaseHp = n <= 3 ? 10 + n * 2 : 12 + n * 3,
                        BallSpeed = Mathf.Min(75f, 22f + n * 1.1f),
                        BallRadiusMin = 46f, BallRadiusMax = 72f,
                        FormationType = FormationType.Wave, LevelType = LevelType.MultiplierGates, SpeedMultiplier = 1f
                    },
                    LevelType.DominoBarrels => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 5 ? 6 : Mathf.Min(14, 6 + n / 3),
                        BaseHp = n <= 5 ? 9 + n * 2 : 11 + n * 3,
                        BallSpeed = Mathf.Min(78f, 24f + n * 1.0f),
                        BallRadiusMin = 44f, BallRadiusMax = 68f,
                        FormationType = FormationType.Cluster, LevelType = LevelType.DominoBarrels, SpeedMultiplier = 1f
                    },
                    LevelType.PortalRicochet => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 6 ? 6 : Mathf.Min(13, 6 + n / 3),
                        BaseHp = n <= 6 ? 10 + n * 2 : 12 + n * 3,
                        BallSpeed = Mathf.Min(82f, 26f + n * 1.1f),
                        BallRadiusMin = 44f, BallRadiusMax = 66f,
                        FormationType = FormationType.Diamond, LevelType = LevelType.PortalRicochet, SpeedMultiplier = 1f
                    },
                    LevelType.CrystalPyramid => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = 28,
                        BaseHp = Mathf.Max(2, 2 + n / 5),
                        BallSpeed = 16f,
                        BallRadiusMin = 28f, BallRadiusMax = 30f,
                        FormationType = FormationType.Diamond, LevelType = LevelType.CrystalPyramid, IsBoss = false, SpeedMultiplier = 1f
                    },
                    LevelType.PhaseBoss => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = 1,
                        BaseHp = n <= 5 ? 55 : (n <= 15 ? 45 + n * 8 : 70 + n * 11),
                        BallSpeed = Mathf.Min(72f, 22f + n * 0.9f),
                        BallRadiusMin = n <= 5 ? 108f : Mathf.Min(138f, 110f + n * 0.8f),
                        BallRadiusMax = n <= 5 ? 108f : Mathf.Min(138f, 110f + n * 0.8f),
                        FormationType = FormationType.Random, LevelType = LevelType.PhaseBoss, IsBoss = true, SpeedMultiplier = 1f
                    },
                    LevelType.SnakeChain => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 6 ? 7 : (n <= 15 ? 9 : Mathf.Min(14, 9 + (n - 15) / 3)),
                        BaseHp = n <= 6 ? 6 : (n <= 15 ? 8 + n : 12 + n * 2),
                        BallSpeed = n <= 6 ? 26f : (n <= 15 ? 34f : 44f),
                        BallRadiusMin = 38f, BallRadiusMax = 44f,
                        FormationType = FormationType.Snake, LevelType = LevelType.SnakeChain, SpeedMultiplier = 1f
                    },
                    LevelType.Rain => new LevelConfig { LevelNumber = n, BallCount = n <= 10 ? 12 : (n <= 20 ? 16 : Mathf.Min(25, 18 + (n - 20) / 5)), BaseHp = n <= 10 ? 3 + n / 2 : (n <= 20 ? 5 + n / 2 : 7 + n), BallSpeed = n <= 10 ? 58f : (n <= 20 ? 80f : Mathf.Min(140f, 90f + (n - 20) * 2f)), BallRadiusMin = 22f, BallRadiusMax = 32f, FormationType = FormationType.Random, LevelType = LevelType.Rain, SpeedMultiplier = 1f },
                    LevelType.GoldenWave => new LevelConfig { LevelNumber = n, BallCount = n <= 10 ? 4 : (n <= 20 ? 5 : Mathf.Min(8, 5 + (n - 20) / 5)), BaseHp = n <= 10 ? 6 + n : (n <= 20 ? 9 + n * 2 : 12 + n * 3), BallSpeed = 30f + n * 1.5f, BallRadiusMin = 48f, BallRadiusMax = 70f, FormationType = FormationType.Wave, LevelType = LevelType.GoldenWave, SpeedMultiplier = 1f },
                    LevelType.Armored => new LevelConfig { LevelNumber = n, BallCount = n <= 15 ? 3 : (n <= 25 ? 4 : Mathf.Min(7, 4 + (n - 25) / 5)), BaseHp = n <= 15 ? 8 + n * 2 : (n <= 25 ? 10 + n * 3 : 12 + n * 4), BallSpeed = 35f + n * 2f, BallRadiusMin = 50f, BallRadiusMax = 75f, FormationType = FormationType.Line, LevelType = LevelType.Armored, SpeedMultiplier = 1f },
                    LevelType.MiniBossDuo => new LevelConfig { LevelNumber = n, BallCount = 2, BaseHp = n <= 15 ? 22 + n * 3 : (n <= 25 ? 26 + n * 5 : 32 + n * 7), BallSpeed = 25f + n * 1f, BallRadiusMin = n <= 15 ? 80f : (n <= 25 ? 90f : Mathf.Min(110f, 90f + (n - 25))), BallRadiusMax = n <= 15 ? 80f : (n <= 25 ? 90f : Mathf.Min(110f, 90f + (n - 25))), FormationType = FormationType.Random, LevelType = LevelType.MiniBossDuo, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.SpeedRush => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 5 : Mathf.Min(8, 5 + (n - 20) / 4), BaseHp = n <= 20 ? 6 + n * 2 : 8 + n * 3, BallSpeed = 58f + n * 2.2f, BallRadiusMin = 35f, BallRadiusMax = 55f, FormationType = FormationType.Cascade, LevelType = LevelType.SpeedRush, SpeedMultiplier = 1.45f },
                    LevelType.TetrisDrop => new LevelConfig { LevelNumber = n, BallCount = n <= 12 ? 6 : (n <= 25 ? 9 : Mathf.Min(14, 9 + (n - 25) / 5)), BaseHp = n <= 12 ? 4 + n / 2 : (n <= 25 ? 6 + n : 8 + n * 2), BallSpeed = 38f + n * 1.4f, BallRadiusMin = 30f, BallRadiusMax = 35f, FormationType = FormationType.Random, LevelType = LevelType.TetrisDrop, SpeedMultiplier = 1f },
                    LevelType.SplitFrenzy => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 25 ? 36 + n * 2 : 48 + n * 3, BallSpeed = 26f, BallRadiusMin = 115f, BallRadiusMax = 115f, FormationType = FormationType.Random, LevelType = LevelType.SplitFrenzy, SpeedMultiplier = 1f },
                    LevelType.MixedWave => new LevelConfig { LevelNumber = n, BallCount = n <= 25 ? 5 : (n <= 35 ? 6 : Mathf.Min(10, 6 + (n - 35) / 5)), BaseHp = n <= 25 ? 8 + n * 2 : 12 + n * 3, BallSpeed = 35f + n * 2f, BallRadiusMin = 38f, BallRadiusMax = 75f, FormationType = FormationType.Wave, LevelType = LevelType.MixedWave, SpeedMultiplier = 1f },
                    LevelType.MeteorShower => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 6 : (n <= 30 ? 8 : Mathf.Min(14, 8 + (n - 30) / 4)), BaseHp = n <= 20 ? 5 + n : (n <= 30 ? 7 + n * 2 : 9 + n * 3), BallSpeed = 115f + n * 2.5f, BallRadiusMin = 32f, BallRadiusMax = 55f, FormationType = FormationType.Random, LevelType = LevelType.MeteorShower, SpeedMultiplier = 1f },
                    LevelType.Titan => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 30 ? 65 + n * 5 : 85 + n * 8, BallSpeed = 18f, BallRadiusMin = n <= 30 ? 135f : Mathf.Min(160f, 135f + (n - 30) * 0.5f), BallRadiusMax = n <= 30 ? 135f : Mathf.Min(160f, 135f + (n - 30) * 0.5f), FormationType = FormationType.Random, LevelType = LevelType.Titan, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.GravityPulse => new LevelConfig { LevelNumber = n, BallCount = n <= 28 ? 4 : (n <= 38 ? 5 : Mathf.Min(8, 5 + (n - 38) / 4)), BaseHp = n <= 28 ? 8 + n * 2 : 12 + n * 3, BallSpeed = 38f + n * 1.8f, BallRadiusMin = 38f, BallRadiusMax = 65f, FormationType = FormationType.Diamond, LevelType = LevelType.GravityPulse, SpeedMultiplier = 1f },
                    LevelType.Pinball => new LevelConfig { LevelNumber = n, BallCount = n <= 12 ? 4 : (n <= 22 ? 5 : Mathf.Min(8, 5 + (n - 22) / 4)), BaseHp = n <= 12 ? 6 + n * 2 : (n <= 22 ? 9 + n * 3 : 12 + n * 4), BallSpeed = 75f + n * 2.5f, BallRadiusMin = 28f, BallRadiusMax = 46f, FormationType = FormationType.Pincer, LevelType = LevelType.Pinball, SpeedMultiplier = 1f },
                    LevelType.BouncyChaos => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 5 : (n <= 30 ? 6 : Mathf.Min(9, 6 + (n - 30) / 4)), BaseHp = n <= 20 ? 7 + n * 2 : 10 + n * 3, BallSpeed = 50f + n * 2.6f, BallRadiusMin = 34f, BallRadiusMax = 60f, FormationType = FormationType.Random, LevelType = LevelType.BouncyChaos, SpeedMultiplier = 1f },
                    LevelType.Growing => new LevelConfig { LevelNumber = n, BallCount = n <= 25 ? 4 : (n <= 35 ? 5 : Mathf.Min(7, 5 + (n - 35) / 5)), BaseHp = n <= 25 ? 6 + n * 2 : 10 + n * 3, BallSpeed = 26f + n * 1.2f, BallRadiusMin = 28f, BallRadiusMax = 45f, FormationType = FormationType.Wave, LevelType = LevelType.Growing, SpeedMultiplier = 1f },
                    LevelType.Zigzag => new LevelConfig { LevelNumber = n, BallCount = n <= 15 ? 4 : (n <= 25 ? 5 : Mathf.Min(8, 5 + (n - 25) / 4)), BaseHp = n <= 15 ? 7 + n * 2 : (n <= 25 ? 9 + n * 3 : 11 + n * 4), BallSpeed = 35f + n * 2f, BallRadiusMin = 36f, BallRadiusMax = 64f, FormationType = FormationType.Snake, LevelType = LevelType.Zigzag, SpeedMultiplier = 1f },
                    LevelType.BossSpawner => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 15 ? 75 + n * 6 : (n <= 25 ? 95 + n * 9 : 115 + n * 12), BallSpeed = Mathf.Min(110f, 60f + n * 1.2f), BallRadiusMin = 50f, BallRadiusMax = 50f, FormationType = FormationType.Random, LevelType = LevelType.BossSpawner, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.Duel => new LevelConfig { LevelNumber = n, BallCount = n <= 12 ? 5 : (n <= 22 ? 6 : Mathf.Min(10, 6 + (n - 22) / 5)), BaseHp = n <= 12 ? 10 + n * 3 : (n <= 22 ? 15 + n * 4 : 20 + n * 5), BallSpeed = Mathf.Min(95f, 30f + n * 1.0f), BallRadiusMin = 55f, BallRadiusMax = 85f, FormationType = FormationType.Random, LevelType = LevelType.Duel, SpeedMultiplier = 1f },
                    LevelType.FerrisWheel => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 10 ? 7 : Mathf.Min(10, 7 + n / 15), // 1 central core + 6..9 orbiting satellites
                        BaseHp = n <= 5 ? 8 : (n <= 20 ? 10 + n : 14 + n * 2),
                        BallSpeed = Mathf.Min(70f, 24f + n * 0.6f),
                        BallRadiusMin = 36f, BallRadiusMax = 44f,
                        FormationType = FormationType.Random, LevelType = LevelType.FerrisWheel, SpeedMultiplier = 1f
                    },
                    LevelType.BombChain => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 10 ? 7 : Mathf.Min(14, 7 + n / 6),
                        BaseHp = n <= 10 ? 8 + n : 12 + n * 2,
                        BallSpeed = Mathf.Min(80f, 28f + n * 0.8f),
                        BallRadiusMin = 42f, BallRadiusMax = 66f,
                        FormationType = FormationType.Wave, LevelType = LevelType.BombChain, SpeedMultiplier = 1f
                    },
                    LevelType.PendulumSwing => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 10 ? 4 : Mathf.Min(8, 4 + n / 12),
                        BaseHp = n <= 10 ? 10 + n : 14 + n * 2,
                        BallSpeed = Mathf.Min(75f, 26f + n * 0.7f),
                        BallRadiusMin = 48f, BallRadiusMax = 68f,
                        FormationType = FormationType.Line, LevelType = LevelType.PendulumSwing, SpeedMultiplier = 1f
                    },
                    LevelType.ShieldGates => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = n <= 12 ? 5 : Mathf.Min(10, 5 + n / 10),
                        BaseHp = n <= 12 ? 8 + n : 12 + n * 2,
                        BallSpeed = Mathf.Min(80f, 28f + n * 0.7f),
                        BallRadiusMin = 44f, BallRadiusMax = 66f,
                        FormationType = FormationType.Wave, LevelType = LevelType.ShieldGates, SpeedMultiplier = 1f
                    },
                    LevelType.PinataBonus => new LevelConfig
                    {
                        LevelNumber = n,
                        BallCount = 1,
                        BaseHp = n <= 5 ? 32 : (n <= 25 ? 40 + n * 3 : 60 + n * 4),
                        BallSpeed = 24f,
                        BallRadiusMin = 98f, BallRadiusMax = 98f,
                        FormationType = FormationType.Random, LevelType = LevelType.PinataBonus, IsBoss = false, SpeedMultiplier = 1f
                    },
                    _ => CreateNormalConfig(n, LevelType.Normal)
                };
        }

        private static LevelConfig CreateNormalConfig(int n, LevelType type)
        {
            int ballCount = n == 1 ? 3 : (n == 2 ? 4 : (n <= 9 ? Mathf.Clamp(3 + (n - 3) / 2, 3, 5) : (n <= 19 ? Mathf.Clamp(4 + (n - 10) / 2, 4, 7) : Mathf.Clamp(6 + (n - 20) / 3, 6, 15))));
            int baseHp = n <= 2 ? 6 + n * 2 : (n <= 9 ? 7 + n * 2 : (n <= 19 ? 9 + n * 3 : 12 + n * 4));
            float radiusMin = n <= 4 ? 62f : (n <= 9 ? 58f : (n <= 19 ? 52f : 48f));
            float radiusMax = n <= 4 ? 86f : (n <= 9 ? 82f : (n <= 19 ? 76f : Mathf.Min(85f, 70f + n * 0.3f)));
            float ballSpeed = n <= 2 ? 18f : (n <= 4 ? 22f : (n <= 9 ? 26f + (n - 5) * 4f : (n <= 19 ? 45f + (n - 10) * 3.5f : Mathf.Min(130f, 80f + (n - 20) * 2f))));
            FormationType formation = GetFormationType(n);

            return new LevelConfig
            {
                LevelNumber = n, BallCount = ballCount, BaseHp = baseHp, BallSpeed = ballSpeed,
                BallRadiusMin = radiusMin, BallRadiusMax = radiusMax,
                FormationType = formation, LevelType = type, IsBoss = false, SpeedMultiplier = 1f
            };
        }
    }
}
