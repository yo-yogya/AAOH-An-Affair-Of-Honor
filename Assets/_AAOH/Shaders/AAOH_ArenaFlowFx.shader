Shader "AAOH/ArenaFlowFx"
{
    Properties
    {
        _MainColor ("Main Color", Color) = (0.18, 0.72, 0.95, 0.78)
        _SecondaryColor ("Highlight / Foam Color", Color) = (0.85, 0.98, 1.0, 0.95)
        _FlowPattern ("Pattern (0=Water/Lava,1=Banner/Wind,2=Aurora/Rays,3=Vortex)", Float) = 0

        _ScrollA ("Layer A Scroll XY", Vector) = (0.08, 0.14, 0, 0)
        _ScrollB ("Layer B Scroll XY", Vector) = (-0.06, 0.09, 0, 0)
        _NoiseScale ("Procedural Noise Scale", Range(1, 30)) = 6.5

        _WaveAmp ("Vertex Wave Amplitude", Range(0, 0.25)) = 0.015
        _WaveFreq ("Vertex Wave Frequency", Range(0.5, 15)) = 4.0
        _WaveSpeed ("Vertex Wave Speed", Range(0, 8)) = 2.4
        _PinTopEdge ("Pin Top Vertex (1=Banner/Waterfall)", Range(0, 1)) = 0

        _EdgeFade ("Soft Edge Fade", Range(0, 2)) = 0.65
        _AlphaGain ("Alpha / Brightness Gain", Range(0.1, 3.0)) = 1.0
        _FresnelPower ("Fresnel Rim Power", Range(0.5, 6.0)) = 2.4

        [NoScaleOffset] _FlowTex ("Fluid / Fire / Caustic RGB Map", 2D) = "gray" {}
        _FlowTexStrength ("Texture Realism Blend", Range(0, 1)) = 0.0
        _FxVariant ("FX Variant (0=Auto,1=Fire,2=WaterFall,3=WaterPool,4=Lava)", Float) = 0.0

        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull Mode", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend [_SrcBlend] [_DstBlend]
        Cull [_Cull]
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float4 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_FlowTex);
            SAMPLER(sampler_FlowTex);

            CBUFFER_START(UnityPerMaterial)
                half4  _MainColor;
                half4  _SecondaryColor;
                half   _FlowPattern;
                float4 _ScrollA;
                float4 _ScrollB;
                half   _NoiseScale;
                half   _WaveAmp;
                half   _WaveFreq;
                half   _WaveSpeed;
                half   _PinTopEdge;
                half   _EdgeFade;
                half   _AlphaGain;
                half   _FresnelPower;
                half   _FlowTexStrength;
                half   _FxVariant;
            CBUFFER_END

            half SmoothWaveNoise(float2 p)
            {
                float2 r = float2(p.x * 0.80 - p.y * 0.60, p.x * 0.60 + p.y * 0.80);
                half w1 = sin(p.x * 1.45 + cos(p.y * 1.72)) * 0.5 + 0.5;
                half w2 = cos(r.x * 2.35 - sin(r.y * 2.15)) * 0.5 + 0.5;
                half w3 = sin((p.x + r.y) * 3.8) * 0.5 + 0.5;
                return w1 * 0.48 + w2 * 0.34 + w3 * 0.18;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 pos = input.positionOS.xyz;
                float pinWeight = lerp(1.0, saturate(1.0 - input.uv.y), _PinTopEdge);
                float wave = sin(_Time.y * _WaveSpeed + pos.x * _WaveFreq + pos.z * _WaveFreq * 0.7 + input.uv.y * 4.5);
                pos += input.normalOS * (wave * _WaveAmp * pinWeight);

                VertexPositionInputs posInputs = GetVertexPositionInputs(pos);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                float flameH = saturate((input.positionOS.y + 0.02) / 0.64);
                float radial = saturate(length(input.positionOS.xz) / 0.20);
                output.uv = float4(input.uv, flameH, radial);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 uvA = input.uv.xy * (_NoiseScale * 0.72) + _ScrollA.xy * _Time.y;
                float2 uvB = input.uv.xy * (_NoiseScale * 1.15) + _ScrollB.xy * _Time.y;
                half nA = SmoothWaveNoise(uvA);
                half nB = SmoothWaveNoise(uvB);
                half blendN = nA * 0.55 + nB * 0.45;

                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1.0 - saturate(abs(dot(N, V))), _FresnelPower);

                half highlight = 0.0;
                half alphaMask = 1.0;

                if (_FlowTexStrength > 0.01h && _FxVariant > 0.5h)
                {
                    if (_FxVariant < 1.5h)
                    {
                        // Variant 1: Seamless Volumetric Turbulent Blackbody Fire (local height eliminates mesh seam at tip)
                        float hFrac = saturate(input.uv.z);
                        float cylU = atan2(N.z, N.x) * 0.3183 + 0.5 + input.uv.x * 0.35;
                        float2 fireUvBase = float2(cylU, hFrac * 0.85);
                        float2 curlUv = fireUvBase * 1.45 - abs(_ScrollB.xy) * (_Time.y * 0.42);
                        half2 curlSample = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, curlUv).gb;
                        float2 warpedUv = fireUvBase - float2((curlSample.x - 0.5) * 0.24, _Time.y * max(0.85, abs(_ScrollA.y) * 0.52));
                        half3 fSample = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, warpedUv).rgb;

                        half coreBias = saturate(1.0h - input.uv.w * 0.45h);
                        half tempProfile = saturate((1.05h - hFrac * 0.82h) * (0.35h + 0.85h * fSample.r) * coreBias + fSample.b * 0.28h);
                        half shapeFade = smoothstep(0.0, 0.14, hFrac) * smoothstep(1.0, 0.22, hFrac);
                        half silhouette = smoothstep(0.22h, 0.72h, tempProfile) * shapeFade;

                        half3 coolFlame = _MainColor.rgb * 0.92h;
                        half3 midFlame = lerp(_MainColor.rgb, _SecondaryColor.rgb, 0.65h);
                        half3 hotCore = lerp(_SecondaryColor.rgb, half3(1.0h, 0.95h, 0.78h), smoothstep(0.62h, 0.95h, tempProfile));
                        half3 flameCol = lerp(coolFlame, midFlame, smoothstep(0.22h, 0.56h, tempProfile));
                        flameCol = lerp(flameCol, hotCore, smoothstep(0.56h, 0.92h, tempProfile));
                        flameCol += half3(1.0h, 0.78h, 0.35h) * (fSample.b * 0.35h * shapeFade);
                        half alphaOut = saturate(_MainColor.a * silhouette * _AlphaGain);
                        return half4(flameCol * _AlphaGain, alphaOut);
                    }
                    else if (_FxVariant < 2.5h)
                    {
                        // Variant 2: Aerated Real Cascading Waterfall & White-Water Rapids
                        float2 fallUvA = float2(input.uv.x * 2.4, input.uv.y * 1.45) + float2(0.0, abs(_ScrollA.y) * 0.45 * _Time.y);
                        float2 fallUvB = float2(input.uv.x * 3.4, input.uv.y * 2.1) + float2(0.03, abs(_ScrollB.y) * 0.35 * _Time.y);
                        half3 wA = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, fallUvA).rgb;
                        half3 wB = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, fallUvB).rgb;

                        half streaks = saturate(wA.r * 0.65h + wB.r * 0.35h);
                        half caustics = saturate(wA.g * 0.60h + wB.g * 0.40h);
                        half topCrest = smoothstep(0.76, 0.98, input.uv.y);
                        half plungeFoam = smoothstep(0.32, 0.02, input.uv.y);
                        half foamMask = smoothstep(0.38h, 0.88h, streaks * 0.95h + plungeFoam * 0.55h + topCrest * 0.25h);

                        half3 richWater = lerp(_MainColor.rgb * 0.58h, _MainColor.rgb * 0.92h, caustics * 0.65h + fresnel * 0.40h);
                        half3 foamTint = lerp(_SecondaryColor.rgb, half3(0.94h, 0.98h, 1.0h), 0.75h);
                        half3 colOut = lerp(richWater, foamTint, saturate(foamMask * 0.92h + caustics * 0.16h));
                        half fadeX = smoothstep(0.0, 0.14, input.uv.x) * smoothstep(1.0, 0.86, input.uv.x);
                        half alphaOut = saturate(lerp(0.68h, 0.96h, foamMask) * fadeX * _AlphaGain);
                        return half4(colOut * _AlphaGain, alphaOut);
                    }
                    else if (_FxVariant < 3.5h)
                    {
                        // Variant 3: Real Ocean / Temple Water Moat with Caustics & Wave Glint
                        float2 poolUv = input.positionWS.xz * (_NoiseScale * 0.24);
                        float2 pUvA = poolUv + _ScrollA.xy * (_Time.y * 0.45);
                        float2 pUvB = poolUv * 1.38 - _ScrollB.xy * (_Time.y * 0.32);
                        half3 wA = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, pUvA).rgb;
                        half3 wB = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, pUvB).rgb;

                        half causticNet = pow(saturate((wA.g * 0.55h + wB.g * 0.45h) * 1.25h), 1.65h);
                        half waveHeight = saturate(wA.b * 0.55h + wB.b * 0.45h);
                        half crestGlint = pow(saturate(wA.b * wB.b * 2.1h), 3.2h);

                        half3 deepCol = lerp(_MainColor.rgb * 0.45h, _MainColor.rgb * 0.82h, waveHeight);
                        half3 shimmerTint = lerp(_SecondaryColor.rgb, half3(0.86h, 0.96h, 1.0h), 0.55h);
                        half3 colOut = lerp(deepCol, shimmerTint, saturate(causticNet * 0.58h + crestGlint * 0.55h + fresnel * 0.38h));
                        half alphaOut = saturate(lerp(0.82h, 0.96h, causticNet) * _MainColor.a);
                        return half4(colOut * _AlphaGain, alphaOut);
                    }
                    else
                    {
                        // Variant 4: Crust-Cracked Molten Magma Waterfall & Volcanic Rivers
                        float2 lavaUvA = float2(input.uv.x * 1.5, input.uv.y * 1.2) + _ScrollA.xy * (_Time.y * 0.35);
                        float2 lavaUvB = float2(input.uv.x * 2.1, input.uv.y * 1.8) + _ScrollB.xy * (_Time.y * 0.22);
                        half3 lA = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, lavaUvA).rgb;
                        half3 lB = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, lavaUvB).rgb;

                        half crackHeat = pow(saturate(lA.r * 0.66h + lB.r * 0.34h + lA.g * 0.18h), 1.35h);
                        half3 cooledBasalt = half3(0.08h, 0.035h, 0.025h) + _MainColor.rgb * (0.12h * lB.g);
                        half3 magmaStream = lerp(_MainColor.rgb * 1.35h, _SecondaryColor.rgb * 1.65h, smoothstep(0.32h, 0.92h, crackHeat));
                        half3 colOut = lerp(cooledBasalt, magmaStream, smoothstep(0.14h, 0.56h, crackHeat));
                        half fadeX = smoothstep(0.0, 0.12, input.uv.x) * smoothstep(1.0, 0.88, input.uv.x);
                        half alphaOut = saturate(lerp(0.88h, 1.0h, crackHeat) * fadeX * _MainColor.a);
                        return half4(colOut * _AlphaGain, alphaOut);
                    }
                }

                if (_FlowPattern < 0.5)
                {
                    half caustic = 1.0 - abs(nA - nB) * 2.5;
                    highlight = saturate(pow(saturate(caustic), 2.5) + fresnel * 0.40);
                    float edgeV = min(input.uv.y, 1.0 - input.uv.y);
                    float edgeU = min(input.uv.x, 1.0 - input.uv.x);
                    alphaMask = saturate(min(edgeU, edgeV) * (1.0 + _EdgeFade * 4.0));
                }
                else if (_FlowPattern < 1.5)
                {
                    half sheen = pow(saturate(blendN), 1.6) + sin(input.uv.y * 16.0 - _Time.y * 5.0) * 0.14;
                    highlight = saturate(sheen * 0.65 + fresnel * 0.35);
                    half fadeY = smoothstep(0.0, 0.18 + _EdgeFade * 0.25, input.uv.y) * smoothstep(1.0, 0.96, input.uv.y);
                    half fadeX = smoothstep(0.0, 0.12, input.uv.x) * smoothstep(1.0, 0.88, input.uv.x);
                    alphaMask = lerp(1.0, fadeX * fadeY, saturate(_EdgeFade));
                }
                else if (_FlowPattern < 2.5)
                {
                    half texWisp = _FlowTexStrength > 0.01h
                        ? SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, input.uv.xy * 1.4 + _ScrollA.xy * (_Time.y * 0.35)).g
                        : 0.5h;
                    half ray = sin(input.uv.x * 16.0 + nA * 3.5 + texWisp * 2.2 + _Time.y * 0.85) * 0.5 + 0.5;
                    ray = pow(ray, 1.8) * (0.45 + 0.55 * lerp(nB, texWisp, _FlowTexStrength));
                    half vertFade = sin(saturate(input.uv.y) * 3.14159);
                    vertFade *= vertFade;
                    half horizFade = sin(saturate(input.uv.x) * 3.14159);
                    highlight = saturate(ray * 0.85);
                    alphaMask = saturate(vertFade * horizFade);
                }
                else
                {
                    // Swirling Maelstrom / Singularity Vortex / Arcane Portal
                    float2 d = (input.uv.xy - float2(0.5, 0.5)) * 2.0;
                    float r = length(d);
                    float ang = atan2(d.y, d.x);
                    float swirlSpeed = _ScrollA.x * 6.0;
                    float arms = max(2.0, round(_NoiseScale));
                    half texSwirl = _FlowTexStrength > 0.01h
                        ? SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, float2(ang * 0.3183 + _Time.y * _ScrollA.x * 0.5, r * 1.4 - _Time.y * 0.25)).r
                        : 0.5h;
                    float spiral = sin(ang * arms + (1.0 - r) * 8.5 - _Time.y * swirlSpeed + lerp(nA, texSwirl, _FlowTexStrength) * 2.6) * 0.5 + 0.5;
                    float innerHole = _ScrollB.x > 0.01 ? smoothstep(_ScrollB.x * 0.45, _ScrollB.x, r) : 1.0;
                    float outerFade = smoothstep(1.0, 0.62, r);
                    highlight = saturate(pow(spiral, 1.7) * 0.92 + fresnel * 0.35);
                    alphaMask = saturate(innerHole * outerFade * (0.35 + 0.65 * lerp(spiral, texSwirl, _FlowTexStrength * 0.5h)));
                }

                half3 col = lerp(_MainColor.rgb, _SecondaryColor.rgb, highlight) * _AlphaGain;
                half outAlpha = saturate(_MainColor.a * (0.55 + 0.45 * blendN) * alphaMask * _AlphaGain);
                return half4(col, outAlpha);
            }
            ENDHLSL
        }
    }
}
