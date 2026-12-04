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
        private RectTransform _safeRoot;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        // Neon & Glossy Sprites
        private Sprite _neonDark;
        private Sprite _neonCyan;
        private Sprite _neonGold;
        private Sprite _neonMagenta;
        private Sprite _neonOrange;
        private Sprite _neonCoral;
        private Sprite _neonGreen;
        private Sprite _ribbonOrange;
        private Sprite _pillCyan;
        private Sprite _pillGold;
        private Sprite _stageRibbon;
        private Sprite _ribbonCoral;

        private Sprite _btnGreen;
        private Sprite _btnCyan;
        private Sprite _btnGold;
        private Sprite _btnCoral;
        private Sprite _btnPurple;
        private Sprite _btnDark;

        // Custom Colorful Icons
        private Sprite _iconStar;
        private Sprite _iconCyanStar;
        private Sprite _iconCoin;
        private Sprite _iconPlay;
        private Sprite _iconBolt;
        private Sprite _iconCyanBolt;
        private Sprite _iconTriple;
        private Sprite _iconShield;
        private Sprite _iconBlast;
        private Sprite _iconCoralBlast;
        private Sprite _iconCheck;
        private Material _outlinedTmpMat;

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
        private TextMeshProUGUI _menuBestText;
        private TextMeshProUGUI _menuCoinsText;
        private TextMeshProUGUI _menuPlayLabel;
        private TextMeshProUGUI _menuStageText;
        private readonly Dictionary<UpgradeCategory, (TextMeshProUGUI lvl, TextMeshProUGUI cost, Image pillBg, Button btn)> _homeUpgCards = new();

        // HUD refs
        private TextMeshProUGUI _hudLevelText;
        private TextMeshProUGUI _hudScoreText;
        private TextMeshProUGUI _hudCoinsText;
        private GameObject _hudComboPill;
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
        private GameObject _hangarConditionPanel;
        private TextMeshProUGUI _hangarConditionLabel;
        private Image _hangarConditionFill;
        private GameObject _unlockToastObj;
        private TextMeshProUGUI _unlockToastLabel;
        private float _unlockToastTimer;
        private readonly Dictionary<UpgradeCategory, (TextMeshProUGUI stat, TextMeshProUGUI lvl, TextMeshProUGUI cost, Image fill, Button btn)> _upgRows = new();

        // Levels refs
        private Transform _levelsGridContent;

        // Settings & Pause refs
        private TextMeshProUGUI _soundToggleLabel;
        private TextMeshProUGUI _vibToggleLabel;
        private TextMeshProUGUI _themeLabel;
        private TextMeshProUGUI _pauseSoundLabel;
        private TextMeshProUGUI _pauseVibLabel;
        private TextMeshProUGUI _pauseThemeLabel;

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
            BuildUnlockToast();

            _game.OnScreenStateChanged += HandleScreenChanged;
            _game.OnScoreChanged += HandleScoreChanged;
            _game.OnCoinsChanged += HandleCoinsChanged;
            _game.OnProgressChanged += HandleProgressChanged;
            _game.OnPowerUpChanged += HandlePowerUpChanged;
            _game.OnLevelCompleted += HandleLevelComplete;
            _game.OnGameOverEvent += HandleGameOver;
            _game.OnMetaStateChanged += RefreshMenuData;
            _game.OnCannonUnlocked += HandleCannonUnlocked;

            HandleScreenChanged(AppScreenState.MainMenu);
        }

        private void BuildSpriteLibrary()
        {
            Color dTop = new(0.11f, 0.16f, 0.32f, 0.94f);
            Color dBot = new(0.05f, 0.08f, 0.18f, 0.98f);
            Color pillTop = new(0.06f, 0.09f, 0.20f, 0.90f);
            Color pillBot = new(0.03f, 0.05f, 0.13f, 0.94f);

            _neonDark    = ArcadeUISprites.GetNeonCard("NDark",    dTop, dBot, new Color(0.45f, 0.65f, 0.95f, 0.70f));
            _neonCyan    = ArcadeUISprites.GetNeonCard("NCyan",    dTop, dBot, NeonCyan);
            _neonGold    = ArcadeUISprites.GetNeonCard("NGold",    dTop, dBot, NeonGold);
            _neonMagenta = ArcadeUISprites.GetNeonCard("NMag",     dTop, dBot, NeonMagenta);
            _neonOrange  = ArcadeUISprites.GetNeonCard("NOrange",  dTop, dBot, NeonOrange);
            _neonCoral   = ArcadeUISprites.GetNeonCard("NCoral",   dTop, dBot, new Color(1.00f, 0.23f, 0.42f, 1f));
            _neonGreen   = ArcadeUISprites.GetNeonCard("NGreen",   dTop, dBot, NeonGreen);
            _ribbonOrange = ArcadeUISprites.GetPill("RibbonFire",  new Color(1.00f, 0.68f, 0.08f, 0.98f), new Color(0.92f, 0.36f, 0.02f, 0.98f), new Color(1f, 0.92f, 0.45f, 1f));
            _pillCyan    = ArcadeUISprites.GetPill("PillCyan",     pillTop, pillBot, new Color(0.00f, 0.90f, 1.00f, 0.85f));
            _pillGold    = ArcadeUISprites.GetPill("PillGold",     pillTop, pillBot, new Color(1.00f, 0.78f, 0.00f, 0.85f));
            _stageRibbon = ArcadeUISprites.GetStageRibbon("StageRibbon", new Color(1.00f, 0.62f, 0.11f), new Color(1.00f, 0.23f, 0.42f), new Color(1.00f, 0.94f, 0.54f), new Color(0.55f, 0.03f, 0.16f));
            _ribbonCoral = ArcadeUISprites.GetStageRibbon("RibbonCoral", new Color(1.00f, 0.58f, 0.00f), new Color(1.00f, 0.18f, 0.48f), new Color(1.00f, 0.86f, 0.65f), new Color(0.45f, 0.04f, 0.14f));

            _btnGreen  = ArcadeUISprites.GetGlossyButton("CBtnGreen",  new Color(0.21f, 0.95f, 0.49f), new Color(0.04f, 0.66f, 0.28f), new Color(0.02f, 0.42f, 0.17f), new Color(0.53f, 0.94f, 0.67f));
            _btnCyan   = ArcadeUISprites.GetGlossyButton("CBtnCyan",   new Color(0.12f, 0.88f, 1.00f), new Color(0.02f, 0.54f, 0.92f), new Color(0.01f, 0.34f, 0.62f), new Color(0.74f, 0.96f, 1f));
            _btnGold   = ArcadeUISprites.GetGlossyButton("CBtnGold",   new Color(1.00f, 0.88f, 0.28f), new Color(1.00f, 0.58f, 0.00f), new Color(0.60f, 0.28f, 0.00f), new Color(1f, 0.94f, 0.54f));
            _btnCoral  = ArcadeUISprites.GetGlossyButton("CBtnCoral",  new Color(1.00f, 0.36f, 0.44f), new Color(0.84f, 0.12f, 0.22f), new Color(0.54f, 0.06f, 0.12f), new Color(1f, 0.78f, 0.80f));
            _btnPurple = ArcadeUISprites.GetGlossyButton("CBtnPurple", new Color(0.76f, 0.34f, 1.00f), new Color(0.46f, 0.14f, 0.88f), new Color(0.28f, 0.06f, 0.56f), new Color(0.92f, 0.78f, 1f));
            _btnDark   = ArcadeUISprites.GetGlossyButton("CBtnDark",   new Color(0.23f, 0.31f, 0.49f), new Color(0.10f, 0.14f, 0.24f), new Color(0.06f, 0.09f, 0.16f), new Color(0.60f, 0.72f, 0.92f));

            _iconStar      = ArcadeUISprites.GetStarIcon();
            _iconCyanStar  = ArcadeUISprites.GetCyanStarIcon();
            _iconCoin      = ArcadeUISprites.GetCoinIcon();
            _iconPlay      = ArcadeUISprites.GetPlayIcon();
            _iconBolt      = ArcadeUISprites.GetLightningIcon();
            _iconCyanBolt  = ArcadeUISprites.GetCyanBoltIcon();
            _iconTriple    = ArcadeUISprites.GetTripleShotIcon();
            _iconShield    = ArcadeUISprites.GetShieldIcon();
            _iconBlast     = ArcadeUISprites.GetMegaBlastIcon();
            _iconCoralBlast = ArcadeUISprites.GetCoralBlastIcon();
            _iconCheck     = ArcadeUISprites.GetCheckIcon();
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            go.AddComponent<GraphicRaycaster>();
            _root = go.GetComponent<RectTransform>();

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(_root, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            _safeRoot.anchorMin = Vector2.zero;
            _safeRoot.anchorMax = Vector2.one;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
            ApplySafeAreaIfNeeded();
        }

        private void ApplySafeAreaIfNeeded()
        {
            if (_safeRoot == null) return;
            int sw = Screen.width;
            int sh = Screen.height;
            if (sw <= 0 || sh <= 0) return;

            Rect sa = Screen.safeArea;
            if (sa == _lastSafeArea && sw == _lastScreenSize.x && sh == _lastScreenSize.y) return;

            _lastSafeArea = sa;
            _lastScreenSize = new Vector2Int(sw, sh);

            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x = Mathf.Clamp01(min.x / sw);
            min.y = Mathf.Clamp01(min.y / sh);
            max.x = Mathf.Clamp01(max.x / sw);
            max.y = Mathf.Clamp01(max.y / sh);

            _safeRoot.anchorMin = min;
            _safeRoot.anchorMax = max;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
        }

        // =========================================================================
        // 1. MAIN MENU (Exact Parity with WebGL Arcade UI Shell!)
        // =========================================================================
        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _safeRoot, Color.clear);

            Color pillLblBlue = new(0.58f, 0.77f, 0.99f, 1f);

            // Top-Left BEST Pill (cyan border + cyan star + BEST label + score)
            var bestChip = CreateSpriteCard("BestChip", _menuPanel.transform, _pillCyan, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(204f, -84f), new Vector2(316f, 112f));
            CreateIcon("BestIco", bestChip.transform, _iconCyanStar, new Vector2(-92f, 0f), new Vector2(56f, 56f));
            CreateText("BestLbl", bestChip.transform, "BEST", 21, pillLblBlue, TextAlignmentOptions.Left, new Vector2(26f, 22f), new Vector2(150f, 28f), outline: false);
            _menuBestText = CreateText("BestVal", bestChip.transform, "0", 44, Color.white, TextAlignmentOptions.Left, new Vector2(26f, -14f), new Vector2(160f, 54f));

            // Top-Right COINS Pill (gold border + coin + COINS label + total coins)
            var coinChip = CreateSpriteCard("CoinChip", _menuPanel.transform, _pillGold, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-204f, -84f), new Vector2(316f, 112f));
            CreateIcon("CoinIco", coinChip.transform, _iconCoin, new Vector2(-92f, 0f), new Vector2(56f, 56f));
            CreateText("CoinsLbl", coinChip.transform, "COINS", 21, pillLblBlue, TextAlignmentOptions.Left, new Vector2(26f, 22f), new Vector2(150f, 28f), outline: false);
            _menuCoinsText = CreateText("CoinsVal", coinChip.transform, "0", 44, Color.white, TextAlignmentOptions.Left, new Vector2(26f, -14f), new Vector2(160f, 54f));

            // Hero Lockup ("BALL BLAST\nMANIA" + orange-coral STAGE ribbon)
            var titleTmp = CreateText("TitleTop", _menuPanel.transform, "BALL BLAST\nMANIA", 104, Color.white, TextAlignmentOptions.Center, new Vector2(0f, -262f), new Vector2(940f, 220f));
            titleTmp.lineSpacing = -20f;
            titleTmp.outlineWidth = 0.28f;
            AnchorTop(titleTmp);

            var ribbon = CreateSpriteCard("HeroRibbon", _menuPanel.transform, _stageRibbon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -408f), new Vector2(490f, 68f));
            _menuStageText = CreateText("StageTxt", ribbon.transform, "STAGE 1 • EASY", 28, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 2f), new Vector2(450f, 48f));

            // Invisible 3D Cannon Tap Area (tapping the 3D Cannon opens the 20-Cannon Armory)
            var cannonTapGo = new GameObject("CannonTapArea");
            cannonTapGo.transform.SetParent(_menuPanel.transform, false);
            var ctRt = cannonTapGo.AddComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0.5f, 0f);
            ctRt.anchorMax = new Vector2(0.5f, 0f);
            ctRt.anchoredPosition = new Vector2(0f, 790f);
            ctRt.sizeDelta = new Vector2(420f, 380f);
            var ctImg = cannonTapGo.AddComponent<Image>();
            ctImg.color = new Color(1f, 1f, 1f, 0f);
            var ctBtn = cannonTapGo.AddComponent<Button>();
            ctBtn.transition = Selectable.Transition.None;
            ctBtn.onClick.AddListener(() =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            });

            // Bottom Stack: Big Emerald Play CTA + 3 Quick Upgrade Cards
            var playBtn = CreateGlossyButton("PlayBtn", _menuPanel.transform, _btnGreen, "PLAY • LVL 1", Color.white, new Vector2(0f, 504f), new Vector2(988f, 166f), () =>
            {
                _game.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
            }, out _menuPlayLabel, 58, enablePulse: true);
            AnchorBottom(playBtn);
            _menuPlayLabel.rectTransform.anchoredPosition = new Vector2(30f, 5f);
            CreateIcon("PlayIco", playBtn.transform, _iconPlay, new Vector2(-248f, 4f), new Vector2(54f, 54f));

            // 3-Column Quick Upgrade Dock cleanly aligned under Play CTA
            _homeUpgCards.Clear();
            BuildHomeUpgradeCard(UpgradeCategory.FireRate, "FIRE SPEED", _neonCyan, _iconCyanBolt, new Vector2(-336f, 214f));
            BuildHomeUpgradeCard(UpgradeCategory.Dps, "FIRE POWER", _neonCoral, _iconCoralBlast, new Vector2(0f, 214f));
            BuildHomeUpgradeCard(UpgradeCategory.CoinValue, "COIN VALUE", _neonGold, _iconCoin, new Vector2(336f, 214f));
        }

        private void BuildHomeUpgradeCard(UpgradeCategory cat, string title, Sprite cardSprite, Sprite icon, Vector2 pos)
        {
            var card = CreateSpriteCard($"HomeUpg_{cat}", _menuPanel.transform, cardSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, new Vector2(316f, 344f));
            var btn = card.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (SaveManager.TryPurchaseUpgrade(SaveManager.SelectedCannon, cat, out _))
                {
                    _game.CheckCannonUnlocks();
                    RefreshMenuData();
                }
            });
            card.AddComponent<ArcadeButtonAnimator>();

            CreateIcon("Ico", card.transform, icon, new Vector2(0f, 108f), new Vector2(68f, 68f));
            CreateText("Title", card.transform, title, 26, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 38f), new Vector2(284f, 38f), outline: false);
            var lvl = CreateText("Lvl", card.transform, "LV 0/50\n(x1.0)", 23, new Color(0.58f, 0.77f, 0.99f, 1f), TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(280f, 70f), outline: false);
            lvl.lineSpacing = -4f;

            var costPill = CreateSpriteCard("CostPill", card.transform, _btnGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -116f), new Vector2(272f, 68f));
            var pillImg = costPill.GetComponent<Image>();
            var costTxt = CreateText("Cost", costPill.transform, "20", 34, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 4f), new Vector2(246f, 48f));
            costTxt.outlineWidth = 0.28f;

            _homeUpgCards[cat] = (lvl, costTxt, pillImg, btn);
        }

        // =========================================================================
        // 2. MINIMAL IN-GAME HUD (Matches WebGL 90%+ Clear Playfield HUD!)
        // =========================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _safeRoot, Color.clear);

            // Top-Left Pause Pill
            var pauseBtn = CreateGlossyButton("PauseBtn", _hudPanel.transform, _btnDark, "II", Color.white, new Vector2(88f, -86f), new Vector2(104f, 104f), () => _game.TogglePause(), out _, 38);
            var pauseRt = pauseBtn.GetComponent<RectTransform>();
            pauseRt.anchorMin = new Vector2(0f, 1f);
            pauseRt.anchorMax = new Vector2(0f, 1f);

            // Top-Center Score Pill + Combo Chip + Wave Progress Track + Stage Label
            var scorePill = CreateSpriteCard("HudScorePill", _hudPanel.transform, _pillCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(276f, 80f));
            _hudScoreText = CreateText("HudScore", scorePill.transform, "0", 48, Color.white, TextAlignmentOptions.Center, new Vector2(-18f, 0f), new Vector2(170f, 58f));
            _hudScoreText.outlineWidth = 0.28f;

            _hudComboPill = CreateSpriteCard("ComboChip", scorePill.transform, _ribbonCoral, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(78f, 0f), new Vector2(84f, 46f));
            _hudComboText = CreateText("HudCombo", _hudComboPill.transform, "x2", 26, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 1f), new Vector2(76f, 38f));
            _hudComboPill.SetActive(false);

            var progBg = CreateSpriteCard("ProgressBg", _hudPanel.transform, _pillCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(460f, 28f));
            _hudProgressFill = CreateFillBar("ProgressFill", progBg.transform, NeonGreen);

            _hudLevelText = CreateText("HudLevel", _hudPanel.transform, "STAGE 1 • ARCADE", 22, new Color(0.73f, 0.90f, 0.99f, 1f), TextAlignmentOptions.Center, new Vector2(0f, -168f), new Vector2(680f, 36f));
            AnchorTop(_hudLevelText);

            // Top-Right Gold Coin Pill
            var coinBadge = CreateSpriteCard("HudCoinPill", _hudPanel.transform, _pillGold, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-134f, -86f), new Vector2(204f, 84f));
            CreateIcon("HudCoinIco", coinBadge.transform, _iconCoin, new Vector2(-56f, 0f), new Vector2(44f, 44f));
            _hudCoinsText = CreateText("HudCoins", coinBadge.transform, "0", 38, Color.white, TextAlignmentOptions.Center, new Vector2(26f, 0f), new Vector2(114f, 52f));

            // Dramatic Boss HP Bar
            _hudBossBar = CreateSpriteCard("BossBarBg", _hudPanel.transform, _neonCoral, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(720f, 42f));
            _hudBossFill = CreateFillBar("BossFill", _hudBossBar.transform, NeonCoral);
            CreateText("BossLbl", _hudBossBar.transform, "TITAN BOSS", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 36f));
            _hudBossBar.SetActive(false);

            // Active Power-Up Countdown Pill
            _hudPowerUpBar = CreateSpriteCard("PowerUpBar", _hudPanel.transform, _neonMagenta, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -274f), new Vector2(500f, 46f));
            _hudPowerUpFill = CreateFillBar("PowerUpFill", _hudPowerUpBar.transform, NeonMagenta);
            _hudPowerUpLabel = CreateText("PowerUpLbl", _hudPowerUpBar.transform, "TRIPLE SHOT", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, new Vector2(380f, 36f));
            _hudPowerUpBar.SetActive(false);
        }

        // =========================================================================
        // 3. PAUSE OVERLAY (Matches WebGL Pause + Quick Sound/Shake/Armory Access)
        // =========================================================================
        private void BuildPauseOverlay()
        {
            _pausePanel = CreatePanel("PausePanel", _safeRoot, new Color(0.02f, 0.04f, 0.12f, 0.80f));
            var card = CreateSpriteCard("PauseCard", _pausePanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 920f));
            card.AddComponent<PanelPopIn>();
            CreateText("PauseTitle", card.transform, "PAUSED", 64, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 360f), new Vector2(640f, 88f));

            CreateGlossyButton("ResumeBtn", card.transform, _btnGreen, "RESUME", Color.white, new Vector2(0f, 215f), new Vector2(640f, 114f), () => _game.TogglePause(), out _, 42);

            CreateGlossyButton("PauseSoundBtn", card.transform, _btnCyan, "SOUND FX: ON", Color.white, new Vector2(0f, 82f), new Vector2(640f, 102f), () =>
            {
                SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
                RefreshSettings();
            }, out _pauseSoundLabel, 34);

            CreateGlossyButton("PauseVibBtn", card.transform, _btnDark, "VIBRATION: ON", Color.white, new Vector2(0f, -44f), new Vector2(640f, 102f), () =>
            {
                SaveManager.VibrationEnabled = !SaveManager.VibrationEnabled;
                RefreshSettings();
            }, out _pauseVibLabel, 34);

            CreateGlossyButton("PauseThemeBtn", card.transform, _btnPurple, "ARENA: SUNNY MEADOW", Color.white, new Vector2(0f, -170f), new Vector2(640f, 102f), () =>
            {
                var themes = (GameThemeId[])Enum.GetValues(typeof(GameThemeId));
                int next = ((int)SaveManager.SelectedTheme + 1) % themes.Length;
                SaveManager.SelectedTheme = themes[next];
                _arena.ApplyTheme(SaveManager.SelectedTheme);
                RefreshSettings();
            }, out _pauseThemeLabel, 31);

            CreateGlossyButton("PauseArmoryBtn", card.transform, _btnGold, "CANNON ARMORY", DarkInk, new Vector2(-162f, -310f), new Vector2(308f, 106f), () =>
            {
                _previewCannon = SaveManager.SelectedCannon;
                RefreshHangar();
                _game.SetScreenState(AppScreenState.Cannons);
            }, out _, 28);

            CreateGlossyButton("MenuBtn", card.transform, _btnCoral, "HOME", Color.white, new Vector2(162f, -310f), new Vector2(308f, 106f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 34);
        }

        // =========================================================================
        // 4. ARMORY SCREEN (Safe-Area & Expand-Proof, Zero Side Clipping!)
        // =========================================================================
        private void BuildCannonsHangar()
        {
            _cannonsPanel = CreatePanel("CannonsPanel", _safeRoot, Color.clear);

            var top = CreateSpriteCard("ArmoryTop", _cannonsPanel.transform, _neonDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(980f, 104f));
            CreateGlossyButton("BackBtn", top.transform, _btnDark, "< BACK", Color.white, new Vector2(-372f, 2f), new Vector2(184f, 72f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 26);
            CreateText("ArmoryTitle", top.transform, "ARMORY", 40, Color.white, TextAlignmentOptions.Center, new Vector2(-50f, 0f), new Vector2(280f, 56f));
            CreateIcon("HStarIco", top.transform, _iconStar, new Vector2(140f, 0f), new Vector2(36f, 36f));
            _hangarStars = CreateText("HStars", top.transform, "0", 28, NeonGold, TextAlignmentOptions.Left, new Vector2(215f, 0f), new Vector2(104f, 48f));
            CreateIcon("HCoinIco", top.transform, _iconCoin, new Vector2(300f, 0f), new Vector2(36f, 36f));
            _hangarCoins = CreateText("HCoins", top.transform, "0", 28, Color.white, TextAlignmentOptions.Left, new Vector2(378f, 0f), new Vector2(104f, 48f));

            // Rarity-Bordered Cannon Showcase Header Card (Top-Anchored)
            var selector = CreateSpriteCard("CannonSelector", _cannonsPanel.transform, _neonCyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(960f, 214f));
            _armoryCardBg = selector.GetComponent<Image>();

            var rarityBadge = CreateSpriteCard("RarityBadge", selector.transform, _ribbonOrange, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(250f, 42f));
            _armoryRarityBg = rarityBadge.GetComponent<Image>();
            _armoryRarityText = CreateText("RarityTxt", rarityBadge.transform, "COMMON", 21, DarkInk, TextAlignmentOptions.Center, Vector2.zero, new Vector2(230f, 34f), outline: false);

            _armoryCheckBadge = CreateIcon("EquippedCheck", selector.transform, _iconCheck, new Vector2(416f, 72f), new Vector2(52f, 52f)).gameObject;

            CreateGlossyButton("PrevCannon", selector.transform, _btnDark, "<", Color.white, new Vector2(-392f, 2f), new Vector2(96f, 96f), () => CycleCannon(-1), out _, 44);
            CreateGlossyButton("NextCannon", selector.transform, _btnDark, ">", Color.white, new Vector2(392f, 2f), new Vector2(96f, 96f), () => CycleCannon(1), out _, 44);
            _hangarTitle = CreateText("CannonName", selector.transform, "CLASSIC", 48, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 28f), new Vector2(620f, 62f));
            _hangarBonus = CreateText("CannonBonus", selector.transform, "Balanced starter cannon", 25, NeonGold, TextAlignmentOptions.Center, new Vector2(0f, -42f), new Vector2(660f, 60f));

            _hangarActionBtn = CreateGlossyButton("EquipUnlockBtn", _cannonsPanel.transform, _btnGreen, "EQUIPPED", Color.white, new Vector2(0f, -424f), new Vector2(540f, 84f), OnCannonActionClicked, out _hangarActionText, 29);
            AnchorTop(_hangarActionBtn);

            // Unlock Condition Progress Card (shown when previewing a locked cannon)
            _hangarConditionPanel = CreateSpriteCard("ConditionPanel", _cannonsPanel.transform, _neonGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -518f), new Vector2(720f, 76f));
            _hangarConditionLabel = CreateText("CondLbl", _hangarConditionPanel.transform, "REACH LEVEL 12 (0/12)", 23, NeonGold, TextAlignmentOptions.Center, new Vector2(0f, 16f), new Vector2(680f, 34f));
            var condBarBg = CreateSpriteCard("CondBarBg", _hangarConditionPanel.transform, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(640f, 20f));
            _hangarConditionFill = CreateFillBar("CondFill", condBarBg.transform, NeonCyan);
            _hangarConditionPanel.SetActive(false);

            // Upgrades Card (Bottom-Anchored so middle 3D cannon preview stays clean on tall screens!)
            var upgPanel = CreateSpriteCard("UpgradesCard", _cannonsPanel.transform, _neonDark, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 340f), new Vector2(980f, 610f));
            CreateText("UpgTitle", upgPanel.transform, "POWER UPGRADES", 28, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, 266f), new Vector2(600f, 42f));

            UpgradeCategory[] cats = { UpgradeCategory.Dps, UpgradeCategory.FireRate, UpgradeCategory.BulletStreams, UpgradeCategory.CritChance, UpgradeCategory.BulletSpeed };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                float y = 184f - i * 102f;
                var row = CreateSpriteCard($"Row_{cat}", upgPanel.transform, _neonCyan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(920f, 90f));
                CreateText("Name", row.transform, CannonUpgrades.GetDisplayName(cat), 24, Color.white, TextAlignmentOptions.Left, new Vector2(-292f, 16f), new Vector2(280f, 36f));
                var stat = CreateText("Stat", row.transform, "x1.0", 22, NeonGreen, TextAlignmentOptions.Left, new Vector2(-292f, -18f), new Vector2(280f, 32f));

                var lvl = CreateText("Lvl", row.transform, "LV 0/10", 20, TextSoft, TextAlignmentOptions.Center, new Vector2(26f, 18f), new Vector2(220f, 32f));
                var barBg = CreateSpriteCard("UpgBarBg", row.transform, _neonDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, -16f), new Vector2(220f, 22f));
                var fill = CreateFillBar("UpgFill", barBg.transform, NeonGreen);

                var btn = CreateGlossyButton("BuyBtn", row.transform, _btnGreen, "UPGRADE 15", Color.white, new Vector2(318f, 2f), new Vector2(236f, 66f), () =>
                {
                    if (SaveManager.TryPurchaseUpgrade(_previewCannon, cat, out _))
                    {
                        _game.CheckCannonUnlocks();
                        RefreshHangar();
                        RefreshMenuData();
                    }
                }, out var costTxt, 23);

                _upgRows[cat] = (stat, lvl, costTxt, fill, btn);
            }
        }

        // =========================================================================
        // 5. LEVEL SELECT (Responsive Stretched ScrollView)
        // =========================================================================
        private void BuildLevelSelect()
        {
            _levelsPanel = CreatePanel("LevelsPanel", _safeRoot, new Color(0.04f, 0.06f, 0.16f, 0.94f));
            var top = CreateSpriteCard("LevelsTop", _levelsPanel.transform, _neonDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(980f, 104f));
            CreateGlossyButton("BackBtn", top.transform, _btnDark, "< BACK", Color.white, new Vector2(-372f, 2f), new Vector2(184f, 72f), () => _game.SetScreenState(AppScreenState.MainMenu), out _, 26);
            CreateText("LevelsTitle", top.transform, "SELECT LEVEL", 44, Color.white, TextAlignmentOptions.Center, new Vector2(60f, 0f), new Vector2(560f, 66f));

            var scrollGo = new GameObject("LevelsScroll");
            scrollGo.transform.SetParent(_levelsPanel.transform, false);
            var sRect = scrollGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0f);
            sRect.anchorMax = new Vector2(0.5f, 1f);
            sRect.offsetMin = new Vector2(-490f, 24f);
            sRect.offsetMax = new Vector2(490f, -142f);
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
            _settingsPanel = CreatePanel("SettingsPanel", _safeRoot, new Color(0.02f, 0.04f, 0.12f, 0.84f));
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
            _levelCompletePanel = CreatePanel("LevelCompletePanel", _safeRoot, new Color(0.02f, 0.05f, 0.14f, 0.86f));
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
            _gameOverPanel = CreatePanel("GameOverPanel", _safeRoot, new Color(0.08f, 0.02f, 0.08f, 0.86f));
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

        private void BuildUnlockToast()
        {
            _unlockToastObj = CreateSpriteCard("CannonUnlockToast", _safeRoot, _neonGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(840f, 92f));
            _unlockToastLabel = CreateText("UnlockToastTxt", _unlockToastObj.transform, "NEW CANNON UNLOCKED!", 30, NeonGold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(800f, 68f));
            _unlockToastObj.SetActive(false);
        }

        private void HandleCannonUnlocked(CannonType cannon)
        {
            if (_unlockToastObj == null || _unlockToastLabel == null) return;
            var spec = CannonDatabase.Get(cannon);
            _unlockToastLabel.text = $"UNLOCKED: {spec.DisplayName.ToUpper()} CANNON!";
            _unlockToastObj.SetActive(true);
            _unlockToastTimer = 4.2f;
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
            if (state == AppScreenState.LevelSelect) state = AppScreenState.MainMenu;
            _menuPanel.SetActive(state == AppScreenState.MainMenu);
            _hudPanel.SetActive(state == AppScreenState.Playing || state == AppScreenState.Paused);
            _pausePanel.SetActive(state == AppScreenState.Paused);
            _cannonsPanel.SetActive(state == AppScreenState.Cannons);
            _levelsPanel.SetActive(false);
            _settingsPanel.SetActive(state == AppScreenState.Settings);
            _levelCompletePanel.SetActive(state == AppScreenState.LevelComplete);
            _gameOverPanel.SetActive(state == AppScreenState.GameOver);

            if (state == AppScreenState.MainMenu) RefreshMenuData();
            if (state == AppScreenState.Paused) RefreshSettings();
            if (state == AppScreenState.Playing)
            {
                _lastDisplayedScore = 0;
                _lastComboMult = 1;
                if (_hudScoreText != null)
                {
                    _hudScoreText.text = "0";
                    _hudScoreText.rectTransform.anchoredPosition = Vector2.zero;
                }
                if (_hudComboPill != null) _hudComboPill.SetActive(false);
                if (_hudCoinsText != null) _hudCoinsText.text = "0";
                if (_hudProgressFill != null) _hudProgressFill.fillAmount = 0f;
                if (_hudLevelText != null)
                {
                    var cfg = _game.CurrentLevelConfig;
                    _hudLevelText.text = $"STAGE {cfg.LevelNumber} • {LevelDatabase.GetLevelTypeBadge(cfg.LevelType)}";
                }
            }
        }

        private void HandleLevelComplete(int level, int score, int stars, int coins, GameStats stats)
        {
            _lastCompletedLevel = level;
            _lcTitle.text = $"STAGE {level} CLEAR!";
            _lcStars.text = $"{stars} / 3 STARS EARNED!";
            _lcScoreVal.text = score.ToString("N0");
            _lcCoinsVal.text = $"+{coins}";
            _lcComboVal.text = $"x{Mathf.Max(1, stats.MaxCombo)}";
            _lcAccVal.text = $"{stats.Accuracy}%";
        }

        private void HandleGameOver(int level, int score, int coins, GameStats stats)
        {
            _lastFailedLevel = level;
            _goTitle.text = $"STAGE {level} FAILED";
            _goScoreVal.text = score.ToString("N0");
            _goCoinsVal.text = $"+{coins}";
            _goComboVal.text = $"x{Mathf.Max(1, stats.MaxCombo)}";
            _goAccVal.text = $"{stats.Accuracy}%";
        }

        private void RefreshMenuData()
        {
            int curLvl = SaveManager.CurrentLevel;
            var diff = LevelDatabase.GetDifficulty(curLvl);

            _menuBestText.text = SaveManager.BestOverallScore.ToString("N0");
            _menuCoinsText.text = SaveManager.TotalCoins.ToString("N0");
            _menuPlayLabel.text = $"PLAY • LVL {curLvl}";
            _menuStageText.text = $"STAGE {curLvl} • {diff.Label().ToUpper()}";

            var upg = SaveManager.GetCannonUpgrades(SaveManager.SelectedCannon);
            foreach (var kvp in _homeUpgCards)
            {
                var cat = kvp.Key;
                int lv = upg.GetLevelFor(cat);
                int max = CannonUpgrades.GetMaxLevel(cat);
                int? cost = CannonUpgrades.GetCost(cat, lv);
                kvp.Value.lvl.text = $"LV {lv}/{max}\n({upg.GetStatText(cat)})";
                if (cost.HasValue)
                {
                    bool canBuy = SaveManager.TotalCoins >= cost.Value;
                    kvp.Value.cost.text = cost.Value.ToString();
                    kvp.Value.pillBg.sprite = canBuy ? _btnGold : _btnDark;
                    kvp.Value.btn.interactable = canBuy;
                }
                else
                {
                    kvp.Value.cost.text = "MAX";
                    kvp.Value.pillBg.sprite = _btnDark;
                    kvp.Value.btn.interactable = false;
                }
            }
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
            SaveManager.CheckAndAutoUnlockCannons();
            var spec = CannonDatabase.Get(_previewCannon);
            _game.PreviewCannonSkin(_previewCannon);

            // Rarity tier styling matching Reference Image 3!
            var all = CannonDatabase.AllCannons;
            int indexNum = Array.IndexOf(all, _previewCannon) + 1;
            string rarity; Sprite borderSprite;
            if (spec.StarCost >= 600) { rarity = $"MYTHIC • {indexNum}/{all.Length}"; borderSprite = _neonCoral; }
            else if (spec.StarCost >= 350) { rarity = $"LEGENDARY • {indexNum}/{all.Length}"; borderSprite = _neonGold; }
            else if (spec.StarCost >= 175) { rarity = $"EPIC • {indexNum}/{all.Length}"; borderSprite = _neonMagenta; }
            else if (spec.StarCost >= 50) { rarity = $"RARE • {indexNum}/{all.Length}"; borderSprite = _neonCyan; }
            else { rarity = $"COMMON • {indexNum}/{all.Length}"; borderSprite = _neonDark; }

            _armoryCardBg.sprite = borderSprite;
            _armoryRarityText.text = rarity;

            _hangarTitle.text = spec.DisplayName.ToUpper();
            _hangarBonus.text = spec.BonusDescription;
            _hangarStars.text = SaveManager.TotalStars.ToString();
            _hangarCoins.text = SaveManager.TotalCoins.ToString();

            bool unlocked = SaveManager.IsCannonUnlocked(_previewCannon);
            bool equipped = SaveManager.SelectedCannon == _previewCannon;
            _armoryCheckBadge.SetActive(equipped);

            if (equipped)
            {
                _hangarActionText.text = "EQUIPPED";
                _hangarActionBtn.interactable = false;
                if (_hangarConditionPanel != null) _hangarConditionPanel.SetActive(false);
            }
            else if (unlocked)
            {
                _hangarActionText.text = "EQUIP CANNON";
                _hangarActionBtn.interactable = true;
                if (_hangarConditionPanel != null) _hangarConditionPanel.SetActive(false);
            }
            else
            {
                var (cur, target, _) = SaveManager.GetUnlockProgress(_previewCannon);
                if (_hangarConditionPanel != null)
                {
                    _hangarConditionPanel.SetActive(true);
                    _hangarConditionLabel.text = $"UNLOCK: {spec.UnlockHint.ToUpper()}  ({cur}/{target})";
                    _hangarConditionFill.fillAmount = target > 0 ? Mathf.Clamp01((float)cur / target) : 0f;
                }
                bool canBuyStars = SaveManager.TotalStars >= spec.StarCost;
                _hangarActionText.text = canBuyStars
                    ? $"FAST UNLOCK ({spec.StarCost} STARS)"
                    : $"LOCKED • OR {spec.StarCost} STARS";
                _hangarActionBtn.interactable = canBuyStars;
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
            string sfx = $"SOUND FX: {(SaveManager.SoundEnabled ? "ON" : "OFF")}";
            string vib = $"VIBRATION: {(SaveManager.VibrationEnabled ? "ON" : "OFF")}";
            string worldName = Arena3DEnvironment.GetThemeDisplayName(SaveManager.SelectedTheme);
            string arenaTxt = $"ARENA: {worldName}";

            if (_soundToggleLabel != null) _soundToggleLabel.text = sfx;
            if (_vibToggleLabel != null) _vibToggleLabel.text = vib;
            if (_themeLabel != null) _themeLabel.text = arenaTxt;

            if (_pauseSoundLabel != null) _pauseSoundLabel.text = sfx;
            if (_pauseVibLabel != null) _pauseVibLabel.text = vib;
            if (_pauseThemeLabel != null) _pauseThemeLabel.text = arenaTxt;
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
                if (_hudComboPill != null) _hudComboPill.SetActive(true);
                if (_hudComboText != null) _hudComboText.text = $"x{mult}";
                _hudScoreText.rectTransform.anchoredPosition = new Vector2(-42f, 0f);
            }
            else
            {
                if (_hudComboPill != null) _hudComboPill.SetActive(false);
                _hudScoreText.rectTransform.anchoredPosition = Vector2.zero;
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
            ApplySafeAreaIfNeeded();
            float dt = Time.unscaledDeltaTime;
            if (_unlockToastTimer > 0f)
            {
                _unlockToastTimer -= dt;
                if (_unlockToastTimer <= 0f && _unlockToastObj != null) _unlockToastObj.SetActive(false);
            }
            if (_hudPanel == null || !_hudPanel.activeSelf) return;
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
                if (_outlinedTmpMat == null)
                {
                    var preset = Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline");
                    _outlinedTmpMat = preset != null ? new Material(preset) : new Material(tmp.fontSharedMaterial);
                    _outlinedTmpMat.EnableKeyword("OUTLINE_ON");
                    _outlinedTmpMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(7, 11, 26, 255));
                    _outlinedTmpMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
                    _outlinedTmpMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
                }
                tmp.fontSharedMaterial = _outlinedTmpMat;
            }
            return tmp;
        }

        private static void AnchorTop(Component c)
        {
            if (c == null) return;
            var rt = c.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
        }

        private static void AnchorBottom(Component c)
        {
            if (c == null) return;
            var rt = c.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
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
