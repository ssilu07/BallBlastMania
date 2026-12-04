using System;
using BallBlastMania.Core;
using BallBlastMania.Data;
using BallBlastMania.UI;
using BallBlastMania.Visuals;
using UnityEngine;

namespace BallBlastMania
{
    /// <summary>
    /// Single-component scene bootstrap for BallBlastMania 3D.
    /// Wires Arena3DEnvironment, VFX3DManager, ProceduralAudioManager,
    /// Cannon3DController, GameManager, WebGLUiBridge, and GameUIManager.
    /// Also acts as the clean SendMessage target for the WebGL Arcade UI shell.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Serialized URP Base Material (prevents WebGL shader stripping)")]
        public Material baseLitMaterial;

        [Header("Optional Custom 3D Cannon Prefab (from Drive reference)")]
        public GameObject customCannonPrefab;

        private Arena3DEnvironment _arena;
        private GameManager _gm;
        private ProceduralAudioManager _audio;
        private WebGLUiBridge _webBridge;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            if (baseLitMaterial != null)
                MaterialLibrary.SetBaseLitMaterial(baseLitMaterial);

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            var arenaGo = new GameObject("Arena3DEnvironment");
            _arena = arenaGo.AddComponent<Arena3DEnvironment>();
            _arena.Initialize(mainCam, SaveManager.SelectedTheme);

            var vfxGo = new GameObject("VFX3DManager");
            var vfx = vfxGo.AddComponent<VFX3DManager>();

            var audioGo = new GameObject("ProceduralAudioManager");
            _audio = audioGo.AddComponent<ProceduralAudioManager>();

            var cannonGo = new GameObject("Cannon3D");
            var cannon = cannonGo.AddComponent<Cannon3DController>();
            cannon.customCannonPrefab = customCannonPrefab;
            cannon.Initialize(SaveManager.SelectedCannon);

            var gmGo = new GameObject("GameManager");
            _gm = gmGo.AddComponent<GameManager>();
            _gm.Initialize(_arena, vfx, _audio, cannon, mainCam);

            var bridgeGo = new GameObject("WebGLUiBridge");
            _webBridge = bridgeGo.AddComponent<WebGLUiBridge>();
            _webBridge.Initialize(_gm);

            var uiGo = new GameObject("GameUIManager");
            var ui = uiGo.AddComponent<GameUIManager>();
            ui.Initialize(_gm, _arena);

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var debugGo = new GameObject("DebugAutomationStudio");
            var debugStudio = debugGo.AddComponent<BallBlastMania.DebugTools.DebugAutomationStudio>();
            debugStudio.Initialize(_gm);
#endif
        }

        // ===== WebGL SendMessage Entry Points =====
        public void WebRequestState()
        {
            _webBridge?.EmitFullSnapshot();
        }

        public void WebStartGame()
        {
            if (_gm != null) _gm.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
        }

        public void WebStartSpecificLevel(int levelNumber)
        {
            if (_gm != null) _gm.StartLevel(Mathf.Max(1, levelNumber), SaveManager.SelectedCannon);
        }

        public void WebPlayAgain()
        {
            if (_gm != null) _gm.StartLevel(_gm.CurrentLevelConfig.LevelNumber > 0 ? _gm.CurrentLevelConfig.LevelNumber : SaveManager.CurrentLevel, SaveManager.SelectedCannon);
        }

        public void WebNextLevel()
        {
            if (_gm != null) _gm.StartLevel(SaveManager.CurrentLevel, SaveManager.SelectedCannon);
        }

        public void WebGoHome()
        {
            if (_gm != null) _gm.SetScreenState(AppScreenState.MainMenu);
        }

        public void WebPauseGame()
        {
            if (_gm != null && _gm.ScreenState == AppScreenState.Playing) _gm.PushScreen(AppScreenState.Paused);
        }

        public void WebResumeGame()
        {
            if (_gm != null && _gm.ScreenState == AppScreenState.Paused) _gm.PopScreen();
        }

        public void WebRevive()
        {
            if (_gm != null) _gm.RevivePlayer();
        }

        public void WebToggleSound()
        {
            SaveManager.SoundEnabled = !SaveManager.SoundEnabled;
            _gm?.NotifyMetaChanged();
        }

        public void WebToggleReduceShake()
        {
            SaveManager.ReduceShake = !SaveManager.ReduceShake;
            _gm?.NotifyMetaChanged();
        }

        public void WebBuyUpgrade(string key)
        {
            UpgradeCategory cat = key switch
            {
                "fireSpeed" => UpgradeCategory.FireRate,
                "firePower" => UpgradeCategory.Dps,
                "coinValue" => UpgradeCategory.CoinValue,
                _ => UpgradeCategory.Dps
            };

            if (SaveManager.TryPurchaseUpgrade(SaveManager.SelectedCannon, cat, out _))
            {
                _gm?.CheckCannonUnlocks();
                _audio?.PlayUpgrade();
                _webBridge?.EmitUpgradePop(key);
                _gm?.NotifyMetaChanged();
            }
        }

        public void WebPickMidRunPerk(string perkName)
        {
            if (_gm != null && Enum.TryParse(perkName, out MidRunPerk perk))
            {
                _gm.ApplyMidRunPerk(perk);
            }
        }

        public void WebCycleCannon(int delta)
        {
            var all = CannonDatabase.AllCannons;
            int idx = Array.IndexOf(all, SaveManager.SelectedCannon);
            for (int step = 1; step <= all.Length; step++)
            {
                int nextIdx = (idx + delta * step + all.Length * 4) % all.Length;
                var candidate = all[nextIdx];
                if (SaveManager.IsCannonUnlocked(candidate) || SaveManager.UnlockCannon(candidate))
                {
                    SaveManager.SelectedCannon = candidate;
                    _gm?.PreviewCannonSkin(candidate);
                    _audio?.PlayUpgrade();
                    _gm?.NotifyMetaChanged();
                    return;
                }
            }
        }

        public void WebCycleTheme()
        {
            var themes = (GameThemeId[])Enum.GetValues(typeof(GameThemeId));
            int idx = Array.IndexOf(themes, SaveManager.SelectedTheme);
            var next = themes[(idx + 1 + themes.Length) % themes.Length];
            SaveManager.SelectedTheme = next;
            if (_gm != null) _gm.ManualThemeLocked = true;
            _arena?.ApplyTheme(next);
            _audio?.PlayUpgrade();
            _gm?.NotifyMetaChanged();
        }
    }
}
