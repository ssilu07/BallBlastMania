using System.Collections.Generic;
using BallBlastMania.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Bright, joyful, hyper-casual 3D Daylight World (Voodoo Ball Blast / Nintendo aesthetic):
    /// - Smooth sunlit sky gradient backdrop (sky blue -> pastel cyan -> warm cream horizon)
    /// - Gently drifting fluffy 3D white clouds
    /// - Layered stylized 3D rolling hills & meadow ground + warm sandy cannon track
    /// - Subtle low-profile stone boundary curbs (zero harsh neon cages or floating dark cubes!)
    /// - 4 scenic bright themes (SunnyMeadow default, SunsetBeach, AlpineSnow, TwilightSky)
    /// </summary>
    public class Arena3DEnvironment : MonoBehaviour
    {
        public const float ArenaHalfWidth = 4.5f;
        public const float GroundY = 0.0f;
        public const float TopY = 14.2f;

        private Camera _mainCamera;
        private readonly Vector3 _baseCamPos = new(0f, 6.6f, -15.4f);
        private Quaternion _baseCamRot;

        private Material _skyMat;
        private Material _trackMat;
        private Material _grassMat;
        private Material _curbMat;
        private Material _hillNearMat;
        private Material _hillFarMat;
        private Material _cloudMat;

        private Light _keyLight;
        private Light _rimLight;
        private readonly List<(Transform tr, float speed)> _clouds = new();

        private float _shakeIntensity;

        public void Initialize(Camera mainCam, GameThemeId theme)
        {
            _mainCamera = mainCam;
            ConfigureCameraAndLighting();
            BuildScenicWorld();
            ApplyTheme(theme);
        }

        private void ConfigureCameraAndLighting()
        {
            if (_mainCamera == null) return;

            _mainCamera.transform.position = _baseCamPos;
            _mainCamera.transform.LookAt(new Vector3(0f, 6.2f, 0f));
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
                tone.mode.value = TonemappingMode.Neutral;

                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 1.15f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.22f;

                var ca = profile.Add<ColorAdjustments>(true);
                ca.saturation.overrideState = true;
                ca.saturation.value = 10f;
                ca.contrast.overrideState = true;
                ca.contrast.value = 4f;

                existingVol.profile = profile;
            }

            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional && _keyLight == null)
                    _keyLight = l;
            }
            if (_keyLight == null)
            {
                var lGo = new GameObject("SunDirectionalLight");
                lGo.transform.SetParent(transform, false);
                _keyLight = lGo.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
            }
            _keyLight.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            _keyLight.color = new Color(1.0f, 0.98f, 0.93f);
            _keyLight.intensity = 1.38f;
            _keyLight.shadows = LightShadows.Soft;

            var rimGo = new GameObject("SkyFillLight");
            rimGo.transform.SetParent(transform, false);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Directional;
            _rimLight.transform.rotation = Quaternion.Euler(-15f, 150f, 0f);
            _rimLight.color = new Color(0.75f, 0.90f, 1.0f);
            _rimLight.intensity = 0.55f;
            _rimLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.86f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.92f, 0.96f);
            RenderSettings.ambientGroundColor = new Color(0.52f, 0.68f, 0.56f);
        }

        private void BuildScenicWorld()
        {
            _skyMat = MaterialLibrary.CreateLit(Color.white, 0f, 0.05f, Color.white, 0.72f);
            _trackMat = MaterialLibrary.CreateLit(new Color(0.95f, 0.91f, 0.82f), 0.05f, 0.32f);
            _grassMat = MaterialLibrary.CreateLit(new Color(0.32f, 0.78f, 0.44f), 0.02f, 0.25f);
            _curbMat = MaterialLibrary.CreateLit(new Color(0.96f, 0.97f, 0.99f), 0.12f, 0.55f);
            _hillNearMat = MaterialLibrary.CreateLit(new Color(0.28f, 0.74f, 0.46f), 0.02f, 0.22f);
            _hillFarMat = MaterialLibrary.CreateLit(new Color(0.48f, 0.82f, 0.72f), 0.02f, 0.18f);
            _cloudMat = MaterialLibrary.CreateLit(Color.white, 0f, 0.15f, Color.white, 0.35f);

            // 1. Bright Sunlit Sky Gradient Backdrop
            var skyWall = CreateNoCollider(PrimitiveType.Quad, "SkyBackdrop", new Vector3(0f, 9.5f, 11.5f), Vector3.zero, new Vector3(44f, 34f, 1f), _skyMat);

            // 2. Lush Sunlit Meadow Ground Plane
            CreateNoCollider(PrimitiveType.Cube, "MeadowFloor", new Vector3(0f, -0.55f, 2.5f), Vector3.zero, new Vector3(36f, 1.0f, 18f), _grassMat);

            // 3. Clean Warm-Sand Stone Road Track where Cannon rolls (y = 0.00 top surface)
            CreateNoCollider(PrimitiveType.Cube, "CannonRoadTrack", new Vector3(0f, -0.04f, 0.2f), Vector3.zero, new Vector3(ArenaHalfWidth * 2f + 0.6f, 0.08f, 2.6f), _trackMat);

            // 4. Clean White Stone Curbs on Left & Right Arena Edges (subtle, friendly, non-distracting!)
            CreateNoCollider(PrimitiveType.Cube, "LeftCurb", new Vector3(-ArenaHalfWidth - 0.25f, 0.14f, 0.2f), Vector3.zero, new Vector3(0.32f, 0.28f, 2.8f), _curbMat);
            CreateNoCollider(PrimitiveType.Cube, "RightCurb", new Vector3(ArenaHalfWidth + 0.25f, 0.14f, 0.2f), Vector3.zero, new Vector3(0.32f, 0.28f, 2.8f), _curbMat);

            // 5. Stylized Layered 3D Rolling Hills in Background
            CreateNoCollider(PrimitiveType.Sphere, "HillNearLeft", new Vector3(-6.2f, -1.6f, 5.2f), Vector3.zero, new Vector3(11.5f, 5.4f, 4.5f), _hillNearMat);
            CreateNoCollider(PrimitiveType.Sphere, "HillNearRight", new Vector3(6.8f, -1.8f, 5.6f), Vector3.zero, new Vector3(12.0f, 5.8f, 4.5f), _hillNearMat);
            CreateNoCollider(PrimitiveType.Sphere, "HillFarCenter", new Vector3(0.4f, -1.2f, 8.2f), Vector3.zero, new Vector3(17.0f, 7.6f, 5.0f), _hillFarMat);
            CreateNoCollider(PrimitiveType.Sphere, "HillFarLeft", new Vector3(-11.0f, -0.8f, 8.8f), Vector3.zero, new Vector3(14.0f, 8.2f, 5.0f), _hillFarMat);
            CreateNoCollider(PrimitiveType.Sphere, "HillFarRight", new Vector3(11.5f, -0.9f, 8.8f), Vector3.zero, new Vector3(14.0f, 7.8f, 5.0f), _hillFarMat);

            // 6. Fluffy Stylized 3D White Clouds gently drifting across upper sky
            SpawnCloud(new Vector3(-6.5f, 12.2f, 7.2f), 1.05f, 0.22f);
            SpawnCloud(new Vector3(4.8f, 13.4f, 8.2f), 1.25f, 0.16f);
            SpawnCloud(new Vector3(-1.2f, 10.6f, 8.6f), 0.90f, 0.19f);
            SpawnCloud(new Vector3(9.2f, 11.4f, 7.8f), 1.00f, 0.14f);
            SpawnCloud(new Vector3(-10.5f, 13.8f, 9.0f), 1.15f, 0.12f);
        }

        private void SpawnCloud(Vector3 pos, float scale, float speed)
        {
            var root = new GameObject("Cloud3D").transform;
            root.SetParent(transform, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            CreateNoCollider(PrimitiveType.Sphere, "PuffMain", Vector3.zero, Vector3.zero, new Vector3(2.2f, 1.15f, 1.0f), _cloudMat, root);
            CreateNoCollider(PrimitiveType.Sphere, "PuffLeft", new Vector3(-0.95f, -0.15f, 0.05f), Vector3.zero, new Vector3(1.35f, 0.85f, 0.85f), _cloudMat, root);
            CreateNoCollider(PrimitiveType.Sphere, "PuffRight", new Vector3(1.0f, -0.18f, 0.05f), Vector3.zero, new Vector3(1.45f, 0.82f, 0.85f), _cloudMat, root);
            CreateNoCollider(PrimitiveType.Sphere, "PuffTop", new Vector3(0.15f, 0.42f, -0.05f), Vector3.zero, new Vector3(1.3f, 0.95f, 0.85f), _cloudMat, root);

            _clouds.Add((root, speed));
        }

        private GameObject CreateNoCollider(PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Texture2D CreateSkyGradient(Color topCol, Color midCol, Color horizonCol)
        {
            const int h = 128;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);
                Color c = t < 0.5f ? Color.Lerp(horizonCol, midCol, t * 2f) : Color.Lerp(midCol, topCol, (t - 0.5f) * 2f);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        public void ApplyTheme(GameThemeId theme)
        {
            Color skyTop, skyMid, skyHorizon, grass, hillNear, hillFar, track, ambSky;
            switch (theme)
            {
                case GameThemeId.SunsetForge: // Warm Sunset Beach
                    skyTop = CannonDatabase.Hex(0xFF7E5F);
                    skyMid = CannonDatabase.Hex(0xFEB47B);
                    skyHorizon = CannonDatabase.Hex(0xFFF3D6);
                    grass = CannonDatabase.Hex(0xF6C270);
                    hillNear = CannonDatabase.Hex(0xE89B5A);
                    hillFar = CannonDatabase.Hex(0xD98282);
                    track = CannonDatabase.Hex(0xFFF4E0);
                    ambSky = new Color(1.0f, 0.82f, 0.72f);
                    break;
                case GameThemeId.RoyalGold: // Crisp Alpine Snow
                    skyTop = CannonDatabase.Hex(0x38BDF8);
                    skyMid = CannonDatabase.Hex(0xBAE6FD);
                    skyHorizon = CannonDatabase.Hex(0xF8FAFC);
                    grass = CannonDatabase.Hex(0xE2E8F0);
                    hillNear = CannonDatabase.Hex(0xCBD5E1);
                    hillFar = CannonDatabase.Hex(0x94A3B8);
                    track = CannonDatabase.Hex(0xFFFFFF);
                    ambSky = new Color(0.82f, 0.92f, 1.0f);
                    break;
                case GameThemeId.NeonCyber: // Soft Pastel Candy Sky
                    skyTop = CannonDatabase.Hex(0x818CF8);
                    skyMid = CannonDatabase.Hex(0xC4B5FD);
                    skyHorizon = CannonDatabase.Hex(0xFCE7F3);
                    grass = CannonDatabase.Hex(0x6EE7B7);
                    hillNear = CannonDatabase.Hex(0xA78BFA);
                    hillFar = CannonDatabase.Hex(0xF9A8D4);
                    track = CannonDatabase.Hex(0xF8FAFC);
                    ambSky = new Color(0.82f, 0.80f, 1.0f);
                    break;
                default: // SpaceDark -> Default Bright Sunny Meadow (Voodoo Ball Blast Daylight!)
                    skyTop = CannonDatabase.Hex(0x38BDF8);
                    skyMid = CannonDatabase.Hex(0x93E2FF);
                    skyHorizon = CannonDatabase.Hex(0xFFF9EC);
                    grass = CannonDatabase.Hex(0x4ADE80);
                    hillNear = CannonDatabase.Hex(0x22C55E);
                    hillFar = CannonDatabase.Hex(0x6EE7B7);
                    track = CannonDatabase.Hex(0xF8F4EA);
                    ambSky = new Color(0.72f, 0.90f, 1.0f);
                    break;
            }

            if (_mainCamera != null) _mainCamera.backgroundColor = skyMid;
            if (_skyMat != null)
            {
                var tex = CreateSkyGradient(skyTop, skyMid, skyHorizon);
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", tex);
                if (_skyMat.HasProperty("_MainTex")) _skyMat.SetTexture("_MainTex", tex);
                MaterialLibrary.ApplyProps(_skyMat, Color.white, 0f, 0.05f, skyHorizon, 0.45f);
            }
            if (_grassMat != null) MaterialLibrary.ApplyProps(_grassMat, grass, 0.02f, 0.25f);
            if (_hillNearMat != null) MaterialLibrary.ApplyProps(_hillNearMat, hillNear, 0.02f, 0.22f);
            if (_hillFarMat != null) MaterialLibrary.ApplyProps(_hillFarMat, hillFar, 0.02f, 0.18f);
            if (_trackMat != null) MaterialLibrary.ApplyProps(_trackMat, track, 0.05f, 0.35f);
            RenderSettings.ambientSkyColor = ambSky;
        }

        public void AddShake(float intensity)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, Mathf.Clamp(intensity, 0f, 0.55f));
        }

        private void Update()
        {
            float dt = Time.deltaTime;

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

            // Gentle sunlit cloud drift
            for (int i = 0; i < _clouds.Count; i++)
            {
                var (tr, speed) = _clouds[i];
                if (tr == null) continue;
                var p = tr.position;
                p.x += speed * dt;
                if (p.x > 16f) p.x = -16f;
                tr.position = p;
            }
        }
    }
}
