Shader "Hidden/AAOH/ArenaShift"
{
    Properties { _Accent ("Arena tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Shift;
                half4 _Accent;
            CBUFFER_END

            float hash(float x)
            {
                x = frac(x * .1031);
                x *= x + 33.33;
                return frac(x * (x + x));
            }

            half3 scene(float2 uv)
            {
                // Reflect torn edges to avoid stretching the outermost texel.
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, 1 - abs(1 - abs(uv))).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float drive = _Shift.x;
                float phase = _Shift.y;
                float direction = _Shift.z;
                float energy = drive * drive * (0.6 + 0.4 * drive);
                // Hold groups of scanlines together for a few frames, like a slipping CRT.
                float beat = floor(phase * 10);
                float row = floor(uv.y * 156);
                float group = hash(floor(row / 6) + beat * 71);
                float fine = hash(row + beat * 173);
                float tear = (group - .5) * step(.22, abs(group - .5));
                float dropout = step(.87, fine);
                float sweep = abs(uv.y - lerp(-.12, 1.12, phase));
                float crest = saturate(1 - sweep * 8);
                float kick = direction * energy;
                float2 p = uv - .5;
                // Brief push into the old stage and a soft rebound on the new one.
                float recoil = sin(phase * 6.2831853) * drive;
                float2 coord = .5 + p * (1 - .066 * energy - .031 * recoil);
                float aspect = clamp(_ScreenParams.y / _ScreenParams.x, .42, 1.25);
                coord.x += aspect * (kick * (.147 * tear + .064 * dropout + .025 * crest)
                    + direction * .024 * recoil);
                float2 split = float2(aspect * energy * (.007 + .014 * abs(tear) + .006 * crest),0);
                half3 color = scene(coord);
                color.r = scene(coord + direction * split).r;
                color.b = scene(coord - direction * split).b;

                // Small phosphor trails break along the moving fault, tinted by destination.
                float tile = floor(uv.x * 24);
                float spark = step(.74, hash(tile + row * 37 + beat * 11)) * dropout;
                half3 tint = lerp(half3(.35,.85,1), saturate(_Accent.rgb * 1.65), .53);
                float scan = step(.52, frac(uv.y * min(212.0, floor(_ScreenParams.y * .25))));
                color *= 1 - drive * (.12 * scan + .09 * dropout);
                color += tint * energy * (.004 + .065 * crest * crest + .44 * spark);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
