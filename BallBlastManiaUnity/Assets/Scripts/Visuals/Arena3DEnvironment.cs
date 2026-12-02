using BallBlastMania.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Vibrant Deep-Twilight Cosmic Arcade 3D Runway:
    /// - Rich animated parallax nebula & drifting star particles behind the playfield
    /// - Glowing metallic futuristic runway deck with neon-cyan & amber perspective side-rails
    /// - Trauma-based camera shake (trauma^2, summed sines, unscaledDeltaTime decay per game-feel skill)
    /// - Zero Physics CreatePrimitive calls (eliminates WebGL stripped-collider warnings)
    /// </summary>
    public class Arena3DEnvironment : MonoBehaviour
    {
        public const float ArenaHalfWidth = 4.5f;
        public const float GroundY = 0.0f;
        public const float TopY = 14.2f;

        private Camera _mainCamera;
        private readonly Vector3 _playCamPos = new(0f, 6.4f, -15.4f);
        private Quaternion _playCamRot;
        private readonly Vector3 _showcaseCamPos = new(0f, 2.65f, -7.6f);
        private Quaternion _showcaseCamRot;
        private bool _showcaseCamera;
        private Vector3 _baseCamPos;
        private Quaternion _baseCamRot;

        private Material _skyMat;
        private Material _deckMat;
        private Material _railCyanMat;
        private Material _railGoldMat;
        private Material _planetMat;

        private Light _keyLight;
        private Light _rimLight;
        private Transform _planet;
        private Transform _parallaxStarsNear;
        private Transform _parallaxStarsFar;

        // Trauma-based screen shake (game-feel skill)
        private float _trauma;
        private float _shakeClock;
        private const float TraumaDecayPerSec = 1.65f;
        private const float MaxShakeOffset = 0.42f;
        private const float MaxShakeRollDeg = 1.4f;

        public void Initialize(Camera mainCam, GameThemeId theme)
        {
            _mainCamera = mainCam;
            ConfigureCameraAndLighting();
            BuildCosmicRunway();
            ApplyTheme(theme);
        }

        private void ConfigureCameraAndLighting()
        {
            if (_mainCamera == null) return;

            _mainCamera.transform.position = _playCamPos;
            _mainCamera.transform.LookAt(new Vector3(0f, 6.0f, 0f));
            _playCamRot = _mainCamera.transform.rotation;

            _mainCamera.transform.position = _showcaseCamPos;
            _mainCamera.transform.LookAt(new Vector3(0f, 0.85f, 0f));
            _showcaseCamRot = _mainCamera.transform.rotation;

            _showcaseCamera = true;
            _baseCamPos = _showcaseCamPos;
            _baseCamRot = _showcaseCamRot;
            _mainCamera.transform.position = _baseCamPos;
            _mainCamera.transform.rotation = _baseCamRot;
            _mainCamera.fieldOfView = 50f;
            _mainCamera.clearFlags = CameraClearFlags.SolidColor;

            var camData = _mainCamera.GetUniversalAdditionalCameraData();
            if (camData != null) camData.renderPostProcessing = true;

            Volume existingVol = FindAnyObjectByType<Volume>();
            if (existingVol == null)
            {
                var volGo = new GameObject("GlobalPostProcessVolume");
                volGo.transform.SetParent(transform, false);
                existingVol = volGo.AddComponent<Volume>();
                existingVol.isGlobal = true;
                existingVol.priority = 1;
            }
            if (existingVol.profile == null)
            {
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.overrideState = true;
                tone.mode.value = TonemappingMode.ACES;

                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 0.90f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.65f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.72f;

                var ca = profile.Add<ColorAdjustments>(true);
                ca.saturation.overrideState = true;
                ca.saturation.value = 18f;
                ca.contrast.overrideState = true;
                ca.contrast.value = 10f;

                existingVol.profile = profile;
            }

            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional && _keyLight == null)
                    _keyLight = l;
            }
            if (_keyLight == null)
            {
                var lGo = new GameObject("KeyLight");
                lGo.transform.SetParent(transform, false);
                _keyLight = lGo.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
            }
            _keyLight.transform.rotation = Quaternion.Euler(44f, -30f, 0f);
            _keyLight.color = new Color(1.0f, 0.95f, 0.88f);
            _keyLight.intensity = 1.48f;
            _keyLight.shadows = LightShadows.Soft;

            var rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(transform, false);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.transform.rotation = Quaternion.Euler(-18f, 150f, 0f);
            _rimLight.color = new Color(0.25f, 0.82f, 1.0f);
            _rimLight.intensity = 1.0f;
            _rimLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.22f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.14f, 0.26f);
        }

        private void BuildCosmicRunway()
        {
            _skyMat = MaterialLibrary.CreateLit(Color.white, 0f, 0.05f, Color.white, 0.88f);
            _deckMat = MaterialLibrary.CreateLit(new Color(0.11f, 0.15f, 0.28f), 0.72f, 0.84f);
            _railCyanMat = MaterialLibrary.CreateLit(new Color(0.05f, 0.88f, 1f), 0.2f, 0.95f, new Color(0.05f, 0.88f, 1f), 2.8f);
            _railGoldMat = MaterialLibrary.CreateLit(new Color(1.0f, 0.68f, 0.08f), 0.2f, 0.95f, new Color(1.0f, 0.68f, 0.08f), 2.6f);
            _planetMat = MaterialLibrary.CreateLit(new Color(0.26f, 0.65f, 1.0f), 0.2f, 0.65f, new Color(0.18f, 0.58f, 1.0f), 0.85f);

            // 1. Rich Colorful Cosmic Nebula Backdrop
            CreatePart(PrimitiveType.Quad, "CosmicNebulaBackdrop", new Vector3(0f, 9.0f, 11.8f), Vector3.zero, new Vector3(44f, 34f, 1f), _skyMat);

            // 2. Futuristic Illuminated Metallic Runway Deck (y = 0.00 surface)
            CreatePart(PrimitiveType.Cube, "RunwayDeck", new Vector3(0f, -0.35f, 3.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f + 1.6f, 0.7f, 14f), _deckMat);

            // Glowing perspective runway strips receding into the nebula horizon
            CreatePart(PrimitiveType.Cube, "RunwayEdgeLeft",  new Vector3(-ArenaHalfWidth - 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.20f, 0.12f, 14f), _railCyanMat);
            CreatePart(PrimitiveType.Cube, "RunwayEdgeRight", new Vector3( ArenaHalfWidth + 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.20f, 0.12f, 14f), _railCyanMat);
            CreatePart(PrimitiveType.Cube, "RunwayCenterGlow", new Vector3(0f, 0.02f, 0.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f, 0.04f, 0.14f), _railGoldMat);

            // Futuristic low side bumper blocks along the runway
            for (int i = 0; i < 4; i++)
            {
                float z = 1.8f + i * 2.6f;
                CreatePart(PrimitiveType.Cube, $"WallL_{i}", new Vector3(-ArenaHalfWidth - 0.85f, 0.65f, z), Vector3.zero, new Vector3(1.1f, 1.4f, 1.8f), _deckMat);
                CreatePart(PrimitiveType.Cube, $"WallR_{i}", new Vector3( ArenaHalfWidth + 0.85f, 0.65f, z), Vector3.zero, new Vector3(1.1f, 1.4f, 1.8f), _deckMat);
                CreatePart(PrimitiveType.Cube, $"WallTrimL_{i}", new Vector3(-ArenaHalfWidth - 0.30f, 1.25f, z), Vector3.zero, new Vector3(0.10f, 0.10f, 1.8f), _railCyanMat);
                CreatePart(PrimitiveType.Cube, $"WallTrimR_{i}", new Vector3( ArenaHalfWidth + 0.30f, 1.25f, z), Vector3.zero, new Vector3(0.10f, 0.10f, 1.8f), _railCyanMat);
            }

            // Distant Glowing Planet in Upper-Left Cosmic Sky
            var planetGo = CreatePart(PrimitiveType.Sphere, "CosmicPlanet", new Vector3(-4.2f, 13.8f, 9.8f), Vector3.zero, Vector3.one * 3.2f, _planetMat);
            _planet = planetGo.transform;

            // Subtle Animated Parallax Star Layers (soft tiny glowing motes)
            _parallaxStarsFar = BuildStarLayer("ParallaxStarsFar", 26, 9.2f, 0.045f, new Color(0.75f, 0.90f, 1f));
            _parallaxStarsNear = BuildStarLayer("ParallaxStarsNear", 16, 7.6f, 0.065f, new Color(1f, 0.86f, 0.55f));
        }

        private Transform BuildStarLayer(string name, int count, float zDepth, float size, Color tint)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var mat = MaterialLibrary.GetCachedLit($"PStar_{name}", tint, 0.1f, 0.9f, tint, 2.2f);
            for (int i = 0; i < count; i++)
            {
                ProceduralMeshFactory.CreateMeshObject(
                    $"Star_{i}",
                    ProceduralMeshFactory.OctahedronMesh,
                    root,
                    mat,
                    new Vector3(Random.Range(-7.5f, 7.5f), Random.Range(2.5f, 17.5f), zDepth),
                    Vector3.zero,
                    Vector3.one * Random.Range(size * 0.6f, size * 1.4f));
            }
            return root;
        }

        private GameObject CreatePart(PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat)
        {
            return ProceduralMeshFactory.CreateMeshObject(name, ProceduralMeshFactory.GetPrimitiveMesh(type), transform, mat, pos, rot, scale);
        }

        private static Texture2D CreateCosmicNebulaTexture(Color topCol, Color midCol, Color horizonGlow, Color glowOrb)
        {
            const int w = 256, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color baseGrad = ny < 0.45f
                    ? Color.Lerp(horizonGlow, midCol, ny / 0.45f)
                    : Color.Lerp(midCol, topCol, (ny - 0.45f) / 0.55f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float dCenter = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.44f));
                    float nebula = Mathf.Exp(-dCenter * dCenter * 6.5f) * 0.50f;
                    Color c = Color.Lerp(baseGrad, glowOrb, nebula);
                    tex.SetPixel(x, y, c);
                }
            }

            var rng = new System.Random(42);
            for (int i = 0; i < 90; i++)
            {
                int sx = rng.Next(w);
                int sy = rng.Next(h / 2, h);
                float b = 0.45f + (float)rng.NextDouble() * 0.45f;
                tex.SetPixel(sx, sy, Color.Lerp(tex.GetPixel(sx, sy), Color.white, b));
            }

            tex.Apply();
            return tex;
        }

        public void ApplyTheme(GameThemeId theme)
        {
            Color top, mid, horizon, glowOrb, railA, railB, deck;
            switch (theme)
            {
                case GameThemeId.SunsetForge:
                    top = CannonDatabase.Hex(0x160926);
                    mid = CannonDatabase.Hex(0x4A154B);
                    horizon = CannonDatabase.Hex(0xFF5E1A);
                    glowOrb = CannonDatabase.Hex(0xFF9F1C);
                    railA = CannonDatabase.Hex(0xFF7B00);
                    railB = CannonDatabase.Hex(0xFFDD00);
                    deck = CannonDatabase.Hex(0x1E1028);
                    break;
                case GameThemeId.NeonCyber:
                    top = CannonDatabase.Hex(0x090624);
                    mid = CannonDatabase.Hex(0x2E1065);
                    horizon = CannonDatabase.Hex(0xD946EF);
                    glowOrb = CannonDatabase.Hex(0x00E5FF);
                    railA = CannonDatabase.Hex(0x00F5FF);
                    railB = CannonDatabase.Hex(0xF43F5E);
                    deck = CannonDatabase.Hex(0x130D2E);
                    break;
                case GameThemeId.RoyalGold:
                    top = CannonDatabase.Hex(0x121B46);
                    mid = CannonDatabase.Hex(0x2B1E5C);
                    horizon = CannonDatabase.Hex(0xF59E0B);
                    glowOrb = CannonDatabase.Hex(0x38BDF8);
                    railA = CannonDatabase.Hex(0xFFD700);
                    railB = CannonDatabase.Hex(0x00E5FF);
                    deck = CannonDatabase.Hex(0x141A38);
                    break;
                default: // SpaceDark -> Deep Twilight Cosmic Arcade
                    top = CannonDatabase.Hex(0x0A102E);
                    mid = CannonDatabase.Hex(0x1E1B5E);
                    horizon = CannonDatabase.Hex(0x4C1D72);
                    glowOrb = CannonDatabase.Hex(0x00B4D8);
                    railA = CannonDatabase.Hex(0x00E5FF);
                    railB = CannonDatabase.Hex(0xFFAA00);
                    deck = CannonDatabase.Hex(0x101A36);
                    break;
            }

            if (_mainCamera != null) _mainCamera.backgroundColor = top;
            if (_skyMat != null)
            {
                var tex = CreateCosmicNebulaTexture(top, mid, horizon, glowOrb);
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", tex);
                if (_skyMat.HasProperty("_MainTex")) _skyMat.SetTexture("_MainTex", tex);
                MaterialLibrary.ApplyProps(_skyMat, Color.white, 0f, 0.05f, glowOrb, 0.25f);
            }
            if (_deckMat != null) MaterialLibrary.ApplyProps(_deckMat, deck, 0.72f, 0.85f);
            if (_railCyanMat != null) MaterialLibrary.ApplyProps(_railCyanMat, railA, 0.2f, 0.95f, railA, 2.8f);
            if (_railGoldMat != null) MaterialLibrary.ApplyProps(_railGoldMat, railB, 0.2f, 0.95f, railB, 2.6f);
            if (_rimLight != null) _rimLight.color = railA;
        }

        /// <summary>
        /// Accumulates trauma in [0, 1] per game-feel skill. Shake = trauma^2, decaying in real time.
        /// </summary>
        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, amount));
        }

        public void SetShowcaseCamera(bool showcase)
        {
            _showcaseCamera = showcase;
        }

        private void Update()
        {
            // Parallax star drift & planet rotation use scaled dt (pauses during Time.timeScale = 0)
            float dt = Time.deltaTime;
            if (_planet != null) _planet.Rotate(Vector3.up, 5f * dt, Space.Self);
            DriftStars(_parallaxStarsFar, 0.14f * dt);
            DriftStars(_parallaxStarsNear, 0.28f * dt);

            // Smooth camera transition + trauma-based shake (unscaled real time)
            if (_mainCamera == null) return;
            float udt = Time.unscaledDeltaTime;
            Vector3 targetPos = _showcaseCamera ? _showcaseCamPos : _playCamPos;
            Quaternion targetRot = _showcaseCamera ? _showcaseCamRot : _playCamRot;
            _baseCamPos = Vector3.Lerp(_baseCamPos, targetPos, Mathf.Clamp01(udt * 7.5f));
            _baseCamRot = Quaternion.Slerp(_baseCamRot, targetRot, Mathf.Clamp01(udt * 7.5f));

            if (_trauma > 0.001f)
            {
                _trauma = Mathf.Max(0f, _trauma - TraumaDecayPerSec * udt);
                float strength = SaveManager.ReduceShake ? 0.35f : 1.0f;
                float shake = _trauma * _trauma * strength;
                _shakeClock += udt * 28f;

                float ox = (0.6f * Mathf.Sin(_shakeClock * 1.7f) + 0.4f * Mathf.Sin(_shakeClock * 2.9f)) * MaxShakeOffset * shake;
                float oy = (0.6f * Mathf.Sin(_shakeClock * 2.3f + 1.1f) + 0.4f * Mathf.Sin(_shakeClock * 3.1f)) * MaxShakeOffset * shake;
                float roll = (SaveManager.ReduceShake ? 0f : Mathf.Sin(_shakeClock * 1.3f) * MaxShakeRollDeg * shake);

                _mainCamera.transform.position = _baseCamPos + new Vector3(ox, oy, 0f);
                _mainCamera.transform.rotation = _baseCamRot * Quaternion.Euler(0f, 0f, roll);
            }
            else if (_trauma != 0f || _mainCamera.transform.position != _baseCamPos)
            {
                _trauma = 0f;
                _mainCamera.transform.position = _baseCamPos;
                _mainCamera.transform.rotation = _baseCamRot;
            }
        }

        private static void DriftStars(Transform layer, float dy)
        {
            if (layer == null || dy <= 0f) return;
            for (int i = 0; i < layer.childCount; i++)
            {
                var c = layer.GetChild(i);
                var p = c.localPosition;
                p.y -= dy;
                if (p.y < 1.5f) p.y = 17.5f;
                c.localPosition = p;
            }
        }
    }
}
