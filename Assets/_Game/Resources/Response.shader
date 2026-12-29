Shader "ZombieSurvivor/Response"
{
    Properties { _Tint("Tint",Color)=(1,1,1,1) _Style("Style",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Tint;
            float _Style;
            struct V { float4 pos:SV_POSITION; float2 delta:TEXCOORD0; };
            V Vert(float3 p:POSITION)
            {
                V v;
                v.pos=TransformObjectToHClip(p);
                v.delta=p.xy;
                return v;
            }
            half4 Frag(V i):SV_Target
            {
                float d=length(i.delta);
                float a=_Style>1.5 ? 1-smoothstep(.5,.96,d) : _Style>.5 ?
                    1-smoothstep(.014,.088,abs(d-.84)) : 1-smoothstep(.16,1,d);
                if (_Style > 2.5)
                {
                    float2 foot = i.delta;
                    float ball = length((foot-float2(0,.36))*float2(1.18,1.62));
                    float heel = length((foot+float2(0,.57))*float2(1.53,2.69));
                    float tread = .74 + .26*smoothstep(.2,.8,abs(sin(foot.y*18+abs(foot.x)*3)));
                    a = (1-smoothstep(.79,1,min(ball,heel)))*tread;
                }
                return half4(_Tint.rgb,_Tint.a*a);
            }
            ENDHLSL
        }
    }
}
