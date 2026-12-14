// Sky used behind the same rigged characters during the flight sequence.
float skyHash(float2 p)
{
    float3 v=frac(p.xyx*.1031);
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
}
float skyNoise(float2 p)
{
    float2 g=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(skyHash(g),skyHash(g+float2(1,0)),f.x),
                lerp(skyHash(g+float2(0,1)),skyHash(g+1),f.x),f.y);
}
float cloudCloud(float2 p)
{
    float2x2 m=float2x2(1.72,1.19,-1.19,1.72);
    float f=skyNoise(p)*.51;
    p=mul(m,p);f+=skyNoise(p)*.26;
    p=mul(m,p);f+=skyNoise(p)*.14;
    p=mul(m,p);f+=skyNoise(p)*.072;
    return f+skyNoise(mul(m,p))*.034;
}
float filament(float d) { return 1/(1+d*d); }
float3 empyrean(float2 p, float t)
{
    float2 v=p-float2(0,191);
    v.y*=3.36;
    float r=length(v), a=atan2(v.y,v.x+.0001)+t*.28;
    float2 swirl=float2(cos(a+r*.003),sin(a+r*.003))*r;
    float n=cloudCloud(swirl*.004+t*.15);
    float vapor=cloudCloud(p*float2(.006,.014)+float2(t*.16,0)+n);
    float shafts=skyNoise(float2((p.x/(680-p.y))*54,t*.44));
    float3 c=lerp(float3(.004,.017,.051),float3(.076,.27,.32),n);
    c+=float3(.13,.23,.18)*shafts*shafts;
    float fog=smoothstep(.04,.33,vapor*.58-.23-p.y*.0018);
    float peaks=cloudCloud(float2(p.x*.007,1.72));
    c=lerp(c,float3(.012,.08,.103),smoothstep(-4,3,peaks*303-300-p.y)*.84);
    c=lerp(c,float3(.73,.86,.78),fog*.91);
    c+=float3(.58,.49,.28)*smoothstep(.68,1,n)*2;
    float radius=310+sin(t*1.6)*9;
    float band=r-radius;
    float seals=filament(band*.4)+filament((band+12)*.74)+filament((band+60)*.53);
    float rune=abs(frac(a*10.1859)-.5);
    seals+=smoothstep(.15,.08,rune)*smoothstep(16,10,abs(band+35));
    seals+=filament((r-168-42*cos(8*a))*.38)+filament((r-151+46*cos(8*a))*.54);
    seals+=filament((r-72)*.48);
    float bolts=pow(saturate(cos(a*20)),20)*smoothstep(245,120,r);
    c+=float3(1,.76,.22)*(seals+filament(band*.024)*.44+bolts*.72);
    c+=float3(.89,.71,.23)*filament(p.x*.011)*(.5+n);
    float2 cell=float2(p.x*.115,p.y*.042+t*3.1);
    float sparkle=skyHash(floor(cell));
    c+=smoothstep(.94,.99,sparkle)*filament((frac(cell.x)-.5)*15)*sin(3.14159*frac(cell.y))*float3(.99,.81,.32);
    return c;
}

