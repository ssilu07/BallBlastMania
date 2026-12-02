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
    /// Vibrant Colorful Sci-Fi Arcade UI matching the user's 4 reference screenshots:
    /// - Glowing neon-bordered skill cards (Amber Rapid Fire, Magenta Multi Shot, Cyan Shield, Orange Mega Blast)
    /// - Fiery orange-gold "ENDLESS ARCADE ACTION" hero ribbon + bold "BLAST & CRUSH" title
    /// - Rarity-tiered ARMORY screen (COMMON / RARE / EPIC / LEGENDARY glowing borders + green Checkmark badge)
    /// - Custom procedural colorful icon sprites (Lightning, Triple Orbs, Shield, Mega Blast, Star, Coin, Play, Check)
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        private GameManager _game;
        private Arena3DEnvironment _arena;

        private Canvas _canvas;
        private RectTransform _root;

        // Neon & Glossy Sprites
        private Sprite _neonDark;
        private Sprite _neonCyan;
        private Sprite _neonGold;
        private Sprite _neonMagenta;
        private Sprite _neonOrange;
        private Sprite _neonCoral;
        private Sprite _neonGreen;
        private Sprite _ribbonOrange;

        private Sprite _btnGreen;
        private Sprite _btnCyan;
        private Sprite _btnGold;
        private Sprite _btnCoral;
        private Sprite _btnPurple;
        private Sprite _btnDark;

        // Custom Colorful Icons
        private Sprite _iconStar;
        private Sprite _iconCoin;
        private Sprite _iconPlay;
        private Sprite _iconBolt;
        private Sprite _iconTriple;
        private Sprite _iconShield;
        private Sprite _iconBlast;
        private Sprite _iconCheck;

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

        // Interactive Bottom HUD Power-Up Skill Buttons
        private readonly Dictionary<PowerUpType, (Button btn, TextMeshProUGUI cdText, Image bg)> _skillBtns = new();

        // Armory refs
        private CannonType _previewCannon;
        private Image _armoryCardBg;
        private Image _armoryRarityBg;
        private TextMeshProUGUI _armoryRarityText;
        private GameObject _armoryCheckBadge;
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

        // Vibrant Neon Palette
        private static readonly Color NeonCyan    = new(0.05f, 0.90f, 1.00f, 1f);
        private static readonly Color NeonGold    = new(1.00f, 0.82f, 0.14f, 1f);
        private static readonly Color NeonMagenta = new(0.88f, 0.28f, 1.00f, 1f);
        private static readonly Color NeonOrange  = new(1.00f, 0.45f, 0.08f, 1f);
        private static readonly Color NeonGreen   = new(0.16f, 0.96f, 0.48f, 1f);
        private static readonly Color NeonCoral   = new(1.00f, 0.28f, 0.36f, 1f);
        private static readonly Color DarkInk     = new(0.05f, 0.08f, 0.14f, 1f);
        private static readonly Color TextSoft    = new(0.76f, 0.84f, 0.96f, 1f);

        public void Initialize(GameManager game, Arena3DEnvironment arena)
        {
            _game = game;
            _arena = arena;

#if UNITY_WEBGL && !UNITY_EDITOR
            // In WebGL builds, the custom Brawl Stars / Archero HTML5 9:16 Arcade UI Shell
            // renders all screens from GameManager's discrete jslib events.
            EnsureEventSystem();
            return;
#endif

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
            _game.OnScoreChanged += HandleScoreChanged;
            _game.OnCoinsChanged += HandleCoinsChanged;
            _game.OnProgressChanged += HandleProgressChanged;
            _game.OnPowerUpChanged += HandlePowerUpChanged;
            _game.OnLevelCompleted += HandleLevelComplete;
            _game.OnGameOverEvent += HandleGameOver;
            _game.OnMetaStateChanged += RefreshMenuData;

            HandleScreenChanged(AppScreenState.MainMenu);
        }

        private void BuildSpriteLibrary()
        {
            Color dTop = new(0.08f, 0.12f, 0.24f, 0.92f);
            Color dBot = new(0.04f, 0.06f, 0.14f, 0.96f);

            _neonDark    = ArcadeUISprites.GetNeonCard("NDark",    dTop, dBot, new Color(0.45f, 0.65f, 0.95f, 0.70f));
            _neonCyan    = ArcadeUISprites.GetNeonCard("NCyan",    new Color(0.05f, 0.16f, 0.28f, 0.92f), dBot, NeonCyan);
            _neonGold    = ArcadeUISprites.GetNeonCard("NGold",    new Color(0.22f, 0.15f, 0.05f, 0.92f), dBot, NeonGold);
            _neonMagenta = ArcadeUISprites.GetNeonCard("NMag",     new Color(0.20f, 0.07f, 0.28f, 0.92f), dBot, NeonMagenta);
            _neonOrange  = ArcadeUISprites.GetNeonCard("NOrange",  new Color(0.26f, 0.10f, 0.04f, 0.92f), dBot, NeonOrange);
            _neonCoral   = ArcadeUISprites.GetNeonCard("NCoral",   new Color(0.28f, 0.06f, 0.12f, 0.94f), dBot, NeonCoral);
            _neonGreen   = ArcadeUISprites.GetNeonCard("NGreen",   new Color(0.05f, 0.22f, 0.14f, 0.92f), dBot, NeonGreen);
            _ribbonOrange = ArcadeUISprites.GetPill("RibbonFire",  new Color(1.00f, 0.68f, 0.08f, 0.98f), new Color(0.92f, 0.36f, 0.02f, 0.98f), new Color(1f, 0.92f, 0.45f, 1f));

            _btnGreen  = ArcadeUISprites.GetGlossyButton("CBtnGreen",  new Color(0.22f, 0.96f, 0.46f), new Color(0.04f, 0.72f, 0.26f), new Color(0.02f, 0.45f, 0.16f), new Color(0.78f, 1f, 0.84f));
            _btnCyan   = ArcadeUISprites.GetGlossyButton("CBtnCyan",   new Color(0.12f, 0.88f, 1.00f), new Color(0.02f, 0.54f, 0.92f), new Color(0.01f, 0.34f, 0.62f), new Color(0.74f, 0.96f, 1f));
            _btnGold   = ArcadeUISprites.GetGlossyButton("CBtnGold",   new Color(1.00f, 0.88f, 0.22f), new Color(0.95f, 0.56f, 0.02f), new Color(0.65f, 0.32f, 0.01f), new Color(1f, 0.96f, 0.72f));
            _btnCoral  = ArcadeUISprites.GetGlossyButton("CBtnCoral",  new Color(1.00f, 0.36f, 0.44f), new Color(0.84f, 0.12f, 0.22f), new Color(0.54f, 0.06f, 0.12f), new Color(1f, 0.78f, 0.80f));
            _btnPurple = ArcadeUISprites.GetGlossyButton("CBtnPurple", new Color(0.76f, 0.34f, 1.00f), new Color(0.46f, 0.14f, 0.88f), new Color(0.28f, 0.06f, 0.56f), new Color(0.92f, 0.78f, 1f));
            _btnDark   = ArcadeUISprites.GetGlossyButton("CBtnDark",   new Color(0.18f, 0.24f, 0.38f), new Color(0.09f, 0.13f, 0.24f), new Color(0.04f, 0.07f, 0.14f), new Color(0.55f, 0.72f, 0.98f));

            _iconStar   = ArcadeUISprites.GetStarIcon();
            _iconCoin   = ArcadeUISprites.GetCoinIcon();
            _iconPlay   = ArcadeUISprites.GetPlayIcon();
            _iconBolt   = ArcadeUISprites.GetLightningIcon();
            _iconTriple = ArcadeUISprites.GetTripleShotIcon();
            _iconShield = ArcadeUISprites.GetShieldIcon();
            _iconBlast  = ArcadeUISprites.GetMegaBlastIcon();
            _iconCheck  = ArcadeUISprites.GetCheckIcon();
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
        // 1. MAIN MENU (Colorful Neon-Bordered Cosmic Arcade — 3D Cannon Clear Below!)
        // =========================================================================
        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _root, Color.clear);

            // Top Floating Glowing Currency Chips
            var starChip = CreateSpriteCard("StarChip", _menuPanel.transform, _neonGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-310f, -84f), new Vector2(290f, 84f));
            CreateIcon("StarIco", starChip.transform, _iconStar, new Vector2(-84f, 0f), new Vector2(48f, 48f));
            _menuStarsText = CreateText("StarsVal", starChip.transform, "0", 38, NeonGold, TextAlignmentOptions.Center, new Vector2(22f, 0f), new Vector2(170f, 58f));

            var coinChip = CreateSpriteCard("CoinChip", _menuPanel.transform, _neonCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(310f, -84f), new Vector2(290f, 84f));
            CreateIcon("CoinIco", coinChip.transform, _iconCoin, new Vector2(-84f, 0f), new Vector2(48f, 48f));
            _menuCoinsText = CreateText("CoinsVal", coinChip.transform, "0", 38, Color.white, TextAlignmentOptions.Center, new Vector2(22f, 0f), new Vector2(170f, 58f));

            // Hero Title Lockup (Reference Image 1 Style: "BLAST & CRUSH!" + Fiery Ribbon!)
            CreateText("TitleTop", _menuPanel.transform, "BALL BLAST", 100, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 650f), new Vector2(960f, 120f));
            var ribbon = CreateSpriteCard("HeroRibbon", _menuPanel.transform, _ribbonOrange, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(680f, 68f));
            CreateText("RibbonTxt", ribbon.transform, "ENDLESS 3D ARCADE ACTION", 30, DarkInk, TextAlignmentOptions.Center, Vector2.zero, new Vector2(640f, 52f), outline: false);

            // Equipped Cannon Neon Badge
            var eqPill = CreateSpriteCard("EqPill", _menuPanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 448f), new Vector2(440f, 58f));
            _menuCannonBadge = CreateText("CannonBadge", eqPill.transform, "CANNON: CLASSIC", 25, NeonCyan, TextAlignmentOptions.Center, Vector2.zero, new Vector2(410f, 44f));

            // Daily Gift Glowing Gold Button
            _dailyRewardBtn = CreateGlossyButton("DailyRewardBtn", _menuPanel.transform, _btnGold, "DAILY GIFT: +50 COINS", DarkInk, new Vector2(0f, 342f), new Vector2(540f, 84f), () =>
            {
                int reward = SaveManager.ClaimDailyReward();
                if (reward > 0) RefreshMenuData();
            }, out _dailyRewardLabel, 28);

            // Pulsing Glossy Emerald Play CTA
            var playBtn = CreateGlossyButton("PlayBtn", _menuPanel.transform, _btnGreen, "PLAY LEVEL 1", Color.white, new Vector2(0f, 190f), new Vector2(730f, 152f), () =>
            {
                _game.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
            }, out _menuPlayLabel, 54, enablePulse: true);
            _menuPlayLabel.rectTransform.anchoredPosition = new Vector2(24f, 16f);
            CreateIcon("PlayIco", playBtn.transform, _iconPlay, new Vector2(-245f, 12f), new Vector2(52f, 52f));
            _menuPlaySubLabel = CreateText("PlaySub", playBtn.transform, "EASY • ARCADE", 24, new Color(0.92f, 1f, 0.94f), TextAlignmentOptions.Center, new Vector2(0f, -36f), new Vector2(520f, 36f), outline: false);

            // Colorful Neon Navigation Dock (Leaves entire lower runway + 3D Cannon open!)
            var navDock = CreateSpriteCard("NavDock", _menuPanel.transform, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(880f, 142f));

            CreateGlossyButton("LevelsBtn", navDock.transform, _btnPurple, "LEVELS", Color.white, new Vector2(-276f, 4f), new Vector2(252f, 98f), () =>
            {
                RefreshLevelsGrid();
                _game.SetScreenState(AppScreenState.LevelSelect);
            }, out _, 30);

            CreateGlossyButton("ArmoryBtn", navDock.transform, _btnCyan, "ARMORY", DarkInk, new Vector2(0f, 4f), new Vector2(262f, 98f), () =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            }, out _, 30);

            CreateGlossyButton("SettingsBtn", navDock.transform, _btnDark, "SETTINGS", Color.white, new Vector2(276f, 4f), new Vector2(252f, 98f), () =>
            {
                RefreshSettings();
                _game.SetScreenState(AppScreenState.Settings);
            }, out _, 28);
        }

        // =========================================================================
        // 2. GAMEPLAY HUD (Exact Reference Images 1, 2 & 4: Top Progress + Bottom 4-Skill Neon Bar!)
        // =========================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _root, Color.clear);

            // Top-Left Pause Pill
            CreateGlossyButton("PauseBtn", _hudPanel.transform, _btnDark, "II", Color.white, new Vector2(-415f, 868f), new Vector2(96f, 88f), () => _game.TogglePause(), out _, 36);

            // Top-Center Level + Glowing Progress Bar + Score
            _hudLevelText = CreateText("HudLevel", _hudPanel.transform, "LVL 1 • EASY", 34, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 892f), new Vector2(540f, 46f));
            var progBg = CreateSpriteCard("ProgressBg", _hudPanel.transform, _neonCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(560f, 28f));
            _hudProgressFill = CreateFillBar("ProgressFill", progBg.transform, NeonGreen);
            _hudScoreText = CreateText("HudScore", _hudPanel.transform, "0", 48, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, 766f), new Vector2(440f, 58f));

            // Top-Right Gold Coin Pill
            var coinBadge = CreateSpriteCard("HudCoinPill", _hudPanel.transform, _neonGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(365f, -88f), new Vector2(210f, 78f));
            CreateIcon("HudCoinIco", coinBadge.transform, _iconCoin, new Vector2(-62f, 0f), new Vector2(42f, 42f));
            _hudCoinsText = CreateText("HudCoins", coinBadge.transform, "0", 34, Color.white, TextAlignmentOptions.Center, new Vector2(24f, 0f), new Vector2(124f, 52f));

            // Dramatic Boss HP Bar
            _hudBossBar = CreateSpriteCard("BossBarBg", _hudPanel.transform, _neonCoral, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -242f), new Vector2(740f, 44f));
            _hudBossFill = CreateFillBar("BossFill", _hudBossBar.transform, NeonCoral);
            CreateText("BossLbl", _hudBossBar.transform, "TITAN BOSS", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 38f));
            _hudBossBar.SetActive(false);

            // Combo Pop Badge
            _hudComboText = CreateText("HudCombo", _hudPanel.transform, "", 54, NeonGold, TextAlignmentOptions.Center, new Vector2(0f, 560f), new Vector2(560f, 76f));

            // Active Power-Up Countdown Pill
            _hudPowerUpBar = CreateSpriteCard("PowerUpBar", _hudPanel.transform, _neonMagenta, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(520f, 46f));
            _hudPowerUpFill = CreateFillBar("PowerUpFill", _hudPowerUpBar.transform, NeonMagenta);
            _hudPowerUpLabel = CreateText("PowerUpLbl", _hudPowerUpBar.transform, "TRIPLE SHOT", 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(400f, 38f));
            _hudPowerUpBar.SetActive(false);

            // BOTTOM INTERACTIVE 4-SKILL NEON BAR (Exact Reference Images 1, 2 & 4!)
            BuildHudSkillButton(PowerUpType.RapidFire,  "RAPID\nFIRE",  _neonGold,    _iconBolt,   new Vector2(-366f, -865f));
            BuildHudSkillButton(PowerUpType.TripleShot, "MULTI\nSHOT",  _neonMagenta, _iconTriple, new Vector2(-122f, -865f));
            BuildHudSkillButton(PowerUpType.Shield,     "SHIELD",       _neonCyan,    _iconShield, new Vector2( 122f, -865f));
            BuildHudSkillButton(PowerUpType.MegaBlast,  "MEGA\nBLAST",  _neonOrange,  _iconBlast,  new Vector2( 366f, -865f));
        }

        private void BuildHudSkillButton(PowerUpType type, string label, Sprite neonCard, Sprite iconSprite, Vector2 pos)
        {
            var card = CreateSpriteCard($"Skill_{type}", _hudPanel.transform, neonCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(226f, 126f));
            var btn = card.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => _game.TryActivateSkill(type));
            card.AddComponent<ArcadeButtonAnimator>();

            CreateIcon("Ico", card.transform, iconSprite, new Vector2(-62f, 4f), new Vector2(68f, 68f));
            CreateText("Lbl", card.transform, label, 22, Color.white, TextAlignmentOptions.Left, new Vector2(36f, 8f), new Vector2(126f, 68f));
            var cd = CreateText("CD", card.transform, "READY", 18, NeonGreen, TextAlignmentOptions.Left, new Vector2(36f, -38f), new Vector2(126f, 28f), outline: false);

            _skillBtns[type] = (btn, cd, card.GetComponent<Image>());
        }

        // =========================================================================
        // 3. PAUSE OVERLAY
        // =========================================================================
        private void BuildPauseOverlay()
        {
            _pausePanel = CreatePanel("PausePanel", _root, new Color(0.02f, 0.04f, 0.12f, 0.80f));
            var card = CreateSpriteCard("PauseCard", _pausePanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 680f));
            card.AddComponent<PanelPopIn>();
            CreateText("PauseTitle", card.transform, "PAUSED", 62, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 230f), new Vector2(640f, 84f));
            CreateGlossyButton("ResumeBtn", card.transform, _btnGreen, "RESUME", Color.white, new Vector2(0f, 75f), new Vector2(580f, 118f), () => _game.TogglePause(), out _, 42);
            CreateGlossyButton("RestartBtn", card.transform, _btnCyan, "RESTART LEVEL", DarkInk, new Vector2(0f, -70f), new Vector2(580f, 106f), () => _game.StartLevel(_game.CurrentLevelConfig.LevelNumber, SaveManager.SelectedCannon), out _, 36);
            CreateGlossyButton("MenuBtn", card.transform, _btnCoral, "MAIN MENU", Color.white, new Vector2(0f, -210f), new Vector2(580f, 104f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 36);
        }

        // =========================================================================
        // 4. ARMORY SCREEN (Exact Reference Image 3: Rarity Badges, Checkmark, Glossy UPGRADE!)
        // =========================================================================
        private void BuildCannonsHangar()
        {
            _cannonsPanel = CreatePanel("CannonsPanel", _root, Color.clear);

            var top = CreateSpriteCard("ArmoryTop", _cannonsPanel.transform, _neonDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 108f));
            CreateGlossyButton("BackBtn", top.transform, _btnDark, "< BACK", Color.white, new Vector2(-360f, 2f), new Vector2(190f, 74f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateText("ArmoryTitle", top.transform, "ARMORY", 44, Color.white, TextAlignmentOptions.Center, new Vector2(-45f, 0f), new Vector2(300f, 60f));
            CreateIcon("HStarIco", top.transform, _iconStar, new Vector2(150f, 0f), new Vector2(38f, 38f));
            _hangarStars = CreateText("HStars", top.transform, "0", 30, NeonGold, TextAlignmentOptions.Left, new Vector2(228f, 0f), new Vector2(110f, 52f));
            CreateIcon("HCoinIco", top.transform, _iconCoin, new Vector2(315f, 0f), new Vector2(38f, 38f));
            _hangarCoins = CreateText("HCoins", top.transform, "0", 30, Color.white, TextAlignmentOptions.Left, new Vector2(395f, 0f), new Vector2(110f, 52f));

            // Rarity-Bordered Cannon Showcase Header Card
            var selector = CreateSpriteCard("CannonSelector", _cannonsPanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 535f), new Vector2(940f, 224f));
            _armoryCardBg = selector.GetComponent<Image>();

            var rarityBadge = CreateSpriteCard("RarityBadge", selector.transform, _ribbonOrange, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(260f, 44f));
            _armoryRarityBg = rarityBadge.GetComponent<Image>();
            _armoryRarityText = CreateText("RarityTxt", rarityBadge.transform, "COMMON", 22, DarkInk, TextAlignmentOptions.Center, Vector2.zero, new Vector2(240f, 36f), outline: false);

            _armoryCheckBadge = CreateIcon("EquippedCheck", selector.transform, _iconCheck, new Vector2(420f, 76f), new Vector2(56f, 56f)).gameObject;

            CreateGlossyButton("PrevCannon", selector.transform, _btnDark, "<", Color.white, new Vector2(-385f, 4f), new Vector2(102f, 102f), () => CycleCannon(-1), out _, 46);
            CreateGlossyButton("NextCannon", selector.transform, _btnDark, ">", Color.white, new Vector2(385f, 4f), new Vector2(102f, 102f), () => CycleCannon(1), out _, 46);
            _hangarTitle = CreateText("CannonName", selector.transform, "CLASSIC", 50, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 32f), new Vector2(620f, 66f));
            _hangarBonus = CreateText("CannonBonus", selector.transform, "Balanced starter cannon", 26, NeonGold, TextAlignmentOptions.Center, new Vector2(0f, -42f), new Vector2(680f, 64f));

            _hangarActionBtn = CreateGlossyButton("EquipUnlockBtn", _cannonsPanel.transform, _btnGreen, "EQUIPPED", Color.white, new Vector2(0f, 360f), new Vector2(520f, 92f), OnCannonActionClicked, out _hangarActionText, 34);

            // Upgrades Card (Glossy Green UPGRADE buttons like Image 3!)
            var upgPanel = CreateSpriteCard("UpgradesCard", _cannonsPanel.transform, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(960f, 610f));
            CreateText("UpgTitle", upgPanel.transform, "POWER UPGRADES", 30, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, 265f), new Vector2(600f, 44f));

            UpgradeCategory[] cats = { UpgradeCategory.Dps, UpgradeCategory.FireRate, UpgradeCategory.BulletStreams, UpgradeCategory.CritChance, UpgradeCategory.BulletSpeed };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                float y = 184f - i * 102f;
                var row = CreateSpriteCard($"Row_{cat}", upgPanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 90f));
                CreateText("Name", row.transform, CannonUpgrades.GetDisplayName(cat), 25, Color.white, TextAlignmentOptions.Left, new Vector2(-285f, 16f), new Vector2(280f, 36f));
                var stat = CreateText("Stat", row.transform, "x1.0", 23, NeonGreen, TextAlignmentOptions.Left, new Vector2(-285f, -18f), new Vector2(280f, 32f));

                var lvl = CreateText("Lvl", row.transform, "LV 0/10", 21, TextSoft, TextAlignmentOptions.Center, new Vector2(30f, 18f), new Vector2(220f, 32f));
                var barBg = CreateSpriteCard("UpgBarBg", row.transform, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, -16f), new Vector2(220f, 22f));
                var fill = CreateFillBar("UpgFill", barBg.transform, NeonGreen);

                var btn = CreateGlossyButton("BuyBtn", row.transform, _btnGreen, "UPGRADE 15", Color.white, new Vector2(310f, 2f), new Vector2(236f, 66f), () =>
                {
                    if (SaveManager.TryPurchaseUpgrade(_previewCannon, cat, out _))
                        RefreshHangar();
                }, out var costTxt, 24);

                _upgRows[cat] = (stat, lvl, costTxt, fill, btn);
            }
        }

        // =========================================================================
        // 5. LEVEL SELECT (Vibrant Color-Coded Neon Cards)
        // =========================================================================
        private void BuildLevelSelect()
        {
            _levelsPanel = CreatePanel("LevelsPanel", _root, new Color(0.04f, 0.06f, 0.16f, 0.94f));
            var top = CreateSpriteCard("LevelsTop", _levelsPanel.transform, _neonDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 108f));
            CreateGlossyButton("BackBtn", top.transform, _btnDark, "< BACK", Color.white, new Vector2(-360f, 2f), new Vector2(190f, 74f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 28);
            CreateText("LevelsTitle", top.transform, "SELECT LEVEL", 46, Color.white, TextAlignmentOptions.Center, new Vector2(60f, 0f), new Vector2(560f, 70f));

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
        // 6. SETTINGS
        // =========================================================================
        private void BuildSettings()
        {
            _settingsPanel = CreatePanel("SettingsPanel", _root, new Color(0.02f, 0.04f, 0.12f, 0.84f));
            var card = CreateSpriteCard("SettingsCard", _settingsPanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 940f));
            card.AddComponent<PanelPopIn>();
            CreateText("SetTitle", card.transform, "SETTINGS", 56, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 365f), new Vector2(600f, 80f));

            CreateGlossyButton("SoundBtn", card.transform, _btnDark, "SOUND: ON", Color.white, new Vector2(0f, 205f), new Vector2(680f, 108f), () =>
            {
                SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
                RefreshSettings();
            }, out _soundToggleLabel, 34);

            CreateGlossyButton("VibBtn", card.transform, _btnDark, "VIBRATION: ON", Color.white, new Vector2(0f, 65f), new Vector2(680f, 108f), () =>
            {
                SaveManager.VibrationEnabled = !SaveManager.VibrationEnabled;
                RefreshSettings();
            }, out _vibToggleLabel, 34);

            CreateGlossyButton("ThemeBtn", card.transform, _btnPurple, "ARENA: COSMIC ARCADE", Color.white, new Vector2(0f, -75f), new Vector2(680f, 108f), () =>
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
        // 7. LEVEL COMPLETE & GAME OVER
        // =========================================================================
        private void BuildLevelComplete()
        {
            _levelCompletePanel = CreatePanel("LevelCompletePanel", _root, new Color(0.02f, 0.05f, 0.14f, 0.86f));
            var card = CreateSpriteCard("LCCard", _levelCompletePanel.transform, _neonGreen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _lcTitle = CreateText("LCTitle", card.transform, "LEVEL CLEARED!", 56, NeonGreen, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(780f, 84f));
            _lcStars = CreateText("LCStars", card.transform, "3 / 3 STARS!", 58, NeonGold, TextAlignmentOptions.Center, new Vector2(0f, 275f), new Vector2(640f, 100f));

            _lcScoreVal = CreateStatTile(card.transform, "SCORE", "0", NeonCyan, new Vector2(-195f, 95f));
            _lcCoinsVal = CreateStatTile(card.transform, "COINS", "+0", NeonGold, new Vector2(195f, 95f));
            _lcComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", NeonGreen, new Vector2(-195f, -55f));
            _lcAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", Color.white, new Vector2(195f, -55f));

            CreateGlossyButton("NextLvlBtn", card.transform, _btnGreen, "NEXT LEVEL", Color.white, new Vector2(0f, -245f), new Vector2(660f, 128f), () =>
            {
                _game.StartLevel(_lastCompletedLevel + 1, SaveManager.SelectedCannon);
            }, out _, 42, enablePulse: true);

            CreateGlossyButton("LCMenuBtn", card.transform, _btnDark, "MAIN MENU", Color.white, new Vector2(0f, -395f), new Vector2(520f, 96f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 34);
        }

        private void BuildGameOver()
        {
            _gameOverPanel = CreatePanel("GameOverPanel", _root, new Color(0.08f, 0.02f, 0.08f, 0.86f));
            var card = CreateSpriteCard("GOCard", _gameOverPanel.transform, _neonCoral, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1020f));
            card.AddComponent<PanelPopIn>();

            _goTitle = CreateText("GOTitle", card.transform, "GAME OVER", 62, NeonCoral, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(760f, 88f));

            _goScoreVal = CreateStatTile(card.transform, "SCORE", "0", NeonCyan, new Vector2(-195f, 210f));
            _goCoinsVal = CreateStatTile(card.transform, "COINS SAVED", "+0", NeonGold, new Vector2(195f, 210f));
            _goComboVal = CreateStatTile(card.transform, "MAX COMBO", "x1", NeonGreen, new Vector2(-195f, 60f));
            _goAccVal   = CreateStatTile(card.transform, "ACCURACY", "0%", Color.white, new Vector2(195f, 60f));

            CreateGlossyButton("ReviveBtn", card.transform, _btnGold, "REVIVE + SHIELD", DarkInk, new Vector2(0f, -120f), new Vector2(660f, 118f), () =>
            {
                _game.RevivePlayer();
            }, out _, 38, enablePulse: true);

            CreateGlossyButton("RetryBtn", card.transform, _btnCyan, "RETRY LEVEL", DarkInk, new Vector2(0f, -260f), new Vector2(660f, 106f), () =>
            {
                _game.StartLevel(_lastFailedLevel, SaveManager.SelectedCannon);
            }, out _, 36);

            CreateGlossyButton("GOMenuBtn", card.transform, _btnDark, "MAIN MENU", Color.white, new Vector2(0f, -395f), new Vector2(520f, 94f), () =>
            {
                _game.SetScreenState(AppScreenState.MainMenu);
            }, out _, 32);
        }

        private TextMeshProUGUI CreateStatTile(Transform parent, string label, string value, Color valueColor, Vector2 pos)
        {
            var tile = CreateSpriteCard($"Stat_{label}", parent, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(360f, 124f));
            CreateText("Lbl", tile.transform, label, 22, TextSoft, TextAlignmentOptions.Center, new Vector2(0f, 30f), new Vector2(330f, 34f), outline: false);
            return CreateText("Val", tile.transform, value, 44, valueColor, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(330f, 56f));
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
            if (state == AppScreenState.Playing)
            {
                _lastDisplayedScore = 0;
                _lastComboMult = 1;
                if (_hudLevelText != null)
                {
                    var cfg = _game.CurrentLevelConfig;
                    _hudLevelText.text = $"LVL {cfg.LevelNumber} • {_game.CurrentDifficulty.Label().ToUpper()}";
                }
            }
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
            if (SaveManager.IsCannonUnlocked(_previewCannon)) SaveManager.SelectedCannon = _previewCannon;
            else if (SaveManager.UnlockCannon(_previewCannon)) SaveManager.SelectedCannon = _previewCannon;
            RefreshHangar();
        }

        private void RefreshHangar()
        {
            var spec = CannonDatabase.Get(_previewCannon);
            _game.PreviewCannonSkin(_previewCannon);

            // Rarity tier styling matching Reference Image 3!
            string rarity; Sprite borderSprite;
            if (spec.StarCost >= 300) { rarity = "LEGENDARY"; borderSprite = _neonGold; }
            else if (spec.StarCost >= 100) { rarity = "EPIC"; borderSprite = _neonMagenta; }
            else if (spec.StarCost >= 50) { rarity = "RARE"; borderSprite = _neonCyan; }
            else { rarity = "COMMON"; borderSprite = _neonDark; }

            _armoryCardBg.sprite = borderSprite;
            _armoryRarityText.text = rarity;

            _hangarTitle.text = spec.DisplayName.ToUpper();
            _hangarBonus.text = spec.BonusDescription;
            _hangarStars.text = SaveManager.TotalStars.ToString();
            _hangarCoins.text = SaveManager.TotalCoins.ToString();

            bool unlocked = SaveManager.IsCannonUnlocked(_previewCannon);
            bool equipped = SaveManager.SelectedCannon == _previewCannon;
            _armoryCheckBadge.SetActive(equipped);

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
                    kvp.Value.cost.text = $"UPGRADE {cost.Value}";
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

                Sprite cardSprite = !unlocked ? _neonDark
                    : (cfg.IsBoss ? _neonCoral : (diff == Difficulty.Easy ? _neonCyan : (diff == Difficulty.Medium ? _neonMagenta : _neonOrange)));

                var btnGo = new GameObject($"Lvl_{lvl}");
                btnGo.transform.SetParent(_levelsGridContent, false);
                var img = btnGo.AddComponent<Image>();
                img.sprite = cardSprite;
                img.type = Image.Type.Sliced;
                img.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.68f, 0.65f);

                var btn = btnGo.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game.StartLevel(captured, SaveManager.SelectedCannon));
                if (unlocked) btnGo.AddComponent<ArcadeButtonAnimator>();

                CreateText("Num", btnGo.transform, unlocked ? lvl.ToString() : $"L{lvl}", 52, unlocked ? Color.white : TextSoft, TextAlignmentOptions.Center, new Vector2(0f, 36f), new Vector2(180f, 64f));
                CreateText("Badge", btnGo.transform, LevelDatabase.GetLevelTypeBadge(cfg.LevelType), 18, cfg.IsBoss ? NeonGold : NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(195f, 32f));
                string starStr = unlocked ? $"{stars}/3 STARS" : "LOCKED";
                CreateText("Stars", btnGo.transform, starStr, 20, stars > 0 ? NeonGold : TextSoft, TextAlignmentOptions.Center, new Vector2(0f, -66f), new Vector2(190f, 34f), outline: false);
            }
        }

        private void RefreshSettings()
        {
            _soundToggleLabel.text = $"SOUND: {(SaveManager.SoundEnabled ? "ON" : "OFF")}";
            _vibToggleLabel.text = $"VIBRATION: {(SaveManager.VibrationEnabled ? "ON" : "OFF")}";
            string worldName = SaveManager.SelectedTheme switch
            {
                GameThemeId.SunsetForge => "SOLAR INFERNO",
                GameThemeId.NeonCyber => "CYBER VIOLET",
                GameThemeId.RoyalGold => "BRIGHT MEADOW",
                _ => "COSMIC ARCADE"
            };
            _themeLabel.text = $"ARENA: {worldName}";
        }

        private void HandleScoreChanged(int score, int mult)
        {
            if (_hudScoreText == null) return;
            _lastDisplayedScore = score;
            _hudScoreText.text = score.ToString("N0");
            _scorePunch = 0.24f;

            if (mult != _lastComboMult)
            {
                _lastComboMult = mult;
                if (mult > 1) _comboPunch = 0.36f;
            }
            if (mult > 1)
            {
                _hudComboText.text = mult >= 5 ? $"x{mult} FEVER!!" : $"x{mult} COMBO!";
                _hudComboText.color = mult >= 5 ? NeonCoral : (mult >= 3 ? NeonGold : NeonCyan);
            }
            else
            {
                _hudComboText.text = "";
            }
        }

        private void HandleCoinsChanged(int runCoins, int totalCoins)
        {
            if (_hudCoinsText != null) _hudCoinsText.text = runCoins.ToString();
        }

        private void HandleProgressChanged(float progress, bool hasBoss, float bossRatio)
        {
            if (_hudProgressFill != null) _hudProgressFill.fillAmount = progress;
            if (_hudBossBar != null)
            {
                _hudBossBar.SetActive(hasBoss);
                if (hasBoss && _hudBossFill != null) _hudBossFill.fillAmount = bossRatio;
            }
        }

        private void HandlePowerUpChanged(string label, float remaining, float maxDuration)
        {
            if (_hudPowerUpBar == null) return;
            if (string.IsNullOrEmpty(label) || maxDuration <= 0f)
            {
                _hudPowerUpBar.SetActive(false);
            }
            else
            {
                _hudPowerUpBar.SetActive(true);
                _hudPowerUpFill.fillAmount = Mathf.Clamp01(remaining / maxDuration);
                _hudPowerUpLabel.text = $"{label} ({remaining:0.0}s)";
            }
        }

        private void Update()
        {
            if (_hudPanel == null || !_hudPanel.activeSelf) return;

            float dt = Time.unscaledDeltaTime;
            if (_scorePunch > 0.001f && _hudScoreText != null)
            {
                _scorePunch = Mathf.Lerp(_scorePunch, 0f, 14f * dt);
                if (_scorePunch < 0.002f) _scorePunch = 0f;
                _hudScoreText.transform.localScale = Vector3.one * (1f + _scorePunch);
            }
            if (_comboPunch > 0.001f && _hudComboText != null)
            {
                _comboPunch = Mathf.Lerp(_comboPunch, 0f, 12f * dt);
                if (_comboPunch < 0.002f) _comboPunch = 0f;
                _hudComboText.transform.localScale = Vector3.one * (1f + _comboPunch);
            }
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
            img.sprite = _ribbonOrange;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            img.color = color;
            return img;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, bool outline = true)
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
                tmp.outlineWidth = 0.24f;
                tmp.outlineColor = new Color32(6, 10, 22, 235);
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
