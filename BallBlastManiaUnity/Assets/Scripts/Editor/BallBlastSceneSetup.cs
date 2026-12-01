#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallBlastMania.Editor
{
    public static class BallBlastSceneSetup
    {
        [MenuItem("BallBlastMania/Setup Main 3D Scene")]
        public static void SetupMainScene()
        {
            // Ensure TMP Essential Resources are imported if needed
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                string tmpPkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
                if (System.IO.File.Exists(tmpPkg))
                    AssetDatabase.ImportPackage(tmpPkg, false);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera with URP Post-Processing enabled
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.045f, 0.09f);
            cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(0f, 6.8f, -15.6f);
            cam.transform.LookAt(new Vector3(0f, 6.4f, 0f));
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            // Key Directional Light
            var lightGo = new GameObject("KeyDirectionalLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.88f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            // Global Post-Processing Volume asset
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            string volPath = "Assets/Settings/BallBlastVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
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

                AssetDatabase.CreateAsset(profile, volPath);
                AssetDatabase.SaveAssets();
            }

            var volGo = new GameObject("GlobalPostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1;
            vol.sharedProfile = profile;

            // Bootstrapper
            var bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<GameBootstrap>();

            // Save Scene & Register in Build Settings
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            string scenePath = "Assets/Scenes/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            // Set Portrait default orientation for mobile + clean product name
            PlayerSettings.productName = "Ball Blast Mania 3D";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            AssetDatabase.SaveAssets();
            Debug.Log("[BallBlastSceneSetup] MainGame.unity created and configured successfully!");
        }
    }
}
#endif
