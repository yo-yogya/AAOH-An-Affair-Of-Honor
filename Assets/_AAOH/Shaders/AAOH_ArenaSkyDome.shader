Shader "AAOH/ArenaSkyDome"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.04, 0.06, 0.14, 1)
        _MidColor ("Mid Sky Color", Color) = (0.12, 0.18, 0.32, 1)
        _HorizonColor ("Horizon Color", Color) = (0.28, 0.24, 0.38, 1)
        _HorizonGlowColor ("Horizon Accent Glow", Color) = (0.95, 0.52, 0.24, 1)

        _HorizonGlowStrength ("Horizon Glow Strength", Range(0, 1.5)) = 0.45
        _CloudTint ("Cloud / Mist Tint", Color) = (0.45, 0.48, 0.62, 1)
        _CloudStrength ("Cloud Strength", Range(0, 0.8)) = 0.22
        _CloudSpeed ("Cloud Drift Speed", Range(-0.3, 0.3)) = 0.035

        _StarStrength ("Stars / Spark Motes", Range(0, 1.5)) = 0.35
        _AuroraStrength ("Aurora Band Strength", Range(0, 1.5)) = 0.0
        _AuroraColor ("Aurora Color", Color) = (0.25, 0.92, 0.85, 1)

        _FlashColor ("Storm Flash Color", Color) = (0.7, 0.85, 1.0, 1)
        _FlashStrength ("Storm Flash Strength", Range(0, 2.0)) = 0.0
        _FlashSpeed ("Storm Flash Speed", Range(0, 6)) = 1.6

        _CelestialColor ("Eclipse / Sun Halo Color", Color) = (1, 0.85, 0.45, 1)
        _CelestialDir ("Celestial Disc Direction", Vector) = (0, 0.42, 0.91, 0)
        _CelestialSize ("Celestial Halo Size", Range(0, 0.5)) = 0.0

        [NoScaleOffset] _SkyTex ("Panoramic Sky Backdrop", 2D) = "black" {}
        _SkyTexStrength ("Panoramic Sky Blend", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background+5"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Front
        ZWrite Off
        ZTest LEqual

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            TEXTURE2D(_SkyTex);
            SAMPLER(sampler_SkyTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _HorizonGlowColor;
                half  _HorizonGlowStrength;
                half4 _CloudTint;
                half  _CloudStrength;
                half  _CloudSpeed;
                half  _StarStrength;
                half  _AuroraStrength;
                half4 _AuroraColor;
                half4 _FlashColor;
                half  _FlashStrength;
                half  _FlashSpeed;
                half4 _CelestialColor;
                float4 _CelestialDir;
                half  _CelestialSize;
                half  _SkyTexStrength;
            CBUFFER_END

            half SmoothSkyFbm(float3 dir, float speed, float timeVal)
            {
                float3 p = float3(dir.x * 2.4 + timeVal * speed, dir.y * 3.6, dir.z * 2.4 - timeVal * speed * 0.6);
                half a = sin(p.x * 1.9 + cos(p.z * 2.1 + p.y * 1.3)) * 0.5 + 0.5;
                half b = cos(p.z * 3.1 - sin(p.x * 2.7 - p.y * 2.4)) * 0.5 + 0.5;
                half c = sin((p.x + p.z) * 4.7 + cos(p.y * 5.2)) * 0.5 + 0.5;
                return a * 0.50 + b * 0.32 + c * 0.18;
            }

            half Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirOS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dirOS);
                half y = saturate(d.y * 0.95 + 0.12);

                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.42, y));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.35, 0.95, y));

                if (_SkyTexStrength > 0.001h)
                {
                    float panU = clamp(0.5 + atan2(d.x, max(0.06, abs(d.z))) / 2.25, 0.002, 0.998);
                    float panV = clamp((d.y + 0.08) / 0.85, 0.002, 0.998);
                    half3 panSample = SAMPLE_TEXTURE2D(_SkyTex, sampler_SkyTex, float2(panU, panV)).rgb;
                    sky = lerp(sky, panSample, _SkyTexStrength * smoothstep(-0.15, 0.25, d.z));
                }

                // Horizon back-glow concentrated behind the Wizard (+Z)
                half northMask = saturate(d.z * 0.65 + 0.35);
                half horizonBand = exp(-abs(d.y - 0.04) * 6.5);
                sky += _HorizonGlowColor.rgb * (horizonBand * northMask * _HorizonGlowStrength);

                // Celestial Sun / Blood Moon / Storm Eye Halo in +Z Sky
                if (_CelestialSize > 0.005)
                {
                    float3 cDir = normalize(_CelestialDir.xyz);
                    float angDist = acos(clamp(dot(d, cDir), -1.0, 1.0));
                    half ring = exp(-pow((angDist - _CelestialSize * 0.72) / max(0.015, _CelestialSize * 0.14), 2.0));
                    half halo = exp(-angDist / max(0.04, _CelestialSize * 0.95));
                    half disc = smoothstep(_CelestialSize * 0.62, _CelestialSize * 0.48, angDist);
                    sky = lerp(sky, _ZenithColor.rgb * 0.25, disc * 0.55);
                    sky += _CelestialColor.rgb * (ring * 1.15 + halo * 0.45);
                }

                // Smooth organic atmospheric clouds / mist (0 rectangular seams!)
                half cloudNoise = SmoothSkyFbm(d, _CloudSpeed * 12.0, _Time.y);
                half cloud = smoothstep(0.42, 0.88, cloudNoise) * smoothstep(0.02, 0.32, y) * smoothstep(1.0, 0.58, y);
                sky = lerp(sky, _CloudTint.rgb, cloud * _CloudStrength);

                // Dramatic Storm Cloud / Volcano Eruption Heat-Lightning Pulses
                if (_FlashStrength > 0.01)
                {
                    float ft = _Time.y * _FlashSpeed;
                    half boltPulse = pow(max(0.0, sin(ft) * sin(ft * 2.7 + 1.1) * cos(ft * 0.43)), 6.0);
                    half stormAz = 0.5 + 0.5 * sin(atan2(d.x, d.z) * 2.0 + _Time.y * 0.7);
                    sky += _FlashColor.rgb * (boltPulse * _FlashStrength * stormAz * smoothstep(0.05, 0.55, d.y) * (0.4 + 0.6 * cloud));
                }

                // Smooth flowing aurora bands
                if (_AuroraStrength > 0.01)
                {
                    float az = atan2(d.x, d.z);
                    float aurWave = sin(az * 4.0 + _Time.y * 0.45 + cloudNoise * 3.2) * 0.5 + 0.5;
                    half aurBand = smoothstep(0.14, 0.44, d.y) * smoothstep(0.82, 0.34, d.y) * pow(aurWave, 2.0);
                    sky += _AuroraColor.rgb * (aurBand * _AuroraStrength * (0.45 + 0.55 * cloudNoise));
                }

                // Fine crisp spherical starfield dots
                if (_StarStrength > 0.01 && d.y > 0.10)
                {
                    float3 starCell = floor(d * 58.0);
                    float3 starLocal = frac(d * 58.0) - 0.5;
                    half sVal = Hash31(starCell);
                    half distMask = 1.0 - smoothstep(0.08, 0.26, length(starLocal));
                    half twinkle = 0.62 + 0.38 * sin(_Time.y * 2.4 + sVal * 40.0);
                    half starMask = step(0.965, sVal) * distMask * smoothstep(0.12, 0.45, d.y) * twinkle;
                    sky += half3(0.88, 0.94, 1.0) * (starMask * _StarStrength);
                }

                return half4(saturate(sky), 1.0);
            }
            ENDHLSL
        }
    }
}
