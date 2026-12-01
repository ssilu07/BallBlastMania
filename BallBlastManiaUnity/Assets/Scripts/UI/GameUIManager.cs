using System;
using System.Collections.Generic;
using BallBlastMania.Core;
using BallBlastMania.Data;
using BallBlastMania.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BallBlastMania.UI
{
    /// <summary>
    /// Viral-grade Glossy 3D Arcade UI (uGUI + TextMeshPro + Procedural 9-Sliced Glossy Bevel Sprites
    /// + Tactile Spring Hover/Press/Pulse Micro-Interactions) for BallBlastMania 3D.
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        private GameManager _game;
        private Arena3DEnvironment _arena;

        private Canvas _canvas;
        private RectTransform _root;

        // Reusable procedural sprites
        private Sprite _glassDark;
        private Sprite _glassCyan;
        private Sprite _glassGold;
        private Sprite _glassCoral;
        private Sprite _pillDark;
        private Sprite _pillCyan;
        private Sprite _pillGold;
        private Sprite _btnGreen;
        private Sprite _btnCyan;
        private Sprite _btnGold;
        private Sprite _btnCoral;
        private Sprite _btnSlate;
        private Sprite _btnPurple;

        // Screen roots
        private GameObject _menuPanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _cannonsPanel;
        private GameObject _levelsPanel;
        private GameObject _settingsPanel;
        private GameObject _levelCompletePanel;
        private GameObject _gameOverPanel;

        // Menu refs
        private TextMeshProUGUI _menuStarsText;
        private TextMeshProUGUI _menuCoinsText;
        private TextMeshProUGUI _menuPlayLabel;
        private TextMeshProUGUI _menuPlaySubLabel;
        private TextMeshProUGUI _menuCannonBadge;
        private Button _dailyRewardBtn;
        private TextMeshProUGUI _dailyRewardLabel;

        // HUD refs
        private TextMeshProUGUI _hudLevelText;
        private TextMeshProUGUI _hudScoreText;
        private TextMeshProUGUI _hudCoinsText;
        private TextMeshProUGUI _hudComboText;
        private Image _hudProgressFill;
        private GameObject _hudPowerUpBar;
        private Image _hudPowerUpFill;
        private TextMeshProUGUI _hudPowerUpLabel;
        private GameObject _hudBossBar;
        private Image _hudBossFill;
        private int _lastDisplayedScore;
        private float _scorePunch;
        private int _lastComboMult = 1;
        private float _comboPunch;

        // Cannons Hangar refs
        private CannonType _previewCannon;
        private TextMeshProUGUI _hangarTitle;
        private TextMeshProUGUI _hangarBonus;
        private TextMeshProUGUI _hangarCoins;
        private TextMeshProUGUI _hangarStars;
        private Button _hangarActionBtn;
        private TextMeshProUGUI _hangarActionText;
        private readonly Dictionary<UpgradeCategory, (TextMeshProUGUI stat, TextMeshProUGUI lvl, TextMeshProUGUI cost, Image fill, Button btn)> _upgRows = new();

        // Levels refs
        private Transform _levelsGridContent;

        // Settings refs
        private TextMeshProUGUI _soundToggleLabel;
        private TextMeshProUGUI _vibToggleLabel;
        private TextMeshProUGUI _themeLabel;

        // Result refs
        private TextMeshProUGUI _lcTitle;
        private TextMeshProUGUI _lcStars;
        private TextMeshProUGUI _lcScoreVal;
        private TextMeshProUGUI _lcCoinsVal;
        private TextMeshProUGUI _lcComboVal;
        private TextMeshProUGUI _lcAccVal;
        private int _lastCompletedLevel;

        private TextMeshProUGUI _goTitle;
        private TextMeshProUGUI _goScoreVal;
        private TextMeshProUGUI _goCoinsVal;
        private TextMeshProUGUI _goComboVal;
        private TextMeshProUGUI _goAccVal;
        private int _lastFailedLevel;

        // Palette
        private static readonly Color AccentCyan   = new(0.05f, 0.86f, 1.00f, 1f);
        private static readonly Color AccentGold   = new(1.00f, 0.82f, 0.16f, 1f);
        private static readonly Color AccentCoral  = new(1.00f, 0.32f, 0.40f, 1f);
        private static readonly Color AccentGreen  = new(0.16f, 0.92f, 0.52f, 1f);
        private static readonly Color TextMuted    = new(0.72f, 0.80f, 0.92f, 1f);
        private static readonly Color DarkInk      = new(0.05f, 0.08f, 0.15f, 1f);

        public void Initialize(GameManager game, Arena3DEnvironment arena)
        {
            _game = game;
            _arena = arena;

            BuildSpriteLibrary();
            EnsureEventSystem();
            BuildCanvas();
            BuildMainMenu();
            BuildHud();
            BuildPauseOverlay();
            BuildCannonsHangar();
            BuildLevelSelect();
            BuildSettings();
            BuildLevelComplete();
            BuildGameOver();

            _game.OnScreenStateChanged += HandleScreenChanged;
            _game.OnLevelCompleted += HandleLevelComplete;
            _game.OnGameOverEvent += HandleGameOver;

            HandleScreenChanged(AppScreenState.MainMenu);
        }

        private void BuildSpriteLibrary()
        {
            _glassDark  = ArcadeUISprites.GetGlassCard("GlassDark",  new Color(0.09f, 0.13f, 0.25f, 0.92f), new Color(0.04f, 0.06f, 0.14f, 0.95f), new Color(0.45f, 0.72f, 1f, 0.35f));
            _glassCyan  = ArcadeUISprites.GetGlassCard("GlassCyan",  new Color(0.07f, 0.17f, 0.30f, 0.92f), new Color(0.04f, 0.09f, 0.18f, 0.95f), new Color(0.05f, 0.86f, 1f, 0.72f));
            _glassGold  = ArcadeUISprites.GetGlassCard("GlassGold",  new Color(0.20f, 0.16f, 0.07f, 0.92f), new Color(0.10f, 0.08f, 0.04f, 0.95f), new Color(1.00f, 0.82f, 0.16f, 0.75f));
            _glassCoral = ArcadeUISprites.GetGlassCard("GlassCoral", new Color(0.28f, 0.08f, 0.14f, 0.94f), new Color(0.14f, 0.04f, 0.08f, 0.96f), new Color(1.00f, 0.36f, 0.44f, 0.78f));

            _pillDark   = ArcadeUISprites.GetPill("PillDark", new Color(0.10f, 0.15f, 0.28f, 0.88f), new Color(0.05f, 0.08f, 0.16f, 0.92f), new Color(1f, 1f, 1f, 0.22f));
            _pillCyan   = ArcadeUISprites.GetPill("PillCyan", new Color(0.04f, 0.65f, 0.92f, 0.95f), new Color(0.02f, 0.38f, 0.72f, 0.98f), new Color(0.55f, 0.95f, 1f, 0.85f));
            _pillGold   = ArcadeUISprites.GetPill("PillGold", new Color(0.22f, 0.17f, 0.06f, 0.90f), new Color(0.12f, 0.09f, 0.03f, 0.94f), new Color(1.00f, 0.82f, 0.20f, 0.80f));

            _btnGreen   = ArcadeUISprites.GetGlossyButton("BtnGreen",  new Color(0.20f, 0.95f, 0.56f), new Color(0.05f, 0.68f, 0.36f), new Color(0.02f, 0.42f, 0.22f), new Color(0.75f, 1f, 0.85f));
            _btnCyan    = ArcadeUISprites.GetGlossyButton("BtnCyan",   new Color(0.16f, 0.86f, 1.00f), new Color(0.02f, 0.54f, 0.88f), new Color(0.01f, 0.32f, 0.58f), new Color(0.70f, 0.96f, 1f));
            _btnGold    = ArcadeUISprites.GetGlossyButton("BtnGold",   new Color(1.00f, 0.88f, 0.26f), new Color(0.92f, 0.58f, 0.04f), new Color(0.62f, 0.34f, 0.01f), new Color(1f, 0.96f, 0.72f));
            _btnCoral   = ArcadeUISprites.GetGlossyButton("BtnCoral",  new Color(1.00f, 0.42f, 0.46f), new Color(0.84f, 0.16f, 0.26f), new Color(0.54f, 0.08f, 0.14f), new Color(1f, 0.78f, 0.80f));
            _btnSlate   = ArcadeUISprites.GetGlossyButton("BtnSlate",  new Color(0.20f, 0.27f, 0.42f), new Color(0.11f, 0.16f, 0.28f), new Color(0.06f, 0.09f, 0.17f), new Color(0.55f, 0.70f, 0.95f));
            _btnPurple  = ArcadeUISprites.GetGlossyButton("BtnPurple", new Color(0.62f, 0.38f, 1.00f), new Color(0.38f, 0.18f, 0.82f), new Color(0.22f, 0.08f, 0.52f), new Color(0.86f, 0.76f, 1f));
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvas()
        {
            var go = new GameObject("MainUICanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f;

            go.AddComponent<GraphicRaycaster>();
            _root = go.GetComponent<RectTransform>();
        }

        // =========================================================================
        // 1. MAIN MENU (Sleek Floating Currency Pills, Layered Hero Title, Pulsing Play CTA, Glass Dock)
        // =========================================================================
        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _root, Color.clear);

            // Top Floating Star Chip (Left) & Coin Chip (Right)
            var starChip = CreateSpriteCard("StarChip", _menuPanel.transform, _pillGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-310f, -86f), new Vector2(300f, 84f));
            _menuStarsText = CreateOutlinedText("StarsVal", starChip.transform, "★  0", 38, AccentGold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(270f, 64f));

            var coinChip = CreateSpriteCard("CoinChip", _menuPanel.transform, _glassCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(310f, -86f), new Vector2(300f, 84f));
            _menuCoinsText = CreateOutlinedText("CoinsVal", coinChip.transform, "●  0", 38, AccentCyan, TextAlignmentOptions.Center, Vector2.zero, new Vector2(270f, 64f));

            // Hero Title Lockup
            CreateOutlinedText("TitleTop", _menuPanel.transform, "BALL BLAST", 96, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 650f), new Vector2(960f, 120f));
            var maniaPill = CreateSpriteCard("ManiaRibbon", _menuPanel.transform, _pillCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(460f, 74f));
            CreateOutlinedText("ManiaTxt", maniaPill.transform, "MANIA 3D", 44, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(420f, 60f));
            CreateOutlinedText("SubTag", _menuPanel.transform, "STONE BREAKER EDITION", 24, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 476f), new Vector2(560f, 40f));

            // Equipped Cannon Floating Pill (below the live rotating 3D cannon!)
            var eqPill = CreateSpriteCard("EquippedPill", _menuPanel.transform, _pillDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -245f), new Vector2(470f, 62f));
            _menuCannonBadge = CreateOutlinedText("CannonBadge", eqPill.transform, "CANNON: CLASSIC", 26, AccentGold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(440f, 46f));

            // Daily Gift Pill
            _dailyRewardBtn = CreateGlossyButton("DailyRewardBtn", _menuPanel.transform, _btnGold, "DAILY GIFT: +50 COINS", DarkInk, new Vector2(0f, -345f), new Vector2(540f, 86f), () =>
            {
                int reward = SaveManager.ClaimDailyReward();
                if (reward > 0) RefreshMenuData();
            }, out _dailyRewardLabel, 30, enablePulse: false);

            // Big Pulsing Glossy 3D Play CTA
            var playBtn = CreateGlossyButton("PlayBtn", _menuPanel.transform, _btnGreen, "▶  PLAY LEVEL 1", DarkInk, new Vector2(0f, -495f), new Vector2(760f, 154f), () =>
            {
                _game.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
            }, out _menuPlayLabel, 54, enablePulse: true);
            _menuPlayLabel.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            _menuPlaySubLabel = CreateOutlinedText("PlaySub", playBtn.transform, "EASY • ARCADE MODE", 24, new Color(0.05f, 0.22f, 0.12f), TextAlignmentOptions.Center, new Vector2(0f, -36f), new Vector2(560f, 36f));
            _menuPlaySubLabel.outlineWidth = 0f;

            // Floating Glass Bottom Navigation Dock
            var dock = CreateSpriteCard("BottomDock", _menuPanel.transform, _glassDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -695f), new Vector2(880f, 152f));

            CreateGlossyButton("LevelsBtn", dock.transform, _btnPurple, "LEVELS", Color.white, new Vector2(-276f, 4f), new Vector2(252f, 108f), () =>
            {
                RefreshLevelsGrid();
                _game.SetScreenState(AppScreenState.LevelSelect);
            }, out _, 30);

            CreateGlossyButton("CannonsBtn", dock.transform, _btnCyan, "CANNONS", DarkInk, new Vector2(0f, 4f), new Vector2(264f, 108f), () =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            }, out _, 30);

            CreateGlossyButton("SettingsBtn", dock.transform, _btnSlate, "SETTINGS", Color.white, new Vector2(276f, 4f), new Vector2(252f, 108f), () =>
            {
                RefreshSettings();
                _game.SetScreenState(AppScreenState.Settings);
            }, out _, 28);
        }

        // =========================================================================
        // 2. GAMEPLAY HUD (Floating Glass Pills, Punchy Animated Score, Glowing Progress & Boss Bar)
        // =========================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _root, Color.clear);

            // Top HUD Glass Tray
            var bar = CreateSpriteCard("HudTopBar", _hudPanel.transform, _glassDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(960f, 128f));

            CreateGlossyButton("PauseBtn", bar.transform, _btnSlate, "II", Color.white, new Vector2(-405f, 2f), new Vector2(96f, 88f), () => _game.TogglePause(), out _, 36);

            _hudLevelText = CreateOutlinedText("HudLevel", bar.transform, "LVL 1 • EASY • ARCADE", 26, AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, 34f), new Vector2(560f, 40f));
            _hudScoreText = CreateOutlinedText("HudScore", bar.transform, "0", 54, Color.white, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(460f, 64f));

            var coinBadge = CreateSpriteCard("HudCoinPill", bar.transform, _pillGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 2f), new Vector2(180f, 68f));
            _hudCoinsText = CreateOutlinedText("HudCoins", coinBadge.transform, "● 0", 32, AccentGold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(160f, 52f));

            // Glowing Progress Bar
            var progBg = CreateSpriteCard("ProgressBg", _hudPanel.transform, _pillDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(860f, 26f));
            _hudProgressFill = CreateFillBar("ProgressFill", progBg.transform, AccentCyan);

            // Boss HP Bar
            _hudBossBar = CreateSpriteCard("BossBarBg", _hudPanel.transform, _glassCoral, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(760f, 44f));
            _hudBossFill = CreateFillBar("BossFill", _hudBossBar.transform, AccentCoral);
            CreateOutlinedText("BossLbl", _hudBossBar.transform, "LAVA BOSS HP", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(300f, 38f));
            _hudBossBar.SetActive(false);

            // Popping Combo Badge
            _hudComboText = CreateOutlinedText("HudCombo", _hudPanel.transform, "", 52, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 610f), new Vector2(560f, 76f));

            // Active PowerUp Pill
            _hudPowerUpBar = CreateSpriteCard("PowerUpBar", _hudPanel.transform, _pillDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -288f), new Vector2(540f, 48f));
            _hudPowerUpFill = CreateFillBar("PowerUpFill", _hudPowerUpBar.transform, AccentGreen);
            _hudPowerUpLabel = CreateOutlinedText("PowerUpLbl", _hudPowerUpBar.transform, "TRIPLE SHOT", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(420f, 40f));
            _hudPowerUpBar.SetActive(false);
        }

        // =========================================================================
        // 3. PAUSE OVERLAY
        // =========================================================================
        private void BuildPauseOverlay()
        {
            _pausePanel = CreatePanel("PausePanel", _root, new Color(0.02f, 0.04f, 0.10f, 0.80f));
            var card = CreateSpriteCard("PauseCard", _pausePanel.transform, _glassCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 680f));
            card.AddComponent<PanelPopIn>();
            CreateOutlinedText("PauseTitle", card.transform, "GAME PAUSED", 60, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 230f), new Vector2(640f, 86f));
            CreateGlossyButton("ResumeBtn", card.transform, _btnGreen, "▶  RESUME", DarkInk, new Vector2(0f, 75f), new Vector2(580f, 118f), () => _game.TogglePause(), out _, 42);
            CreateGlossyButton("RestartBtn", card.transform, _btnCyan, "RESTART LEVEL", DarkInk, new Vector2(0f, -70f), new Vector2(580f, 106f), () => _game.StartLevel(_game.CurrentLevelConfig.LevelNumber, SaveManager.SelectedCannon), out _, 36);
            CreateGlossyButton("MenuBtn", card.transform, _btnCoral, "MAIN MENU", Color.white, new Vector2(0f, -210f), new Vector2(580f, 104f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 36);
        }

        // =========================================================================
        // 4. CANNONS & UPGRADES HANGAR (Live 3D Cannon Showcase + Glossy Upgrade Progress Bars)
        // =========================================================================
        private void BuildCannonsHangar()
        {
            _cannonsPanel = CreatePanel("CannonsPanel", _root, Color.clear);

            var top = CreateSpriteCard("HangarTop", _cannonsPanel.transform, _glassDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(960f, 110f));
            CreateGlossyButton("BackBtn", top.transform, _btnSlate, "< BACK", Color.white, new Vector2(-360f, 2f), new Vector2(190f, 76f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            _hangarStars = CreateOutlinedText("HStars", top.transform, "★ 0", 34, AccentGold, TextAlignmentOptions.Center, new Vector2(30f, 0f), new Vector2(220f, 60f));
            _hangarCoins = CreateOutlinedText("HCoins", top.transform, "● 0", 34, AccentCyan, TextAlignmentOptions.Right, new Vector2(340f, 0f), new Vector2(240f, 60f));

            var selector = CreateSpriteCard("CannonSelector", _cannonsPanel.transform, _glassCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 470f), new Vector2(940f, 224f));
            CreateGlossyButton("PrevCannon", selector.transform, _btnSlate, "<", Color.white, new Vector2(-385f, 8f), new Vector2(104f, 104f), () => CycleCannon(-1), out _, 46);
            CreateGlossyButton("NextCannon", selector.transform, _btnSlate, ">", Color.white, new Vector2(385f, 8f), new Vector2(104f, 104f), () => CycleCannon(1), out _, 46);
            _hangarTitle = CreateOutlinedText("CannonName", selector.transform, "CLASSIC", 52, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 46f), new Vector2(620f, 72f));
            _hangarBonus = CreateOutlinedText("CannonBonus", selector.transform, "Balanced starter cannon", 27, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(680f, 70f));

            _hangarActionBtn = CreateGlossyButton("EquipUnlockBtn", _cannonsPanel.transform, _btnGreen, "EQUIPPED", DarkInk, new Vector2(0f, 280f), new Vector2(540f, 96f), OnCannonActionClicked, out _hangarActionText, 36);

            // Bottom Upgrades Glass Panel
            var upgPanel = CreateSpriteCard("UpgradesCard", _cannonsPanel.transform, _glassDark, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 345f), new Vector2(960f, 630f));
            CreateOutlinedText("UpgTitle", upgPanel.transform, "CANNON UPGRADES", 32, AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, 272f), new Vector2(600f, 48f));

            UpgradeCategory[] cats = { UpgradeCategory.Dps, UpgradeCategory.FireRate, UpgradeCategory.BulletStreams, UpgradeCategory.CritChance, UpgradeCategory.BulletSpeed };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                float y = 190f - i * 104f;
                var row = CreateSpriteCard($"Row_{cat}", upgPanel.transform, _pillDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 92f));
                CreateOutlinedText("Name", row.transform, CannonUpgrades.GetDisplayName(cat), 26, Color.white, TextAlignmentOptions.Left, new Vector2(-285f, 18f), new Vector2(280f, 36f));
                var stat = CreateOutlinedText("Stat", row.transform, "x1.0", 23, AccentCyan, TextAlignmentOptions.Left, new Vector2(-285f, -18f), new Vector2(280f, 32f));

                // Mini Upgrade Progress Bar + Level Label
                var lvl = CreateOutlinedText("Lvl", row.transform, "LV 0/10", 22, TextMuted, TextAlignmentOptions.Center, new Vector2(35f, 18f), new Vector2(220f, 32f));
                var barBg = CreateSpriteCard("UpgBarBg", row.transform, _glassDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(35f, -16f), new Vector2(230f, 22f));
                var fill = CreateFillBar("UpgFill", barBg.transform, AccentGreen);

                var btn = CreateGlossyButton("BuyBtn", row.transform, _btnGold, "● 15", DarkInk, new Vector2(310f, 2f), new Vector2(224f, 68f), () =>
                {
                    if (SaveManager.TryPurchaseUpgrade(_previewCannon, cat, out _))
                        RefreshHangar();
                }, out var costTxt, 28);

                _upgRows[cat] = (stat, lvl, costTxt, fill, btn);
            }
        }

        // =========================================================================
        // 5. LEVEL SELECT (Difficulty Color-Coded Cards + Stars)
        // =========================================================================
        private void BuildLevelSelect()
        {
            _levelsPanel = CreatePanel("LevelsPanel", _root, new Color(0.03f, 0.05f, 0.12f, 0.94f));
            var top = CreateSpriteCard("LevelsTop", _levelsPanel.transform, _glassDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(960f, 110f));
            CreateGlossyButton("BackBtn", top.transform, _btnSlate, "< BACK", Color.white, new Vector2(-360f, 2f), new Vector2(190f, 76f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateOutlinedText("LevelsTitle", top.transform, "SELECT LEVEL", 46, Color.white, TextAlignmentOptions.Center, new Vector2(60f, 0f), new Vector2(560f, 70f));

            var scrollGo = new GameObject("LevelsScroll");
            scrollGo.transform.SetParent(_levelsPanel.transform, false);
            var sRect = scrollGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0.5f);
            sRect.anchorMax = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = new Vector2(0f, -75f);
            sRect.sizeDelta = new Vector2(960f, 1520f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scrollGo.AddComponent<RectMask2D>();

            var content = new GameObject("Content");
            content.transform.SetParent(scrollGo.transform, false);
            var cRect = content.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.5f, 1f);
            cRect.anchorMax = new Vector2(0.5f, 1f);
            cRect.pivot = new Vector2(0.5f, 1f);
            cRect.sizeDelta = new Vector2(940f, 2200f);

            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(215f, 225f);
            grid.spacing = new Vector2(20f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(10, 10, 20, 40);

            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = cRect;
            _levelsGridContent = content.transform;
        }

        // =========================================================================
        // 6. SETTINGS
        // =========================================================================
        private void BuildSettings()
        {
            _settingsPanel = CreatePanel("SettingsPanel", _root, new Color(0.03f, 0.05f, 0.12f, 0.88f));
            var card = CreateSpriteCard("SettingsCard", _settingsPanel.transform, _glassCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 940f));
            card.AddComponent<PanelPopIn>();
            CreateOutlinedText("SetTitle", card.transform, "SETTINGS", 56, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 365f), new Vector2(600f, 80f));

            CreateGlossyButton("SoundBtn", card.transform, _btnSlate, "SOUND: ON", Color.white, new Vector2(0f, 205f), new Vector2(680f, 110f), () =>
            {
                SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
                RefreshSettings();
            }, out _soundToggleLabel, 34);

            CreateGlossyButton("VibBtn", card.transform, _btnSlate, "VIBRATION: ON", Color.white, new Vector2(0f, 65f), new Vector2(680f, 110f), () =>
            {
                SaveManager.VibrationEnabled = !SaveManager.VibrationEnabled;
                RefreshSettings();
            }, out _vibToggleLabel, 34);

            CreateGlossyButton("ThemeBtn", card.transform, _btnCyan, "3D THEME: SPACE DARK", DarkInk, new Vector2(0f, -75f), new Vector2(680f, 110f), () =>
            {
                var themes = (GameThemeId[])Enum.GetValues(typeof(GameThemeId));
                int next = ((int)SaveManager.SelectedTheme + 1) % themes.Length;
                SaveManager.SelectedTheme = themes[next];
                _arena.ApplyTheme(SaveManager.SelectedTheme);
                RefreshSettings();
            }, out _themeLabel, 32);

            CreateGlossyButton("ResetBtn", card.transform, _btnCoral, "RESET PROGRESS", Color.white, new Vector2(0f, -215f), new Vector2(680f, 98f), () =>
            {
                SaveManager.ResetAll();
                _arena.ApplyTheme(SaveManager.SelectedTheme);
                RefreshSettings();
                RefreshMenuData();
            }, out _, 30);

            CreateGlossyButton("CloseSetBtn", card.transform, _btnGreen, "DONE", DarkInk, new Vector2(0f, -360f), new Vector2(520f, 110f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 38);
        }

        // =========================================================================
        // 7. LEVEL COMPLETE & GAME OVER (2x2 Glossy Stat Tiles + Pop-In Animation)
        // =========================================================================
        private void BuildLevelComplete()
        {
            _levelCompletePanel = CreatePanel("LevelCompletePanel", _root, new Color(0.02f, 0.06f, 0.12f, 0.86f));
            var card = CreateSpriteCard("LCCard", _levelCompletePanel.transform, _glassCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _lcTitle = CreateOutlinedText("LCTitle", card.transform, "LEVEL CLEARED!", 56, AccentGreen, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(780f, 84f));
            _lcStars = CreateOutlinedText("LCStars", card.transform, "★ ★ ★", 98, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 275f), new Vector2(640f, 120f));

            _lcScoreVal = CreateStatTile(card.transform, "SCORE", "0", AccentCyan, new Vector2(-195f, 95f));
            _lcCoinsVal = CreateStatTile(card.transform, "COINS", "+0", AccentGold, new Vector2(195f, 95f));
            _lcComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", AccentGreen, new Vector2(-195f, -55f));
            _lcAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", Color.white, new Vector2(195f, -55f));

            CreateGlossyButton("NextLvlBtn", card.transform, _btnGreen, "NEXT LEVEL  ▶", DarkInk, new Vector2(0f, -245f), new Vector2(660f, 128f), () =>
            {
                _game.StartLevel(_lastCompletedLevel + 1, SaveManager.SelectedCannon);
            }, out _, 42, enablePulse: true);

            CreateGlossyButton("LCMenuBtn", card.transform, _btnSlate, "MAIN MENU", Color.white, new Vector2(0f, -395f), new Vector2(520f, 98f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 34);
        }

        private void BuildGameOver()
        {
            _gameOverPanel = CreatePanel("GameOverPanel", _root, new Color(0.08f, 0.02f, 0.05f, 0.86f));
            var card = CreateSpriteCard("GOCard", _gameOverPanel.transform, _glassCoral, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _goTitle = CreateOutlinedText("GOTitle", card.transform, "GAME OVER", 62, AccentCoral, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(760f, 88f));

            _goScoreVal = CreateStatTile(card.transform, "SCORE", "0", AccentCyan, new Vector2(-195f, 210f));
            _goCoinsVal = CreateStatTile(card.transform, "COINS SAVED", "+0", AccentGold, new Vector2(195f, 210f));
            _goComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", AccentGreen, new Vector2(-195f, 60f));
            _goAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", Color.white, new Vector2(195f, 60f));

            CreateGlossyButton("ReviveBtn", card.transform, _btnGold, "REVIVE + SHIELD", DarkInk, new Vector2(0f, -120f), new Vector2(660f, 118f), () =>
            {
                _game.RevivePlayer();
            }, out _, 38, enablePulse: true);

            CreateGlossyButton("RetryBtn", card.transform, _btnCyan, "RETRY LEVEL", DarkInk, new Vector2(0f, -260f), new Vector2(660f, 106f), () =>
            {
                _game.StartLevel(_lastFailedLevel, SaveManager.SelectedCannon);
            }, out _, 36);

            CreateGlossyButton("GOMenuBtn", card.transform, _btnSlate, "MAIN MENU", Color.white, new Vector2(0f, -395f), new Vector2(520f, 94f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 32);
        }

        private TextMeshProUGUI CreateStatTile(Transform parent, string label, string value, Color valueColor, Vector2 pos)
        {
            var tile = CreateSpriteCard($"Stat_{label}", parent, _glassDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(360f, 124f));
            CreateOutlinedText("Lbl", tile.transform, label, 22, TextMuted, TextAlignmentOptions.Center, new Vector2(0f, 30f), new Vector2(330f, 34f));
            return CreateOutlinedText("Val", tile.transform, value, 44, valueColor, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(330f, 56f));
        }

        // =========================================================================
        // 8. STATE & LIVE DATA HANDLERS
        // =========================================================================
        private void HandleScreenChanged(AppScreenState state)
        {
            _menuPanel.SetActive(state == AppScreenState.MainMenu);
            _hudPanel.SetActive(state == AppScreenState.Playing || state == AppScreenState.Paused);
            _pausePanel.SetActive(state == AppScreenState.Paused);
            _cannonsPanel.SetActive(state == AppScreenState.Cannons);
            _levelsPanel.SetActive(state == AppScreenState.LevelSelect);
            _settingsPanel.SetActive(state == AppScreenState.Settings);
            _levelCompletePanel.SetActive(state == AppScreenState.LevelComplete);
            _gameOverPanel.SetActive(state == AppScreenState.GameOver);

            if (state == AppScreenState.MainMenu) RefreshMenuData();
            if (state == AppScreenState.Playing) { _lastDisplayedScore = 0; _lastComboMult = 1; }
        }

        private void HandleLevelComplete(int level, int score, int stars, int coins, GameStats stats)
        {
            _lastCompletedLevel = level;
            _lcTitle.text = $"LEVEL {level} CLEARED!";
            _lcStars.text = stars switch { 3 => "★ ★ ★", 2 => "★ ★ ☆", _ => "★ ☆ ☆" };
            _lcScoreVal.text = score.ToString("N0");
            _lcCoinsVal.text = $"+{coins}";
            _lcComboVal.text = $"x{Mathf.Max(1, stats.MaxCombo)}";
            _lcAccVal.text = $"{stats.Accuracy}%";
        }

        private void HandleGameOver(int level, int score, int coins, GameStats stats)
        {
            _lastFailedLevel = level;
            _goTitle.text = $"LEVEL {level} FAILED";
            _goScoreVal.text = score.ToString("N0");
            _goCoinsVal.text = $"+{coins}";
            _goComboVal.text = $"x{Mathf.Max(1, stats.MaxCombo)}";
            _goAccVal.text = $"{stats.Accuracy}%";
        }

        private void RefreshMenuData()
        {
            int curLvl = SaveManager.CurrentLevel;
            var cfg = LevelDatabase.GetLevel(curLvl);
            var diff = LevelDatabase.GetDifficulty(curLvl);

            _menuStarsText.text = $"★  {SaveManager.TotalStars}";
            _menuCoinsText.text = $"●  {SaveManager.TotalCoins}";
            _menuPlayLabel.text = $"▶  PLAY LEVEL {curLvl}";
            _menuPlaySubLabel.text = $"{diff.Label().ToUpper()} • {LevelDatabase.GetLevelTypeBadge(cfg.LevelType)}";
            _menuCannonBadge.text = $"CANNON: {CannonDatabase.Get(SaveManager.SelectedCannon).DisplayName.ToUpper()}";

            int daily = SaveManager.GetDailyRewardAmount();
            _dailyRewardBtn.interactable = daily > 0;
            _dailyRewardLabel.text = daily > 0 ? $"DAILY GIFT: +{daily} COINS" : "DAILY GIFT CLAIMED ✓";
        }

        private void CycleCannon(int delta)
        {
            var all = CannonDatabase.AllCannons;
            int idx = Array.IndexOf(all, _previewCannon);
            idx = (idx + delta + all.Length) % all.Length;
            _previewCannon = all[idx];
            RefreshHangar();
        }

        private void OnCannonActionClicked()
        {
            if (SaveManager.IsCannonUnlocked(_previewCannon))
                SaveManager.SelectedCannon = _previewCannon;
            else if (SaveManager.UnlockCannon(_previewCannon))
                SaveManager.SelectedCannon = _previewCannon;
            RefreshHangar();
        }

        private void RefreshHangar()
        {
            var spec = CannonDatabase.Get(_previewCannon);
            _game.PreviewCannonSkin(_previewCannon);

            _hangarTitle.text = spec.DisplayName.ToUpper();
            _hangarBonus.text = spec.BonusDescription;
            _hangarStars.text = $"★ {SaveManager.TotalStars}";
            _hangarCoins.text = $"● {SaveManager.TotalCoins}";

            bool unlocked = SaveManager.IsCannonUnlocked(_previewCannon);
            bool equipped = SaveManager.SelectedCannon == _previewCannon;

            if (equipped) { _hangarActionText.text = "EQUIPPED ✓"; _hangarActionBtn.interactable = false; }
            else if (unlocked) { _hangarActionText.text = "EQUIP CANNON"; _hangarActionBtn.interactable = true; }
            else { _hangarActionText.text = $"UNLOCK (★ {spec.StarCost})"; _hangarActionBtn.interactable = SaveManager.TotalStars >= spec.StarCost; }

            var upg = SaveManager.GetCannonUpgrades(_previewCannon);
            foreach (var kvp in _upgRows)
            {
                var cat = kvp.Key;
                int lv = upg.GetLevelFor(cat);
                int max = CannonUpgrades.GetMaxLevel(cat);
                int? cost = CannonUpgrades.GetCost(cat, lv);

                kvp.Value.stat.text = upg.GetStatText(cat);
                kvp.Value.lvl.text = $"LV {lv}/{max}";
                kvp.Value.fill.fillAmount = (float)lv / Mathf.Max(1, max);
                if (cost.HasValue)
                {
                    kvp.Value.cost.text = $"● {cost.Value}";
                    kvp.Value.btn.interactable = unlocked && SaveManager.TotalCoins >= cost.Value;
                }
                else
                {
                    kvp.Value.cost.text = "MAX";
                    kvp.Value.btn.interactable = false;
                }
            }
        }

        private void RefreshLevelsGrid()
        {
            for (int i = _levelsGridContent.childCount - 1; i >= 0; i--)
                Destroy(_levelsGridContent.GetChild(i).gameObject);

            int maxUnlocked = SaveManager.CurrentLevel;
            int totalShown = Mathf.Max(40, maxUnlocked + 8);

            for (int lvl = 1; lvl <= totalShown; lvl++)
            {
                int captured = lvl;
                var cfg = LevelDatabase.GetLevel(lvl);
                var diff = LevelDatabase.GetDifficulty(lvl);
                bool unlocked = lvl <= maxUnlocked;
                int stars = SaveManager.GetLevelStars(lvl);

                Sprite cardSprite = !unlocked ? _glassDark
                    : (cfg.IsBoss ? _glassCoral : (diff == Difficulty.Easy ? _glassCyan : (diff == Difficulty.Medium ? _glassGold : _glassCoral)));

                var btnGo = new GameObject($"Lvl_{lvl}");
                btnGo.transform.SetParent(_levelsGridContent, false);
                var img = btnGo.AddComponent<Image>();
                img.sprite = cardSprite;
                img.type = Image.Type.Sliced;
                img.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.7f);

                var btn = btnGo.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game.StartLevel(captured, SaveManager.SelectedCannon));
                if (unlocked) btnGo.AddComponent<ArcadeButtonAnimator>();

                CreateOutlinedText("Num", btnGo.transform, unlocked ? lvl.ToString() : $"L{lvl}", 52, unlocked ? Color.white : TextMuted, TextAlignmentOptions.Center, new Vector2(0f, 36f), new Vector2(180f, 64f));
                CreateOutlinedText("Badge", btnGo.transform, LevelDatabase.GetLevelTypeBadge(cfg.LevelType), 18, cfg.IsBoss ? AccentGold : AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(195f, 32f));
                string starStr = stars switch { 3 => "★★★", 2 => "★★☆", 1 => "★☆☆", _ => unlocked ? "☆☆☆" : "LOCKED" };
                CreateOutlinedText("Stars", btnGo.transform, starStr, 26, stars > 0 ? AccentGold : TextMuted, TextAlignmentOptions.Center, new Vector2(0f, -68f), new Vector2(190f, 38f));
            }
        }

        private void RefreshSettings()
        {
            _soundToggleLabel.text = $"SOUND: {(SaveManager.SoundEnabled ? "ON" : "OFF")}";
            _vibToggleLabel.text = $"VIBRATION: {(SaveManager.VibrationEnabled ? "ON" : "OFF")}";
            _themeLabel.text = $"3D THEME: {SaveManager.SelectedTheme.ToString().ToUpper()}";
        }

        private void Update()
        {
            if (_game == null || _game.ScreenState != AppScreenState.Playing) return;

            float dt = Time.deltaTime;
            var cfg = _game.CurrentLevelConfig;
            string diffTag = _game.CurrentDifficulty.Label().ToUpper();
            _hudLevelText.text = $"LVL {cfg.LevelNumber} • {diffTag} • {LevelDatabase.GetLevelTypeBadge(cfg.LevelType)}";

            if (_game.Score != _lastDisplayedScore)
            {
                _lastDisplayedScore = _game.Score;
                _hudScoreText.text = _game.Score.ToString("N0");
                _scorePunch = 0.24f;
            }
            if (_scorePunch > 0.001f)
            {
                _scorePunch = Mathf.Lerp(_scorePunch, 0f, 14f * dt);
                _hudScoreText.transform.localScale = Vector3.one * (1f + _scorePunch);
            }

            _hudCoinsText.text = $"● {_game.CoinsCollected}";
            _hudProgressFill.fillAmount = Mathf.Lerp(_hudProgressFill.fillAmount, _game.LevelProgress, 10f * dt);

            int mult = _game.ComboMultiplier;
            if (mult != _lastComboMult)
            {
                _lastComboMult = mult;
                if (mult > 1) _comboPunch = 0.35f;
            }
            if (mult > 1)
            {
                _hudComboText.text = mult >= 5 ? $"x{mult} FEVER!!" : $"x{mult} COMBO!";
                _hudComboText.color = mult >= 5 ? AccentCoral : (mult >= 3 ? AccentGold : AccentCyan);
                _comboPunch = Mathf.Lerp(_comboPunch, 0f, 12f * dt);
                _hudComboText.transform.localScale = Vector3.one * (1f + _comboPunch);
            }
            else
            {
                _hudComboText.text = "";
            }

            _hudBossBar.SetActive(_game.HasActiveBoss);
            if (_game.HasActiveBoss) _hudBossFill.fillAmount = Mathf.Lerp(_hudBossFill.fillAmount, _game.BossHpRatio, 12f * dt);

            if (_game.ActivePowerUp.HasValue)
            {
                var spec = CannonDatabase.GetPowerUp(_game.ActivePowerUp.Value);
                _hudPowerUpBar.SetActive(true);
                _hudPowerUpFill.color = spec.Color;
                _hudPowerUpFill.fillAmount = _game.PowerUpMaxTimer > 0f ? _game.PowerUpTimer / _game.PowerUpMaxTimer : 0f;
                _hudPowerUpLabel.text = $"{spec.Label} ({_game.PowerUpTimer:0.0}s)";
            }
            else
            {
                _hudPowerUpBar.SetActive(false);
            }
        }

        // =========================================================================
        // 9. GLOSSY UI BUILDER HELPERS
        // =========================================================================
        private GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            if (bgColor.a > 0.001f) go.AddComponent<Image>().color = bgColor;
            return go;
        }

        private GameObject CreateSpriteCard(string name, Transform parent, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return go;
        }

        private Image CreateFillBar(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 4f); rt.offsetMax = new Vector2(-4f, -4f);
            var img = go.AddComponent<Image>();
            img.sprite = _pillDark;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            img.color = color;
            return img;
        }

        private TextMeshProUGUI CreateOutlinedText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = boxSize;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(6, 10, 20, 220);
            return tmp;
        }

        private Button CreateGlossyButton(string name, Transform parent, Sprite sprite, string label, Color textCol, Vector2 pos, Vector2 size, Action onClick, out TextMeshProUGUI tmpOut, float fontSize = 34, bool enablePulse = false)
        {
            var go = CreateSpriteCard(name, parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var anim = go.AddComponent<ArcadeButtonAnimator>();
            anim.enablePulse = enablePulse;

            tmpOut = CreateOutlinedText("Label", go.transform, label, fontSize, textCol, TextAlignmentOptions.Center, new Vector2(0f, 5f), size - new Vector2(24f, 16f));
            if (textCol == DarkInk) tmpOut.outlineWidth = 0f;
            return btn;
        }
    }
}
