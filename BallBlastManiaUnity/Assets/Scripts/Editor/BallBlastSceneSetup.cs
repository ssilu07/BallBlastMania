#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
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
            // Ensure TMP Essential Resources are imported from PackageCache (Unity 6 uGUI package)
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro/Resources"))
            {
                string cacheDir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Library", "PackageCache");
                if (System.IO.Directory.Exists(cacheDir))
                {
                    var found = System.IO.Directory.GetFiles(cacheDir, "TMP Essential Resources.unitypackage", System.IO.SearchOption.AllDirectories);
                    if (found.Length > 0)
                    {
                        Debug.Log($"[BallBlastSceneSetup] Importing TMP Essential Resources from {found[0]}");
                        AssetDatabase.ImportPackage(found[0], false);
                        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    }
                }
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

            // Create serialized URP Lit base material so WebGL/Mobile never strips the shader
            string matPath = "Assets/Settings/BaseURPLit.mat";
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (baseMat == null)
            {
                var urpShader = Shader.Find("Universal Render Pipeline/Lit");
                baseMat = new Material(urpShader);
                AssetDatabase.CreateAsset(baseMat, matPath);
                AssetDatabase.SaveAssets();
            }

            // Bootstrapper
            var bootGo = new GameObject("GameBootstrap");
            var boot = bootGo.AddComponent<GameBootstrap>();
            boot.baseLitMaterial = baseMat;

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

        [MenuItem("BallBlastMania/Build WebGL")]
        public static void BuildWebGL()
        {
            SetupMainScene();
            PlayerSettings.WebGL.template = "PROJECT:BallBlastArcade";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.runInBackground = true;

            string outDir = "Builds/WebGL";
            if (!System.IO.Directory.Exists(outDir))
                System.IO.Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainGame.unity" },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[BallBlastSceneSetup] WebGL Build FAILED: {report.summary.result} ({report.summary.totalErrors} errors)");
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log($"[BallBlastSceneSetup] WebGL Build SUCCEEDED in {report.summary.totalTime.TotalSeconds:0.0}s -> {outDir}");
            }
        }

        [MenuItem("BallBlastMania/Build Android Release AAB")]
        public static void BuildAndroidAAB() => BuildAndroidPlayer(true, "app-release.aab", false);

        [MenuItem("BallBlastMania/Build Android Release APK")]
        public static void BuildAndroidAPK() => BuildAndroidPlayer(false, "BallBlastMania3D-v2.0.apk", false);

        [MenuItem("BallBlastMania/Build Android Debug AutoStudio APK")]
        public static void BuildAndroidDebugAutoStudioAPK() => BuildAndroidPlayer(false, "BallBlastMania3D-Debug-AutoStudio.apk", true);

        private static void BuildAndroidPlayer(bool buildAppBundle, string fileName, bool isDebug)
        {
            SetupMainScene();

            // Production Play Store Identity & Versioning (com.royals.cannonballcrusher, v2.1.0 / versionCode 11)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.royals.cannonballcrusher");
            PlayerSettings.productName = isDebug ? "Ball Blast 3D [AUTO]" : "Ball Blast Mania 3D";
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.Android.bundleVersionCode = 11;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            // Signing config
            string keystorePath = System.Environment.GetEnvironmentVariable("KEYSTORE_PATH") ?? "D:/java/Key/cannon_ball_crusher.jks";
            string keystorePass = System.Environment.GetEnvironmentVariable("KEYSTORE_PASSWORD") ?? "8750257510";
            string keyAlias = System.Environment.GetEnvironmentVariable("KEY_ALIAS") ?? "key0";
            string keyPass = System.Environment.GetEnvironmentVariable("KEY_PASSWORD") ?? "8750257510";

            if (System.IO.File.Exists(keystorePath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            EditorUserBuildSettings.development = isDebug;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);

            string outDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "releases"));
            if (!System.IO.Directory.Exists(outDir))
                System.IO.Directory.CreateDirectory(outDir);
            string outPath = System.IO.Path.Combine(outDir, fileName);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainGame.unity" },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = isDebug ? BuildOptions.Development : BuildOptions.None
            };

            string kind = isDebug ? "DEBUG APK" : (buildAppBundle ? "AAB" : "APK");
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[BallBlastSceneSetup] Android {kind} Build FAILED: {report.summary.result} ({report.summary.totalErrors} errors)");
                EditorApplication.Exit(1);
            }
            else
            {
                var fi = new System.IO.FileInfo(outPath);
                Debug.Log($"[BallBlastSceneSetup] Android {kind} Build SUCCEEDED in {report.summary.totalTime.TotalSeconds:0.0}s -> {outPath} ({fi.Length / (1024f * 1024f):0.00} MB)");
            }
        }
    }
}
#endif
