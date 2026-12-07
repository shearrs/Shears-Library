// Shader for masking out a mesh so that an outline doesn't get drawn over it.
Shader "Hidden/OutlineStencil"
{
    Properties
    {
        // The stencil value that this shader writes to the buffer. Each outline should ideally have a different stencil value to prevent intersection artifacts.
        [IntRange] _StencilRef("Stencil Ref", Range(1, 255)) = 1

        // The compare function for the stencil. Can be used for effects like drawing an outline behind objects.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        Pass
        {
            Name "Outline Stencil"

            Offset -1, -1
            Cull Off
            ZTest [_ZTest]
            ZWrite Off
            ColorMask 0

            Stencil
            {
                Ref [_StencilRef]
                Comp Always
                Pass Replace
            }
        }
    }
}
