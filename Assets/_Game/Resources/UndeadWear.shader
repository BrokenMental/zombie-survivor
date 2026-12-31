Shader "ZombieSurvivor/UndeadWear"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _MetallicGlossMap("Metal", 2D) = "white" {}
        _Smoothness("Smoothness", Range(0,1)) = 1
        _Wear("Damage stage", Float) = 1
        _Plate("Armor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        float _Wear, _Plate;
        // Complete shoulder shells have separate triangles from the sleeves below.
        // Collapse a lost shell to zero area in both the colour and shadow passes.
        float3 WornPosition(float3 pos, float2 tag)
        {
            if ((tag.x == 1 && _Wear >= 1) || (tag.x == 2 && _Wear >= 2)) return 0;
            if (tag.x > 5)
            {
                float gouge = saturate(1 - length((tag - float2(5.87,.04)) * float2(5,4)));
                pos.xz *= 1 - .15 * _Wear * gouge;
            }
            return pos;
        }
        ENDHLSL
        Pass
        {
            Name "WornForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WearVert
            #pragma fragment WearFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #define _METALLICSPECGLOSSMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            Varyings WearVert(Attributes v, out float2 tag : TEXCOORD11)
            {
                tag = v.staticLightmapUV;
                v.positionOS.xyz = WornPosition(v.positionOS.xyz, tag);
                return LitPassVertex(v);
            }

            half4 WearFrag(Varyings input, float2 tag : TEXCOORD11) : SV_Target
            {
                half4 color;
                LitPassFragment(input, color);
                bool left = abs(tag.x - 3) < .25;
                bool right = abs(tag.x - 4) < .25;
                if ((left && _Wear >= 2) || (right && _Wear >= 3))
                    color.rgb *= half3(.62,.34,.24);
                if (tag.x > 5)
                {
                    float2 p = tag - float2(6,0);
                    float edge = .021 * sin(47*p.y + 11*p.x) + .012 * sin(76*p.x - 17*p.y);
                    float cut = length((p - float2(-.145,.05)) * float2(1,.82)) + edge - .067 * _Wear;
                    float seam = abs(p.x - p.y * .67 + edge - .065) - .012;
                    if (_Wear >= 2) cut = min(cut, seam + max(0,abs(p.y)-.21));
                    if (_Wear >= 3) cut = min(cut, length(p - float2(.14,-.16)) - .098 - edge);
                    half light = max(.04,dot(color.rgb,half3(.3,.6,.1)));
                    half3 exposed = lerp(half3(.34,.066,.032),half3(.085,.115,.14),_Plate);
                    half3 rim = lerp(half3(1,.53,.21),half3(.84,.93,1),_Plate);
                    half rib = .76 + .24 * sin(105 * p.y - 18 * p.x + 35 * edge);
                    if (cut < 0) color.rgb = color.rgb * .19 + exposed * (light+.19) * rib;
                    else if (cut < .016) color.rgb = rim * (light + .32);
                }
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex WearShadow
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            Varyings WearShadow(Attributes v, float2 tag : TEXCOORD1)
            {
                v.positionOS.xyz = WornPosition(v.positionOS.xyz, tag);
                return ShadowPassVertex(v);
            }
            ENDHLSL
        }
    }
}
