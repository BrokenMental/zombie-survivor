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
                half2 p = v.offset;
                half r = dot(p,p);
                half soft = 1 - smoothstep(0,1,r);
                p.x *= 1 + .15 * cos(6 * p.y);
                half sole = saturate(1 - dot(p * half2(1.72,1.32),p * half2(1.72,1.32)));
                return half4(.008,.011,.019,.28 * soft * soft + .46 * smoothstep(0,1,sole));
            }
            ENDHLSL
        }
    }
}
