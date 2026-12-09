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
                float2 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 uvA = input.uv * (_NoiseScale * 0.72) + _ScrollA.xy * _Time.y;
                float2 uvB = input.uv * (_NoiseScale * 1.15) + _ScrollB.xy * _Time.y;
                half nA = SmoothWaveNoise(uvA);
                half nB = SmoothWaveNoise(uvB);
                half blendN = nA * 0.55 + nB * 0.45;

                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1.0 - saturate(abs(dot(N, V))), _FresnelPower);

                half highlight = 0.0;
                half alphaMask = 1.0;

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
                    half ray = sin(input.uv.x * 16.0 + nA * 3.5 + _Time.y * 0.85) * 0.5 + 0.5;
                    ray = pow(ray, 1.8) * (0.45 + 0.55 * nB);
                    half vertFade = sin(saturate(input.uv.y) * 3.14159);
                    vertFade *= vertFade;
                    half horizFade = sin(saturate(input.uv.x) * 3.14159);
                    highlight = saturate(ray * 0.85);
                    alphaMask = saturate(vertFade * horizFade);
                }
                else
                {
                    // Swirling Maelstrom / Singularity Vortex / Arcane Portal
                    float2 d = (input.uv - float2(0.5, 0.5)) * 2.0;
                    float r = length(d);
                    float ang = atan2(d.y, d.x);
                    float swirlSpeed = _ScrollA.x * 6.0;
                    float arms = max(2.0, round(_NoiseScale));
                    float spiral = sin(ang * arms + (1.0 - r) * 8.5 - _Time.y * swirlSpeed + nA * 2.2) * 0.5 + 0.5;
                    float innerHole = _ScrollB.x > 0.01 ? smoothstep(_ScrollB.x * 0.45, _ScrollB.x, r) : 1.0;
                    float outerFade = smoothstep(1.0, 0.62, r);
                    highlight = saturate(pow(spiral, 1.7) * 0.92 + fresnel * 0.35);
                    alphaMask = saturate(innerHole * outerFade * (0.35 + 0.65 * spiral));
                }

                half3 col = lerp(_MainColor.rgb, _SecondaryColor.rgb, highlight) * _AlphaGain;
                half outAlpha = saturate(_MainColor.a * (0.55 + 0.45 * blendN) * alphaMask * _AlphaGain);
                return half4(col, outAlpha);
            }
            ENDHLSL
        }
    }
}
