using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OopLab
{
    public static class UrpSetup
    {
        const string SettingsFolder = "Assets/Settings";
        const string PipelinePath = SettingsFolder + "/URP_Asset.asset";
        const string RendererPath = SettingsFolder + "/URP_Renderer.asset";
        const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat";

        public static void Convert()
        {
            string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Submissions", "urp-result.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            try
            {
                var pipeline = EnsurePipeline();
                AssignPipeline(pipeline);
                EnsureGlobalSettings();
                AssignLitToScene();
                PlayerSettings.colorSpace = ColorSpace.Linear;
                AssetDatabase.SaveAssets();

                var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
                if (GraphicsSettings.defaultRenderPipeline != pipeline)
                    throw new InvalidOperationException("Graphics settings did not keep the URP asset.");
                if (lit == null || lit.shader == null || lit.shader.name != "Universal Render Pipeline/Lit")
                    throw new InvalidOperationException("URP Lit shader is not assigned.");
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    if (QualitySettings.renderPipeline != pipeline)
                        throw new InvalidOperationException("Quality level " + i + " is not using URP.");
                }

                File.WriteAllText(reportPath, "URP\n" + pipeline.name + "\n" + lit.shader.name + "\n");
                Debug.Log("URP");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                File.WriteAllText(reportPath, "NOT URP\n" + exception);
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static UniversalRenderPipelineAsset EnsurePipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing != null && existing.rendererDataList.Length > 0 && existing.rendererDataList[0] != null)
                return existing;

            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var createRenderer = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
            var renderer = (ScriptableRendererData)createRenderer.Invoke(null, new object[] { RendererPath, RendererType.UniversalRenderer, false, "Renderer" });
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        static void AssignPipeline(UniversalRenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void EnsureGlobalSettings()
        {
            var settingsType = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
            var ensure = settingsType.GetMethod("Ensure", BindingFlags.NonPublic | BindingFlags.Static);
            ensure.Invoke(null, new object[] { true });
        }

        static void AssignLitToScene()
        {
            var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
            if (lit == null)
                throw new InvalidOperationException("URP Lit material is missing.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/OopReview.unity", OpenSceneMode.Single);
            foreach (var meshRenderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                meshRenderer.sharedMaterial = lit;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
