using System.Collections.Generic;
using BallBlastMania.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Bright Daylight & Dynamic Light-Biome 3D Arcade Arena:
    /// - 4 crisp, high-contrast light biomes (Sunny Meadow, Golden Canyon, Sakura Valley, Sky Temple)
    ///   engineered so EVERY ball color (including Blue, Cyan, Frost, and Dark Boss) pops clearly.
    /// - Zero dark planets or sky-shadow artifacts behind the top HUD.
    /// - Layered low-poly horizon mountains + gently drifting 3D puffy clouds + sunlit stone/marble runway.
    /// - Trauma-based camera shake (trauma^2, summed sines, unscaledDeltaTime decay).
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
        private Material _sunMat;
        private Material _cloudMat;
        private Material _mountainFarMat;
        private Material _mountainNearMat;
        private Material _deckMat;
        private Material _deckBlockMat;
        private Material _railPrimaryMat;
        private Material _railAccentMat;

        private Light _keyLight;
        private Light _rimLight;
        private Transform _sunDisc;
        private readonly List<CloudCluster> _clouds = new();
        private Texture2D _skyTex;

        private struct CloudCluster
        {
            public Transform Root;
            public float Speed;
            public float WrapX;
            public float BaseY;
            public float BobPhase;
        }

        // Trauma-based screen shake (game-feel skill)
        private float _trauma;
        private float _shakeClock;
        private const float TraumaDecayPerSec = 1.65f;
        private const float MaxShakeOffset = 0.42f;
        private const float MaxShakeRollDeg = 1.4f;

        public static GameThemeId GetThemeForLevel(int levelNumber)
        {
            int worldIdx = (Mathf.Max(1, levelNumber) - 1) / 5 % 4;
            return worldIdx switch
            {
                0 => GameThemeId.SpaceDark,    // Sunny Meadow (Default Daylight)
                1 => GameThemeId.SunsetForge,  // Golden Canyon (Warm Peach-Gold)
                2 => GameThemeId.NeonCyber,    // Sakura Valley (Pastel Blossom)
                _ => GameThemeId.RoyalGold     // Sky Temple (Crisp Mint-Ivory)
            };
        }

        public static string GetThemeDisplayName(GameThemeId theme) => theme switch
        {
            GameThemeId.SunsetForge => "GOLDEN CANYON",
            GameThemeId.NeonCyber   => "SAKURA VALLEY",
            GameThemeId.RoyalGold   => "SKY TEMPLE",
            _                       => "SUNNY MEADOW"
        };

        public void Initialize(Camera mainCam, GameThemeId theme)
        {
            _mainCamera = mainCam;
            ConfigureCameraAndLighting();
            BuildBrightArena();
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

                // Tuned for bright daylight skies: keeps sky clean & crisp while bullets/coins still glow
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 1.08f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.36f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.65f;

                var ca = profile.Add<ColorAdjustments>(true);
                ca.saturation.overrideState = true;
                ca.saturation.value = 14f;
                ca.contrast.overrideState = true;
                ca.contrast.value = 8f;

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
            _keyLight.transform.rotation = Quaternion.Euler(46f, -26f, 0f);
            _keyLight.color = new Color(1.0f, 0.97f, 0.91f);
            _keyLight.intensity = 1.52f;
            _keyLight.shadows = LightShadows.Soft;
            _keyLight.shadowStrength = 0.38f;

            var rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(transform, false);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.transform.rotation = Quaternion.Euler(-16f, 148f, 0f);
            _rimLight.color = new Color(0.86f, 0.95f, 1.0f);
            _rimLight.intensity = 0.95f;
            _rimLight.shadows = LightShadows.None;

            // Bright cheerful daylight trilight ambient so balls & boss never look black/muddy
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.74f, 0.84f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.80f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.64f, 0.60f, 0.54f);
        }

        private void BuildBrightArena()
        {
            // Sky uses strong self-emission & zero shadow receiving so it renders cleanly with zero dark blotches
            _skyMat = MaterialLibrary.CreateLit(Color.white, 0f, 0.02f, Color.white, 0.95f);
            _sunMat = MaterialLibrary.CreateLit(new Color(1f, 0.98f, 0.88f), 0f, 0.1f, new Color(1f, 0.96f, 0.82f), 1.25f);
            _cloudMat = MaterialLibrary.CreateLit(new Color(0.99f, 0.99f, 1.0f), 0f, 0.15f, new Color(0.96f, 0.97f, 1.0f), 0.32f);
            _mountainFarMat = MaterialLibrary.CreateLit(new Color(0.54f, 0.78f, 0.72f), 0f, 0.12f, new Color(0.45f, 0.70f, 0.65f), 0.18f);
            _mountainNearMat = MaterialLibrary.CreateLit(new Color(0.44f, 0.72f, 0.60f), 0f, 0.16f, new Color(0.36f, 0.62f, 0.50f), 0.12f);

            _deckMat = MaterialLibrary.CreateLit(new Color(0.91f, 0.87f, 0.79f), 0.08f, 0.32f);
            _deckBlockMat = MaterialLibrary.CreateLit(new Color(0.84f, 0.79f, 0.70f), 0.10f, 0.30f);
            _railPrimaryMat = MaterialLibrary.CreateLit(new Color(0.08f, 0.76f, 0.72f), 0.15f, 0.72f, new Color(0.08f, 0.76f, 0.72f), 0.75f);
            _railAccentMat = MaterialLibrary.CreateLit(new Color(1.0f, 0.68f, 0.08f), 0.22f, 0.78f, new Color(1.0f, 0.68f, 0.08f), 0.95f);

            // 1. Clean Bright Sky Gradient Backdrop (no shadow receiving!)
            var sky = CreatePart(PrimitiveType.Quad, "BrightSkyBackdrop", new Vector3(0f, 9.0f, 12.2f), Vector3.zero, new Vector3(46f, 36f, 1f), _skyMat, false, false);
            if (sky != null) sky.layer = 0;

            // 2. Soft Low Horizon Sun Glow (positioned low & off to upper-right, well clear of HUD & Boss bar)
            var sunGo = CreatePart(PrimitiveType.Sphere, "HorizonSun", new Vector3(3.9f, 5.2f, 11.4f), Vector3.zero, new Vector3(2.4f, 2.4f, 0.2f), _sunMat, false, false);
            _sunDisc = sunGo.transform;

            // 3. Layered Low-Poly Horizon Mountains (stay low behind runway so upper playfield stays 100% clean)
            BuildMountainRange();

            // 4. Soft Drifting 3D Puffy Clouds (high & light, subtle motion, zero shadow casting)
            BuildDriftingClouds();

            // 5. Sunlit Arcade Runway Deck (y = 0.00 surface — receives crisp soft ball/cannon shadows)
            CreatePart(PrimitiveType.Cube, "RunwayDeck", new Vector3(0f, -0.35f, 3.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f + 1.6f, 0.7f, 14f), _deckMat, false, true);

            // Crisp bright perspective runway strips
            CreatePart(PrimitiveType.Cube, "RunwayEdgeLeft",   new Vector3(-ArenaHalfWidth - 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.22f, 0.12f, 14f), _railPrimaryMat, false, true);
            CreatePart(PrimitiveType.Cube, "RunwayEdgeRight",  new Vector3( ArenaHalfWidth + 0.15f, 0.04f, 3.0f), Vector3.zero, new Vector3(0.22f, 0.12f, 14f), _railPrimaryMat, false, true);
            CreatePart(PrimitiveType.Cube, "RunwayCenterLine", new Vector3(0f, 0.02f, 0.0f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f, 0.04f, 0.14f), _railAccentMat, false, true);

            // Bright stylized low parapet blocks along the runway edges
            for (int i = 0; i < 4; i++)
            {
                float z = 1.8f + i * 2.6f;
                CreatePart(PrimitiveType.Cube, $"WallL_{i}",     new Vector3(-ArenaHalfWidth - 0.85f, 0.58f, z), Vector3.zero, new Vector3(1.05f, 1.25f, 1.75f), _deckBlockMat, true, true);
                CreatePart(PrimitiveType.Cube, $"WallR_{i}",     new Vector3( ArenaHalfWidth + 0.85f, 0.58f, z), Vector3.zero, new Vector3(1.05f, 1.25f, 1.75f), _deckBlockMat, true, true);
                CreatePart(PrimitiveType.Cube, $"WallTrimL_{i}", new Vector3(-ArenaHalfWidth - 0.32f, 1.18f, z), Vector3.zero, new Vector3(0.12f, 0.12f, 1.75f), _railPrimaryMat, false, false);
                CreatePart(PrimitiveType.Cube, $"WallTrimR_{i}", new Vector3( ArenaHalfWidth + 0.32f, 1.18f, z), Vector3.zero, new Vector3(0.12f, 0.12f, 1.75f), _railPrimaryMat, false, false);
            }
        }

        private void BuildMountainRange()
        {
            var root = new GameObject("HorizonMountains").transform;
            root.SetParent(transform, false);

            // Far misty peaks (low silhouette along horizon y = 0.2..4.2)
            Vector4[] farPeaks =
            {
                new(-9.5f, 1.4f, 11.2f, 5.2f),
                new(-4.8f, 1.8f, 11.1f, 6.0f),
                new( 0.4f, 1.2f, 11.3f, 5.4f),
                new( 5.6f, 2.0f, 11.1f, 6.2f),
                new(10.2f, 1.5f, 11.2f, 5.0f),
            };
            for (int i = 0; i < farPeaks.Length; i++)
            {
                var p = farPeaks[i];
                var go = ProceduralMeshFactory.CreateMeshObject(
                    $"FarPeak_{i}",
                    ProceduralMeshFactory.OctahedronMesh,
                    root,
                    _mountainFarMat,
                    new Vector3(p.x, p.y, p.z),
                    new Vector3(0f, 25f * i, 0f),
                    new Vector3(p.w * 1.15f, p.w * 0.72f, p.w * 0.45f));
                DisableShadows(go);
            }

            // Nearer gentler foothills framing left/right sides
            Vector4[] nearPeaks =
            {
                new(-7.4f, 0.6f, 10.3f, 4.0f),
                new(-2.4f, 0.3f, 10.5f, 3.4f),
                new( 3.2f, 0.4f, 10.4f, 3.6f),
                new( 8.0f, 0.7f, 10.2f, 4.2f),
            };
            for (int i = 0; i < nearPeaks.Length; i++)
            {
                var p = nearPeaks[i];
                var go = ProceduralMeshFactory.CreateMeshObject(
                    $"NearPeak_{i}",
                    ProceduralMeshFactory.OctahedronMesh,
                    root,
                    _mountainNearMat,
                    new Vector3(p.x, p.y, p.z),
                    new Vector3(0f, 40f * i, 0f),
                    new Vector3(p.w * 1.25f, p.w * 0.56f, p.w * 0.4f));
                DisableShadows(go);
            }
        }

        private void BuildDriftingClouds()
        {
            var root = new GameObject("DriftingClouds").transform;
            root.SetParent(transform, false);

            // 5 soft, low-contrast fluffy cloud clusters drifting gently across the sky
            (float x, float y, float z, float scale, float speed)[] specs =
            {
                (-6.2f, 12.2f, 10.4f, 1.05f, 0.22f),
                ( 4.8f, 11.4f, 10.6f, 0.92f, 0.18f),
                (-2.5f,  8.6f, 10.8f, 0.82f, 0.15f),
                ( 6.8f,  7.5f, 10.5f, 0.95f, 0.20f),
                (-7.6f,  6.4f, 10.7f, 0.78f, 0.14f),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var cluster = new GameObject($"Cloud_{i}").transform;
                cluster.SetParent(root, false);
                cluster.localPosition = new Vector3(s.x, s.y, s.z);
                cluster.localScale = Vector3.one * s.scale;

                // 3-4 overlapping soft flattened spheres form a crisp stylized arcade cloud
                AddCloudPuff(cluster, new Vector3( 0.0f,  0.12f, 0f), new Vector3(1.55f, 0.72f, 0.45f));
                AddCloudPuff(cluster, new Vector3(-0.78f, -0.05f, 0.04f), new Vector3(1.05f, 0.55f, 0.40f));
                AddCloudPuff(cluster, new Vector3( 0.82f, -0.06f, 0.04f), new Vector3(1.10f, 0.54f, 0.40f));
                AddCloudPuff(cluster, new Vector3( 0.18f,  0.34f, -0.04f), new Vector3(0.95f, 0.58f, 0.38f));

                _clouds.Add(new CloudCluster
                {
                    Root = cluster,
                    Speed = s.speed,
                    WrapX = 11.5f,
                    BaseY = s.y,
                    BobPhase = i * 1.37f
                });
            }
        }

        private void AddCloudPuff(Transform parent, Vector3 localPos, Vector3 scale)
        {
            var go = ProceduralMeshFactory.CreateMeshObject(
                "Puff",
                ProceduralMeshFactory.GetPrimitiveMesh(PrimitiveType.Sphere),
                parent,
                _cloudMat,
                localPos,
                Vector3.zero,
                scale);
            DisableShadows(go);
        }

        private GameObject CreatePart(
            PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat,
            bool castShadows = true, bool receiveShadows = true)
        {
            var go = ProceduralMeshFactory.CreateMeshObject(name, ProceduralMeshFactory.GetPrimitiveMesh(type), transform, mat, pos, rot, scale);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.receiveShadows = receiveShadows;
            }
            return go;
        }

        private static void DisableShadows(GameObject go)
        {
            if (go == null) return;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private Texture2D CreateDaylightSkyTexture(Color topCol, Color midCol, Color horizonCol, Color sunGlow)
        {
            const int w = 128, h = 256;
            if (_skyTex == null)
            {
                _skyTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                _skyTex.wrapMode = TextureWrapMode.Clamp;
            }

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color baseGrad = ny < 0.42f
                    ? Color.Lerp(horizonCol, midCol, ny / 0.42f)
                    : Color.Lerp(midCol, topCol, (ny - 0.42f) / 0.58f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    // Gentle warm horizon glow slightly to the right where the sun sits
                    float dSun = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.62f, 0.34f));
                    float halo = Mathf.Exp(-dSun * dSun * 7.5f) * 0.38f;
                    Color c = Color.Lerp(baseGrad, sunGlow, halo);
                    _skyTex.SetPixel(x, y, c);
                }
            }

            _skyTex.Apply();
            return _skyTex;
        }

        public void ApplyTheme(GameThemeId theme)
        {
            Color top, mid, horizon, sunGlow, cloudCol, mFar, mNear, deck, deckBlock, railA, railB, ambSky, ambEq, ambGnd, keyCol;

            switch (theme)
            {
                case GameThemeId.SunsetForge: // Golden Canyon (Warm Peach-Gold — maximum Blue/Frost ball contrast!)
                    top       = CannonDatabase.Hex(0xF09D82);
                    mid       = CannonDatabase.Hex(0xFBD09C);
                    horizon   = CannonDatabase.Hex(0xFFF3D4);
                    sunGlow   = CannonDatabase.Hex(0xFFFBE6);
                    cloudCol  = CannonDatabase.Hex(0xFFF6EC);
                    mFar      = CannonDatabase.Hex(0xD98B72);
                    mNear     = CannonDatabase.Hex(0xC6735B);
                    deck      = CannonDatabase.Hex(0xF0D8BD);
                    deckBlock = CannonDatabase.Hex(0xDFC1A0);
                    railA     = CannonDatabase.Hex(0xF97316);
                    railB     = CannonDatabase.Hex(0xF59E0B);
                    ambSky    = CannonDatabase.Hex(0xFAD6B8);
                    ambEq     = CannonDatabase.Hex(0xE8CCB8);
                    ambGnd    = CannonDatabase.Hex(0xB89882);
                    keyCol    = CannonDatabase.Hex(0xFFF2DC);
                    break;

                case GameThemeId.NeonCyber: // Sakura Valley (Crisp Pastel Blossom & Ivory)
                    top       = CannonDatabase.Hex(0xC4B5F2);
                    mid       = CannonDatabase.Hex(0xF7CFE0);
                    horizon   = CannonDatabase.Hex(0xFFF4F2);
                    sunGlow   = CannonDatabase.Hex(0xFFFFFF);
                    cloudCol  = CannonDatabase.Hex(0xFFF8FB);
                    mFar      = CannonDatabase.Hex(0xB99AD9);
                    mNear     = CannonDatabase.Hex(0xA683CA);
                    deck      = CannonDatabase.Hex(0xEFEAF6);
                    deckBlock = CannonDatabase.Hex(0xDCD3EA);
                    railA     = CannonDatabase.Hex(0xEC4899);
                    railB     = CannonDatabase.Hex(0xF59E0B);
                    ambSky    = CannonDatabase.Hex(0xE6D8F8);
                    ambEq     = CannonDatabase.Hex(0xEAD8E4);
                    ambGnd    = CannonDatabase.Hex(0xB8A6BE);
                    keyCol    = CannonDatabase.Hex(0xFFF7FA);
                    break;

                case GameThemeId.RoyalGold: // Sky Temple (Airy Mint-Aqua & Ivory Marble)
                    top       = CannonDatabase.Hex(0x88D8D4);
                    mid       = CannonDatabase.Hex(0xD2F3EC);
                    horizon   = CannonDatabase.Hex(0xFFFBF0);
                    sunGlow   = CannonDatabase.Hex(0xFFFFFF);
                    cloudCol  = CannonDatabase.Hex(0xFFFFFF);
                    mFar      = CannonDatabase.Hex(0x74C4B6);
                    mNear     = CannonDatabase.Hex(0x5DB2A4);
                    deck      = CannonDatabase.Hex(0xF3F0E6);
                    deckBlock = CannonDatabase.Hex(0xE1DDD0);
                    railA     = CannonDatabase.Hex(0x0EA5E9);
                    railB     = CannonDatabase.Hex(0xF59E0B);
                    ambSky    = CannonDatabase.Hex(0xCBEFE8);
                    ambEq     = CannonDatabase.Hex(0xE4E8E0);
                    ambGnd    = CannonDatabase.Hex(0xB2B8AE);
                    keyCol    = CannonDatabase.Hex(0xFFFDF5);
                    break;

                default: // SpaceDark -> Sunny Meadow (Default Bright Daylight Arcade!)
                    top       = CannonDatabase.Hex(0x88CCF8);
                    mid       = CannonDatabase.Hex(0xCBEBFA);
                    horizon   = CannonDatabase.Hex(0xFFF5D6);
                    sunGlow   = CannonDatabase.Hex(0xFFFCEB);
                    cloudCol  = CannonDatabase.Hex(0xFFFFFF);
                    mFar      = CannonDatabase.Hex(0x7CC3A8);
                    mNear     = CannonDatabase.Hex(0x5FAF8E);
                    deck      = CannonDatabase.Hex(0xECE4D2);
                    deckBlock = CannonDatabase.Hex(0xDAD0BA);
                    railA     = CannonDatabase.Hex(0x14B8A6);
                    railB     = CannonDatabase.Hex(0xF59E0B);
                    ambSky    = CannonDatabase.Hex(0xC6E2F6);
                    ambEq     = CannonDatabase.Hex(0xE2DFD4);
                    ambGnd    = CannonDatabase.Hex(0xB4AE9E);
                    keyCol    = CannonDatabase.Hex(0xFFF9EE);
                    break;
            }

            if (_mainCamera != null) _mainCamera.backgroundColor = top;
            if (_skyMat != null)
            {
                var tex = CreateDaylightSkyTexture(top, mid, horizon, sunGlow);
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", tex);
                if (_skyMat.HasProperty("_MainTex")) _skyMat.SetTexture("_MainTex", tex);
                // Keep sky crisp and evenly lit without washing out into white
                MaterialLibrary.ApplyProps(_skyMat, Color.white, 0f, 0.02f, Color.white, 0.14f);
            }
            if (_sunMat != null) MaterialLibrary.ApplyProps(_sunMat, sunGlow, 0f, 0.1f, sunGlow, 1.15f);
            if (_cloudMat != null) MaterialLibrary.ApplyProps(_cloudMat, cloudCol, 0f, 0.15f, cloudCol, 0.25f);
            if (_mountainFarMat != null) MaterialLibrary.ApplyProps(_mountainFarMat, mFar, 0f, 0.10f, mFar, 0.14f);
            if (_mountainNearMat != null) MaterialLibrary.ApplyProps(_mountainNearMat, mNear, 0f, 0.14f, mNear, 0.08f);
            if (_deckMat != null) MaterialLibrary.ApplyProps(_deckMat, deck, 0.06f, 0.30f);
            if (_deckBlockMat != null) MaterialLibrary.ApplyProps(_deckBlockMat, deckBlock, 0.08f, 0.28f);
            if (_railPrimaryMat != null) MaterialLibrary.ApplyProps(_railPrimaryMat, railA, 0.15f, 0.72f, railA, 0.70f);
            if (_railAccentMat != null) MaterialLibrary.ApplyProps(_railAccentMat, railB, 0.20f, 0.78f, railB, 0.88f);

            if (_keyLight != null) _keyLight.color = keyCol;
            if (_rimLight != null) _rimLight.color = Color.Lerp(Color.white, railA, 0.32f);

            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGnd;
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
            float dt = Time.deltaTime;
            float t = Time.time;

            // Gentle horizontal cloud drift + soft vertical bob
            for (int i = 0; i < _clouds.Count; i++)
            {
                var c = _clouds[i];
                if (c.Root == null) continue;
                var p = c.Root.localPosition;
                p.x += c.Speed * dt;
                if (p.x > c.WrapX) p.x = -c.WrapX;
                p.y = c.BaseY + Mathf.Sin(t * 0.45f + c.BobPhase) * 0.12f;
                c.Root.localPosition = p;
            }

            if (_sunDisc != null)
            {
                float s = 2.4f + Mathf.Sin(t * 0.8f) * 0.06f;
                _sunDisc.localScale = new Vector3(s, s, 0.2f);
            }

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
    }
}
