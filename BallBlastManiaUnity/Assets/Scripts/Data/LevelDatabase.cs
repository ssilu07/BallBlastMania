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
            _ => "ARCADE"
        };

        private static LevelType? GetSpecialType(int n)
        {
            switch (n)
            {
                // Chapter 1 (1–10): Showcase every signature & new pattern early!
                case 2: return LevelType.FerrisWheel;
                case 3: return LevelType.PinataBonus;
                case 4: return LevelType.SnakeChain;
                case 6: return LevelType.BombChain;
                case 7: return LevelType.PendulumSwing;
                case 8: return LevelType.TetrisDrop;
                case 9: return LevelType.ShieldGates;
                case 10: return LevelType.MiniBossDuo;

                // Chapter 2 (11–20)
                case 11: return LevelType.Rain;
                case 12: return LevelType.FerrisWheel;
                case 13: return LevelType.GoldenWave;
                case 14: return LevelType.SnakeChain;
                case 15: return LevelType.BossSpawner;
                case 16: return LevelType.ShieldGates;
                case 17: return LevelType.BombChain;
                case 18: return LevelType.Pinball;
                case 19: return LevelType.GravityPulse;
                case 20: return LevelType.Titan;

                // Chapter 3 (21–30)
                case 21: return LevelType.Duel;
                case 22: return LevelType.PendulumSwing;
                case 23: return LevelType.PinataBonus;
                case 24: return LevelType.SnakeChain;
                case 25: return LevelType.Boss;
                case 26: return LevelType.TetrisDrop;
                case 27: return LevelType.MeteorShower;
                case 28: return LevelType.Armored;
                case 29: return LevelType.SplitFrenzy;
                case 30: return LevelType.BossSpawner;

                default:
                    if (n >= 31)
                    {
                        // Unlimited 10-Level Chapter Rhythm (Level 31 -> 1000+ -> Endless!)
                        int chapter = (n - 1) / 10; // 3, 4, 5, ...
                        int slot = (n - 1) % 10 + 1; // 1..10
                        return slot switch
                        {
                            1 => (chapter % 2 == 0) ? LevelType.MixedWave : LevelType.Normal,
                            2 => (chapter % 3 == 0) ? LevelType.FerrisWheel : (chapter % 3 == 1 ? LevelType.SplitFrenzy : LevelType.Duel),
                            3 => (chapter % 2 == 0) ? LevelType.PinataBonus : LevelType.GoldenWave,
                            4 => (chapter % 2 == 0) ? LevelType.SnakeChain : LevelType.PendulumSwing,
                            5 => (chapter % 2 == 0) ? LevelType.MiniBossDuo : LevelType.Boss,
                            6 => (chapter % 2 == 0) ? LevelType.ShieldGates : LevelType.TetrisDrop,
                            7 => (chapter % 3 == 0) ? LevelType.BombChain : (chapter % 3 == 1 ? LevelType.Rain : LevelType.MeteorShower),
                            8 => (chapter % 3 == 0) ? LevelType.Pinball : (chapter % 3 == 1 ? LevelType.Armored : LevelType.GravityPulse),
                            9 => (chapter % 3 == 0) ? LevelType.BouncyChaos : (chapter % 3 == 1 ? LevelType.SpeedRush : LevelType.Zigzag),
                            _ => (chapter % 3 == 0) ? LevelType.Titan : (chapter % 3 == 1 ? LevelType.BossSpawner : LevelType.MiniBossDuo)
                        };
                    }
                    return null;
            }
        }

        public static LevelConfig GetLevel(int number)
        {
            int n = Mathf.Max(1, number);

            // Signature milestone boss encounters before generic 5-stage bosses
            if (n == 10 || n == 15 || n == 20 || n == 30 || (n >= 31 && (n % 10 == 0 || n % 10 == 5)))
            {
                // Handled cleanly by GetSpecialType (10-Level Chapter Rhythm)
            }
            else if (n % 5 == 0)
            {
                int bossHp = n <= 5 ? 36 : (n <= 15 ? 25 + n * 5 : (n <= 25 ? 30 + n * 6 : 35 + n * 8));
                float bossRadius = n <= 5 ? 105f : (n <= 15 ? 115f : Mathf.Min(135f, 115f + (n - 15) * 1.2f));
                float bossSpeed = n <= 5 ? 24f : (n <= 15 ? 34f : (n <= 25 ? 48f : Mathf.Min(90f, 52f + (n - 25) * 1f)));
                return new LevelConfig
                {
                    LevelNumber = n, BallCount = 1, BaseHp = bossHp, BallSpeed = bossSpeed,
                    BallRadiusMin = bossRadius, BallRadiusMax = bossRadius,
                    FormationType = FormationType.Random, LevelType = LevelType.Boss, IsBoss = true, SpeedMultiplier = 1f
                };
            }

            var special = GetSpecialType(n);
            if (special.HasValue)
            {
                return special.Value switch
                {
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

            return CreateNormalConfig(n, LevelType.Normal);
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
