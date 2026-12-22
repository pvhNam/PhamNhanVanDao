Shader "ThanhHuyenTong/BloodEclipse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Gaze", 2D) = "white" {}
        _BladeTex ("Dragon blade", 2D) = "black" {}
        _SealTex ("Mudra", 2D) = "black" {}
        _Phase ("Cast", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off ZTest Always Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _BladeTex, _SealTex;
            float _Phase;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(appdata_img v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                return o;
            }

            float4 art(sampler2D tex, float2 uv)
            {
                float4 c=tex2D(tex,saturate(uv));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=LinearToGammaSpace(c.rgb);
                #endif
                c.a*=step(max(abs(uv.x-.5),abs(uv.y-.5)),.5);
                return c;
            }

            float seed(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float noise2(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(seed(i),seed(i+float2(1,0)),f.x),
                            lerp(seed(i+float2(0,1)),seed(i+1),f.x),f.y);
            }
            float fog(float2 p)
            {
                float f=noise2(p);
                p=mul(float2x2(1.61,1.32,-1.32,1.61),p);
                return .55*f+.30*noise2(p)+.15*noise2(2.37*p);
            }
            float glow(float d, float width) { return exp2(-abs(d)/width); }
            float gate(float t,float a,float b,float c,float d)
            {
                return smoothstep(a,b,t)*(1-smoothstep(c,d,t));
            }

            // A moving lid follows the actual slant of each eye. Local coordinates
            // here refer to the original 1672 x 941 portrait, measured from the iris.
            float3 gaze(float2 uv,float open,float kindle)
            {
                float3 c=art(_MainTex,uv).rgb;
                float2 eye=float2(abs(uv.x*1672-840)-164,uv.y*941-476);
                float2 p=floor(eye/3)*3;
                float top=min(37.,12.+p.x*.30);
                float base=-29.+max(0.,p.x-44)*.60+max(0.,-p.x-58)*.58;
                float shut=-14.+.14*p.x+.0014*p.x*p.x;
                float lid=lerp(shut,top+15.,open);
                float rim=lerp(shut,base-5.,open);
                float bounds=step(-81.,p.x)*step(p.x,110.)*step(base-6.,p.y)*step(p.y,top+8.);
                float skin=step(lid,p.y)+step(p.y,rim);
                float3 tone=art(_MainTex,float2(uv.x,.421)).rgb;
                tone*=lerp(float3(.99,.98,.99),float3(.91,.78,.83),saturate((p.y-shut)/34.));
                c=lerp(c,tone,bounds*saturate(skin)*(1-smoothstep(.79,1.,open)));
                float lash=step(abs(p.y-lid),4.+saturate(p.x/72.)*2.);
                c=lerp(c,float3(.057,.036,.081),bounds*lash*(1-open));
                float pupil=length(eye);
                float fire=glow(pupil-26.,7.)+.65*glow(pupil,34.);
                float reveal=step(p.y,top-2.)*step(base+3.,p.y);
                c+=float3(1,.61,.094)*kindle*(fire*reveal+.13*glow(pupil,84.));
                return c;
            }

            // Tangled filaments leaving the iris and, later, flowing the other
            // way into the right bevel. Each path has a moving head and tail.
            float3 currents(float2 p,float t,float width,float reach)
            {
                float x=max(0.,p.x);
                float scatter=noise2(float2(x*19.-t*2.,t*.94))-.5;
                float filaments=0;
                [unroll] for(int i=0;i<5;i++)
                {
                    float a=i*4.387;
                    float v=x*(4.+i*1.3)-t*2.+a;
                    float y=x*(.19+.38*sin(v)+.16*cos(a)+.09*sin(3.*v+t));
                    y+=scatter*.083*saturate(x*4.);
                    float dist=abs(p.y-y);
                    float w=width*(.62+.38*sin(v+x*7.));
                    filaments+=(glow(dist,.003*w)+.17*glow(dist,.017*w))*(.72+.28*cos(v));
                }
                float hot=glow(p.y-x*.16,.043*width);
                float power=(filaments+.23*hot)*smoothstep(-.02,.025,p.x)*(1-smoothstep(reach-.21,reach,x));
                return float3(1,.65,.215)*power+float3(.52,.72,1)*max(0.,power-.79);
            }

            // Advection in polar coordinates keeps the black centre still as the
            // red outer streams fold into it and the shock front blows back out.
            float3 eclipse(float2 q,float r,float t,float radius)
            {
                float angle=atan2(q.y,q.x+.00001);
                float turn=angle+3.7*r-13.*t;
                float2 flow=float2(cos(turn),sin(turn));
                float vapor=fog(flow*(2.+r*6.)+float2(6.*t,r*3.));
                float strands=sin(turn*8.+vapor*16.+r*29.);
                float smoke=saturate((vapor-.28)*2.1);
                float vortex=glow(r-radius,.39)*(.13+1.65*smoke*smoke+.34*pow(saturate(strands),8.));
                float shock=glow(r-max(0.,t-.49)*5.1,.013+.045*smoke)*step(.49,t);
                float edge=glow(r-radius,.005)+.52*glow(r-radius,.049);
                return (float3(1,.016,.156)*(vortex+shock*.7+edge)+
                    float3(.62,.35,.21)*glow(r-radius,.004))*smoothstep(.72,1.,r/radius);
            }

            float dust(float2 p,float t)
            {
                float2 cell=p*float2(21.,18.);
                float2 id=floor(cell);
                float2 q=frac(cell)-.13-.74*float2(seed(id),seed(id+8.43));
                float ramp=saturate(sin(t*23.+seed(id+56.4)*6.28)*1.77);
                return step(.78,seed(id-3.))*ramp*glow(length(q*float2(.82,1.45)),.056);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float t=_Phase;
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 p=(input.uv-.5)*float2(aspect,1)/min(.86,aspect/1.77);
                float fade=gate(t,0.,.065,.913,1.);
                float matte=smoothstep(.488,.50,abs(p.y));
                if(matte>=1.) return float4(.002,.002,.005,fade);
                p=(floor(p*426.)+.5)/426.;
                float seal=smoothstep(.015,.20,t);
                float open=smoothstep(.172,.225,t);
                float flare=gate(t,.192,.232,.27,.40);
                float push=smoothstep(.287,.455,t);
                float red=gate(t,.36,.504,.55,.69);
                float gold=smoothstep(.585,.826,t);
                float strike=smoothstep(.837,.94,t);
                float clash=glow(t-.917,.026);
                float kick=glow(t-.505,.035)+.54*gold+clash;
                p+=float2(sin(t*235.),cos(t*290.))*.006*kick;

                float zoom=1.015+t*.35+2.42*push;
                float2 head=float2(.056-.062*seal-.136*push,-.059+.067*seal+.011*push);
                float2 uv=(p-head)/float2(1.777*zoom,zoom)+.5;
                float2 iris=head+float2(.1786,.0059)*zoom;
                float2 ray=p-iris;
                float3 c=gaze(uv,open,open+flare);
                c*=float3(.76,.81,.99)+.16*open;
                c+=flare*(currents(ray,t*12.,1.,.22+(t-.16)*3.2)
                    +float3(1,.71,.27)*(glow(length(ray),.052)+glow(ray.y,.003)*glow(ray.x,.32)));
                c*=1.-.96*smoothstep(.438,.557,t);
                c*=lerp(1.,.06+.94*smoothstep(-.55,-.17,p.x),push);

                float2 gem=float2(-.177-.016*seal+.058*push+.115*smoothstep(.447,.55,t),.01-.055*seal+.042*push);
                gem.y+=.09*gold-1.04*strike;
                float height=1.81+.28*t+2.86*push-.96*strike;
                float2 b=p-gem;
                float2 bladeUV=b/float2(height/3.,height)+float2(.50,.528);
                float4 blade=art(_BladeTex,bladeUV);
                float r=length(b);
                float edge=b.x-.068*height;
                // A pinprick contracts before the full eclipse opens on the blade.
                float awaken=smoothstep(.419,.503,t);
                float radius=height*.0194*lerp(.43,1.,awaken);
                float ember=gate(t,.29,.424,.75,.92);
                float bend=glow(r-radius,.071);
                float glint=glow(b.y-.18*edge+.45-2.5*t,.032);
                blade.rgb*=float3(.73,.76,.87)+glint*.91+open*.14;
                float inset=1.-smoothstep(.028,.040,r/height);
                blade.rgb=lerp(blade.rgb,float3(.048,.013,.034),inset*(1.-awaken)*.94);
                blade.rgb+=float3(1,.035,.088)*ember*(.24*bend+.98*glow(r-radius,.005));
                c=lerp(c,blade.rgb,blade.a);
                if(red>.001) c+=red*eclipse(b,r,t,radius);

                float2 tip=lerp(float2(-.54,-.411),float2(-.189,.286),seal)
                    +float2(-.25,.262)*push;
                float4 hand=art(_SealTex,(p-tip)/(1.16+.57*push)+float2(.924,.914));
                c=lerp(c,hand.rgb*float3(.81,.78,.86),hand.a*(1.-smoothstep(.31,.467,t)));
                float2 sealLight=p-tip;
                c+=float3(1,.41,.13)*gate(t,.109,.186,.213,.301)
                   *(glow(length(sealLight),.047)+glow(sealLight.y,.003)*glow(sealLight.x,.13));

                if(t>.56)
                {
                    float2 wick=float2(edge,p.y-.13*strike);
                    float fuel=gate(t,.56,.681,.79,.906);
                    c+=currents(wick,11.-13.*t,2.65,1.31)*fuel*1.35;
                    float2 stream=float2(wick.x,wick.y-.14*wick.x);
                    float f=fog(stream*float2(4.,9.)+float2(t*8.,0.));
                    float ribbon=abs(stream.y+(f-.5)*(.13+.38*wick.x));
                    c+=float3(1,.62,.32)*fuel*smoothstep(.0,.06,wick.x)*
                       (glow(ribbon,.068)+.34*glow(ribbon-.065,.012))*(.51+f);
                    float column=glow(edge,.008+.029*gold)+.44*glow(edge,.147);
                    float sun=glow(length(wick),.104);
                    c+=float3(1,.614,.246)*gold*(1.34*column+1.64*sun);
                    c+=float3(.48,.59,.79)*gold*glow(edge,.022);
                    float radial=length(p*float2(.77,1.58));
                    float mist=fog(p*float2(5.,10.)-t*9.);
                    float wave=glow(radial+.25*(mist-.5)-strike*.82,.012+.074*strike);
                    c+=float3(1,.68,.26)*strike*(wave+.96*mist);
                    c+=float3(1,.89,.66)*clash*(.89+.74*glow(p.x,.31));
                }
                float particles=dust(p+float2(t*.22,-t*.44),t)+dust(p*1.36+float2(.15,-t*.28),t);
                c+=lerp(float3(1,.60,.19),float3(1,.026,.07),red)*particles*(.27+flare+red+gold);
                c*=1.-smoothstep(.61,1.16,abs(p.x))*.95;
                c=lerp(saturate(c),float3(.017,.017,.025),matte);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return float4(c,fade);
            }
            ENDCG
        }
    }
}
