using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace AAOH.Presentation
{
    /// <summary>Transient camera effect for the 3D stage, before the overlay HUD.</summary>
    public sealed class ArenaShiftEffect : System.IDisposable
    {
        sealed class ShiftPass : ScriptableRenderPass
        {
            readonly Material material;

            public ShiftPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer data)
            {
                var resources = data.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer || material == null) return;

                var source = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                desc.name = "Arena shift";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                var result = graph.CreateTexture(desc);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, result, material, 0),
                    "AAOH Arena shift");
                resources.cameraColor = result;
            }
        }

        static readonly int Shift = Shader.PropertyToID("_Shift");
        static readonly int Accent = Shader.PropertyToID("_Accent");
        readonly Material material;
        readonly ShiftPass pass;
        Camera camera;
        int direction;

        public ArenaShiftEffect()
        {
            var shader = Resources.Load<Shader>("AAOH/ArenaShift");
            if (shader == null || !shader.isSupported) return;
            material = new Material(shader);
            pass = new ShiftPass(material);
        }

        public void Begin(int step, Color color)
        {
            Stop();
            if (material == null) return;
            camera = Camera.main;
            if (camera == null) return;
            direction = step;
            material.SetColor(Accent, color);
            material.SetVector(Shift, new Vector4(0, 0, direction, 0));
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        void Enqueue(ScriptableRenderContext context, Camera current)
        {
            if (current == camera && current.TryGetComponent(out UniversalAdditionalCameraData data))
                data.scriptableRenderer.EnqueuePass(pass);
        }

        public void SetProgress(float intensity, float time)
        {
            if (camera != null)
                material.SetVector(Shift, new Vector4(intensity, time, direction, 0));
        }

        public void Stop()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            camera = null;
        }

        public void Dispose()
        {
            Stop();
            if (material != null) Object.Destroy(material);
        }
    }
}
