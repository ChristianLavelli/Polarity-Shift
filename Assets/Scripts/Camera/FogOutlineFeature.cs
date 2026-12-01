using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Draws a selected visible surfaces into an edge buffer, then overlays their edges after particles.
public class FogOutlineFeature : ScriptableRendererFeature
{
    [SerializeField] private Material outlineMaterial;
    private OutlinePass pass;

    // Creates the Render Graph pass after transparent fog and before post processing.
    public override void Create()
    {
        pass = new OutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
    }

    // Enqueues the effect only for a gameplay camera carrying an active fog controller.
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        Camera camera = renderingData.cameraData.camera;
        if (outlineMaterial == null || renderingData.cameraData.cameraType != CameraType.Game ||
            !camera.TryGetComponent(out FogOutlineController controller) ||
            !controller.isActiveAndEnabled || controller.Player == null || controller.Visibility <= 0f)
            return;
        pass.Setup(outlineMaterial, controller);
        renderer.EnqueuePass(pass);
    }

    private sealed class OutlinePass : ScriptableRenderPass
    {
        private static readonly int PlayerId = Shader.PropertyToID("_FogPlayer");
        private static readonly int SettingsId = Shader.PropertyToID("_FogSettings");
        private static readonly int ColourId = Shader.PropertyToID("_FogColour");
        private static readonly List<ShaderTagId> Tags = new()
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };
        private Material material;
        private FogOutlineController controller;

        private sealed class MaskData
        {
            public RendererListHandle renderers;
        }
        private sealed class CompositeData
        {
            public TextureHandle mask;
            public Material material;
        }

        // Requests the camera depth texture needed for local world space outline fading.
        public OutlinePass()
        {
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        // Stores this camera's material and controller for recording the frame's passes.
        public void Setup(Material outlineMaterial, FogOutlineController settings)
        {
            material = outlineMaterial;
            controller = settings;
        }

        // Records a depth tested normal and depth buffer and a blended fullscreen edge overlay.
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameContext)
        {
            UniversalResourceData resources = frameContext.Get<UniversalResourceData>();
            UniversalCameraData camera = frameContext.Get<UniversalCameraData>();
            UniversalRenderingData rendering = frameContext.Get<UniversalRenderingData>();
            UniversalLightData lights = frameContext.Get<UniversalLightData>();
            Vector3 position = controller.Player.position;
            material.SetVector(PlayerId, new Vector4(position.x, position.y, position.z, 0f));
            material.SetVector(SettingsId, new Vector4(controller.Radius, controller.Feather,
                controller.LineWidth, controller.Visibility));
            material.SetColor(ColourId, controller.OutlineColour);

            RenderTextureDescriptor descriptor = camera.cameraTargetDescriptor;
            descriptor.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
            descriptor.depthBufferBits = 0;
            descriptor.bindMS = false;
            TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor,
                "Fog selected surface buffer", true, FilterMode.Point);

            using (var builder = graph.AddRasterRenderPass<MaskData>("Fog selected surfaces", out var data))
            {
                DrawingSettings drawing = RenderingUtils.CreateDrawingSettings(Tags, rendering,
                    camera, lights, camera.defaultOpaqueSortFlags);
                drawing.overrideMaterial = material;
                drawing.overrideMaterialPassIndex = 0;
                FilteringSettings filtering = new(RenderQueueRange.opaque,
                    camera.camera.cullingMask, FogOutlineController.SelectionBit);
                data.renderers = graph.CreateRendererList(new RendererListParams(
                    rendering.cullResults, drawing, filtering));
                builder.UseRendererList(data.renderers);
                builder.SetRenderAttachment(mask, 0);
                // Reads the existing solid geometry depth: outlines cannot reveal objects behind walls.
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc(static (MaskData draw, RasterGraphContext context) => DrawMask(draw, context));
            }
            using (var builder = graph.AddRasterRenderPass<CompositeData>("Fog navigation outlines", out var data))
            {
                data.mask = mask;
                data.material = material;
                builder.UseTexture(mask, AccessFlags.Read);
                builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (CompositeData draw, RasterGraphContext context) => DrawOutline(draw, context));
            }
        }

        // Redraws only selected opaque surfaces that pass the camera's existing depth test.
        private static void DrawMask(MaskData data, RasterGraphContext context)
        {
            context.cmd.ClearRenderTarget(false, true, Color.clear);
            context.cmd.DrawRendererList(data.renderers);
        }

        // Samples the selected surface buffer and alpha blends the edges over the fogged scene.
        private static void DrawOutline(CompositeData data, RasterGraphContext context)
        {
            Blitter.BlitTexture(context.cmd, data.mask, new Vector4(1f, 1f, 0f, 0f), data.material, 1);
        }
    }
}