// Shader for drawing a fast hull outline. Needs to be stenciled by the OutlineStencil shader first.
Shader "Hidden/Outline"
{
    Properties
    {
        // The color of the outline.
        [MainColor] _Color("Color", Color) = (0.29, 0.525, 0.91, 1)

        // The width of the outline.
        _Width("Width", Range(0, 50)) = 6

        // The stencil value that this outline doesn't draw on (for masking out the mesh).
        [IntRange] _StencilRef("Stencil Ref", Range(1, 255)) = 1

        // The compare function for the depth test. Can be used for effects like drawing outlines behind objects.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4

        // The cull mode for the outline. This is a small optimization we can make as back faces don't need to be rendered for most outline types.
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0

        // Whether or not the outline writes to the depth buffer. Useful for certain outline overlaps.
        [Enum(Off, 0, On, 1)] _ZWrite("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        Pass
        {
            Name "Outline"

            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            Blend SrcAlpha OneMinusSrcAlpha

            Stencil {
                Ref [_StencilRef]
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Whether or not the outline draws and scales in screen-space.
            #pragma multi_compile _ DRAW_SCREEN_SPACE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // I chose to scale the width by a factor so that the numbers for width could be more ergonomic (i.e. 6 instead of 0.06).
            #define WIDTH_SCALE 0.01

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float4 smoothNormalTS : TEXCOORD7; // The OutlinePostProcessor puts smoothed normals in the 8th UV channel.
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Width;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 positionOS = IN.positionOS.xyz;
                float3 scale = float3(
                    length(unity_ObjectToWorld._m00_m10_m20),
                    length(unity_ObjectToWorld._m01_m11_m21),
                    length(unity_ObjectToWorld._m02_m12_m22)
                );

                // Divide by scale so outlines stay a consistent size no matter object scale.
                float widthFactor = WIDTH_SCALE * _Width;

                float3 bitangent = cross(IN.normal, IN.tangent.xyz) * IN.tangent.w;
                float3x3 tangentToObject = float3x3(IN.tangent.xyz, bitangent, IN.normal);
                float3 smoothNormal = normalize(mul(IN.smoothNormalTS, tangentToObject));
                
                #if DRAW_SCREEN_SPACE
                VertexPositionInputs positions = GetVertexPositionInputs(positionOS);
                float3 positionVS = positions.positionVS;
                float3 worldNormal = TransformObjectToWorldNormal(smoothNormal.xyz * scale);
                float3 viewNormal = normalize(TransformWorldToViewDir(worldNormal));
                positionVS = positionVS + viewNormal * -positionVS.z * widthFactor;

                OUT.positionCS = mul(GetViewToHClipMatrix(), float4(positionVS, 1.0));
                #else
                // Offset each vertex by the width in the direction of the smoothed normal.
                positionOS += widthFactor * smoothNormal.xyz / scale; 
                
                VertexPositionInputs positions = GetVertexPositionInputs(positionOS);
                OUT.positionCS = positions.positionCS;
                #endif
                
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
