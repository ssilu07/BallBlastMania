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
    /// Bright, Clean White & Vibrant Casual Arcade UI (Voodoo Ball Blast / Apple Arcade / Royal Match style):
    /// - Crisp pure-white elevated cards & pills with soft borders and dark-navy ink
    /// - Glossy 3D beveled candy-vibrant buttons (Emerald Play, Sunny Gold Rewards, Sky Blue & Violet accents)
    /// - Real procedural vector icons (Star, Coin, Play Triangle — zero missing Unicode boxes!)
    /// - Main Menu floats cleanly in the sunlit sky so the 3D Cannon on the meadow road is 100% unobstructed!
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        private GameManager _game;
        private Arena3DEnvironment _arena;

        private Canvas _canvas;
        private RectTransform _root;

        // Crisp White & Vibrant Casual Sprites
        private Sprite _cardWhite;
        private Sprite _cardCream;
        private Sprite _cardSky;
        private Sprite _cardGold;
        private Sprite _cardCoral;
        private Sprite _pillWhite;
        private Sprite _pillSky;
        private Sprite _pillSoft;
        private Sprite _btnGreen;
        private Sprite _btnSky;
        private Sprite _btnGold;
        private Sprite _btnCoral;
        private Sprite _btnWhite;
        private Sprite _btnPurple;

        private Sprite _iconStar;
        private Sprite _iconCoin;
        private Sprite _iconPlay;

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

        // Clean Daylight Casual Palette
        private static readonly Color InkDark      = new(0.11f, 0.16f, 0.28f, 1f); // Slate-900
        private static readonly Color InkMuted     = new(0.39f, 0.46f, 0.56f, 1f); // Slate-500
        private static readonly Color AccentSky    = new(0.05f, 0.62f, 0.96f, 1f);
        private static readonly Color AccentGold   = new(0.92f, 0.58f, 0.04f, 1f);
        private static readonly Color AccentCoral  = new(0.94f, 0.26f, 0.34f, 1f);
        private static readonly Color AccentGreen  = new(0.10f, 0.74f, 0.40f, 1f);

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
            // Pure White & Soft Pastel Elevated Cards
            _cardWhite  = ArcadeUISprites.GetGlassCard("WhiteCard",  new Color(1.00f, 1.00f, 1.00f, 0.97f), new Color(0.94f, 0.96f, 0.99f, 0.98f), new Color(0.78f, 0.85f, 0.93f, 0.95f));
            _cardCream  = ArcadeUISprites.GetGlassCard("CreamCard",  new Color(1.00f, 0.99f, 0.95f, 0.97f), new Color(0.97f, 0.95f, 0.90f, 0.98f), new Color(0.95f, 0.82f, 0.52f, 0.90f));
            _cardSky    = ArcadeUISprites.GetGlassCard("SkyCard",    new Color(0.93f, 0.98f, 1.00f, 0.97f), new Color(0.84f, 0.94f, 1.00f, 0.98f), new Color(0.22f, 0.74f, 0.97f, 0.92f));
            _cardGold   = ArcadeUISprites.GetGlassCard("GoldCard",   new Color(1.00f, 0.98f, 0.88f, 0.97f), new Color(0.99f, 0.92f, 0.72f, 0.98f), new Color(0.96f, 0.68f, 0.10f, 0.95f));
            _cardCoral  = ArcadeUISprites.GetGlassCard("CoralCard",  new Color(1.00f, 0.94f, 0.95f, 0.97f), new Color(0.99f, 0.86f, 0.88f, 0.98f), new Color(0.96f, 0.34f, 0.42f, 0.92f));

            _pillWhite  = ArcadeUISprites.GetPill("PillWhite", new Color(1.00f, 1.00f, 1.00f, 0.95f), new Color(0.93f, 0.96f, 0.99f, 0.96f), new Color(0.78f, 0.85f, 0.93f, 0.95f));
            _pillSky    = ArcadeUISprites.GetPill("PillSky",   new Color(0.14f, 0.74f, 0.98f, 1.00f), new Color(0.02f, 0.52f, 0.86f, 1.00f), new Color(0.70f, 0.94f, 1.00f, 1.00f));
            _pillSoft   = ArcadeUISprites.GetPill("PillSoft",  new Color(0.88f, 0.92f, 0.96f, 0.95f), new Color(0.82f, 0.87f, 0.93f, 0.95f), new Color(0.74f, 0.80f, 0.88f, 0.90f));

            // Glossy 3D Beveled Candy Arcade Buttons
            _btnGreen   = ArcadeUISprites.GetGlossyButton("WBtnGreen",  new Color(0.24f, 0.88f, 0.48f), new Color(0.08f, 0.70f, 0.34f), new Color(0.04f, 0.48f, 0.22f), new Color(0.78f, 1f, 0.86f));
            _btnSky     = ArcadeUISprites.GetGlossyButton("WBtnSky",    new Color(0.22f, 0.78f, 1.00f), new Color(0.04f, 0.56f, 0.90f), new Color(0.02f, 0.38f, 0.68f), new Color(0.75f, 0.95f, 1f));
            _btnGold    = ArcadeUISprites.GetGlossyButton("WBtnGold",   new Color(1.00f, 0.86f, 0.24f), new Color(0.95f, 0.62f, 0.05f), new Color(0.72f, 0.40f, 0.02f), new Color(1f, 0.96f, 0.76f));
            _btnCoral   = ArcadeUISprites.GetGlossyButton("WBtnCoral",  new Color(1.00f, 0.42f, 0.46f), new Color(0.88f, 0.20f, 0.28f), new Color(0.62f, 0.10f, 0.16f), new Color(1f, 0.80f, 0.82f));
            _btnWhite   = ArcadeUISprites.GetGlossyButton("WBtnWhite",  new Color(1.00f, 1.00f, 1.00f), new Color(0.92f, 0.95f, 0.99f), new Color(0.76f, 0.82f, 0.90f), new Color(1f, 1f, 1f));
            _btnPurple  = ArcadeUISprites.GetGlossyButton("WBtnPurple", new Color(0.60f, 0.42f, 1.00f), new Color(0.42f, 0.24f, 0.88f), new Color(0.28f, 0.12f, 0.64f), new Color(0.88f, 0.80f, 1f));

            _iconStar = ArcadeUISprites.GetStarIcon();
            _iconCoin = ArcadeUISprites.GetCoinIcon();
            _iconPlay = ArcadeUISprites.GetPlayIcon();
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
        // 1. MAIN MENU (Crisp White Pills + Bright Sky Layout — 3D Cannon 100% Unobstructed Below!)
        // =========================================================================
        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _root, Color.clear);

            // Top Floating Pure-White Currency Pills with Real Star & Coin Icons
            var starChip = CreateSpriteCard("StarChip", _menuPanel.transform, _pillWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-315f, -82f), new Vector2(280f, 82f));
            CreateIcon("StarIcon", starChip.transform, _iconStar, new Vector2(-82f, 0f), new Vector2(46f, 46f));
            _menuStarsText = CreateText("StarsVal", starChip.transform, "0", 38, InkDark, TextAlignmentOptions.Center, new Vector2(22f, 0f), new Vector2(170f, 60f), outline: false);

            var coinChip = CreateSpriteCard("CoinChip", _menuPanel.transform, _pillWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(315f, -82f), new Vector2(280f, 82f));
            CreateIcon("CoinIcon", coinChip.transform, _iconCoin, new Vector2(-82f, 0f), new Vector2(46f, 46f));
            _menuCoinsText = CreateText("CoinsVal", coinChip.transform, "0", 38, InkDark, TextAlignmentOptions.Center, new Vector2(22f, 0f), new Vector2(170f, 60f), outline: false);

            // Hero Title floating cleanly in upper sunlit sky
            CreateText("TitleTop", _menuPanel.transform, "BALL BLAST", 98, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 650f), new Vector2(960f, 120f), outline: true);
            var maniaPill = CreateSpriteCard("ManiaRibbon", _menuPanel.transform, _pillSky, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(420f, 70f));
            CreateText("ManiaTxt", maniaPill.transform, "MANIA 3D", 42, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(380f, 56f), outline: true);

            // Equipped Cannon Crisp White Pill
            var eqPill = CreateSpriteCard("EquippedPill", _menuPanel.transform, _pillWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 452f), new Vector2(430f, 58f));
            _menuCannonBadge = CreateText("CannonBadge", eqPill.transform, "CANNON: CLASSIC", 25, AccentSky, TextAlignmentOptions.Center, Vector2.zero, new Vector2(400f, 44f), outline: false);

            // Sunny Gold Daily Gift Button
            _dailyRewardBtn = CreateGlossyButton("DailyRewardBtn", _menuPanel.transform, _btnGold, "DAILY GIFT: +50 COINS", InkDark, new Vector2(0f, 345f), new Vector2(520f, 84f), () =>
            {
                int reward = SaveManager.ClaimDailyReward();
                if (reward > 0) RefreshMenuData();
            }, out _dailyRewardLabel, 28, enablePulse: false);

            // Big Vibrant Emerald 3D Play CTA (with real Play Triangle icon!)
            var playBtn = CreateGlossyButton("PlayBtn", _menuPanel.transform, _btnGreen, "PLAY LEVEL 1", Color.white, new Vector2(0f, 195f), new Vector2(720f, 152f), () =>
            {
                _game.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
            }, out _menuPlayLabel, 54, enablePulse: true);
            _menuPlayLabel.rectTransform.anchoredPosition = new Vector2(24f, 16f);
            CreateIcon("PlayIcon", playBtn.transform, _iconPlay, new Vector2(-240f, 12f), new Vector2(52f, 52f));
            _menuPlaySubLabel = CreateText("PlaySub", playBtn.transform, "EASY • ARCADE", 24, new Color(0.90f, 1f, 0.94f), TextAlignmentOptions.Center, new Vector2(0f, -36f), new Vector2(520f, 36f), outline: false);

            // Clean White Floating Nav Bar (right under Play, leaving entire lower sunlit meadow + 3D Cannon open!)
            var navBar = CreateSpriteCard("NavBar", _menuPanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(850f, 138f));

            CreateGlossyButton("LevelsBtn", navBar.transform, _btnPurple, "LEVELS", Color.white, new Vector2(-268f, 4f), new Vector2(246f, 96f), () =>
            {
                RefreshLevelsGrid();
                _game.SetScreenState(AppScreenState.LevelSelect);
            }, out _, 29);

            CreateGlossyButton("CannonsBtn", navBar.transform, _btnSky, "CANNONS", Color.white, new Vector2(0f, 4f), new Vector2(256f, 96f), () =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            }, out _, 29);

            CreateGlossyButton("SettingsBtn", navBar.transform, _btnWhite, "SETTINGS", InkDark, new Vector2(268f, 4f), new Vector2(246f, 96f), () =>
            {
                RefreshSettings();
                _game.SetScreenState(AppScreenState.Settings);
            }, out _, 27);
        }

        // =========================================================================
        // 2. GAMEPLAY HUD (Clean White Floating Pills on Sunlit Sky!)
        // =========================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _root, Color.clear);

            var bar = CreateSpriteCard("HudTopBar", _hudPanel.transform, _cardWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(960f, 124f));

            CreateGlossyButton("PauseBtn", bar.transform, _btnWhite, "II", InkDark, new Vector2(-405f, 2f), new Vector2(92f, 84f), () => _game.TogglePause(), out _, 34);

            _hudLevelText = CreateText("HudLevel", bar.transform, "LVL 1 • EASY • ARCADE", 25, AccentSky, TextAlignmentOptions.Center, new Vector2(0f, 34f), new Vector2(560f, 38f), outline: false);
            _hudScoreText = CreateText("HudScore", bar.transform, "0", 54, InkDark, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(440f, 62f), outline: false);

            var coinBadge = CreateSpriteCard("HudCoinPill", bar.transform, _cardGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(355f, 2f), new Vector2(188f, 68f));
            CreateIcon("HudCoinIcon", coinBadge.transform, _iconCoin, new Vector2(-56f, 0f), new Vector2(38f, 38f));
            _hudCoinsText = CreateText("HudCoins", coinBadge.transform, "0", 32, InkDark, TextAlignmentOptions.Center, new Vector2(22f, 0f), new Vector2(115f, 50f), outline: false);

            // Clean White Progress Track + Sky-Blue Fill
            var progBg = CreateSpriteCard("ProgressBg", _hudPanel.transform, _pillWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(860f, 28f));
            _hudProgressFill = CreateFillBar("ProgressFill", progBg.transform, AccentSky);

            // Boss HP Bar
            _hudBossBar = CreateSpriteCard("BossBarBg", _hudPanel.transform, _cardCoral, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -226f), new Vector2(760f, 44f));
            _hudBossFill = CreateFillBar("BossFill", _hudBossBar.transform, AccentCoral);
            CreateText("BossLbl", _hudBossBar.transform, "LAVA BOSS HP", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(300f, 38f), outline: true);
            _hudBossBar.SetActive(false);

            // Combo Badge
            _hudComboText = CreateText("HudCombo", _hudPanel.transform, "", 54, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 600f), new Vector2(560f, 76f), outline: true);

            // Active PowerUp Pill
            _hudPowerUpBar = CreateSpriteCard("PowerUpBar", _hudPanel.transform, _pillWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -286f), new Vector2(540f, 48f));
            _hudPowerUpFill = CreateFillBar("PowerUpFill", _hudPowerUpBar.transform, AccentGreen);
            _hudPowerUpLabel = CreateText("PowerUpLbl", _hudPowerUpBar.transform, "TRIPLE SHOT", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(420f, 40f), outline: true);
            _hudPowerUpBar.SetActive(false);
        }

        // =========================================================================
        // 3. PAUSE OVERLAY (Crisp White Modal Card)
        // =========================================================================
        private void BuildPauseOverlay()
        {
            _pausePanel = CreatePanel("PausePanel", _root, new Color(0.08f, 0.14f, 0.24f, 0.52f));
            var card = CreateSpriteCard("PauseCard", _pausePanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 670f));
            card.AddComponent<PanelPopIn>();
            CreateText("PauseTitle", card.transform, "GAME PAUSED", 58, InkDark, TextAlignmentOptions.Center, new Vector2(0f, 225f), new Vector2(640f, 84f), outline: false);
            CreateGlossyButton("ResumeBtn", card.transform, _btnGreen, "RESUME", Color.white, new Vector2(0f, 75f), new Vector2(580f, 118f), () => _game.TogglePause(), out _, 42);
            CreateGlossyButton("RestartBtn", card.transform, _btnSky, "RESTART LEVEL", Color.white, new Vector2(0f, -68f), new Vector2(580f, 106f), () => _game.StartLevel(_game.CurrentLevelConfig.LevelNumber, SaveManager.SelectedCannon), out _, 36);
            CreateGlossyButton("MenuBtn", card.transform, _btnCoral, "MAIN MENU", Color.white, new Vector2(0f, -206f), new Vector2(580f, 104f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 36);
        }

        // =========================================================================
        // 4. CANNONS & UPGRADES HANGAR (White Cards + Clear View of 3D Cannon)
        // =========================================================================
        private void BuildCannonsHangar()
        {
            _cannonsPanel = CreatePanel("CannonsPanel", _root, Color.clear);

            var top = CreateSpriteCard("HangarTop", _cannonsPanel.transform, _cardWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 108f));
            CreateGlossyButton("BackBtn", top.transform, _btnWhite, "< BACK", InkDark, new Vector2(-360f, 2f), new Vector2(190f, 74f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateIcon("HStarIco", top.transform, _iconStar, new Vector2(-45f, 0f), new Vector2(40f, 40f));
            _hangarStars = CreateText("HStars", top.transform, "0", 34, InkDark, TextAlignmentOptions.Left, new Vector2(65f, 0f), new Vector2(160f, 56f), outline: false);
            CreateIcon("HCoinIco", top.transform, _iconCoin, new Vector2(225f, 0f), new Vector2(40f, 40f));
            _hangarCoins = CreateText("HCoins", top.transform, "0", 34, InkDark, TextAlignmentOptions.Left, new Vector2(335f, 0f), new Vector2(160f, 56f), outline: false);

            var selector = CreateSpriteCard("CannonSelector", _cannonsPanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(940f, 210f));
            CreateGlossyButton("PrevCannon", selector.transform, _btnSky, "<", Color.white, new Vector2(-385f, 6f), new Vector2(102f, 102f), () => CycleCannon(-1), out _, 46);
            CreateGlossyButton("NextCannon", selector.transform, _btnSky, ">", Color.white, new Vector2(385f, 6f), new Vector2(102f, 102f), () => CycleCannon(1), out _, 46);
            _hangarTitle = CreateText("CannonName", selector.transform, "CLASSIC", 50, InkDark, TextAlignmentOptions.Center, new Vector2(0f, 42f), new Vector2(620f, 68f), outline: false);
            _hangarBonus = CreateText("CannonBonus", selector.transform, "Balanced starter cannon", 26, AccentSky, TextAlignmentOptions.Center, new Vector2(0f, -32f), new Vector2(680f, 66f), outline: false);

            _hangarActionBtn = CreateGlossyButton("EquipUnlockBtn", _cannonsPanel.transform, _btnGreen, "EQUIPPED", Color.white, new Vector2(0f, 370f), new Vector2(520f, 92f), OnCannonActionClicked, out _hangarActionText, 34);

            // Upgrades White Card (placed cleanly in middle-upper area so 3D Cannon shows clearly below!)
            var upgPanel = CreateSpriteCard("UpgradesCard", _cannonsPanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(960f, 610f));
            CreateText("UpgTitle", upgPanel.transform, "CANNON UPGRADES", 30, AccentSky, TextAlignmentOptions.Center, new Vector2(0f, 265f), new Vector2(600f, 44f), outline: false);

            UpgradeCategory[] cats = { UpgradeCategory.Dps, UpgradeCategory.FireRate, UpgradeCategory.BulletStreams, UpgradeCategory.CritChance, UpgradeCategory.BulletSpeed };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                float y = 185f - i * 102f;
                var row = CreateSpriteCard($"Row_{cat}", upgPanel.transform, _cardSky, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 90f));
                CreateText("Name", row.transform, CannonUpgrades.GetDisplayName(cat), 26, InkDark, TextAlignmentOptions.Left, new Vector2(-285f, 16f), new Vector2(280f, 36f), outline: false);
                var stat = CreateText("Stat", row.transform, "x1.0", 23, AccentSky, TextAlignmentOptions.Left, new Vector2(-285f, -18f), new Vector2(280f, 32f), outline: false);

                var lvl = CreateText("Lvl", row.transform, "LV 0/10", 22, InkMuted, TextAlignmentOptions.Center, new Vector2(35f, 18f), new Vector2(220f, 32f), outline: false);
                var barBg = CreateSpriteCard("UpgBarBg", row.transform, _pillSoft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(35f, -16f), new Vector2(230f, 22f));
                var fill = CreateFillBar("UpgFill", barBg.transform, AccentGreen);

                var btn = CreateGlossyButton("BuyBtn", row.transform, _btnGold, "15", InkDark, new Vector2(310f, 2f), new Vector2(224f, 66f), () =>
                {
                    if (SaveManager.TryPurchaseUpgrade(_previewCannon, cat, out _))
                        RefreshHangar();
                }, out var costTxt, 28);

                _upgRows[cat] = (stat, lvl, costTxt, fill, btn);
            }
        }

        // =========================================================================
        // 5. LEVEL SELECT (Clean Bright White & Color-Coded Difficulty Cards)
        // =========================================================================
        private void BuildLevelSelect()
        {
            _levelsPanel = CreatePanel("LevelsPanel", _root, new Color(0.88f, 0.95f, 1.0f, 0.94f));
            var top = CreateSpriteCard("LevelsTop", _levelsPanel.transform, _cardWhite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 108f));
            CreateGlossyButton("BackBtn", top.transform, _btnWhite, "< BACK", InkDark, new Vector2(-360f, 2f), new Vector2(190f, 74f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateText("LevelsTitle", top.transform, "SELECT LEVEL", 46, InkDark, TextAlignmentOptions.Center, new Vector2(60f, 0f), new Vector2(560f, 70f), outline: false);

            var scrollGo = new GameObject("LevelsScroll");
            scrollGo.transform.SetParent(_levelsPanel.transform, false);
            var sRect = scrollGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0.5f); sRect.anchorMax = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = new Vector2(0f, -75f); sRect.sizeDelta = new Vector2(960f, 1520f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scrollGo.AddComponent<RectMask2D>();

            var content = new GameObject("Content");
            content.transform.SetParent(scrollGo.transform, false);
            var cRect = content.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.5f, 1f); cRect.anchorMax = new Vector2(0.5f, 1f);
            cRect.pivot = new Vector2(0.5f, 1f); cRect.sizeDelta = new Vector2(940f, 2200f);

            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(215f, 225f);
            grid.spacing = new Vector2(20f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(10, 10, 20, 40);

            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = cRect;
            _levelsGridContent = content.transform;
        }

        // =========================================================================
        // 6. SETTINGS (Clean White Modal)
        // =========================================================================
        private void BuildSettings()
        {
            _settingsPanel = CreatePanel("SettingsPanel", _root, new Color(0.08f, 0.14f, 0.24f, 0.48f));
            var card = CreateSpriteCard("SettingsCard", _settingsPanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 940f));
            card.AddComponent<PanelPopIn>();
            CreateText("SetTitle", card.transform, "SETTINGS", 56, InkDark, TextAlignmentOptions.Center, new Vector2(0f, 365f), new Vector2(600f, 80f), outline: false);

            CreateGlossyButton("SoundBtn", card.transform, _btnWhite, "SOUND: ON", InkDark, new Vector2(0f, 205f), new Vector2(680f, 108f), () =>
            {
                SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
                RefreshSettings();
            }, out _soundToggleLabel, 34);

            CreateGlossyButton("VibBtn", card.transform, _btnWhite, "VIBRATION: ON", InkDark, new Vector2(0f, 65f), new Vector2(680f, 108f), () =>
            {
                SaveManager.VibrationEnabled = !SaveManager.VibrationEnabled;
                RefreshSettings();
            }, out _vibToggleLabel, 34);

            CreateGlossyButton("ThemeBtn", card.transform, _btnSky, "WORLD: SUNNY MEADOW", Color.white, new Vector2(0f, -75f), new Vector2(680f, 108f), () =>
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

            CreateGlossyButton("CloseSetBtn", card.transform, _btnGreen, "DONE", Color.white, new Vector2(0f, -360f), new Vector2(520f, 108f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 38);
        }

        // =========================================================================
        // 7. LEVEL COMPLETE & GAME OVER (Pure White Celebration Cards + 2x2 Stat Tiles)
        // =========================================================================
        private void BuildLevelComplete()
        {
            _levelCompletePanel = CreatePanel("LevelCompletePanel", _root, new Color(0.08f, 0.16f, 0.28f, 0.52f));
            var card = CreateSpriteCard("LCCard", _levelCompletePanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _lcTitle = CreateText("LCTitle", card.transform, "LEVEL CLEARED!", 56, AccentGreen, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(780f, 84f), outline: false);
            _lcStars = CreateText("LCStars", card.transform, "3 / 3 STARS!", 58, AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 275f), new Vector2(640f, 100f), outline: false);

            _lcScoreVal = CreateStatTile(card.transform, "SCORE", "0", AccentSky, new Vector2(-195f, 95f));
            _lcCoinsVal = CreateStatTile(card.transform, "COINS", "+0", AccentGold, new Vector2(195f, 95f));
            _lcComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", AccentGreen, new Vector2(-195f, -55f));
            _lcAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", InkDark, new Vector2(195f, -55f));

            CreateGlossyButton("NextLvlBtn", card.transform, _btnGreen, "NEXT LEVEL", Color.white, new Vector2(0f, -245f), new Vector2(660f, 128f), () =>
            {
                _game.StartLevel(_lastCompletedLevel + 1, SaveManager.SelectedCannon);
            }, out _, 42, enablePulse: true);

            CreateGlossyButton("LCMenuBtn", card.transform, _btnWhite, "MAIN MENU", InkDark, new Vector2(0f, -395f), new Vector2(520f, 96f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 34);
        }

        private void BuildGameOver()
        {
            _gameOverPanel = CreatePanel("GameOverPanel", _root, new Color(0.14f, 0.06f, 0.10f, 0.55f));
            var card = CreateSpriteCard("GOCard", _gameOverPanel.transform, _cardWhite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _goTitle = CreateText("GOTitle", card.transform, "GAME OVER", 62, AccentCoral, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(760f, 88f), outline: false);

            _goScoreVal = CreateStatTile(card.transform, "SCORE", "0", AccentSky, new Vector2(-195f, 210f));
            _goCoinsVal = CreateStatTile(card.transform, "COINS SAVED", "+0", AccentGold, new Vector2(195f, 210f));
            _goComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", AccentGreen, new Vector2(-195f, 60f));
            _goAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", InkDark, new Vector2(195f, 60f));

            CreateGlossyButton("ReviveBtn", card.transform, _btnGold, "REVIVE + SHIELD", InkDark, new Vector2(0f, -120f), new Vector2(660f, 118f), () =>
            {
                _game.RevivePlayer();
            }, out _, 38, enablePulse: true);

            CreateGlossyButton("RetryBtn", card.transform, _btnSky, "RETRY LEVEL", Color.white, new Vector2(0f, -260f), new Vector2(660f, 106f), () =>
            {
                _game.StartLevel(_lastFailedLevel, SaveManager.SelectedCannon);
            }, out _, 36);

            CreateGlossyButton("GOMenuBtn", card.transform, _btnWhite, "MAIN MENU", InkDark, new Vector2(0f, -395f), new Vector2(520f, 94f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 32);
        }

        private TextMeshProUGUI CreateStatTile(Transform parent, string label, string value, Color valueColor, Vector2 pos)
        {
            var tile = CreateSpriteCard($"Stat_{label}", parent, _cardSky, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(360f, 124f));
            CreateText("Lbl", tile.transform, label, 22, InkMuted, TextAlignmentOptions.Center, new Vector2(0f, 30f), new Vector2(330f, 34f), outline: false);
            return CreateText("Val", tile.transform, value, 44, valueColor, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(330f, 56f), outline: false);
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
            _lcStars.text = $"{stars} / 3 STARS EARNED!";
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

            _menuStarsText.text = SaveManager.TotalStars.ToString();
            _menuCoinsText.text = SaveManager.TotalCoins.ToString();
            _menuPlayLabel.text = $"PLAY LEVEL {curLvl}";
            _menuPlaySubLabel.text = $"{diff.Label().ToUpper()} • {LevelDatabase.GetLevelTypeBadge(cfg.LevelType)}";
            _menuCannonBadge.text = $"CANNON: {CannonDatabase.Get(SaveManager.SelectedCannon).DisplayName.ToUpper()}";

            int daily = SaveManager.GetDailyRewardAmount();
            _dailyRewardBtn.interactable = daily > 0;
            _dailyRewardLabel.text = daily > 0 ? $"DAILY GIFT: +{daily} COINS" : "DAILY GIFT CLAIMED";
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
            _hangarStars.text = SaveManager.TotalStars.ToString();
            _hangarCoins.text = SaveManager.TotalCoins.ToString();

            bool unlocked = SaveManager.IsCannonUnlocked(_previewCannon);
            bool equipped = SaveManager.SelectedCannon == _previewCannon;

            if (equipped) { _hangarActionText.text = "EQUIPPED"; _hangarActionBtn.interactable = false; }
            else if (unlocked) { _hangarActionText.text = "EQUIP CANNON"; _hangarActionBtn.interactable = true; }
            else { _hangarActionText.text = $"UNLOCK ({spec.StarCost} STARS)"; _hangarActionBtn.interactable = SaveManager.TotalStars >= spec.StarCost; }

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
                    kvp.Value.cost.text = $"{cost.Value} COINS";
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

                Sprite cardSprite = !unlocked ? _cardCream
                    : (cfg.IsBoss ? _cardCoral : (diff == Difficulty.Easy ? _cardWhite : (diff == Difficulty.Medium ? _cardGold : _cardCoral)));

                var btnGo = new GameObject($"Lvl_{lvl}");
                btnGo.transform.SetParent(_levelsGridContent, false);
                var img = btnGo.AddComponent<Image>();
                img.sprite = cardSprite;
                img.type = Image.Type.Sliced;
                img.color = unlocked ? Color.white : new Color(0.86f, 0.89f, 0.94f, 0.85f);

                var btn = btnGo.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game.StartLevel(captured, SaveManager.SelectedCannon));
                if (unlocked) btnGo.AddComponent<ArcadeButtonAnimator>();

                CreateText("Num", btnGo.transform, unlocked ? lvl.ToString() : $"L{lvl}", 52, unlocked ? InkDark : InkMuted, TextAlignmentOptions.Center, new Vector2(0f, 36f), new Vector2(180f, 64f), outline: false);
                CreateText("Badge", btnGo.transform, LevelDatabase.GetLevelTypeBadge(cfg.LevelType), 18, cfg.IsBoss ? AccentCoral : AccentSky, TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(195f, 32f), outline: false);
                string starStr = unlocked ? $"{stars}/3 STARS" : "LOCKED";
                CreateText("Stars", btnGo.transform, starStr, 20, stars > 0 ? AccentGold : InkMuted, TextAlignmentOptions.Center, new Vector2(0f, -66f), new Vector2(190f, 34f), outline: false);
            }
        }

        private void RefreshSettings()
        {
            _soundToggleLabel.text = $"SOUND: {(SaveManager.SoundEnabled ? "ON" : "OFF")}";
            _vibToggleLabel.text = $"VIBRATION: {(SaveManager.VibrationEnabled ? "ON" : "OFF")}";
            string worldName = SaveManager.SelectedTheme switch
            {
                GameThemeId.SunsetForge => "SUNSET BEACH",
                GameThemeId.RoyalGold => "ALPINE SNOW",
                GameThemeId.NeonCyber => "CANDY SKY",
                _ => "SUNNY MEADOW"
            };
            _themeLabel.text = $"WORLD: {worldName}";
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

            _hudCoinsText.text = _game.CoinsCollected.ToString();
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
                _hudComboText.color = mult >= 5 ? AccentCoral : (mult >= 3 ? AccentGold : AccentSky);
                _comboPunch = Mathf.Lerp(_comboPunch, 0f, 12f * dt);
                _hudComboText.transform.localScale = Vector3.one * (1f + _comboPunch);
            }
            else _hudComboText.text = "";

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
            else _hudPowerUpBar.SetActive(false);
        }

        // =========================================================================
        // 9. UI BUILDER HELPERS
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

        private Image CreateIcon(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        private Image CreateFillBar(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 4f); rt.offsetMax = new Vector2(-4f, -4f);
            var img = go.AddComponent<Image>();
            img.sprite = _pillWhite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            img.color = color;
            return img;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, bool outline)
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
            if (outline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(14, 42, 78, 225);
            }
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

            tmpOut = CreateText("Label", go.transform, label, fontSize, textCol, TextAlignmentOptions.Center, new Vector2(0f, 5f), size - new Vector2(24f, 16f), outline: textCol == Color.white);
            return btn;
        }
    }
}
