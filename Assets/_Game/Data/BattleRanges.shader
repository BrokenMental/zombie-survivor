Shader "ZombieSurvivor/BattleRanges"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct VertexInput
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Interpolators
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Interpolators Vert(VertexInput input)
            {
                Interpolators output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Interpolators input) : SV_Target
            {
                return input.color;
            }
            ENDHLSL
        }
    }
}
