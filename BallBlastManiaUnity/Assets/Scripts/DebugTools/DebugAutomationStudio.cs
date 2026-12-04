#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using BallBlastMania.Core;
using BallBlastMania.Data;
using BallBlastMania.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BallBlastMania.DebugTools
{
    /// <summary>
    /// Debug-only Floating Auto-Play Studio & MP4 Recorder HUD inside BallBlastMania 3D.
    /// Completely compiled out of Release builds (#if DEVELOPMENT_BUILD || UNITY_EDITOR).
    /// </summary>
    public class DebugAutomationStudio : MonoBehaviour
    {
        private GameManager _gm;
        private readonly DebugAutoPilot3D _pilot = new();

        // States
        private bool _autoPlay;
        private bool _autoLoop = true;
        private bool _autoSkills = true;
        private DebugBotStyle _botStyle = DebugBotStyle.Pro;
        private bool _cleanRec = true;
        private bool _showYtBadge = true;
        private bool _expanded;

        private bool _isRecording;
        private int _recordingSeconds;
        private float _nativePollTimer;
        private float _autoLoopTimer;
        private AppScreenState _lastScreenState;
        private int _lastLevelSeen = -1;
        private bool _hasPendingPerk;
        private MidRunPerk _pendingPerkChoice;
        private float _pendingPerkTimer;

        // UI references
        private Canvas _canvas;
        private RectTransform _root;
        private RectTransform _safeRoot;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;
        private RectTransform _pillContainer;
        private GameObject _pillObj;
        private GameObject _panelObj;
        private GameObject _ytBadgeObj;
        private GameObject _cleanStopObj;
        private GameObject _toastObj;

        private Image _pillBg;
        private Image _statusDot;
        private Image _autoBtnBg;
        private TextMeshProUGUI _autoBtnLabel;
        private Image _recBtnBg;
        private TextMeshProUGUI _recBtnLabel;
        private TextMeshProUGUI _expandLabel;

        private TextMeshProUGUI _panelHeaderLvl;
        private Button _botToggleBtn;
        private TextMeshProUGUI _botToggleLbl;
        private Image _botToggleBg;
        private TextMeshProUGUI _styleLbl;
        private Image _styleBg;
        private TextMeshProUGUI _loopLbl;
        private Image _loopBg;
        private TextMeshProUGUI _skillsLbl;
        private Image _skillsBg;
        private TextMeshProUGUI _cleanLbl;
        private Image _cleanBg;
        private TextMeshProUGUI _badgeLbl;
        private Image _badgeBg;
        private TextMeshProUGUI _bigRecLbl;
        private Image _bigRecBg;

        private TextMeshProUGUI _ytBadgeText;
        private TextMeshProUGUI _cleanStopText;
        private TextMeshProUGUI _toastText;
        private float _toastTimer;

        private Sprite _cardDark;
        private Sprite _cardCyan;
        private Sprite _cardRed;
        private Sprite _cardGreen;
        private Sprite _btnGreen;
        private Sprite _btnBlue;
        private Sprite _btnPurple;
        private Sprite _btnOrange;
        private Sprite _btnRed;
        private Sprite _btnDark;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _recBridge;
#endif

        public void Initialize(GameManager gm)
        {
            _gm = gm;
            _gm.OnDebugAutoPilotTick += HandleAutoPilotTick;
            _gm.OnScreenStateChanged += HandleScreenChanged;
            _gm.OnMidRunPerkOffer += HandleMidRunPerkOffer;
            _gm.OnMidRunPerkApplied += _ => _hasPendingPerk = false;

            BuildSprites();
            BuildOverlayCanvas();
            RefreshUi();

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _recBridge = new AndroidJavaClass("com.royals.cannonballcrusher.debugrec.DebugRecorderBridge");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DebugAutomationStudio] Recorder bridge unavailable: {e.Message}");
            }
#endif
        }

        private void OnDestroy()
        {
            if (_gm != null)
            {
                _gm.OnDebugAutoPilotTick -= HandleAutoPilotTick;
                _gm.OnScreenStateChanged -= HandleScreenChanged;
                _gm.OnMidRunPerkOffer -= HandleMidRunPerkOffer;
            }
        }

        private void HandleMidRunPerkOffer(MidRunPerk a, MidRunPerk b)
        {
            _hasPendingPerk = true;
            _pendingPerkChoice = (a == MidRunPerk.DoubleStream || a == MidRunPerk.LightningChain) ? a : b;
            _pendingPerkTimer = 0.55f;
        }

        private void HandleAutoPilotTick(float dt)
        {
            if (!_autoPlay) return;
            _pilot.Tick(_gm, dt, _botStyle, _autoSkills);
        }

        private void HandleScreenChanged(AppScreenState state)
        {
            _lastScreenState = state;
            _autoLoopTimer = 0f;
            if (state == AppScreenState.Playing)
            {
                _pilot.Reset();
            }
            RefreshUi();
        }

        private void Update()
        {
            ApplySafeAreaIfNeeded();
            if (_gm == null) return;

            if (_hasPendingPerk && _autoPlay)
            {
                _pendingPerkTimer -= Time.unscaledDeltaTime;
                if (_pendingPerkTimer <= 0f)
                {
                    _hasPendingPerk = false;
                    _gm.ApplyMidRunPerk(_pendingPerkChoice);
                }
            }

            // Track level changes
            int curLvl = _gm.CurrentLevelConfig.LevelNumber > 0 ? _gm.CurrentLevelConfig.LevelNumber : SaveManager.CurrentLevel;
            if (curLvl != _lastLevelSeen)
            {
                _lastLevelSeen = curLvl;
                RefreshUi();
            }

            // Toast decay
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastObj != null)
                    _toastObj.SetActive(false);
            }

            // Poll native Android MediaProjection recorder state
            _nativePollTimer += Time.unscaledDeltaTime;
            if (_nativePollTimer >= 0.25f)
            {
                _nativePollTimer = 0f;
                PollNativeRecorder();
            }

            // Auto-Loop screen progression
            if (_autoPlay && _autoLoop)
            {
                if (_gm.ScreenState == AppScreenState.MainMenu)
                {
                    _autoLoopTimer += Time.unscaledDeltaTime;
                    if (_autoLoopTimer >= 0.8f)
                    {
                        _autoLoopTimer = 0f;
                        if (SaveManager.GetDailyRewardAmount() > 0) SaveManager.ClaimDailyReward();
                        _gm.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
                    }
                }
                else if (_gm.ScreenState == AppScreenState.LevelComplete)
                {
                    _autoLoopTimer += Time.unscaledDeltaTime;
                    if (_autoLoopTimer >= 2.0f)
                    {
                        _autoLoopTimer = 0f;
                        _gm.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
                    }
                }
                else if (_gm.ScreenState == AppScreenState.GameOver)
                {
                    _autoLoopTimer += Time.unscaledDeltaTime;
                    if (_autoLoopTimer >= 1.5f)
                    {
                        _autoLoopTimer = 0f;
                        int retryLvl = _gm.CurrentLevelConfig.LevelNumber > 0 ? _gm.CurrentLevelConfig.LevelNumber : SaveManager.CurrentLevel;
                        _gm.StartLevel(retryLvl, SaveManager.SelectedCannon);
                    }
                }
                else
                {
                    _autoLoopTimer = 0f;
                }
            }
            else
            {
                _autoLoopTimer = 0f;
            }
        }

        private void PollNativeRecorder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_recBridge == null) return;
            try
            {
                bool rec = _recBridge.CallStatic<bool>("isRecording");
                int secs = _recBridge.CallStatic<int>("getElapsedSeconds");
                string evt = _recBridge.CallStatic<string>("consumeLastEvent");

                bool dirty = (rec != _isRecording) || (secs != _recordingSeconds);
                _isRecording = rec;
                _recordingSeconds = secs;
                if (dirty) RefreshUi();

                if (!string.IsNullOrEmpty(evt))
                {
                    ShowToast(evt);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DebugAutomationStudio] Poll failed: {e.Message}");
            }
#endif
        }

        private void ToggleAutoPlay()
        {
            _autoPlay = !_autoPlay;
            _autoLoopTimer = 0f;
            _pilot.Reset();
            ShowToast(_autoPlay ? $"Auto-Pilot ON ({_botStyle})" : "Auto-Pilot OFF");
            RefreshUi();
        }

        private void ToggleRecording()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_recBridge == null)
            {
                ShowToast("Recorder bridge unavailable");
                return;
            }
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (_isRecording)
                {
                    _recBridge.CallStatic("stopRecording", activity);
                    ShowToast("Stopping & saving MP4...");
                }
                else
                {
                    _expanded = false;
                    _recBridge.CallStatic("startRecording", activity);
                }
                RefreshUi();
            }
            catch (Exception e)
            {
                ShowToast($"Rec error: {e.Message}");
            }
#else
            _isRecording = !_isRecording;
            _recordingSeconds = 0;
            if (_isRecording) _expanded = false;
            ShowToast(_isRecording ? "Editor Preview: REC ON (Build Android APK for MP4)" : "Editor Preview: REC OFF");
            RefreshUi();
#endif
        }

        private void JumpToLevel(int targetLevel)
        {
            int lvl = Mathf.Max(1, targetLevel);
            SaveManager.CurrentLevel = lvl;
            _gm.StartLevel(lvl, SaveManager.SelectedCannon);
            ShowToast($"Jumped to Level {lvl}");
            RefreshUi();
        }

        private void MaxCosmicCannon()
        {
            SaveManager.AddStars(8000);
            SaveManager.AddCoins(250000);
            foreach (var ct in CannonDatabase.AllCannons)
            {
                SaveManager.ForceUnlockCannon(ct);
                var cu = SaveManager.GetCannonUpgrades(ct);
                cu.DpsLevel = Mathf.Max(cu.DpsLevel, 25);
                cu.FireRateLevel = Mathf.Max(cu.FireRateLevel, 25);
                cu.BulletStreamsLevel = UpgradeDataMax(UpgradeCategory.BulletStreams);
                cu.CritChanceLevel = UpgradeDataMax(UpgradeCategory.CritChance);
                cu.BulletSpeedLevel = UpgradeDataMax(UpgradeCategory.BulletSpeed);
                cu.CoinValueLevel = Mathf.Max(cu.CoinValueLevel, 15);
                SaveManager.SaveCannonUpgrades(ct, cu);
            }
            SaveManager.SelectedCannon = CannonType.QuantumNova;
            _gm.HotSwapCannon(CannonType.QuantumNova);
            ShowToast("All 20 Cannons Unlocked & Maxed!");
        }

        private void CycleNextCannonDebug()
        {
            var all = CannonDatabase.AllCannons;
            int idx = Array.IndexOf(all, SaveManager.SelectedCannon);
            var next = all[(idx + 1) % all.Length];
            if (!SaveManager.IsCannonUnlocked(next))
            {
                SaveManager.ForceUnlockCannon(next);
            }
            SaveManager.SelectedCannon = next;
            _gm.HotSwapCannon(next);
            ShowToast($"Cannon: {CannonDatabase.Get(next).DisplayName}");
        }

        private static int UpgradeDataMax(UpgradeCategory cat) => CannonUpgrades.GetMaxLevel(cat);

        private void ShowToast(string msg)
        {
            if (_toastObj == null || _toastText == null) return;
            _toastText.text = msg;
            _toastObj.SetActive(true);
            _toastTimer = 3.6f;
        }

        // =====================================================================
        // UI CONSTRUCTION (Dark Glass Sleek Debug Overlay)
        // =====================================================================
        private void BuildSprites()
        {
            Color darkTop = new(0.07f, 0.11f, 0.20f, 0.94f);
            Color darkBot = new(0.03f, 0.06f, 0.12f, 0.96f);

            _cardDark = ArcadeUISprites.GetNeonCard("DbgDark", darkTop, darkBot, new Color(0.35f, 0.55f, 0.85f, 0.85f), 26);
            _cardCyan = ArcadeUISprites.GetNeonCard("DbgCyan", darkTop, darkBot, new Color(0.10f, 0.85f, 1.0f, 0.95f), 26);
            _cardRed = ArcadeUISprites.GetNeonCard("DbgRed", new Color(0.24f, 0.05f, 0.08f, 0.94f), darkBot, new Color(1.0f, 0.24f, 0.30f, 0.95f), 26);
            _cardGreen = ArcadeUISprites.GetNeonCard("DbgGreen", new Color(0.05f, 0.22f, 0.12f, 0.94f), darkBot, new Color(0.18f, 0.95f, 0.45f, 0.95f), 26);

            _btnGreen = ArcadeUISprites.GetGlossyButton("DbgBGreen", new Color(0.18f, 0.88f, 0.42f), new Color(0.06f, 0.58f, 0.24f), new Color(0.02f, 0.36f, 0.14f), new Color(0.65f, 1f, 0.78f));
            _btnBlue = ArcadeUISprites.GetGlossyButton("DbgBBlue", new Color(0.14f, 0.72f, 0.98f), new Color(0.04f, 0.44f, 0.82f), new Color(0.02f, 0.26f, 0.52f), new Color(0.65f, 0.92f, 1f));
            _btnPurple = ArcadeUISprites.GetGlossyButton("DbgBPurp", new Color(0.68f, 0.32f, 0.96f), new Color(0.42f, 0.14f, 0.78f), new Color(0.24f, 0.06f, 0.48f), new Color(0.88f, 0.72f, 1f));
            _btnOrange = ArcadeUISprites.GetGlossyButton("DbgBOrange", new Color(1.00f, 0.58f, 0.12f), new Color(0.88f, 0.34f, 0.04f), new Color(0.56f, 0.18f, 0.02f), new Color(1f, 0.88f, 0.62f));
            _btnRed = ArcadeUISprites.GetGlossyButton("DbgBRed", new Color(0.96f, 0.26f, 0.32f), new Color(0.74f, 0.10f, 0.16f), new Color(0.46f, 0.04f, 0.08f), new Color(1f, 0.72f, 0.76f));
            _btnDark = ArcadeUISprites.GetGlossyButton("DbgBDark", new Color(0.18f, 0.24f, 0.36f), new Color(0.10f, 0.14f, 0.24f), new Color(0.05f, 0.08f, 0.14f), new Color(0.48f, 0.64f, 0.88f));
        }

        private void BuildOverlayCanvas()
        {
            var go = new GameObject("DebugStudioCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            go.AddComponent<GraphicRaycaster>();
            _root = go.GetComponent<RectTransform>();

            var safeGo = new GameObject("DebugSafeRoot");
            safeGo.transform.SetParent(_root, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            _safeRoot.anchorMin = Vector2.zero;
            _safeRoot.anchorMax = Vector2.one;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
            ApplySafeAreaIfNeeded();

            // Draggable Floating Container (placed cleanly in open upper-left sky below top UI)
            var containerGo = new GameObject("FloatingContainer");
            containerGo.transform.SetParent(_safeRoot, false);
            _pillContainer = containerGo.AddComponent<RectTransform>();
            _pillContainer.anchorMin = new Vector2(0.5f, 1f);
            _pillContainer.anchorMax = new Vector2(0.5f, 1f);
            _pillContainer.pivot = new Vector2(0f, 0.5f);
            _pillContainer.anchoredPosition = new Vector2(-505f, -515f);
            _pillContainer.sizeDelta = new Vector2(465f, 82f);

            // Compact Draggable Pill
            _pillObj = new GameObject("DebugPill");
            _pillObj.transform.SetParent(_pillContainer, false);
            var pillRt = _pillObj.AddComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0f, 0.5f);
            pillRt.anchorMax = new Vector2(0f, 0.5f);
            pillRt.pivot = new Vector2(0f, 0.5f);
            pillRt.anchoredPosition = Vector2.zero;
            pillRt.sizeDelta = new Vector2(465f, 82f);

            _pillBg = _pillObj.AddComponent<Image>();
            _pillBg.sprite = _cardDark;
            _pillBg.type = Image.Type.Sliced;

            var drag = _pillObj.AddComponent<DebugPillDragger>();
            drag.target = _pillContainer;

            // Status Dot
            var dotGo = new GameObject("StatusDot");
            dotGo.transform.SetParent(_pillObj.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchoredPosition = new Vector2(-194f, 0f);
            dotRt.sizeDelta = new Vector2(22f, 22f);
            _statusDot = dotGo.AddComponent<Image>();
            _statusDot.sprite = _btnDark;
            _statusDot.color = Color.gray;

            // AUTO quick toggle
            (_, _autoBtnLabel, _autoBtnBg) = MakeBtn("PillAuto", _pillObj.transform, _btnDark, "AUTO", 23f,
                new Vector2(-95f, 0f), new Vector2(142f, 56f), ToggleAutoPlay);

            // REC quick toggle
            (_, _recBtnLabel, _recBtnBg) = MakeBtn("PillRec", _pillObj.transform, _btnDark, "● REC", 23f,
                new Vector2(62f, 0f), new Vector2(148f, 56f), ToggleRecording);

            // Expand button
            (_, _expandLabel, _) = MakeBtn("PillExpand", _pillObj.transform, _btnDark, "BOT+", 21f,
                new Vector2(180f, 0f), new Vector2(76f, 56f), () =>
                {
                    _expanded = !_expanded;
                    RefreshUi();
                });

            // Expanded Studio Panel (anchored below pill)
            _panelObj = new GameObject("StudioPanel");
            _panelObj.transform.SetParent(_pillContainer, false);
            var panRt = _panelObj.AddComponent<RectTransform>();
            panRt.anchorMin = new Vector2(0f, 0.5f);
            panRt.anchorMax = new Vector2(0f, 0.5f);
            panRt.pivot = new Vector2(0f, 1f);
            panRt.anchoredPosition = new Vector2(0f, -52f);
            panRt.sizeDelta = new Vector2(560f, 595f);

            var panImg = _panelObj.AddComponent<Image>();
            panImg.sprite = _cardCyan;
            panImg.type = Image.Type.Sliced;

            MakeTxt("Header", _panelObj.transform, "DEBUG AUTO STUDIO", 24f, new Color(0.22f, 0.85f, 1f),
                TextAlignmentOptions.Left, new Vector2(-95f, 258f), new Vector2(320f, 38f));
            _panelHeaderLvl = MakeTxt("LvlBadge", _panelObj.transform, "LVL 1", 23f, new Color(1f, 0.84f, 0.2f),
                TextAlignmentOptions.Right, new Vector2(175f, 258f), new Vector2(160f, 38f));

            // Row 1: BOT + STYLE
            (_botToggleBtn, _botToggleLbl, _botToggleBg) = MakeBtn("BotBtn", _panelObj.transform, _btnDark, "BOT: OFF", 22f,
                new Vector2(-130f, 196f), new Vector2(246f, 58f), ToggleAutoPlay);
            (_, _styleLbl, _styleBg) = MakeBtn("StyleBtn", _panelObj.transform, _btnBlue, "STYLE: PRO", 22f,
                new Vector2(130f, 196f), new Vector2(246f, 58f), () =>
                {
                    _botStyle = _botStyle == DebugBotStyle.Pro ? DebugBotStyle.Chill : DebugBotStyle.Pro;
                    ShowToast($"Bot Style: {_botStyle}");
                    RefreshUi();
                });

            // Row 2: AUTO LOOP + AUTO SKILLS
            (_, _loopLbl, _loopBg) = MakeBtn("LoopBtn", _panelObj.transform, _btnPurple, "AUTO LOOP: ON", 21f,
                new Vector2(-130f, 126f), new Vector2(246f, 58f), () =>
                {
                    _autoLoop = !_autoLoop;
                    RefreshUi();
                });
            (_, _skillsLbl, _skillsBg) = MakeBtn("SkillsBtn", _panelObj.transform, _btnBlue, "SKILLS: ON", 21f,
                new Vector2(130f, 126f), new Vector2(246f, 58f), () =>
                {
                    _autoSkills = !_autoSkills;
                    RefreshUi();
                });

            // Row 3: CLEAN REC + YT BADGE
            (_, _cleanLbl, _cleanBg) = MakeBtn("CleanBtn", _panelObj.transform, _btnOrange, "CLEAN REC: ON", 20f,
                new Vector2(-130f, 56f), new Vector2(246f, 58f), () =>
                {
                    _cleanRec = !_cleanRec;
                    RefreshUi();
                });
            (_, _badgeLbl, _badgeBg) = MakeBtn("BadgeBtn", _panelObj.transform, _btnPurple, "YT BADGE: ON", 20f,
                new Vector2(130f, 56f), new Vector2(246f, 58f), () =>
                {
                    _showYtBadge = !_showYtBadge;
                    RefreshUi();
                });

            // Big MP4 Record Button
            (_, _bigRecLbl, _bigRecBg) = MakeBtn("BigRecBtn", _panelObj.transform, _btnOrange, "RECORD YOUTUBE MP4", 24f,
                new Vector2(0f, -22f), new Vector2(506f, 68f), ToggleRecording);

            // Quick Level Jumpers
            MakeTxt("JumpHdr", _panelObj.transform, "QUICK LEVEL JUMP (FOR VIDEOS)", 18f, new Color(0.65f, 0.78f, 0.94f),
                TextAlignmentOptions.Center, new Vector2(0f, -80f), new Vector2(500f, 30f));

            MakeBtn("JmpM1", _panelObj.transform, _btnDark, "-1", 22f, new Vector2(-202f, -128f), new Vector2(92f, 56f),
                () => JumpToLevel(GetCurrentLevelSafe() - 1));
            MakeBtn("JmpP1", _panelObj.transform, _btnDark, "+1", 22f, new Vector2(-101f, -128f), new Vector2(92f, 56f),
                () => JumpToLevel(GetCurrentLevelSafe() + 1));
            MakeBtn("JmpP5", _panelObj.transform, _btnDark, "+5", 22f, new Vector2(0f, -128f), new Vector2(92f, 56f),
                () => JumpToLevel(GetCurrentLevelSafe() + 5));
            MakeBtn("JmpBoss", _panelObj.transform, _btnRed, "BOSS", 20f, new Vector2(101f, -128f), new Vector2(96f, 56f),
                () => JumpToLevel(((GetCurrentLevelSafe() / 5) + 1) * 5));
            MakeBtn("JmpFerris", _panelObj.transform, _btnBlue, "PYRAMID", 17f, new Vector2(204f, -128f), new Vector2(96f, 56f),
                () => JumpToLevel(3)); // Crystal Pyramid showcase level

            // Unlock All 20 + Hot-Swap Cannon Showcase buttons
            MakeBtn("MaxCannonBtn", _panelObj.transform, _btnPurple, "UNLOCK ALL 20 CANNONS", 20f,
                new Vector2(-88f, -206f), new Vector2(330f, 64f), MaxCosmicCannon);
            MakeBtn("NextSkinBtn", _panelObj.transform, _btnBlue, "SKIN >", 20f,
                new Vector2(168f, -206f), new Vector2(164f, 64f), CycleNextCannonDebug);

            // YouTube Clean-Mode Badge (Top Center)
            _ytBadgeObj = new GameObject("YtAutoBadge");
            _ytBadgeObj.transform.SetParent(_safeRoot, false);
            var ytRt = _ytBadgeObj.AddComponent<RectTransform>();
            ytRt.anchorMin = new Vector2(0.5f, 1f);
            ytRt.anchorMax = new Vector2(0.5f, 1f);
            ytRt.anchoredPosition = new Vector2(0f, -68f);
            ytRt.sizeDelta = new Vector2(360f, 48f);
            var ytImg = _ytBadgeObj.AddComponent<Image>();
            ytImg.sprite = _cardCyan;
            ytImg.type = Image.Type.Sliced;
            _ytBadgeText = MakeTxt("YtBadgeTxt", _ytBadgeObj.transform, "AUTO-PILOT • LVL 1", 22f, Color.white,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(340f, 40f));

            // Clean-Mode Micro Stop Pill (Bottom Left)
            _cleanStopObj = new GameObject("CleanStopPill");
            _cleanStopObj.transform.SetParent(_safeRoot, false);
            var csRt = _cleanStopObj.AddComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0f, 0f);
            csRt.anchorMax = new Vector2(0f, 0f);
            csRt.anchoredPosition = new Vector2(138f, 56f);
            csRt.sizeDelta = new Vector2(228f, 54f);
            var csImg = _cleanStopObj.AddComponent<Image>();
            csImg.sprite = _cardRed;
            csImg.type = Image.Type.Sliced;
            var csBtn = _cleanStopObj.AddComponent<Button>();
            csBtn.onClick.AddListener(ToggleRecording);
            _cleanStopText = MakeTxt("CleanStopTxt", _cleanStopObj.transform, "● 0:00 STOP", 21f, Color.white,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(210f, 42f));

            // Bottom Status Toast
            _toastObj = new GameObject("DebugToast");
            _toastObj.transform.SetParent(_safeRoot, false);
            var tRt = _toastObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0f);
            tRt.anchorMax = new Vector2(0.5f, 0f);
            tRt.anchoredPosition = new Vector2(0f, 130f);
            tRt.sizeDelta = new Vector2(860f, 66f);
            var tImg = _toastObj.AddComponent<Image>();
            tImg.sprite = _cardCyan;
            tImg.type = Image.Type.Sliced;
            _toastText = MakeTxt("ToastTxt", _toastObj.transform, "", 24f, Color.white,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(820f, 54f));
            _toastObj.SetActive(false);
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

        private int GetCurrentLevelSafe()
        {
            if (_gm != null && _gm.CurrentLevelConfig.LevelNumber > 0)
                return _gm.CurrentLevelConfig.LevelNumber;
            return SaveManager.CurrentLevel;
        }

        private void RefreshUi()
        {
            if (_pillObj == null) return;

            int curLvl = GetCurrentLevelSafe();
            bool hideControlsForCleanRec = _isRecording && _cleanRec;

            _pillObj.SetActive(!hideControlsForCleanRec);
            _panelObj.SetActive(!hideControlsForCleanRec && _expanded);

            _ytBadgeObj.SetActive(hideControlsForCleanRec && _showYtBadge && _autoPlay);
            if (_ytBadgeText != null) _ytBadgeText.text = $"AUTO-PILOT • LVL {curLvl}";

            _cleanStopObj.SetActive(hideControlsForCleanRec);
            if (_cleanStopText != null) _cleanStopText.text = $"● {FmtTime(_recordingSeconds)} STOP";

            if (_pillBg != null)
            {
                _pillBg.sprite = _isRecording ? _cardRed : (_autoPlay ? _cardGreen : _cardDark);
            }
            if (_statusDot != null)
            {
                _statusDot.color = _isRecording
                    ? new Color(1f, 0.25f, 0.25f)
                    : (_autoPlay ? new Color(0.2f, 0.95f, 0.45f) : new Color(0.55f, 0.65f, 0.8f));
            }
            if (_autoBtnBg != null) _autoBtnBg.sprite = _autoPlay ? _btnGreen : _btnDark;
            if (_autoBtnLabel != null) _autoBtnLabel.text = _autoPlay ? "AUTO ON" : "AUTO";

            if (_recBtnBg != null) _recBtnBg.sprite = _isRecording ? _btnRed : _btnDark;
            if (_recBtnLabel != null) _recBtnLabel.text = _isRecording ? $"■ {FmtTime(_recordingSeconds)}" : "● REC";
            if (_expandLabel != null) _expandLabel.text = _expanded ? "HIDE" : "BOT+";

            if (_panelHeaderLvl != null) _panelHeaderLvl.text = $"LVL {curLvl}";
            if (_botToggleBg != null) _botToggleBg.sprite = _autoPlay ? _btnGreen : _btnDark;
            if (_botToggleLbl != null) _botToggleLbl.text = _autoPlay ? "BOT: ON" : "BOT: OFF";

            if (_styleBg != null) _styleBg.sprite = _botStyle == DebugBotStyle.Pro ? _btnBlue : _btnDark;
            if (_styleLbl != null) _styleLbl.text = $"STYLE: {_botStyle.ToString().ToUpper()}";

            if (_loopBg != null) _loopBg.sprite = _autoLoop ? _btnPurple : _btnDark;
            if (_loopLbl != null) _loopLbl.text = _autoLoop ? "AUTO LOOP: ON" : "AUTO LOOP: OFF";

            if (_skillsBg != null) _skillsBg.sprite = _autoSkills ? _btnBlue : _btnDark;
            if (_skillsLbl != null) _skillsLbl.text = _autoSkills ? "SKILLS: ON" : "SKILLS: OFF";

            if (_cleanBg != null) _cleanBg.sprite = _cleanRec ? _btnOrange : _btnDark;
            if (_cleanLbl != null) _cleanLbl.text = _cleanRec ? "CLEAN REC: ON" : "CLEAN REC: OFF";

            if (_badgeBg != null) _badgeBg.sprite = _showYtBadge ? _btnPurple : _btnDark;
            if (_badgeLbl != null) _badgeLbl.text = _showYtBadge ? "YT BADGE: ON" : "YT BADGE: OFF";

            if (_bigRecBg != null) _bigRecBg.sprite = _isRecording ? _btnRed : _btnOrange;
            if (_bigRecLbl != null) _bigRecLbl.text = _isRecording ? $"STOP & SAVE MP4 ({FmtTime(_recordingSeconds)})" : "RECORD YOUTUBE MP4";
        }

        private static string FmtTime(int secs) => $"{secs / 60}:{secs % 60:00}";

        private (Button btn, TextMeshProUGUI lbl, Image bg) MakeBtn(
            string name, Transform parent, Sprite sprite, string label, float fontSize,
            Vector2 pos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;

            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var lbl = MakeTxt("Lbl", go.transform, label, fontSize, Color.white, TextAlignmentOptions.Center,
                new Vector2(0f, 3f), size - new Vector2(12f, 10f));
            return (btn, lbl, img);
        }

        private TextMeshProUGUI MakeTxt(
            string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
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
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineWidth = 0.2f;
            tmp.outlineColor = new Color32(6, 10, 22, 235);
            return tmp;
        }
    }

    public class DebugPillDragger : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public RectTransform target;
        private Vector2 _startPos;
        private Vector2 _pointerStart;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (target == null) return;
            _startPos = target.anchoredPosition;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                target.parent as RectTransform, eventData.position, eventData.pressEventCamera, out _pointerStart);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (target == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    target.parent as RectTransform, eventData.position, eventData.pressEventCamera, out Vector2 cur))
            {
                Vector2 next = _startPos + (cur - _pointerStart);
                next.x = Mathf.Clamp(next.x, -525f, 65f);
                next.y = Mathf.Clamp(next.y, -1720f, -52f);
                target.anchoredPosition = next;
            }
        }
    }
}
#endif
