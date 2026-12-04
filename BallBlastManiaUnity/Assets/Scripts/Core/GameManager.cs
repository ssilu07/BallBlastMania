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
            public int BarrelKind; // 0=normal, 1=TNT, 2=Cryo, 3=Tesla, 4=CrystalPyramid, 5=GoldComet
            public float SlowTimer;
            public Ball3DView View;
        }

        private class MultiplierGateEntity
        {
            public Vector2 Pos;
            public float HalfWidth;
            public float HalfHeight;
            public float CenterX;
            public float MoveAmp;
            public float MoveSpeed;
            public float Phase;
            public int Multiplier; // 2 or 3
            public Transform Transform;
        }

        private class BumperEntity
        {
            public Vector2 Pos;
            public float Radius;
            public Transform Transform;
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
            public bool HasMultiplied;
            public bool HasTeleported;
            public int RicochetsLeft;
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
        public event Action<CannonType> OnCannonUnlocked;
        public event Action<MidRunPerk, MidRunPerk> OnMidRunPerkOffer;
        public event Action<MidRunPerk> OnMidRunPerkApplied;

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
        private readonly List<MultiplierGateEntity> _multGates = new();
        private readonly List<BumperEntity> _bumpers = new();
        private Transform _portalInObj;
        private Transform _portalOutObj;
        private Vector2 _portalInPos;
        private Vector2 _portalOutPos;
        private bool _portalsActive;

        // PhaseBoss 3-stage state
        private int _phaseBossStage;
        private float _phaseBossShieldAngle;
        private readonly List<Transform> _bossShieldPlates = new();
        private float _bossLaserCooldown;
        private float _bossLaserTelegraphTimer;
        private float _bossLaserLaneX;
        private GameObject _bossWarnLaneObj;

        // Mid-Run Roguelike Perks & Gold Comet
        private readonly HashSet<MidRunPerk> _activePerks = new();
        private bool _midPerkOffered;
        private bool _awaitingPerkChoice;
        private bool _goldCometSpawned;
        private float _pyramidTimer;
        private float _globalCryoTimer;

        // Input
        private float _cannonX;
        private bool _pointerDragging;
        private float _dragStartWorldX;
        private float _cannonStartX;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public struct DebugBallSnapshot
        {
            public int Id;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Radius;
            public float BlockWidth;
            public int TetrisRow;
            public int Hp;
            public int ArmorHp;
            public bool IsGolden;
            public bool IsOrbitCore;
            public bool IsOrbitSatellite;
            public bool IsPendulum;
            public float PendulumCenterX;
            public float PendulumAmp;
            public float PendulumFreq;
            public float PendulumPhase;
            public int SnakeSlot;
        }

        public event Action<float> OnDebugAutoPilotTick;
        public float DebugGameTime => _gameTime;
        public int DebugEffectiveDamage => _effectiveDamage;
        public bool DebugIsPointerDragging => _pointerDragging;
        public bool DebugSnakeActive => _snakeActive;

        public float DebugCannonX
        {
            get => _cannonX;
            set
            {
                float clampX = Arena3DEnvironment.ArenaHalfWidth - CannonHalfWidth - 0.15f;
                _cannonX = Mathf.Clamp(value, -clampX, clampX);
            }
        }

        public void DebugGetSnapshot(
            List<DebugBallSnapshot> ballsOut,
            List<(Vector2 pos, PowerUpType type)> powerUpsOut,
            List<Vector2> coinsOut,
            List<(Vector2 pos, float halfW)> gatesOut)
        {
            ballsOut.Clear();
            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                ballsOut.Add(new DebugBallSnapshot
                {
                    Id = b.Id,
                    Pos = b.Pos,
                    Vel = b.Vel,
                    Radius = b.Radius,
                    BlockWidth = b.BlockWidth,
                    TetrisRow = b.TetrisRow,
                    Hp = b.Hp,
                    ArmorHp = b.ArmorHp,
                    IsGolden = b.IsGolden,
                    IsOrbitCore = b.IsOrbitCore,
                    IsOrbitSatellite = b.IsOrbitSatellite,
                    IsPendulum = b.IsPendulum,
                    PendulumCenterX = b.PendulumCenterX,
                    PendulumAmp = b.PendulumAmp,
                    PendulumFreq = b.PendulumFreq,
                    PendulumPhase = b.PendulumPhase,
                    SnakeSlot = b.SnakeSlot
                });
            }

            powerUpsOut.Clear();
            for (int i = 0; i < _powerUps.Count; i++)
            {
                powerUpsOut.Add((_powerUps[i].Pos, _powerUps[i].Type));
            }

            coinsOut.Clear();
            for (int i = 0; i < _coins.Count; i++)
            {
                coinsOut.Add(_coins[i].Pos);
            }

            gatesOut.Clear();
            for (int i = 0; i < _shieldGates.Count; i++)
            {
                gatesOut.Add((_shieldGates[i].Pos, _shieldGates[i].HalfWidth));
            }
        }
#endif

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

        public void CheckCannonUnlocks()
        {
            var newlyUnlocked = SaveManager.CheckAndAutoUnlockCannons();
            if (newlyUnlocked.Count == 0) return;
            foreach (var ct in newlyUnlocked)
            {
                OnCannonUnlocked?.Invoke(ct);
            }
            _audio?.PlayPowerUp();
            OnMetaStateChanged?.Invoke();
        }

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

        public void HotSwapCannon(CannonType type)
        {
            ActiveCannonSpec = CannonDatabase.Get(type);
            ActiveUpgrades = SaveManager.GetCannonUpgrades(type);
            _effectiveFireInterval = Mathf.Max(0.055f, ActiveUpgrades.FireInterval * (1f - ActiveCannonSpec.FireRateBonus));
            _effectiveDamage = Mathf.Max(1, Mathf.RoundToInt(ActiveUpgrades.DamageMultiplier * (1f + ActiveCannonSpec.DamageBonus)));
            _effectiveCritChance = ActiveUpgrades.CritChance + ActiveCannonSpec.CritBonus;
            _effectiveStreams = ActiveUpgrades.BulletStreams;
            _effectiveBulletSpeed = BaseBulletSpeed * ActiveUpgrades.BulletSpeedMultiplier;
            _autoReviveAvailable = ActiveCannonSpec.HasAutoRevive;

            if (_cannon != null)
            {
                _cannon.ApplySkin(type);
                bool showcase = ScreenState == AppScreenState.MainMenu || ScreenState == AppScreenState.Cannons || ScreenState == AppScreenState.LevelSelect;
                _cannon.SetShowcaseMode(showcase);
            }
            OnMetaStateChanged?.Invoke();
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
            _portalsActive = false;
            _phaseBossStage = 1;
            _phaseBossShieldAngle = 0f;
            _bossLaserCooldown = 3.5f;
            _bossLaserTelegraphTimer = 0f;
            _activePerks.Clear();
            _midPerkOffered = false;
            _awaitingPerkChoice = false;
            _goldCometSpawned = false;
            _pyramidTimer = 0f;
            _globalCryoTimer = 0f;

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
            SaveManager.AddPowerUpUsed();
            CheckCannonUnlocks();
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

        public void ApplyMidRunPerk(MidRunPerk perk)
        {
            _activePerks.Add(perk);
            _awaitingPerkChoice = false;
            if (ScreenState == AppScreenState.Playing) Time.timeScale = 1f;
            _audio?.PlayPowerUp();
            string label = perk switch
            {
                MidRunPerk.RicochetWalls => "RICOCHET WALLS!",
                MidRunPerk.LightningChain => "LIGHTNING CHAIN!",
                MidRunPerk.DoubleStream => "+2 STREAMS!",
                MidRunPerk.CritOverdrive => "+35% CRIT POWER!",
                MidRunPerk.FrostRounds => "FROST ROUNDS!",
                MidRunPerk.ExplosiveShells => "EXPLOSIVE SHELLS!",
                _ => "POWER UP!"
            };
            _vfx?.SpawnShockwave(new Vector3(_cannonX, CannonY + 0.7f, 0f), 3.2f, CannonDatabase.Hex(0x00E5FF));
            _vfx?.SpawnFloatingText(new Vector3(0f, 6.2f, 0f), label, CannonDatabase.Hex(0xFFD700), 5.2f);
            OnMidRunPerkApplied?.Invoke(perk);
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
            foreach (var mg in _multGates) if (mg.Transform != null) Destroy(mg.Transform.gameObject);
            _multGates.Clear();
            foreach (var bm in _bumpers) if (bm.Transform != null) Destroy(bm.Transform.gameObject);
            _bumpers.Clear();
            if (_portalInObj != null) { Destroy(_portalInObj.gameObject); _portalInObj = null; }
            if (_portalOutObj != null) { Destroy(_portalOutObj.gameObject); _portalOutObj = null; }
            foreach (var sp in _bossShieldPlates) if (sp != null) Destroy(sp.gameObject);
            _bossShieldPlates.Clear();
            if (_bossWarnLaneObj != null) { Destroy(_bossWarnLaneObj); _bossWarnLaneObj = null; }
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
                case LevelType.MultiplierGates:
                    SpawnMultiplierGates();
                    for (int i = 0; i < Mathf.Min(2 + bonus, CurrentLevelConfig.BallCount); i++) SpawnStandardForMode();
                    _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "SHOOT x2 / x3 GATES!", CannonDatabase.Hex(0x00F5D4), 5.0f);
                    break;
                case LevelType.DominoBarrels:
                    for (int i = 0; i < Mathf.Min(3, CurrentLevelConfig.BallCount); i++) SpawnDominoWaveUnit(i);
                    _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "TNT & CRYO CHAINS!", CannonDatabase.Hex(0xFF6B00), 5.0f);
                    break;
                case LevelType.PortalRicochet:
                    SpawnPortalRicochet();
                    for (int i = 0; i < Mathf.Min(3, CurrentLevelConfig.BallCount); i++) SpawnStandardForMode();
                    _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "PORTAL RICOCHET!", CannonDatabase.Hex(0x38BDF8), 5.0f);
                    break;
                case LevelType.CrystalPyramid:
                    SpawnCrystalPyramid();
                    break;
                case LevelType.PhaseBoss:
                    SpawnPhaseBoss();
                    break;
                default:
                    int initCount = Mathf.Min(1 + bonus, CurrentLevelConfig.BallCount);
                    for (int i = 0; i < initCount; i++) SpawnStandardForMode();
                    break;
            }

            // Production Chapter Combo Modifiers (Gates / Portals / Barrels layered onto higher chapters!)
            if (CurrentLevelConfig.HasBonusGates && type != LevelType.MultiplierGates)
                SpawnMultiplierGates();
            if (CurrentLevelConfig.HasBonusPortals && type != LevelType.PortalRicochet)
                SpawnPortalRicochet();
            if (CurrentLevelConfig.HasBonusBarrels && type != LevelType.DominoBarrels)
                SpawnDominoWaveUnit(0);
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

        private void SpawnMultiplierGates()
        {
            // 2 glowing translucent floating gates: x2 (cyan) at y=4.6 and x3 (gold) at y=6.6
            int[] mults = { 2, 3 };
            float[] heights = { 4.6f, 6.5f };
            Color[] cols = { CannonDatabase.Hex(0x00F5D4), CannonDatabase.Hex(0xFBBF24) };

            for (int i = 0; i < 2; i++)
            {
                float hw = 1.20f;
                float hh = 0.28f;
                float phase = i * Mathf.PI;
                float sx = Mathf.Sin(phase) * 2.2f;

                var gateRoot = new GameObject($"MultGate_x{mults[i]}").transform;
                gateRoot.SetParent(_entitiesRoot, false);
                gateRoot.position = new Vector3(sx, heights[i], 0f);

                Material paneMat = MaterialLibrary.CreateTransparentGlow(cols[i], 0.32f, 2.2f);
                Material frameMat = MaterialLibrary.GetCachedLit($"MGateFrame_{i}", cols[i], 0.6f, 0.9f, cols[i], 2.4f);

                // Translucent glowing energy field + side pillars
                ProceduralMeshFactory.CreateMeshObject("Pane", ProceduralMeshFactory.CubeMesh, gateRoot, paneMat,
                    Vector3.zero, Vector3.zero, new Vector3(hw * 2f, hh * 1.6f, 0.22f));
                ProceduralMeshFactory.CreateMeshObject("PillarL", ProceduralMeshFactory.CylinderMesh, gateRoot, frameMat,
                    new Vector3(-hw, 0f, 0f), Vector3.zero, new Vector3(0.18f, hh * 1.25f, 0.18f));
                ProceduralMeshFactory.CreateMeshObject("PillarR", ProceduralMeshFactory.CylinderMesh, gateRoot, frameMat,
                    new Vector3(hw, 0f, 0f), Vector3.zero, new Vector3(0.18f, hh * 1.25f, 0.18f));

                // World-space bold "x2" / "x3" floating sign
                var txtGo = new GameObject("GateTxt");
                txtGo.transform.SetParent(gateRoot, false);
                txtGo.transform.localPosition = new Vector3(0f, 0f, -0.25f);
                var tmp = txtGo.AddComponent<TMPro.TextMeshPro>();
                tmp.text = $"x{mults[i]}";
                tmp.fontSize = 5.4f;
                tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.outlineWidth = 0.28f;
                tmp.outlineColor = new Color32(6, 10, 22, 240);

                _multGates.Add(new MultiplierGateEntity
                {
                    Pos = new Vector2(sx, heights[i]),
                    HalfWidth = hw,
                    HalfHeight = hh,
                    CenterX = 0f,
                    MoveAmp = 2.35f,
                    MoveSpeed = 1.25f + i * 0.35f,
                    Phase = phase,
                    Multiplier = mults[i],
                    Transform = gateRoot
                });
            }
        }

        private void SpawnDominoWaveUnit(int index)
        {
            // Every 2nd unit is an elemental chain barrel: TNT (Red), Cryo (Cyan), or Tesla (Gold)
            SpawnStandardForMode();
            if (_balls.Count == 0) return;
            var b = _balls[_balls.Count - 1];
            int kind = (index % 3) switch
            {
                0 => 1, // TNT
                1 => 2, // Cryo
                _ => 3  // Tesla
            };
            if (index % 2 == 0)
            {
                b.BarrelKind = kind;
                b.Hp = Mathf.Max(2, Mathf.RoundToInt(b.Hp * 0.55f));
                b.MaxHp = b.Hp;
                Color col = kind == 1 ? CannonDatabase.Hex(0xFF3838) : (kind == 2 ? CannonDatabase.Hex(0x38BDF8) : CannonDatabase.Hex(0xFACC15));
                BallArchetype arch = kind == 1 ? BallArchetype.SpikedBomb : (kind == 2 ? BallArchetype.FrostIce : BallArchetype.NeonGyro);
                b.Color = col;
                b.View.Initialize(b.Radius, 0f, col, b.Hp, 0, false, false, arch);
            }
        }

        private void SpawnPortalRicochet()
        {
            _portalsActive = true;
            _portalInPos = new Vector2(-2.2f, 4.6f);
            _portalOutPos = new Vector2(2.1f, 9.6f);

            // Blue Entry Portal
            _portalInObj = new GameObject("PortalIn").transform;
            _portalInObj.SetParent(_entitiesRoot, false);
            _portalInObj.position = new Vector3(_portalInPos.x, _portalInPos.y, 0f);
            var inRingMat = MaterialLibrary.GetCachedLit("PortalBlue", CannonDatabase.Hex(0x00E5FF), 0.3f, 0.95f, CannonDatabase.Hex(0x00E5FF), 3.0f);
            var inDiscMat = MaterialLibrary.CreateTransparentGlow(CannonDatabase.Hex(0x38BDF8), 0.38f, 2.2f);
            ProceduralMeshFactory.CreateMeshObject("InRing", ProceduralMeshFactory.TorusMesh, _portalInObj, inRingMat, Vector3.zero, Vector3.zero, Vector3.one * 0.82f);
            ProceduralMeshFactory.CreateMeshObject("InCore", ProceduralMeshFactory.SmoothSphereMesh, _portalInObj, inDiscMat, Vector3.zero, Vector3.zero, new Vector3(1.25f, 1.25f, 0.18f));

            // Orange Exit Portal
            _portalOutObj = new GameObject("PortalOut").transform;
            _portalOutObj.SetParent(_entitiesRoot, false);
            _portalOutObj.position = new Vector3(_portalOutPos.x, _portalOutPos.y, 0f);
            var outRingMat = MaterialLibrary.GetCachedLit("PortalOrange", CannonDatabase.Hex(0xFF6B00), 0.3f, 0.95f, CannonDatabase.Hex(0xFF6B00), 3.0f);
            var outDiscMat = MaterialLibrary.CreateTransparentGlow(CannonDatabase.Hex(0xFB923C), 0.38f, 2.2f);
            ProceduralMeshFactory.CreateMeshObject("OutRing", ProceduralMeshFactory.TorusMesh, _portalOutObj, outRingMat, Vector3.zero, Vector3.zero, Vector3.one * 0.82f);
            ProceduralMeshFactory.CreateMeshObject("OutCore", ProceduralMeshFactory.SmoothSphereMesh, _portalOutObj, outDiscMat, Vector3.zero, Vector3.zero, new Vector3(1.25f, 1.25f, 0.18f));

            // 2 Bouncy Neon Pinball Bumpers
            var bumpMat = MaterialLibrary.GetCachedLit("NeonBumper", CannonDatabase.Hex(0xE879F9), 0.4f, 0.92f, CannonDatabase.Hex(0xE879F9), 2.4f);
            Vector2[] bPos = { new(2.15f, 5.5f), new(-0.2f, 7.2f) };
            for (int i = 0; i < bPos.Length; i++)
            {
                var bm = ProceduralMeshFactory.CreateMeshObject($"Bumper_{i}", ProceduralMeshFactory.SmoothSphereMesh, _entitiesRoot, bumpMat,
                    new Vector3(bPos[i].x, bPos[i].y, 0f), Vector3.zero, Vector3.one * 0.92f);
                ProceduralMeshFactory.CreateMeshObject("BumperRing", ProceduralMeshFactory.TorusMesh, bm.transform,
                    MaterialLibrary.GetCachedLit("BumperHalo", CannonDatabase.Hex(0xFACC15), 0.7f, 0.9f, CannonDatabase.Hex(0xFACC15), 2.2f),
                    Vector3.zero, Vector3.zero, Vector3.one * 0.65f);
                _bumpers.Add(new BumperEntity { Pos = bPos[i], Radius = 0.52f, Transform = bm.transform });
            }
        }

        private void SpawnCrystalPyramid()
        {
            // Oddly-Satisfying 28-Cube Sparkling Crystal Pyramid!
            _pyramidTimer = 18f;
            int[] rowCounts = { 7, 6, 5, 4, 3, 2, 1 };
            float spacingX = 0.88f;
            float spacingY = 0.82f;
            float startY = 5.4f;
            int hp = Mathf.Max(1, CurrentLevelConfig.BaseHp);
            Color[] crystalCols =
            {
                CannonDatabase.Hex(0x38BDF8), CannonDatabase.Hex(0xE879F9),
                CannonDatabase.Hex(0x2ECC71), CannonDatabase.Hex(0xFFD700),
                CannonDatabase.Hex(0xFF6B81), CannonDatabase.Hex(0x00F5D4),
                CannonDatabase.Hex(0xFACC15)
            };

            for (int r = 0; r < rowCounts.Length; r++)
            {
                int cnt = rowCounts[r];
                float rowW = (cnt - 1) * spacingX;
                float y = startY + r * spacingY;
                for (int c = 0; c < cnt; c++)
                {
                    float x = -rowW * 0.5f + c * spacingX;
                    Color col = crystalCols[r % crystalCols.Length];
                    SpawnSingleBall(x, y, 0.36f, hp, 0f, 0f, col, 0, true, false, 0.68f, -1, true, BallArchetype.GemCrystal);
                    if (_balls.Count > 0)
                    {
                        var cb = _balls[_balls.Count - 1];
                        cb.BarrelKind = 4; // Crystal Pyramid block
                    }
                }
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 10.6f, 0f), "CRYSTAL SHATTER BONUS!", CannonDatabase.Hex(0x00F5D4), 5.2f);
        }

        private void SpawnPhaseBoss()
        {
            _phaseBossStage = 1;
            _phaseBossShieldAngle = 0f;
            _bossLaserCooldown = 3.2f;
            _bossLaserTelegraphTimer = 0f;

            float bossR = CurrentLevelConfig.BallRadiusMax * PixelToWorld;
            SpawnSingleBall(0f, 9.6f, bossR, ScaledHp(1f), 1.55f, 1.2f,
                CannonDatabase.Hex(0xE11D48), 0, false, true, 0f, -1, true, BallArchetype.BossTitanV2);

            // Spawn 3 Orbiting 3D Cyan Shield Plates for Phase 1 & 2
            var plateMat = MaterialLibrary.GetCachedLit("BossShieldPlate", CannonDatabase.Hex(0x00E5FF), 0.45f, 0.92f, CannonDatabase.Hex(0x00E5FF), 2.4f);
            for (int i = 0; i < 3; i++)
            {
                var pGo = ProceduralMeshFactory.CreateMeshObject($"BossPlate_{i}", ProceduralMeshFactory.CubeMesh, _entitiesRoot, plateMat,
                    new Vector3(0f, 9.6f, 0f), Vector3.zero, new Vector3(0.92f, 0.24f, 0.42f));
                _bossShieldPlates.Add(pGo.transform);
            }

            // Telegraphed Laser Warning Lane (hidden until Phase 2 attack!)
            var laneMat = MaterialLibrary.CreateTransparentGlow(CannonDatabase.Hex(0xFF2E55), 0.38f, 2.8f);
            _bossWarnLaneObj = ProceduralMeshFactory.CreateMeshObject("BossLaserLane", ProceduralMeshFactory.CubeMesh, _entitiesRoot, laneMat,
                new Vector3(0f, 5.5f, 0.1f), Vector3.zero, new Vector3(1.15f, 10.8f, 0.12f));
            _bossWarnLaneObj.SetActive(false);

            _vfx.SpawnFloatingText(new Vector3(0f, 9.2f, 0f), "3-PHASE TITAN BOSS!", CannonDatabase.Hex(0xFF3838), 5.2f);
        }

        private void SpawnGoldComet()
        {
            _goldCometSpawned = true;
            bool fromLeft = UnityEngine.Random.value > 0.5f;
            float startX = fromLeft ? -Arena3DEnvironment.ArenaHalfWidth + 0.5f : Arena3DEnvironment.ArenaHalfWidth - 0.5f;
            float vx = fromLeft ? 2.15f : -2.15f;
            int hp = Mathf.Max(3, Mathf.RoundToInt(ScaledHp(0.32f)));
            SpawnSingleBall(startX, 8.6f, 0.48f, hp, vx, 0f, CannonDatabase.Hex(0xFFD700), 0, true, false, 0f, -1, false, BallArchetype.GoldOre);
            if (_balls.Count > 0)
            {
                _balls[_balls.Count - 1].BarrelKind = 5; // Gold Treasure Comet
            }
            _vfx.SpawnFloatingText(new Vector3(0f, 9.4f, 0f), "GOLD COMET! +12 COINS!", CannonDatabase.Hex(0xFFD700), 4.6f);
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
            if (ScreenState != AppScreenState.Playing || _awaitingPerkChoice) return;

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            _gameTime += dt;

            HandleInput(dt);
            UpdateComboAndPowerUp(dt);
            UpdateFiring(dt);
            UpdateSpawning(dt);
            UpdateShieldGates(dt);
            UpdateViralMechanics(dt);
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

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!_pointerDragging)
            {
                OnDebugAutoPilotTick?.Invoke(dt);
            }
#endif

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
                int baseStreams = _effectiveStreams + (_activePerks.Contains(MidRunPerk.DoubleStream) ? 2 : 0);
                int streams = ActivePowerUp == PowerUpType.TripleShot ? Mathf.Max(baseStreams, 3) : baseStreams;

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

        private void SpawnBullet(Vector2 pos, Vector2 vel, bool alreadyMultiplied = false)
        {
            float critRate = _effectiveCritChance + (_activePerks.Contains(MidRunPerk.CritOverdrive) ? 0.35f : 0f);
            bool isCrit = UnityEngine.Random.value < critRate;
            bool isMega = ActivePowerUp == PowerUpType.MegaBlast;

            float s = isMega ? 0.24f : (isCrit ? 0.16f : 0.13f);
            Color col = isMega ? CannonDatabase.Hex(0xFF6F00) : (isCrit ? CannonDatabase.Hex(0xFF3838) : ActiveCannonSpec.Glow);
            string key = $"Bullet_{ColorUtility.ToHtmlStringRGB(col)}";
            Material mat = MaterialLibrary.GetCachedLit(key, col, 0.1f, 0.95f, col, 3.4f);

            Mesh bulletMesh;
            Vector3 bulletScale;
            switch (ActiveCannonSpec.BulletStyle)
            {
                case BulletVisualStyle.CrystalShard:
                    bulletMesh = ProceduralMeshFactory.HexPrismMesh;
                    bulletScale = new Vector3(s * 1.15f, s * 2.2f, s * 1.15f);
                    break;
                case BulletVisualStyle.LaserBolt:
                    bulletMesh = ProceduralMeshFactory.CapsuleMesh;
                    bulletScale = new Vector3(s * 0.78f, s * 2.55f, s * 0.78f);
                    break;
                case BulletVisualStyle.PlasmaOrb:
                case BulletVisualStyle.SingularityCore:
                    bulletMesh = ProceduralMeshFactory.SmoothSphereMesh;
                    bulletScale = new Vector3(s * 1.35f, s * 1.45f, s * 1.35f);
                    break;
                case BulletVisualStyle.KunaiNeedle:
                    bulletMesh = ProceduralMeshFactory.HazardSpikeMesh;
                    bulletScale = new Vector3(s * 2.4f, s * 3.2f, s * 2.4f);
                    break;
                case BulletVisualStyle.DragonEmber:
                    bulletMesh = ProceduralMeshFactory.OctahedronMesh;
                    bulletScale = new Vector3(s * 1.3f, s * 1.85f, s * 1.3f);
                    break;
                default:
                    bulletMesh = ProceduralMeshFactory.CapsuleMesh;
                    bulletScale = new Vector3(s, s * 1.9f, s);
                    break;
            }

            var go = ProceduralMeshFactory.CreateMeshObject(
                "Bullet3D",
                bulletMesh,
                _entitiesRoot,
                mat,
                new Vector3(pos.x, pos.y, 0f),
                Vector3.zero,
                bulletScale);

            _bullets.Add(new BulletEntity
            {
                Pos = pos,
                Vel = vel,
                IsCritical = isCrit,
                HasMultiplied = alreadyMultiplied,
                RicochetsLeft = _activePerks.Contains(MidRunPerk.RicochetWalls) ? 2 : 0,
                Transform = go.transform
            });
            _totalBulletsFired++;

            if (_bullets.Count > 110)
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
                || type == LevelType.FerrisWheel || type == LevelType.PendulumSwing || type == LevelType.PinataBonus
                || type == LevelType.CrystalPyramid || type == LevelType.PhaseBoss)
                return;

            if (_balls.Count >= CurrentDifficulty.MaxBallsOnScreen()) return;
            float speedMult = CurrentLevelConfig.SpeedMultiplier;
            _formationTimer += dt * speedMult;
            while (_formationIndex < _formationSlots.Count && _formationTimer >= _formationSlots[_formationIndex].DelaySeconds)
            {
                if (_balls.Count >= CurrentDifficulty.MaxBallsOnScreen()) break;
                if (type == LevelType.DominoBarrels) SpawnDominoWaveUnit(_formationIndex);
                else SpawnStandardForMode(_formationSlots[_formationIndex]);
                _formationIndex++;
            }
            if (_formationIndex >= _formationSlots.Count && _ballsSpawned < CurrentLevelConfig.BallCount)
            {
                _spawnTimer += dt * speedMult;
                if (_spawnTimer >= CurrentDifficulty.SpawnIntervalSeconds())
                {
                    _spawnTimer -= CurrentDifficulty.SpawnIntervalSeconds();
                    if (type == LevelType.DominoBarrels) SpawnDominoWaveUnit(_ballsSpawned);
                    else SpawnStandardForMode();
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

        private void UpdateViralMechanics(float dt)
        {
            if (_globalCryoTimer > 0f) _globalCryoTimer = Mathf.Max(0f, _globalCryoTimer - dt);

            // 1. Floating x2 / x3 Multiplier Gates
            for (int i = 0; i < _multGates.Count; i++)
            {
                var mg = _multGates[i];
                mg.Pos.x = mg.CenterX + Mathf.Sin(_gameTime * mg.MoveSpeed + mg.Phase) * mg.MoveAmp;
                if (mg.Transform != null)
                {
                    mg.Transform.position = new Vector3(mg.Pos.x, mg.Pos.y, 0f);
                }
            }

            // 2. Wormhole Portals + Bumpers rotation
            if (_portalsActive)
            {
                _portalInPos.x = -2.1f + Mathf.Sin(_gameTime * 1.1f) * 0.85f;
                _portalOutPos.x = 2.0f + Mathf.Cos(_gameTime * 1.25f) * 1.35f;
                if (_portalInObj != null)
                {
                    _portalInObj.position = new Vector3(_portalInPos.x, _portalInPos.y, 0f);
                    _portalInObj.Rotate(Vector3.forward, 130f * dt, Space.Self);
                }
                if (_portalOutObj != null)
                {
                    _portalOutObj.position = new Vector3(_portalOutPos.x, _portalOutPos.y, 0f);
                    _portalOutObj.Rotate(Vector3.forward, -150f * dt, Space.Self);
                }
                for (int i = 0; i < _bumpers.Count; i++)
                {
                    if (_bumpers[i].Transform != null)
                        _bumpers[i].Transform.Rotate(Vector3.up, 110f * dt, Space.Self);
                }
            }

            // 3. 3-Phase Titan Boss (Shield Plates -> Enraged Laser Telegraph -> Core Exposed!)
            if (CurrentLevelConfig.LevelType == LevelType.PhaseBoss && _initialWaveSpawned)
            {
                var boss = _balls.Find(b => b.Radius > 0.75f);
                if (boss != null)
                {
                    float hpRatio = (float)boss.Hp / Mathf.Max(1, boss.MaxHp);
                    if (_phaseBossStage == 1 && hpRatio <= 0.65f)
                    {
                        _phaseBossStage = 2;
                        _arena.AddTrauma(0.55f);
                        _vfx.SpawnShockwave(new Vector3(boss.Pos.x, boss.Pos.y, 0f), 3.6f, CannonDatabase.Hex(0xFF2E55));
                        _vfx.SpawnFloatingText(new Vector3(0f, 8.6f, 0f), "PHASE 2: ENRAGED!", CannonDatabase.Hex(0xFF2E55), 5.4f);
                    }
                    else if (_phaseBossStage < 3 && hpRatio <= 0.30f)
                    {
                        _phaseBossStage = 3;
                        _arena.AddTrauma(0.75f);
                        foreach (var sp in _bossShieldPlates)
                        {
                            if (sp != null)
                            {
                                _vfx.SpawnBallShatter(sp.position, 0.45f, CannonDatabase.Hex(0x00E5FF), false, true);
                                Destroy(sp.gameObject);
                            }
                        }
                        _bossShieldPlates.Clear();
                        if (_bossWarnLaneObj != null) _bossWarnLaneObj.SetActive(false);
                        _vfx.SpawnFloatingText(new Vector3(0f, 8.6f, 0f), "CORE EXPOSED! 2x CRIT!", CannonDatabase.Hex(0xFFD700), 5.5f);
                    }

                    // Orbiting Shield Plates (Phase 1 & 2)
                    if (_bossShieldPlates.Count > 0)
                    {
                        _phaseBossShieldAngle += (_phaseBossStage == 2 ? 2.15f : 1.35f) * dt;
                        float orbitR = boss.Radius + 0.56f;
                        for (int i = 0; i < _bossShieldPlates.Count; i++)
                        {
                            if (_bossShieldPlates[i] == null) continue;
                            float a = _phaseBossShieldAngle + i * (Mathf.PI * 2f / _bossShieldPlates.Count);
                            _bossShieldPlates[i].position = new Vector3(boss.Pos.x + Mathf.Cos(a) * orbitR, boss.Pos.y + Mathf.Sin(a) * orbitR, 0f);
                            _bossShieldPlates[i].rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                        }
                    }

                    // Phase 2 Telegraphed Laser Meteor Strike
                    if (_phaseBossStage == 2 && _bossWarnLaneObj != null)
                    {
                        if (_bossLaserTelegraphTimer > 0f)
                        {
                            _bossLaserTelegraphTimer -= dt;
                            if (_bossLaserTelegraphTimer <= 0f)
                            {
                                _bossWarnLaneObj.SetActive(false);
                                _vfx.SpawnShockwave(new Vector3(_bossLaserLaneX, 2.2f, 0f), 2.4f, CannonDatabase.Hex(0xFF2E55));
                                SpawnSingleBall(_bossLaserLaneX, 10.6f, 0.34f, Mathf.Max(2, ScaledHp(0.14f)),
                                    0f, -6.2f, CannonDatabase.Hex(0xFF2E55), 0, false, false, 0f, -1, false, BallArchetype.SpikedBomb);
                            }
                        }
                        else
                        {
                            _bossLaserCooldown -= dt;
                            if (_bossLaserCooldown <= 0f)
                            {
                                _bossLaserCooldown = 4.2f;
                                _bossLaserTelegraphTimer = 1.25f;
                                _bossLaserLaneX = Mathf.Clamp(_cannonX, -3.5f, 3.5f);
                                _bossWarnLaneObj.transform.position = new Vector3(_bossLaserLaneX, 5.5f, 0.1f);
                                _bossWarnLaneObj.SetActive(true);
                                _vfx.SpawnFloatingText(new Vector3(_bossLaserLaneX, 6.2f, 0f), "DODGE!", CannonDatabase.Hex(0xFF2E55), 4.2f);
                            }
                        }
                    }
                }
            }

            // 4. Mid-Run Gold Treasure Comet (around 38% progress on normal/action levels)
            if (!_goldCometSpawned && _initialWaveSpawned && _gameTime > 4.5f && LevelProgress >= 0.35f && LevelProgress <= 0.72f
                && CurrentLevelConfig.LevelType != LevelType.CrystalPyramid && CurrentLevelConfig.LevelType != LevelType.PinataBonus)
            {
                SpawnGoldComet();
            }
        }

        private void UpdateBullets(float dt)
        {
            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var b = _bullets[i];
                b.Pos += b.Vel * dt;

                // Ricochet Walls perk!
                if (b.RicochetsLeft > 0)
                {
                    if (b.Pos.x < -Arena3DEnvironment.ArenaHalfWidth + 0.15f && b.Vel.x < 0f)
                    {
                        b.Pos.x = -Arena3DEnvironment.ArenaHalfWidth + 0.15f;
                        b.Vel.x = -b.Vel.x;
                        b.RicochetsLeft--;
                        _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), CannonDatabase.Hex(0x38BDF8), false);
                    }
                    else if (b.Pos.x > Arena3DEnvironment.ArenaHalfWidth - 0.15f && b.Vel.x > 0f)
                    {
                        b.Pos.x = Arena3DEnvironment.ArenaHalfWidth - 0.15f;
                        b.Vel.x = -b.Vel.x;
                        b.RicochetsLeft--;
                        _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), CannonDatabase.Hex(0x38BDF8), false);
                    }
                }

                b.Transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);

                // Floating x2 / x3 Multiplier Gates!
                if (!b.HasMultiplied && _multGates.Count > 0 && _bullets.Count < 105)
                {
                    for (int mi = 0; mi < _multGates.Count; mi++)
                    {
                        var mg = _multGates[mi];
                        if (Mathf.Abs(b.Pos.x - mg.Pos.x) <= mg.HalfWidth &&
                            Mathf.Abs(b.Pos.y - mg.Pos.y) <= mg.HalfHeight)
                        {
                            b.HasMultiplied = true;
                            int extra = mg.Multiplier - 1;
                            for (int e = 0; e < extra; e++)
                            {
                                float spread = (e == 0 ? 1f : -1f) * (2.6f + e * 0.8f);
                                SpawnBullet(b.Pos + new Vector2(spread * 0.08f, 0.12f), new Vector2(b.Vel.x + spread, b.Vel.y), alreadyMultiplied: true);
                            }
                            _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), mg.Multiplier >= 3 ? CannonDatabase.Hex(0xFBBF24) : CannonDatabase.Hex(0x00F5D4), false);
                            break;
                        }
                    }
                }

                // Wormhole Portal Entry -> Top Orange Exit!
                if (_portalsActive && !b.HasTeleported && Vector2.Distance(b.Pos, _portalInPos) <= 0.72f)
                {
                    b.HasTeleported = true;
                    b.Pos = _portalOutPos + new Vector2(UnityEngine.Random.Range(-0.25f, 0.25f), -0.35f);
                    b.Vel = new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), -Mathf.Abs(b.Vel.y) * 0.85f);
                    b.Transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    _vfx.SpawnHitSparks(new Vector3(_portalOutPos.x, _portalOutPos.y, 0f), CannonDatabase.Hex(0xFF6B00), false);
                }

                // Pinball Neon Bumpers ricochet!
                for (int bmi = 0; bmi < _bumpers.Count; bmi++)
                {
                    var bm = _bumpers[bmi];
                    Vector2 delta = b.Pos - bm.Pos;
                    if (delta.sqrMagnitude <= (bm.Radius + BulletRadius) * (bm.Radius + BulletRadius))
                    {
                        Vector2 n = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.up;
                        b.Vel = Vector2.Reflect(b.Vel, n);
                        b.Pos = bm.Pos + n * (bm.Radius + BulletRadius + 0.05f);
                        _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), CannonDatabase.Hex(0xE879F9), false);
                    }
                }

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

                // PhaseBoss Orbiting Shield Plates
                if (!blockedByGate && _bossShieldPlates.Count > 0)
                {
                    for (int pi = 0; pi < _bossShieldPlates.Count; pi++)
                    {
                        var sp = _bossShieldPlates[pi];
                        if (sp == null) continue;
                        if (Vector2.Distance(b.Pos, new Vector2(sp.position.x, sp.position.y)) <= 0.56f)
                        {
                            blockedByGate = true;
                            _vfx.SpawnHitSparks(new Vector3(b.Pos.x, b.Pos.y, 0f), CannonDatabase.Hex(0x00E5FF), false);
                            break;
                        }
                    }
                }

                if (blockedByGate || b.Pos.y > Arena3DEnvironment.TopY + 1.5f || b.Pos.y < -0.5f || Mathf.Abs(b.Pos.x) > Arena3DEnvironment.ArenaHalfWidth + 1.5f)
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

            float freezeMult = (ActivePowerUp == PowerUpType.Freeze || _globalCryoTimer > 0f) ? 0.3f : 1f;
            float effDt = dt * CurrentLevelConfig.SpeedMultiplier * freezeMult;
            var type = CurrentLevelConfig.LevelType;

            if (type == LevelType.CrystalPyramid && _balls.Count > 0)
            {
                _pyramidTimer -= dt;
                if (_pyramidTimer <= 0f)
                {
                    for (int i = _balls.Count - 1; i >= 0; i--)
                    {
                        var cb = _balls[i];
                        _vfx.SpawnBallShatter(new Vector3(cb.Pos.x, cb.Pos.y, 0f), cb.Radius, cb.Color, false, true);
                        SpawnCoin(cb.Pos);
                        if (cb.View != null) Destroy(cb.View.gameObject);
                        _balls.RemoveAt(i);
                    }
                    return;
                }
            }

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
            var cometsToDespawn = new List<BallEntity>();

            foreach (var b in _balls)
            {
                if (b.TetrisRow == -99) continue; // Boss Spawner stays anchored at top

                if (b.BarrelKind == 4) // Crystal Pyramid shimmering hover
                {
                    float sway = Mathf.Sin(_gameTime * 2.1f + b.Id * 0.4f) * 0.04f;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y + sway, 0f);
                    continue;
                }

                if (b.BarrelKind == 5) // Gold Treasure Comet horizontal zip!
                {
                    b.Pos.x += b.Vel.x * dt;
                    b.Pos.y = 8.6f + Mathf.Sin(_gameTime * 5.2f) * 0.35f;
                    b.View.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
                    if (Mathf.Abs(b.Pos.x) > Arena3DEnvironment.ArenaHalfWidth + 1.2f) cometsToDespawn.Add(b);
                    continue;
                }

                if (b.SlowTimer > 0f) b.SlowTimer = Mathf.Max(0f, b.SlowTimer - dt);
                float ballDt = b.SlowTimer > 0f ? effDt * 0.58f : effDt;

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

                b.Vel.y -= Gravity * gravMult * ballDt;
                if (b.Vel.y < -MaxFallSpeed) b.Vel.y = -MaxFallSpeed;
                b.Pos += b.Vel * ballDt;

                // Neon Bumper bounce for balls
                for (int bmi = 0; bmi < _bumpers.Count; bmi++)
                {
                    var bm = _bumpers[bmi];
                    Vector2 delta = b.Pos - bm.Pos;
                    float minD = b.Radius + bm.Radius;
                    if (delta.sqrMagnitude < minD * minD && delta.sqrMagnitude > 0.0001f)
                    {
                        Vector2 n = delta.normalized;
                        b.Pos = bm.Pos + n * (minD + 0.04f);
                        b.Vel = Vector2.Reflect(b.Vel, n) * 1.04f;
                        b.Vel.x = Mathf.Clamp(b.Vel.x, -6.5f, 6.5f);
                        b.View.TriggerBounceSquash();
                    }
                }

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

            // Despawn escaped Gold Comets cleanly
            foreach (var gc in cometsToDespawn)
            {
                if (gc.View != null) Destroy(gc.View.gameObject);
                _balls.Remove(gc);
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
                    if (CurrentLevelConfig.LevelType == LevelType.PhaseBoss && _phaseBossStage == 3 && ball.Radius > 0.75f)
                        dmg *= 2;
                    if (_activePerks.Contains(MidRunPerk.FrostRounds))
                        ball.SlowTimer = 2.4f;
                    if (ball.ArmorHp > 0)
                    {
                        int abs = Mathf.Min(dmg, ball.ArmorHp);
                        ball.ArmorHp -= abs;
                        dmg -= abs;
                    }
                    ball.Hp -= dmg;
                    Score++;
                    ball.View.UpdateStats(ball.Hp, ball.ArmorHp);

                    // Lightning Chain perk: arc electric damage to nearest other ball!
                    if (_activePerks.Contains(MidRunPerk.LightningChain) && _balls.Count > 1)
                    {
                        BallEntity nearest = null;
                        float bestD = 3.8f;
                        for (int li = 0; li < _balls.Count; li++)
                        {
                            var cand = _balls[li];
                            if (cand == ball || cand.Hp <= 0 || removedBalls.Contains(cand)) continue;
                            float d = Vector2.Distance(cand.Pos, ball.Pos);
                            if (d < bestD) { bestD = d; nearest = cand; }
                        }
                        if (nearest != null)
                        {
                            nearest.Hp -= Mathf.Max(1, _effectiveDamage);
                            nearest.View.UpdateStats(nearest.Hp, nearest.ArmorHp);
                            nearest.View.TriggerHitFlash();
                            _vfx.SpawnHitSparks(new Vector3(nearest.Pos.x, nearest.Pos.y, 0f), CannonDatabase.Hex(0x00F5D4), false);
                            if (nearest.Hp <= 0)
                            {
                                removedBalls.Add(nearest);
                                HandleBallDestroyed(nearest, newChildren);
                                Destroy(nearest.View.gameObject);
                                _balls.Remove(nearest);
                            }
                        }
                    }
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

            // Explosive cannon OR ExplosiveShells perk AOE splash
            if (ActiveCannonSpec.HasExplosive || _activePerks.Contains(MidRunPerk.ExplosiveShells))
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

            // Elemental Chain Barrels (TNT, Cryo, Tesla) & Gold Treasure Comet!
            if (ball.BarrelKind == 1) // Red TNT Barrel
            {
                _arena.AddTrauma(0.62f);
                _vfx.SpawnShockwave(new Vector3(ball.Pos.x, ball.Pos.y, 0f), 3.6f, CannonDatabase.Hex(0xFF4500));
                _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + 0.8f, 0f), "TNT BOOM!", CannonDatabase.Hex(0xFF4500), 5.2f);
                int tntDmg = Mathf.Max(10, ScaledHp(0.65f));
                foreach (var other in _balls)
                {
                    if (other == ball || other.Hp <= 0) continue;
                    if (Vector2.Distance(other.Pos, ball.Pos) <= 3.6f + other.Radius)
                    {
                        other.Hp -= (other.BarrelKind > 0 ? other.Hp : tntDmg);
                        other.View.UpdateStats(other.Hp, other.ArmorHp);
                        other.View.TriggerHitFlash();
                    }
                }
            }
            else if (ball.BarrelKind == 2) // Cyan Cryo Canister
            {
                _globalCryoTimer = 3.5f;
                _vfx.SpawnShockwave(new Vector3(ball.Pos.x, ball.Pos.y, 0f), 4.2f, CannonDatabase.Hex(0x38BDF8));
                _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + 0.8f, 0f), "CRYO FREEZE!", CannonDatabase.Hex(0x38BDF8), 5.0f);
            }
            else if (ball.BarrelKind == 3) // Yellow Tesla Arc Orb
            {
                _vfx.SpawnShockwave(new Vector3(ball.Pos.x, ball.Pos.y, 0f), 3.2f, CannonDatabase.Hex(0xFACC15));
                _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + 0.8f, 0f), "TESLA ZAP!", CannonDatabase.Hex(0xFACC15), 5.0f);
                int zapped = 0;
                int zapDmg = Mathf.Max(8, ScaledHp(0.55f));
                foreach (var other in _balls)
                {
                    if (other == ball || other.Hp <= 0) continue;
                    other.Hp -= zapDmg;
                    other.View.UpdateStats(other.Hp, other.ArmorHp);
                    other.View.TriggerHitFlash();
                    _vfx.SpawnHitSparks(new Vector3(other.Pos.x, other.Pos.y, 0f), CannonDatabase.Hex(0x00F5D4), true);
                    if (++zapped >= 3) break;
                }
            }
            else if (ball.BarrelKind == 5) // Gold Treasure Comet Jackpot!
            {
                HasShield = true;
                _cannon.SetShieldActive(true);
                _vfx.SpawnShockwave(new Vector3(ball.Pos.x, ball.Pos.y, 0f), 3.4f, CannonDatabase.Hex(0xFFD700));
                _vfx.SpawnFloatingText(new Vector3(ball.Pos.x, ball.Pos.y + 0.9f, 0f), "COMET JACKPOT! +SHIELD", CannonDatabase.Hex(0xFFD700), 5.4f);
                for (int c = 0; c < 12; c++) SpawnCoin(ball.Pos);
                return;
            }

            // Coins on final shatter, boss, Crystal Pyramid, or Piñata jackpot
            bool canSplit = !ball.IsPinata && !ball.IsBombBall && ball.BarrelKind == 0 && ball.BlockWidth <= 0.01f && ball.Radius > _minSplitRadius * 1.45f;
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
                    SaveManager.AddPowerUpUsed();
                    CheckCannonUnlocks();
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
                if (b.BarrelKind == 4 || b.BarrelKind == 5) continue; // Bonus crystal / Gold comet never hurt player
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
            SaveManager.AddBallsBlasted(_ballsDestroyed);
            SaveManager.RecordCombo(_maxComboReached);
            CheckCannonUnlocks();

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
            SaveManager.AddBallsBlasted(_ballsDestroyed);
            SaveManager.RecordCombo(_maxComboReached);
            if (CurrentLevelConfig.IsBoss) SaveManager.AddBossDefeated();
            if (CurrentLevelConfig.LevelNumber % 5 == 0)
            {
                int chNum = CurrentLevelConfig.LevelNumber / 5;
                int bonusCoins = 50 * chNum;
                CoinsCollected += bonusCoins;
                SaveManager.AddCoins(bonusCoins);
                SaveManager.AddStars(2);
                stars += 2;
                _vfx?.SpawnFloatingText(new Vector3(0f, 8.8f, 0f), $"CHAPTER {chNum} COMPLETE! +{bonusCoins} COINS!", CannonDatabase.Hex(0xFFD700), 5.4f);
            }
            if (CurrentLevelConfig.LevelNumber >= SaveManager.CurrentLevel)
                SaveManager.CurrentLevel = CurrentLevelConfig.LevelNumber + 1;
            CheckCannonUnlocks();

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
