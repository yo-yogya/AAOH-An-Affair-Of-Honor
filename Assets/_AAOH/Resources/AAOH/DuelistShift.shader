Shader "AAOH/Preview/DuelistShift"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Progress ("Time", Range(0,1)) = 0
        _Direction ("Travel", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Progress, _Direction;
            CBUFFER_END
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(float3 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Output o;
                o.position = TransformObjectToHClip(pos);
                o.uv = uv;
                return o;
            }
            half4 sampleInk(float2 uv)
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                c.rgb *= c.a;
                return c;
            }
            half4 frag(Output i) : SV_Target
            {
                float t = _Progress;
                float band = floor(i.uv.y * 37);
                float tick = floor(t * 7);
                float seed = frac((band * .754877 + tick * .37) * (band + 4.13));
                float settle = (1-t)*(1-t);
                float shift = (.09 + step(.57,seed) * (seed-.76) * .81) * settle;
                float2 uv = i.uv - float2(_Direction * shift, 0);
                float2 split = float2(.046 * settle, 0);
                half4 core = sampleInk(uv);
                half4 red = sampleInk(uv + split);
                half4 blue = sampleInk(uv - split);
                half alpha = max(core.a, max(red.a,blue.a));
                half3 rgb = half3(red.r,core.g,blue.b);
                rgb += settle * (.64 * red.a * half3(1,.12,.35) + blue.a * half3(.03,.6,.85));
                float scan = saturate(1 - 18 * abs(i.uv.y - (1.12 - t * 1.5)));
                rgb += scan * half3(.6,.89,1) * core.a;
                rgb *= 1 - .36 * settle * step(.5,frac(i.uv.y * 110));
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
