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
            float4 _DistrictFinish, _SurvivorWeatherHaze;
            float _RoadHeight;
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
                float rain = saturate(_SurvivorWeatherHaze.y);
                clip(rain - .001);
                float exposed = rain * (1 - SAMPLE_TEXTURE2D(_Roof,sampler_Roof,uv).r);
                float2 t = i.world.xz * float2(1.43,2.72);
                float depth = sin(t.y + sin(t.x)) + .47*sin(2.3*t.x-t.y) + .15*sin(6.8*t.y+t.x);
                if (_DistrictFinish.y >= 2)
                {
                    float2 p = i.world.xz*.68;
                    float2 tile = floor(p), f = smoothstep(0,1,frac(p));
                    float4 taps = frac(sin(dot(tile,float2(19.27,73.14))+float4(0,19.27,73.14,92.41))*7221.1);
                    float noise = lerp(lerp(taps.x,taps.y,f.x),lerp(taps.z,taps.w,f.x),f.y);
                    float trough = smoothstep(.015,.12,_RoadHeight-i.world.y);
                    depth = depth*.07 + 1.42*noise - .24 + .20*trough;
                    if (_DistrictFinish.y >= 8)
                    {
                        float2 id = floor(i.world.xz*1.63);
                        float2 jitter = frac(sin(float2(dot(id,float2(7.3,21.7)),dot(id,float2(19.2,5.3))))*5217.1);
                        float2 cell = frac(i.world.xz*1.63)-.5 + .31*(jitter-.5);
                        float phase = frac(_DistrictFinish.z*1.45 + jitter.x);
                        depth += .14*(1-phase)*(1-smoothstep(.008,.034,abs(length(cell)-phase*.30)));
                    }
                }
                float pool = smoothstep(.28,1.06,depth);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float glint = pow(saturate(dot(reflect(-v,float3(0,1,0)),_SurvivorSunDirection.xyz)),40);
                float rim = pow(1-saturate(v.y),3);
                half3 tint = half3(.016,.037,.052) + half3(.31,.48,.59) * (rim + glint) * (.55 + pool);
                float azimuth = atan2(v.x, v.z) * 8;
                float skyline = .09 + .25 * frac(sin(floor(azimuth)) * 1328.2);
                tint += pool * rim * smoothstep(skyline-.025,skyline+.025,v.y + .025*depth) * half3(.22,.31,.4);
                return half4(tint * (1 - .78*saturate(_SurvivorSightLighting.y)), exposed * (_DistrictFinish.y >= 2 ? .09 + .19*pool : .14 + .27*pool));
            }
            ENDHLSL
        }
    }
}
