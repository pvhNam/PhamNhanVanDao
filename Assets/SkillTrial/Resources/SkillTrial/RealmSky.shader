Shader "PhamNhanVanDao/Realm Sky"
{
    Properties
    {
        [PerRendererData] _MainTex("Mountain sea",2D)="black"{}
        _BodyMask("Foreground",2D)="black"{}
        _BodyUV("Sprite",Vector)=(0,0,0,0)
        _Reveal("Entrance",Vector)=(0,0,0,0)
        _Hero("Hero",Vector)=(.5,.45,.205,0)
        _Cloud("Cloud",Vector)=(0,0,0,0)
        _Tone("Colour",Vector)=(1,.4,.7,0)
        _Focus("Epicentre",Vector)=(.5,.5,0,0)
        _Crest("Revelation",Vector)=(0,-10,0,0)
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
            #include "UnityCG.cginc"
            sampler2D _MainTex, _BodyMask;
            float4 _Hero, _Cloud, _Tone, _BodyUV, _Reveal, _MainTex_TexelSize;
            float4 _Focus, _Crest;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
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
                float2x2 rot=float2x2(1.67,-1.28,1.28,1.67);
                float n=noise(p)*.53;
                p=mul(rot,p);
                n+=noise(p)*.27;
                p=mul(rot,p);
                n+=noise(p)*.13;
                return n+noise(mul(rot,p))*.07;
            }
            #include "RealmBreakthrough.hlsl"

            float3 mountains(float2 uv, float3 tint, float hit)
            {
                // Preserve the pixel artwork across window shapes and keep the two cliffs framing the hero.
                float ratio = (_ScreenParams.x/_ScreenParams.y)*(_MainTex_TexelSize.w/_MainTex_TexelSize.z);
                float2 span = min(float2(ratio,1/ratio),1);
                float windup=smoothstep(-1.25,-.09,_Crest.y)*(1-smoothstep(-.04,.4,_Crest.y));
                if (_Crest.w!=5) windup*=.17;
                float2 sampleAt = (uv-.5)*span*(.959+.04*_Reveal.y-.079*windup)+.5;
                sampleAt.y+=.028*windup;
                float grid = max(1,floor(_ScreenParams.y/399+.5));
                float2 resolution = _ScreenParams.xy/grid;
                sampleAt = (floor(sampleAt*resolution)+.5)/resolution;
                float3 scene = tex2D(_MainTex,sampleAt).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    scene = LinearToGammaSpace(scene);
                #endif
                // Reflected lightning in the cliff edges, then the new realm's colour returns with the light.
                float luma=dot(scene,float3(.27,.56,.17));
                float3 reflection = luma*(tint*.95+float3(.30,.36,.47));
                scene = lerp(scene,reflection,.16+.32*_Reveal.w)*(.64+.21*_Reveal.w);
                scene += luma*(.6*tint+.45)*hit*1.11;
                float edge = smoothstep(.52,1,length((uv-.5)*float2(1.64,1.45)));
                float label = (1-smoothstep(.18,.34,uv.x))*smoothstep(.77,.93,uv.y);
                return scene*(1-.47*edge)*(1-.8*label);
            }

            float4 frag(v2f i):SV_Target
            {
                float2 p=(i.uv-_Hero.xy)*float2(_ScreenParams.x/_ScreenParams.y,1)*166/max(.01,_Hero.z);
                float front=tex2D(_BodyMask,_BodyUV.xy+p*_BodyUV.zw).a;
                float cutout=step(abs(p.x),76)*step(abs(p.y-83),86)*smoothstep(.52,.76,front);
                p.y-=83;
                float power=_Hero.w;
                float t=_Cloud.x;
                float storm=_Cloud.y;
                float charge=_Cloud.z;
                float hit=_Cloud.w;
                float3 tint=_Tone.rgb;
                float dist=length(p);
                float alpha=lerp(smoothstep(55,232,dist)*.65,1,_Reveal.x)*(1-cutout);
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 scale=float2(aspect,1);
                float pixel=max(1,floor(_ScreenParams.y/432+.5));
                float2 uv=(floor(i.uv*_ScreenParams.xy/pixel)+.5)*pixel/_ScreenParams.xy;
                float2 scene=(uv-_Focus.xy)*scale;
                float2 ground=(uv-_Hero.xy)*scale;
                float wide=_Crest.z;
                float impact=_Crest.y;
                float height=saturate(_Hero.z);
                float2 roll=shockFront(scene,impact);
                float2 wake=shockFront(float2(ground.x,ground.y*3.2),_Crest.x+.24);
                float2 normal=scene/max(.008,length(scene));
                float2 displacement=(normal*roll.x+float2(sign(ground.x)*wake.x,wake.x*.36))*(wide*(_Crest.w==5 ? .012 : .002));
                float3 shade=mountains(saturate(i.uv+displacement/scale),tint,hit);
                shade += tint*(.16+.10*_Reveal.w)*exp(-dist*.006);
                float2 c=floor(p*.45)*2.22222-float2(0,261);
                float r0=lerp(154,330,power)+charge*12+hit*17+_Focus.w*(83+127*power);
                float2 q=c/float2(r0,r0*.335);
                float r=length(q);
                if (storm>.001 && r<1.63)
                {
                    float a=t*(.42+power*.21)+r*1.28;
                    float sn,cs;
                    sincos(a,sn,cs);
                    float2 w=mul(float2x2(cs,-sn,sn,cs),q);
                    float2 drift=float2(.12*t,-.16*t);
                    float2 bend=float2(mist(w*3+drift),mist(w*3.6-drift+19.2))-.5;
                    float billow=mist((w+bend*.68)*6.9+drift);
                    float detail=noise(w*38+bend*7);
                    float body=r+(billow-.5)*.41+bend.x*.32+detail*.028;
                    float ring=smoothstep(.32,.49,body)*(1-smoothstep(.99,1.32,body));
                    float ridge=abs(frac(body*3.1-billow*.54)-.5);
                    float lace=exp(-ridge*22)+.3*exp(-ridge*6);
                    float light=saturate(.2+.67*billow+.17*detail+.2*bend.y);
                    float3 warm=float3(1,.38,.61);
                    float3 cold=float3(.19,.62,1);
                    float3 jewel=lerp(cold,warm,saturate(.51+w.x*1.27+.32*w.y));
                    float3 hue=lerp(tint,jewel,.29+.71*_Tone.w);
                    float3 lining=lerp(float3(.32,.12,.62),hue,.42+.38*light);
                    float3 fog=lining*(.08+light*light*1.06+lace*.79+hit*.36+charge*.085);
                    fog+=float3(1,.88,.93)*(.18*lace+.18*hit)*light;
                    shade+=lining*.37*storm*exp(-abs(body-.76)*3.1);
                    shade=lerp(shade,floor(fog*15+.5)/15,ring*storm);
                }
                if(_Crest.w>0 && (wide>0 || _Focus.w>0))
                {
                    float3 cinematic=breakthrough(shade,scene,ground,roll,wake,uv,tint,t,power);
                    shade=lerp(shade,cinematic,max(wide,_Focus.w));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    shade=GammaToLinearSpace(saturate(shade));
                #endif
                return float4(shade,alpha);
            }
            ENDCG
        }
    }
}
