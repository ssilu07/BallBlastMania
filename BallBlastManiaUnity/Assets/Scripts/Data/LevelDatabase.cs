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
            if (level <= 3) return FormationType.Random;
            return NonRandomFormations[(level - 4) % NonRandomFormations.Length];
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
            float spacing = ballRadius * 2.2f;
            float margin = ballRadius + 0.2f;
            float leftX = -arenaWidth * 0.5f + margin;
            float rightX = arenaWidth * 0.5f - margin;
            float dropAmount = ballRadius * 2.4f;

            int totalPoints = Mathf.RoundToInt(ballCount * 3 + 200);
            var points = new List<Vector2>(totalPoints);

            float x = leftX;
            float y = 11.5f; // Top of 3D arena
            bool movingRight = true;

            while (points.Count < totalPoints)
            {
                points.Add(new Vector2(x, y));
                if (movingRight)
                {
                    x += spacing;
                    if (x >= rightX)
                    {
                        x = rightX;
                        y -= dropAmount;
                        movingRight = false;
                        points.Add(new Vector2(x, y));
                    }
                }
                else
                {
                    x -= spacing;
                    if (x <= leftX)
                    {
                        x = leftX;
                        y -= dropAmount;
                        movingRight = true;
                        points.Add(new Vector2(x, y));
                    }
                }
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
            _ => "ARCADE"
        };

        private static LevelType? GetSpecialType(int n)
        {
            switch (n)
            {
                case 6: return LevelType.MixedWave;
                case 7: return LevelType.Rain;
                case 8: return LevelType.GoldenWave;
                case 9: return LevelType.Pinball;
                case 11: return LevelType.Duel;
                case 12: return LevelType.Armored;
                case 13: return LevelType.Zigzag;
                case 14: return LevelType.MiniBossDuo;
                case 16: return LevelType.BouncyChaos;
                case 17: return LevelType.SpeedRush;
                case 18: return LevelType.TetrisDrop;
                case 19: return LevelType.MeteorShower;
                case 21: return LevelType.SplitFrenzy;
                case 22: return LevelType.GoldenWave;
                case 23: return LevelType.Growing;
                case 24: return LevelType.MixedWave;
                case 26: return LevelType.Rain;
                case 27: return LevelType.GravityPulse;
                case 28: return LevelType.Titan;
                default:
                    if (n >= 29)
                    {
                        return ((n - 29) % 20) switch
                        {
                            0 => LevelType.Rain,
                            1 => LevelType.GoldenWave,
                            2 => LevelType.Armored,
                            3 => LevelType.SplitFrenzy,
                            4 => LevelType.BouncyChaos,
                            5 => LevelType.MiniBossDuo,
                            6 => LevelType.MixedWave,
                            7 => LevelType.Zigzag,
                            8 => LevelType.SpeedRush,
                            9 => LevelType.TetrisDrop,
                            10 => LevelType.Growing,
                            11 => LevelType.MeteorShower,
                            12 => LevelType.GravityPulse,
                            13 => LevelType.Pinball,
                            14 => LevelType.Titan,
                            15 => LevelType.Duel,
                            16 => LevelType.BossSpawner,
                            _ => null
                        };
                    }
                    return null;
            }
        }

        public static LevelConfig GetLevel(int number)
        {
            int n = Mathf.Max(1, number);

            if (n % 5 == 0)
            {
                int bossHp = n <= 5 ? 30 : (n <= 10 ? 20 + n * 5 : (n <= 20 ? 20 + n * 6 : 20 + n * 8));
                float bossRadius = n <= 5 ? 100f : (n <= 10 ? 110f : Mathf.Min(130f, 110f + (n - 10) * 1.5f));
                float bossSpeed = n <= 5 ? 20f : (n <= 10 ? 30f : (n <= 20 ? 45f : Mathf.Min(90f, 50f + (n - 20) * 1f)));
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
                    LevelType.Rain => new LevelConfig { LevelNumber = n, BallCount = n <= 10 ? 15 : (n <= 20 ? 18 : Mathf.Min(25, 20 + (n - 20) / 5)), BaseHp = n <= 10 ? 2 + n / 3 : (n <= 20 ? 4 + n / 2 : 6 + n), BallSpeed = n <= 10 ? 60f : (n <= 20 ? 80f : Mathf.Min(140f, 90f + (n - 20) * 2f)), BallRadiusMin = 18f, BallRadiusMax = 28f, FormationType = FormationType.Random, LevelType = LevelType.Rain, SpeedMultiplier = 1f },
                    LevelType.GoldenWave => new LevelConfig { LevelNumber = n, BallCount = n <= 10 ? 3 : (n <= 20 ? 4 : Mathf.Min(8, 4 + (n - 20) / 5)), BaseHp = n <= 10 ? 5 + n : (n <= 20 ? 8 + n * 2 : 10 + n * 3), BallSpeed = 30f + n * 1.5f, BallRadiusMin = 45f, BallRadiusMax = 70f, FormationType = FormationType.Wave, LevelType = LevelType.GoldenWave, SpeedMultiplier = 1f },
                    LevelType.Armored => new LevelConfig { LevelNumber = n, BallCount = n <= 15 ? 3 : (n <= 25 ? 4 : Mathf.Min(7, 4 + (n - 25) / 5)), BaseHp = n <= 15 ? 8 + n * 2 : (n <= 25 ? 10 + n * 3 : 12 + n * 4), BallSpeed = 35f + n * 2f, BallRadiusMin = 50f, BallRadiusMax = 75f, FormationType = FormationType.Line, LevelType = LevelType.Armored, SpeedMultiplier = 1f },
                    LevelType.MiniBossDuo => new LevelConfig { LevelNumber = n, BallCount = 2, BaseHp = n <= 15 ? 20 + n * 3 : (n <= 25 ? 25 + n * 5 : 30 + n * 7), BallSpeed = 25f + n * 1f, BallRadiusMin = n <= 15 ? 80f : (n <= 25 ? 90f : Mathf.Min(110f, 90f + (n - 25))), BallRadiusMax = n <= 15 ? 80f : (n <= 25 ? 90f : Mathf.Min(110f, 90f + (n - 25))), FormationType = FormationType.Random, LevelType = LevelType.MiniBossDuo, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.SpeedRush => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 4 : Mathf.Min(8, 4 + (n - 20) / 4), BaseHp = n <= 20 ? 5 + n * 2 : 8 + n * 3, BallSpeed = 60f + n * 2.5f, BallRadiusMin = 35f, BallRadiusMax = 55f, FormationType = FormationType.Cascade, LevelType = LevelType.SpeedRush, SpeedMultiplier = 1.5f },
                    LevelType.TetrisDrop => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 8 : (n <= 30 ? 10 : Mathf.Min(15, 10 + (n - 30) / 5)), BaseHp = n <= 20 ? 3 + n / 2 : (n <= 30 ? 5 + n : 8 + n * 2), BallSpeed = 40f + n * 1.5f, BallRadiusMin = 30f, BallRadiusMax = 35f, FormationType = FormationType.Random, LevelType = LevelType.TetrisDrop, SpeedMultiplier = 1f },
                    LevelType.SplitFrenzy => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 25 ? 40 + n * 2 : 50 + n * 3, BallSpeed = 25f, BallRadiusMin = 120f, BallRadiusMax = 120f, FormationType = FormationType.Random, LevelType = LevelType.SplitFrenzy, SpeedMultiplier = 1f },
                    LevelType.MixedWave => new LevelConfig { LevelNumber = n, BallCount = n <= 25 ? 5 : (n <= 35 ? 6 : Mathf.Min(10, 6 + (n - 35) / 5)), BaseHp = n <= 25 ? 8 + n * 2 : 12 + n * 3, BallSpeed = 35f + n * 2f, BallRadiusMin = 35f, BallRadiusMax = 75f, FormationType = FormationType.Wave, LevelType = LevelType.MixedWave, SpeedMultiplier = 1f },
                    LevelType.MeteorShower => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 6 : (n <= 30 ? 8 : Mathf.Min(14, 8 + (n - 30) / 4)), BaseHp = n <= 20 ? 4 + n : (n <= 30 ? 6 + n * 2 : 8 + n * 3), BallSpeed = 120f + n * 3f, BallRadiusMin = 30f, BallRadiusMax = 55f, FormationType = FormationType.Random, LevelType = LevelType.MeteorShower, SpeedMultiplier = 1f },
                    LevelType.Titan => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 30 ? 60 + n * 5 : 80 + n * 8, BallSpeed = 15f, BallRadiusMin = n <= 30 ? 140f : Mathf.Min(160f, 140f + (n - 30) * 0.5f), BallRadiusMax = n <= 30 ? 140f : Mathf.Min(160f, 140f + (n - 30) * 0.5f), FormationType = FormationType.Random, LevelType = LevelType.Titan, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.GravityPulse => new LevelConfig { LevelNumber = n, BallCount = n <= 28 ? 4 : (n <= 38 ? 5 : Mathf.Min(8, 5 + (n - 38) / 4)), BaseHp = n <= 28 ? 8 + n * 2 : 12 + n * 3, BallSpeed = 40f + n * 2f, BallRadiusMin = 35f, BallRadiusMax = 65f, FormationType = FormationType.Diamond, LevelType = LevelType.GravityPulse, SpeedMultiplier = 1f },
                    LevelType.Pinball => new LevelConfig { LevelNumber = n, BallCount = n <= 12 ? 3 : (n <= 22 ? 4 : Mathf.Min(7, 4 + (n - 22) / 4)), BaseHp = n <= 12 ? 5 + n * 2 : (n <= 22 ? 8 + n * 3 : 10 + n * 4), BallSpeed = 80f + n * 3f, BallRadiusMin = 25f, BallRadiusMax = 45f, FormationType = FormationType.Pincer, LevelType = LevelType.Pinball, SpeedMultiplier = 1f },
                    LevelType.BouncyChaos => new LevelConfig { LevelNumber = n, BallCount = n <= 20 ? 4 : (n <= 30 ? 5 : Mathf.Min(9, 5 + (n - 30) / 4)), BaseHp = n <= 20 ? 6 + n * 2 : 10 + n * 3, BallSpeed = 50f + n * 3f, BallRadiusMin = 30f, BallRadiusMax = 60f, FormationType = FormationType.Random, LevelType = LevelType.BouncyChaos, SpeedMultiplier = 1f },
                    LevelType.Growing => new LevelConfig { LevelNumber = n, BallCount = n <= 25 ? 3 : (n <= 35 ? 4 : Mathf.Min(7, 4 + (n - 35) / 5)), BaseHp = n <= 25 ? 6 + n * 2 : 10 + n * 3, BallSpeed = 25f + n * 1.2f, BallRadiusMin = 25f, BallRadiusMax = 45f, FormationType = FormationType.Wave, LevelType = LevelType.Growing, SpeedMultiplier = 1f },
                    LevelType.Zigzag => new LevelConfig { LevelNumber = n, BallCount = n <= 15 ? 4 : (n <= 25 ? 5 : Mathf.Min(8, 5 + (n - 25) / 4)), BaseHp = n <= 15 ? 6 + n * 2 : (n <= 25 ? 8 + n * 3 : 10 + n * 4), BallSpeed = 35f + n * 2f, BallRadiusMin = 35f, BallRadiusMax = 65f, FormationType = FormationType.Snake, LevelType = LevelType.Zigzag, SpeedMultiplier = 1f },
                    LevelType.BossSpawner => new LevelConfig { LevelNumber = n, BallCount = 1, BaseHp = n <= 10 ? 80 + n * 8 : (n <= 20 ? 100 + n * 10 : 120 + n * 12), BallSpeed = 60f + n * 3f, BallRadiusMin = 50f, BallRadiusMax = 50f, FormationType = FormationType.Random, LevelType = LevelType.BossSpawner, IsBoss = true, SpeedMultiplier = 1f },
                    LevelType.Duel => new LevelConfig { LevelNumber = n, BallCount = n <= 12 ? 5 : (n <= 22 ? 6 : Mathf.Min(10, 6 + (n - 22) / 5)), BaseHp = n <= 12 ? 10 + n * 3 : (n <= 22 ? 15 + n * 4 : 20 + n * 5), BallSpeed = 30f + n * 1.5f, BallRadiusMin = 55f, BallRadiusMax = 85f, FormationType = FormationType.Random, LevelType = LevelType.Duel, SpeedMultiplier = 1f },
                    _ => CreateNormalConfig(n, LevelType.Normal)
                };
            }

            bool isSnake = n >= 33 && n % 10 == 3;
            return CreateNormalConfig(n, isSnake ? LevelType.SnakeChain : LevelType.Normal);
        }

        private static LevelConfig CreateNormalConfig(int n, LevelType type)
        {
            int ballCount = n <= 2 ? 1 : (n <= 4 ? 2 : (n <= 9 ? Mathf.Clamp(2 + (n - 5) / 2, 2, 3) : (n <= 14 ? Mathf.Clamp(3 + (n - 10) / 2, 3, 5) : (n <= 19 ? Mathf.Clamp(4 + (n - 15) / 2, 4, 7) : Mathf.Clamp(5 + (n - 20) / 3, 5, 15)))));
            int baseHp = n <= 4 ? 4 + n : (n <= 9 ? 6 + n * 2 : (n <= 19 ? 8 + n * 3 : 10 + n * 4));
            float radiusMin = n <= 4 ? 75f : (n <= 9 ? 65f : (n <= 19 ? 55f : 50f));
            float radiusMax = n <= 4 ? 95f : (n <= 9 ? 85f : (n <= 19 ? 78f : Mathf.Min(85f, 70f + n * 0.3f)));
            float ballSpeed = n <= 2 ? 15f : (n <= 4 ? 22f : (n <= 9 ? 25f + (n - 5) * 5f : (n <= 19 ? 45f + (n - 10) * 4f : Mathf.Min(130f, 80f + (n - 20) * 2f))));
            FormationType formation = n <= 9 ? FormationType.Random : GetFormationType(n);

            return new LevelConfig
            {
                LevelNumber = n, BallCount = ballCount, BaseHp = baseHp, BallSpeed = ballSpeed,
                BallRadiusMin = radiusMin, BallRadiusMax = radiusMax,
                FormationType = formation, LevelType = type, IsBoss = false, SpeedMultiplier = 1f
            };
        }
    }
}
