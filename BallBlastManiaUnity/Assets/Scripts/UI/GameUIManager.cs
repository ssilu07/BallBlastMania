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
    /// Modern glassmorphic arcade UI (uGUI + TextMeshPro) for BallBlastMania 3D.
    /// Responsive portrait-first CanvasScaler that also frames cleanly on 16:9 desktop.
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        private GameManager _game;
        private Arena3DEnvironment _arena;

        private Canvas _canvas;
        private RectTransform _root;
        private Sprite _roundedSprite;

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

        // Cannons Hangar refs
        private CannonType _previewCannon;
        private TextMeshProUGUI _hangarTitle;
        private TextMeshProUGUI _hangarBonus;
        private TextMeshProUGUI _hangarCoins;
        private TextMeshProUGUI _hangarStars;
        private Button _hangarActionBtn;
        private TextMeshProUGUI _hangarActionText;
        private readonly Dictionary<UpgradeCategory, (TextMeshProUGUI stat, TextMeshProUGUI lvl, TextMeshProUGUI cost, Button btn)> _upgRows = new();

        // Levels refs
        private Transform _levelsGridContent;

        // Settings refs
        private TextMeshProUGUI _soundToggleLabel;
        private TextMeshProUGUI _vibToggleLabel;
        private TextMeshProUGUI _themeLabel;

        // Result refs
        private TextMeshProUGUI _lcTitle;
        private TextMeshProUGUI _lcStars;
        private TextMeshProUGUI _lcStats;
        private int _lastCompletedLevel;

        private TextMeshProUGUI _goTitle;
        private TextMeshProUGUI _goStats;
        private int _lastFailedLevel;

        // Palette
        private static readonly Color BgGlass = new(0.05f, 0.08f, 0.16f, 0.84f);
        private static readonly Color CardBg = new(0.09f, 0.13f, 0.24f, 0.92f);
        private static readonly Color AccentCyan = new(0.0f, 0.83f, 1.0f, 1f);
        private static readonly Color AccentGold = new(1.0f, 0.82f, 0.16f, 1f);
        private static readonly Color AccentCoral = new(1.0f, 0.32f, 0.36f, 1f);
        private static readonly Color AccentGreen = new(0.18f, 0.88f, 0.50f, 1f);
        private static readonly Color TextMuted = new(0.68f, 0.76f, 0.88f, 1f);

        public void Initialize(GameManager game, Arena3DEnvironment arena)
        {
            _game = game;
            _arena = arena;
            _roundedSprite = CreateRoundedSprite(64, 16);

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

        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _root, Color.clear);

            // Top Currency Bar
            var topBar = CreateCard("TopCurrencies", _menuPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(940f, 100f), BgGlass);
            _menuStarsText = CreateText("StarsVal", topBar.transform, "★ 0", 40, AccentGold, TextAlignmentOptions.Left, new Vector2(-240f, 0f), new Vector2(360f, 70f));
            _menuCoinsText = CreateText("CoinsVal", topBar.transform, "● 0", 40, AccentCyan, TextAlignmentOptions.Right, new Vector2(240f, 0f), new Vector2(360f, 70f));

            // Title Banner
            CreateText("GameTitle", _menuPanel.transform, "BALL BLAST\n<color=#00D4FF>MANIA 3D</color>", 82, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 595f), new Vector2(960f, 220f));
            _menuCannonBadge = CreateText("CannonBadge", _menuPanel.transform, "EQUIPPED: CLASSIC", 32, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 445f), new Vector2(700f, 54f));

            // Daily Reward Pill
            _dailyRewardBtn = CreateButton("DailyRewardBtn", _menuPanel.transform, "CLAIM DAILY REWARD", AccentGold, new Color(0.08f, 0.1f, 0.16f), new Vector2(0f, -355f), new Vector2(560f, 84f), () =>
            {
                int reward = SaveManager.ClaimDailyReward();
                if (reward > 0) RefreshMenuData();
            }, out _dailyRewardLabel);

            // Big Play CTA
            CreateButton("PlayBtn", _menuPanel.transform, "PLAY LEVEL 1", AccentGreen, new Color(0.04f, 0.12f, 0.08f), new Vector2(0f, -500f), new Vector2(760f, 142f), () =>
            {
                _game.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
            }, out _menuPlayLabel, 52);

            // Bottom Navigation Dock
            CreateButton("LevelsBtn", _menuPanel.transform, "LEVELS", CardBg, Color.white, new Vector2(-265f, -685f), new Vector2(240f, 108f), () =>
            {
                RefreshLevelsGrid();
                _game.SetScreenState(AppScreenState.LevelSelect);
            }, out _, 32);

            CreateButton("CannonsBtn", _menuPanel.transform, "CANNONS", AccentCyan, new Color(0.05f, 0.1f, 0.18f), new Vector2(0f, -685f), new Vector2(260f, 108f), () =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            }, out _, 32);

            CreateButton("SettingsBtn", _menuPanel.transform, "SETTINGS", CardBg, Color.white, new Vector2(265f, -685f), new Vector2(240f, 108f), () =>
            {
                RefreshSettings();
                _game.SetScreenState(AppScreenState.Settings);
            }, out _, 30);
        }

        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _root, Color.clear);

            // Top HUD bar
            var bar = CreateCard("HudTopBar", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(980f, 120f), BgGlass);
            CreateButton("PauseBtn", bar.transform, "II", CardBg, Color.white, new Vector2(-410f, 0f), new Vector2(96f, 84f), () => _game.TogglePause(), out _, 36);

            _hudLevelText = CreateText("HudLevel", bar.transform, "LVL 1 • ARCADE", 30, AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, 26f), new Vector2(520f, 44f));
            _hudScoreText = CreateText("HudScore", bar.transform, "0", 48, Color.white, TextAlignmentOptions.Center, new Vector2(0f, -22f), new Vector2(460f, 56f));
            _hudCoinsText = CreateText("HudCoins", bar.transform, "● 0", 34, AccentGold, TextAlignmentOptions.Right, new Vector2(360f, 0f), new Vector2(200f, 56f));

            // Progress Bar
            var progBg = CreateCard("ProgressBg", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(880f, 18f), new Color(1, 1, 1, 0.14f));
            _hudProgressFill = CreateFillBar("ProgressFill", progBg.transform, AccentCyan);

            // Boss HP Bar
            _hudBossBar = CreateCard("BossBarBg", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(740f, 34f), new Color(0.25f, 0.04f, 0.06f, 0.9f));
            _hudBossFill = CreateFillBar("BossFill", _hudBossBar.transform, AccentCoral);
            CreateText("BossLbl", _hudBossBar.transform, "BOSS", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(200f, 34f));
            _hudBossBar.SetActive(false);

            // Combo Pill
            _hudComboText = CreateText("HudCombo", _hudPanel.transform, "", 42, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 620f), new Vector2(500f, 64f));

            // PowerUp Active Bar
            _hudPowerUpBar = CreateCard("PowerUpBar", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(540f, 42f), BgGlass);
            _hudPowerUpFill = CreateFillBar("PowerUpFill", _hudPowerUpBar.transform, AccentGreen);
            _hudPowerUpLabel = CreateText("PowerUpLbl", _hudPowerUpBar.transform, "TRIPLE SHOT", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(400f, 38f));
            _hudPowerUpBar.SetActive(false);
        }

        private void BuildPauseOverlay()
        {
            _pausePanel = CreatePanel("PausePanel", _root, new Color(0.02f, 0.04f, 0.10f, 0.78f));
            var card = CreateCard("PauseCard", _pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 640f), CardBg);
            CreateText("PauseTitle", card.transform, "PAUSED", 64, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 210f), new Vector2(600f, 90f));
            CreateButton("ResumeBtn", card.transform, "RESUME", AccentGreen, new Color(0.04f, 0.12f, 0.08f), new Vector2(0f, 65f), new Vector2(560f, 110f), () => _game.TogglePause(), out _, 40);
            CreateButton("RestartBtn", card.transform, "RESTART", AccentCyan, new Color(0.04f, 0.10f, 0.16f), new Vector2(0f, -75f), new Vector2(560f, 100f), () => _game.StartLevel(_game.CurrentLevelConfig.LevelNumber, SaveManager.SelectedCannon), out _, 36);
            CreateButton("MenuBtn", card.transform, "MAIN MENU", AccentCoral, Color.white, new Vector2(0f, -210f), new Vector2(560f, 100f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 36);
        }

        private void BuildCannonsHangar()
        {
            _cannonsPanel = CreatePanel("CannonsPanel", _root, Color.clear);

            // Top bar
            var top = CreateCard("HangarTop", _cannonsPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(960f, 104f), BgGlass);
            CreateButton("BackBtn", top.transform, "< BACK", CardBg, Color.white, new Vector2(-360f, 0f), new Vector2(190f, 76f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            _hangarStars = CreateText("HStars", top.transform, "★ 0", 34, AccentGold, TextAlignmentOptions.Center, new Vector2(30f, 0f), new Vector2(220f, 60f));
            _hangarCoins = CreateText("HCoins", top.transform, "● 0", 34, AccentCyan, TextAlignmentOptions.Right, new Vector2(340f, 0f), new Vector2(240f, 60f));

            // Cannon selector controls (leaves center clear for live 3D rotating cannon!)
            var selector = CreateCard("CannonSelector", _cannonsPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 440f), new Vector2(940f, 220f), BgGlass);
            CreateButton("PrevCannon", selector.transform, "<", CardBg, Color.white, new Vector2(-390f, 15f), new Vector2(100f, 100f), () => CycleCannon(-1), out _, 46);
            CreateButton("NextCannon", selector.transform, ">", CardBg, Color.white, new Vector2(390f, 15f), new Vector2(100f, 100f), () => CycleCannon(1), out _, 46);
            _hangarTitle = CreateText("CannonName", selector.transform, "CLASSIC", 50, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 42f), new Vector2(620f, 70f));
            _hangarBonus = CreateText("CannonBonus", selector.transform, "Balanced starter cannon", 28, AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(680f, 70f));

            // Equip / Unlock button
            _hangarActionBtn = CreateButton("EquipUnlockBtn", _cannonsPanel.transform, "EQUIPPED", AccentGreen, new Color(0.04f, 0.1f, 0.08f), new Vector2(0f, 250f), new Vector2(540f, 92f), OnCannonActionClicked, out _hangarActionText, 36);

            // Bottom Upgrades Panel (5 upgrades)
            var upgPanel = CreateCard("UpgradesCard", _cannonsPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 345f), new Vector2(960f, 620f), BgGlass);
            CreateText("UpgTitle", upgPanel.transform, "CANNON UPGRADES", 32, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 268f), new Vector2(600f, 48f));

            UpgradeCategory[] cats = { UpgradeCategory.Dps, UpgradeCategory.FireRate, UpgradeCategory.BulletStreams, UpgradeCategory.CritChance, UpgradeCategory.BulletSpeed };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                float y = 188f - i * 102f;
                var row = CreateCard($"Row_{cat}", upgPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 88f), CardBg);
                CreateText("Name", row.transform, CannonUpgrades.GetDisplayName(cat), 28, Color.white, TextAlignmentOptions.Left, new Vector2(-280f, 14f), new Vector2(300f, 40f));
                var stat = CreateText("Stat", row.transform, "x1.0", 24, AccentCyan, TextAlignmentOptions.Left, new Vector2(-280f, -18f), new Vector2(300f, 36f));
                var lvl = CreateText("Lvl", row.transform, "LV 0/10", 26, TextMuted, TextAlignmentOptions.Center, new Vector2(50f, 0f), new Vector2(200f, 44f));
                var btn = CreateButton("BuyBtn", row.transform, "15", AccentGold, new Color(0.08f, 0.1f, 0.16f), new Vector2(315f, 0f), new Vector2(220f, 66f), () =>
                {
                    if (SaveManager.TryPurchaseUpgrade(_previewCannon, cat, out _))
                        RefreshHangar();
                }, out var costTxt, 28);

                _upgRows[cat] = (stat, lvl, costTxt, btn);
            }
        }

        private void BuildLevelSelect()
        {
            _levelsPanel = CreatePanel("LevelsPanel", _root, new Color(0.03f, 0.05f, 0.11f, 0.92f));
            var top = CreateCard("LevelsTop", _levelsPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(960f, 104f), BgGlass);
            CreateButton("BackBtn", top.transform, "< BACK", CardBg, Color.white, new Vector2(-360f, 0f), new Vector2(190f, 76f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateText("LevelsTitle", top.transform, "SELECT LEVEL", 44, Color.white, TextAlignmentOptions.Center, new Vector2(60f, 0f), new Vector2(560f, 70f));

            // ScrollRect for levels 1..40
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
            grid.cellSize = new Vector2(215f, 215f);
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

        private void BuildSettings()
        {
            _settingsPanel = CreatePanel("SettingsPanel", _root, new Color(0.03f, 0.05f, 0.11f, 0.90f));
            var card = CreateCard("SettingsCard", _settingsPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 920f), CardBg);
            CreateText("SetTitle", card.transform, "SETTINGS", 56, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 360f), new Vector2(600f, 80f));

            CreateButton("SoundBtn", card.transform, "SOUND: ON", BgGlass, Color.white, new Vector2(0f, 200f), new Vector2(680f, 108f), () =>
            {
                SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
                RefreshSettings();
            }, out _soundToggleLabel, 36);

            CreateButton("VibBtn", card.transform, "VIBRATION: ON", BgGlass, Color.white, new Vector2(0f, 65f), new Vector2(680f, 108f), () =>
            {
                SaveManager.VibrationEnabled = !SaveManager.VibrationEnabled;
                RefreshSettings();
            }, out _vibToggleLabel, 36);

            CreateButton("ThemeBtn", card.transform, "THEME: SPACE DARK", AccentCyan, new Color(0.05f, 0.1f, 0.16f), new Vector2(0f, -70f), new Vector2(680f, 108f), () =>
            {
                var themes = (GameThemeId[])Enum.GetValues(typeof(GameThemeId));
                int next = ((int)SaveManager.SelectedTheme + 1) % themes.Length;
                SaveManager.SelectedTheme = themes[next];
                _arena.ApplyTheme(SaveManager.SelectedTheme);
                RefreshSettings();
            }, out _themeLabel, 34);

            CreateButton("ResetBtn", card.transform, "RESET PROGRESS", AccentCoral, Color.white, new Vector2(0f, -210f), new Vector2(680f, 96f), () =>
            {
                SaveManager.ResetAll();
                _arena.ApplyTheme(SaveManager.SelectedTheme);
                RefreshSettings();
                RefreshMenuData();
            }, out _, 32);

            CreateButton("CloseSetBtn", card.transform, "DONE", AccentGreen, new Color(0.04f, 0.12f, 0.08f), new Vector2(0f, -355f), new Vector2(500f, 104f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 38);
        }

        private void BuildLevelComplete()
        {
            _levelCompletePanel = CreatePanel("LevelCompletePanel", _root, new Color(0.02f, 0.05f, 0.10f, 0.85f));
            var card = CreateCard("LCCard", _levelCompletePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 940f), CardBg);
            _lcTitle = CreateText("LCTitle", card.transform, "LEVEL COMPLETE!", 56, AccentGreen, TextAlignmentOptions.Center, new Vector2(0f, 360f), new Vector2(760f, 90f));
            _lcStars = CreateText("LCStars", card.transform, "★ ★ ★", 92, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 235f), new Vector2(600f, 120f));
            _lcStats = CreateText("LCStats", card.transform, "", 34, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 25f), new Vector2(740f, 280f));

            CreateButton("NextLvlBtn", card.transform, "NEXT LEVEL >", AccentGreen, new Color(0.04f, 0.12f, 0.08f), new Vector2(0f, -205f), new Vector2(640f, 124f), () =>
            {
                _game.StartLevel(_lastCompletedLevel + 1, SaveManager.SelectedCannon);
            }, out _, 42);

            CreateButton("LCMenuBtn", card.transform, "MAIN MENU", BgGlass, Color.white, new Vector2(0f, -355f), new Vector2(520f, 96f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 34);
        }

        private void BuildGameOver()
        {
            _gameOverPanel = CreatePanel("GameOverPanel", _root, new Color(0.06f, 0.02f, 0.04f, 0.85f));
            var card = CreateCard("GOCard", _gameOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 940f), CardBg);
            _goTitle = CreateText("GOTitle", card.transform, "GAME OVER", 64, AccentCoral, TextAlignmentOptions.Center, new Vector2(0f, 355f), new Vector2(740f, 90f));
            _goStats = CreateText("GOStats", card.transform, "", 34, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 105f), new Vector2(740f, 320f));

            CreateButton("ReviveBtn", card.transform, "REVIVE + SHIELD", AccentGold, new Color(0.10f, 0.08f, 0.02f), new Vector2(0f, -110f), new Vector2(640f, 110f), () =>
            {
                _game.RevivePlayer();
            }, out _, 38);

            CreateButton("RetryBtn", card.transform, "RETRY LEVEL", AccentCyan, new Color(0.04f, 0.10f, 0.16f), new Vector2(0f, -245f), new Vector2(640f, 104f), () =>
            {
                _game.StartLevel(_lastFailedLevel, SaveManager.SelectedCannon);
            }, out _, 36);

            CreateButton("GOMenuBtn", card.transform, "MAIN MENU", BgGlass, Color.white, new Vector2(0f, -375f), new Vector2(500f, 92f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 32);
        }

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
        }

        private void HandleLevelComplete(int level, int score, int stars, int coins, GameStats stats)
        {
            _lastCompletedLevel = level;
            _lcTitle.text = $"LEVEL {level} CLEARED!";
            _lcStars.text = stars switch { 3 => "★ ★ ★", 2 => "★ ★ ☆", _ => "★ ☆ ☆" };
            _lcStats.text = $"SCORE: <color=#00D4FF>{score}</color>\nCOINS: <color=#FFD129>+{coins}</color>\n\nDESTROYED: {stats.BallsDestroyed}   |   MAX COMBO: x{stats.MaxCombo}\nACCURACY: {stats.Accuracy}%   |   TIME: {stats.TimeFormatted}";
        }

        private void HandleGameOver(int level, int score, int coins, GameStats stats)
        {
            _lastFailedLevel = level;
            _goTitle.text = $"LEVEL {level} FAILED";
            _goStats.text = $"SCORE: <color=#00D4FF>{score}</color>\nCOINS SAVED: <color=#FFD129>+{coins}</color>\n\nDESTROYED: {stats.BallsDestroyed}   |   MAX COMBO: x{stats.MaxCombo}\nACCURACY: {stats.Accuracy}%   |   TIME: {stats.TimeFormatted}";
        }

        private void RefreshMenuData()
        {
            _menuStarsText.text = $"★ {SaveManager.TotalStars}";
            _menuCoinsText.text = $"● {SaveManager.TotalCoins}";
            _menuPlayLabel.text = $"PLAY LEVEL {SaveManager.CurrentLevel}";
            _menuCannonBadge.text = $"CANNON: {CannonDatabase.Get(SaveManager.SelectedCannon).DisplayName.ToUpper()}";

            int daily = SaveManager.GetDailyRewardAmount();
            _dailyRewardBtn.interactable = daily > 0;
            _dailyRewardLabel.text = daily > 0 ? $"DAILY REWARD: +{daily} COINS" : "DAILY REWARD CLAIMED";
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
            {
                SaveManager.SelectedCannon = _previewCannon;
            }
            else
            {
                if (SaveManager.UnlockCannon(_previewCannon))
                    SaveManager.SelectedCannon = _previewCannon;
            }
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

            if (equipped)
            {
                _hangarActionText.text = "EQUIPPED";
                _hangarActionBtn.interactable = false;
            }
            else if (unlocked)
            {
                _hangarActionText.text = "EQUIP CANNON";
                _hangarActionBtn.interactable = true;
            }
            else
            {
                _hangarActionText.text = $"UNLOCK (★ {spec.StarCost})";
                _hangarActionBtn.interactable = SaveManager.TotalStars >= spec.StarCost;
            }

            var upg = SaveManager.GetCannonUpgrades(_previewCannon);
            foreach (var kvp in _upgRows)
            {
                var cat = kvp.Key;
                int lv = upg.GetLevelFor(cat);
                int max = CannonUpgrades.GetMaxLevel(cat);
                int? cost = CannonUpgrades.GetCost(cat, lv);

                kvp.Value.stat.text = upg.GetStatText(cat);
                kvp.Value.lvl.text = $"LV {lv}/{max}";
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
                bool unlocked = lvl <= maxUnlocked;
                int stars = SaveManager.GetLevelStars(lvl);

                Color cardCol = !unlocked ? new Color(0.08f, 0.10f, 0.16f, 0.65f)
                    : (cfg.IsBoss ? new Color(0.45f, 0.10f, 0.16f, 0.95f) : CardBg);

                var btnGo = new GameObject($"Lvl_{lvl}");
                btnGo.transform.SetParent(_levelsGridContent, false);
                var img = btnGo.AddComponent<Image>();
                img.sprite = _roundedSprite;
                img.type = Image.Type.Sliced;
                img.color = cardCol;

                var btn = btnGo.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game.StartLevel(captured, SaveManager.SelectedCannon));

                CreateText("Num", btnGo.transform, unlocked ? lvl.ToString() : $"L{lvl}", 50, unlocked ? Color.white : TextMuted, TextAlignmentOptions.Center, new Vector2(0f, 32f), new Vector2(180f, 64f));
                string badge = LevelDatabase.GetLevelTypeBadge(cfg.LevelType);
                CreateText("Badge", btnGo.transform, badge, 18, cfg.IsBoss ? AccentGold : AccentCyan, TextAlignmentOptions.Center, new Vector2(0f, -22f), new Vector2(195f, 34f));
                string starStr = stars switch { 3 => "★★★", 2 => "★★☆", 1 => "★☆☆", _ => unlocked ? "☆☆☆" : "LOCKED" };
                CreateText("Stars", btnGo.transform, starStr, 24, stars > 0 ? AccentGold : TextMuted, TextAlignmentOptions.Center, new Vector2(0f, -66f), new Vector2(190f, 36f));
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

            var cfg = _game.CurrentLevelConfig;
            string diffTag = _game.CurrentDifficulty.Label().ToUpper();
            _hudLevelText.text = $"LVL {cfg.LevelNumber} • {diffTag} • {LevelDatabase.GetLevelTypeBadge(cfg.LevelType)}";
            _hudScoreText.text = _game.Score.ToString("N0");
            _hudCoinsText.text = $"● {_game.CoinsCollected}";
            _hudProgressFill.fillAmount = _game.LevelProgress;

            int mult = _game.ComboMultiplier;
            _hudComboText.text = mult > 1 ? $"x{mult} COMBO!" : "";

            _hudBossBar.SetActive(_game.HasActiveBoss);
            if (_game.HasActiveBoss) _hudBossFill.fillAmount = _game.BossHpRatio;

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

        // ===== UI Builder Helpers =====

        private GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (bgColor.a > 0.001f)
            {
                var img = go.AddComponent<Image>();
                img.color = bgColor;
            }
            return go;
        }

        private GameObject CreateCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private Image CreateFillBar(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 3f);
            rt.offsetMax = new Vector2(-3f, -3f);
            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            img.color = color;
            return img;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private Button CreateButton(string name, Transform parent, string label, Color bg, Color textCol, Vector2 pos, Vector2 size, Action onClick, out TextMeshProUGUI tmpOut, float fontSize = 34)
        {
            var go = CreateCard(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bg);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            tmpOut = CreateText("Label", go.transform, label, fontSize, textCol, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(20f, 10f));
            return btn;
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
