Shader "AAOH/Solstice Court"
{
 Properties
 {
    _MainTex("Albedo",2D)="white"{}
    [Normal] _BumpMap("Relief",2D)="bump"{}
    _Tint("Tint",Color)=(1,1,1,1)
    _Kind("Surface",Float)=0
    _Bump("Relief strength",Float)=0
    _Metal("Gilding",Float)=0
    [Enum(Off,0,On,1)] _Depth("Write depth",Float)=1
 }
 SubShader
 {
    Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
    Cull Off
    ZWrite [_Depth]
    Blend SrcAlpha OneMinusSrcAlpha
    Pass
    {
      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #pragma target 3.0
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
      TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
      CBUFFER_START(UnityPerMaterial)
      float4 _Tint;
      float _Kind, _Bump, _Metal, _Depth;
      CBUFFER_END
      struct Attributes { float3 pos:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; };
      struct Surface { float4 pos:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 t:TEXCOORD3; half a:TEXCOORD4; };
      Surface Vert(Attributes v)
      {
          Surface o;
          float time=_Time.y;
          float3 w=TransformObjectToWorld(v.pos);
          float2 uv=v.uv;
          o.a=1;
          if (_Kind==1) // Standards pinned along the embroidered header.
          {
              float d=1-uv.y;
              float wind=sin(time*1.63+3*w.x+3*d)+.32*sin(5*d+time*2.63+w.x);
              w.x+=.092*wind*d;
              w.z+=.128*d*sin(uv.x*9+time*2.1+w.x+d*2);
              w.y+=.028*wind*d;
              o.a=.9+.1*sin(uv.x*13+time*2.1+d*2);
          }
          if (_Kind==9)
          {
              float p=v.pos.x-uv.x*.02;
              w.y+=.32*sin(time*.64+p);
              w.x+=.17*cos(time*.83+p);
              o.a=.2+.76*pow(.5+.5*sin(1.55*time+p*13),2);
          }
          if (_Kind==12)
          {
              float phase=frac(time*.033);
              w.x+=phase*39-14;
              w.y+=.36*sin(time*.7+uv.y*.41)+uv.x*(.19*sin(time*6+uv.y)*saturate(sin(time*2.4)+.36)-.032);
              o.a=smoothstep(.04,.17,phase)*(1-smoothstep(.78,.94,phase));
          }
          o.pos=TransformWorldToHClip(w);o.w=w;o.uv=uv;
          o.n=TransformObjectToWorldNormal(v.n);
          o.t=half4(TransformObjectToWorldDir(v.t.xyz),v.t.w*GetOddNegativeScale());
          return o;
      }
      float hash21(float2 p)
      {
          float3 a=frac(p.xyx*float3(.1031,.103,.0973));
          a+=dot(a,a.yzx+33.33);
          return frac((a.x+a.y)*a.z);
      }
      float noise2(float2 uv)
      {
          float2 p=floor(uv), f=frac(uv); f=f*f*(3-2*f);
          return lerp(lerp(hash21(p),hash21(p+float2(1,0)),f.x),
                      lerp(hash21(p+float2(0,1)),hash21(p+1),f.x),f.y);
      }
      half4 Frag(Surface i):SV_Target
      {
          float time=_Time.y;
          float2 uv=i.uv;
          float3 w=i.w;
          float3 V=normalize(_WorldSpaceCameraPos-w);
          half3 N=normalize(i.n);
          if (dot(N,V)<0) N=-N;
          half3 sun=normalize(half3(-.41,.51,.77));
          if (_Kind==2) // Painted horizon. Drift the upper sky, anchor the skyline.
          {
              uv=(uv-float2(.5,.337))*1.38+float2(.5,.281);
              uv.x+=.015*sin(time*.067)*smoothstep(.22,.72,uv.y);
              half3 sky=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,saturate(uv)).rgb;
              sky*=lerp(half3(1.11,1.02,.98),half3(.58,.61,.8),smoothstep(.36,.83,uv.y));
              sky+=half3(.12,.052,.007)*exp(-abs(uv.y-.26)*7);
              return half4(sky,1);
          }
          if (_Kind==4 && w.z<5) // Patinated metal finials
          {
              half3 e=half3(.085,.115,.186)+half3(.14,.175,.18)*saturate(dot(N,sun));
              e+=half3(.59,.34,.12)*pow(saturate(1-dot(N,V)),4);
              e+=half3(.16,.127,.11)*pow(saturate(dot(N,normalize(V+sun))),12);
              return half4(e,1);
          }
          if (_Kind==3 || _Kind==4) // Haze on the peaks and distant city
          {
              half back=saturate((w.z-13)/34);
              half low=1-smoothstep(-4,4,w.y);
              half3 violet=lerp(_Tint.rgb,half3(.99,.666,.52),.58*back+.42*low);
              violet+=half3(.11,.064,.029)*saturate(dot(N,sun));
              violet+=half3(.15,.08,.035)*pow(saturate(1-abs(w.x)*.076),2);
              float haze=exp(-abs(w.y-1.45)*.47)*saturate((w.z-11)*.06);
              return half4(lerp(violet,half3(.99,.716,.582),.32*haze),1);
          }
          if (_Kind==5) // bevelled letter faces with a soft moving glint
          {
              half shine=pow(saturate(1-abs(w.x-sin(time*.32)*3)*.99),6);
              half3 gild=lerp(half3(.83,.49,.162),half3(1,.96,.807),smoothstep(-.15,.73,uv.y));
              gild+=half3(.082,.094,.08)*exp(-uv.y*15)+.115*exp(-abs(uv.y-.38)*18)+shine*.17;
              return half4(lerp(half3(.22,.084,.028),gild,saturate(dot(N,V)*1.23)),1);
          }
          if (_Kind==12) { clip(i.a-.05); return half4(.18,.129,.236,1); }
          if (_Kind==6) return half4(.063,.024,.06,1);
          if (_Kind==7 || _Kind==8)
          {
              float2 p=uv*2-1;
              half falloff=saturate(1-dot(p,p));
              if (_Kind==8) return half4(.026,.014,.046,.83*falloff*falloff);
              return half4(1,.485,.112,pow(falloff,4)*(.217+.044*sin(time*6+w.x))+.33*pow(falloff,16));
          }
          if (_Kind==9 || _Kind==10)
          {
              half3 jewel=_Tint.rgb*i.a;
              if (_Kind==10 && _Tint.b>.9)
                  jewel=lerp(half3(.026,.29,.54),half3(.61,1,1),saturate(.42+dot(N,sun)));
              return half4(jewel,1);
          }
          if (_Kind==11)
          {
              float2 p=uv*float2(3,4)-float2(0,time*2.54);
              float f=noise2(p+w.x)+.45*noise2(p*2.7+w.x);
              float x=abs(uv.x-.5+(f-.66)*(.051+uv.y*.36));
              float shape=(.313-x)*2.75-uv.y*1.08+(f-.7)*.51;
              float a=smoothstep(.01,.14,shape)*smoothstep(.045,.16,uv.y)*(1-smoothstep(.79,1,uv.y));
              return half4(1,.16+.84*saturate(shape*2.1),.014+.72*saturate(shape*2.23-.4),a);
          }
          half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
          if (_Kind==1)
          {
              clip(tex.a-.48);
              return half4(tex.rgb*half3(1.21,1.17,1.14)*i.a,1);
          }
          if (_Bump>0)
          {
              half3 bump=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv));
              half3 B=cross(N,i.t.xyz)*i.t.w;
              N=normalize(N+_Bump*(bump.x*i.t.xyz+bump.y*B));
          }
          half3 key=normalize(half3(-.63,.68,-.39));
          half3 albedo=tex.rgb*_Tint.rgb;
          half indirect=.51+.14*N.y;
          half3 lighting=half3(.74,.82,1.08)*indirect+half3(.62,.48,.37)*saturate(dot(N,key));
          lighting+=half3(.61,.37,.17)*pow(saturate(dot(N,sun)),3);
          half rim=pow(saturate(1-dot(N,V)),3);
          half spec=pow(saturate(dot(N,normalize(key+V))),26);
          half3 col=albedo*lighting;
          col+=half3(1,.72,.36)*(.049+.47*_Metal)*(spec+.65*rim+.11);
          // Ambient contact shadow and pools of light beneath the braziers.
          float radius=length(w.xz-float2(0,-2.25));
          if(w.y<.02)col*=.5+.5*smoothstep(1.72,2.62,radius);
          float lampX=min(2.28,2.15*_ScreenParams.x/_ScreenParams.y);
          float pool=length(float2(abs(w.x)-lampX,w.z+2.68));
          float arch=length(float2(abs(w.x)-min(3.19,3.87*_ScreenParams.x/_ScreenParams.y),w.z-.52));
          col*=lerp(.63,1,smoothstep(.01,.53,w.y) );
          if(w.y<.03) col*=.39+.61*smoothstep(.3,1.29,min(arch,pool));
          col*=1-.3*smoothstep(2.8,5.1,w.y);
          // Bounce from the bowls and cool sky reflections on the cradles.
          col+=half3(.55,.225,.035)*exp(-abs(w.y-1.31)*4)*saturate(1-pool);
          col+=half3(.076,.086,.12)*saturate(.25+N.y)*_Metal;
          if(w.z< -1.5 && w.y>3.16) col=lerp(col,half3(1,.8,.43),.68);
          col+=half3(.46,.185,.044)*saturate(1-pool*.59)*(.33+.67*smoothstep(.3,1.6,w.y))*(.97+.06*sin(5*time));
          return half4(col,1);
      }
      ENDHLSL
    }
 }
}
