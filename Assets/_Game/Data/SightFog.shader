Shader "ZombieSurvivor/SightFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_SurvivorSightRays);
            float4 _SurvivorSightOrigin;
            float4 _SurvivorSightForward;
            float4 _SurvivorSightLighting; // Visible radius, night blend, cone apex XZ
            float4 _SurvivorNearSight; // Player XZ, short night visibility radius, opening exterior darkness
            float4 _SurvivorDarkHaze; // No-lamp darkness haze, opening exterior darkness, night blend
            float4 _SurvivorBuildingLight; // x: dark interior, y: lit interior, z: flashlight on, w: hotel intro
            float4 _SurvivorBuildingBounds; // Current building center and extents on XZ
            float4 _SurvivorBeacon; // Rescue beacon XZ, power active, player elevated
            float4 _SurvivorStartingHouse; // Starting house center and extents on XZ
            float4 _SurvivorSunDirection; // Direction to the sun and sky warmth
            float4 _SurvivorArenaEdges; // Arena center and extents on XZ

            half3 SkyColor(float3 viewDirection, float night)
            {
                float horizon = 1 - saturate(viewDirection.y * 3);
                float warmth = _SurvivorSunDirection.w;
                half3 zenith = lerp(half3(.22, .46, .76), half3(.16, .12, .26), warmth);
                half3 horizonColor = lerp(half3(.68, .82, .94), half3(.92, .32, .10), warmth);
                half3 sky = lerp(zenith, horizonColor, horizon);
                float towardSun = dot(viewDirection, _SurvivorSunDirection.xyz);
                float sun = smoothstep(.9988, .9994, towardSun);
                float glow = smoothstep(.966, 1, towardSun) * .45;
                sky += half3(1, .66, .30) * (sun + glow);
                half3 murkySky = lerp(half3(.16, .19, .23), half3(.085, .105, .14), night);
                sky = lerp(sky, murkySky, _SurvivorDarkHaze.x);
                return lerp(sky, half3(.006, .010, .024), night * (1 - _SurvivorDarkHaze.x));
            }

            float BlindSpotFactor(float2 playerDelta, float nearDistance)
            {
                float backDot = dot(playerDelta / max(nearDistance, .0001), _SurvivorSightForward.xy);
                return smoothstep(.25, -.85, backDot);
            }

            void EvaluateDarkHaze(float3 position, float night, out float hazeWeight, out float mistAlpha, out float farMist)
            {
                float2 playerDelta = position.xz - _SurvivorNearSight.xy;
                float nearDistance = length(playerDelta);
                float2 outsideHouse = abs(position.xz - _SurvivorStartingHouse.xy) - _SurvivorStartingHouse.zw;
                float outdoors = smoothstep(-.05, .15, max(outsideHouse.x, outsideHouse.y));
                float hazeArea = max(outdoors * _SurvivorDarkHaze.y, night);
                hazeWeight = saturate(_SurvivorDarkHaze.x * hazeArea);
                float effectiveDistance = nearDistance * lerp(1.0, 1.25, BlindSpotFactor(playerDelta, nearDistance));
                float nearMist = smoothstep(4.2, 8.8, effectiveDistance);
                farMist = smoothstep(7.2, 16.5, effectiveDistance);
                mistAlpha = lerp(.02, .56, nearMist);
                mistAlpha = lerp(mistAlpha, .985, farMist);
            }

            float InCurrentBuilding(float3 position)
            {
                if (_SurvivorBuildingBounds.z <= .01) return 0;
                float2 delta = abs(position.xz - _SurvivorBuildingBounds.xy) - _SurvivorBuildingBounds.zw;
                return 1 - smoothstep(-.12, .12, max(delta.x, delta.y));
            }

            float SightShade(float3 position, float night)
            {
                float2 delta = position.xz - _SurvivorSightLighting.zw;
                float distance = length(delta);
                float radius = _SurvivorSightLighting.x;
                float2 sampledDelta = position.xz - _SurvivorSightOrigin.xy;
                float azimuth = atan2(sampledDelta.y, sampledDelta.x) / TWO_PI;
                float wall = SAMPLE_TEXTURE2D(_SurvivorSightRays, sampler_LinearRepeat, float2(azimuth, .5)).r * _SurvivorSightOrigin.z;
                float radiusShade = radius > .01 ? smoothstep(max(0, radius - lerp(5, 3, night)), radius, distance) : 1;
                float inRoom = InCurrentBuilding(position);
                // The sight rays stop at cover or at their range limit. Neither should darken sunlit streets.
                float wallShade = smoothstep(wall + .05, wall + .65, length(sampledDelta)) * saturate(night + inRoom);
                float facingDot = dot(delta / max(distance, .0001), _SurvivorSightForward.xy);
                float coneShade = 1 - smoothstep(_SurvivorSightForward.w, _SurvivorSightForward.z, facingDot);
                float2 playerDelta = position.xz - _SurvivorNearSight.xy;
                float nearDistance = length(playerDelta);
                float nearRadius = _SurvivorNearSight.z * lerp(1.0, .85, BlindSpotFactor(playerDelta, nearDistance));
                float nearLight = nearRadius > .01 ? lerp(.96, .88, night) * (1 - smoothstep(nearRadius * .58, nearRadius, nearDistance)) : 0;
                float shade = max(wallShade, min(max(radiusShade, coneShade), 1 - nearLight));
                // Keep the unlit-room effect inside the room and fade in the outdoor cone at dusk.
                float darkCone = saturate(night + inRoom * _SurvivorBuildingLight.x);
                shade = lerp(wallShade, shade, darkCone);
                float2 beyondArena = abs(position.xz - _SurvivorArenaEdges.xy) - _SurvivorArenaEdges.zw;
                float backdrop = smoothstep(-.3, 1.2, max(beyondArena.x, beyondArena.y));
                float haze = lerp(.04, .32, smoothstep(45, 160, distance));
                // Background mountains and water remain visible in daylight without extending combat vision.
                shade = lerp(shade, max(coneShade * darkCone, haze), backdrop * (1 - night));
                float hazeWeight, mistAlpha, farMist;
                EvaluateDarkHaze(position, night, hazeWeight, mistAlpha, farMist);
                // Remove the sharp fan cut whenever the player does not have a flashlight (both inside the starting house and outdoors).
                float noLamp = _SurvivorDarkHaze.x;
                float indoorBackShadow = noLamp * (1 - hazeWeight) * .18 * BlindSpotFactor(playerDelta, nearDistance) * smoothstep(2.4, 5.5, nearDistance);
                shade = lerp(shade, wallShade, noLamp);
                shade = max(shade, max(hazeWeight * mistAlpha, indoorBackShadow));

                if (inRoom > .001)
                {
                    // Keep daylight silhouettes visible through sight shading, even in unlit rooms.
                    shade = lerp(shade, wallShade, inRoom * _SurvivorBuildingLight.y);
                    float darkRoom = lerp(.22, .96, smoothstep(1.5, 4.4, nearDistance));
                    float beamCut = max(radiusShade, coneShade);
                    darkRoom *= lerp(1.0, beamCut, _SurvivorBuildingLight.z);
                    shade = max(shade, inRoom * _SurvivorBuildingLight.x * darkRoom);
                    float daylightLimit = lerp(.24, .48, _SurvivorBuildingLight.x);
                    daylightLimit = lerp(daylightLimit, .12, _SurvivorBuildingLight.w);
                    shade = lerp(shade, min(shade, daylightLimit), inRoom * (1 - night));
                }
                if (_SurvivorBeacon.z > .5 && position.y > 1.5)
                {
                    float beaconDist = length(position.xz - _SurvivorBeacon.xy);
                    float beaconGlow = (1 - smoothstep(1.2, 4.5, beaconDist)) * lerp(.55, 1.0, _SurvivorBeacon.w);
                    shade *= (1 - beaconGlow);
                }
                return shade;
            }
        ENDHLSL

        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_SurvivorSightOrigin.w < .5)
                    return 0;

                float2 screen = input.positionCS.xy / _ScaledScreenParams.xy;
                float depth = SampleSceneDepth(screen);
                #if UNITY_REVERSED_Z
                    bool isSky = depth < .00001;
                #else
                    bool isSky = depth > .99999;
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif

                float3 position = ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP);
                float night = _SurvivorSightLighting.y;
                if (isSky)
                    return half4(SkyColor(-GetWorldSpaceNormalizeViewDir(position), night), 1);

                half3 fog = lerp(half3(.016, .025, .046), half3(.004, .007, .015), night);
                float hazeWeight, mistAlpha, farMist;
                EvaluateDarkHaze(position, night, hazeWeight, mistAlpha, farMist);
                half3 nearMistColor = lerp(half3(.11, .135, .17), half3(.065, .08, .11), night);
                half3 farMistColor = lerp(half3(.17, .20, .24), half3(.095, .115, .15), night);
                half3 mistColor = lerp(nearMistColor, farMistColor, farMist);
                fog = lerp(fog, mistColor, hazeWeight);
                fog = lerp(fog, half3(.006, .009, .016), InCurrentBuilding(position) * _SurvivorBuildingLight.x);
                return half4(fog, SightShade(position, night));
            }
            ENDHLSL
        }

        Pass
        {
            Name "TravelerFill"
            ZTest LEqual
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex TravelerVert
            #pragma fragment TravelerFrag

            TEXTURE2D(_TravelerPalette);
            SAMPLER(sampler_TravelerPalette);

            struct TravelerAttributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct TravelerVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TravelerVaryings TravelerVert(TravelerAttributes input)
            {
                TravelerVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 TravelerFrag(TravelerVaryings input) : SV_Target
            {
                if (_SurvivorSightOrigin.w < .5)
                    return 0;

                half3 albedo = SAMPLE_TEXTURE2D(_TravelerPalette, sampler_TravelerPalette, input.uv).rgb;
                half key = saturate(dot(normalize(input.normalWS), half3(.41, .82, -.41)));
                half fill = .34 + .24 * key;
                if (input.uv.y < .25 && input.uv.x < .0625)
                    fill = lerp(.56, .38, _SurvivorSightLighting.y) + .22 * key;
                return half4(albedo * fill, SightShade(input.positionWS, _SurvivorSightLighting.y));
            }
            ENDHLSL
        }
    }
}
