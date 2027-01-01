Shader "ZombieSurvivor/Glazing"
{
    Properties { _Shards("Fractured", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            // Closed panes have a front and back. Blend only the face toward the camera.
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SurvivorSunDirection, _SurvivorSightLighting, _SurvivorWeatherHaze;
            float _Shards;
            float4 _DistrictFinish;
            struct V { float4 p : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 pane : TEXCOORD2; };
            V Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                V v;
                v.pane = float2(pos.x + pos.z, pos.y);
                v.world = TransformObjectToWorld(pos);
                v.p = TransformWorldToHClip(v.world);
                v.normal = TransformObjectToWorldNormal(normal);
                return v;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 n = normalize(i.normal);
                float3 r = reflect(-v, n);
                float rim = pow(1 - saturate(abs(dot(v,n))), 4);
                float night = saturate(_SurvivorSightLighting.y);
                float wet = _SurvivorWeatherHaze.y;
                float2 uv = i.pane * float2(21,4);
                if (_DistrictFinish.y >= 2) uv.y += _DistrictFinish.z * (.14 + .08*sin(floor(uv.x)));
                float2 q = frac(uv) - .5;
                float seed = frac(sin(dot(floor(uv),float2(23.5,51.2))) * 4321);
                q.x += (seed - .5) * .58;
                float drop = wet * step(.76, seed) * (1 - smoothstep(.035,.11,length(q*float2(1,1.8))));
                float trail = (1 - smoothstep(.012,.044,abs(q.x))) * smoothstep(0,.06,q.y) * (1 - smoothstep(.06,.44,q.y));
                drop += .33 * wet * step(.76,seed) * trail;
                drop *= 1 - smoothstep(.08, .45, fwidth(uv.x));
                float sky = smoothstep(-.24,.62,r.y + drop*.14);
                float light = pow(saturate(dot(r,_SurvivorSunDirection.xyz)),64);
                half3 tint = lerp(half3(.075,.16,.185),half3(.45,.715,.86),sky);
                tint += .18 * rim + .38 * light * (1 - night) + .20 * drop + .19 * _Shards;
                // Stationary mineral deposits around the sill, and condensation in wet areas.
                if (_DistrictFinish.y >= 2)
                {
                    // Distant roofline drawn in reflected direction, no dynamic objects.
                    float angle = atan2(r.x,r.z)*6.0;
                    float roof = frac(sin(floor(angle)*41.37)*388.3)*.29-.08;
                    float facade = (1-smoothstep(roof-.015,roof+.015,r.y));
                    tint *= 1 - facade * .32;
                    tint += .09*facade*step(.57,frac(angle*4))*step(.54,frac(r.y*41));
                }
                float band = pow(saturate(1 - abs(i.world.y - 1.0) * 1.9), 3);
                float stain = smoothstep(.54,.95,.5 + .27*sin(uv.x*.91) + .23*sin(uv.x*2.7)) * band;
                float cloud = _SurvivorWeatherHaze.x;
                half3 residue = wet > .5 ? half3(.60,.72,.68)
                    : cloud > .2 ? half3(.34,.13,.045) : half3(.89,.88,.75);
                tint = lerp(tint, residue, stain * _SurvivorWeatherHaze.z * .43);
                tint *= lerp(1,.38,night);
                return half4(tint, saturate(.28 + .42 * rim + .15 * drop + .35 * _Shards));
            }
            ENDHLSL
        }
    }
}
