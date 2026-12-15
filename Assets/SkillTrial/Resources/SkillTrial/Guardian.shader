Shader "PhamNhanVanDao/Guardian"
{
    Properties
    {
        _MainTex ("Albedo",2D)="white"{}
        _Brocade ("Enamel",2D)="white"{}
        _Detail ("Normal",2D)="gray"{}
        _Tint ("Pigment",Vector)=(1,1,1,1)
        _Metal ("Gloss",Float)=0
        _Mapped ("Normal map",Float)=0
        _Kind ("Surface",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _Hero, _Tint;
            float _Metal, _Mapped, _Kind;
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_Brocade);SAMPLER(sampler_Brocade);
            TEXTURE2D(_Detail);SAMPLER(sampler_Detail);
            struct Out
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 world : TEXCOORD2;
                float4 tangent : TEXCOORD3;
                float2 mask : TEXCOORD4;
            };
            Out Vert(float3 p:POSITION, float3 n:NORMAL, float4 tan:TANGENT,float2 uv:TEXCOORD0,float2 mask:TEXCOORD1)
            {
                Out o;
                o.pos=TransformObjectToHClip(p);
                o.normal=TransformObjectToWorldNormal(n);
                o.tangent=float4(TransformObjectToWorldDir(tan.xyz),tan.w*GetOddNegativeScale());
                o.uv=uv; o.mask=mask;
                o.world=TransformObjectToWorld(p);
                return o;
            }
            float4 Frag(Out i) : SV_Target
            {
                if (_Hero.w>.5 && length(i.world.xy-_Hero.xy)<1.55)
                {
                    float keep=smoothstep(.35,1.55,length(i.world.xy-_Hero.xy));
                    clip(keep-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
                }
                float3 N=normalize(i.normal);
                float3 T=normalize(i.tangent.xyz);
                float3 B=cross(N,T)*i.tangent.w;
                float2 uv=i.uv;
                float3 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                albedo=LinearToSRGB(albedo);
                #endif
                if(_Mapped>.5)
                {
                    float3 bump=SAMPLE_TEXTURE2D(_Detail,sampler_Detail,uv).rgb*2-1;
                    N=normalize(N+(T*bump.x+B*bump.y)*(_Kind==1?1.18:.73));
                }
                if(_Kind==4)
                {
                    float2 st=i.mask;
                    float coverage=smoothstep(.51,.94,st.y)*(1-smoothstep(1.08,1.32,st.y))+.91*smoothstep(1.25,1.46,st.y);
                    float plate=SAMPLE_TEXTURE2D(_Brocade,sampler_Brocade,st*3.9).r;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    plate=LinearToSRGB(plate);
                    #endif
                    albedo=lerp(albedo,float3(1,.973,.895)*smoothstep(.31,1,plate)*.6+.41,coverage*smoothstep(-.84,-.66,st.x));
                }
                if(_Kind==5)
                {
                    float2 st=i.mask;
                    float ridge=st.x-.28*st.y+.27*st.y*st.y;
                    float f=abs(frac(23*ridge)-.5);
                    float intensity=smoothstep(.18,.39,st.x)*(1-smoothstep(.82,.94,st.x));
                    albedo*=1-intensity*(.29*smoothstep(.305,.49,f)+.11*abs(sin(st.y*243+f*12)));
                    albedo+=float3(.22,.102,.03)*intensity*(1-smoothstep(.008,.044,f));
                }
                float3 sun=normalize(float3(-.43,.88,-.51));
                float diffuse=saturate(.52+.58*dot(N,sun));
                float spec=pow(saturate(dot(N,normalize(sun-float3(0,0,1)))),21+40*_Metal);
                float rim=pow(1-abs(N.z),3);
                float3 c=albedo*_Tint.rgb*lerp(float3(.45,.48,.56),float3(1.18,1.13,1.05),diffuse);
                c+=spec*float3(1,.89,.68)*(_Metal*.63)+rim*(.12+.095*diffuse)*float3(1,.93,.74);
                if(_Kind==2)
                {
                    float2 pos=uv-.5;
                    float r=length(pos);
                    float a=atan2(pos.y,pos.x+.00001);
                    float bands=.09*sin(131*a+r*8)+.15*sin(47*a-r*9);
                    float light=1-smoothstep(.29,.46,r);
                    float mask=smoothstep(.122,.137,length(pos*float2(1.03,.47)));
                    c=lerp(float3(.023,.016,.012),float3(.94,.53,.18)*(.73+bands+.31*cos(6*r)),light*mask);
                    c+=float3(.91,.87,.76)*exp(-48*length(pos-float2(-.1,.17)));
                    c+=.45*spec;
                }
                if(_Kind==5) c+=albedo*albedo*.15+float3(.32,.12,.01)*rim;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
                #endif
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}

