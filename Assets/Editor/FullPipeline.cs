using UnityEditor;
using UnityEngine;

namespace TurupChaal.EditorTools
{
    public static class FullPipeline
    {
        [MenuItem("Turup Chaal/RUN ALL (Sprites + Scene + Settings + Build)")]
        public static void RunAllInteractive()
        {
            RealCardImporter.Import();
            SceneAutoWire.BuildMainScene();
            PlayerSettingsConfigurator.Configure();
            BuildAAB.BuildAndroid();
        }

        public static void RunAllHeadless()
        {
            Debug.Log("[Turup Chaal Pipeline] Step 1/4: Importing card sprites");
            RealCardImporter.Import();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Turup Chaal Pipeline] Step 2/4: Building main scene");
            SceneAutoWire.BuildMainScene();
            AssetDatabase.SaveAssets();

            Debug.Log("[Turup Chaal Pipeline] Step 3/4: Configuring player settings");
            PlayerSettingsConfigurator.Configure();
            AssetDatabase.SaveAssets();

            Debug.Log("[Turup Chaal Pipeline] Step 4/4: Building Android AAB");
            BuildAAB.BuildAndroid();
        }
    }
}
