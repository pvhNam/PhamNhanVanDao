// SectTerrain.png is laid out on a 24 px/m grid in the camera plane.
// Wrap inside each tile, not across its neighbours in the atlas.
half3 SurfaceTile(float2 plan, float2 quadrant)
{
    float2 p = floor(plan * float2(24,12));
    float2 uv = (frac(p/512.0) + quadrant)*.5 + .5/1024.0;
    return SAMPLE_TEXTURE2D_LOD(_SectTerrain,sampler_point_clamp,uv,0).rgb;
}

float RoadHalfWidth(float shelf)
{
    return shelf < 1.6 ? 3.6 : shelf < 5.2 ? 4.2 : 4.6;
}

half3 Paving(float2 plan, float shelf)
{
    if (shelf > 10.0) return SurfaceTile(plan, float2(0,1));
    return SurfaceTile(plan,float2(1,0));
}

// Work in projected coordinates so every riser follows the original 20 cm
// rise and 34 cm run. The depth pass and walkable surface remain untouched.
bool StairStone(float2 pos, out half3 stone)
{
    stone = 0;
    // The two lateral bridges use the same ten horizontal treads, mirrored
    // about the hall. Project the bridge deck independently of the stream.
    float run = abs(pos.x)-27;
    if (run>=0 && run<4.5)
    {
        float n = run/.45;
        float top = 11.6 + .2*(1+floor(n));
        float depth = pos.y - (18 + .8660254*top);
        if (abs(depth)>.8) return false;
        float u = floor(frac(n)*11);
        float v = floor((depth+.8)*24);
        float f = u==0 ? .54 : u==1 ? 1.14 : u==10 ? .74 : 1;
        if (v==0 || v==19 || v==38) f*=.72;
        stone = half3(.50,.53,.51)*f*(.90+.1*Hash(float2(floor(n),floor(v/19))));
        return true;
    }
    // BACK_STAIR starts behind the northern gate. Use the same stone
    // courses as the main stairs, offset to the pass beside the hall.
    bool rear = pos.y >= 71.3*.5 + 11.6*.8660254 && abs(pos.x-20)<1.5;
    if (rear) pos.x -= 20;
    if (abs(pos.x) > 4.5) return false;
    // Top Y in plan, starting height, number of steps and clear width.
    float4 row = rear ? float4(71.3+.34*26,11.6,26,3) :
                 pos.y < -10 ? float4(-36,0,16,7) :
                 pos.y < 6 ? float4(-8,3.2,20,7) :
                 pos.y < 22 ? float4(16,7.2,22,8) : float4(44,11.6,13,9);
    float foot = (row.x-.34*row.z)*.5 + row.y*.8660254;
    float stair = (pos.y-foot)/(.17+.2*.8660254);
    if (stair<0 || stair>=row.z || abs(pos.x)>=row.w*.5) return false;
    float stripIndex = floor(frac(stair)*9);
    float across = (pos.x+row.w*.5) * 24 + 16 * (fmod(floor(stair),2.0));
    float block = floor(across/32);
    half t = .94 + .09 * Hash(float2(block,floor(stair)));
    if (stripIndex==0 || stripIndex==5) t*=.67;
    else if (stripIndex<5) t*=.77;
    else if (stripIndex==6) t*=1.16;
    if (frac(across/32)<.036) t*=.72;
    stone = t*lerp(half3(.35,.40,.43),half3(.53,.54,.49),step(10.0,row.y));
    return true;
}

// Stone courses facing the camera, measured in the same grid as the stair caps.
half3 DressedStone(float2 pixel, float light)
{
    float row=floor(pixel.y/7);
    float x=pixel.x+8*fmod(row,2);
    float2 q=floor(frac(float2(x/16,pixel.y/7))*float2(16,7)+.01);
    float value=q.x==0 || q.y==6 ? .46 : q.y==0 ? 1.28 : q.y==5 ? .76 : 1;
    half3 stone=half3(.235,.294,.373);
    return stone*value*light*(.92+.14*Hash(float2(floor(x/16),row)));
}

// Draw projecting stonework before the river. The two high stair bridges
// have ten treads and a solid apron down to Z=10.5. Their banks and pebbles
// are lower and must never punch through the deck, including during fades.
bool ElevatedStone(float2 p, out half3 stone)
{
    stone=0;
    if (p.y>=71.3*.5 + 11.6*.8660254 && abs(p.x-20)<1.5)
        return StairStone(p,stone);
    float x=abs(p.x);
    if (x>=27 && x<=31.5 && p.y>25.9 && p.y<31)
    {
        float u=x-27;
        float top=18+.8660254*(11.6+.2*(1+min(9,floor(u/.45))));
        float edge=top-.8;
        if (p.y>=edge && p.y<=top+.8)
            return StairStone(p,stone);
        if (p.y<edge && p.y>=16.925+.8660254*10.5)
        {
            float2 q=floor(float2(u,p.y-16.925-.8660254*10.5)*24);
            float lip=floor((edge-p.y)*24);
            stone=DressedStone(q, .76-.24*saturate((lip-8)/38));
            if (q.y<5) stone=half3(.10,.14,.20)*(q.y==4 ? 2.1 : q.y==0 ? .38 : 1);
            if (lip<6) stone=half3(.20,.29,.36)*(lip==0 ? 2.5 : lip==5 ? .4 : 1);
            if (q.x<5 || q.x>102) stone*=.66;
            return true;
        }
    }
    // The hall has chamfered corners. Continue the blue granite string
    // courses around the side returns and stop flush with the top landing.
    if (x<17 && x>=4.5 && p.y>31.9 && p.y<35)
    {
        float front=22+.5*max(0,x-15.8);
        float h=front+.8660254*14.2-p.y;
        if (h>=0 && h<=2.6*.8660254)
        {
            float2 q=floor(float2(x*24,h*24));
            stone=DressedStone(q,p.x>15.8 ? .58 : .91);
            if(q.y<4 || q.y>=50) stone*=q.y==0 || q.y==50 ? 1.31 : .74;
            return true;
        }
    }
    // Octagonal island in the study pond. Project the 32 cm podium and
    // its bevel separately so the planks meet the paving at the west lip.
    float2 island=p-float2(27,-11.4+.8660254*3.52);
    float2 a=abs(island);
    if (a.x<1.6 && a.y<1.15)
    {
        float dy=.8-.5*max(0,a.x-.8);
        if (island.y>dy || island.y< -dy-.28) return false;
        float rim=floor(24*min(1.6-a.x,dy-a.y));
        stone=Paving(float2(island.x,2*island.y),3.2);
        if (rim<0) stone=DressedStone(floor(island*24),.72);
        else if (rim<=2) stone*=rim==0 ? .56 : rim==1 ? 1.33 : .73;
        return true;
    }
    return false;
}

// Camera-space edges of the original TIERS in tong_mon_layout.py. A point
// is either on a terrace or between two tiers, on the vertical face. This
// also recovers the ground behind a tree, where the depth belongs to leaves.
void Tier(float2 p, float front, float level, float steps, inout float ground,
          inout float3 cliff)
{
    float bottom = .5*front + ground*.8660254;
    float top = .5*front + level*.8660254;
    if (p.y >= top) ground = level;
    else if (p.y>=bottom && abs(p.x)>steps)
        cliff = float3((top-p.y)/(top-bottom),level,top-bottom);
}

float TerrainProfile(float2 pos, out float3 cliff)
{
    float x=abs(pos.x);
    float level=0;
    cliff=0;
    if (x<=64) Tier(pos,-36+max(0,x-54),3.2,3.5,level,cliff);
    if (x<=62) Tier(pos,x<=50 ? -8+max(0,x-40) : 18+.5*(x-50),7.2,3.5,level,cliff);
    if (x<=27) Tier(pos,16+max(0,x-22),11.6,4,level,cliff);
    if (x>=31.5 && x<=60) Tier(pos,25+max(0,abs(x-46)-11),13.6,0,level,cliff);
    if (x<17 && pos.y>34.29+.5*max(0,x-15.8) && pos.y<42.3-.5*max(0,x-15.8)) level=14.2;
    return level;
}

half3 MountainFace(float2 screen, float3 cliff, half3 ambient)
{
    // Keep the same stone scale along all ridges. Quantise to the same
    // 24 px/m grid as the pavement and anchor the moss to the rim.
    float u=floor(screen.x*24) + floor(cliff.y*137);
    float v=floor(cliff.x * floor(cliff.z*24)) / floor(cliff.z*24);
    float2 uv=(float2(frac(u/1024)*1024,127-floor(v*128))+.5)/float2(1024,128);
    half3 stone=SAMPLE_TEXTURE2D_LOD(_CliffSheet,sampler_point_clamp,uv,0).rgb;
    half shade=.52+.48*smoothstep(.009,.091,ambient.g);
    return stone * shade * (1-.16*cliff.x);
}

// Narrow side faces are visible because the Blender cliffs flare out at
// their feet. The main horizontal courses end at these plan coordinates.
bool SideRock(float2 p, float z, bool revealed)
{
    float x=abs(p.x), y=p.y;
    if (x<26.97) return false;
    // Include the 55 cm cheeks on either side of the deck, down to the
    // underside at z=10.5. Mirror the same profile across the stream.
    const float bridgeFoot = (36-1.6-.55)*.5 + 10.5*.8660254;
    if (x<=31.5 && y>=bridgeFoot-.01 && y<=19.075+.8660254*(11.8+(x-27)*2/4.5)) return false;
    bool onSide =
        (x>=27 && x<27.75 && y>16.69 && y<46.3) ||
        (x>=30.62 && x<31.5 && y>20.48 && y<49.25) ||
        (x>=60 && x<60.92 && y>20.23 && y<49.25) ||
        (x>=50 && x<50.71 && y>3.77 && y<15.24) ||
        (x>=62 && x<62.72 && y>14.77 && y<45.24) ||
        (x>=64 && x<64.74 && y>-13 && y<17.77);
    if (!onSide) return false;
    if (revealed) return true;
    // Leave the flat ground on the banks, and the bridge approach, exposed.
    return min(min(abs(z-3.2),abs(z-7.2)),abs(z))>.12;
}

float ForestEdge(float2 p)
{
    float x=abs(p.x);
    float y=p.y;
    float north = x<27 ? 45.74 : (x<31.5 ? 42 : (x<60 ? 47.8 : 43));
    float west=x-(64+clamp((-11-y)*2.56,0,14));
    float d=max(max(west,y-north),min(x-62,y-17.77));
    if (abs(d)>1.6) return saturate(d);
    float2 grid=floor(p*24)/24;
    return smoothstep(-.72,.72,d+.92*(Noise(grid*1.55)-.5)+.34*(Noise(grid*6)-.5));
}

half3 ForestRock(float2 p, half3 ambient, bool side, float weight, float shelf)
{
    // The steep outer mountain relief is continuous with the shaded floor
    // under the forest. Use a fixed world grid, also when a crown fades.
    float2 pixel=floor(p*24);
    float u=frac((pixel.x+.5)/1024);
    float slope=sin(pixel.x*.031)*4 + sin(pixel.x*.008)*11;
    float v=frac((pixel.y + floor(slope) + .5)/108);
    half3 rock=SAMPLE_TEXTURE2D_LOD(_CliffSheet,sampler_point_clamp,float2(u,.11+v*.71),0).rgb;
    if (side) return rock*(.51+.36*smoothstep(.013,.14,ambient.g));
    half3 floorColor=SurfaceTile(float2(p.x,p.y*2),float2(0,0));
    half forest=smoothstep(.0,.036,ambient.g-.5*(ambient.b+ambient.r));
    if (ambient.g<.009) forest=.78;
    half3 base=lerp(rock*half3(.75,.89,.94),floorColor*half3(.62,.79,.8),forest);
    half3 shaded=base*(.35+.54*smoothstep(.003,.17,ambient.g));
    if(weight>=1) return shaded;
    half3 verge=SurfaceTile(float2(p.x,p.y*2-1.7320508*shelf),float2(0,0));
    return lerp(verge*(.36+.64*smoothstep(.011,.085,ambient.g)),shaded,weight);
}

bool BambooGarden(float2 p)
{
    if (p.x<36 || p.x>57) return false;
    return (abs(p.x-54.5)<2.43 && p.y>27.55 && p.y<34.6) ||
           ((abs(p.x-38.5)<2.52 || abs(p.x-53)<2.64) && p.y>36.18 && p.y<44.35);
}

// Plan boundaries for the stone courtyards exposed behind the old columns,
// walls and furnishings. A shadow changes tone, never the paving material.
bool StonePatio(float2 at, float level)
{
    float x=at.x, y=at.y, a=abs(x);
    if (level>14) return true;
    if (level>13) return a>=36 && a<=55 && y>=30 && y<=52;
    if (level>11) return a<=25.5 && y>=16.4+max(0,a-21)*(4.6/4.5) && y<=42;
    if (level>7)
        return (x>=-25 && x<=-8 && y>=-5 && y<=9 && abs(x+16.5)+abs(y-2)<=14.5)
            || (x>=8.5 && x<=22 && y>=-5 && y<=9)
            || (x>=-47.5 && x<=-29 && y>=3.3 && y<=17)
            || (x>=34 && x<=48.5 && y>=6 && y<=21);
    return level>3 && y>=-33 && y<=-11.5 &&
        ((x>=9.5 && x<=33) || (a>=40.5 && a<=61.5 && a-y<=86.2));
}

// Restrict replacement to exposed ground. Stone patios lie 4 cm above
// each terrace in tong_mon_layout.py. The dais, fish ponds and crops have
// their own depths, so colour alone must not classify them as grass.
half3 TerraceGround(float2 screen, float2 plan, float level, float surfaceZ, half3 source,
                    half3 ambient, float3 motion, bool background)
{
    half3 stairs;
    if (StairStone(screen,stairs)) return stairs;
    float delta = surfaceZ-level;
    bool pixelMap=_FullPixelMap>.5;
    if (!pixelMap && background && abs(screen.x)>4.5 && screen.y>=32.0 && screen.y<34.29 && abs(screen.x)<17)
        return source; // Hall plinth is dressed masonry.
    if (!pixelMap && !background && max(motion.r,motion.g)>.05) return source;
    half3 sampleColor = background ? ambient : source;
    bool grass = sampleColor.g > sampleColor.r*1.035 && sampleColor.g > sampleColor.b*1.08;
    bool atGrade = abs(delta)<.019;
    bool terrace = level>14;
    bool stone = abs(delta-.04)<.012 || (terrace && atGrade);
    bool plaza = abs(level-11.6)<.01;
    // Use the exact chamfered perimeter, even behind the old wooden targets.
    float2 arenaEdge = float2(12.75,7.25) - abs(plan - float2(-22.25,-25.75));
    bool outer = abs(level-3.2)<.01;
    bool arena = outer && min(arenaEdge.x,arenaEdge.y)>=0 && arenaEdge.x+arenaEdge.y>=1.5;
    float2 centre = plaza ? float2(0,29) : float2(-22,-25.5);
    float2 disc = (plan-centre)/(plaza ? 8.22 : 6.32);
    if ((plaza || arena) && dot(disc,disc)<1.0 && (background || abs(delta)<.18))
    {
        float2 uv = float2(.75,.875) + disc*float2(.249,.1245);
        return SAMPLE_TEXTURE2D_LOD(_SectTerrain,sampler_point_clamp,uv,0).rgb;
    }
    bool lawn = grass || (!background && motion.b>.01 && delta<.22 && !stone);
    // Continue the stone course over the narrow grass strip between the
    // stairhead (16.0) and the first plaza stones (16.4).
    bool landing = plaza && abs(plan.x)<=4 && plan.y>=15.97 && plan.y<16.58;
    bool flush = background || (delta>-.02 && delta<.23);
    if (!pixelMap && outer && flush && min(arenaEdge.x,arenaEdge.y)>-.22 && !arena && lawn)
        return SurfaceTile(plan,float2(0,0));
    if (arena && (pixelMap || flush))
    {
        float2 uv = float2(.5,.5) + frac(plan*float2(24.0/512.0,12.0/256.0))*float2(.5,.25);
        // A tamped earth border separates the sand from the lawn.
        float rim = min(min(arenaEdge.x,arenaEdge.y),.7071*(arenaEdge.x+arenaEdge.y-1.5));
        float shade = rim<.085 ? .62 : rim<.17 ? 1.13 : 1;
        return SAMPLE_TEXTURE2D_LOD(_SectTerrain,sampler_point_clamp,uv,0).rgb*shade;
    }
    if (background)
    {
        stone = !grass && abs(ambient.r-ambient.b)<max(.019,ambient.g*.31);
        lawn = grass && ambient.g>ambient.b*1.20;
    }
    // Blades of grass can be the same height as a paver. On the three
    // straight approaches and gate sills, use their surveyed extents instead.
    bool approach = level<10 && abs(plan.x)<RoadHalfWidth(level) &&
        (level<1.6 ? plan.y>=-72 && plan.y<=-41.39 :
         outer ? plan.y>=-36 && plan.y<=-14.75 : plan.y>=-8 && plan.y<=8.57);
    bool sill = level==0 && abs(plan.y+62)<.95 && abs(plan.x)<6.76;
    if (pixelMap)
    {
        bool path=landing || approach || sill || StonePatio(plan,level);
        half3 art=path ? Paving(plan,level) : SurfaceTile(plan,float2(0,0));
        half tone=path ? smoothstep(.025,.237,ambient.g) : smoothstep(.011,.085,ambient.g);
        return art*(landing ? 1 : .47+.53*round(tone*12)/12);
    }
    if ((stone && !lawn) || ((landing || approach || sill) && flush))
    {
        half shade = landing ? 1 : .38+.62*smoothstep(.033,.255,ambient.g);
        return Paving(plan,level)*shade;
    }
    if (!terrace && (background ? lawn : (atGrade || (lawn && delta>=-.012 && delta<.23))))
    {
        half shade = .36+.64*smoothstep(.011,.085,ambient.g);
        return SurfaceTile(plan,float2(0,0))*shade;
    }
    return source;
}
