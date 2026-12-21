using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Skyrage.Editor
{
    // Let the installed URP version serialize its own renderer and shader references.
    public static class FlightSetup
    {
        const string PipelinePath = "Assets/SkyragePipeline.asset";
        const string RendererPath = "Assets/UniversalRenderer.asset";

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += Prepare;

        [MenuItem("SKYRAGE/Prepare flight")]
        public static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || GraphicsSettings.defaultRenderPipeline)
                return;

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (!renderer && AssetDatabase.LoadMainAssetAtPath(RendererPath))
                {
                    Debug.LogError("Expected a UniversalRendererData at " + RendererPath);
                    return;
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                if (!renderer) pipeline.LoadBuiltinRendererData();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            AssetDatabase.SaveAssets();
        }
    }
}
