using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameTrial.Editor
{
    /// <summary>
    /// Creates and assigns a URP pipeline so the greybox scene lights correctly on first open.
    /// </summary>
    [InitializeOnLoad]
    public static class UrpProjectSetup
    {
        public const string SettingsFolder = "Assets/_Project/Settings";
        public const string RendererPath = SettingsFolder + "/GameTrialRenderer.asset";
        public const string PipelinePath = SettingsFolder + "/GameTrialURP.asset";

        static UrpProjectSetup()
        {
            EditorApplication.delayCall += EnsurePipelineAssigned;
        }

        [MenuItem("GameTrial/Ensure URP Pipeline")]
        public static void EnsurePipelineAssigned()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsureFolders();
            UniversalRenderPipelineAsset pipeline = EnsurePipelineAsset();
            if (pipeline == null)
            {
                return;
            }

            if (GraphicsSettings.defaultRenderPipeline != pipeline)
            {
                GraphicsSettings.defaultRenderPipeline = pipeline;
            }

            QualitySettings.renderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);
        }

        public static UniversalRenderPipelineAsset EnsurePipelineAsset()
        {
            EnsureFolders();

            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }

            if (!AssetDatabase.IsValidFolder(SettingsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            }

            if (!Directory.Exists(SettingsFolder))
            {
                Directory.CreateDirectory(SettingsFolder);
            }
        }
    }
}
