Shader "AAOH/HitFxSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _LogicalTexDims ("Logical Texels (X,Y)", Vector) = (32, 48, 0, 0)
        _ColourMode ("Colour Mode (0=None,1=Neg,2=Pseudo,3=White)", Float) = 0
        _OutlineEnabled ("Outline Enabled", Float) = 0
        _OutlineColor ("Outline Color", Color) = (0.9725, 0.9725, 0.8471, 1)

        _FxTintColor ("FX Tint Color", Color) = (1,1,1,1)
        _FxTintAlpha ("FX Tint Alpha (Stepped)", Float) = 0
        _ContinuousTint ("Continuous Contact Tint", Float) = 0
        _FxTintAdditive ("FX Tint Additive", Float) = 0

        _ShimmerAmpPx ("Heat Shimmer Amp (Px)", Float) = 0
        _ShimmerPhase ("Heat Shimmer Phase", Float) = 0
        _SquashPx ("Squash Height (Px)", Float) = 0

        _HotspotEnabled ("Hotspot Enabled", Float) = 0
        _HotspotStep ("Hotspot Step", Float) = 0
        _HotspotCircle0 ("Hotspot Circle 0", Vector) = (0.5, 0.5, 0, 0)
        _HotspotCircle1 ("Hotspot Circle 1", Vector) = (0.5, 0.5, 0, 0)
        _HotspotCircle2 ("Hotspot Circle 2", Vector) = (0.5, 0.5, 0, 0)
        _HotspotCircle3 ("Hotspot Circle 3", Vector) = (0.5, 0.5, 0, 0)
        _Hotspot0 ("Hotspot 0", Color) = (0.188, 0.831, 0.643, 1)
        _Hotspot1 ("Hotspot 1", Color) = (0.357, 0.835, 0.569, 1)
        _Hotspot2 ("Hotspot 2", Color) = (0.612, 0.831, 0.482, 1)
        _Hotspot3 ("Hotspot 3", Color) = (0.941, 0.753, 0.314, 1)
        _Hotspot4 ("Hotspot 4", Color) = (0.910, 0.376, 0.612, 1)

        _Pseudo0 ("Pseudo 0", Color) = (0.047, 0.047, 0.125, 1)
        _Pseudo1 ("Pseudo 1", Color) = (0.059, 0.169, 0.373, 1)
        _Pseudo2 ("Pseudo 2", Color) = (0.349, 0.416, 0.671, 1)
        _Pseudo3 ("Pseudo 3", Color) = (0.541, 0.361, 0.847, 1)
        _Pseudo4 ("Pseudo 4", Color) = (0.616, 0.694, 0.863, 1)
        _Pseudo5 ("Pseudo 5", Color) = (0.973, 0.973, 0.847, 1)

        _GlitchNegative ("Glitch Single Frame Negative", Float) = 0
        _GlitchSlice0 ("Glitch Slice 0 (yMin,yMax,shiftPx,active)", Vector) = (0,0,0,0)
        _GlitchSlice1 ("Glitch Slice 1 (yMin,yMax,shiftPx,active)", Vector) = (0,0,0,0)
        _GlitchSlice2 ("Glitch Slice 2 (yMin,yMax,shiftPx,active)", Vector) = (0,0,0,0)
        _FadeAlpha ("Fade Alpha Multiplier", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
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
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            half4 _Color;
            float4 _LogicalTexDims;
            float _ColourMode;
            float _OutlineEnabled;
            half4 _OutlineColor;
            half4 _FxTintColor;
            float _FxTintAlpha;
            float _ContinuousTint;
            float _FxTintAdditive;
            float _ShimmerAmpPx;
            float _ShimmerPhase;
            float _SquashPx;

            float _HotspotEnabled;
            float _HotspotStep;
            float4 _HotspotCircle0;
            float4 _HotspotCircle1;
            float4 _HotspotCircle2;
            float4 _HotspotCircle3;
            half4 _Hotspot0;
            half4 _Hotspot1;
            half4 _Hotspot2;
            half4 _Hotspot3;
            half4 _Hotspot4;

            half4 _Pseudo0;
            half4 _Pseudo1;
            half4 _Pseudo2;
            half4 _Pseudo3;
            half4 _Pseudo4;
            half4 _Pseudo5;

            float _GlitchNegative;
            float4 _GlitchSlice0;
            float4 _GlitchSlice1;
            float4 _GlitchSlice2;
            float _FadeAlpha;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 SamplePointSafe(float2 uv)
            {
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                {
                    return half4(0, 0, 0, 0);
                }
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            }

            bool InsideCircleAspect(float2 uv, float4 circle, float aspectXY)
            {
                if (circle.w < 0.5) return false;
                float2 d = uv - circle.xy;
                d.x *= aspectXY;
                return dot(d, d) <= circle.z;
            }

            half3 SamplePseudo(float lum)
            {
                float idx = floor(clamp(lum, 0.0, 0.9999) * 6.0);
                if (idx < 0.5) return _Pseudo0.rgb;
                if (idx < 1.5) return _Pseudo1.rgb;
                if (idx < 2.5) return _Pseudo2.rgb;
                if (idx < 3.5) return _Pseudo3.rgb;
                if (idx < 4.5) return _Pseudo4.rgb;
                return _Pseudo5.rgb;
            }

            half3 SampleHotspot(float lum, float stepOffset)
            {
                float bucket = floor(clamp(lum, 0.0, 0.9999) * 5.0);
                float idx = fmod(bucket + stepOffset, 5.0);
                if (idx < 0.5) return _Hotspot0.rgb;
                if (idx < 1.5) return _Hotspot1.rgb;
                if (idx < 2.5) return _Hotspot2.rgb;
                if (idx < 3.5) return _Hotspot3.rgb;
                return _Hotspot4.rgb;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 dims = max(float2(8.0, 8.0), _LogicalTexDims.xy);
                float2 uv = IN.uv;

                if (_SquashPx > 0.001)
                {
                    float scaleY = max(0.5, 1.0 - (_SquashPx / dims.y));
                    uv.y = uv.y / scaleY;
                }

                float row = floor(uv.y * dims.y);
                if (_ShimmerAmpPx > 0.001)
                {
                    float shift = round(sin(row * 0.65 + _ShimmerPhase) * _ShimmerAmpPx);
                    uv.x += shift / dims.x;
                }

                if (_GlitchSlice0.w > 0.5 && uv.y >= _GlitchSlice0.x && uv.y <= _GlitchSlice0.y)
                {
                    uv.x += _GlitchSlice0.z / dims.x;
                }
                else if (_GlitchSlice1.w > 0.5 && uv.y >= _GlitchSlice1.x && uv.y <= _GlitchSlice1.y)
                {
                    uv.x += _GlitchSlice1.z / dims.x;
                }
                else if (_GlitchSlice2.w > 0.5 && uv.y >= _GlitchSlice2.x && uv.y <= _GlitchSlice2.y)
                {
                    uv.x += _GlitchSlice2.z / dims.x;
                }

                half4 tex = SamplePointSafe(uv);

                if (_OutlineEnabled > 0.5 && tex.a < 0.5)
                {
                    float2 stepUv = 1.0 / dims;
                    half aR = SamplePointSafe(uv + float2(stepUv.x, 0)).a;
                    half aL = SamplePointSafe(uv - float2(stepUv.x, 0)).a;
                    half aU = SamplePointSafe(uv + float2(0, stepUv.y)).a;
                    half aD = SamplePointSafe(uv - float2(0, stepUv.y)).a;
                    if (max(max(aR, aL), max(aU, aD)) >= 0.5)
                    {
                        return half4(_OutlineColor.rgb, _OutlineColor.a * IN.color.a * saturate(_FadeAlpha));
                    }
                }

                if (tex.a < 0.01)
                {
                    discard;
                }

                half3 rgb = tex.rgb * IN.color.rgb;
                float lum = dot(rgb, half3(0.299, 0.587, 0.114));

                if (_HotspotEnabled > 0.5)
                {
                    float aspectXY = dims.x / dims.y;
                    if (InsideCircleAspect(uv, _HotspotCircle0, aspectXY) ||
                        InsideCircleAspect(uv, _HotspotCircle1, aspectXY) ||
                        InsideCircleAspect(uv, _HotspotCircle2, aspectXY) ||
                        InsideCircleAspect(uv, _HotspotCircle3, aspectXY))
                    {
                        rgb = SampleHotspot(lum, _HotspotStep);
                    }
                }

                if (_ColourMode > 0.5)
                {
                    if (_ColourMode < 1.5)
                    {
                        rgb = 1.0 - rgb;
                    }
                    else if (_ColourMode < 2.5)
                    {
                        rgb = SamplePseudo(lum);
                    }
                    else
                    {
                        rgb = half3(1.0, 1.0, 1.0);
                    }
                }
                else if (_GlitchNegative > 0.5)
                {
                    rgb = 1.0 - rgb;
                }

                // 4-step quantized overlay tint (0 / 0.25 / 0.5 / 0.75) per §6.1
                float qAlpha = _ContinuousTint > .5 ? saturate(_FxTintAlpha)
                    : floor(clamp(_FxTintAlpha, 0.0, 0.99) * 4.0 + 0.01) * 0.25;
                if (qAlpha > 0.01)
                {
                    if (_FxTintAdditive > 0.5)
                    {
                        rgb = saturate(rgb + _FxTintColor.rgb * qAlpha);
                    }
                    else
                    {
                        rgb = lerp(rgb, _FxTintColor.rgb, qAlpha);
                    }
                }

                return half4(rgb, tex.a * IN.color.a * saturate(_FadeAlpha));
            }
            ENDHLSL
        }
    }
}
