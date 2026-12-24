// Tools/SectCrossings.mjs. Locations are relative to the centre of the
// walkable span or the point where the wheel axle projects onto the water.
half4 CrossingCell(float2 offset, float2 origin, float2 size)
{
    if (any(offset<0) || any(offset>=size)) return 0;
    float2 px=offset+origin+.5;
    px.y=608-px.y;
    return SAMPLE_TEXTURE2D_LOD(_CrossingSheet,sampler_point_clamp,px*_CrossingSheet_TexelSize.xy,0);
}

half4 MillFrame(float2 offset, bool village)
{
    half4 wall=village
        ? CrossingCell(offset+float2(80,128),float2(320,0),float2(224,160))
        : CrossingCell(offset+float2(112,108),float2(544,0),float2(160,160));
    // Frame 16 joins frame zero after one spoke. The smaller wheel spins
    // a little faster for the same current. Respect the scenery motion toggle.
    float tick=floor(_Time.y*(village ? 15 : 18)*_TongMonMotion.w);
    float frame=fmod(tick+(village ? 0 : 5),16);
    float2 cell=float2(128*fmod(frame,8),(village ? 160 : 384)+112*floor(frame/8));
    half4 wheel=CrossingCell(offset+float2(village ? 64 : 60,80),cell,float2(128,112));
    return wheel.a>0 ? wheel : wall;
}

void DrawCrossings(float2 screen, inout half3 color, inout float depth, inout float clean,
    inout float fade, inout half3 windowLight)
{
    bool village=screen.x>44 && screen.x<58 && screen.y>-27 && screen.y<-16;
    bool workshop=screen.x>23 && screen.x<32 && screen.y>6 && screen.y<19;
    if (!village && !workshop) return;
    float level=village ? 0 : 7.2;
    float2 p=floor(screen*24);
    float2 centre=village ? float2(54.5,-49.3) : screen.y<12 ? float2(27.75,2.5) : float2(28.6,19);
    float2 anchor=float2(centre.x,centre.y*.5+level*.8660254);
    float2 at=(p-floor(anchor*24))*float2(1,-1);
    half4 paint=CrossingCell(at+float2(80,72),float2(village ? 160 : 0,0),float2(160,112));
    uint objectId=village ? 8u : screen.y<12 ? 6u : 7u;
    if (paint.a==0)
    {
        anchor=village ? float2(48,-22.125) : float2(27.95,3.75+level*.8660254);
        paint=MillFrame((p-floor(anchor*24))*float2(1,-1),village);
        if (paint.a==0) return;
        objectId=village ? 103u : 104u;
    }
    // R8 alpha carries height in 2 cm increments. Lamps and windows use the
    // reserved last value. The deck stays slightly below the walk grid.
    bool glass=paint.a>.99;
    float height=glass ? (objectId<=8u ? .35 : .99) : (round(paint.a*255)-24)/50;
    depth=screen.y*1.7320508-2*(level+height-.035);
    clean=0;
    if (_TongMonLook.z>.5) fade=LOAD_TEXTURE2D(_TongMonFade,uint2(objectId,0)).r;
    color=lerp(paint.rgb,color,fade*_TongMonLook.y);
    if(glass) windowLight=paint.rgb*half3(.94,.68,.45);
}
