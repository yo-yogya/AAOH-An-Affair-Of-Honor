Shader "AAOH/Spell Flight"
{
    Properties { [PerRendererData] _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Input { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 style:TEXCOORD1; };
            struct Varying { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float4 style:TEXCOORD1; };
            Varying vert(Input v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.style = v.style;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(i), hash(i+float2(1,0)), f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1), f.x),f.y);
            }
            float cover(float dist, float aa) { return saturate(.5 - dist / aa); }
            float box(float2 p, float2 b)
            {
                float2 d = abs(p) - b;
                return length(max(d,0)) + min(max(d.x,d.y),0);
            }

            // A gilt ivory face, mirrored corner indices and inset suit. Never turns edge-on.
            half4 card(float2 p, float t, float suit, float aa)
            {
                p.x *= .70;
                float edge = box(p,float2(.59,.89))-.085;
                half3 ink = half3(.034,.008,.092), gold = half3(1,.55,.105);
                half3 paper = half3(1,.905,.68);
                half3 c = lerp(ink,gold,cover(edge+.027,aa));
                c = lerp(c,paper,cover(edge+.067,aa));
                c = lerp(c,gold,.8*cover(abs(edge+.131)-.012,aa));
                float2 q = p.y > 0 ? p : -p;
                float2 a = q - float2(-.398,.696);
                float index = min(max(abs(abs(a.x)+.4*a.y-.047)-.018,abs(a.y)-.097),
                                  box(a+float2(0,.023),float2(.055,.012)));
                float2 s = p/.41;
                float diamond = abs(s.x)*1.46+abs(s.y)-1;
                float spade = min(max(abs(s.x)*1.32+s.y-.96,-s.y),
                                  length(float2(abs(s.x)-.33,s.y+.03))-.405);
                spade = min(spade,max(abs(s.y+.50)-.42,abs(s.x)+.28*s.y+.015));
                float mark = suit < .5 ? spade : diamond;
                half3 pigment = suit < .5 ? ink : half3(.69,.016,.059);
                c = lerp(c,pigment,max(cover(index,aa),cover(mark,aa*3)));
                c += .35*gold*cover(abs(mark+.18)-.028,aa*2);
                c += .36*saturate(1-abs(p.y+.53*p.x-2.9*frac(t*1.6)+1.45)*6);
                return half4(c,cover(edge,aa));
            }

            half4 frag(Varying i):SV_Target
            {
                float2 p = i.uv;
                float kind = i.style.x, t = i.style.y;
                float aa = max(.004, fwidth(p.x)+fwidth(p.y));
                float r = length(p);
                half3 base = i.color.rgb;
                half4 c = half4(base,1);
                if (kind < .5) c.a = pow(saturate(1-dot(p,p)),3); // bloom
                else if (kind < 1.5) c.a = cover(r-.94,aa); // rounded stroke
                else if (kind < 2.5) c.a = cover(abs(p.x)+abs(p.y)-.96,aa);
                else if (kind < 3.5) // molten sphere with a turbulent wake along -Y
                {
                    float2 z = float2(p.x*1.22,(p.y-.41)*1.94);
                    float2 flow = z*float2(4.3,1.65)+float2(0,t*4.5);
                    float n = noise(flow)*.64 + noise(flow*2.6+13)*.36;
                    z.x += (.48-n)*(.15+.48*saturate(-z.y));
                    float d = length(z*float2(1,z.y<0 ? .39+.34*n : 1)) + (n-.5)*.47;
                    float heat = saturate(1.32-d-.43*n);
                    c.rgb = lerp(base*.55,base,smoothstep(.01,.2,heat));
                    c.rgb = lerp(c.rgb,half3(1,.48,.024),smoothstep(.17,.55,heat));
                    c.rgb = lerp(c.rgb,half3(1,.98,.58),smoothstep(.43,.81,heat));
                    c.a = (1-smoothstep(.86,1.03,d))*smoothstep(-1,-.60,p.y);
                }
                else if (kind < 4.5) // refracted water
                {
                    float n = noise(p*3+t*2);
                    float d = r+.10*n;
                    float rim = smoothstep(.54,.91,d);
                    c.rgb = lerp(base*.34,base,saturate(.5-p.y+n*.35));
                    c.rgb = lerp(c.rgb,half3(.63,.985,1),rim+ .72*cover(length(p-float2(-.31,.39))-.19,aa));
                    c.a = cover(d-.92,aa)*(.83+.17*rim);
                }
                else if (kind < 5.5) // faceted crystal
                {
                    float side = abs(p.x) + abs(p.y+.28)*(p.y<-.28 ? 1.45 : .81);
                    c.rgb = lerp(base*.26,base,step(0,p.x)*.54+step(-.28,p.y)*.44);
                    c.rgb = lerp(c.rgb,half3(.89,1,1),saturate(.87*step(.80,side)+.70*step(abs(p.x),.075)));
                    c.a = cover(side-.97,aa);
                }
                else if (kind < 6.5) // basalt, hot fissures
                {
                    float n = noise(p*4+float2(t,0));
                    float d = r+.26*n;
                    c.rgb = lerp(half3(.033,.009,.02),base*.47,n);
                    c.rgb += base*max(smoothstep(.76,.96,d),1-smoothstep(.01,.071,abs(n-.53)));
                    c.a = cover(d-.98,aa);
                }
                else if (kind < 7.5) c = card(p,t,i.style.z,aa*.63);
                else if (kind < 8.5) c.a = cover(abs(r-.90)-.039,aa);
                else if (kind < 9.5) c.a = cover(r-.97,aa)*cover(.93-length(p+float2(0,.32)),aa);
                else if (kind < 10.5) // continuous trail with a soft transverse falloff
                    c.a = saturate(1-abs(p.x))*smoothstep(0,.23,1-abs(p.y));
                else if (kind < 11.5) // white-hot core, gold mantle and a scarlet rim
                {
                    float n = noise(p*3.2-float2(0,t*4)) + .35*noise(p*8+t*5);
                    float d = r + (n-.65)*.16;
                    c.rgb = lerp(half3(1,.98,.58),half3(1,.55,.02),smoothstep(.30,.76,d));
                    c.rgb = lerp(c.rgb,base,smoothstep(.69,.99,d));
                    c.a = 1-smoothstep(.86,1,d);
                }
                else if (kind < 12.5)
                {
                    // Advect the noise upward. The roots stay anchored as the tips curl away.
                    float y = p.y*.5+.5;
                    float2 f = float2(p.x*2.2+i.style.z,p.y*1.6-t*3.6);
                    float swirl = noise(f);
                    float wisps = noise(f*2.4+swirl*1.8);
                    float x = p.x + (.5-swirl)*(.17+.93*y);
                    float density = 1-abs(x)*1.46-y*.94 + (wisps-.54)*(.32+.67*y);
                    c.a = smoothstep(.02,.24,density)*smoothstep(0,.16,y)*
                          (1-smoothstep(.68,1,y))*(1-smoothstep(.73,1,abs(p.x)));
                    c.rgb = lerp(base*.52,base,smoothstep(0,.25,density));
                    c.rgb = lerp(c.rgb,half3(1,.39,.014),smoothstep(.22,.56,density));
                    c.rgb = lerp(c.rgb,half3(1,.91,.41),smoothstep(.53,.83,density));
                }
                else
                {
                    float n = noise(p*3+float2(i.style.z,-t*1.4));
                    c.a = (1-smoothstep(.14,1,r+.21*n))*(.38+.62*n);
                }
                c.a *= i.color.a;
                return c;
            }
            ENDHLSL
        }
    }
}
