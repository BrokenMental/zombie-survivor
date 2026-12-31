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
            float4 _SurvivorSightOrigin; // XZ, maximum distance, ray count (zero while inactive)
            float _DistrictDrawRange;
            float4 _DistrictFinish;
            float4 _DistrictEffects; // Intro focus, atmospheric perspective, shafts, unused
            float4 _SurvivorSightForward;
            float4 _SurvivorSightLighting; // Visible radius, night blend, cone apex XZ
            float4 _SurvivorNearSight; // Player XZ, short night visibility radius, opening exterior darkness
            float4 _SurvivorDarkHaze; // No-lamp darkness haze, opening exterior darkness, night blend
            float4 _SurvivorWeatherHaze; // Cloud cover, rain, grading, lightning
            float4 _SurvivorBuildingLight; // x: dark interior, y: lit interior, z: flashlight on, w: hotel intro
            float4 _SurvivorBuildingBounds; // Current building center and extents on XZ
            float4 _SurvivorBuildingHeight; // Floor, ceiling, adaptation, physically indoors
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
                sky += half3(1, .66, .30) * (sun + glow) * (1 - _SurvivorWeatherHaze.x);
                half3 overcast = lerp(half3(.32, .38, .46), half3(.57, .64, .70), horizon);
                sky = lerp(sky, overcast, _SurvivorWeatherHaze.x);
                half3 murkySky = lerp(half3(.16, .19, .23), half3(.085, .105, .14), night);
                sky = lerp(sky, murkySky, _SurvivorDarkHaze.x);
                return lerp(sky, half3(.025, .040, .072), night * (1 - _SurvivorDarkHaze.x));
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
                float effectiveDistance = nearDistance * lerp(1.0, 1.09, BlindSpotFactor(playerDelta, nearDistance));
                float nearMist = smoothstep(5.8, 14.5, effectiveDistance);
                farMist = smoothstep(12.0, 34.0, effectiveDistance);
                mistAlpha = lerp(.015, .30, nearMist);
                mistAlpha = lerp(mistAlpha, .72, farMist);
            }

            float InCurrentBuilding(float3 position)
            {
                if (_SurvivorBuildingBounds.z <= .01) return 0;
                float2 delta = abs(position.xz - _SurvivorBuildingBounds.xy) - _SurvivorBuildingBounds.zw;
                float spread = max(delta.x, delta.y);
                float height = max(_SurvivorBuildingHeight.x - position.y, position.y - _SurvivorBuildingHeight.y);
                return (1 - smoothstep(-.12, .12, spread)) * (1 - smoothstep(.025, .14, height)) * _SurvivorBuildingHeight.z;
            }

            float SightShade(float3 position, float night)
            {
                float inRoom = InCurrentBuilding(position);
                float roomShade = lerp(lerp(.05, .14, night), lerp(.175, .425, night), _SurvivorBuildingLight.x);
                roomShade = lerp(roomShade, min(roomShade, .11), _SurvivorBuildingLight.w);
                if (inRoom >= .999) return roomShade;
                float2 delta = position.xz - _SurvivorSightLighting.zw;
                float distance = length(delta);
                float radius = _SurvivorSightLighting.x;
                float2 sampledDelta = position.xz - _SurvivorSightOrigin.xy;
                float azimuth = atan2(sampledDelta.y, sampledDelta.x) / TWO_PI;
                // At window edges, interpolate visibility rather than depths on opposite sides of a wall.
                float texel = rcp(_SurvivorSightOrigin.w);
                float sampleX = azimuth * _SurvivorSightOrigin.w - .5;
                float u = (floor(sampleX) + .5) * texel;
                float2 wall = float2(
                    SAMPLE_TEXTURE2D_LOD(_SurvivorSightRays, sampler_LinearRepeat, float2(u, .5), 0).r,
                    SAMPLE_TEXTURE2D_LOD(_SurvivorSightRays, sampler_LinearRepeat, float2(u + texel, .5), 0).r)
                    * _SurvivorSightOrigin.z;
                float radiusShade = radius > .01 ? smoothstep(max(0, radius - lerp(5, 3, night)), radius, distance) : 1;
                // The sight rays stop at cover or at their range limit. Neither should darken sunlit streets.
                float2 covered = smoothstep(wall + .05, wall + .75, length(sampledDelta).xx);
                float wallShade = lerp(covered.x, covered.y, frac(sampleX)) * night;
                float facingDot = dot(delta / max(distance, .0001), _SurvivorSightForward.xy);
                float coneShade = 1 - smoothstep(_SurvivorSightForward.w, _SurvivorSightForward.z, facingDot);
                float2 playerDelta = position.xz - _SurvivorNearSight.xy;
                float nearDistance = length(playerDelta);
                float nearRadius = _SurvivorNearSight.z * lerp(1.0, .92, BlindSpotFactor(playerDelta, nearDistance));
                float nearLight = nearRadius > .01 ? lerp(.96, .88, night) * (1 - smoothstep(nearRadius * .58, nearRadius, nearDistance)) : 0;
                float shade = max(wallShade, min(max(radiusShade, coneShade), 1 - nearLight));
                float darkCone = night;
                shade = lerp(wallShade, shade, darkCone);
                float2 beyondArena = abs(position.xz - _SurvivorArenaEdges.xy) - _SurvivorArenaEdges.zw;
                float backdrop = smoothstep(-.3, 1.2, max(beyondArena.x, beyondArena.y));
                float haze = lerp(.04, .32, smoothstep(45, 160, distance));
                // Background mountains and water remain visible in daylight without extending combat vision.
                shade = lerp(shade, max(coneShade * darkCone, haze), backdrop * (1 - night));
                float hazeWeight, mistAlpha, farMist;
                EvaluateDarkHaze(position, night, hazeWeight, mistAlpha, farMist);
                // Remove the sharp outdoor fan cut whenever the player does not have a flashlight.
                float noLamp = _SurvivorDarkHaze.x;
                float backShadow = noLamp * (1 - hazeWeight) * .10 * BlindSpotFactor(playerDelta, nearDistance) * smoothstep(5, 10, nearDistance);
                shade = lerp(shade, wallShade, noLamp);
                shade = max(shade, max(hazeWeight * mistAlpha, backShadow));
                float dense = smoothstep(.88, 1, _SurvivorWeatherHaze.x);
                float weatherMist = _SurvivorWeatherHaze.x * (.48 + .33 * dense) * smoothstep(11 - 7*dense, 49 - 25*dense, nearDistance);
                shade = min(saturate(shade + weatherMist * (1 - shade)), lerp(.81, .70, night));
                shade *= lerp(.32, 1, smoothstep(3, 9, nearDistance));
                if (_SurvivorBeacon.z > .5 && position.y > 1.5)
                {
                    float beaconDist = length(position.xz - _SurvivorBeacon.xy);
                    float beaconGlow = (1 - smoothstep(1.2, 4.5, beaconDist)) * lerp(.55, 1.0, _SurvivorBeacon.w);
                    shade *= (1 - beaconGlow);
                }
                return lerp(shade, roomShade, inRoom);
            }

            float RainStreaks(float2 screen)
            {
                if (_SurvivorWeatherHaze.y < .5 || _SurvivorBuildingHeight.w > .5) return 0;
                float2 rain = float2(screen.x * (_ScaledScreenParams.x / _ScaledScreenParams.y) + screen.y * .20,
                    screen.y - _Time.y * 1.35) * float2(184, 24);
                float2 tile = floor(rain);
                float seed = frac(sin(dot(tile, float2(127.1, 311.7))) * 43758.5453);
                float2 cell = frac(rain);
                float streak = (1 - smoothstep(.026, .16, abs(cell.x - .5))) * smoothstep(.1, .31, cell.y)
                    * (1 - smoothstep(.54, .91, cell.y));
                float heavy = saturate(_SurvivorWeatherHaze.y - 1);
                return streak * step(.84 - heavy * .23, seed) * (.15 + heavy * .06)
                    * smoothstep(.5, 1, _SurvivorWeatherHaze.y);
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
                float rain = RainStreaks(screen);
                if (isSky)
                    return half4(lerp(SkyColor(-GetWorldSpaceNormalizeViewDir(position), night), half3(.57, .68, .78), rain), 1);

                half3 fog = lerp(half3(.016, .025, .046), half3(.004, .007, .015), night);
                float hazeWeight, mistAlpha, farMist;
                EvaluateDarkHaze(position, night, hazeWeight, mistAlpha, farMist);
                half3 nearMistColor = lerp(half3(.11, .135, .17), half3(.065, .08, .11), night);
                half3 farMistColor = lerp(half3(.17, .20, .24), half3(.095, .115, .15), night);
                half3 mistColor = lerp(nearMistColor, farMistColor, farMist);
                float inRoom = InCurrentBuilding(position);
                fog = lerp(fog, mistColor, hazeWeight * (1 - inRoom));
                half3 weatherTint = lerp(half3(.35, .42, .49), half3(.085, .12, .18), night);
                fog = lerp(fog, weatherTint, (1 - inRoom) * _SurvivorWeatherHaze.x * .62);
                fog = lerp(fog, half3(.006, .009, .016), inRoom * _SurvivorBuildingLight.x);
                float shade = SightShade(position, night);
                // Blend toward the local horizon before the layer cutoff. Use the same range
                // across the screen, including outdoor scenery seen through a window.
                if (_DistrictDrawRange > 0 && unity_OrthoParams.w < .5)
                {
                    float range = distance(position, _WorldSpaceCameraPos);
                    float veil = smoothstep(.36 * _DistrictDrawRange, .98 * _DistrictDrawRange, range);
                    if (veil > 0)
                    {
                        half3 horizon = lerp(half3(.51, .66, .78), half3(.64, .32, .19), _SurvivorSunDirection.w);
                        horizon = lerp(horizon, half3(.43, .51, .58), _SurvivorWeatherHaze.x);
                        horizon = lerp(horizon, half3(.046, .062, .092), night);
                        float air = veil * .85;
                        // Combine the two overlays without increasing contrast at their join.
                        shade = lerp(shade, 1, air);
                        fog = lerp(fog, horizon, air / max(shade, .0001));
                    }
                }
                float alpha = shade + rain * (1 - shade);
                half3 composite = lerp(fog, half3(.57, .68, .78), rain / max(alpha, .0001));
                return half4(composite, alpha);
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

            float _FillReduction;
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
                half sun = saturate(dot(normalize(input.normalWS), _SurvivorSunDirection.xyz));
                half weight = _FillReduction * sun * (1 - saturate(_SurvivorSightLighting.y));
                if (_DistrictFinish.x > 0 && _FillReduction > 0)
                {
                    half skin = step(input.uv.y,.25) * step(input.uv.x,.0625);
                    weight = saturate(weight * lerp(1.85,1.18,skin));
                    fill *= lerp(.94,1.02,skin);
                }
                half night = saturate(_SurvivorSightLighting.y);
                half rim = 1 - saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half edge = smoothstep(.32, .96, rim);
                fill += night * (.055 + .095 * edge + unity_OrthoParams.w * (.14 + .22 * edge));
                albedo *= lerp(half3(1,1,1), half3(.94,1.04,1.13), night * edge);
                return half4(albedo * fill, SightShade(input.positionWS, _SurvivorSightLighting.y) * (1 - weight));
            }
            ENDHLSL
        }

        Pass
        {
            Name "DistrictFinish"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment District
            float Eye(float2 uv)
            {
                float z = SampleSceneDepth(saturate(uv));
                return unity_OrthoParams.w > .5 ? LinearDepthToEyeDepth(z) : LinearEyeDepth(z,_ZBufferParams);
            }

            half4 District(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                if (_SurvivorSightOrigin.w < .5) return src;
                float eye = Eye(uv);
                half day = 1 - _SurvivorSightLighting.y;
                half outdoors = 1 - max(_SurvivorBuildingLight.x, _SurvivorBuildingLight.y);
                half cloud = _SurvivorWeatherHaze.x;
                float2 px = rcp(_ScaledScreenParams.xy);
                half3 c = src.rgb;
                if (_DistrictEffects.x > .5 && _DistrictFinish.w > .5 && _DistrictFinish.x > 1 && eye > _DistrictFinish.w)
                {
                    half3 blur = 0;
                    half weights = 0;
                    [unroll] for(int k=0;k<4;k++)
                    {
                        float2 off = float2((k&1)?1:-1,(k&2)?1:-1)*px*1.85;
                        // Exclude foreground fingers, faces and the phone from background taps.
                        half w = smoothstep(-.24,0,Eye(uv+off)-min(eye,_DistrictFinish.w+.4));
                        blur += SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv+off).rgb*w;
                        weights += w;
                    }
                    if (weights > .01)
                        c = lerp(c,blur/weights,.56*smoothstep(_DistrictFinish.w,_DistrictFinish.w+2.7,eye));
                }
                half3 balance = lerp(half3(1.03,1.006,.96),half3(.96,1,1.027),cloud);
                c *= lerp(half3(.98,1,1.018),balance,day);
                half l = dot(c,half3(.2126,.7152,.0722));
                c = lerp(l.xxx,c,.91);
                c /= 1 + max(0,c-.65)*.42;
                float distanceMetres = eye;
                if (unity_OrthoParams.w > .5)
                {
                    float3 world = ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);
                    distanceMetres = distance(world.xz,_SurvivorNearSight.xy);
                }
                half air = _DistrictEffects.y * outdoors * day * smoothstep(13,78,distanceMetres)
                    * (1-step(_ProjectionParams.z*.96,eye));
                c = lerp(c,half3(.41,.51,.59),air*(.12+.08*cloud));
                // Lift near outdoor shadows, retaining true black behind cover and the far silhouette.
                c += half3(.72,.85,1) * outdoors * _SurvivorWeatherHaze.w * smoothstep(.01,.18,l);
                half nearNight = outdoors * (1-day) * (1 - smoothstep(6, 19, distanceMetres));
                c += half3(.024,.032,.045) * nearNight * smoothstep(.025,.12,l) * (1 - smoothstep(.2,.44,l));
                // Sample the sky along the sun direction. No colour from hidden geometry is used.
                float3 sunVS = mul((float3x3)UNITY_MATRIX_V,_SurvivorSunDirection.xyz);
                if (_DistrictEffects.z > .5 && _DistrictFinish.x > 2 && outdoors > .5
                    && day > .2 && sunVS.z < -.25 && unity_OrthoParams.w < .5)
                {
                    float2 lightUV = sunVS.xy * float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11*_ProjectionParams.x)
                        * (-.5/sunVS.z) + .5;
                    float2 ray = lightUV - uv;
                    float2 border = min(lightUV,1-lightUV);
                    half visibility = smoothstep(-.03,.12,min(border.x,border.y));
                    half shaft = 0;
                    [unroll] for(int j=1;j<=6;j++)
                    {
                        float2 tap = uv + ray * (.032*j);
                        shaft += all(tap==saturate(tap)) ? step(_ProjectionParams.z*.96,Eye(tap)) : 0;
                    }
                    c += half3(.012,.010,.007)*shaft*day*(1-cloud)*visibility
                        * saturate(1-length(ray)*1.65)*smoothstep(1,6,eye);
                }
                return half4(c,src.a);
            }
            ENDHLSL
        }
    }
}
