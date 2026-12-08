Shader "PaintRush/Industrial Sprayer Signal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,0.2,0.2,1)
        [HDR] _EmissionColor ("Emission", Color) = (1,0.2,0.2,1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
            CBUFFER_END

            float4 Vert(float4 position : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(position.xyz);
            }

            half4 Frag() : SV_Target
            {
                half3 signal = 0.44h * _EmissionColor.rgb;
                return half4(signal + 0.02h * max(signal.r, max(signal.g, signal.b)), 1);
            }
            ENDHLSL
        }
    }
}
