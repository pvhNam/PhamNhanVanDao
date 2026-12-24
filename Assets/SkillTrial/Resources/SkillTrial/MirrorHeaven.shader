Shader "PhamNhanVanDao/Mirror Heaven"
{
    Properties
    {
        [PerRendererData] _MainTex("Clouds",2D)="black"{}
        _Court("Inner court",2D)="black"{}
        _Stars("Milky way",2D)="black"{}
        _Sect("Sect",2D)="black"{}
        _Paths("Streets",2D)="black"{}
        _BodyMask("Seated character",2D)="black"{}
        _BodyUV("Body UV",Vector)=(0,0,0,0)
        _Hero("Position and height",Vector)=(.5,.45,.12,0)
        _Flow("Elapsed, success, opacity, bolt",Vector)=(0,-1,0,0)
        _Ring("Radius, angle, opening, approach",Vector)=(.6,0,0,0)
        _Shot("Map, giant, pullback, impact",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZTest [unity_GUIZTestMode] ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Court, _Stars, _Sect, _Paths, _BodyMask;
            float4 _Hero, _Flow, _Ring, _Shot, _BodyUV;
            static const float TAU=6.2831853;
            static const float3 ice=float3(.31,.63,1);
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float fog(float2 p)
            {
                float2 g=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),
                    lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
            }
            float jag(float x)
            {
                float id=floor(x);
                return lerp(hash(float2(id,4)),hash(float2(id+1,4)),frac(x))-.5;
            }
            float edge(float d, float width) { return saturate(1-abs(d)/width); }
            float2 spin(float2 p,float a)
            {
                float sn,cs; sincos(a,sn,cs);
                return float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y);
            }
            float3 paint(float3 c)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return c;
            }
            float stars(float2 p,float density,float clock)
            {
                float2 tile = p*density;
                float seed = hash(floor(tile));
                float2 q = frac(tile)-.15-.69*frac(seed*float2(41.7,11.3));
                float scale = .13+.1*sin(seed*453+clock*2);
                return step(.86,seed)*saturate(1-length(q)/(.067+scale*.19))*(.56+scale*1.8);
            }
            float3 galaxy(float2 p,float tm)
            {
                float2 a=spin(p,.44);
                float drift=fog(a*float2(6,18)-tm*.042);
                float band=abs(a.y-.049*drift+.021);
                float2 sampleAt=float2(frac(a.x*.48+.63-tm*.003),.985-.21*frac(.5-a.y*.75));
                float3 nebula=paint(tex2D(_Stars,sampleAt).rgb);
                float dust=fog(a*18+tm*.051)*fog(a*44);
                float3 col=float3(.009,.018,.069)+float3(.018,.04,.094)*drift;
                col+=(nebula.b*float3(.07,.19,.43)+dust*ice)*exp(-band*17);
                col+=ice*(.29+dust*1.7)*exp(-band*170);
                col+=float3(.11,.115,.32)*dust*(.17+drift);
                col+=float3(.69,.82,1)*(stars(p,36,tm)+stars(p+.12,91,tm)*.54);
                return col;
            }
            float3 mirrorSea(float2 p,float tm)
            {
                float water=step(p.y,0);
                float ripples=fog(p*float2(18,310)-tm*.47);
                float2 q=float2(p.x,abs(p.y));
                q.x+=water*(ripples-.5)*(.004+.031*q.y);
                float3 col=galaxy(q,tm)*(1-water*(.77-.28*ripples));
                float r=length(p*float2(1,4.2));
                float rings=pow(saturate(.5+.5*cos(77*r-tm*3+2*ripples)),9);
                col+=ice*(.12+1.15*edge(p.y,.0024))*exp(-abs(p.y)*52);
                col+=ice*water*(.31*rings+.11*ripples)*exp(-r*1.6);
                return col;
            }
            // Angular cells split along the joints, carrying the original stone tiles away as shards.
            float3 court(float2 p,float tm,float t,float zoom)
            {
                float night=smoothstep(-.15,1.1,t);
                float3 tint=lerp(float3(.82,.78,.92),float3(.32,.39,.63),night);
                float2 uv=p*float2(.5625,1)/zoom+.5;
                float3 tex=paint(tex2D(_Court,saturate(uv)).rgb);
                float3 col=tex*tint + _Flow.w*float3(.21,.21,.32);
                col*=1-.7*smoothstep(.39,.61,max(abs(uv.x-.5),abs(uv.y-.5)));
                float2 lamps=abs(uv-.5)-float2(.267,.244);
                float d=length(lamps*float2(1.77,1));
                col+=float3(1,.57,.23)*night*(.71*exp(-d*18)+edge(d,.019)*1.5)*(.91+.09*cos(7*tm));
                if(t<.01)
                {
                    float2 cloud=p-float2(0,.43);
                    cloud.y*=3.5;
                    float swirl=length(cloud);
                    float2 drift=spin(cloud,2.7*swirl-.65*tm);
                    float n=fog(drift*6.4)+.35*fog(drift*15);
                    float density=smoothstep(.22,.48,p.y+.13*(n-.45));
                    float3 haze=lerp(float3(.048,.036,.101),float3(.24,.22,.36),n);
                    haze+=float3(.26,.19,.71)*pow(saturate(1-abs(n-.62)*13),2)*exp(-swirl*2);
                    col=lerp(col,haze+_Flow.w*.44,density);
                }
                return col;
            }
            float3 shatter(float2 p,float tm,float t,float zoom)
            {
                float2 q=p*float2(1,1.4);
                float r=length(q);
                float a=atan2(q.y,q.x+.000001)*18/TAU;
                float seam=a+.077*jag(r*29)+.34*jag(r*9);
                float id=floor(seam);
                float seed=hash(float2(32,id));
                float radial=r*(5+seed*4)+frac(seam)*(.74-seed)+.17*jag(a*4);
                float crack=min(min(frac(seam),1-frac(seam))*r*.347,abs(frac(radial)-.5)*.132);
                float lead=smoothstep(.24,.44,t-r*.89-seed*.21);
                float lift=saturate((t-1.42-seed*.32)*.81);
                float gap=lift*lift*(1.67+seed*.68);
                float3 floorColour=court(p*(1-.45*lift)-spin(float2(gap*.25,0),id*TAU/18),tm,t,zoom);
                float shadow=lead*edge(crack,.004+lift*.005);
                floorColour*=1-shadow*.92;
                floorColour+=ice*lead*(edge(crack,.006)*.49+edge(crack,.003)*.88)*smoothstep(1.16,1.56,t);
                float open=max(lead*edge(crack,.001+lift*.056)*lift,smoothstep(r-.026,r+.029,gap));
                return lerp(floorColour,mirrorSea(p,tm),open*smoothstep(1.37,1.58,t));
            }
            float3 panorama(float2 p,float tm,float t,float aspect)
            {
                float2 uv=p*float2(.932,1)*(.91/max(1,aspect))*(1-.24*smoothstep(7,11.8,t))+float2(.49,.467);
                float4 streets=tex2D(_Paths,uv);
                float3 tex=paint(lerp(tex2D(_Sect,uv).rgb,streets.rgb,streets.a));
                float k=smoothstep(7.79,10.98,t);
                float3 col=tex*float3(.49,.52,.66);
                float s=p.x+.3*p.y;
                float fracture=p.y-.56*p.x-.12*jag(s*6)-.059*jag(s*18)-.018*jag(s*79);
                float width=(.004+.035*k)*smoothstep(-.12,.31,(t-7.96)*1.04-p.x-1);
                float crack=abs(fracture);
                float rays=fog(float2(floor(333*s),2.3*tm));
                float plume=smoothstep(9.5,11.35,t);
                float gate=smoothstep(.0001,.004,width);
                col*=1-.76*gate*edge(crack-width,.013);
                col=lerp(col,galaxy(p,tm),gate*edge(crack,width+.001));
                col+=ice*gate*(.62*edge(crack-width,.009)+exp(-crack*26)*(.35+plume*1.6)
                    +saturate(sign(fracture))*rays*exp(-crack*5)*plume);
                return col;
            }
            float yinYang(float2 q)
            {
                float top=length(q-float2(0,.5)), bottom=length(q+float2(0,.5));
                float f=smoothstep(-.035,.035,q.x);
                f=lerp(f,1,1-smoothstep(.48,.51,top));
                f=lerp(f,0,1-smoothstep(.48,.51,bottom));
                return f*(smoothstep(.106,.13,top))+1-smoothstep(.106,.13,bottom);
            }
            float3 arrayDisc(float3 baseColor,float2 p,float tm)
            {
                float fit=min(1,(_ScreenParams.x/_ScreenParams.y)*(.365/.608));
                float2 q=p*float2(1,1.98)/max(.08,_Ring.x*fit);
                float r=length(q);
                float2 qrot=spin(q,-_Ring.y);
                float theta=atan2(qrot.y,qrot.x+.00001)*8/TAU;
                float sector=floor(theta+.5);
                float2 cell=spin(qrot,-sector*TAU/8);
                // Each combination appears once. Split bars are the yin lines.
                float bar=clamp(floor((cell.x-.779)/.047),0,2);
                float bit=fmod(floor((sector+4)/exp2(bar)),2);
                float bars=edge(max(0,abs(cell.y)-.079),.006)*edge(max(0,abs(cell.x-.804-bar*.047)-.011),.006);
                bars*=lerp(smoothstep(.012,.018,abs(cell.y)),1,bit);
                float3 glow=ice*(.5*exp(-abs(r-.852)*30)*edge(cell.y,.16)+.18*exp(-abs(r-1)*35));
                float3 col=galaxy(spin(q*.5,tm*.033),tm)*.69;
                col+=ice*(.085+.051*cos(27*r-.83*tm)+.025*sin(36*r-2.65*tm))*(1-r*.55);
                col+=float3(.98,.78,.46)*(.71*edge(r-1,.007)+.36*edge(r-.972,.003));
                col+=ice*(.4*edge(r-.731,.004)+.25*edge(r-.48,.003));
                float2 fish=spin(q/.306,tm*.86);
                float white=yinYang(fish);
                float3 fishCol=lerp(.45*col+float3(.02,.043,.16),float3(.99,.91,.68)+.12*col,white);
                col=lerp(col,fishCol,1-smoothstep(.299,.308,r));
                col+=float3(1,.94,.69)*(.85*edge(r-.308,.009)+.23*exp(-abs(r-.31)*30));
                col+=bars*float3(.9,1.08,1.28)+glow;
                col+=ice*exp(-abs(p.x)*125)*_Ring.w*1.65;
                return lerp(baseColor,col,(1-smoothstep(.995,1.018,r))*_Ring.z)+glow*_Ring.z;
            }
            float4 frag(v2f_img i):SV_Target
            {
                float tm=_Flow.x, t=_Flow.y;
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 scale=float2(aspect,1);
                float2 raw=(i.uv-_Hero.xy)*scale;
                float density=min(608.0,_ScreenParams.y);
                float2 p=(floor(raw*density)+.5)/density;
                float zoom=1.01+.69*_Ring.w-.07*_Shot.z+.45*(1-smoothstep(-.1,1.4,t));
                float3 col;
                if(t<.22 || t>=10.94) col=court(p,tm,t,zoom);
                else if(t<3.2) col=shatter(p,tm,t,zoom);
                else col=mirrorSea(p,tm);
                if(_Shot.x>.001)
                    col=lerp(col,panorama((i.uv-.5)*scale,tm,t,aspect),_Shot.x);
                if(_Ring.z>.001)
                    col=arrayDisc(col,p,tm);
                if(t>=0)
                {
                    float2 d=p*float2(1,1.67);
                    float wave=length(d)-max(0,t-24.65)*1.32;
                    float blow=_Shot.w*(exp(-abs(wave)*45)*1.4+.42);
                    col+=ice*(blow+exp(-abs(t-11.37)*8)*.84+exp(-abs(t-28.14)*10)*.86);
                    col+=ice*_Shot.y*(.32*exp(-abs(length((p-float2(0,.31)))-.277)*29)+.25*exp(-abs(p.x)*5));
                }
                float vignette=smoothstep(.29,.718,length((i.uv-.5)*float2(.9,1)));
                col*=1-vignette*.72;
                float2 local=raw*166/max(.01,_Hero.z);
                float front=tex2D(_BodyMask,_BodyUV.xy+local*_BodyUV.zw).a;
                float cutout=step(abs(local.x),76)*step(abs(local.y-83),86)*smoothstep(.52,.76,front);
                #ifndef UNITY_COLORSPACE_GAMMA
                    col=GammaToLinearSpace(saturate(col));
                #endif
                return float4(col,_Flow.z*(1-cutout*(1-_Shot.x)));
            }
            ENDCG
        }
    }
}
