using BallBlastMania.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Builds the 3D Arena stage (neon-trimmed floor track, glowing side energy rails,
    /// floating background starfield, URP lighting + HDR Bloom/ACES post-processing Volume)
    /// and handles camera shake and 4 visual themes.
    /// </summary>
    public class Arena3DEnvironment : MonoBehaviour
    {
        public const float ArenaHalfWidth = 4.5f;
        public const float GroundY = 0.0f;
        public const float TopY = 14.2f;

        private Camera _mainCamera;
        private Vector3 _baseCamPos = new Vector3(0f, 6.8f, -15.6f);
        private Quaternion _baseCamRot;

        private Material _floorMat;
        private Material _railMat;
        private Material _backdropMat;
        private Light _keyLight;
        private Light _rimLight;
        private Transform _starContainer;

        private float _shakeIntensity;

        public void Initialize(Camera mainCam, GameThemeId theme)
        {
            _mainCamera = mainCam;
            ConfigureCameraAndLighting();
            BuildArenaStage();
            ApplyTheme(theme);
        }

        private void ConfigureCameraAndLighting()
        {
            if (_mainCamera == null) return;

            _mainCamera.transform.position = _baseCamPos;
            _mainCamera.transform.LookAt(new Vector3(0f, 6.4f, 0f));
            _baseCamRot = _mainCamera.transform.rotation;
            _mainCamera.fieldOfView = 50f;
            _mainCamera.clearFlags = CameraClearFlags.SolidColor;

            // Enable URP Post Processing on Main Camera
            var camData = _mainCamera.GetUniversalAdditionalCameraData();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
            }

            // Ensure Global Volume exists with ACES Tonemapping, HDR Bloom, Vignette, Color Adjustments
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
                bloom.threshold.value = 0.95f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.55f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.65f;

                var vig = profile.Add<Vignette>(true);
                vig.intensity.overrideState = true;
                vig.intensity.value = 0.22f;

                var ca = profile.Add<ColorAdjustments>(true);
                ca.saturation.overrideState = true;
                ca.saturation.value = 12f;
                ca.contrast.overrideState = true;
                ca.contrast.value = 8f;

                existingVol.profile = profile;
            }

            // Key Directional Light (warm-tinted, angled across play axis for rich 3D shading)
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional && _keyLight == null)
                    _keyLight = l;
            }
            if (_keyLight == null)
            {
                var lGo = new GameObject("KeyDirectionalLight");
                lGo.transform.SetParent(transform, false);
                _keyLight = lGo.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
            }
            _keyLight.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            _keyLight.color = new Color(1f, 0.95f, 0.88f);
            _keyLight.intensity = 1.25f;
            _keyLight.shadows = LightShadows.Soft;

            // Cool Rim Light from behind/below to make 3D spheres pop
            var rimGo = new GameObject("RimDirectionalLight");
            rimGo.transform.SetParent(transform, false);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.transform.rotation = Quaternion.Euler(-20f, 155f, 0f);
            _rimLight.color = new Color(0.45f, 0.72f, 1f);
            _rimLight.intensity = 0.7f;
            _rimLight.shadows = LightShadows.None;

            // Gradient Ambient Lighting (keeps shadow sides rich, never dead gray)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.24f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.12f, 0.14f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.06f, 0.12f);
        }

        private void BuildArenaStage()
        {
            _floorMat = MaterialLibrary.CreateLit(new Color(0.09f, 0.11f, 0.18f), 0.65f, 0.82f);
            _railMat = MaterialLibrary.CreateLit(new Color(0.15f, 0.75f, 1f), 0.2f, 0.95f, new Color(0.15f, 0.75f, 1f), 2.2f);
            _backdropMat = MaterialLibrary.CreateLit(new Color(0.05f, 0.07f, 0.13f), 0.2f, 0.3f);

            // Main 3D Arena Floor Deck
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaFloor";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, -0.35f, 1.5f);
            floor.transform.localScale = new Vector3(ArenaHalfWidth * 2f + 1.4f, 0.7f, 9f);
            floor.GetComponent<Renderer>().sharedMaterial = _floorMat;

            // Glowing front track line where the cannon rolls
            var trackStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trackStrip.name = "CannonTrackStrip";
            Destroy(trackStrip.GetComponent<Collider>());
            trackStrip.transform.SetParent(transform, false);
            trackStrip.transform.position = new Vector3(0f, 0.01f, 0f);
            trackStrip.transform.localScale = new Vector3(ArenaHalfWidth * 2f + 0.4f, 0.04f, 0.18f);
            trackStrip.GetComponent<Renderer>().sharedMaterial = _railMat;

            // Left & Right Glowing Energy Boundary Rails
            CreateRail("LeftRail", -ArenaHalfWidth - 0.18f);
            CreateRail("RightRail", ArenaHalfWidth + 0.18f);

            // Subtle 3D Backdrop Wall far behind play plane
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backWall.name = "ArenaBackdrop";
            Destroy(backWall.GetComponent<Collider>());
            backWall.transform.SetParent(transform, false);
            backWall.transform.position = new Vector3(0f, 8f, 6.5f);
            backWall.transform.localScale = new Vector3(28f, 30f, 1f);
            backWall.GetComponent<Renderer>().sharedMaterial = _backdropMat;

            // Floating 3D Geometric Starfield / Crystals in background
            _starContainer = new GameObject("BackgroundCrystals").transform;
            _starContainer.SetParent(transform, false);
            var starMat = MaterialLibrary.CreateLit(Color.white, 0.2f, 0.9f, new Color(0.6f, 0.85f, 1f), 2.0f);
            for (int i = 0; i < 36; i++)
            {
                var star = new GameObject($"BgCrystal_{i}");
                star.transform.SetParent(_starContainer, false);
                star.transform.position = new Vector3(
                    Random.Range(-10f, 10f),
                    Random.Range(1f, 18f),
                    Random.Range(3.2f, 6.0f));
                float s = Random.Range(0.06f, 0.18f);
                star.transform.localScale = Vector3.one * s;
                var mf = star.AddComponent<MeshFilter>();
                mf.sharedMesh = ProceduralMeshFactory.OctahedronMesh;
                var mr = star.AddComponent<MeshRenderer>();
                mr.sharedMaterial = starMat;
            }
        }

        private void CreateRail(string name, float xPos)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = name;
            Destroy(pillar.GetComponent<Collider>());
            pillar.transform.SetParent(transform, false);
            pillar.transform.position = new Vector3(xPos, TopY * 0.5f, 0f);
            pillar.transform.localScale = new Vector3(0.14f, TopY + 1f, 0.22f);
            pillar.GetComponent<Renderer>().sharedMaterial = _railMat;
        }

        public void ApplyTheme(GameThemeId theme)
        {
            Color bg, floor, rail, skyAmb, rim;
            switch (theme)
            {
                case GameThemeId.NeonCyber:
                    bg = CannonDatabase.Hex(0x0A051A);
                    floor = CannonDatabase.Hex(0x160B2E);
                    rail = CannonDatabase.Hex(0xFF2A85);
                    skyAmb = new Color(0.28f, 0.12f, 0.42f);
                    rim = CannonDatabase.Hex(0x00F5FF);
                    break;
                case GameThemeId.SunsetForge:
                    bg = CannonDatabase.Hex(0x1B0C14);
                    floor = CannonDatabase.Hex(0x2B1418);
                    rail = CannonDatabase.Hex(0xFF7B29);
                    skyAmb = new Color(0.35f, 0.16f, 0.18f);
                    rim = CannonDatabase.Hex(0xFFD166);
                    break;
                case GameThemeId.RoyalGold:
                    bg = CannonDatabase.Hex(0x0B132B);
                    floor = CannonDatabase.Hex(0x141F3D);
                    rail = CannonDatabase.Hex(0xFFD700);
                    skyAmb = new Color(0.22f, 0.25f, 0.40f);
                    rim = CannonDatabase.Hex(0xFFE066);
                    break;
                default: // SpaceDark
                    bg = CannonDatabase.Hex(0x070B16);
                    floor = CannonDatabase.Hex(0x10182B);
                    rail = CannonDatabase.Hex(0x00D4FF);
                    skyAmb = new Color(0.16f, 0.24f, 0.40f);
                    rim = CannonDatabase.Hex(0x4CC9F0);
                    break;
            }

            if (_mainCamera != null) _mainCamera.backgroundColor = bg;
            if (_floorMat != null) MaterialLibrary.ApplyProps(_floorMat, floor, 0.65f, 0.82f);
            if (_backdropMat != null) MaterialLibrary.ApplyProps(_backdropMat, bg, 0.1f, 0.25f);
            if (_railMat != null) MaterialLibrary.ApplyProps(_railMat, rail, 0.2f, 0.95f, rail, 2.2f);
            if (_rimLight != null) _rimLight.color = rim;
            RenderSettings.ambientSkyColor = skyAmb;
        }

        public void AddShake(float intensity)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, Mathf.Clamp(intensity, 0f, 0.6f));
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_mainCamera != null)
            {
                if (_shakeIntensity > 0.005f)
                {
                    _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, 10f * dt);
                    Vector3 offset = new Vector3(
                        Random.Range(-_shakeIntensity, _shakeIntensity),
                        Random.Range(-_shakeIntensity, _shakeIntensity),
                        0f);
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

            if (_starContainer != null)
            {
                for (int i = 0; i < _starContainer.childCount; i++)
                {
                    var child = _starContainer.GetChild(i);
                    child.Rotate(Vector3.one * (20f + (i % 5) * 8f) * dt, Space.Self);
                }
            }
        }
    }
}
