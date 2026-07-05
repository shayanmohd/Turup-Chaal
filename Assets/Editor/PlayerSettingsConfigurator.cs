using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace TurupChaal.EditorTools
{
    public static class PlayerSettingsConfigurator
    {
        public const string PackageName = "com.socialsure.turupchaal";
        public const string ProductName = "Turup Chaal";
        public const string CompanyName = "Turup Chaal";
        public const string Version = "1.0.4";
        public const int BundleVersionCode = 6;

        [MenuItem("Turup Chaal/3. Configure Android Build Settings")]
        public static void Configure()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            string jdkPath = System.Environment.GetEnvironmentVariable("TURUP_JDK_PATH");
            if (!string.IsNullOrEmpty(jdkPath) && System.IO.Directory.Exists(jdkPath))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = jdkPath;
                Debug.Log("[Turup Chaal] JDK overridden to: " + jdkPath);
            }

            // Use the standalone Android SDK/NDK instead of Unity's bundled copy
            // (Hub could not download the SDK/NDK modules on this machine). Env vars
            // TURUP_ANDROID_SDK / TURUP_ANDROID_NDK override the defaults below.
            string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            string sdkPath = System.Environment.GetEnvironmentVariable("TURUP_ANDROID_SDK");
            if (string.IsNullOrEmpty(sdkPath))
            {
                sdkPath = System.IO.Path.Combine(home, "Library/Android/sdk");
            }
            if (System.IO.Directory.Exists(sdkPath))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdkPath;
                Debug.Log("[Turup Chaal] Android SDK set to: " + sdkPath);
            }
            else
            {
                Debug.LogError("[Turup Chaal] Android SDK not found at: " + sdkPath);
            }

            string ndkPath = System.Environment.GetEnvironmentVariable("TURUP_ANDROID_NDK");
            if (string.IsNullOrEmpty(ndkPath))
            {
                ndkPath = System.IO.Path.Combine(sdkPath, "ndk/23.1.7779620");
            }
            if (System.IO.Directory.Exists(ndkPath))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndkPath;
                Debug.Log("[Turup Chaal] Android NDK set to: " + ndkPath);
            }
            else
            {
                Debug.LogError("[Turup Chaal] Android NDK not found at: " + ndkPath);
            }

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);

            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.useAPKExpansionFiles = false;

            EditorUserBuildSettings.buildAppBundle = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_0);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.gcIncremental = true;

            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.use32BitDisplayBuffer = true;
            PlayerSettings.MTRendering = true;

            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android) ?? string.Empty;

            bool photonPresent = System.IO.Directory.Exists("Assets/Photon/PhotonUnityNetworking");
            bool adMobPresent = System.IO.Directory.Exists("Assets/GoogleMobileAds")
                                || System.IO.File.Exists("Assets/Plugins/Android/GoogleMobileAdsPlugin.androidlib/AndroidManifest.xml")
                                || System.IO.Directory.Exists("Assets/Plugins/iOS/GoogleMobileAds");

            System.Collections.Generic.List<string> tokens = new System.Collections.Generic.List<string>();
            string[] existingTokens = defines.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < existingTokens.Length; i++)
            {
                string trimmed = existingTokens[i].Trim();
                if (trimmed == "PHOTON_UNITY_NETWORKING" || trimmed == "GOOGLE_MOBILE_ADS") continue;
                if (!tokens.Contains(trimmed)) tokens.Add(trimmed);
            }
            if (photonPresent) tokens.Add("PHOTON_UNITY_NETWORKING");
            if (adMobPresent) tokens.Add("GOOGLE_MOBILE_ADS");

            defines = string.Join(";", tokens);
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, defines);
            Debug.Log("[Turup Chaal] Defines set: '" + defines + "' | PhotonPresent=" + photonPresent + " AdMobPresent=" + adMobPresent);

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
            EditorUserBuildSettings.development = false;

            QualitySettings.vSyncCount = 0;

            ApplyAppIcon();

            AssetDatabase.SaveAssets();
            Debug.Log("[Turup Chaal] Android player settings configured. Package: " + PackageName + " | versionCode=" + BundleVersionCode);
        }

        private static void ApplyAppIcon()
        {
            string iconPath = "Assets/Resources/UI/AppIcon.png";
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex == null)
            {
                Debug.Log("[Turup Chaal] App icon not found at " + iconPath + ". Run \"Build Main Scene\" to import logo first.");
                return;
            }

            Texture2D[] icons = { iconTex };
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, icons);
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
        }
    }
}
