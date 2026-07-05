using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TurupChaal.EditorTools
{
    public static class BuildAAB
    {
        private const string OutputDir = "Build";
        private const string OutputName = "turup-chaal.aab";

        [MenuItem("Turup Chaal/4. Build Android AAB")]
        public static void BuildFromMenu()
        {
            BuildAndroid();
        }

        public static void BuildAndroid()
        {
            PlayerSettingsConfigurator.Configure();

            string keystorePath = Environment.GetEnvironmentVariable("TURUP_KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("TURUP_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("TURUP_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("TURUP_KEY_PASS");

            if (!string.IsNullOrEmpty(keystorePath) && File.Exists(keystorePath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
                PlayerSettings.Android.keystorePass = keystorePass ?? "";
                PlayerSettings.Android.keyaliasName = keyAlias ?? "";
                PlayerSettings.Android.keyaliasPass = keyPass ?? "";
                Debug.Log("[Turup Chaal Build] Using keystore: " + keystorePath);
            }
            else
            {
                Debug.LogWarning("[Turup Chaal Build] No keystore configured. Building unsigned AAB. Set TURUP_KEYSTORE_PATH env var to sign.");
                PlayerSettings.Android.useCustomKeystore = false;
            }

            if (!Directory.Exists(OutputDir))
            {
                Directory.CreateDirectory(OutputDir);
            }

            string outputPath = Path.Combine(OutputDir, OutputName);

            string[] scenes = GetEnabledScenes();
            if (scenes.Length == 0)
            {
                throw new Exception("No scenes enabled in Build Settings. Run 'Turup Chaal/2. Build Main Scene' first.");
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
            EditorUserBuildSettings.development = false;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Turup Chaal Build] SUCCESS. Size: " + summary.totalSize + " bytes. Output: " + outputPath);
            }
            else
            {
                Debug.LogError("[Turup Chaal Build] FAILED. Result: " + summary.result);
                throw new Exception("Android AAB build failed: " + summary.result);
            }
        }

        private static string[] GetEnabledScenes()
        {
            var enabled = new System.Collections.Generic.List<string>();
            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
            {
                if (EditorBuildSettings.scenes[i].enabled)
                {
                    enabled.Add(EditorBuildSettings.scenes[i].path);
                }
            }
            return enabled.ToArray();
        }
    }
}
