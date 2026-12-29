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
                return half4(_Tint.rgb,_Tint.a*a);
            }
            ENDHLSL
        }
    }
}
