Shader "PhamNhanVanDao/Celestial Impact"
{
    Properties
    {
        [PerRendererData] _MainTex("Arena", 2D) = "white" {}
        _Pulse("Envelope",Vector) = (0,0,0,0)
        _Focus("Focus",Vector) = (0,0,0,0)
        _Hue("Radiance",Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            sampler2D _MainTex;
            float4 _ClipRect, _Pulse, _Focus, _Hue, _Accent, _AccentHue;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.local=v.vertex.xy;
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 g=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),
                            lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
            }
            float mist(float2 p)
            {
                float2x2 rot=float2x2(1.64,-1.25,1.25,1.64);
                float n=noise(p)*.55;
                p=mul(rot,p);
                n+=noise(p)*.29;
                return n+noise(mul(rot,p))*.16;
            }
            float fall(float x) { return 1/(1+x*x); }
            float4 frag(v2f i):SV_Target
            {
                float mask=1;
                #ifdef UNITY_UI_CLIP_RECT
                    mask=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                const float2 size=float2(1008,568);
                float2 p=(i.uv-.5)*size;
                if (_Accent.w>.5)
                {
                    float t=_Accent.z;
                    float strength=smoothstep(0,.22,t)*(1-smoothstep(.27,1.24,t));
                    float2 v=p-_Accent.xy;
                    float dist=length(v*float2(1,1.94));
                    float cloud=mist(v*.023-float2(0,t*2.13));
                    float halo=fall((dist-153*(1-exp(-5*t))+cloud*25)*.089);
                    float pools=fall(length(v-float2(0,39))/124);
                    float3 bg=tex2D(_MainTex,i.uv).rgb;
                    float3 lit=bg*(1-.23*strength)+_AccentHue.rgb*strength*cloud*(.47*halo+.34*pools);
                    return float4(lit,mask);
                }
                float2 d=p-_Focus.xy;
                float2 h=d-float2(0,48);
                float seconds=_Pulse.x, amp=_Pulse.y, charge=_Pulse.z, decay=_Pulse.w;
                float t=max(0,seconds);
                float r=length(h);
                float2 dir=h/max(r,1);
                float radial=length(d*float2(1,1.95));
                float shock=radial-440*(1-exp(-3.65*t));
                float burst=decay*exp(-t*3.1);
                float wave=decay*fall(shock/25);
                float2 offset=dir*(wave*10+burst*fall(r/190)*7);
                float3 base=tex2D(_MainTex,saturate(i.uv-offset/size)).rgb;
                float vignette=dot(i.uv-.5,i.uv-.5);
                float3 hue=_Hue.rgb;
                base*=1-amp*saturate(.42+vignette*1.65);
                float cloud=mist(p*.010+float2(0,-seconds*1.6));
                float terrain=mist(d*.023+float2(seconds*1.7,seconds*.6));
                float aura=fall(r/206)*amp;
                base+=hue*aura*.22*cloud*cloud;
                // Luminous dust streams along the pressure front.
                float rim=shock+(terrain-.5)*65;
                float hot=decay*(fall(rim/5)*1.5+fall(rim/34)*.6)*terrain;
                float form=_Focus.z;
                float rays=pow(saturate(noise(dir*54+seconds*.4)),5)*fall(r/240);
                float force=(form==10 || form==9) ? .12 : (form==6 || form==5) ? .42 : .63;
                if (_Focus.w>.5) force=.32;
                hot+=rays*(burst*3.2+charge*.37)*force*smoothstep(38,123,r);
                hot*=lerp(force,1,.52);
                hot+=burst*(fall(r/34)*1.65+fall(r/146)*.28);
                float band=length(h*float2(1,1.35))-lerp(193,17,charge);
                hot+=charge*fall((band+34*(cloud-.5))/8)*terrain;
                if (_Focus.w>.5)
                {
                    float beam=fall(h.y/(12+cloud*24))*smoothstep(48,-16,h.x);
                    hot+=beam*(.21*charge+decay*(.22+cloud*1.26));
                }
                else if (form==1 || form==3 || form==4 || form==7)
                {
                    // The blade and lightning channel illuminate the floor from above.
                    float x=d.x+(form==1 ? d.y*.24 : (form==4 ? (terrain-.5)*104 : 0));
                    float shaft=fall(x/(15+cloud*34))*smoothstep(-27,23,d.y);
                    hot+=shaft*(.21*charge+decay*(.22+cloud*1.26));
                    hot+=decay*fall(x/118)*fall(d.y/155)*cloud*.57;
                }
                if (form==2)
                {
                    float2 flow=float2(d.x*.013,d.y*.009-seconds*2.9);
                    float flame=mist(flow+float2(cloud*2,terrain*.5));
                    float height=(d.y+36)/(64+170*terrain);
                    float plume=saturate(flame*2.6-height)*smoothstep(-58,5,d.y)*fall(d.x/149);
                    hot+=decay*plume*(.55+1.9*flame);
                    hue=lerp(hue,float3(1,.62,.05),saturate(plume*1.85));
                }
                if (form==6 || form==5)
                {
                    float cut=h.y+h.x*(form==6?-.28:1.18);
                    hot+=burst*fall(cut/10)*4;
                    if(form==6) base*=1-charge*.7;
                }
                if (form==8 || form==9)
                {
                    float dust=fall((radial-240*min(1,t*3))/90);
                    hot+=decay*dust*terrain*terrain*2.45;
                }
                // Bright core, saturated rim, then low density outer light.
                float3 light=hue*hot + float3(.83,.93,1)*max(0,hot-1.08)*.52;
                float3 tone = light / (1 + .26*light);
                return float4(base+tone,mask);
            }
            ENDCG
        }
    }
}

