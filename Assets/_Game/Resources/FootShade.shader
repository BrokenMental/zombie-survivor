Shader "ZombieSurvivor/FootShade"
{
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos : SV_POSITION; float2 offset : TEXCOORD0; };
            V Vert(float3 p : POSITION)
            {
                V v;
                v.pos = TransformObjectToHClip(p);
                v.offset = p.xz;
                return v;
            }
            half4 Frag(V v) : SV_Target
            {
                half a = saturate(1 - dot(v.offset, v.offset));
                return half4(.026, .019, .018, .57 * a * a);
            }
            ENDHLSL
        }
    }
}
