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
float3 starWind(float2 v,float t,float3 hue,float tier,float pressure,float age)
{
    float r=length(v);
    float2 dir=v/max(.006,r);
    float burst=exp(-max(age,0)*1.28)*smoothstep(-.018,.12,age);
    float motion=r*(tier==6 ? 7.4 : 3.2);
    float speed=(tier==6 ? 1 : -1)*burst;
    float twist=(tier==7 ? 2.8 : tier==6 ? -2.9 : .64);
    float axis=motion*twist+t*.16+pressure*.65+.32*noise(v*5.2+t*.23);
    float sn,cs;
    sincos(axis,sn,cs);
    float2 spin=float2(dir.x*cs-dir.y*sn,dir.y*cs+dir.x*sn);
    float phase=t*.82+age*speed*4;
    float f=noise(spin*6.7+motion*.53+phase);
    float f2=noise(spin*31+f*2.69+motion+phase);
    float hair=noise(spin*94+motion*2+f2*9+phase);
    float fine=saturate(1-abs(f2-.49)*19);
    float streams=f*f*(.34+.65*f2+fine*.45+.25*hair);
    float rays=noise(dir*63.5+t*.48);
    float3 secondary=lerp(hue,float3(.99,.86,.5),smoothstep(.49,.9,f));
    if(tier==7)secondary=lerp(float3(.11,.63,1),float3(1,.16,.07),smoothstep(-.19,.19,spin.x));
    if(tier==4 || tier==5)
        secondary=lerp(secondary,float3(.2,.59,1),smoothstep(.21,.65,spin.y-spin.x*.57));
    if(tier==6)
        secondary=lerp(float3(.31,.08,1),float3(.93,.43,.97),hair);
    float raysOut=(.057+max(0,rays-.41)*.91)*burst;
    float intensity=(1.08*pressure+1.57*burst)*streams+raysOut;
    float fade=exp(-r*(1.91-pressure*.66))*smoothstep(.035,.177,r);
    return secondary*intensity*fade;
}

float3 breakthrough(float3 bg,float2 v,float2 ground,float2 ring,float2 wave,
                    float2 uv,float3 hue,float t,float power)
{
    float tier=_Crest.w;
    float time=_Crest.x;
    float age=_Crest.y;
    float charge=smoothstep(-1.56,-.14,age)*(1-smoothstep(-.08,.15,age));
    float burst=smoothstep(-.046,.058,age)*(1-smoothstep(.09,1.53,age));
    float reveal=smoothstep(-.08,.35,age);
    float afterglow=reveal*(1-smoothstep(.67,2.91,age));
    float stream=1-smoothstep(.33,tier==5 ? 2.16 : 1.39,time);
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
        if(tier==7 || tier==6) spin=max(spin,.67*(1-reveal));
        light+=starWind(v,t,hue,tier,spin,age);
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
        if(tier==5)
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
            light+=starWind(v,t*.73,hue,5,.46,age-1.07)*body*.81;
        }
        if(tier==3)
        {
            float ray=noise(dir*19+t*.5);
            light+=float3(1,.31,.05)*(.64+.9*ray)*exp(-abs(r-.165)*20)*afterglow;
        }
        if(tier==6)
        {
            float radius=.034+charge*.19;
            sky*=.51+.49*smoothstep(radius*.21,radius*1.1,r);
            light+=hue*(.36+.6*spoke)*exp(-abs(r-radius)*92)*charge;
        }
        if(tier==8 || tier==9)
        {
            float columns=abs(ground.x)/(.97+.34*ground.y);
            float f=noise(float2(columns*27,t*.85));
            float beams=saturate((f-.38)*1.65)*smoothstep(-.17,.35,ground.y);
            light+=(tier==9?ivory:hue)*beams*afterglow*.57;
        }
    }
    // Preserve coloured highlights through the flash, with pixel steps along the fine filaments.
    float3 energy=max(0,light*strength);
    float caption=(1-smoothstep(.04,.25,uv.y))*(1-smoothstep(.12,.35,abs(uv.x-.5)));
    return (sky+floor((1-exp(-energy*1.19))*39+.5)/39)*(1-.62*caption*smoothstep(.12,.66,age));
}
