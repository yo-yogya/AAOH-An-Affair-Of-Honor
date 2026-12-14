Shader "AAOH/ArenaSurface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _EmitMap ("Emission Mask", 2D) = "black" {}
        _EmitColor ("Emission Color", Color) = (0,0,0,1)
        _EmitStrength ("Emission Strength", Range(0, 4)) = 1.0
        _EmitPulseMin ("Pulse Min", Range(0, 2)) = 0.72
        _EmitPulseMax ("Pulse Max", Range(0, 3)) = 1.25
        _EmitPulseSpeed ("Pulse Speed", Range(0, 8)) = 1.4
        _ScrollSpeed ("Emit Scroll XY", Vector) = (0, 0, 0, 0)

        _DetailStrength ("Stone/Grain Detail", Range(0, 0.5)) = 0.14
        _DetailScale ("Detail Scale", Range(1, 40)) = 9.0
        _Smoothness ("Specular Smoothness", Range(0.05, 1.0)) = 0.45
        _SpecStrength ("Specular Strength", Range(0, 2.0)) = 0.25

        _RimColor ("Royal Rim Color", Color) = (1, 0.9, 0.72, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.2
        _RimStrength ("Rim Strength", Range(0, 2.0)) = 0.28

        _AmbientBoost ("Ambient Fill Lift", Range(0, 0.6)) = 0.05

        [NoScaleOffset] _BumpMap ("Normal Map (Base UV)", 2D) = "bump" {}
        _BumpScale ("Normal Bump Scale", Range(0, 2.5)) = 0.0
        [NoScaleOffset] _DetailMap ("Micro-Detail Mineral Map", 2D) = "gray" {}
        _DetailBumpStrength ("Detail Micro-Relief", Range(0, 1.5)) = 0.45

        [Toggle(_ALPHACLIP_ON)] _AlphaClip ("Enable Alpha Clipping", Float) = 0.0
        _Cutoff ("Alpha Clip Cutoff", Range(0, 1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _CullMode ("Face Cull Mode", Float) = 2.0

        _ShockwaveColor ("Floor Shockwave Color", Color) = (1, 0.6, 0.2, 1)
        _ShockwaveSpeed ("Floor Shockwave Speed", Range(0, 4)) = 0.0
        _ShockwaveStrength ("Floor Shockwave Strength", Range(0, 3)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull [_CullMode]
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmitMap);
            SAMPLER(sampler_EmitMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                float4 _EmitMap_ST;
                half4  _EmitColor;
                half   _EmitStrength;
                half   _EmitPulseMin;
                half   _EmitPulseMax;
                half   _EmitPulseSpeed;
                float4 _ScrollSpeed;
                half   _DetailStrength;
                half   _DetailScale;
                half   _Smoothness;
                half   _SpecStrength;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half _AmbientBoost;
                half _BumpScale;
                half _DetailBumpStrength;
                half _AlphaClip;
                half _Cutoff;
                half4 _ShockwaveColor;
                half   _ShockwaveSpeed;
                half   _ShockwaveStrength;
            CBUFFER_END

            half3 PerturbNormalCotangent(half3 N, float3 posWS, float2 uv, half3 tangentNormal)
            {
                float3 dp1 = ddx(posWS);
                float3 dp2 = ddy(posWS);
                float2 duv1 = ddx(uv);
                float2 duv2 = ddy(uv);

                float3 dp2perp = cross(dp2, N);
                float3 dp1perp = cross(N, dp1);
                float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 B = dp2perp * duv1.y + dp1perp * duv2.y;

                float maxSq = max(dot(T, T), dot(B, B));
                if (maxSq < 1e-7)
                {
                    return N;
                }

                float invMax = rsqrt(maxSq);
                float3x3 TBN = float3x3(T * invMax, B * invMax, N);
                return normalize(mul(tangentNormal, TBN));
            }

            half SmoothOrganicNoise(float2 p)
            {
                float2 q = float2(p.x * 0.866 - p.y * 0.5, p.x * 0.5 + p.y * 0.866);
                half a = sin(p.x * 1.7 + cos(p.y * 1.9)) * 0.5 + 0.5;
                half b = cos(q.x * 2.9 - sin(q.y * 2.3)) * 0.5 + 0.5;
                return a * 0.55 + b * 0.45;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                if (_AlphaClip > 0.5h)
                {
                    clip(texCol.a - _Cutoff);
                }
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                // Subtle organic stone/mineral variation + high-frequency mineral grain overlay
                float2 detUv = (input.positionWS.xz + input.positionWS.xy * 0.45) * (_DetailScale * 0.35);
                half n1 = SmoothOrganicNoise(detUv);
                half n2 = SmoothOrganicNoise(detUv * 2.3 + 7.3);
                half micro = (n1 * 0.65 + n2 * 0.35) * 2.0 - 1.0;

                float2 microUv = input.uv * max(4.0, _DetailScale * 1.45);
                half detTex = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, microUv).r;
                half microSigned = detTex * 2.0h - 1.0h;
                albedo *= saturate(1.0 + micro * (_DetailStrength * 0.75) + microSigned * (_DetailStrength * 0.90));

                half3 N = normalize(input.normalWS);
                half3 tangentNormal = half3(0, 0, 1);
                bool hasBump = false;
                if (_BumpScale > 0.001h)
                {
                    tangentNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                    hasBump = true;
                }
                if (_DetailBumpStrength > 0.001h)
                {
                    const float eps = 0.0012;
                    half detR = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, microUv + float2(eps, 0)).r;
                    half detU = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, microUv + float2(0, eps)).r;
                    tangentNormal.xy += half2(detTex - detR, detTex - detU) * (_DetailBumpStrength * 2.2h);
                    hasBump = true;
                }
                if (hasBump)
                {
                    N = PerturbNormalCotangent(N, input.positionWS, input.uv, normalize(tangentNormal));
                }
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));
                half wrappedDiffuse = saturate((dot(N, L) + 0.32) / 1.32);

                half3 H = normalize(L + V);
                half specExp = lerp(12.0, 96.0, _Smoothness);
                half cavitySpec = lerp(1.0h, saturate(0.76h + 0.48h * detTex), saturate(_DetailBumpStrength));
                half spec = pow(saturate(dot(N, H)), specExp) * _SpecStrength * (0.25 + 0.75 * NdotL) * cavitySpec;

                half3 addLightAccum = half3(0, 0, 0);
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < pixelLightCount; ++li)
                {
                    Light addLight = GetAdditionalLight(li, input.positionWS);
                    half addNdotL = saturate(dot(N, addLight.direction));
                    addLightAccum += addLight.color * (addLight.distanceAttenuation * (0.22 + 0.78 * addNdotL));
                }

                half creviceAO = saturate(0.86h + 0.14h * detTex);
                half3 shAmbient = (SampleSH(N) * 0.48 + _AmbientBoost * lerp(half3(0.45, 0.42, 0.50), half3(0.95, 0.95, 1.0), saturate(N.y * 0.5 + 0.5))) * creviceAO;

                half3 lit = albedo * (mainLight.color * wrappedDiffuse * 0.66 + shAmbient + addLightAccum * 0.48)
                          + mainLight.color * (spec * 0.65);

                // Royal Fresnel rim sheen
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                lit += _RimColor.rgb * (fresnel * _RimStrength);

                // Soft filmic shoulder rolloff before emissives so pale stone crevices keep crisp relief
                lit = lit / (1.0 + lit * 0.28);

                float2 emitUv = input.uv + _ScrollSpeed.xy * _Time.y;
                half4 emitSample = SAMPLE_TEXTURE2D(_EmitMap, sampler_EmitMap, emitUv);
                half emitLuma = dot(emitSample.rgb, half3(0.333, 0.334, 0.333));
                half wave = 0.5 + 0.5 * sin(_Time.y * _EmitPulseSpeed + (input.positionWS.x + input.positionWS.z) * 1.3);
                half pulse = lerp(_EmitPulseMin, _EmitPulseMax, wave);
                half3 emitOut = emitSample.rgb * _EmitColor.rgb * (_EmitStrength * pulse);

                if (_ShockwaveStrength > 0.01 && _ShockwaveSpeed > 0.001)
                {
                    float rDist = length(input.uv - float2(0.5, 0.5)) * 2.0;
                    float shockR = frac(_Time.y * _ShockwaveSpeed);
                    half shockBand = exp(-abs(rDist - shockR) * 16.0) * smoothstep(1.0, 0.1, shockR);
                    emitOut += _ShockwaveColor.rgb * (shockBand * _ShockwaveStrength * (0.25 + 1.45 * emitLuma));
                }

                half3 finalColor = lit + emitOut + (_EmitColor.rgb * (_EmitStrength * 0.22 * pulse) * step(emitLuma, 0.001));
                return half4(saturate(finalColor), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Simple Lit"
}
