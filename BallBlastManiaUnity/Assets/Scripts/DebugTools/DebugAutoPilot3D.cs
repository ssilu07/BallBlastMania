#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using BallBlastMania.Core;
using BallBlastMania.Data;
using BallBlastMania.Visuals;
using UnityEngine;

namespace BallBlastMania.DebugTools
{
    public enum DebugBotStyle
    {
        Pro,
        Chill
    }

    /// <summary>
    /// Pure C# 3D physics-based Auto-Pilot for BallBlastMania 3D (zero ML/AI APIs).
    /// Handles all 25 LevelTypes, moving ShieldGates, TetrisDrop, SnakeChain, FerrisWheel,
    /// PendulumSwing, SplitFrenzy, Power-ups, Coins, and optional Active Skills.
    /// </summary>
    public class DebugAutoPilot3D
    {
        private const float Gravity = 6.2f;
        private const float MaxFallSpeed = 8.4f;
        private const float CannonY = 0.42f;
        private const float CannonHalfWidth = 0.58f;
        private const float CannonHeight = 1.25f;

        private readonly List<GameManager.DebugBallSnapshot> _balls = new();
        private readonly List<(Vector2 pos, PowerUpType type)> _powerUps = new();
        private readonly List<Vector2> _coins = new();
        private readonly List<(Vector2 pos, float halfW)> _gates = new();

        private readonly List<BallPrediction> _predictions = new();
        private readonly List<float> _candidates = new(44);

        private int _stickyTargetId = -1;
        private float _smoothedTargetX;
        private bool _initialized;

        private struct BallPrediction
        {
            public float Radius;
            public float[] Xs;
            public float[] Ys;
        }

        public void Reset()
        {
            _stickyTargetId = -1;
            _smoothedTargetX = 0f;
            _initialized = false;
        }

        public void Tick(GameManager gm, float dt, DebugBotStyle style, bool autoSkills)
        {
            if (gm == null || gm.ScreenState != AppScreenState.Playing || dt <= 0f) return;

            gm.DebugGetSnapshot(_balls, _powerUps, _coins, _gates);

            float clampX = Arena3DEnvironment.ArenaHalfWidth - CannonHalfWidth - 0.15f;
            float cannonX = gm.DebugCannonX;
            if (!_initialized)
            {
                _smoothedTargetX = cannonX;
                _initialized = true;
            }

            if (autoSkills)
            {
                TryTriggerSmartSkills(gm, cannonX);
            }

            float rawDesiredX = ComputeDesiredX(gm, cannonX, clampX, style);
            rawDesiredX = Mathf.Clamp(rawDesiredX, -clampX, clampX);

            float alpha = Mathf.Clamp(dt * 18f, 0.25f, 1f);
            _smoothedTargetX = Mathf.Lerp(_smoothedTargetX, rawDesiredX, alpha);

            float maxSpeed = style == DebugBotStyle.Pro ? 13.8f : 8.9f;
            float diff = _smoothedTargetX - cannonX;
            if (Mathf.Abs(diff) > 0.03f)
            {
                float maxStep = maxSpeed * dt;
                gm.DebugCannonX = cannonX + Mathf.Clamp(diff, -maxStep, maxStep);
            }
        }

        private void TryTriggerSmartSkills(GameManager gm, float cannonX)
        {
            // Emergency Shield if any ball is very close to cannon
            bool immediateThreat = false;
            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                if (b.TetrisRow == -99) continue;
                float dx = Mathf.Abs(b.Pos.x - cannonX);
                if (b.Pos.y - b.Radius < CannonY + CannonHeight + 1.0f && dx < b.Radius + CannonHalfWidth + 0.75f)
                {
                    immediateThreat = true;
                    break;
                }
            }

            if (immediateThreat && !gm.HasShield)
            {
                gm.TryActivateSkill(PowerUpType.Shield);
            }

            // Offensive skills when wave is active / crowded / boss
            if (!gm.ActivePowerUp.HasValue && (_balls.Count >= 3 || gm.HasActiveBoss))
            {
                if (!gm.TryActivateSkill(PowerUpType.TripleShot))
                {
                    if (!gm.TryActivateSkill(PowerUpType.MegaBlast))
                    {
                        gm.TryActivateSkill(PowerUpType.RapidFire);
                    }
                }
            }
        }

        private float ComputeDesiredX(GameManager gm, float cannonX, float clampX, DebugBotStyle style)
        {
            if (_balls.Count == 0)
            {
                if (_powerUps.Count > 0)
                {
                    var bestPu = _powerUps[0];
                    for (int i = 1; i < _powerUps.Count; i++)
                        if (_powerUps[i].pos.y < bestPu.pos.y) bestPu = _powerUps[i];
                    return bestPu.pos.x;
                }
                if (_coins.Count > 0)
                {
                    float bestDist = float.MaxValue;
                    float cx = 0f;
                    for (int i = 0; i < _coins.Count; i++)
                    {
                        float d = Mathf.Abs(_coins[i].x - cannonX);
                        if (d < bestDist) { bestDist = d; cx = _coins[i].x; }
                    }
                    return cx;
                }
                return 0f;
            }

            var levelType = gm.CurrentLevelConfig.LevelType;
            if (levelType == LevelType.TetrisDrop)
            {
                return ChooseTetrisTargetX(cannonX, clampX);
            }

            // Collect bouncing/threatening balls (exclude fixed BossSpawner block TetrisRow == -99)
            GameManager.DebugBallSnapshot? spawner = null;
            for (int i = 0; i < _balls.Count; i++)
            {
                if (_balls[i].TetrisRow == -99)
                {
                    spawner = _balls[i];
                    break;
                }
            }

            const float horizon = 0.72f;
            const int steps = 12;
            float stepDt = horizon / steps;

            BuildPredictions(gm, steps, stepDt);
            var primaryTarget = ChoosePrimaryTarget(gm, cannonX, spawner);

            _candidates.Clear();
            const int gridCount = 31;
            for (int i = 0; i < gridCount; i++)
            {
                float t = (float)i / (gridCount - 1);
                _candidates.Add(Mathf.Lerp(-clampX, clampX, t));
            }
            _candidates.Add(cannonX);
            if (primaryTarget.HasValue)
            {
                var pt = primaryTarget.Value;
                _candidates.Add(Mathf.Clamp(pt.Pos.x, -clampX, clampX));
                _candidates.Add(Mathf.Clamp(pt.Pos.x - pt.Radius * 0.75f, -clampX, clampX));
                _candidates.Add(Mathf.Clamp(pt.Pos.x + pt.Radius * 0.75f, -clampX, clampX));
            }
            for (int i = 0; i < _powerUps.Count; i++)
            {
                if (_powerUps[i].pos.y < 8.5f)
                    _candidates.Add(Mathf.Clamp(_powerUps[i].pos.x, -clampX, clampX));
            }

            float maxSpeed = style == DebugBotStyle.Pro ? 13.8f : 8.9f;
            float arenaWidth = Arena3DEnvironment.ArenaHalfWidth * 2f;

            float bestX = cannonX;
            float bestScore = float.NegativeInfinity;

            for (int c = 0; c < _candidates.Count; c++)
            {
                float candX = _candidates[c];
                float dangerPenalty = EvaluateDanger(cannonX, candX, maxSpeed, steps, stepDt);
                float score = -dangerPenalty;

                // Attack reward
                if (primaryTarget.HasValue)
                {
                    var tgt = primaryTarget.Value;
                    float distToTarget = Mathf.Abs(candX - tgt.Pos.x);
                    float attackReward = (1f - distToTarget / arenaWidth) * 145f;

                    // Split caution: if low ball is about to split, offset slightly instead of dead-center
                    bool aboutToSplit = tgt.BlockWidth <= 0.01f &&
                                        tgt.Hp <= gm.DebugEffectiveDamage * 3 &&
                                        tgt.Radius > 0.36f &&
                                        tgt.Pos.y < 5.2f;
                    if (aboutToSplit && distToTarget < tgt.Radius * 0.35f)
                    {
                        attackReward -= 35f;
                    }
                    score += attackReward;

                    // ShieldGates awareness: avoid shooting directly into horizontal bumper bars
                    if (_gates.Count > 0 && tgt.Pos.y > 5.0f)
                    {
                        for (int gi = 0; gi < _gates.Count; gi++)
                        {
                            var g = _gates[gi];
                            if (Mathf.Abs(candX - g.pos.x) < g.halfW + 0.14f)
                            {
                                score -= 55f;
                            }
                        }
                    }
                }

                // Power-up collection reward
                for (int i = 0; i < _powerUps.Count; i++)
                {
                    var pu = _powerUps[i];
                    if (pu.pos.y < 9.5f)
                    {
                        float puDist = Mathf.Abs(candX - pu.pos.x) / arenaWidth;
                        float urgency = Mathf.Clamp(1f - pu.pos.y / 11f, 0.25f, 1.0f);
                        float boost = pu.type switch
                        {
                            PowerUpType.Shield or PowerUpType.MegaBlast or PowerUpType.TripleShot => 1.35f,
                            PowerUpType.RapidFire or PowerUpType.Freeze => 1.2f,
                            _ => 0.85f
                        };
                        score += (1f - puDist) * 185f * urgency * boost;
                    }
                }

                // Opportunistic coin pickup when safe
                if (dangerPenalty < 15f && _coins.Count > 0)
                {
                    float minCoinDist = float.MaxValue;
                    for (int i = 0; i < _coins.Count; i++)
                    {
                        if (_coins[i].y < 3.6f)
                        {
                            float d = Mathf.Abs(_coins[i].x - candX);
                            if (d < minCoinDist) minCoinDist = d;
                        }
                    }
                    if (minCoinDist < arenaWidth)
                    {
                        score += (1f - minCoinDist / arenaWidth) * 30f;
                    }
                }

                // Anti-jitter & gentle center readiness
                score -= (Mathf.Abs(candX - cannonX) / arenaWidth) * 12f;
                score -= (Mathf.Abs(candX) / Arena3DEnvironment.ArenaHalfWidth) * 5f;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestX = candX;
                }
            }

            return bestX;
        }

        private float ChooseTetrisTargetX(float cannonX, float clampX)
        {
            float lowestBottom = float.MaxValue;
            for (int i = 0; i < _balls.Count; i++)
            {
                float bottom = _balls[i].Pos.y - _balls[i].Radius;
                if (bottom < lowestBottom) lowestBottom = bottom;
            }

            GameManager.DebugBallSnapshot? bestBlock = null;
            float bestCost = float.MaxValue;
            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                float bottom = b.Pos.y - b.Radius;
                if (bottom > lowestBottom + 1.0f) continue;

                float cost = b.Hp * 10f + Mathf.Abs(b.Pos.x - cannonX) * 0.4f;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestBlock = b;
                }
            }

            return bestBlock.HasValue ? Mathf.Clamp(bestBlock.Value.Pos.x, -clampX, clampX) : 0f;
        }

        private GameManager.DebugBallSnapshot? ChoosePrimaryTarget(
            GameManager gm,
            float cannonX,
            GameManager.DebugBallSnapshot? spawner)
        {
            if (spawner.HasValue)
            {
                bool urgentSpawn = false;
                for (int i = 0; i < _balls.Count; i++)
                {
                    if (_balls[i].TetrisRow != -99 && _balls[i].Pos.y - _balls[i].Radius < 6.2f)
                    {
                        urgentSpawn = true;
                        break;
                    }
                }
                if (!urgentSpawn) return spawner;
            }

            GameManager.DebugBallSnapshot? best = null;
            float bestUtility = float.NegativeInfinity;
            float arenaW = Arena3DEnvironment.ArenaHalfWidth * 2f;

            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                if (b.TetrisRow == -99) continue;

                float heightUrgency = Mathf.Clamp01(1f - b.Pos.y / 13f);
                float lowHpBonus = b.Hp <= gm.DebugEffectiveDamage * 5 ? 40f : 0f;
                float goldenBonus = b.IsGolden ? 15f : 0f;
                float snakeHeadBonus = (gm.DebugSnakeActive && b.SnakeSlot == 0) ? 55f : 0f;
                float stickyBonus = b.Id == _stickyTargetId ? 20f : 0f;
                float distPenalty = (Mathf.Abs(b.Pos.x - cannonX) / arenaW) * 32f;

                float utility = heightUrgency * 110f + lowHpBonus + goldenBonus + snakeHeadBonus + stickyBonus - distPenalty;
                if (utility > bestUtility)
                {
                    bestUtility = utility;
                    best = b;
                }
            }

            if (best.HasValue) _stickyTargetId = best.Value.Id;
            return best;
        }

        private void BuildPredictions(GameManager gm, int steps, float stepDt)
        {
            _predictions.Clear();

            var levelType = gm.CurrentLevelConfig.LevelType;
            float freezeMult = gm.ActivePowerUp == PowerUpType.Freeze ? 0.3f : 1f;
            float effDt = stepDt * gm.CurrentLevelConfig.SpeedMultiplier * freezeMult;
            float gameTime = gm.DebugGameTime;

            float gravMult = levelType switch
            {
                LevelType.Pinball => 0.18f,
                LevelType.GravityPulse => 1.45f,
                _ => 1f
            };
            bool isBouncy = levelType == LevelType.BouncyChaos;
            float minBounce = Mathf.Sqrt(2f * Gravity * (isBouncy ? 10.5f : 7.6f));

            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                if (b.TetrisRow == -99 || b.IsOrbitCore) continue;

                var xs = new float[steps + 1];
                var ys = new float[steps + 1];
                float bx = b.Pos.x;
                float by = b.Pos.y;
                float vx = b.Vel.x;
                float vy = b.Vel.y;
                float r = b.Radius;
                float limitX = Arena3DEnvironment.ArenaHalfWidth - r;

                xs[0] = bx;
                ys[0] = by;

                for (int s = 1; s <= steps; s++)
                {
                    float tFuture = s * effDt;

                    if (gm.DebugSnakeActive || b.IsOrbitSatellite)
                    {
                        xs[s] = bx;
                        ys[s] = by;
                        continue;
                    }

                    if (b.IsPendulum)
                    {
                        float px = b.PendulumCenterX + Mathf.Sin((gameTime + tFuture) * b.PendulumFreq + b.PendulumPhase) * b.PendulumAmp;
                        xs[s] = Mathf.Clamp(px, -limitX, limitX);
                        ys[s] = Mathf.Clamp(by + (vy == 0f ? -0.62f : vy) * tFuture, 2.2f, 10.6f);
                        continue;
                    }

                    vy -= Gravity * gravMult * effDt;
                    if (vy < -MaxFallSpeed) vy = -MaxFallSpeed;
                    bx += vx * effDt;
                    by += vy * effDt;

                    if (bx < -limitX) { bx = -limitX; vx = Mathf.Abs(vx); }
                    else if (bx > limitX) { bx = limitX; vx = -Mathf.Abs(vx); }

                    if (by + r > Arena3DEnvironment.TopY + 1.2f && vy > 0f)
                    {
                        vy = -Mathf.Abs(vy) * 0.9f;
                    }
                    if (by - r < Arena3DEnvironment.GroundY)
                    {
                        by = Arena3DEnvironment.GroundY + r;
                        float reflected = Mathf.Abs(vy) * 0.88f;
                        vy = levelType == LevelType.Pinball ? Mathf.Max(reflected, 7.5f) : Mathf.Max(reflected, minBounce);
                    }

                    xs[s] = bx;
                    ys[s] = by;
                }

                _predictions.Add(new BallPrediction { Radius = r, Xs = xs, Ys = ys });
            }
        }

        private float EvaluateDanger(float startX, float targetX, float maxSpeed, int steps, float stepDt)
        {
            float totalPenalty = 0f;
            float deltaX = targetX - startX;
            float travelTime = maxSpeed > 0f ? Mathf.Abs(deltaX) / maxSpeed : 0f;

            float cy1 = Arena3DEnvironment.GroundY;
            float cy2 = CannonY + CannonHeight;

            for (int s = 0; s <= steps; s++)
            {
                float t = s * stepDt;
                float simX = (travelTime <= 0.0001f || t >= travelTime)
                    ? targetX
                    : startX + deltaX * (t / travelTime);

                float cx1 = simX - CannonHalfWidth;
                float cx2 = simX + CannonHalfWidth;
                float timeWeight = 1f / (0.14f + t);

                for (int i = 0; i < _predictions.Count; i++)
                {
                    var pred = _predictions[i];
                    float bx = pred.Xs[s];
                    float by = pred.Ys[s];
                    float r = pred.Radius;

                    if (by - r > cy2 + 1.2f) continue;

                    float clX = Mathf.Clamp(bx, cx1, cx2);
                    float clY = Mathf.Clamp(by, cy1, cy2);
                    float dx = bx - clX;
                    float dy = by - clY;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float hardSafe = r + 0.24f;
                    float softSafe = r + 0.68f;

                    if (dist < hardSafe)
                    {
                        float overlap = hardSafe - dist;
                        totalPenalty += (6000f + overlap * 4000f) * timeWeight;
                    }
                    else if (dist < softSafe)
                    {
                        float prox = (softSafe - dist) / (softSafe - hardSafe);
                        totalPenalty += prox * prox * 650f * timeWeight;
                    }
                }
            }

            return totalPenalty;
        }
    }
}
#endif
