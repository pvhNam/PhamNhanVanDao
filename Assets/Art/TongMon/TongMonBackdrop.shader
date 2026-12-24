// Nền Thanh Huyền Tông: một ô ảnh render từ Blender (Tools/Blender/tong_mon.py) trên một tấm phẳng.
// Mỗi điểm ảnh ghi lại độ sâu thật của cảnh (ảnh độ sâu 16 bit), nên nhân vật và sprite đứng sau nhà, tường, cây
// bị che đúng chỗ. Mỗi điểm ảnh còn mang số hiệu vật che (ảnh O 16 bit): khi một vật che nhân vật, TongMonBackdrop
// ghi độ mờ của vật đó vào bảng _TongMonFade, cả vật mờ đi thành lớp B (cảnh phía sau khi bỏ vật che) và thôi che.
// Ban đêm: màu nhân với ánh sáng chung (DayNightCycle) cộng lớp đèn đêm.
// Mặt nạ M giữ đường bờ và thác. TongMonWater vẽ nước động trên cùng lưới pixel
// với vách núi. Chỉ lá và lúa dùng độ lệch UV, giữ nguyên số hiệu và độ sâu.
// Toạ độ thế giới: x = u, y = v của ảnh, z = độ sâu d (càng lớn càng xa camera).
Shader "PhamNhanVanDao/Tong Mon Backdrop"
{
    Properties
    {
        [MainTexture] _MainTex ("Màu (A)", 2D) = "white" {}
        _BehindTex ("Sau vật che (B)", 2D) = "white" {}
        _DepthTex ("Độ sâu 16 bit", 2D) = "white" {}
        _IdTex ("Số hiệu vật che 16 bit", 2D) = "black" {}
        _LampTex ("Đèn đêm", 2D) = "black" {}
        _MotionTex ("Mặt nạ chuyển động (M)", 2D) = "black" {}
        _SectTerrain ("Nền đá và thảm cỏ", 2D) = "gray" {}
        _CliffSheet ("Vách núi", 2D) = "gray" {}
        _ShoreSheet ("Bờ suối và hồ sen", 2D) = "black" {}
        [HideInInspector] _LastPlant ("Last foliage ID", Float) = 0
        [HideInInspector] _FullPixelMap ("Pixel surfaces", Float) = 0
        _SectRoutes ("Đường đi", 2D) = "black" {}
        _InnerDais ("Sân Nội Môn", 2D) = "black" {}
        _CrossingSheet ("Cầu đá và guồng nước", 2D) = "black" {}
        _VillageSheet ("Linh điền và vật dụng", 2D) = "black" {}
        _Area ("Vùng ô ảnh (u, v, rộng, cao)", Vector) = (0, 0, 32, 32)
        _DepthHalf ("Nửa dải độ sâu", Float) = 128
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite On
            ZTest Always
            Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Assets/SkillTrial/Resources/SkillTrial/SkillRadiance.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BehindTex);
            TEXTURE2D(_DepthTex);
            TEXTURE2D(_IdTex);
            SAMPLER(sampler_point_clamp);
            TEXTURE2D(_LampTex);
            TEXTURE2D(_MotionTex);
            TEXTURE2D(_SectTerrain);
            TEXTURE2D(_CliffSheet);
            TEXTURE2D(_ShoreSheet);
            TEXTURE2D(_SectRoutes);
            TEXTURE2D(_InnerDais);
            TEXTURE2D(_CrossingSheet);
            TEXTURE2D(_VillageSheet);
            SAMPLER(sampler_linear_clamp);
            // độ mờ của từng vật che: số hiệu n ở điểm (n mod 256, n / 256), 0 = rõ, 1 = mờ hẳn
            TEXTURE2D(_TongMonFade);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float4 _ShoreSheet_TexelSize;
                float4 _Area;
                float4 _CourtRect;
                float _DepthHalf;
                float _LastPlant;
                float _FullPixelMap;
                float _TrainingCount;
                float4 _TrainingSites[10];
                float4 _BuildingCuts[128];
                float4 _CrossingSheet_TexelSize;
                float4 _VillageSheet_TexelSize;
                float4 _Doorsteps[75];
                float _GardenRows[5];
            CBUFFER_END

            // rgb: ánh sáng chung (màu × cường độ của Global Light 2D); a: độ tối (0 ngày, 1 đêm)
            float4 _TongMonSky;
            // x: độ sáng lớp đèn đêm; y: vật che mờ tới mức này (0..1); z: 1 khi bảng độ mờ đã có
            float4 _TongMonLook;
            // x: lá đung đưa xa nhất, y: nước gợn lệch xa nhất (đơn vị màn hình), z: tốc độ thác chảy, w: 1 khi bật
            float4 _TongMonMotion;

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            float3 Motion(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MotionTex, sampler_linear_clamp, uv).rgb;
            }

            float2 Animate(float2 uv, float2 p, out float3 extra, out float foamOut)
            {
                extra = 0.0;
                foamOut = 0.0;
                float3 m = Motion(uv);
                float t = _Time.y;
                float2 offset = 0.0;

                // lá: từng cụm lệch pha, gió thổi thành đợt trôi qua bản đồ từ tây sang đông
                if (m.b > 0.01)
                {
                    float gust = 0.55 + 0.45 * sin(t * 0.55 - p.x * 0.06 + sin(t * 0.21 + p.y * 0.03) * 1.5);
                    float sway = sin(t * 1.8 + p.x * 0.45 + p.y * 0.3) * 0.7 + sin(t * 3.9 + p.x * 1.9 - p.y * 1.3) * 0.3;
                    offset += m.b * _TongMonMotion.x * gust * float2(sway, 0.3 * sin(t * 2.4 + p.x * 0.8 + p.y * 0.7));
                }

                // mặt nước: sóng nhỏ chéo nhau trôi chậm (mặt nước nằm nghiêng 30°: sóng co lại theo chiều dọc)
                float water = m.r;
                if (water > 0.01)
                {
                    float2 q = p * float2(1.0, 2.0);
                    float w1 = sin(q.x * 3.1 + q.y * 1.7 + t * 1.6);
                    float w2 = sin(-q.x * 2.3 + q.y * 2.9 + t * 1.25);
                    float w3 = sin(q.x * 7.0 - q.y * 5.0 + t * 2.7);
                    offset += water * _TongMonMotion.y * float2(w1 + 0.5 * w3, 0.5 * (w2 + 0.5 * w3));
                    float sparkle = pow(saturate((w1 + w2 + w3) / 3.0), 5.0);
                    extra += water * sparkle * 0.22;
                }

                // thác: vệt nước sáng tối trôi xuống, mép rung nhẹ; bọt chân thác sôi lên
                float sheet = saturate((m.g - 0.65) * 4.0);
                float foam = saturate(1.0 - abs(m.g - 0.5) * 5.0);
                if (sheet > 0.01)
                {
                    float fall = t * _TongMonMotion.z;
                    float n = Noise(float2(p.x * 9.0, p.y * 1.3 + fall * 1.3)) * 0.65 +
                              Noise(float2(p.x * 23.0, p.y * 3.0 + fall * 3.0)) * 0.35;
                    offset.x += sheet * 0.012 * sin(p.y * 9.0 + t * 11.0);
                    offset.y += sheet * 0.04 * (n - 0.5);
                    extra += sheet * ((n - 0.5) * 0.35 + pow(n, 4.0) * 0.45);
                }
                if (foam > 0.01)
                {
                    float boil = Noise(p * 7.0 + float2(0.0, t * 2.2)) * 0.6 + Noise(p * 15.0 - float2(t * 1.3, t * 3.1)) * 0.4;
                    offset += foam * 0.02 * float2(boil - 0.5, Noise(p * 5.0 + t) - 0.5);
                    foamOut = foam * smoothstep(0.35, 0.85, boil);
                }
                return offset * _TongMonMotion.w;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 screen : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.screen = world.xy;
                return output;
            }

            #include "TongMonTerrain.hlsl"
            #include "TongMonWater.hlsl"
            #include "TongMonVillage.hlsl"

            #include "TongMonCrossings.hlsl"

            half4 Frag(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                float encoded = SAMPLE_TEXTURE2D(_DepthTex, sampler_point_clamp, input.uv).r;
                float d = encoded * 2.0 * _DepthHalf - _DepthHalf;

                // Vật che đang mờ: hiện cảnh phía sau và không che nhân vật nữa (cả vật, không chỉ quanh nhân vật).
                float fade = 0.0;
                uint id = 0u;
                bool gateFloor = false;
                if (_TongMonLook.z > 0.5)
                {
                    id = (uint)round(SAMPLE_TEXTURE2D(_IdTex, sampler_point_clamp, input.uv).r * 65535.0);
                    // The old gate ID includes the paving under all three arches.
                    // Retain these stones as floor, even when the gateway fades.
                    gateFloor = id == 1u && _BuildingCuts[1].x != 0 && input.screen.y*.8660254 - d*.5 < .16;
                    if (gateFloor) id = 0u;
                    fade = id > 0u ? LOAD_TEXTURE2D(_TongMonFade, uint2(id & 255u, id >> 8)).r : 0.0;
                }

                bool plant = _LastPlant>0 && ((id>=30u && id<=32u) || (id>=115u && id<=(uint)_LastPlant));
                bool crossings = _CrossingSheet_TexelSize.z==1024 && _CrossingSheet_TexelSize.w==608;
                bool oldCrossing = crossings && ((id>=6u && id<=8u) || id==103u || id==104u);
                bool village = _VillageSheet_TexelSize.z==1024 && _VillageSheet_TexelSize.w==1984;
                // In the complete map, all props (including the wall cells) have
                // their own sprite silhouettes. The old colour layers supply
                // shadow intensity only. Keep floor depth beneath doorsteps.
                bool pixelMap = _FullPixelMap > .5;
                half4 tread=0;
                if (village && id>0u && id<75u)
                    tread=Doorstone(input.screen,_Doorsteps[min(id,74u)]);
                bool pen = village && id>=60000u && PenAt(input.screen);
                bool prop = pen;
                float removed = pixelMap ? (id!=0u && tread.a<.9 ? 1.0 : 0.0) :
                    (plant || oldCrossing || prop) ? 1.0 : 0.0;
                if (removed>0) fade = 0; // The new art carries the fade.
                // Erase the old eaves from A with their clean background B.
                // Leave the strip of upper windows between the two roofs.
                if (!pixelMap && id > 0u && id < 128u)
                {
                    float4 cut = _BuildingCuts[id];
                    prop = village && cut.z<0;
                    if (cut.x != 0 && input.screen.y >= cut.x &&
                        (input.screen.y >= cut.w || abs(input.screen.x-cut.y) >= cut.z))
                    {
                        removed = 1.0;
                        fade = 0.0;
                    }
                }
                // Chỉ thay cọc cũ và bóng của nó bằng mặt sân B. Vật che khác vẫn giữ độ sâu riêng.
                float clean = removed;
                // The antialiased colour of a narrow banner pole can extend a
                // texel past its integer ID. Clean just that fringe on bare ground.
                float2 axisPos = float2(abs(input.screen.x),input.screen.y);
                if (id == 0u && abs(axisPos.x - 5.7) < 1.2 && _BuildingCuts[88].y > 0)
                {
                    int pole = axisPos.y >= _BuildingCuts[94].x ? 94 :
                        axisPos.y >= _BuildingCuts[92].x ? 92 : axisPos.y >= _BuildingCuts[90].x ? 90 : 88;
                    float2 delta = axisPos - _BuildingCuts[pole].yx;
                    if (delta.y >= 0 && delta.y < 4.2 &&
                        (abs(delta.x) < .16 || (delta.y > 2.65 && delta.y < 3.9 && abs(delta.x) < .91)))
                        clean = 1;
                }
                for (int i = 0; i < (int)_TrainingCount; ++i)
                {
                    float3 site = _TrainingSites[i].xyz;
                    if (id != 0u && id != (uint)site.z) continue;
                    float2 p = input.screen - site.xy;
                    float2 edge = min(p + float2(0.5, 0.4), float2(1.2, 2.0) - p);
                    clean = max(clean, smoothstep(0.0, 0.12, min(edge.x, edge.y)));
                }

                float2 uv = input.uv;
                float3 flow = Motion(input.uv);
                float3 extra = 0.0;
                float foam = 0.0;
                if (!pixelMap && _TongMonMotion.w > 0.5)
                {
                    float3 here = flow;
                    float2 shift = Animate(input.uv, input.screen, extra, foam) / _Area.zw;
                    float3 there = Motion(input.uv + shift);
                    float keep = max(max(smoothstep(0.15, 0.5, min(here.b, there.b) / max(here.b, 0.01)),
                                         smoothstep(0.15, 0.5, there.r * step(0.01, here.r))),
                                     step(0.01, here.g) * step(0.01, there.g));
                    uv += shift * keep * (1.0 - fade);
                }
                // Giữ cạnh mái ngói và gạch sân khi phóng gần. Khi thu nhỏ, trả về UV gốc
                // để các mức mip vẫn lọc lá và vân gạch. Không thay đổi tọa độ đo độ sâu.
                float2 texel = uv * _MainTex_TexelSize.zw;
                float2 width = clamp(fwidth(texel), 0.42, 1.0);
                float2 centered = (frac(texel) - 0.5) / width;
                float2 artUV = (floor(texel) + 0.5 + clamp(centered, -0.5, 0.5)) * _MainTex_TexelSize.xy;
                half3 color = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, artUV, -0.45).rgb;

                if (tread.a>.9 && removed==0) color=tread.rgb;
                color = color * (1.0 + extra) + extra * 0.15;
                color = lerp(color, half3(0.93, 0.96, 0.97), foam * 0.55);
                half3 foreground = color;
                if (!pixelMap && (fade > 0.0 || clean > 0.0))
                {
                    half3 behind = SAMPLE_TEXTURE2D_BIAS(_BehindTex, sampler_MainTex, artUV, -0.45).rgb;
                    // B omits trees and walls too. Extend neighbouring scenery
                    // across thin finials instead of leaving strips of bare grass.
                    if (removed > 0 && !plant && !oldCrossing && !prop && id != 1u && (id < 10u || id > 13u) && (id < 85u || id > 95u))
                    {
                        const float2 offsets[] = {float2(0,.24), float2(-.15,0), float2(.15,0)};
                        [unroll] for (int k = 0; k < 3; ++k)
                        {
                            float2 probe = input.uv + offsets[k] / _Area.zw;
                            uint other = (uint)round(SAMPLE_TEXTURE2D_LOD(_IdTex,sampler_point_clamp,probe,0).r * 65535.0);
                            if (other != id && other != 0u && (other < 30u || (other > 32u && other < 115u) || other > (uint)_LastPlant))
                            {
                                behind = SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,probe,0).rgb;
                                break;
                            }
                        }
                    }
                    color = lerp(color, behind, max(clean, fade * _TongMonLook.y));
                }

                // Project onto flat terraces. Reading Y from the depth of every
                // grass blade would make the mortar wobble at path crossings.
                float z = input.screen.y * .8660254 - d * .5;
                float shelf = z<1.6 ? 0.0 : z<5.2 ? 3.2 : z<9.4 ? 7.2 : z<12.6 ? 11.6 : 13.6;
                float3 cliff;
                float under = TerrainProfile(input.screen,cliff);
                // Match the exact depth texel rather than the camera subpixel,
                // so only grass/stone transitions follow the ground mask.
                float sampleV = _Area.y + (floor(input.uv.y*_MainTex_TexelSize.w)+.5)
                    * _MainTex_TexelSize.y * _Area.w;
                float surfaceZ = sampleV*.8660254 - d*.5;
                bool reveal = removed>0 || fade>0 || clean>.5;
                if (reveal) shelf = under;
                if (abs(input.screen.x)<17 && input.screen.y>34.24 && input.screen.y<42.35
                    && (reveal || surfaceZ>14.14)) shelf=14.2;
                float2 plan = float2(input.screen.x, input.screen.y * 2.0 - shelf * 1.7320508);
                bool threshold = gateFloor || (id>=1u && id<=3u && surfaceZ-shelf<.25);
                bool farm = false;
                if (pixelMap && (id==0u || reveal || threshold))
                {
                    // The B pass still contains individual dark grass blades. Match
                    // the low-frequency shadow used by the surrounding lawn.
                    half3 ambient = reveal
                        ? SAMPLE_TEXTURE2D_LOD(_BehindTex,sampler_MainTex,input.uv,2.4).rgb
                        : SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,input.uv,2.4).rgb;
                    half3 source = fade>0 ? SAMPLE_TEXTURE2D_LOD(_BehindTex,sampler_MainTex,artUV,0).rgb : color;
                    float2 waterPixel=floor(input.screen*24);
                    float2 centre=(waterPixel+.5)/24;
                    float2 waterUV=(centre-_Area.xy)/_Area.zw;
                    half4 bank=ShoreArt(centre);
                    bool onGround=reveal || abs(surfaceZ-shelf)<.56;
                    float2 mask=SAMPLE_TEXTURE2D_LOD(_MotionTex,sampler_linear_clamp,waterUV,0).rg;
                    float2 water=WaterAt(centre,mask,bank.a,reveal,onGround);
                    float2 villageUV=0;
                    farm = village && VillageGround(centre,villageUV);
                    if (farm)
                    {
                        // The original wet-field mask and crop depth also cover
                        // the pond. Only the hand-pixeled bank encloses water.
                        water=float2(centre.x< -43 && bank.a>0 && bank.a<.6 ? 1 : 0,0);
                        onGround=true;
                        d=1.7320508*input.screen.y;
                    }
                    bool face = _LastPlant>0 && cliff.z>0 && !threshold;
                    bool side = SideRock(input.screen,surfaceZ,reveal);
                    float forest = ForestEdge(input.screen);
                    half3 ground;
                    half3 stone;
                    if (pixelMap && ElevatedStone(centre,stone))
                    {
                        ground=stone;
                    }
                    else if (bank.a>.85 && (onGround || mask.g>.26))
                    {
                        ground=bank.rgb*(.64+.36*smoothstep(.005,.117,ambient.g));
                        // Give the solid parts of leaves and planks their own
                        // depth so the koi pass beneath their pixel silhouettes.
                        if (!reveal && onGround)
                            d=min(d,1.7320508*input.screen.y-2*(shelf+.112));
                    }
                    else if (water.g>.26 || water.r>.43)
                    {
                        float clock=floor(_Time.y*16)*(_TongMonMotion.w/16);
                        if (water.g>.26) ground=FallingWater(waterPixel,water.g,clock,ambient);
                        else ground=LakeAndStream(waterPixel,bank.a,clock*(_TongMonMotion.y*40),ambient);
                    }
                    else if (farm)
                    {
                        half4 crop=VillageTexel(villageUV);
                        ground=crop.a>.5 ? crop.rgb : SurfaceTile(centre*float2(1,2),float2(0,0));
                    }
                    else if (village && all(abs(centre-float2(9.5,4.35))<float2(.76,.44)))
                        ground=Paving(plan,7.2);
                    else if (village && all(abs(centre-float2(-43,28.05))<float2(2.1,1.86)))
                        ground=plan.y>=30 ? Paving(plan,13.6) : SurfaceTile(plan,float2(0,0));
                    else if (village && all(abs(centre-float2(-13,27.5))<float2(1.23,.93)))
                        ground=Paving(plan,11.6);
                    else if (village && StudyGarden(centre))
                    {
                        float2 patio=float2(centre.x,2*centre.y-1.7320508*under);
                        bool grass=(under==13.6 && patio.y>52) || (under==7.2 && patio.y>21);
                        ground=(grass ? SurfaceTile(patio,float2(0,0)) : Paving(patio,under))
                            *(.52+.48*smoothstep(.008,.17,ambient.g));
                    }
                    else if (face) ground=MountainFace(input.screen,cliff,ambient);
                    else if (_LastPlant>0 && (side || forest>0))
                        ground=ForestRock(input.screen,ambient,side,forest,under);
                    else if (_LastPlant>0 && BambooGarden(input.screen))
                    {
                        // Original bamboo leaves are thinner than a mask texel.
                        // Restore the correct paving underneath every frond.
                        float2 garden=float2(input.screen.x,2*input.screen.y-13.6*1.7320508);
                        half3 shade=SAMPLE_TEXTURE2D_LOD(_BehindTex,sampler_MainTex,input.uv,2.4).rgb;
                        ground=garden.x<=55 && garden.y<=52 ? Paving(garden,13.6)*(.52+.48*smoothstep(.016,.22,shade.g))
                            : SurfaceTile(garden,float2(0,0))*(.44+.56*smoothstep(.01,.085,shade.g));
                    }
                    else if (threshold) ground=Paving(plan,shelf)*(.4+.6*smoothstep(.04,.26,ambient.g));
                    else ground=TerraceGround(input.screen,plan,shelf,surfaceZ,source,ambient,flow,reveal);
                    color = fade>0 ? lerp(foreground,ground,fade*_TongMonLook.y) : ground;
                }
                // SectRoads.mjs packs two stone pixels per texel. R is the
                // terrace in decimetres, G sunlight, BA the two palette indices.
                float2 roadPixel = floor(plan*float2(24,12));
                float2 routeUV = (roadPixel+.5)/float2(3840,1920)+.5;
                float4 road = SAMPLE_TEXTURE2D_LOD(_SectRoutes, sampler_point_clamp, routeUV, 0);
                // A 25 cm collision cell can leave a few cm of grass in front
                // of a doorway. Continue the last course only on exposed ground.
                if (road.r>.99 && id==0u && abs(z-shelf)<.20)
                {
                    routeUV.y -= .25/160.0;
                    road = SAMPLE_TEXTURE2D_LOD(_SectRoutes, sampler_point_clamp, routeUV, 0);
                }
                float ink = round(255 * (frac(roadPixel.x*.5)<.25 ? road.b : road.a));
                if (pixelMap && ink>0 && abs(road.r * 25.5 - shelf)<.062 && cliff.z<=0)
                {
                    half3 slab = LOAD_TEXTURE2D(_SectRoutes, int2(ink,0)).rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                        slab = SRGBToLinear(slab);
                    #endif
                    float shade = lerp(.49,1.0,smoothstep(.045,.31,road.g));
                    float onPath = id==0u || threshold ? 1.0-smoothstep(.19,.32,abs(z-shelf-.03)) : 0.0;
                    float visibility = farm ? 1 : max(max(onPath, removed), fade * _TongMonLook.y);
                    color = lerp(color, slab * shade, visibility);
                }
                float2 courtUV = (input.screen - _CourtRect.xy) * _CourtRect.zw + .5;
                if (pixelMap && all(abs(courtUV-.5)<.5))
                {
                    float4 court = SAMPLE_TEXTURE2D_LOD(_InnerDais, sampler_point_clamp, courtUV, 0);
                    // The dais and its steps fit behind the baked wall. Never
                    // replace the wall, even while it fades for the player.
                    bool courtFloor = abs(z-7.24)<.30 || clean>.5;
                    if (court.a>.1 && courtFloor)
                    {
                        // Alpha holds the elevation of each step and rail.
                        float height = 7.24 + (court.a*255.0 - 32.0)/60.0;
                        d = 1.7320508*input.screen.y - 2.0*height;
                        color = court.rgb;
                        clean = 0;
                    }
                    else if (courtFloor)
                    {
                        // The old inlaid circle sits south of the new dais. Restore
                        // just that disc to the same courses as the surrounding yard.
                        float2 oldMedallion = plan - float2(_CourtRect.x,2.1);
                        if (dot(oldMedallion,oldMedallion)<36.61)
                            color = Paving(plan,shelf);
                        float2 p = plan - float2(_CourtRect.x,3.5);
                        float2 edge = abs(p) - float2(5.83,4.4);
                        float platform = max(max(edge.x,edge.y),(edge.x+edge.y+1.52)*.7071);
                        float steps = max(abs(p.x)-1.33,abs(p.y+5.0)-.60);
                        float side = max(abs(p.x)-7.60,abs(p.y+1.25)-1.02);
                        float gap = min(min(platform,side),steps);
                        color *= .77 + .23*smoothstep(0,.34,gap);
                    }
                    else if (fade>.0)
                    {
                        float2 delta = plan - float2(_CourtRect.x,2.1);
                        if (dot(delta,delta)<36.61)
                            color = lerp(foreground,Paving(plan,shelf),fade*_TongMonLook.y);
                    }
                }
                half3 millLight = 0;
                if (village && (id==0u || removed>0)) PortalStone(input.screen,color,millLight);
                if (crossings && (id==0u || oldCrossing || plant))
                    DrawCrossings(input.screen,color,d,clean,fade,millLight);
                half3 lamps = SAMPLE_TEXTURE2D(_LampTex, sampler_linear_clamp, uv).rgb;
                // Break the island and mill lamp reflections into short ripples.
                if (pixelMap && ((abs(input.screen.x-27)<1.6 && input.screen.y<-9.16 && input.screen.y>-11.05)
                    || (crossings && ((abs(input.screen.x-49)<2 && abs(input.screen.y+22.5)<.67)
                    || (abs(input.screen.x-28)<1.35 && abs(input.screen.y-10)<.52)))))
                {
                    float2 rp=floor(input.screen*24);
                    float flicker=floor(_Time.y*12)*_TongMonMotion.w;
                    float glint=Noise(rp*float2(.14,.65)+flicker*float2(.01,.03));
                    lamps*=glint>.64 ? .8 : glint>.45 ? .32 : .06;
                }
                half3 light = _TongMonSky.rgb;
                if (_SectLightCount > 0 && _TongMonSky.a > 0)
                {
                    // Faded foreground and removed training props expose the terrace behind.
                    float surface = clean > 0 || fade > .02 ? input.screen.y * 1.7320508 - 2 * shelf : d;
                    half3 spill = SectRadiance(float3(input.screen, surface));
                    color = color * light + (color * 1.33h + .041h) * spill;
                }
                else color *= light;
                color += lamps * (_TongMonLook.x * _TongMonSky.a) * (1.0 - removed);
                color += millLight * _TongMonSky.a * (1.0 - fade * _TongMonLook.y);

                float4 clip = TransformWorldToHClip(float3(input.screen, d));
                depth = clip.z / clip.w;
                if (clean > 0.0 || fade > 0.02 || encoded > 0.9999)
                {
                    #if UNITY_REVERSED_Z
                        depth = 0.0;
                    #else
                        depth = 1.0;
                    #endif
                }
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
