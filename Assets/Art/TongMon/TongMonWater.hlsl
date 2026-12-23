// The shore atlas contains the projected outlines, the pebbles and lotus
// plants, and the two plank crossings. Sample it on the same grid as the
// masonry. Bands match the disjoint rectangles packed in SectWater.mjs.
half4 ShoreArt(float2 p)
{
    if (_ShoreSheet_TexelSize.z<1296) return 0;
    float2 uv;
    if (p.x>=18 && p.x<41 && p.y>=-19 && p.y<3) uv=p-float2(18,-19);
    else if (p.x>=37 && p.x<64 && p.y>=-36 && p.y<-16) uv=p-float2(37,-36)+float2(0,22);
    else if (p.x>=25 && p.x<33 && p.y>=3 && p.y<45) uv=p-float2(25,3)+float2(27,0);
    else if (p.x>=-34 && p.x<-25 && p.y>=14 && p.y<45) uv=p-float2(-34,14)+float2(35,0);
    else if (p.x>=-55 && p.x<-45 && p.y>=-30 && p.y<-24) uv=p-float2(-55,-30)+float2(44,0);
    else if (p.x>=40 && p.x<50 && p.y>=9 && p.y<15) uv=p-float2(40,9)+float2(44,6);
    else if (p.x>=-6 && p.x<6 && p.y>=41 && p.y<46) uv=p-float2(-6,41)+float2(35,32);
    else return 0;
    return SAMPLE_TEXTURE2D_LOD(_ShoreSheet,sampler_point_clamp,uv*24*_ShoreSheet_TexelSize.xy,0);
}

// Centre x, projected foot, lip and half width at the foot. The mountain
// falls enter from above the map, while the two terrace falls have a rim.
float4 Cascade(float2 s)
{
    if (s.y < -10) return float4(38.6,-18.18,-15,1.125);
    if (s.y < 20) return float4(28,-1.49,2.47,1.375);
    if (s.x < -10) return float4(-29.2,43.30,69,1.625);
    if (s.x >  10) return float4(29.2,43.93,69,1.625);
    return float4(0,47.32,69,2.25);
}

// M includes the silhouettes of the *old* crowns and roofs. Recover the
// columns behind them and join the headwaters to the bottom of the foam.
float2 WaterAt(float2 p, float2 flow, float bank, bool reveal, bool onGround)
{
    float4 f=Cascade(p);
    float high=p.y-f.y;
    float width=f.w*(1-.2*saturate(high/(f.z-f.y)));
    bool hidden=high>-.23 && p.y<f.z && abs(p.x-f.x)<width;
    if (hidden && (reveal || p.y>42)) return float2(0,high<.22 ? .5 : 1);
    if (!reveal && flow.g>.26) return flow;
    if (bank>0 && bank<.6)
    {
        // Preserve the chamfered island, even when its tower fades.
        float2 d=abs(p-float2(27,-8.35));
        bool island = d.x<1.6 && d.y<.84 && d.x+2*d.y<2.45;
        if (reveal) return float2(island ? 0 : 1,0);
        bool headwater=abs(abs(p.x)-29.2)<1.7 && p.y>42.2;
        bool labourPond=p.x<-40;
        bool inlet=abs(p.x-27)<1.55 && p.y>-7.55 && p.y<-4;
        if(headwater || ((labourPond || inlet) && onGround)) return float2(1,0);
    }
    return reveal ? 0 : flow;
}

// Separated dashes of light: each crest grows, glints and dies away at
// a different time. There is no scrolling of the baked scene or its depth.
half Crest(float2 px, float t)
{
    float2 cell=float2(25,11);
    float2 id=floor(px/cell);
    float seed=Hash(id);
    float2 mid=floor(float2(7+11*seed,2+7*frac(seed*37)));
    float2 q=abs(floor(px-id*cell)-mid);
    float wave=sin(2.3*t+seed*39);
    float span=floor(5.5*wave+1.0);
    if(q.y==0 && q.x<=span) return q.x<=1 && wave>.9 ? .72 : .29;
    if(wave>.94 && q.x==0 && q.y<=1 && seed>.69) return .68;
    return 0;
}

half3 LakeAndStream(float2 px, float bank, float t, half3 ambient)
{
    float2 s=(px+.5)/24.0;
    bool island=abs(s.x-26.5)<6.7 && abs(s.y+8.45)<2.55;
    bool still=island || (s.x<-40 || abs(s.x)<5 || (s.x>40 && s.y>0)
        || (s.x<0 && s.y<17));
    // The mill reaches run to the south-east, the narrow gorges to the south.
    float2 drift = still ? float2(.95,-.24) : s.y < -23 ? float2(4,-5) :
        s.y < -10 ? float2(8,-4.5) : float2(-.6,-5);
    float2 q=px-drift*t;
    float cloud=Noise(px*float2(.021,.058)+float2(-.13,.035)*t);
    float ripple=Noise(q*float2(.089,.32)+float2(cloud*.64,.14*sin(t)));
    float crestNoise=Noise(q*float2(.17,.44)+float2(.37*t,.24*t));
    float value=.60*cloud+.27*ripple+.13*crestNoise;
    half3 surface=value<.32 ? half3(.011,.144,.208) : value<.45 ? half3(.017,.206,.254)
        : value<.56 ? half3(.024,.257,.296) : value<.67 ? half3(.037,.30,.331) : half3(.064,.358,.374);
    // Lower the value beneath the original bridges and the overhanging trees.
    half shade=.51+.49*smoothstep(.025,.128,ambient.g);
    float wave=Crest(q,t);
    // Only the actual bank creates a light rim. Koi, bridges and the
    // silhouette of the old pavilion cannot stamp a bright outline.
    if (bank>.1 && bank<.43) surface=lerp(surface,half3(.087,.452,.39),.62);
    if (bank>.1 && bank<.32) surface=ripple>.37 ? half3(.34,.78,.62) : half3(.023,.135,.147);
    if (ripple>.714 && crestNoise>.46) surface+=half3(.066,.143,.118);
    if (!still && crestNoise>.71 && ripple>.62) wave+=.15;
    // The island casts a broken turquoise reflection between the koi.
    if(island && s.y<-9.16 && abs(s.x-27+(ripple-.5)*.76)<1.28)
    {
        surface*=.68;
        if(crestNoise>.63 && abs(s.x-27)<.83) surface+=half3(.22,.115,.027)*(.58+_TongMonSky.a);
    }
    return (surface+wave*half3(.73,.98,.84))*shade;
}

// A comb of separate streams under the lip. The darker slots stay put;
// two different speeds carry narrow highlights down the rock face.
half3 FallingWater(float2 px, float foamMask, float clock, half3 ambient)
{
    float2 s=(px+.5)/24;
    float4 f=Cascade(s);
    float h=f.z-f.y;
    float fromTop=f.z-s.y;
    float high=s.y-f.y;
    float width=f.w*(1-.2*saturate(high/h));
    float lane=(s.x-f.x)/width;
    float fall=clock*_TongMonMotion.z;
    float x=floor((s.x-f.x)*24*f.w/width);
    float y=px.y+floor(fall*24);
    float crest=Noise(float2(x*.18,y*.038));
    float groove=Noise(float2(x*.22,f.x+4));
    float run=Noise(float2(x*.47, (px.y+floor(fall*31))*.069));
    float v=.35*groove+.42*crest+.23*run;
    if (abs(lane)>.91) v-=.09;
    if (abs(lane)>.974 || fromTop<.12) v+=.25;
    if (fromTop<.35 && run>.6) v+=.14;
    v+=.11*saturate(1-high);
    half3 sheet= v<.27 ? half3(.016,.212,.312) : v<.39 ? half3(.048,.373,.492) :
        v<.52 ? half3(.146,.568,.69) : v<.64 ? half3(.351,.793,.818) :
        v<.745 ? half3(.651,.921,.907) : half3(.925,1,.977);
    // Scalloped crests well up at the foot, with cyan pockets below the foam.
    if(high<.94)
    {
        float churn=Noise(px*float2(.15,.21)+float2(fall*.54,-fall*.89));
        float spray=Noise(px*float2(.32,.43)-float2(.44,.75)*fall);
        float froth=.75*churn+.25*spray;
        float foamLine=.14+.57*froth+.07*sin(fall*4+floor(x*.28));
        if(foamMask<.70 || high<foamLine)
        {
            float bubble=froth+clamp(high*.68,-.23,.23);
            sheet=bubble<.18 ? half3(.04,.322,.427) : bubble<.35 ? half3(.13,.59,.63)
                : bubble<.5 ? half3(.377,.807,.816) : bubble<.65 ? half3(.688,.949,.905)
                : half3(.957,1,.992);
            if(abs(high-foamLine)<.064 || (high<0 && spray>.69)) sheet=half3(.91,1,.98);
        }
        else if(high<foamLine+.25 && spray>.67) sheet=1;
    }
    return sheet*(.64+.36*smoothstep(.08,.482,ambient.g));
}
