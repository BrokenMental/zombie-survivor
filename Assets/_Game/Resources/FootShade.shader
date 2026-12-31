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
                half spread = min(.42, .5 * fwidth(r));
                half soft = 1 - smoothstep(-spread, 1, r);
                // The heel and forefoot have a narrow bridge. Soften it at subpixel scales.
                p.x *= 1.74 + .23 * cos(6 * p.y + .65) - .14 * p.y;
                p.y *= 1.28;
                half sole = 1 - smoothstep(.045 - spread, 1 + spread, dot(p,p));
                return half4(.008,.011,.019,.29 * soft * soft + .49 * sole);
            }
            ENDHLSL
        }
    }
}
