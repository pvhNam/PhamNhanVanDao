// Plane coordinates use screen height as one unit. Keep the point-filtered landscape visible
// through the wave, including on the frame the charge snaps shut.
float2 shockFront(float2 v, float age)
{
    float r=length(v);
    float elapsed=saturate(age);
    float radius=.025+elapsed*(1.89-.64*elapsed);
    float d=r-radius;
    float envelope=smoothstep(0,.048,age)*(1-smoothstep(.36,1.0,age));
    float edge=exp(-abs(d)*132)+.39*exp(-abs(d+.042)*94);
    float crest=exp(-abs(d)*29);
    return float2(crest-.43*exp(-abs(d+.09)*28),edge+.29*crest)*envelope;
}

// A narrow source, a braided channel and a much wider fan of branching channels.
// The width varies with altitude. The bottom remains pinned to the cultivator.
float3 heavenStream(float2 v, float t, float3 tint, float power, float reach)
{
    float y=max(0,v.y);
    float spread=.018+.12*y+(.42+.74*power)*y*y;
    float2 q=float2(v.x/spread,y*2.9);
    float drift=t*1.73;
    float base=smoothstep(-.058,.038,v.y)*(1-smoothstep(reach-.12,reach+.09,y));
    float2 wind=float2(q.x*.79,q.y*1.43-drift);
    float flow=noise(wind)+.47*noise(wind*2.61+9.4)+.145*noise(wind*8.8+drift)-.8;
    float warped=q.x+.85*flow+.105*sin(18*y+t*3);
    float2 ridge=float2(warped*3.13,q.y*.97-drift);
    float density=noise(ridge)*.76+noise(ridge*2.78+1.2)*.24;
    float trace=abs(.52-density);
    float bundle=exp(-trace*46)+.39*exp(-trace*14);
    float3 hue=lerp(tint,float3(.36,.73,1),.59*saturate(.5-flow));
    float3 accents=lerp(float3(.93,.78,.32),hue,smoothstep(.16,.45,density));
    float mantle=exp(-abs(q.x)*1.25);
    float vein=exp(-abs(warped)*(5.4+y*5.5));
    float spine=exp(-abs(v.x+flow*spread*.21)*123)*exp(-y*3.3);
    float branches=exp(-abs(abs(warped+.38*(density-.5))-(y*1.8+.12))*42);
    float3 root=base*((.4*mantle+.5*vein)*hue+spine*float3(.86,1,.99)
           + accents*mantle*bundle*(1.24+power*.76) + vein*bundle*.46+branches*hue*.64);
    return root*(1+.57*power);
}

// An accelerating inward current before the break and long streamer trails on release.
float3 starWind(float2 v,float t,float3 hue,float pressure,float age)
{
    float r=length(v);
    float2 dir=v/max(.006,r);
    float burst=exp(-max(age,0)*1.28)*smoothstep(-.018,.12,age);
    float motion=r*3.2;
    float axis=motion*.64+t*.16+pressure*.65+.32*noise(v*5.2+t*.23);
    float sn,cs;
    sincos(axis,sn,cs);
    float2 spin=float2(dir.x*cs-dir.y*sn,dir.y*cs+dir.x*sn);
    float phase=t*.82-age*burst*4;
    float f=noise(spin*6.7+motion*.53+phase);
    float f2=noise(spin*31+f*2.69+motion+phase);
    float hair=noise(spin*94+motion*2+f2*9+phase);
    float fine=saturate(1-abs(f2-.49)*19);
    float streams=f*f*(.34+.65*f2+fine*.45+.25*hair);
    float rays=noise(dir*63.5+t*.48);
    float3 secondary=lerp(hue,float3(.99,.86,.5),smoothstep(.49,.9,f));
    secondary=lerp(secondary,float3(.2,.59,1),smoothstep(.21,.65,spin.y-spin.x*.57));
    float raysOut=(.057+max(0,rays-.41)*.91)*burst;
    float intensity=(1.08*pressure+1.57*burst)*streams+raysOut;
    float fade=exp(-r*(1.91-pressure*.66))*smoothstep(.035,.177,r);
    return secondary*intensity*fade;
}

// Each landscape is lit by a single local source. Coordinates follow the moving
// subject in sprite units, including while the camera eases back to the sect.
float3 quietSky(float3 bg,float2 v,float2 uv,float3 hue,float t,float power)
{
    float tier=_Crest.w;
    float age=_Crest.y;
    float3 gold=float3(1,.79,.38);
    float3 ice=float3(.52,.94,1);
    float3 rose=float3(1,.46,.72);
    float up=smoothstep(0,.86,_Crest.x);
    float arrive=smoothstep(-1.67,.04,age);
    float open=arrive*(1-_Focus.z);
    float bloom=smoothstep(-.14,.26,age)*(1-smoothstep(.32,1.47,age));
    float2 p=v*166/max(.01,_Hero.z);
    float r=length(p);
    float3 sky=bg*(1-.10*up+.06*bloom);
    float3 light=hue*exp(-r*.006)*(.055+.11*open+.12*bloom);
    // Warm grazing light through the pines, pools of reflected blue under the pillars.
    if(tier==1)
    {
        float u=p.x+.62*p.y;
        float shaft=noise(float2(u*.008+t*.13,t*.12));
        float fine=noise(float2(u*.061-t*.09,t*.17));
        float edge=exp(-abs(u+67)*.0038)*smoothstep(-162,180,p.y);
        light+=lerp(hue,gold,.49)*edge*up*(.068+shaft*shaft*(.27+.22*fine));
    }
    else if(tier==2)
    {
        float ripples=length(p*float2(1,4.3));
        float y=abs(frac((ripples-t*59)*.012)-.5);
        float glint=noise(p*float2(.017,.124)+t*.18);
        light+=ice*up*exp(-ripples*.0037)*(.12+exp(-y*24)*glint*.72);
        float columns=abs(frac((abs(p.x)-142)/84+.5)-.5);
        light+=ice*open*exp(-columns*9-abs(p.y)*.008)*(.38*step(109,abs(p.x))*step(abs(p.x),336));
    }
    else if(tier==3)
    {
        float2 q=p/max(2,r);
        float flow=noise(q*3.4+r*.018-t*.64);
        float ember=exp(-abs(r-84-17*flow)*.075);
        light+=lerp(float3(1,.28,.04),gold,flow)*open*(.42*ember+.34*exp(-r*.009));
    }
    else if(tier==4)
    {
        float2 q=p*float2(.63,1.4);
        float dusk=mist(q*.006+float2(-.12*t,.05*t));
        light+=lerp(float3(.35,.36,1),rose,dusk)*open*exp(-length(q)*.005)*(.14+.68*dusk);
        light+=gold*bloom*exp(-abs(r-97)*.1)*.22;
    }
    else if(tier==6)
    {
        // A slit in the painted sky opens onto a second, slower star field.
        float u=smoothstep(.07,2.96,_Crest.x)*(1-_Focus.z);
        float2 q=p;
        q.x-=p.y*.23+15*sin(p.y*.018+t*.58);
        float2 lens=q/float2(10+198*u,261);
        float rim=abs(lens.x)+lens.y*lens.y;
        if(rim<1.48)
        {
            float2 deep=q*.009+float2(-.11*t,.04*t);
            float dust=mist(deep);
            float cloud=mist(deep*2.41+dust*2.8);
            float3 space=float3(.014,.014,.086)+float3(.18,.09,.43)*dust*dust;
            space+=lerp(float3(.21,.32,.88),rose,cloud)*pow(saturate(cloud*1.27),4)*dust;
            float2 cell=q*.057+float2(.27*t,0);
            float star=hash(floor(cell));
            float twinkle=.64+.36*sin(t*2.26+star*917);
            space+=ice*step(.78,star)*twinkle*(1-smoothstep(.022,.119,length(frac(cell)-.5)));
            float lip=rim+.089*(dust-.53)+.023*(cloud-.52);
            sky=lerp(sky,space,u*(1-smoothstep(.95,1.01,lip)));
            light+=u*(hue*exp(-abs(lip-1)*8)*.38+ice*exp(-abs(lip-1)*73)*(.43+cloud));
        }
    }
    else if(tier==7)
    {
        float w=1.19*t-.003*r;
        float split=dot(p,float2(cos(w),-sin(w)));
        float3 side=lerp(float3(.13,.58,1),float3(1,.23,.07),smoothstep(-45,45,split));
        float wave=exp(-abs(r-172)*.017);
        light+=side*up*(1-_Focus.z)*(.29*wave+.16*exp(-r*.0035));
    }
    else if(tier==8)
    {
        float column=noise(float2(.019*p.x,t*.24));
        float height=p.y+.49*abs(p.x);
        float haze=smoothstep(-156,102,height)*exp(-abs(height-177)*.008);
        light+=lerp(hue,gold,.61)*haze*up*(1-_Focus.z)*(.07+.37*column*column);
        light+=gold*open*exp(-abs(p.x)*.083-abs(p.y-220)*.012)*.5;
    }
    else if(tier==9)
    {
        // As the lintel rises, open the air between its pillars from the centre out.
        float u=smoothstep(-.92,.84,age)*(1-_Focus.z);
        float width=218*u;
        float arch=smoothstep(-190,-81,p.y)*(1-smoothstep(41,122,p.y));
        float edge=abs(p.x)-width;
        float cloud=mist(p*float2(.008,.024)+float2(t*.16,0));
        float3 dawn=lerp(ice,float3(1,.88,.56),smoothstep(-108,32,p.y));
        float3 skyway=lerp(dawn,float3(.98,.98,.95),cloud)*(.62+.41*cloud);
        sky=lerp(sky,skyway,u*arch*(1-smoothstep(-16,9,edge)));
        light+=gold*exp(-abs(edge)*.071)*arch*u*.69;
        light+=ice*exp(-abs(p.y+172)*.016-abs(p.x)*.002)*cloud*open*.54;
    }
    float label=(1-smoothstep(.035,.24,uv.y))*(1-smoothstep(.12,.35,abs(uv.x-.5)));
    light+=lerp(hue,gold,.52)*bloom*exp(-r*.014)*(.23+.22*power);
    float dither=hash(floor(uv*_ScreenParams.xy));
    return (sky+floor((1-exp(-light))*63+dither)/63)*(1-.63*label*smoothstep(.12,.68,age));
}

float3 breakthrough(float3 bg,float2 v,float2 ground,float2 ring,float2 wave,
                    float2 uv,float3 hue,float t,float power)
{
    if (_Crest.w!=5) return quietSky(bg,v,uv,hue,t,power);
    // Hóa Thần still has its old full-scale fallback if Mirror Heaven is unavailable.
    float time=_Crest.x;
    float age=_Crest.y;
    float charge=smoothstep(-1.56,-.14,age)*(1-smoothstep(-.08,.15,age));
    float burst=smoothstep(-.046,.058,age)*(1-smoothstep(.09,1.53,age));
    float reveal=smoothstep(-.08,.35,age);
    float afterglow=reveal*(1-smoothstep(.67,2.91,age));
    float stream=1-smoothstep(.33,2.16,time);
    float strength=.54+.64*power;
    float r=length(v);
    float2 dir=v/max(r,.007);
    float3 ivory=float3(1,.92,.72);
    float3 silver=lerp(hue,ivory,.51);
    float3 sky=bg*(1-.4*charge-.29*stream);
    // A flash runs along the mountains before the dust reaches the observers.
    sky+=bg*(wave.x*.73+ring.x+.4*afterglow);
    float3 light=0;
    if (stream>0)
    {
        float reach=.17+.89*smoothstep(.05,.93,time+.56);
        light+=heavenStream(ground,t,hue,power,reach)*stream;
        float2 plane=float2(ground.x,ground.y*3.2);
        float radius=length(plane);
        float2 ray=plane/max(.007,radius);
        float ripples=noise(ray*29+radius*1.7-t);
        float breath=exp(-abs(ground.y-.019)*10);
        light+=hue*(.27+.72*ripples*ripples)*breath*stream;
        light+=silver*wave.y*(.5+ripples);
    }
    if(time>=0)
    {
        float spin=max(charge,stream*.82);
        light+=starWind(v,t,hue,spin,age);
        // A heavy shadow for the instant just before ignition.
        float silence=smoothstep(-.39,-.135,age)*(1-smoothstep(-.077,0,age));
        light*=1-silence*.69;
        sky*=1-silence*.42;
        float spoke=noise(dir*51+t*.24);
        float strands=.27+.73*spoke;
        light+=ring.y*silver*(.26+.65*strands);
        light+=hue*(.58*afterglow+.35*burst)*exp(-r*3.55);
        light+=silver*(.76+spoke)*burst*exp(-abs(v.y)*129-abs(v.x)*2.07);
        light+=ivory*(1.41*burst+.64*charge)*exp(-r*12);
        {
            // Keep the backlight and the second blast attached to the spirit's face.
            float body=_Focus.z;
            float sun=body*(.57+.43*reveal);
            float2 halo=shockFront(v,age-1.07);
            float2 ray=dir*36.01+t*.17;
            float shaft=.48*noise(ray*.35)+.31*noise(ray)+.21*noise(ray*2.7);
            float3 gold=float3(1,.65,.23);
            float3 rim=lerp(hue,gold,smoothstep(.3,.65,shaft));
            light+=rim*(.3+shaft*shaft*1.46)*exp(-abs(r-.216)*6.5)*sun;
            light+=ivory*sun*(.28+.68*spoke)*exp(-abs(r-.316)*58);
            light+=hue*sun*halo.y*(.42+spoke);
            float tide=exp(-abs(age-1.29)*2.44);
            light+=heavenStream(float2(ground.x,ground.y*.7),t*.84,hue,power,1.4)*body*(.35+tide);
            light+=starWind(v,t*.73,hue,.46,age-1.07)*body*.81;
        }
    }
    // Preserve coloured highlights through the flash, with pixel steps along the fine filaments.
    float3 energy=max(0,light*strength);
    float caption=(1-smoothstep(.04,.25,uv.y))*(1-smoothstep(.12,.35,abs(uv.x-.5)));
    return (sky+floor((1-exp(-energy*1.19))*39+.5)/39)*(1-.62*caption*smoothstep(.12,.66,age));
}
