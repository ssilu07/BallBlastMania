using System;
using System.Collections.Generic;
using BallBlastMania.Data;
using BallBlastMania.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BallBlastMania.Core
{
    /// <summary>
    /// Core 3D Arcade Game Engine for BallBlastMania 3D.
    /// Implements 100% of the 20 LevelTypes, 10 Formations, 12 Cannons with perks,
    /// 5 Upgrade categories, 6 Power-Ups, 3D ball splitting & fracture shattering,
    /// coins, combo multipliers, Phoenix auto-revive, and end-of-level stats.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const float PixelToWorld = 9.0f / 1080f; // 1080px -> 9.0 world units
        private const float Gravity = 6.2f;
        private const float MaxFallSpeed = 8.4f;
        private const float StartGraceSeconds = 0.75f;
        private const float BaseBulletSpeed = 24.0f;
        private const float BulletRadius = 0.14f;
        private const float CannonY = 0.42f;
        private const float CannonHalfWidth = 0.58f;
        private const float CannonHeight = 1.25f;
        private const float CoinCollectRadius = 1.05f;
        private const float PowerUpRadius = 0.36f;
        private const float PowerUpDropChance = 0.16f;
        private const float ComboTimeout = 2.5f;

        private class BallEntity
        {
            public int Id;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Radius;
            public float BlockWidth; // >0 => Tetris or BossSpawner 3D block
            public int TetrisRow;    // -99 => BossSpawner
            public int Hp;
            public int MaxHp;
            public int ArmorHp;
            public bool IsGolden;
            public Color Color;
            public BallArchetype Archetype;
            public int SnakeSlot;
            public bool IsBombBall;
            public bool IsOrbitCore;
            public bool IsOrbitSatellite;
            public float OrbitAngle;
            public float OrbitRadius;
            public float OrbitSpeed;
            public bool IsPendulum;
            public float PendulumCenterX;
            public float PendulumAmp;
            public float PendulumFreq;
            public float PendulumPhase;
            public bool IsPinata;
            public int PinataHitCounter;
            public Ball3DView View;
        }

        private class ShieldGateEntity
        {
            public Vector2 Pos;
            public float HalfWidth;
            public float HalfHeight;
            public float CenterX;
            public float MoveAmp;
            public float MoveSpeed;
            public float Phase;
            public Transform Transform;
        }

        private class BulletEntity
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public bool HasPierced;
            public bool IsCritical;
            public Transform Transform;
        }

        private class CoinEntity
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public int Value;
            public float Life;
            public bool OnGround;
            public Transform Transform;
        }

        private class PowerUpEntity
        {
            public Vector2 Pos;
            public float SpeedY;
            public PowerUpType Type;
            public float Life;
            public Transform Transform;
        }

        // References
        private Arena3DEnvironment _arena;
        private VFX3DManager _vfx;
        private ProceduralAudioManager _audio;
        private Cannon3DController _cannon;
        private Camera _mainCamera;
        private Transform _entitiesRoot;

        // Current run config
        public LevelConfig CurrentLevelConfig { get; private set; }
        public Difficulty CurrentDifficulty { get; private set; }
        public CannonSpec ActiveCannonSpec { get; private set; }
        public CannonUpgrades ActiveUpgrades { get; private set; }

        // Public live state for HUD
        public AppScreenState ScreenState { get; private set; } = AppScreenState.MainMenu;
        public int Score { get; private set; }
        public int CoinsCollected { get; private set; }
        public int ComboCount { get; private set; }
        public float ComboTimer { get; private set; }
        public PowerUpType? ActivePowerUp { get; private set; }
        public float PowerUpTimer { get; private set; }
        public float PowerUpMaxTimer { get; private set; }
        public bool HasShield { get; private set; }
        public float LevelProgress { get; private set; }
        public float BossHpRatio { get; private set; }
        public bool HasActiveBoss { get; private set; }

        public int ComboMultiplier => ComboCount >= 20 ? 5 : (ComboCount >= 12 ? 4 : (ComboCount >= 7 ? 3 : (ComboCount >= 3 ? 2 : 1)));

        public struct RunResultData
        {
            public bool IsVictory;
            public int Level;
            public int Score;
            public int BestScore;
            public bool IsNewBest;
            public int CoinsEarned;
            public int StarsEarned;
            public GameStats Stats;
        }

        // Screen Stack (game-ui-ux skill)
        private readonly Stack<AppScreenState> _screenStack = new();

        // Discrete Events for UI (Zero polling every frame!)
        public event Action<AppScreenState> OnScreenStateChanged;
        public event Action<int, int> OnScoreChanged;              // score, comboMultiplier
        public event Action<int, int> OnCoinsChanged;              // runCoins, totalCoins
        public event Action<float, bool, float> OnProgressChanged; // progress, hasBoss, bossRatio
        public event Action<string, float, float> OnPowerUpChanged;// label, remaining, max
        public event Action<float, float, int> OnCoinCollectedViewport; // viewport nx, ny, value
        public event Action<RunResultData> OnRunEnded;
        public event Action OnMetaStateChanged;

        // Legacy events kept for compatibility
        public event Action<int, int, int, int, GameStats> OnLevelCompleted;
        public event Action<int, int, int, GameStats> OnGameOverEvent;

        private float _lastSentProgress = -1f;
        private float _lastSentBossRatio = -1f;
        private int _lastSentComboMult = 1;
        private int _hitStopId;

        // Entities
        private readonly List<BallEntity> _balls = new();
        private readonly List<BulletEntity> _bullets = new();
        private readonly List<CoinEntity> _coins = new();
        private readonly List<PowerUpEntity> _powerUps = new();

        // Run internals
        private float _gameTime;
        private float _startGraceTimer;
        private bool _initialWaveSpawned;
        private float _fireTimer;
        private float _spawnTimer;
        private int _ballsSpawned;
        private int _ballsDestroyed;
        private int _totalBulletsFired;
        private int _bulletsHit;
        private int _maxComboReached;
        private int _nextBallId;
        private bool _autoReviveAvailable;
        private float _minSplitRadius;

        private float _effectiveFireInterval;
        private int _effectiveDamage;
        private float _effectiveCritChance;
        private int _effectiveStreams;
        private float _effectiveBulletSpeed;

        // Formations & special mode states
        private List<FormationSlot> _formationSlots = new();
        private int _formationIndex;
        private float _formationTimer;

        private bool _snakeActive;
        private List<Vector2> _snakePath = new();
        private float _snakeProgress;

        private bool _tetrisActive;
        private int _tetrisRowsSpawned;
        private float _tetrisRowTimer;
        private float _tetrisDescentSpeed;

        private bool _bossSpawnerActive;
        private float _bossSpawnTimer;
        private float _titanMinionTimer;
        private float _gravityPulseTimer;
        private bool _lastGravityHeavy;
        private bool _ferrisActive;
        private Vector2 _ferrisCenter;
        private float _ferrisDirX;
        private float _pinataTimer;
        private readonly List<ShieldGateEntity> _shieldGates = new();

        // Input
        private float _cannonX;
        private bool _pointerDragging;
        private float _dragStartWorldX;
        private float _cannonStartX;

        private static readonly Color[] BallPalette =
        {
            CannonDatabase.Hex(0xFF4757), CannonDatabase.Hex(0xFF7F50), CannonDatabase.Hex(0xFFD32A),
            CannonDatabase.Hex(0x2ED573), CannonDatabase.Hex(0x1E90FF), CannonDatabase.Hex(0xA55EEA),
            CannonDatabase.Hex(0xFF6B81), CannonDatabase.Hex(0x00D2D3), CannonDatabase.Hex(0xFFA502),
            CannonDatabase.Hex(0x7BED9F), CannonDatabase.Hex(0x70A1FF), CannonDatabase.Hex(0xECCC68)
        };

        public void Initialize(Arena3DEnvironment arena, VFX3DManager vfx, ProceduralAudioManager audio, Cannon3DController cannon, Camera cam)
        {
            _arena = arena;
            _vfx = vfx;
            _audio = audio;
            _cannon = cannon;
            _mainCamera = cam;

            _entitiesRoot = new GameObject("EntitiesRoot").transform;
            _entitiesRoot.SetParent(transform, false);

            SetScreenState(AppScreenState.MainMenu);
        }

        public void SetScreenState(AppScreenState state)
        {
            _screenStack.Clear();
            _screenStack.Push(state);
            ApplyTopScreenState(state);
        }

        public void PushScreen(AppScreenState state)
        {
            if (_screenStack.Count > 0 && _screenStack.Peek() == state) return;
            _screenStack.Push(state);
            ApplyTopScreenState(state);
        }

        public void PopScreen()
        {
            if (_screenStack.Count <= 1) return;
            _screenStack.Pop();
            ApplyTopScreenState(_screenStack.Peek());
        }

        private void ApplyTopScreenState(AppScreenState state)
        {
            ScreenState = state;
            Time.timeScale = (state == AppScreenState.Paused) ? 0f : 1f;

            bool showcase = state == AppScreenState.MainMenu || state == AppScreenState.Cannons || state == AppScreenState.LevelSelect || state == AppScreenState.Settings;
            _arena?.SetShowcaseCamera(showcase);
            if (showcase)
            {
                ShowMenuShowcase();
            }
            OnScreenStateChanged?.Invoke(state);
        }

        public void NotifyMetaChanged() => OnMetaStateChanged?.Invoke();

        private void TriggerHitStop(float duration = 0.05f, float slowScale = 0.08f)
        {
            if (SaveManager.ReduceShake) return;
            StartCoroutine(HitStopRoutine(duration, slowScale));
        }

        private System.Collections.IEnumerator HitStopRoutine(float duration, float slowScale)
        {
            int myId = ++_hitStopId;
            Time.timeScale = slowScale;
            yield return new WaitForSecondsRealtime(duration);
            if (myId == _hitStopId && ScreenState == AppScreenState.Playing)
            {
                Time.timeScale = 1f;
            }
        }

        public void PreviewCannonSkin(CannonType type)
        {
            if (_cannon != null)
            {
                _cannon.ApplySkin(type);
                _cannon.SetShowcaseMode(true);
            }
        }

        private void ShowMenuShowcase()
        {
            ClearEntities();
            _vfx?.ClearAll();
            if (_cannon != null)
            {
                _cannon.transform.position = new Vector3(0f, CannonY, 0f);
                _cannon.ApplySkin(SaveManager.SelectedCannon);
                _cannon.SetShieldActive(false);
                _cannon.SetShowcaseMode(true);
            }
        }

        public bool ManualThemeLocked { get; set; }

        public void StartLevel(int levelNumber, CannonType cannonType)
        {
            ClearEntities();

            if (!ManualThemeLocked && _arena != null)
            {
                var biome = Arena3DEnvironment.GetThemeForLevel(levelNumber);
                SaveManager.SelectedTheme = biome;
                _arena.ApplyTheme(biome);
            }

            CurrentLevelConfig = LevelDatabase.GetLevel(levelNumber);
            CurrentDifficulty = LevelDatabase.GetDifficulty(levelNumber);
            ActiveCannonSpec = CannonDatabase.Get(cannonType);
            ActiveUpgrades = SaveManager.GetCannonUpgrades(cannonType);

            _effectiveFireInterval = Mathf.Max(0.055f, ActiveUpgrades.FireInterval * (1f - ActiveCannonSpec.FireRateBonus));
            _effectiveDamage = Mathf.Max(1, Mathf.RoundToInt(ActiveUpgrades.DamageMultiplier * (1f + ActiveCannonSpec.DamageBonus)));
            _effectiveCritChance = ActiveUpgrades.CritChance + ActiveCannonSpec.CritBonus;
            _effectiveStreams = ActiveUpgrades.BulletStreams;
            _effectiveBulletSpeed = BaseBulletSpeed * ActiveUpgrades.BulletSpeedMultiplier;
            _autoReviveAvailable = ActiveCannonSpec.HasAutoRevive;

            _minSplitRadius = CurrentLevelConfig.LevelType == LevelType.SplitFrenzy
                ? 35f * PixelToWorld
                : Mathf.Clamp(35f - (levelNumber - 1) * 1.2f, 28f, 35f) * PixelToWorld;

            Score = 0;
            CoinsCollected = 0;
            ComboCount = 0;
            ComboTimer = 0f;
            ActivePowerUp = null;
            PowerUpTimer = 0f;
            PowerUpMaxTimer = 0f;
            HasShield = false;
            LevelProgress = 0f;
            HasActiveBoss = CurrentLevelConfig.IsBoss;
            BossHpRatio = 1f;

            _gameTime = 0f;
            _startGraceTimer = StartGraceSeconds;
            _initialWaveSpawned = false;
            _fireTimer = 0f;
            _spawnTimer = 0f;
            _ballsSpawned = 0;
            _skillCooldowns.Clear();
            _ballsDestroyed = 0;
            _totalBulletsFired = 0;
            _bulletsHit = 0;
            _maxComboReached = 0;
            _nextBallId = 1;

            _formationSlots = LevelDatabase.GenerateSlots(CurrentLevelConfig.FormationType, CurrentLevelConfig.BallCount);
            _formationIndex = 0;
            _formationTimer = 0f;

            _snakeActive = false;
            _snakeProgress = 0f;
            _tetrisActive = false;
            _tetrisRowsSpawned = 0;
            _tetrisRowTimer = 0f;
            _bossSpawnerActive = false;
            _bossSpawnTimer = 0f;
            _titanMinionTimer = 0f;
            _gravityPulseTimer = 0f;
            _lastGravityHeavy = true;
            _ferrisActive = false;
            _ferrisCenter = new Vector2(0f, 9.6f);
            _ferrisDirX = 1f;
            _pinataTimer = 0f;

            _cannonX = 0f;
            _cannon.transform.position = new Vector3(0f, CannonY, 0f);
            _cannon.ApplySkin(cannonType);
            _cannon.SetShieldActive(false);
            _cannon.SetShowcaseMode(false);

            _lastSentProgress = 0f;
            _lastSentBossRatio = 1f;
            _lastSentComboMult = 1;
            _hitStopId++;
            Time.timeScale = 1f;

            SetScreenState(AppScreenState.Playing);
            OnScoreChanged?.Invoke(Score, ComboMultiplier);
            OnCoinsChanged?.Invoke(CoinsCollected, SaveManager.TotalCoins);
            OnProgressChanged?.Invoke(0f, HasActiveBoss, BossHpRatio);
            OnPowerUpChanged?.Invoke("", 0f, 0f);
        }

        public void TogglePause()
        {
            if (ScreenState == AppScreenState.Playing)
            {
                PushScreen(AppScreenState.Paused);
            }
            else if (ScreenState == AppScreenState.Paused)
            {
                PopScreen();
            }
        }

        // Active Power-Up Skill Cooldowns (interactive bottom HUD skill buttons!)
        private readonly Dictionary<PowerUpType, float> _skillCooldowns = new();
        private const float SkillCooldownDuration = 14f;

        public float GetSkillCooldownRemaining(PowerUpType type)
            => _skillCooldowns.TryGetValue(type, out float rem) ? Mathf.Max(0f, rem) : 0f;

        public bool TryActivateSkill(PowerUpType type)
        {
            if (ScreenState != AppScreenState.Playing) return false;
            if (GetSkillCooldownRemaining(type) > 0.01f) return false;

            var spec = CannonDatabase.GetPowerUp(type);
            if (type == PowerUpType.Shield)
            {
                HasShield = true;
                _cannon.SetShieldActive(true);
            }
            else
            {
                ActivePowerUp = type;
                PowerUpMaxTimer = spec.Duration * (1f + ActiveCannonSpec.PowerUpDurationBonus);
                PowerUpTimer = PowerUpMaxTimer;
            }
            _skillCooldowns[type] = SkillCooldownDuration;
            _audio.PlayPowerUp();
            _arena.AddTrauma(0.28f);
            _vfx.SpawnShockwave(new Vector3(_cannonX, CannonY + 0.6f, 0f), 2.8f, spec.Color);
            _vfx.SpawnFloatingText(new Vector3(_cannonX, CannonY + 1.8f, 0f), spec.Label + "!", spec.Color, 4.8f);
            if (ActivePowerUp.HasValue) OnPowerUpChanged?.Invoke(spec.Label, PowerUpTimer, PowerUpMaxTimer);
            return true;
        }

        public void RevivePlayer()
        {
            HasShield = true;
            _cannon.SetShieldActive(true);
            _arena.AddTrauma(0.45f);
            _audio.PlayPowerUp();

            foreach (var b in _balls)
            {
                b.Vel.y = Mathf.Max(Mathf.Abs(b.Vel.y), 6.0f);
                if (b.Pos.y < 4.5f) b.Pos.y = 5.5f;
            }
            _vfx.SpawnShockwave(new Vector3(_cannonX, CannonY + 0.5f, 0f), 3.6f, new Color(0.2f, 0.95f, 0.55f));
            _vfx.SpawnFloatingText(new Vector3(_cannonX, CannonY + 1.8f, 0f), "REVIVED!", new Color(0.2f, 0.95f, 0.55f), 5.0f);

            SetScreenState(AppScreenState.Playing);
        }

        private void ClearEntities()
        {
            foreach (var b in _balls) if (b.View != null) Destroy(b.View.gameObject);
            _balls.Clear();
            foreach (var bl in _bullets) if (bl.Transform != null) Destroy(bl.Transform.gameObject);
            _bullets.Clear();
            foreach (var c in _coins) if (c.Transform != null) Destroy(c.Transform.gameObject);
            _coins.Clear();
            foreach (var p in _powerUps) if (p.Transform != null) Destroy(p.Transform.gameObject);
            _powerUps.Clear();
            foreach (var g in _shieldGates) if (g.Transform != null) Destroy(g.Transform.gameObject);
            _shieldGates.Clear();
            _vfx?.ClearAll();
        }

        private void SpawnInitialWave()
        {
            var type = CurrentLevelConfig.LevelType;
            int bonus = ActiveUpgrades.FireRateLevel / 3;
            switch (type)
            {
                case LevelType.Boss:
                    SpawnSingleBall(-2.5f, 10.6f, CurrentLevelConfig.BallRadiusMax * PixelToWorld,
                        ScaledHp(1f), 1.65f, 1.4f, CannonDatabase.Hex(0xFF3838), 0, false, true);
                    break;
                case LevelType.MiniBossDuo:
                    SpawnSingleBall(-2.9f, 10.6f, CurrentLevelConfig.BallRadiusMax * PixelToWorld,
                        ScaledHp(1f), 1.35f, 1.2f, CannonDatabase.Hex(0xFF7F50), 0, false, true);
                    SpawnSingleBall(2.9f, 10.6f, CurrentLevelConfig.BallRadiusMax * PixelToWorld,
                        ScaledHp(1f), -1.35f, 1.2f, CannonDatabase.Hex(0xFF7F50), 0, false, true);
                    break;
                case LevelType.SplitFrenzy:
                    SpawnSingleBall(-2.3f, 10.6f, CurrentLevelConfig.BallRadiusMax * PixelToWorld,
                        ScaledHp(1f), 1.45f, 1.3f, CannonDatabase.Hex(0xFF1744), 0, false, true);
                    break;
                case LevelType.Titan:
                    SpawnSingleBall(-2.2f, 10.6f, CurrentLevelConfig.BallRadiusMax * PixelToWorld,
                        ScaledHp(1f), 1.25f, 1.2f, CannonDatabase.Hex(0x8E44AD), 0, false, true);
                    break;
                case LevelType.BossSpawner:
                    _bossSpawnerActive = true;
                    SpawnBossSpawnerBlock();
                    break;
                case LevelType.TetrisDrop:
                    _tetrisActive = true;
                    _tetrisDescentSpeed = Mathf.Max(0.85f, CurrentLevelConfig.BallSpeed * CurrentDifficulty.BallSpeedMultiplier() * PixelToWorld * 2.1f);
                    SpawnTetrisRow();
                    SpawnTetrisRow();
                    break;
                case LevelType.SnakeChain:
                    SpawnSnakeChain();
                    break;
                case LevelType.Rain:
                    int burst = Mathf.Min(8, CurrentLevelConfig.BallCount);
                    for (int i = 0; i < burst; i++) SpawnRainBall();
                    break;
                case LevelType.Duel:
                    SpawnDuelBall();
                    break;
                case LevelType.MeteorShower:
                    for (int i = 0; i < Mathf.Min(3, CurrentLevelConfig.BallCount); i++) SpawnMeteorBall();
                    break;
                case LevelType.FerrisWheel:
                    SpawnFerrisWheel();
                    break;
                case LevelType.BombChain:
                    int bombInit = Mathf.Min(3, CurrentLevelConfig.BallCount);
                    for (int i = 0; i < bombInit; i++) SpawnStandardForMode();
                    _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "BOMB CHAIN!", CannonDatabase.Hex(0xFF3838), 5.0f);
                    break;
                case LevelType.PendulumSwing:
                    SpawnPendulumWave();
                    break;
                case LevelType.ShieldGates:
                    SpawnShieldGates();
                    int gateInit = Mathf.Min(2 + bonus, CurrentLevelConfig.BallCount);
                    for (int i = 0; i < gateInit; i++) SpawnStandardForMode();
                    _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "SHIELD GATES!", CannonDatabase.Hex(0x00E5FF), 5.0f);
                    break;
                case LevelType.PinataBonus:
                    SpawnPinataBonus();
                    break;
                default:
                    int initCount = Mathf.Min(1 + bonus, CurrentLevelConfig.BallCount);
                    for (int i = 0; i < initCount; i++) SpawnStandardForMode();
                    break;
            }
        }

        private void SpawnFerrisWheel()
        {
            _ferrisActive = true;
            _ferrisCenter = new Vector2(0f, 9.6f);
            _ferrisDirX = 1f;

            // Central golden core
            float coreR = 0.68f;
            int coreHp = Mathf.Max(8, ScaledHp(1.5f));
            SpawnSingleBall(_ferrisCenter.x, _ferrisCenter.y, coreR, coreHp, 0f, 0f,
                CannonDatabase.Hex(0xFFD700), 0, true, false, 0f, -1, true, BallArchetype.GoldOre);
            if (_balls.Count > 0)
            {
                _balls[_balls.Count - 1].IsOrbitCore = true;
            }

            // Orbiting satellites
            int satCount = Mathf.Max(4, CurrentLevelConfig.BallCount - 1);
            float orbitR = 2.05f;
            float satR = 0.42f;
            float speed = 1.25f + Mathf.Min(0.75f, CurrentLevelConfig.LevelNumber * 0.02f);
            for (int i = 0; i < satCount; i++)
            {
                float ang = (Mathf.PI * 2f * i) / satCount;
                float sx = _ferrisCenter.x + Mathf.Cos(ang) * orbitR;
                float sy = _ferrisCenter.y + Mathf.Sin(ang) * orbitR;
                Color col = BallPalette[i % BallPalette.Length];
                BallArchetype arch = (i % 3 == 0) ? BallArchetype.GemCrystal : (i % 3 == 1 ? BallArchetype.NeonGyro : BallArchetype.FrostIce);
                SpawnSingleBall(sx, sy, satR, Mathf.Max(4, ScaledHp(0.8f)), 0f, 0f, col, 0, false, false, 0f, -1, true, arch);
                var sat = _balls[_balls.Count - 1];
                sat.IsOrbitSatellite = true;
                sat.OrbitAngle = ang;
                sat.OrbitRadius = orbitR;
                sat.OrbitSpeed = speed;
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 9.0f, 0f), "FERRIS WHEEL!", CannonDatabase.Hex(0xFFD700), 5.0f);
        }

        private void SpawnPendulumWave()
        {
            int count = Mathf.Max(3, CurrentLevelConfig.BallCount);
            float baseR = 0.56f;
            for (int i = 0; i < count; i++)
            {
                float y = 9.4f + i * 1.15f;
                float amp = Mathf.Lerp(2.1f, 3.2f, (i % 3) * 0.5f);
                float freq = 1.35f + (i % 2) * 0.35f;
                float phase = i * 1.45f;
                float startX = Mathf.Sin(phase) * amp;
                Color col = BallPalette[(i * 2) % BallPalette.Length];
                BallArchetype arch = (i % 2 == 0) ? BallArchetype.NeonGyro : BallArchetype.GemCrystal;
                SpawnSingleBall(startX, y, baseR, Mathf.Max(5, ScaledHp(0.95f)), 0f, 0f, col, 0, false, false, 0f, -1, true, arch);
                var b = _balls[_balls.Count - 1];
                b.IsPendulum = true;
                b.PendulumCenterX = 0f;
                b.PendulumAmp = amp;
                b.PendulumFreq = freq;
                b.PendulumPhase = phase;
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "PENDULUM SWING!", CannonDatabase.Hex(0xA55EEA), 5.0f);
        }

        private void SpawnShieldGates()
        {
            // 2 sleek moving 3D bumper bars at mid-height sliding out of phase so a wide firing gap always exists
            Material gateMat = MaterialLibrary.GetCachedLit("ShieldGateBar", CannonDatabase.Hex(0x0EA5E9), 0.35f, 0.85f, CannonDatabase.Hex(0x38BDF8), 1.4f);
            float[] heights = { 4.5f, 6.3f };
            for (int i = 0; i < heights.Length; i++)
            {
                float hw = 1.15f;
                float hh = 0.22f;
                float phase = i * Mathf.PI;
                float startX = Mathf.Sin(phase) * 2.4f;
                var go = ProceduralMeshFactory.CreateMeshObject(
                    $"ShieldGate_{i}",
                    ProceduralMeshFactory.GetPrimitiveMesh(PrimitiveType.Cube),
                    _entitiesRoot,
                    gateMat,
                    new Vector3(startX, heights[i], 0f),
                    Vector3.zero,
                    new Vector3(hw * 2f, hh * 2f, 0.55f));
                _shieldGates.Add(new ShieldGateEntity
                {
                    Pos = new Vector2(startX, heights[i]),
                    HalfWidth = hw,
                    HalfHeight = hh,
                    CenterX = 0f,
                    MoveAmp = 2.45f,
                    MoveSpeed = 1.55f + i * 0.25f,
                    Phase = phase,
                    Transform = go.transform
                });
            }
        }

        private void SpawnPinataBonus()
        {
            _pinataTimer = 15f;
            float r = CurrentLevelConfig.BallRadiusMax * PixelToWorld;
            int hp = Mathf.Max(20, ScaledHp(1f));
            SpawnSingleBall(0f, 7.8f, r, hp, 0f, 0f, CannonDatabase.Hex(0xFFD700), 0, true, false, 0f, -1, true, BallArchetype.GoldOre);
            if (_balls.Count > 0)
            {
                _balls[_balls.Count - 1].IsPinata = true;
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 9.6f, 0f), "PIÑATA COIN BONUS!", CannonDatabase.Hex(0xFFD700), 5.2f);
        }

        private int ScaledHp(float mult) => Mathf.Max(1, Mathf.RoundToInt(CurrentLevelConfig.BaseHp * CurrentDifficulty.HpMultiplier() * mult));
        private float ScaledSpeed() => Mathf.Max(1.2f, CurrentLevelConfig.BallSpeed * CurrentDifficulty.BallSpeedMultiplier() * PixelToWorld * 3.2f);

        private void SpawnStandardForMode(FormationSlot? slot = null)
        {
            if (_ballsSpawned >= CurrentLevelConfig.BallCount) return;
            if (_balls.Count >= CurrentDifficulty.MaxBallsOnScreen()) return;

            var t = CurrentLevelConfig.LevelType;
            float r = UnityEngine.Random.Range(CurrentLevelConfig.BallRadiusMin, CurrentLevelConfig.BallRadiusMax) * PixelToWorld;
            int hp = ScaledHp(UnityEngine.Random.Range(0.8f, 1.2f));
            float spd = ScaledSpeed();

            bool isGolden = t == LevelType.GoldenWave;
            bool isBombBall = t == LevelType.BombChain && (_ballsSpawned % 2 == 1);
            int armorHp = t == LevelType.Armored ? Mathf.Max(2, Mathf.RoundToInt(hp * UnityEngine.Random.Range(0.3f, 0.5f))) : 0;
            Color col = BallPalette[UnityEngine.Random.Range(0, BallPalette.Length)];

            if (t == LevelType.MixedWave)
            {
                float roll = UnityEngine.Random.value;
                if (roll > 0.7f) isGolden = true;
                else if (roll > 0.4f) armorHp = Mathf.Max(2, Mathf.RoundToInt(hp * 0.4f));
            }
            if (isBombBall) col = CannonDatabase.Hex(0xFF2E4D);
            else if (isGolden) col = CannonDatabase.Hex(0xFFD700);
            else if (armorHp > 0) col = CannonDatabase.Hex(0x7F8C8D);
            else if (t == LevelType.Growing) col = CannonDatabase.Hex(0x2ECC71);
            else if (t == LevelType.Zigzag) col = CannonDatabase.Hex(0x536DFE);
            else if (t == LevelType.Pinball) col = CannonDatabase.Hex(0x00E5FF);

            float x, y, vx, vy;
            if (t == LevelType.Pinball)
            {
                bool left = (_nextBallId % 2 == 0);
                x = left ? -Arena3DEnvironment.ArenaHalfWidth + r : Arena3DEnvironment.ArenaHalfWidth - r;
                y = UnityEngine.Random.Range(9.4f, 11.4f);
                vx = left ? Mathf.Clamp(spd * 0.95f, 2.2f, 4.4f) : -Mathf.Clamp(spd * 0.95f, 2.2f, 4.4f);
                vy = UnityEngine.Random.Range(-0.8f, 0.8f);
            }
            else
            {
                // Side-entry arc spawning (Ball Blast style): smoothly arcs inward from left/right upper edges
                bool fromLeft = slot.HasValue && slot.Value.XFraction > 0.01f
                    ? slot.Value.XFraction < 0.5f
                    : (_nextBallId % 2 == 0);
                x = fromLeft
                    ? -Arena3DEnvironment.ArenaHalfWidth + r + 0.12f
                    : Arena3DEnvironment.ArenaHalfWidth - r - 0.12f;
                y = UnityEngine.Random.Range(9.4f, 11.2f);
                float baseInward = Mathf.Clamp(spd * 0.65f, 1.45f, 3.1f);
                vx = (fromLeft ? baseInward : -baseInward) + (slot.HasValue ? slot.Value.VelocityXBias * PixelToWorld * 0.35f : 0f);
                vy = UnityEngine.Random.Range(0.45f, 1.65f);
            }

            SpawnSingleBall(x, y, r, hp, vx, vy, col, armorHp, isGolden, false, 0f, -1, true,
                isBombBall ? BallArchetype.SpikedBomb : (BallArchetype?)null);
            if (isBombBall && _balls.Count > 0)
            {
                _balls[_balls.Count - 1].IsBombBall = true;
            }
        }

        private void SpawnRainBall()
        {
            if (_ballsSpawned >= CurrentLevelConfig.BallCount || _balls.Count >= 10) return;
            float r = UnityEngine.Random.Range(CurrentLevelConfig.BallRadiusMin, CurrentLevelConfig.BallRadiusMax) * PixelToWorld;
            int hp = ScaledHp(UnityEngine.Random.Range(0.7f, 1.0f));
            float x = UnityEngine.Random.Range(-Arena3DEnvironment.ArenaHalfWidth + r, Arena3DEnvironment.ArenaHalfWidth - r);
            SpawnSingleBall(x, Arena3DEnvironment.TopY + UnityEngine.Random.Range(0.2f, 1.6f), r, hp,
                UnityEngine.Random.Range(-1.4f, 1.4f), -UnityEngine.Random.Range(2.5f, 4.5f),
                BallPalette[UnityEngine.Random.Range(0, BallPalette.Length)], 0, false, false);
        }

        private void SpawnMeteorBall()
        {
            if (_ballsSpawned >= CurrentLevelConfig.BallCount) return;
            float r = UnityEngine.Random.Range(CurrentLevelConfig.BallRadiusMin, CurrentLevelConfig.BallRadiusMax) * PixelToWorld;
            int hp = ScaledHp(UnityEngine.Random.Range(0.8f, 1.2f));
            float x = UnityEngine.Random.Range(-Arena3DEnvironment.ArenaHalfWidth + r + 0.3f, Arena3DEnvironment.ArenaHalfWidth - r - 0.3f);
            SpawnSingleBall(x, Arena3DEnvironment.TopY + 1.5f, r, hp,
                UnityEngine.Random.Range(-1.0f, 1.0f), -UnityEngine.Random.Range(5.5f, 8.0f),
                CannonDatabase.Hex(0xFF5722), 0, false, false);
        }

        private void SpawnDuelBall()
        {
            if (_ballsSpawned >= CurrentLevelConfig.BallCount) return;
            int wave = _ballsSpawned + 1;
            float prog = (float)wave / Mathf.Max(1, CurrentLevelConfig.BallCount);
            float r = Mathf.Lerp(CurrentLevelConfig.BallRadiusMin, CurrentLevelConfig.BallRadiusMax, prog) * PixelToWorld;
            int hp = ScaledHp(0.6f + prog * 0.8f);
            Color col = Color.Lerp(CannonDatabase.Hex(0x2ECC71), CannonDatabase.Hex(0xFF1744), prog);
            bool duelLeft = (wave % 2 == 1);
            SpawnSingleBall(duelLeft ? -2.6f : 2.6f, 10.4f, r, hp, duelLeft ? 1.55f : -1.55f, 1.1f, col, 0, false, false);
            _vfx.SpawnFloatingText(new Vector3(0f, 10.5f, 0f), $"DUEL {wave}/{CurrentLevelConfig.BallCount}", col, 5.2f);
        }

        private void SpawnBossSpawnerBlock()
        {
            float w = 3.2f;
            float halfH = 1.15f;
            int hp = Mathf.Max(15, ScaledHp(1f));
            SpawnSingleBall(0f, 11.2f, halfH, hp, 0f, 0f, CannonDatabase.Hex(0xC0392B), 0, false, true, w, -99);
        }

        private const float SnakeSegmentStepGap = 7f;

        private void SpawnSnakeChain()
        {
            int count = CurrentLevelConfig.BallCount;
            float r = CurrentLevelConfig.BallRadiusMin * 1.12f * PixelToWorld;
            _snakePath = LevelDatabase.GenerateSnakePath(Arena3DEnvironment.ArenaHalfWidth * 2f, count, r);
            _snakeProgress = 0f;
            _snakeActive = true;

            for (int i = 0; i < count; i++)
            {
                bool isHead = (i == 0);
                float pathIdx = (count - 1 - i) * SnakeSegmentStepGap;
                Vector2 p = SampleSnakePath(pathIdx);
                float segR = isHead ? r * 1.24f : r;
                int segHp = ScaledHp(isHead ? 1.55f : UnityEngine.Random.Range(0.85f, 1.15f));
                Color col = isHead
                    ? CannonDatabase.Hex(0xFFD32A)
                    : Color.Lerp(CannonDatabase.Hex(0x00E5FF), CannonDatabase.Hex(0xA855F7), (float)i / Mathf.Max(1, count));
                BallArchetype segArch = isHead
                    ? BallArchetype.NeonGyro
                    : (i % 2 == 1 ? BallArchetype.GemCrystal : BallArchetype.FrostIce);

                SpawnSingleBall(p.x, p.y, segR, segHp, 0f, 0f, col, 0, false, false, 0f, -1, true, segArch, i);
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 8.8f, 0f), "SNAKE FORMATION!", CannonDatabase.Hex(0x00E5FF), 5.0f);
        }

        private Vector2 SampleSnakePath(float idxFloat)
        {
            if (_snakePath.Count == 0) return new Vector2(0f, 10f);
            float clamped = Mathf.Clamp(idxFloat, 0f, _snakePath.Count - 1.001f);
            int i0 = Mathf.FloorToInt(clamped);
            int i1 = Mathf.Min(i0 + 1, _snakePath.Count - 1);
            return Vector2.Lerp(_snakePath[i0], _snakePath[i1], clamped - i0);
        }

        private void SpawnTetrisRow()
        {
            if (_tetrisRowsSpawned >= CurrentLevelConfig.BallCount) return;
            int rowIdx = _tetrisRowsSpawned;
            int blockCount = UnityEngine.Random.Range(4, 6);
            int guaranteedGap = UnityEngine.Random.Range(0, blockCount);
            float usableW = Arena3DEnvironment.ArenaHalfWidth * 2f - 0.5f;
            float blockW = (usableW - (blockCount - 1) * 0.14f) / blockCount;
            float startX = -usableW * 0.5f + blockW * 0.5f;

            for (int i = 0; i < blockCount; i++)
            {
                if (i == guaranteedGap || (UnityEngine.Random.value < 0.12f && blockCount > 4)) continue;
                float bx = startX + i * (blockW + 0.14f);
                float bh = UnityEngine.Random.Range(0.65f, 0.95f);
                Color col = BallPalette[(rowIdx + i) % BallPalette.Length];
                SpawnSingleBall(bx, Arena3DEnvironment.TopY + 1.0f + rowIdx * 0.1f, bh * 0.5f,
                    ScaledHp(UnityEngine.Random.Range(0.75f, 1.25f)), 0f, 0f, col, 0, false, false, blockW, rowIdx);
            }
            _tetrisRowsSpawned++;
        }

        private void SpawnSingleBall(float x, float y, float radius, int hp, float vx, float vy, Color color,
            int armorHp, bool isGolden, bool isBoss, float blockWidth = 0f, int tetrisRow = -1, bool countTowardSpawned = true,
            BallArchetype? overrideArchetype = null, int snakeSlot = -1)
        {
            var archetype = overrideArchetype ?? ResolveBallArchetype(isGolden, isBoss, armorHp, _nextBallId);
            var go = new GameObject($"Ball3D_{_nextBallId}");
            go.transform.SetParent(_entitiesRoot, false);
            go.transform.position = new Vector3(x, y, 0f);
            var view = go.AddComponent<Ball3DView>();
            view.Initialize(radius, blockWidth, color, hp, armorHp, isGolden, isBoss, archetype);

            _balls.Add(new BallEntity
            {
                Id = _nextBallId++,
                Pos = new Vector2(x, y),
                Vel = new Vector2(vx, vy),
                Radius = radius,
                BlockWidth = blockWidth,
                TetrisRow = tetrisRow,
                Hp = hp,
                MaxHp = hp,
                ArmorHp = armorHp,
                IsGolden = isGolden,
                Color = color,
                Archetype = view.Archetype,
                SnakeSlot = snakeSlot,
                View = view
            });

            if (countTowardSpawned) _ballsSpawned++;
        }

        private BallArchetype ResolveBallArchetype(bool isGolden, bool isBoss, int armorHp, int seedIndex)
        {
            if (isBoss) return BallArchetype.BossTitanV2;
            if (isGolden) return BallArchetype.GoldOre;
            if (armorHp > 0) return BallArchetype.ArmoredGranite;

            return CurrentLevelConfig.LevelType switch
            {
                LevelType.Armored => BallArchetype.ArmoredGranite,
                LevelType.GoldenWave => (seedIndex % 2 == 0) ? BallArchetype.GoldOre : BallArchetype.GemCrystal,
                LevelType.MeteorShower or LevelType.SpeedRush or LevelType.BouncyChaos =>
                    (seedIndex % 3 == 0) ? BallArchetype.GemCrystal : BallArchetype.SpikedBomb,
                LevelType.Rain or LevelType.SplitFrenzy =>
                    (seedIndex % 2 == 0) ? BallArchetype.FrostIce : BallArchetype.GemCrystal,
                LevelType.GravityPulse or LevelType.Pinball or LevelType.Duel =>
                    (seedIndex % 2 == 0) ? BallArchetype.NeonGyro : BallArchetype.GemCrystal,
                LevelType.MixedWave => (seedIndex % 5) switch
                {
                    0 => BallArchetype.GemCrystal,
                    1 => BallArchetype.SpikedBomb,
                    2 => BallArchetype.FrostIce,
                    3 => BallArchetype.NeonGyro,
                    _ => BallArchetype.PaintedStone
                },
                _ => (seedIndex % 4) switch
                {
                    0 => BallArchetype.GemCrystal,
                    1 => BallArchetype.PaintedStone,
                    2 => BallArchetype.FrostIce,
                    _ => BallArchetype.NeonGyro
                }
            };
        }

        private void Update()
        {
            if (ScreenState != AppScreenState.Playing) return;

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            _gameTime += dt;

            HandleInput(dt);
            UpdateComboAndPowerUp(dt);
            UpdateFiring(dt);
            UpdateSpawning(dt);
            UpdateShieldGates(dt);
            UpdateBullets(dt);
            UpdateBalls(dt);
            CheckBulletBallCollisions();
            UpdatePowerUpItems(dt);
            UpdateCoins(dt);
            CheckBallCannonCollision();
            UpdateProgressAndBossHud();
            CheckLevelComplete();
        }

        private void HandleInput(float dt)
        {
            float clampX = Arena3DEnvironment.ArenaHalfWidth - CannonHalfWidth - 0.15f;

            // Keyboard movement (A/D or Left/Right)
            var kb = Keyboard.current;
            if (kb != null)
            {
                float dir = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f;
                if (Mathf.Abs(dir) > 0.01f)
                    _cannonX = Mathf.Clamp(_cannonX + dir * 10.5f * dt, -clampX, clampX);

                if (kb.escapeKey.wasPressedThisFrame)
                {
                    TogglePause();
                    return;
                }
            }

            // Mouse / Touch drag projected onto Z=0 arena plane
            var pointer = Pointer.current;
            if (pointer != null && _mainCamera != null)
            {
                bool pressed = pointer.press.isPressed;
                if (pressed)
                {
                    Vector2 screenPos = pointer.position.ReadValue();
                    Ray ray = _mainCamera.ScreenPointToRay(screenPos);
                    if (Mathf.Abs(ray.direction.z) > 0.001f)
                    {
                        float t = -ray.origin.z / ray.direction.z;
                        float worldX = ray.origin.x + ray.direction.x * t;
                        if (!_pointerDragging)
                        {
                            _pointerDragging = true;
                            _dragStartWorldX = worldX;
                            _cannonStartX = _cannonX;
                        }
                        else
                        {
                            float delta = (worldX - _dragStartWorldX) * 1.15f;
                            _cannonX = Mathf.Clamp(_cannonStartX + delta, -clampX, clampX);
                        }
                    }
                }
                else
                {
                    _pointerDragging = false;
                }
            }

            _cannon.transform.position = new Vector3(_cannonX, CannonY, 0f);
        }

        private void UpdateComboAndPowerUp(float dt)
        {
            if (ComboCount > 0)
            {
                ComboTimer -= dt;
                if (ComboTimer <= 0f)
                {
                    ComboCount = 0;
                    ComboTimer = 0f;
                    if (_lastSentComboMult != 1)
                    {
                        _lastSentComboMult = 1;
                        OnScoreChanged?.Invoke(Score, 1);
                    }
                }
            }

            if (ActivePowerUp.HasValue)
            {
                PowerUpTimer -= dt;
                if (PowerUpTimer <= 0f)
                {
                    ActivePowerUp = null;
                    PowerUpTimer = 0f;
                    OnPowerUpChanged?.Invoke("", 0f, 0f);
                }
                else
                {
                    var spec = CannonDatabase.GetPowerUp(ActivePowerUp.Value);
                    OnPowerUpChanged?.Invoke(spec.Label, PowerUpTimer, PowerUpMaxTimer);
                }
            }

            if (_skillCooldowns.Count > 0)
            {
                var keys = new List<PowerUpType>(_skillCooldowns.Keys);
                foreach (var k in keys)
                {
                    _skillCooldowns[k] = Mathf.Max(0f, _skillCooldowns[k] - dt);
                }
            }
        }

        private void UpdateFiring(float dt)
        {
            float interval = ActivePowerUp == PowerUpType.RapidFire ? _effectiveFireInterval * 0.38f : _effectiveFireInterval;
            _fireTimer += dt;
            while (_fireTimer >= interval)
            {
                _fireTimer -= interval;
                Vector3 muzzle = _cannon.MuzzleWorldPosition;
                int streams = ActivePowerUp == PowerUpType.TripleShot ? Mathf.Max(_effectiveStreams, 3) : _effectiveStreams;

                if (streams == 1)
                {
                    SpawnBullet(new Vector2(muzzle.x, muzzle.y), new Vector2(0f, _effectiveBulletSpeed));
                }
                else
                {
                    float spreadW = (streams - 1) * 0.24f;
                    float startX = muzzle.x - spreadW * 0.5f;
                    for (int i = 0; i < streams; i++)
                    {
                        float bx = startX + i * (spreadW / Mathf.Max(1, streams - 1));
                        float vx = (bx - muzzle.x) * 3.8f;
                        SpawnBullet(new Vector2(bx, muzzle.y), new Vector2(vx, _effectiveBulletSpeed));
                    }
                }

                _cannon.TriggerRecoil();
                _audio.PlayFire();
            }
        }

        private void SpawnBullet(Vector2 pos, Vector2 vel)
        {
            bool isCrit = UnityEngine.Random.value < _effectiveCritChance;
            bool isMega = ActivePowerUp == PowerUpType.MegaBlast;

            float s = isMega ? 0.24f : (isCrit ? 0.16f : 0.13f);
            Color col = isMega ? CannonDatabase.Hex(0xFF6F00) : (isCrit ? CannonDatabase.Hex(0xFF3838) : ActiveCannonSpec.Glow);
            string key = $"Bullet_{ColorUtility.ToHtmlStringRGB(col)}";
            Material mat = MaterialLibrary.GetCachedLit(key, col, 0.1f, 0.95f, col, 3.4f);

            var go = ProceduralMeshFactory.CreateMeshObject(
                "Bullet3D",
                ProceduralMeshFactory.CapsuleMesh,
                _entitiesRoot,
                mat,
                new Vector3(pos.x, pos.y, 0f),
                Vector3.zero,
                new Vector3(s, s * 1.9f, s));

            _bullets.Add(new BulletEntity { Pos = pos, Vel = vel, IsCritical = isCrit, Transform = go.transform });
            _totalBulletsFired++;

            if (_bullets.Count > 90)
            {
                Destroy(_bullets[0].Transform.gameObject);
                _bullets.RemoveAt(0);
            }
        }

        private void UpdateSpawning(float dt)
        {
            if (!_initialWaveSpawned)
            {
                _startGraceTimer -= dt;
                if (_startGraceTimer <= 0f)
                {
                    _initialWaveSpawned = true;
                    SpawnInitialWave();
                }
                return;
            }

            var type = CurrentLevelConfig.LevelType;
            if (type == LevelType.TetrisDrop)
            {
                if (_tetrisRowsSpawned >= CurrentLevelConfig.BallCount) return;
                _tetrisRowTimer += dt;
                float interval = 1.65f / Mathf.Max(0.4f, _tetrisDescentSpeed);
                if (_tetrisRowTimer >= interval) { _tetrisRowTimer -= interval; SpawnTetrisRow(); }
                return;
            }

            if (type == LevelType.BossSpawner)
            {
                var boss = _balls.Find(b => b.TetrisRow == -99);
                if (boss != null)
                {
                    _bossSpawnTimer += dt;
                    if (_bossSpawnTimer >= 1.1f && _balls.Count < 10)
                    {
                        _bossSpawnTimer -= 1.1f;
                        int cnt = UnityEngine.Random.Range(2, 4);
                        for (int i = 0; i < cnt; i++)
                        {
                            float r = UnityEngine.Random.Range(0.26f, 0.42f);
                            SpawnSingleBall(boss.Pos.x + UnityEngine.Random.Range(-1.1f, 1.1f), boss.Pos.y - boss.Radius - r,
                                r, Mathf.Max(1, ScaledHp(0.22f)), UnityEngine.Random.Range(-2.5f, 2.5f), -1.8f,
                                BallPalette[UnityEngine.Random.Range(0, BallPalette.Length)], 0, false, false, 0f, -1, false);
                        }
                    }
                }
                return;
            }

            if (type == LevelType.Titan)
            {
                _titanMinionTimer += dt;
                if (_titanMinionTimer >= 3.5f && _balls.Count < 12)
                {
                    _titanMinionTimer -= 3.5f;
                    var titan = _balls.Find(b => b.Radius >= 0.9f);
                    if (titan != null)
                    {
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        SpawnSingleBall(titan.Pos.x + Mathf.Cos(ang) * 1.1f, titan.Pos.y + Mathf.Sin(ang) * 1.1f,
                            0.28f, Mathf.Max(1, ScaledHp(0.15f)), Mathf.Cos(ang) * 3.5f, Mathf.Sin(ang) * 3.5f,
                            CannonDatabase.Hex(0xCE93D8), 0, false, false, 0f, -1, false);
                    }
                }
                return;
            }

            if (_ballsSpawned >= CurrentLevelConfig.BallCount) return;

            if (type == LevelType.Duel)
            {
                if (_balls.Count == 0) SpawnDuelBall();
                return;
            }
            if (type == LevelType.Rain)
            {
                _spawnTimer += dt;
                float rainInt = Mathf.Max(0.18f, CurrentDifficulty.SpawnIntervalSeconds() * 0.3f);
                while (_spawnTimer >= rainInt && _ballsSpawned < CurrentLevelConfig.BallCount) { _spawnTimer -= rainInt; SpawnRainBall(); }
                return;
            }
            if (type == LevelType.MeteorShower)
            {
                _spawnTimer += dt;
                float mInt = Mathf.Max(0.35f, CurrentDifficulty.SpawnIntervalSeconds() * 0.5f);
                while (_spawnTimer >= mInt && _ballsSpawned < CurrentLevelConfig.BallCount) { _spawnTimer -= mInt; SpawnMeteorBall(); }
                return;
            }
            if (type == LevelType.Boss || type == LevelType.MiniBossDuo || type == LevelType.SnakeChain || type == LevelType.SplitFrenzy
                || type == LevelType.FerrisWheel || type == LevelType.PendulumSwing || type == LevelType.PinataBonus)
                return;

            if (_balls.Count >= CurrentDifficulty.MaxBallsOnScreen()) return;
            float speedMult = CurrentLevelConfig.SpeedMultiplier;
            _formationTimer += dt * speedMult;
            while (_formationIndex < _formationSlots.Count && _formationTimer >= _formationSlots[_formationIndex].DelaySeconds)
            {
                if (_balls.Count >= CurrentDifficulty.MaxBallsOnScreen()) break;
                SpawnStandardForMode(_formationSlots[_formationIndex]);
                _formationIndex++;
            }
            if (_formationIndex >= _formationSlots.Count && _ballsSpawned < CurrentLevelConfig.BallCount)
            {
                _spawnTimer += dt * speedMult;
                if (_spawnTimer >= CurrentDifficulty.SpawnIntervalSeconds())
                {
                    _spawnTimer -= CurrentDifficulty.SpawnIntervalSeconds();
                    SpawnStandardForMode();
                }
            }
        }

        private void UpdateShieldGates(float dt)
        {
            if (_shieldGates.Count == 0) return;
            for (int i = 0; i < _shieldGates.Count; i++)
            {
                var g = _shieldGates[i];
                g.Pos.x = g.CenterX + Mathf.Sin(_gameTime * g.MoveSpeed + g.Phase) * g.MoveAmp;
                if (g.Transform != null)
                {
                    g.Transform.position = new Vector3(g.Pos.x, g.Pos.y, 0f);
                }
            }
        }

        private void UpdateBullets(float dt)
        {
            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var b = _bullets[i];
                b.Pos += b.Vel * dt;
                b.Transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);

                bool blockedByGate = false;
                for (int gi = 0; gi < _shieldGates.Count; gi++)
                {
                    var g = _shieldGates[gi];
                    if (Mathf.Abs(b.Pos.x - g.Pos.x) <= g.HalfWidth + BulletRadius &&
                        Mathf.Abs(b.Pos.y - g.Pos.y) <= g.HalfHeight + BulletRadius)
                    {
                        blockedByGate = true;
                        _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), CannonDatabase.Hex(0x38BDF8), false);
                        break;
                    }
                }

                if (blockedByGate || b.Pos.y > Arena3DEnvironment.TopY + 1.5f || Mathf.Abs(b.Pos.x) > Arena3DEnvironment.ArenaHalfWidth + 1.5f)
                {
                    Destroy(b.Transform.gameObject);
                    _bullets.RemoveAt(i);
                }
            }
        }

        private void UpdateBalls(float dt)
        {
            if (_snakeActive)
            {
                if (_balls.Count == 0 || _snakePath.Count == 0) { _snakeActive = false; return; }
                float freezeScale = ActivePowerUp == PowerUpType.Freeze ? 0.35f : 1f;
                float slitherSpeed = (9.5f + CurrentLevelConfig.LevelNumber * 0.45f) * freezeScale;
                _snakeProgress += slitherSpeed * dt;

                int totalSlots = Mathf.Max(1, CurrentLevelConfig.BallCount);
                for (int i = 0; i < _balls.Count; i++)
                {
                    var seg = _balls[i];
                    if (seg.SnakeSlot < 0) continue;
                    float pathIdx = (totalSlots - 1 - seg.SnakeSlot) * SnakeSegmentStepGap + _snakeProgress;
                    seg.Pos = SampleSnakePath(pathIdx);
                    seg.View.transform.position = new Vector3(seg.Pos.x, seg.Pos.y, 0f);
                }
                return;
            }

            if (_tetrisActive)
            {
                foreach (var b in _balls)
                {
                    b.Pos.y -= _tetrisDescentSpeed * dt;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    if (b.Pos.y - b.Radius <= CannonY + CannonHeight * 0.7f)
                    {
                        TriggerCannonHit(b);
                        return;
                    }
                }
                return;
            }

            float freezeMult = ActivePowerUp == PowerUpType.Freeze ? 0.3f : 1f;
            float effDt = dt * CurrentLevelConfig.SpeedMultiplier * freezeMult;
            var type = CurrentLevelConfig.LevelType;

            float gravMult = 1f;
            if (type == LevelType.GravityPulse)
            {
                _gravityPulseTimer += dt;
                bool heavy = ((_gravityPulseTimer % 4f) / 4f) < 0.5f;
                if (heavy != _lastGravityHeavy)
                {
                    _lastGravityHeavy = heavy;
                    _vfx.SpawnFloatingText(new Vector3(0f, 10.4f, 0f), heavy ? "HEAVY GRAVITY!" : "LOW GRAVITY!",
                        heavy ? CannonDatabase.Hex(0xFF5722) : CannonDatabase.Hex(0x00E5FF), 4.6f);
                }
                gravMult = heavy ? 1.85f : 0.3f;
            }
            else if (type == LevelType.Pinball) gravMult = 0.18f;

            if (_ferrisActive)
            {
                _ferrisCenter.x += _ferrisDirX * 1.15f * effDt;
                if (_ferrisCenter.x > 1.65f) { _ferrisCenter.x = 1.65f; _ferrisDirX = -1f; }
                else if (_ferrisCenter.x < -1.65f) { _ferrisCenter.x = -1.65f; _ferrisDirX = 1f; }
                _ferrisCenter.y = Mathf.Max(4.8f, _ferrisCenter.y - 0.34f * effDt);
            }

            if (type == LevelType.PinataBonus && _balls.Count > 0)
            {
                _pinataTimer -= dt;
                if (_pinataTimer <= 0f)
                {
                    // Bonus time ended cleanly -> burst remaining Pinata into Victory coins!
                    for (int i = _balls.Count - 1; i >= 0; i--)
                    {
                        var pb = _balls[i];
                        _vfx.SpawnBallShatter(new Vector3(pb.Pos.x, pb.Pos.y, 0f), pb.Radius, pb.Color, true);
                        for (int c = 0; c < 6; c++) SpawnCoin(pb.Pos);
                        if (pb.View != null) Destroy(pb.View.gameObject);
                        _balls.RemoveAt(i);
                    }
                    return;
                }
            }

            var meteorsToExplode = new List<BallEntity>();

            foreach (var b in _balls)
            {
                if (b.TetrisRow == -99) continue; // Boss Spawner stays anchored at top

                if (b.IsPinata)
                {
                    b.Pos.x = Mathf.Sin(_gameTime * 1.35f) * 2.65f;
                    b.Pos.y = 7.7f + Mathf.Sin(_gameTime * 2.7f) * 0.55f;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    continue;
                }

                if (_ferrisActive && b.IsOrbitCore)
                {
                    b.Pos = _ferrisCenter;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    continue;
                }

                if (_ferrisActive && b.IsOrbitSatellite)
                {
                    b.OrbitAngle += b.OrbitSpeed * effDt;
                    b.Pos = new Vector2(
                        _ferrisCenter.x + Mathf.Cos(b.OrbitAngle) * b.OrbitRadius,
                        _ferrisCenter.y + Mathf.Sin(b.OrbitAngle) * b.OrbitRadius);
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    continue;
                }

                if (b.IsPendulum)
                {
                    float px = b.PendulumCenterX + Mathf.Sin(_gameTime * b.PendulumFreq + b.PendulumPhase) * b.PendulumAmp;
                    float limX = Arena3DEnvironment.ArenaHalfWidth - b.Radius;
                    b.Pos.x = Mathf.Clamp(px, -limX, limX);
                    if (b.Vel.y == 0f) b.Vel.y = -0.62f;
                    b.Pos.y += b.Vel.y * effDt;
                    if (b.Pos.y < 2.2f) b.Vel.y = 1.65f;
                    else if (b.Pos.y > 10.6f) b.Vel.y = -0.72f;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    continue;
                }

                b.Vel.y -= Gravity * gravMult * effDt;
                if (b.Vel.y < -MaxFallSpeed) b.Vel.y = -MaxFallSpeed;
                b.Pos += b.Vel * effDt;

                if (type == LevelType.Zigzag)
                {
                    b.Pos.x += Mathf.Sin(_gameTime * 3.5f + b.Id * 1.5f) * 2.6f * effDt;
                }
                if (type == LevelType.Growing && b.Radius < 0.92f)
                {
                    b.Radius = Mathf.Min(0.92f, b.Radius + 0.035f * effDt);
                    b.View.UpdateDimensions(b.Radius, 0f);
                }

                // Walls
                float limitX = Arena3DEnvironment.ArenaHalfWidth - b.Radius;
                if (b.Pos.x < -limitX)
                {
                    b.Pos.x = -limitX;
                    b.Vel.x = Mathf.Abs(b.Vel.x) * (type == LevelType.Pinball ? 1.04f : 1f);
                }
                else if (b.Pos.x > limitX)
                {
                    b.Pos.x = limitX;
                    b.Vel.x = -Mathf.Abs(b.Vel.x) * (type == LevelType.Pinball ? 1.04f : 1f);
                }

                // Ceiling
                if (b.Pos.y + b.Radius > Arena3DEnvironment.TopY + 1.2f && b.Vel.y > 0f)
                {
                    b.Vel.y = -Mathf.Abs(b.Vel.y) * 0.9f;
                }

                // Floor bounce
                if (b.Pos.y - b.Radius < Arena3DEnvironment.GroundY)
                {
                    if (type == LevelType.MeteorShower && b.Radius >= 0.28f)
                    {
                        meteorsToExplode.Add(b);
                    }
                    else
                    {
                        b.Pos.y = Arena3DEnvironment.GroundY + b.Radius;
                        float targetHeight = type == LevelType.BouncyChaos ? UnityEngine.Random.Range(9.0f, 12.2f) : 7.6f;
                        float minBounce = Mathf.Sqrt(2f * Gravity * targetHeight);
                        float reflected = Mathf.Abs(b.Vel.y) * 0.88f;
                        b.Vel.y = type == LevelType.Pinball ? Mathf.Max(reflected, 7.5f) : Mathf.Max(reflected, minBounce);
                        b.Vel.x += UnityEngine.Random.Range(-1.2f, 1.2f);
                        b.Vel.x = Mathf.Clamp(b.Vel.x, -6.5f, 6.5f);
                        b.View.TriggerBounceSquash();
                    }
                }

                b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
            }

            // Meteor ground impacts
            foreach (var m in meteorsToExplode)
            {
                _vfx.SpawnBallShatter(new Vector3(m.Pos.x, m.Pos.y, 0f), m.Radius, m.Color, false);
                _audio.PlayShatter(false);
                _arena.AddTrauma(0.32f);
                Destroy(m.View.gameObject);
                _balls.Remove(m);
                _ballsDestroyed++;
                Score += m.MaxHp;
                OnScoreChanged?.Invoke(Score, ComboMultiplier);

                if (_balls.Count < 12)
                {
                    int frags = UnityEngine.Random.Range(2, 4);
                    for (int i = 0; i < frags; i++)
                    {
                        SpawnSingleBall(m.Pos.x + UnityEngine.Random.Range(-0.4f, 0.4f), 0.45f, 0.20f,
                            Mathf.Max(1, Mathf.RoundToInt(m.MaxHp * 0.2f)),
                            UnityEngine.Random.Range(-3.2f, 3.2f), UnityEngine.Random.Range(7.5f, 10.5f),
                            CannonDatabase.Hex(0xFF9800), 0, false, false, 0f, -1, false);
                    }
                }
            }
        }

        private void CheckBulletBallCollisions()
        {
            var newChildren = new List<BallEntity>();
            var removedBalls = new HashSet<BallEntity>();

            for (int bi = _bullets.Count - 1; bi >= 0; bi--)
            {
                var bullet = _bullets[bi];
                bool removeBullet = false;

                for (int i = _balls.Count - 1; i >= 0; i--)
                {
                    var ball = _balls[i];
                    if (removedBalls.Contains(ball)) continue;

                    bool hit;
                    if (ball.BlockWidth > 0.01f)
                    {
                        float hw = ball.BlockWidth * 0.5f + BulletRadius;
                        float hh = ball.Radius + BulletRadius;
                        hit = Mathf.Abs(bullet.Pos.x - ball.Pos.x) <= hw && Mathf.Abs(bullet.Pos.y - ball.Pos.y) <= hh;
                    }
                    else
                    {
                        float minDist = ball.Radius + BulletRadius;
                        hit = (bullet.Pos - ball.Pos).sqrMagnitude <= minDist * minDist;
                    }

                    if (!hit) continue;

                    _bulletsHit++;
                    if (ActiveCannonSpec.HasPiercing && !bullet.HasPierced)
                        bullet.HasPierced = true;
                    else
                        removeBullet = true;

                    int dmg = _effectiveDamage * (bullet.IsCritical ? 2 : 1) * (ActivePowerUp == PowerUpType.MegaBlast ? 5 : 1);
                    if (ball.ArmorHp > 0)
                    {
                        int abs = Mathf.Min(dmg, ball.ArmorHp);
                        ball.ArmorHp -= abs;
                        dmg -= abs;
                    }
                    ball.Hp -= dmg;
                    Score++;
                    ball.View.UpdateStats(ball.Hp, ball.ArmorHp);
                    ball.View.TriggerHitFlash();
                    OnScoreChanged?.Invoke(Score, ComboMultiplier);

                    _vfx.SpawnHitSparks(new Vector3(bullet.Pos.x, bullet.Pos.y, 0f), ball.Color, bullet.IsCritical);
                    _audio.PlayHit(bullet.IsCritical);

                    if (ball.IsPinata)
                    {
                        ball.PinataHitCounter++;
                        if (ball.PinataHitCounter % 3 == 0)
                        {
                            SpawnCoin(ball.Pos);
                        }
                    }

                    if (bullet.IsCritical)
                    {
                        _arena.AddTrauma(0.14f);
                        _vfx.SpawnFloatingText(new Vector3(bullet.Pos.x, bullet.Pos.y + 0.35f, 0f), "CRIT!", CannonDatabase.Hex(0xFF3838), 3.4f);
                    }

                    if (ball.Hp <= 0)
                    {
                        removedBalls.Add(ball);
                        HandleBallDestroyed(ball, newChildren);
                    }

                    if (removeBullet) break;
                }

                if (removeBullet)
                {
                    Destroy(bullet.Transform.gameObject);
                    _bullets.RemoveAt(bi);
                }
            }

            // Process Bomb Chain AOE explosions safely via queue (supports domino chain reactions!)
            var bombQueue = new Queue<BallEntity>();
            foreach (var rb in removedBalls)
            {
                if (rb.IsBombBall) bombQueue.Enqueue(rb);
            }
            while (bombQueue.Count > 0)
            {
                var bomb = bombQueue.Dequeue();
                float blastR = 3.5f;
                _vfx.SpawnShockwave(new Vector3(bomb.Pos.x, bomb.Pos.y, 0f), blastR, CannonDatabase.Hex(0xFF3838));
                _vfx.SpawnFloatingText(new Vector3(bomb.Pos.x, bomb.Pos.y + 0.7f, 0f), "BOOM!", CannonDatabase.Hex(0xFF5722), 5.0f);
                _arena.AddTrauma(0.55f);

                for (int i = 0; i < _balls.Count; i++)
                {
                    var other = _balls[i];
                    if (removedBalls.Contains(other)) continue;
                    if (Vector2.Distance(bomb.Pos, other.Pos) <= blastR + other.Radius)
                    {
                        int splashDmg = Mathf.Max(8, Mathf.RoundToInt(other.MaxHp * 0.6f));
                        other.Hp -= splashDmg;
                        other.View.UpdateStats(other.Hp, other.ArmorHp);
                        other.View.TriggerHitFlash();
                        if (other.Hp <= 0)
                        {
                            removedBalls.Add(other);
                            HandleBallDestroyed(other, newChildren);
                            if (other.IsBombBall) bombQueue.Enqueue(other);
                        }
                    }
                }
            }

            bool snakeHeadBroken = false;
            bool ferrisCoreBroken = false;
            foreach (var rb in removedBalls)
            {
                if (rb.SnakeSlot == 0) snakeHeadBroken = true;
                if (rb.IsOrbitCore) ferrisCoreBroken = true;
                if (rb.View != null) Destroy(rb.View.gameObject);
                _balls.Remove(rb);
            }
            if (ferrisCoreBroken && _ferrisActive)
            {
                _ferrisActive = false;
                _arena.AddTrauma(0.42f);
                _vfx.SpawnFloatingText(new Vector3(_ferrisCenter.x, _ferrisCenter.y + 0.6f, 0f), "CORE BROKEN!", CannonDatabase.Hex(0xFFD700), 5.0f);
                foreach (var b in _balls)
                {
                    b.IsOrbitSatellite = false;
                    b.Vel = new Vector2(UnityEngine.Random.Range(-2.6f, 2.6f), UnityEngine.Random.Range(1.8f, 4.4f));
                }
            }
            if (snakeHeadBroken && _snakeActive)
            {
                _snakeActive = false;
                _arena.AddTrauma(0.45f);
                _vfx.SpawnFloatingText(new Vector3(0f, 9.5f, 0f), "HEAD CRUSHED!", CannonDatabase.Hex(0xFFD32A), 5.2f);
                foreach (var b in _balls)
                {
                    b.SnakeSlot = -1;
                    b.Vel = new Vector2(UnityEngine.Random.Range(-2.8f, 2.8f), UnityEngine.Random.Range(2.0f, 5.2f));
                }
            }
            _balls.AddRange(newChildren);
        }

        private void HandleBallDestroyed(BallEntity ball, List<BallEntity> newChildren)
        {
            _ballsDestroyed++;
            ComboCount++;
            if (ComboCount > _maxComboReached) _maxComboReached = ComboCount;
            ComboTimer = ComboTimeout;

            int mult = ComboMultiplier;
            int pts = ball.MaxHp * mult;
            Score += pts;
            _lastSentComboMult = mult;
            OnScoreChanged?.Invoke(Score, mult);

            bool isBigBoss = CurrentLevelConfig.IsBoss && ball.Radius > 0.7f;
            bool crystalShard = ball.Archetype == BallArchetype.GemCrystal || ball.Archetype == BallArchetype.FrostIce;
            _vfx.SpawnBallShatter(new Vector3(ball.Pos.x, ball.Pos.y, 0f), ball.Radius, ball.Color, isBigBoss, crystalShard);
            _audio.PlayShatter(isBigBoss);
            _arena.AddTrauma(isBigBoss ? 0.78f : Mathf.Clamp(0.22f + ball.Radius * 0.30f, 0.22f, 0.55f));
            if (isBigBoss || ball.Radius > 0.52f)
            {
                TriggerHitStop(isBigBoss ? 0.09f : 0.045f, 0.08f);
            }

            string txt = mult > 1 ? $"COMBO x{mult}! +{pts}" : $"+{ball.MaxHp}";
            _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + ball.Radius * 0.6f, 0f), txt,
                mult > 1 ? CannonDatabase.Hex(0xFFD700) : Color.white, 3.8f + mult * 0.45f);

            // Explosive cannon AOE splash
            if (ActiveCannonSpec.HasExplosive)
            {
                float splashR = ball.Radius * 2.6f;
                int splashDmg = Mathf.Max(1, _effectiveDamage / 2);
                foreach (var other in _balls)
                {
                    if (other == ball || other.Hp <= 0) continue;
                    if (Vector2.Distance(other.Pos, ball.Pos) <= splashR + other.Radius)
                    {
                        other.Hp -= splashDmg;
                        other.View.UpdateStats(other.Hp, other.ArmorHp);
                        other.View.TriggerHitFlash();
                    }
                }
            }

            // Coins on final shatter, boss, or Piñata jackpot
            bool canSplit = !ball.IsPinata && !ball.IsBombBall && ball.BlockWidth <= 0.01f && ball.Radius > _minSplitRadius * 1.45f;
            if (ball.IsPinata)
            {
                _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + 0.9f, 0f), "JACKPOT!", CannonDatabase.Hex(0xFFD700), 5.6f);
                for (int c = 0; c < 10; c++) SpawnCoin(ball.Pos);
                return;
            }
            if (!canSplit || CurrentLevelConfig.IsBoss)
            {
                int baseCoins = CurrentLevelConfig.IsBoss ? UnityEngine.Random.Range(8, 15) : UnityEngine.Random.Range(2, 6);
                float multCoins = (1f + ActiveCannonSpec.CoinBonus) * (ball.IsGolden ? 3f : 1f);
                int count = Mathf.Max(baseCoins, Mathf.RoundToInt(baseCoins * multCoins));
                for (int i = 0; i < count; i++) SpawnCoin(ball.Pos);
            }

            // PowerUp drop
            if (ball.Radius > 0.28f && UnityEngine.Random.value < PowerUpDropChance)
            {
                var all = (PowerUpType[])Enum.GetValues(typeof(PowerUpType));
                SpawnPowerUp(ball.Pos, all[UnityEngine.Random.Range(0, all.Length)]);
            }

            // Split into 2 (or 3 for SplitFrenzy) 3D child spheres
            int maxBalls = CurrentLevelConfig.LevelType == LevelType.SplitFrenzy ? 12 : 16;
            if (canSplit && _balls.Count + newChildren.Count < maxBalls)
            {
                float nr = ball.Radius * 0.74f;
                int nhp = Mathf.Max(1, Mathf.RoundToInt(ball.MaxHp * (CurrentLevelConfig.LevelType == LevelType.SplitFrenzy ? 0.4f : 0.5f)));
                bool childCanSplit = nr > _minSplitRadius * 1.45f;
                Color c1 = ball.IsGolden ? CannonDatabase.Hex(0xFFD700) : (!childCanSplit ? CannonDatabase.Hex(0x2ED573) : BallPalette[UnityEngine.Random.Range(0, 6)]);
                Color c2 = ball.IsGolden ? CannonDatabase.Hex(0xFFC107) : (!childCanSplit ? CannonDatabase.Hex(0x1ABC9C) : BallPalette[UnityEngine.Random.Range(3, 9)]);

                BallArchetype childArch = ball.Archetype == BallArchetype.BossTitanV2
                    ? BallArchetype.SpikedBomb
                    : ball.Archetype;
                newChildren.Add(CreateSplitChild(ball.Pos + new Vector2(-nr * 0.7f, 0.1f), new Vector2(-Mathf.Abs(ball.Vel.x) - UnityEngine.Random.Range(1.2f, 2.5f), UnityEngine.Random.Range(4.5f, 7.2f)), nr, nhp, c1, ball.IsGolden, childArch));
                newChildren.Add(CreateSplitChild(ball.Pos + new Vector2(nr * 0.7f, 0.1f), new Vector2(Mathf.Abs(ball.Vel.x) + UnityEngine.Random.Range(1.2f, 2.5f), UnityEngine.Random.Range(4.5f, 7.2f)), nr, nhp, c2, ball.IsGolden, childArch));

                if (CurrentLevelConfig.LevelType == LevelType.SplitFrenzy && _balls.Count + newChildren.Count < 12)
                {
                    newChildren.Add(CreateSplitChild(ball.Pos + new Vector2(0f, nr * 0.7f), new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(6.5f, 9.0f)), nr, nhp, CannonDatabase.Hex(0xFF5722), ball.IsGolden, BallArchetype.GemCrystal));
                }
            }
        }

        private BallEntity CreateSplitChild(Vector2 pos, Vector2 vel, float radius, int hp, Color color, bool isGolden, BallArchetype archetype)
        {
            var go = new GameObject($"Ball3D_{_nextBallId}");
            go.transform.SetParent(_entitiesRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var view = go.AddComponent<Ball3DView>();
            view.Initialize(radius, 0f, color, hp, 0, isGolden, false, archetype);
            return new BallEntity
            {
                Id = _nextBallId++,
                Pos = pos,
                Vel = vel,
                Radius = radius,
                Hp = hp,
                MaxHp = hp,
                IsGolden = isGolden,
                Color = color,
                Archetype = view.Archetype,
                SnakeSlot = -1,
                View = view
            };
        }

        private void SpawnCoin(Vector2 pos)
        {
            int coinVal = Mathf.Max(1, Mathf.RoundToInt(ActiveUpgrades.CoinValueMultiplier));
            if (_coins.Count > 55)
            {
                CoinsCollected += coinVal;
                OnCoinsChanged?.Invoke(CoinsCollected, SaveManager.TotalCoins + CoinsCollected);
                return;
            }
            var go = new GameObject("Coin3D");
            go.transform.SetParent(_entitiesRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.CoinMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.GetCachedLit("GoldCoin", CannonDatabase.Hex(0xFFD700), 0.92f, 0.88f, CannonDatabase.Hex(0xFFAA00), 1.4f);

            _coins.Add(new CoinEntity
            {
                Pos = pos,
                Vel = new Vector2(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(2.5f, 5.5f)),
                Value = coinVal,
                Life = 8f,
                Transform = go.transform
            });
        }

        private void SpawnPowerUp(Vector2 pos, PowerUpType type)
        {
            var spec = CannonDatabase.GetPowerUp(type);
            var go = new GameObject($"PowerUp_{type}");
            go.transform.SetParent(_entitiesRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * PowerUpRadius;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.OctahedronMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.GetCachedLit($"PU_{type}", spec.Color, 0.35f, 0.92f, spec.Color, 2.4f);

            var lbl = new GameObject("Symbol");
            lbl.transform.SetParent(go.transform, false);
            lbl.transform.localPosition = new Vector3(0f, 0f, -1.2f);
            var tmp = lbl.AddComponent<TextMeshPro>();
            tmp.text = spec.Symbol;
            tmp.fontSize = 8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            _powerUps.Add(new PowerUpEntity { Pos = pos, SpeedY = 3.2f, Type = type, Life = 10f, Transform = go.transform });
        }

        private void UpdatePowerUpItems(float dt)
        {
            for (int i = _powerUps.Count - 1; i >= 0; i--)
            {
                var pu = _powerUps[i];
                pu.Pos.y -= pu.SpeedY * dt;
                pu.Life -= dt;
                pu.Transform.position = new Vector3(pu.Pos.x, pu.Pos.y, 0f);
                pu.Transform.Rotate(Vector3.up, 160f * dt, Space.Self);

                if (Vector2.Distance(pu.Pos, new Vector2(_cannonX, CannonY + 0.5f)) < PowerUpRadius + 0.72f)
                {
                    var spec = CannonDatabase.GetPowerUp(pu.Type);
                    if (pu.Type == PowerUpType.Shield)
                    {
                        HasShield = true;
                        _cannon.SetShieldActive(true);
                    }
                    else
                    {
                        ActivePowerUp = pu.Type;
                        PowerUpMaxTimer = spec.Duration * (1f + ActiveCannonSpec.PowerUpDurationBonus);
                        PowerUpTimer = PowerUpMaxTimer;
                    }
                    _audio.PlayPowerUp();
                    _vfx.SpawnShockwave(new Vector3(pu.Pos.x, pu.Pos.y, 0f), 2.2f, spec.Color);
                    _vfx.SpawnFloatingText(new Vector3(pu.Pos.x, pu.Pos.y + 0.6f, 0f), spec.Label, spec.Color, 4.5f);
                    Destroy(pu.Transform.gameObject);
                    _powerUps.RemoveAt(i);
                    continue;
                }

                if (pu.Pos.y < -1f || pu.Life <= 0f)
                {
                    Destroy(pu.Transform.gameObject);
                    _powerUps.RemoveAt(i);
                }
            }
        }

        private void UpdateCoins(float dt)
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                var c = _coins[i];
                c.Life -= dt;
                if (c.Life <= 0f)
                {
                    Destroy(c.Transform.gameObject);
                    _coins.RemoveAt(i);
                    continue;
                }

                if (ActivePowerUp == PowerUpType.Magnet)
                {
                    Vector2 toCannon = new Vector2(_cannonX, CannonY + 0.4f) - c.Pos;
                    c.Pos += toCannon.normalized * (12.0f * dt);
                    c.OnGround = false;
                }
                else if (!c.OnGround)
                {
                    c.Vel.y -= Gravity * 0.85f * dt;
                    c.Pos += c.Vel * dt;
                    if (Mathf.Abs(c.Pos.x) > Arena3DEnvironment.ArenaHalfWidth - 0.25f)
                    {
                        c.Pos.x = Mathf.Sign(c.Pos.x) * (Arena3DEnvironment.ArenaHalfWidth - 0.25f);
                        c.Vel.x = -c.Vel.x * 0.5f;
                    }
                    if (c.Pos.y <= 0.24f)
                    {
                        c.Pos.y = 0.24f;
                        if (Mathf.Abs(c.Vel.y) < 1.2f) { c.OnGround = true; c.Vel = Vector2.zero; }
                        else { c.Vel.y = Mathf.Abs(c.Vel.y) * 0.35f; c.Vel.x *= 0.5f; }
                    }
                }

                c.Transform.position = new Vector3(c.Pos.x, c.Pos.y, 0f);
                c.Transform.Rotate(Vector3.up, 220f * dt, Space.Self);

                if ((c.Pos - new Vector2(_cannonX, CannonY + 0.2f)).sqrMagnitude < CoinCollectRadius * CoinCollectRadius)
                {
                    CoinsCollected += c.Value;
                    _audio.PlayCoin(ComboCount);
                    if (_mainCamera != null)
                    {
                        Vector3 vp = _mainCamera.WorldToViewportPoint(c.Transform.position);
                        OnCoinCollectedViewport?.Invoke(vp.x, vp.y, c.Value);
                    }
                    OnCoinsChanged?.Invoke(CoinsCollected, SaveManager.TotalCoins + CoinsCollected);
                    Destroy(c.Transform.gameObject);
                    _coins.RemoveAt(i);
                }
            }
        }

        private void CheckBallCannonCollision()
        {
            if (_tetrisActive) return;
            float cx1 = _cannonX - CannonHalfWidth;
            float cx2 = _cannonX + CannonHalfWidth;
            float cy1 = Arena3DEnvironment.GroundY;
            float cy2 = CannonY + CannonHeight;

            foreach (var b in _balls)
            {
                float clX = Mathf.Clamp(b.Pos.x, cx1, cx2);
                float clY = Mathf.Clamp(b.Pos.y, cy1, cy2);
                float dx = b.Pos.x - clX;
                float dy = b.Pos.y - clY;
                if (dx * dx + dy * dy < b.Radius * b.Radius)
                {
                    TriggerCannonHit(b);
                    return;
                }
            }
        }

        private void TriggerCannonHit(BallEntity culprit)
        {
            if (HasShield)
            {
                HasShield = false;
                _cannon.SetShieldActive(false);
                culprit.Vel.y = Mathf.Max(Mathf.Abs(culprit.Vel.y) * 1.4f, 8.5f);
                culprit.Vel.x += UnityEngine.Random.Range(-3.0f, 3.0f);
                _arena.AddTrauma(0.45f);
                _audio.PlayPowerUp();
                _vfx.SpawnShockwave(new Vector3(_cannonX, CannonY + 0.5f, 0f), 3.0f, CannonDatabase.Hex(0x2ECC71));
                _vfx.SpawnFloatingText(new Vector3(_cannonX, CannonY + 1.6f, 0f), "SHIELD!", CannonDatabase.Hex(0x2ECC71), 4.8f);
                return;
            }

            if (_autoReviveAvailable)
            {
                _autoReviveAvailable = false;
                RevivePlayer();
                _vfx.SpawnFloatingText(new Vector3(_cannonX, CannonY + 2.4f, 0f), "PHOENIX REVIVE!", CannonDatabase.Hex(0xFF9100), 5.2f);
                return;
            }

            // Game Over
            _arena.AddTrauma(0.90f);
            TriggerHitStop(0.11f, 0.05f);
            _audio.PlayLose();
            _vfx.SpawnBallShatter(new Vector3(_cannonX, CannonY + 0.5f, 0f), 0.9f, CannonDatabase.Hex(0xFF6F00), true);

            int halfCoins = CoinsCollected / 2;
            bool isNewBest = SaveManager.SaveHighScore(CurrentLevelConfig.LevelNumber, Score);
            SaveManager.AddCoins(halfCoins);

            var stats = BuildStats();
            SetScreenState(AppScreenState.GameOver);
            OnGameOverEvent?.Invoke(CurrentLevelConfig.LevelNumber, Score, halfCoins, stats);
            OnRunEnded?.Invoke(new RunResultData
            {
                IsVictory = false,
                Level = CurrentLevelConfig.LevelNumber,
                Score = Score,
                BestScore = SaveManager.BestOverallScore,
                IsNewBest = isNewBest,
                CoinsEarned = halfCoins,
                StarsEarned = 0,
                Stats = stats
            });
        }

        private void UpdateProgressAndBossHud()
        {
            if (CurrentLevelConfig.LevelType == LevelType.TetrisDrop)
            {
                LevelProgress = Mathf.Clamp01((float)_tetrisRowsSpawned / Mathf.Max(1, CurrentLevelConfig.BallCount));
            }
            else
            {
                float spawnedFrac = (float)_ballsSpawned / Mathf.Max(1, CurrentLevelConfig.BallCount);
                LevelProgress = Mathf.Clamp01(spawnedFrac - _balls.Count * 0.05f);
            }

            if (CurrentLevelConfig.IsBoss)
            {
                int curHp = 0, maxHp = 0;
                foreach (var b in _balls) { curHp += Mathf.Max(0, b.Hp); maxHp += b.MaxHp; }
                BossHpRatio = maxHp > 0 ? Mathf.Clamp01((float)curHp / maxHp) : 0f;
            }

            if (Mathf.Abs(LevelProgress - _lastSentProgress) >= 0.01f || Mathf.Abs(BossHpRatio - _lastSentBossRatio) >= 0.01f)
            {
                _lastSentProgress = LevelProgress;
                _lastSentBossRatio = BossHpRatio;
                OnProgressChanged?.Invoke(LevelProgress, HasActiveBoss, BossHpRatio);
            }
        }

        private void CheckLevelComplete()
        {
            if (!_initialWaveSpawned) return;
            bool done = false;
            var type = CurrentLevelConfig.LevelType;

            if (type == LevelType.TetrisDrop)
                done = _balls.Count == 0 && _tetrisRowsSpawned >= CurrentLevelConfig.BallCount;
            else if (type == LevelType.BossSpawner)
                done = _bossSpawnerActive && !_balls.Exists(b => b.TetrisRow == -99);
            else if (type == LevelType.Titan)
                done = _ballsSpawned >= CurrentLevelConfig.BallCount && !_balls.Exists(b => b.Radius >= 0.85f);
            else
                done = _balls.Count == 0 && _ballsSpawned >= CurrentLevelConfig.BallCount;

            if (!done) return;

            // Auto-collect remaining coins
            foreach (var c in _coins) { CoinsCollected += c.Value; if (c.Transform != null) Destroy(c.Transform.gameObject); }
            _coins.Clear();
            foreach (var b in _balls) if (b.View != null) Destroy(b.View.gameObject);
            _balls.Clear();

            LevelProgress = 1f;
            OnProgressChanged?.Invoke(1f, HasActiveBoss, 0f);
            _audio.PlayWin();

            int stars = Mathf.Max(1, LevelDatabase.CalculateStars(CurrentLevelConfig.LevelNumber, Score));
            bool isNewBest = SaveManager.SaveHighScore(CurrentLevelConfig.LevelNumber, Score);
            SaveManager.SaveLevelStars(CurrentLevelConfig.LevelNumber, stars);
            SaveManager.AddStars(stars);
            SaveManager.AddCoins(CoinsCollected);
            if (CurrentLevelConfig.LevelNumber >= SaveManager.CurrentLevel)
                SaveManager.CurrentLevel = CurrentLevelConfig.LevelNumber + 1;

            var stats = BuildStats();
            SetScreenState(AppScreenState.LevelComplete);
            OnLevelCompleted?.Invoke(CurrentLevelConfig.LevelNumber, Score, stars, CoinsCollected, stats);
            OnRunEnded?.Invoke(new RunResultData
            {
                IsVictory = true,
                Level = CurrentLevelConfig.LevelNumber,
                Score = Score,
                BestScore = SaveManager.BestOverallScore,
                IsNewBest = isNewBest,
                CoinsEarned = CoinsCollected,
                StarsEarned = stars,
                Stats = stats
            });
        }

        private GameStats BuildStats() => new GameStats
        {
            TimePlayed = _gameTime,
            BallsDestroyed = _ballsDestroyed,
            MaxCombo = _maxComboReached,
            BulletsFired = _totalBulletsFired,
            BulletsHit = _bulletsHit
        };
    }
}
