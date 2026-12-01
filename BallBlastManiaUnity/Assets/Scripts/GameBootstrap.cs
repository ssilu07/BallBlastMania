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
    /// Cannon3DController, GameManager, and GameUIManager cleanly at startup.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Serialized URP Base Material (prevents WebGL shader stripping)")]
        public Material baseLitMaterial;

        [Header("Optional Custom 3D Cannon Prefab (from Drive reference)")]
        public GameObject customCannonPrefab;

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
            var arena = arenaGo.AddComponent<Arena3DEnvironment>();
            arena.Initialize(mainCam, SaveManager.SelectedTheme);

            var vfxGo = new GameObject("VFX3DManager");
            var vfx = vfxGo.AddComponent<VFX3DManager>();

            var audioGo = new GameObject("ProceduralAudioManager");
            var audio = audioGo.AddComponent<ProceduralAudioManager>();

            var cannonGo = new GameObject("Cannon3D");
            var cannon = cannonGo.AddComponent<Cannon3DController>();
            cannon.customCannonPrefab = customCannonPrefab;
            cannon.Initialize(SaveManager.SelectedCannon);

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.Initialize(arena, vfx, audio, cannon, mainCam);

            var uiGo = new GameObject("GameUIManager");
            var ui = uiGo.AddComponent<GameUIManager>();
            ui.Initialize(gm, arena);
        }
    }
}
