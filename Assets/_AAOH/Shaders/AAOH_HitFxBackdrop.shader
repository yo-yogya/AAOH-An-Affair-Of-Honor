Shader "AAOH/HitFxBackdrop"
{
    Properties
    {
        _Mode ("Backdrop Mode (0=Off,1=Bands,2=Blackout)", Float) = 0
        _Opacity ("Opacity (0..1)", Float) = 0
        _LogicalDims ("Logical Resolution (W,H)", Vector) = (360, 160, 0, 0)
        _BandPx ("Band Height Px", Float) = 3
        _WaveAmpPx ("Wave Amplitude Px", Float) = 2
        _WaveHz ("Wave Frequency Hz", Float) = 0.8
        _TimeSec ("Elapsed Seconds", Float) = 0
        _BandColorA ("Band Color A", Color) = (0.565, 0.569, 0.580, 1)
        _BandColorB ("Band Color B", Color) = (0.502, 0.478, 0.529, 1)
        _ElementTint ("Element Tint", Color) = (1, 1, 1, 1)
        _ElementTintMix ("Element Tint Mix", Float) = 0
        _PulseLift ("Brightness Pulse Lift", Float) = 0
        _BlackoutColor ("Blackout Color", Color) = (0.02, 0.02, 0.02, 1)
        _ScanlineColor ("Scanline Color", Color) = (0.122, 0.153, 0.098, 1)
        _ScanlinePeriod ("Scanline Period Rows", Float) = 3
    }

    SubShader
    {
        Tags
        {
            "Queue"="Geometry+450"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _Mode;
            float _Opacity;
            float4 _LogicalDims;
            float _BandPx;
            float _WaveAmpPx;
            float _WaveHz;
            float _TimeSec;
            half4 _BandColorA;
            half4 _BandColorB;
            half4 _ElementTint;
            float _ElementTintMix;
            float _PulseLift;
            half4 _BlackoutColor;
            half4 _ScanlineColor;
            float _ScanlinePeriod;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                if (_Mode < 0.5 || _Opacity <= 0.001)
                {
                    discard;
                }

                float2 dims = max(float2(64.0, 64.0), _LogicalDims.xy);
                float2 px = floor(IN.uv * dims);

                if (_Mode > 1.5)
                {
                    float period = max(2.0, floor(_ScanlinePeriod + 0.5));
                    float rowMod = fmod(px.y, period);
                    half3 c = rowMod < 1.0 ? _ScanlineColor.rgb : _BlackoutColor.rgb;
                    return half4(c, 1.0);
                }

                // BANDS mode: 3 px horizontal wavy stripes with per-band sine phase (~0.8 Hz) + <=20% tint + stepped fade
                float bandH = max(1.0, floor(_BandPx + 0.5));
                float bandIdx = floor(px.y / bandH);
                float waveShift = round(sin(_TimeSec * (_WaveHz * 6.2831853) + bandIdx * 1.15) * _WaveAmpPx);
                float shiftedX = px.x + waveShift;

                float bandPair = fmod(bandIdx, 2.0);
                half3 bandRgb = bandPair < 0.5 ? _BandColorA.rgb : _BandColorB.rgb;

                // Subtle 1-step horizontal wavy ridge along shiftedX so per-band motion is visibly crisp on GBA pixel grid
                float notch = fmod(floor((shiftedX + bandIdx * 5.0) / 14.0), 3.0);
                if (notch < 1.0)
                {
                    bandRgb *= 0.96;
                }

                if (_ElementTintMix > 0.001)
                {
                    bandRgb = lerp(bandRgb, _ElementTint.rgb, min(0.20, _ElementTintMix));
                }

                if (_PulseLift > 0.001)
                {
                    bandRgb = saturate(bandRgb + _PulseLift);
                }

                float steppedAlpha = floor(saturate(_Opacity) * 4.0 + 0.05) * 0.25;
                if (steppedAlpha <= 0.001)
                {
                    discard;
                }

                return half4(bandRgb, steppedAlpha);
            }
            ENDHLSL
        }
    }
}
