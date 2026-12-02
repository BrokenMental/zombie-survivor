Shader "ZombieSurvivor/SightFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_SurvivorSightRays);
            float4 _SurvivorSightOrigin;
            float4 _SurvivorSightForward;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_SurvivorSightOrigin.w < .5)
                    return 0;

                float2 screen = input.positionCS.xy / _ScaledScreenParams.xy;
                float depth = SampleSceneDepth(screen);
                #if UNITY_REVERSED_Z
                    if (depth < .00001) return half4(.016, .025, .046, 1);
                #else
                    if (depth > .99999) return half4(.016, .025, .046, 1);
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif

                float3 position = ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP);
                float2 delta = position.xz - _SurvivorSightOrigin.xy;
                float distance = length(delta);
                float radius = _SurvivorSightOrigin.z;
                float azimuth = atan2(delta.y, delta.x) / TWO_PI;
                float wall = SAMPLE_TEXTURE2D(_SurvivorSightRays, sampler_LinearRepeat, float2(azimuth, .5)).r * radius;
                float radiusShade = smoothstep(radius - 5, radius, distance);
                float wallShade = smoothstep(wall + .05, wall + .65, distance);
                float facingDot = dot(delta / max(distance, .0001), _SurvivorSightForward.xy);
                float coneShade = (1 - smoothstep(_SurvivorSightForward.w, _SurvivorSightForward.z, facingDot))
                    * smoothstep(.75, 1.45, distance);
                return half4(.016, .025, .046, max(max(radiusShade, wallShade), coneShade));
            }
            ENDHLSL
        }
    }
}
