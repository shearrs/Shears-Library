using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Shears.Graphics
{
    public class OutlineRenderPass : ScriptableRenderPass
    {
        private readonly List<ShearsOutline> targets = new();

        private class PassData
        {
            public ShearsOutline Target { get; set; }
            public TextureHandle FillTexture { get; set; }
        }

        public OutlineRenderPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();

            if (
                resourceData.isActiveTargetBackBuffer
                || !resourceData.activeColorTexture.IsValid()
                || targets.Count == 0
            )
                return;

            foreach (var target in targets)
            {
                target.UpdateMaterials();

                AddStencilPass(renderGraph, resourceData, target);

                if (target.FillColor.HasValue)
                    AddFillPass(renderGraph, resourceData, target);

                if (
                    target.Color.HasValue
                    && (
                        target.GetTargetWidth() > 0.0f
                        || target.DrawMode == OutlineDrawMode.Silhouette
                    )
                )
                    AddOutlinePass(renderGraph, resourceData, target);
            }
        }

        public void SetTargets(IReadOnlyList<ShearsOutline> targets)
        {
            this.targets.Clear();
            this.targets.AddRange(targets);
        }

        private void AddStencilPass(
            RenderGraph renderGraph,
            UniversalResourceData resourceData,
            ShearsOutline target
        )
        {
            using var builder = renderGraph.AddRasterRenderPass<PassData>(
                $"Outline Stencil {target.name}",
                out var passData
            );

            passData.Target = target;

            builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture);

            builder.SetRenderFunc(
                static (PassData data, RasterGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;
                    var target = data.Target;

                    if (target == null)
                        return;

                    foreach (var renderer in target.Renderers)
                    {
                        if (!renderer.isVisible)
                            continue;

                        for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                            cmd.DrawRenderer(renderer, target.StencilMaterial, i);
                    }
                }
            );
        }

        private void AddOutlinePass(
            RenderGraph renderGraph,
            UniversalResourceData resourceData,
            ShearsOutline target
        )
        {
            using var builder = renderGraph.AddRasterRenderPass<PassData>(
                $"Outline {target.name}",
                out var passData
            );

            passData.Target = target;

            builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture);

            builder.SetRenderFunc(
                static (PassData data, RasterGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;
                    var target = data.Target;

                    if (target == null)
                        return;

                    foreach (var renderer in target.Renderers)
                    {
                        if (!renderer.isVisible)
                            continue;

                        for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                            cmd.DrawRenderer(renderer, target.OutlineMaterial, i);
                    }
                }
            );
        }

        private void AddFillPass(
            RenderGraph renderGraph,
            UniversalResourceData resourceData,
            ShearsOutline target
        )
        {
            var source = resourceData.activeColorTexture;
            var fill = renderGraph.CreateTexture(source.GetDescriptor(renderGraph));

            renderGraph.AddBlitPass(
                source,
                fill,
                Vector2.one,
                Vector3.zero,
                passName: "Copy Source for Outline Fill"
            );

            using var builder = renderGraph.AddRasterRenderPass<PassData>(
                $"Outline {target.name}",
                out var passData
            );

            passData.Target = target;
            passData.FillTexture = fill;

            builder.UseTexture(fill);
            builder.SetRenderAttachment(source, 0);
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture);

            builder.SetRenderFunc(
                static (PassData data, RasterGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;

                    Blitter.BlitTexture(
                        cmd,
                        data.FillTexture,
                        new Vector4(1, 1, 0, 0),
                        data.Target.FillMaterial,
                        0
                    );
                }
            );
        }
    }
}
