Shader "PhamNhanVanDao/Blood Rupture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Canvas",2D)="white"{}
        _BladeTex ("Dragon inlay",2D)="white"{}
        _Strike ("Impact, release, pulse, heavy",Vector)=(0,0,0,0)
        _Fall ("Plunge, remaining, radius, beat",Vector)=(0,0,4,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        ZTest Always ZWrite Off Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            float4 _Strike, _Fall, _Cage, _ClipRect;
            sampler2D _BladeTex;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            Varyings vert(appdata_img i)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.local=i.vertex.xy;
                o.uv=i.texcoord;
                return o;
            }

            static const float3 amber=float3(1,.542,.084);
            static const float3 red=float3(1,.043,.127);
            static const float3 hot=float3(1,.926,.649);
            static const float3 dark=float3(.055,.019,.079);

            float glow(float d,float w) {return exp2(-abs(d)/w);}
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.103,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float mist(float2 p)
            {
                float2 j=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(j),hash(j+float2(1,0)),f.x),
                            lerp(hash(j+float2(0,1)),hash(j+1),f.x),f.y);
            }
            float plasma(float2 p)
            {
                return .50*mist(p)+.32*mist(p*2.34+7.2)+.18*mist(p*5.71);
            }
            void cover(inout float4 c,float3 ink,float alpha)
            {
                c=lerp(c,float4(ink,1),saturate(alpha));
            }
            float wave(float t,float rate) {return 1.-exp2(-rate*max(t,0.));}

            // Angular cells branch as the pressure front crosses the ground.
            void fracture(inout float4 c,float2 ground,float radius,float angle,float t,float stage,float burst)
            {
                float stone=plasma(ground*1.23);
                float reach=stage*(5.6+3.4*stone);
                float crack=angle*2.069+stone*.75+.24*mist(ground*4.5);
                float d=abs(frac(crack)-.5)*max(1.,radius);
                float branch=abs(frac(crack*1.67+stone*.27+radius*.085)-.5)*radius;
                d=min(d,max(branch*2.6,abs(d-.42)-.46));
                float opened=(1-smoothstep(reach-.8,reach,radius))*smoothstep(.0,.05,stage);
                float gap=.11+.075*stone+.08*(1.-saturate(radius*.167));
                float light=glow(radius-reach*.76,1.16)+.46*burst+.28;
                cover(c,dark,opened*(1.-smoothstep(gap,gap+.12,d)));
                c.rgb+=opened*light*(red*glow(d,gap*.67)+hot*glow(d,.047));
                float ripple=radius-reach*.83;
                float soot=glow(ripple,1.01)*opened*smoothstep(.31,.79,stone);
                cover(c,float3(.17,.054,.069),soot*.71);
            }

            float boltPath(float h,float k)
            {
                float jitter=mist(float2(h*2.34,k))-.5;
                float zig=mist(float2(h*7.1,k+4.))-.5;
                return jitter*.73+zig*.28+.31*sin(h*3.2+k);
            }
            float3 lightning(float2 p,float id,float intensity)
            {
                float height=max(0.,p.y);
                float x=abs(p.x);
                float k=id+step(0.,p.x)*23.;
                float spread=.42+.13*sin(k);
                float dx=x-height*spread-.21-boltPath(height,k);
                float split=abs(dx-.51*max(0.,height-2.)-.5*boltPath(height,k+19.));
                float dist=min(abs(dx),split*2.+.017);
                float mask=smoothstep(-.23,.28,p.y)*(1.-smoothstep(5.,10.,p.y));
                return intensity*mask*(hot*glow(dist,.023)+red*glow(dist,.129)+amber*.12*glow(dist,.57));
            }

            // Reuse the exact metal and ruby of the opening shot. The point
            // accelerates first, holds in the crater, then dissolves upwards.
            void dragon(inout float4 c,float2 p,float t,float fall)
            {
                float x=abs(p.x);
                float y=p.y-(3.08+.62*smoothstep(-.94,-.36,t))*(1.-fall)+.04;
                float materialize=smoothstep(-1.55,-.77,t-.046*y);
                float burn=t-.055*y+.12*mist(p*6.);
                float vanish=smoothstep(1.06,1.42,burn);
                float h=5.16;
                float2 uv=float2(.5+p.x/2.03,.528+(y-2.81)/6.09);
                float4 metal=tex2D(_BladeTex,saturate(uv));
                #ifndef UNITY_COLORSPACE_GAMMA
                    metal.rgb=LinearToGammaSpace(metal.rgb);
                #endif
                float fade=materialize*(1.-vanish);
                float width=.467*saturate(y/.94);
                float edge=x-width;
                float steel=step(0.,y)*step(y,h);
                float jewel=length(float2(p.x,y-2.81));
                float tipFade=smoothstep(.3,.96,y);
                float3 body=lerp(float3(.17,.066,.096)+.33*amber*step(0.,-p.x),metal.rgb,tipFade);
                body+=glow(jewel-.118,.05)*(red+.34*hot)+.23*amber*glow(jewel,.32);
                body+=hot*glow(edge,.031)+amber*glow(edge,.087);
                body+=hot*(.51*glow(edge+.119,.018)+.68*glow(p.x,.036))*(1.-tipFade);
                float guard=y-h-.43*x*x+.25*x;
                float wing=max(abs(guard)-.24+.154*x,x-1.26);
                float barb=max(abs(y-h+.56*x-.13)-.162+.115*x,x-.93);
                wing=min(wing,barb);
                float grip=max(x-.154,abs(y-h-.84)-.86);
                float cap=abs(y-h-1.78)*.69+x-.226;
                float trim=min(min(wing,grip),cap);
                float3 gilt=lerp(float3(.105,.035,.049),amber*.65,step(.68,frac(y*4.4))*.63);
                gilt+=amber*glow(trim,.049)+hot*glow(trim,.016);
                cover(c,gilt,fade*step(trim,0.));
                cover(c,body,fade*step(edge,.0)*steel);
                float garnet=abs(y-h)*.68+x;
                float3 ruby=dark+.65*red*step(garnet,.17)+hot*glow(garnet-.238,.044)+hot*glow(garnet,.066);
                cover(c,ruby,fade*step(garnet,.32));
                float edgeLight=glow(edge,.056)+glow(edge,.23)*.33;
                float rim=glow(guard,.083)*step(x,1.26);
                c.rgb+=fade*(amber*edgeLight*steel+red*rim*.51);
                c.rgb+=fade*steel*hot*glow(burn-1.22,.044)*step(edge,0.);
                c.rgb+=.45*hot*fade*glow(x,.049)*glow(y-.38,.53);
            }

            // Gravity acts on the debris independently of the travelling shock.
            // Undo the fall before selecting the projectile's angular lane.
            void ejecta(inout float4 c,float2 p,float t,float gravity,float seed,float size)
            {
                float elapsed=max(0.,t);
                float2 q=p+float2(0,gravity*elapsed*elapsed);
                float angle=atan2(q.y,q.x+.0001)*6.3662;
                float lane=floor(angle);
                float h=hash(float2(lane,seed));
                float v=hash(float2(seed+26.,lane));
                float life=smoothstep(.025,.09,elapsed)*(1-smoothstep(.44,.76,elapsed));
                float travel=(6.+v*11.)*elapsed;
                float across=(frac(angle)-.18-.64*h)*max(travel,.1)*.157;
                float along=length(q)-travel;
                float scale=size*(.41+h*h);
                float a=t*(6.+24.*v)+seed;
                float2 chunk=float2(across*cos(a)-along*sin(a),along*cos(a)+across*sin(a));
                float dist=max(abs(chunk.x)*1.3,abs(chunk.y)*.83+abs(chunk.x)*.56);
                float alpha=step(0.,angle)*life*step(dist,scale);
                float3 rock=lerp(dark,float3(.39,.175,.158),step(chunk.y,.0));
                rock+=amber*step(scale*.72,dist)*step(chunk.x+chunk.y,.022);
                cover(c,rock,alpha);
                float spark=glow(across,.018)*glow(along,.26)*life*step(.46,v);
                c.rgb+=spark*(hot+.66*amber);
            }

            // A backlit wheel with two counter-rotating tracks of teeth. The
            // pinning pulses travel from the sword wall inwards on the ground.
            void prison(inout float4 c,float2 p,float r,float t,float cloud)
            {
                float build=smoothstep(0.,.77,_Cage.x);
                float close=1.-smoothstep(-.35,.04,t);
                float pulse=min(abs(_Cage.y),abs(_Cage.z));
                float squeeze=glow(pulse,.132);
                float2 q=p-float2(0.,2.26+build*1.33+.54*smoothstep(-1.45,-.73,t));
                float angle=atan2(q.y,q.x+.001);
                float rad=length(q);
                float disk=build*(2.55-.49*squeeze-.87*smoothstep(-1.32,-.36,t));
                float d=rad-disk;
                float rim=glow(d,.033)+.42*glow(d,.26);
                // Eight rotating trigrams. Each broken stroke follows a bit of the sector.
                float sector=(angle+t*.54)*1.27324;
                float bar=clamp(floor((d+.31)*9.),0.,2.);
                float gap=step(.5,frac((floor(sector)+8.)/exp2(1.+bar)));
                float cut=abs(frac(sector)-.5);
                float rune=step(cut,.28)*step(.041*gap,cut)*glow(d+.255-bar/9.,.026);
                float petal=abs(frac((angle-t*.62)*1.90986)-.5);
                float petals=glow(d-.12-.58*pow(1.-2.*petal,3.),.03);
                float seals=.86*rune+.73*petals;
                float star=glow(rad*cos((frac((angle+t*.4)*.95493)-.5)*1.0472)-disk*.72,.019);
                float coronas=glow(d+.47-.53*cloud,.25);
                cover(c,float3(.094,.008,.056),build*close*(1.-smoothstep(-.14,.19,d)));
                c.rgb+=build*close*((red+.21*amber)*(rim+coronas*(.6+squeeze))+
                    amber*(1.47*seals+.48*glow(d+.37,.022))+.59*red*star+
                    hot*(glow(d,.013)+.62*glow(d-.43,.016)));
                float age=_Cage.z>-.27?_Cage.z:_Cage.y;
                float ring=r-4.*saturate(abs(age)/.31);
                float blades=glow(ring,.036)+.54*glow(ring,.19);
                c.rgb+=blades*(hot+red)*glow(age,.21)+squeeze*glow(r,.84)*(hot+red);
            }

            // Delayed eruption runs outwards along the faults. Vary the height,
            // launch time and lean of each jet to break up the silhouette.
            void eruption(inout float4 c,float2 p,float r,float t)
            {
                float lane=floor(abs(p.x)*.89);
                float seed=hash(float2(lane,sign(p.x)));
                float dt=t-.077*lane-.14*seed;
                float flash=wave(dt,15.)*(1.-smoothstep(.16,.86,dt));
                float h=(1.6+seed*3.1)*flash;
                float y=p.y+.38-.52*seed;
                float dx=abs(p.x)-(1.19+lane*.87)-.39*y;
                float noise=plasma(float2(dx*3.,y*1.4-t*7.));
                float flare=saturate(1.-abs(dx+.25*(noise-.5))/(.18+.55*noise));
                float flame=flare*smoothstep(-.44,.23,y)*(1.-smoothstep(h*.47,h+.07,y));
                float flow=glow(r-7.91*wave(t,3.7),.086+.31*noise)*glow(t,.5);
                c.rgb+=flash*flame*(red*1.64+amber*.78+hot*2.*smoothstep(.54,.96,flame))+
                    flow*(hot+.87*red);
            }

            float4 frag(Varyings i):SV_Target
            {
                #ifdef UNITY_UI_CLIP_RECT
                    clip(UnityGet2DClipping(i.local,_ClipRect)-.5);
                #endif
                float2 p=(floor((i.uv-float2(.5,.34))*18.*41.)+.5)/41.;
                float t=_Strike.x, release=_Strike.y, pulse=_Strike.z, heavy=_Strike.w;
                float radius=_Fall.z;
                float fade=smoothstep(-.4,-.18,release)*smoothstep(0.,.23,_Fall.y);
                float x=abs(p.x);
                float2 ground=p*float2(1.,2.03);
                float r=length(ground);
                float angle=atan2(ground.y,ground.x+.00001);
                float d=length(p);
                float weight=glow(max(.0,heavy),.123)*step(0.,heavy);
                float hit=glow(pulse,.083)*step(.0,pulse);
                float rush=1.-smoothstep(.0,.62,_Cage.x);
                float pull=smoothstep(-1.62,-.44,t);
                float fall=_Fall.x;
                float shock=wave(t-.041,7.2);
                float blow=step(.0,t)*glow(max(0.,t-.081),.154);
                float suspend=pull*(1.-smoothstep(-.04,.09,t));
                float4 c=0;
                float vignette=1.-smoothstep(4.4,8.88,length(p*float2(1.,.8)));
                cover(c,dark,vignette*(.31+.55*suspend+.28*blow+.18*weight));

                // Ground: an eclipse opening under the rain, not an opaque shield.
                float rim=r-radius*(1.-.51*suspend);
                float tide=plasma(ground*.93+release*.71);
                float moving=glow(r-.6-5.15*wave(heavy,6.),.047+.29*tide)*weight;
                float trace=glow(rim,.048)+.34*glow(rim,.26);
                cover(c,float3(.09,.017,.053),.81*(1.-smoothstep(-.26,.3,rim)));
                c.rgb+=(1.-shock)*((.34+.41*hit)*red*trace+.8*amber*moving);
                float stage=max(.58*wave(release,6.)*(1.-pull),shock);
                float echo=step(0.,_Cage.w)*glow(_Cage.w,.47);
                if(stage>.0 && r<9.) fracture(c,ground,r,angle,t,stage,blow+1.74*echo);
                float devour=glow(r-1.72*max(0.,-t-.11),.086);
                c.rgb+=suspend*devour*(red+hot*.33);

                // Repeated impacts drive gold jets through the dark red downpour.
                float2 gust=float2(p.x*3.,p.y*.71+release*9.);
                float cloud=plasma(gust);
                if(_Cage.x>0 && t<.04) prison(c,p,r,t,cloud);
                float air=smoothstep(-.54,.15,p.y)*(1.-smoothstep(3.8,8.3,p.y));
                float bands=glow(frac(p.x*.89+.5+.09*cloud)-.5,.047);
                float shaft=glow(x,.49)*(.19+1.14*cloud);
                float fire=smoothstep(.27,.92,cloud)*glow(x,2.6)*glow(p.y-1.,2.9);
                c.rgb+=air*rush*(amber*(shaft*weight*1.23+bands*glow(x,3.)*.34)*(.5+hit)+red*fire*.79);
                // Pressurised vapour and discharges around the suspended hilt.
                float3 bolts=lightning(p,floor(release*16.),.41*weight+.89*suspend+blow);
                c.rgb+=bolts;
                float2 iris=p-float2(0.,4.13);
                float circle=length(iris);
                float glyph=glow(circle-1.54,.034)+glow(circle-1.70,.012)+.48*glow(circle-1.58,.29);
                float orbit=atan2(iris.y,iris.x+.0001)+t*1.29;
                glyph+=step(.76,cos(orbit*36.))*glow(circle-1.31,.127);
                c.rgb+=suspend*air*((red+.18*amber)*glyph+.32*red*glow(circle,1.49));
                float bolt=glow(p.x,.036)+.52*glow(p.x,.32);
                float column=(.26+cloud)*glow(x,.73)+.57*glow(x,.18);
                float strike=glow(t-.025,.061);
                c.rgb+=air*(hot*bolt*strike+(amber*column+.54*red*fire)*(fall*blow+.56*weight));

                if(t>=0.)
                {
                    // Separate the white contact frame from the expanding flame front.
                    float front=r-shock*(8.1+(tide-.5)*1.64);
                    float sonic=glow(front,.059)+.61*glow(front,.37);
                    float inner=glow(r-6.7*shock,.053)*.79;
                    float smoke=plasma(p*float2(1.8,2.57)-float2(sign(p.x)*t*3.41,t*4.7));
                    float blast=glow(front+.52,.95)*smoothstep(.22,.81,smoke)*shock;
                    float plume=glow(r-shock*4.4,1.05)*smoke;
                    cover(c,lerp(dark,float3(.55,.148,.066),smoke),1.24*blast+.69*plume);
                    c.rgb+=blow*(sonic*(hot+.81*amber)+inner*amber+red*plume*1.53);
                    c.rgb+=amber*.84*blast*glow(t-.21,.33);
                    // Shards of light follow the steep edges of the eruption.
                    float polar=atan2(p.y,p.x+.0001)*7.003;
                    float shard=hash(float2(floor(polar),19.));
                    float ray=glow(frac(polar)-.5,.042)*(1.-smoothstep(.54,1.,d/(1.+shard*7.2)));
                    float rays=ray*glow(d-(1.+shard*4.9)*shock,1.88)*step(.0,polar);
                    c.rgb+=blow*(hot*glow(d,.75)+rays*1.69*amber);
                }

                if(_Cage.w>0. && _Cage.w<1.51) eruption(c,p,r,_Cage.w);
                if(t>-1.55 && t<1.91 && x<1.98) dragon(c,p,t,fall);
                // Fine travelling sparks and fragments pop across the near edge.
                float2 cell=p*float2(1.97,1.52)+float2(.0,-release*2.73);
                float seed=hash(floor(cell));
                float fleck=length((frac(cell)-.22-.56*seed)*float2(1.56,.67));
                c.rgb+=step(.68,seed)*glow(fleck,.046)*amber*(.6+hit+suspend+blow);
                if(t>.0)
                {
                    float streak=glow(p.y-.16,.041)*glow(p.x,3.87);
                    c.rgb+=(hot*streak+.83*amber*glow(d,1.28))*glow(t-.061,.093);
                    ejecta(c,p,t,15.7,6.,.157);
                    ejecta(c,p,t-.057,21.7,16.,.092);
                    if(_Cage.w>0.) ejecta(c,p,_Cage.w,12.4,25.,.096);
                }
                c.rgb=saturate(c.rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=GammaToLinearSpace(c.rgb);
                #endif
                float edges=(1.-smoothstep(7.35,8.94,x))*smoothstep(-6.08,-4.12,p.y)*(1.-smoothstep(8.,11.7,p.y));
                return c*(fade*edges);
            }
            ENDCG
        }
    }
}
