// Shared 24 px/m grid with the shoreline, grass, paving and upright art.
// Keep the same sampling origin on every baked tile and while the camera moves.
half4 VillageTexel(float2 xy)
{
    float2 uv = (xy+.5)*_VillageSheet_TexelSize.xy;
    return SAMPLE_TEXTURE2D_LOD(_VillageSheet,sampler_point_clamp,float2(uv.x,1-uv.y),0);
}

// Cell extents match porch() in Tools/SectVillage.mjs. Test the bottom
// edge of each individual row so short steps cannot bleed into the next one.
half4 Doorstone(float2 p,float4 data)
{
    if (data.z<=0) return 0;
    float2 q=floor((p-data.xy)*float2(1,-1)*data.w)+float2(0,2);
    float2 extent=data.z==448 ? float2(270,50) : data.z==500 ? float2(82,21) :
                  data.z==522 ? float2(72,29) : data.z==555 ? float2(138,18) :
                  data.z==578 ? float2(136,22) : float2(142,26);
    if (q.y<0 || q.y>=extent.y || abs(q.x+.5)>extent.x) return 0;
    return VillageTexel(float2(720,data.z)+q);
}

bool PenAt(float2 p)
{
    return (p.x>44.25 && p.x<52.75 && p.y>-30 && p.y<-25.75) ||
           (p.x>-66.75 && p.x<-62.25 && p.y>-25 && p.y<-20);
}

// Fine strokes of the original study bamboo extend beyond the ID mask.
bool StudyGarden(float2 p)
{
    float2 d=p.y>25 ? p-float2(-44,35.31) : p.y>0 ?
        p-float2(40.5,14.86) : (p-float2(15,-11.41))/.885;
    return abs(abs(d.x)-3.25)<1.04 && d.y>.04 && d.y<5.0;
}

// Top row: garden surrounding the koi pond, greens, flowering herbs.
// Bottom row: radishes, golden rice, jade greens. Sample through the
// entire old bank and protruding crop heads, even where the bed is empty.
bool VillageGround(float2 p, out float2 atlas)
{
    atlas=0;
    if(p.y< -30.75 || p.y> -23.8) return false;
    float3 plot;
    if(p.x< -43) plot=float3(-50,-55.5,0);
    else if(p.x< -28) plot=float3(-35.5,-55.5,1);
    else if(p.x< -16) plot=float3(-22,-55.5,2);
    else if(p.x<0) plot=float3(-11,-54.5,3);
    else if(p.x<32) plot=float3(24,-55.5,4);
    else plot=float3(38.5,-56.25,5);
    float2 offset=floor(p*24)-plot.xy*float2(24,12);
    float2 halfExtent=plot.z==3 ? float2(82,79) : plot.z==5 ? float2(142,64) :
                      plot.z==2 ? float2(130,72) : plot.z==1 ? float2(142,72) : float2(156,72);
    if(any(abs(offset+.5)>halfExtent)) return false;
    atlas=float2(160+320*fmod(plot.z,3),79+160*floor(plot.z/3))+offset*float2(1,-1);
    if (plot.z>0) atlas.y+=_GardenRows[max(0,(int)plot.z-1)];
    return true;
}

// Arrays are walkable. Draw their jade inlays on the terrace, not on a
// billboard, so the player can stand anywhere on top of the rune.
void PortalStone(float2 p, inout half3 color, inout half3 glow)
{
    float3 a=p.y< -19 ? float3(11,-55,0) :
             p.y< -3 ? float3(10,-28.5,3.2) :
             p.y< 14 ? float3(12,.5,7.2) :
             p.y< 25 ? float3(-11,21.5,11.6) :
             p.x<0 ? float3(-46,41.5,13.6) : float3(44,33,13.6);
    float2 delta=p-float2(a.x,a.y*.5+.8660254*a.z+.18);
    if(any(abs(delta)>float2(2.25,1.3))) return;
    // The array is packed at (160,448), below the six cultivated plots.
    half4 art=VillageTexel(float2(160+56,448+31)+floor(delta*24)*float2(1,-1));
    if(art.a>.1)
    {
        color=art.rgb;
        glow+=art.rgb*(1-art.a)*1.68;
    }
}
