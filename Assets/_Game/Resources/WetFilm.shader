Shader "ZombieSurvivor/WetFilm"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Equal ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Roof);
            SAMPLER(sampler_Roof);
            float4 _Area, _SurvivorSunDirection, _SurvivorSightLighting;
            struct V { float4 p : SV_POSITION; float3 world : TEXCOORD0; };
            V Vert(float3 pos : POSITION)
            {
                V v;
                v.world = TransformObjectToWorld(pos);
                v.p = TransformWorldToHClip(v.world);
                return v;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 uv = (i.world.xz - _Area.xy) * _Area.zw;
                float exposed = 1 - SAMPLE_TEXTURE2D(_Roof,sampler_Roof,uv).r;
                float2 t = i.world.xz * float2(1.43,2.72);
                float depth = sin(t.y + sin(t.x)) + .47*sin(2.3*t.x-t.y) + .15*sin(6.8*t.y+t.x);
                float pool = smoothstep(.28,1.06,depth);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float glint = pow(saturate(dot(reflect(-v,float3(0,1,0)),_SurvivorSunDirection.xyz)),40);
                float rim = pow(1-saturate(v.y),3);
                half3 tint = half3(.016,.037,.052) + half3(.31,.48,.59) * (rim + glint) * (.55 + pool);
                return half4(tint * (1 - .78*saturate(_SurvivorSightLighting.y)), exposed * (.14 + .27*pool));
            }
            ENDHLSL
        }
    }
}
