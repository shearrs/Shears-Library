Shader "Hidden/OutlineFill"
{   
    Properties
    {
        [MainColor] _Color("Color", Color) = (1, 1, 1, 0.5)
        [IntRange] _StencilRef("Stencil Ref", Range(1, 255)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination Blend", Float) = 10
    }
    SubShader
    {
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        ENDHLSL

        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline" = "UniversalPipeline" }
        LOD 100

        ZWrite Off
        Blend [_SrcBlend] [_DstBlend]

        Stencil {
            Ref [_StencilRef]
            Comp Equal
        }

        Pass
        {
            Name "OutlineFill"

            HLSLPROGRAM
            
            #pragma vertex Vert
            #pragma fragment Frag

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            float4 Frag(Varyings input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
