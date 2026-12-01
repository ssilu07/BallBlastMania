using BallBlastMania.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Vibrant Colorful Cosmic Sci-Fi Arcade Runway matching the user's reference screenshots:
    /// - Rich deep-indigo -> royal-purple -> blazing-amber/cyan nebula backdrop gradient (procedural Texture2D)
    /// - Glowing metallic futuristic runway deck with neon-cyan & amber perspective side-rails
    /// - Glowing distant planet + soft atmospheric lighting (zero weird floating white cubes!)
    /// - Supports 4 vibrant switchable themes in Settings (CosmicArcade default, SolarInferno, CyberViolet, BrightMeadow)
    /// </summary>
    public class Arena3DEnvironment : MonoBehaviour
    {
        public const float ArenaHalfWidth = 4.5f;
        public const float GroundY = 0.0f;
        public const float TopY = 14.2f;

        private Camera _mainCamera;
        private readonly Vector3 _baseCamPos = new(0f, 6.4f, -15.2f);
        private Quaternion _baseCamRot;

        private Material _skyMat;
        private Material _deckMat;
        private Material _railCyanMat;
        private Material _railGoldMat;
        private Material _planetMat;

        private Light _keyLight;
        private Light _rimLight;
        private Transform _planet;
        private float _shakeIntensity;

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

            _mainCamera.transform.position = _baseCamPos;
            _mainCamera.transform.LookAt(new Vector3(0f, 6.0f, 0f));
            _baseCamRot = _mainCamera.transform.rotation;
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
            _keyLight.intensity = 1.45f;
            _keyLight.shadows = LightShadows.Soft;

            var rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(transform, false);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.transform.rotation = Quaternion.Euler(-18f, 150f, 0f);
            _rimLight.color = new Color(0.25f, 0.80f, 1.0f);
            _rimLight.intensity = 0.95f;
            _rimLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.22f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.14f, 0.26f);
        }

        private void BuildCosmicRunway()
        {
            _skyMat = MaterialLibrary.CreateLit(Color.white, 0f, 0.05f, Color.white, 0.85f);
            _deckMat = MaterialLibrary.CreateLit(new Color(0.11f, 0.15f, 0.28f), 0.72f, 0.84f);
            _railCyanMat = MaterialLibrary.CreateLit(new Color(0.05f, 0.88f, 1f), 0.2f, 0.95f, new Color(0.05f, 0.88f, 1f), 2.8f);
            _railGoldMat = MaterialLibrary.CreateLit(new Color(1.0f, 0.68f, 0.08f), 0.2f, 0.95f, new Color(1.0f, 0.68f, 0.08f), 2.6f);
            _planetMat = MaterialLibrary.CreateLit(new Color(0.22f, 0.62f, 1.0f), 0.2f, 0.65f, new Color(0.18f, 0.58f, 1.0f), 0.75f);

            // 1. Rich Colorful Cosmic Nebula Backdrop
            CreatePart(PrimitiveType.Quad, "CosmicNebulaBackdrop", new Vector3(0f, 9.0f, 11.8f), Vector3.zero, new Vector3(44f, 34f, 1f), _skyMat);

            // 2. Futuristic Illuminated Metallic Runway Deck (y = 0.00 surface)
            CreatePart(PrimitiveType.Cube, "RunwayDeck", new Vector3(0f, -0.35f, 3.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f + 1.6f, 0.7f, 14f), _deckMat);

            // Glowing perspective runway strips receding into the nebula horizon!
            CreatePart(PrimitiveType.Cube, "RunwayEdgeLeft",  new Vector3(-ArenaHalfWidth - 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.20f, 0.12f, 14f), _railCyanMat);
            CreatePart(PrimitiveType.Cube, "RunwayEdgeRight", new Vector3( ArenaHalfWidth + 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.20f, 0.12f, 14f), _railCyanMat);
            CreatePart(PrimitiveType.Cube, "RunwayCenterGlow", new Vector3(0f, 0.02f, 0.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f, 0.04f, 0.14f), _railGoldMat);

            // Futuristic low side bumper blocks along the runway (like Image 1 & 2!)
            for (int i = 0; i < 4; i++)
            {
                float z = 1.8f + i * 2.6f;
                CreatePart(PrimitiveType.Cube, $"WallL_{i}", new Vector3(-ArenaHalfWidth - 0.85f, 0.65f, z), Vector3.zero, new Vector3(1.1f, 1.4f, 1.8f), _deckMat);
                CreatePart(PrimitiveType.Cube, $"WallR_{i}", new Vector3( ArenaHalfWidth + 0.85f, 0.65f, z), Vector3.zero, new Vector3(1.1f, 1.4f, 1.8f), _deckMat);
                CreatePart(PrimitiveType.Cube, $"WallTrimL_{i}", new Vector3(-ArenaHalfWidth - 0.30f, 1.25f, z), Vector3.zero, new Vector3(0.10f, 0.10f, 1.8f), _railCyanMat);
                CreatePart(PrimitiveType.Cube, $"WallTrimR_{i}", new Vector3( ArenaHalfWidth + 0.30f, 1.25f, z), Vector3.zero, new Vector3(0.10f, 0.10f, 1.8f), _railCyanMat);
            }

            // Distant Glowing Planet in Upper-Left Cosmic Sky (just like Images 1-4!)
            var planetGo = CreatePart(PrimitiveType.Sphere, "CosmicPlanet", new Vector3(-8.2f, 13.5f, 9.8f), Vector3.zero, Vector3.one * 3.8f, _planetMat);
            _planet = planetGo.transform;
        }

        private GameObject CreatePart(PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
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
                    // Vibrant radial nebula burst behind arena center
                    float dCenter = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.42f));
                    float nebula = Mathf.Exp(-dCenter * dCenter * 7.5f) * 0.45f;
                    Color c = Color.Lerp(baseGrad, glowOrb, nebula);
                    tex.SetPixel(x, y, c);
                }
            }

            // Subtle crisp distant star pinpoints (tiny 1px dots in upper sky only!)
            var rng = new System.Random(42);
            for (int i = 0; i < 95; i++)
            {
                int sx = rng.Next(w);
                int sy = rng.Next(h / 2, h);
                float b = 0.55f + (float)rng.NextDouble() * 0.45f;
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
                case GameThemeId.SunsetForge: // Solar Inferno (Image 2 Boss vibe!)
                    top = CannonDatabase.Hex(0x160926);
                    mid = CannonDatabase.Hex(0x4A154B);
                    horizon = CannonDatabase.Hex(0xFF5E1A);
                    glowOrb = CannonDatabase.Hex(0xFF9F1C);
                    railA = CannonDatabase.Hex(0xFF7B00);
                    railB = CannonDatabase.Hex(0xFFDD00);
                    deck = CannonDatabase.Hex(0x1E1028);
                    break;
                case GameThemeId.NeonCyber: // Electric Magenta-Cyan (Image 4 Power-Ups vibe!)
                    top = CannonDatabase.Hex(0x090624);
                    mid = CannonDatabase.Hex(0x2E1065);
                    horizon = CannonDatabase.Hex(0xD946EF);
                    glowOrb = CannonDatabase.Hex(0x00E5FF);
                    railA = CannonDatabase.Hex(0x00F5FF);
                    railB = CannonDatabase.Hex(0xF43F5E);
                    deck = CannonDatabase.Hex(0x130D2E);
                    break;
                case GameThemeId.RoyalGold: // Bright Daylight Sky Meadow
                    top = CannonDatabase.Hex(0x38BDF8);
                    mid = CannonDatabase.Hex(0x93E2FF);
                    horizon = CannonDatabase.Hex(0xFFF6E0);
                    glowOrb = CannonDatabase.Hex(0xFFFFFF);
                    railA = CannonDatabase.Hex(0x22C55E);
                    railB = CannonDatabase.Hex(0xF59E0B);
                    deck = CannonDatabase.Hex(0xE2E8F0);
                    break;
                default: // SpaceDark -> Default Vibrant Cosmic Arcade (Image 1 & 3 vibe!)
                    top = CannonDatabase.Hex(0x08122E);
                    mid = CannonDatabase.Hex(0x1A2660);
                    horizon = CannonDatabase.Hex(0x3B1D60);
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

        public void AddShake(float intensity)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, Mathf.Clamp(intensity, 0f, 0.55f));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_planet != null) _planet.Rotate(Vector3.up, 6f * dt, Space.Self);

            if (_mainCamera != null)
            {
                if (_shakeIntensity > 0.005f)
                {
                    _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, 10f * dt);
                    Vector3 offset = new(Random.Range(-_shakeIntensity, _shakeIntensity), Random.Range(-_shakeIntensity, _shakeIntensity), 0f);
                    _mainCamera.transform.position = _baseCamPos + offset;
                    _mainCamera.transform.rotation = _baseCamRot;
                }
                else
                {
                    _shakeIntensity = 0f;
                    _mainCamera.transform.position = _baseCamPos;
                    _mainCamera.transform.rotation = _baseCamRot;
                }
            }
        }
    }
}
