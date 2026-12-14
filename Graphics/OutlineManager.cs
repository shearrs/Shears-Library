using System.Collections.Generic;
using Shears.Logging;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shears.Graphics
{
    [NoAutoStaticsCleanup]
    public static class OutlineManager
    {
        private static readonly List<OutlineRenderPass> renderPasses = new();
        private static readonly List<ShearsOutline> outlineTargets = new();
        private static readonly Dictionary<int, List<ShearsOutline>> stencilGroups = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            renderPasses.Clear();
            outlineTargets.Clear();

            foreach (var group in stencilGroups.Values)
                CollectionUtil.ReleasePooled(group);

            stencilGroups.Clear();

            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            Application.quitting += OnApplicationQuit;
        }

        private static void OnApplicationQuit()
        {
            renderPasses.Clear();
            outlineTargets.Clear();
            stencilGroups.Clear();

            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            Application.quitting -= OnApplicationQuit;
        }

        /// <summary>
        /// Add a target to outline.
        /// </summary>
        /// <param name="target">The target to outline.</param>
        public static void AddOutline(ShearsOutline target)
        {
            outlineTargets.Add(target);
        }

        /// <summary>
        /// Remove an outline target.
        /// </summary>
        /// <param name="target">The target to remove.</param>
        /// <returns>Whether or not the target was in the outline list.</returns>
        public static bool RemoveOutline(ShearsOutline target)
        {
            return outlineTargets.Remove(target);
        }

        /// <summary>
        /// Clear all outline targets.
        /// </summary>
        public static void ClearOutlines()
        {
            outlineTargets.Clear();
        }

        private static void OnBeginCamera(ScriptableRenderContext _, Camera camera)
        {
            var cameraData = camera.GetUniversalAdditionalCameraData();

            if (
                cameraData == null
                || cameraData.renderType == CameraRenderType.Overlay
                || camera != Camera.main
            )
                return;

            foreach (var group in stencilGroups.Values)
                CollectionUtil.ReleasePooled(group);

            stencilGroups.Clear();

            foreach (var target in outlineTargets)
            {
                if (!stencilGroups.TryGetValue(target.StencilReference, out var group))
                {
                    CollectionUtil.GetPooled(out group);
                    stencilGroups[target.StencilReference] = group;
                }

                group.Add(target);
            }

            while (renderPasses.Count < stencilGroups.Count)
                renderPasses.Add(new());

            int passIndex = 0;
            foreach (var group in stencilGroups.Values)
            {
                var pass = renderPasses[passIndex];
                pass.SetTargets(group);

                cameraData.scriptableRenderer.EnqueuePass(pass);
                passIndex++;
            }
        }
    }
}
