// Local rotating seal behind the side-facing caster, in arena pixels.
float2 vkRotate(float2 v, float a)
{
    float s=sin(a),c=cos(a);
    return float2(v.x*c-v.y*s,v.x*s+v.y*c);
}
float vkStroke(float d) { return filament(d*1.45)+.13*filament(d*.29); }
float2 sector(float a, float r, float count)
{
    a=(frac(a*count/6.2831853+.5)-.5)*6.2831853/count;
    return float2(sin(a),cos(a))*r;
}
float3 sealLight(float2 v, float time)
{
    float r=length(v), a=atan2(v.y,v.x+.0001);
    float2 petal=sector(a-time*.22,r,8);
    float2 glyph=sector(a+time*.29,r,24);
    float2 tick=sector(a-time*.16,r,120);
    float ring=vkStroke(r-215)+vkStroke(r-211)+vkStroke(r-173)+vkStroke(r-150)+vkStroke(r-144);
    ring+=vkStroke(r-99)+vkStroke(r-93)+vkStroke(r-49);
    ring+=vkStroke(tick.x)*smoothstep(200,204,r)*smoothstep(211,209,r);
    // Folded lotus tips, pearls and ink curls between the rotating bands.
    float d=abs(petal.x)+abs(petal.y-214)*.67;
    ring+=vkStroke(d-20)+vkStroke(d-13)+vkStroke(length(petal-float2(0,214))-4);
    float2 g=glyph-float2(0,187);
    ring+=vkStroke(length(g)-9)*smoothstep(-7,-4,g.x)+vkStroke(abs(g.x)+abs(g.y)-4);
    float2 scroll=sector(a-time*.3,r,12);
    float2 stem=float2(abs(scroll.x)-13,scroll.y-118);
    float curl=length(stem)-9-atan2(stem.y,stem.x+.001)*1.65;
    ring+=vkStroke(curl)+vkStroke(length(stem)-3);
    ring+=vkStroke(r-161)*smoothstep(.3,.7,cos(8*a+time));
    ring+=vkStroke(abs(glyph.x)-6)*smoothstep(6,3,abs(glyph.y-161));
    float inner=a+time*.57;
    ring+=vkStroke(r-67-20*cos(inner*6))+vkStroke(r-67+20*cos(inner*6));
    float2 u=vkRotate(v,-time*.64);
    ring+=vkStroke(length(float2(u.x,abs(u.y)-23))-23)*step(0,u.x*u.y);
    ring+=vkStroke(length(float2(u.x,abs(u.y)-23))-5);
    float flare=filament((r-215)*.055)+filament((r-99)*.09)+filament(r*.013);
    return float3(1,.64,.29)*ring*.57 + float3(.4,.006,.031)*flare
        +float3(.085,.004,.014)*smoothstep(225,208,r);
}
float4 _SealGeometry;
float3 myriadSeal(float2 p, float4 seal)
{
    float2 q = (p-seal.xy)*143/_SealGeometry.xy;
    float r = length(q);
    float t = seal.z;
    if (r>192) return 0;
    float2 disc=q*(215/143.0);
    float flicker=.87+.13*sin(9*t);
    float3 c=sealLight(disc,t)*flicker;
    float charge=smoothstep(4.35,5.06,t);
    float ripple=filament((r-143*frac(t*1.25))*.16);
    c+=float3(.35,.044,.006)*charge*ripple;
    return c*seal.w*.83*(1-smoothstep(162,192,r));
}
