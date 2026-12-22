// Nền Thanh Huyền Tông: một ô ảnh render từ Blender (Tools/Blender/tong_mon.py) trên một tấm phẳng.
// Mỗi điểm ảnh ghi lại độ sâu thật của cảnh (ảnh độ sâu 16 bit), nên nhân vật và sprite đứng sau nhà, tường, cây
// bị che đúng chỗ. Mỗi điểm ảnh còn mang số hiệu vật che (ảnh O 16 bit): khi một vật che nhân vật, TongMonBackdrop
// ghi độ mờ của vật đó vào bảng _TongMonFade, cả vật mờ đi thành lớp B (cảnh phía sau khi bỏ vật che) và thôi che.
// Ban đêm: màu nhân với ánh sáng chung (DayNightCycle) cộng lớp đèn đêm.
// Chuyển động (mặt nạ M: R mặt nước, G thác 1 / bọt chân thác 0,5, B lá): lá đung đưa theo từng đợt gió, nước gợn và
// lấp lánh, thác chảy thành vệt xuống, bọt chân thác sôi. Chỉ lệch chỗ lấy màu; độ sâu, số hiệu vẫn đọc ở chỗ cũ.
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
        _PavingSource ("Nền gạch Nội Môn (B)", 2D) = "gray" {}
        _SectRoutes ("Đường đi", 2D) = "black" {}
        _InnerDais ("Sân Nội Môn", 2D) = "black" {}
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
            #include "Assets/SkillTrial/Resources/SkillTrial/SkillRadiance.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BehindTex);
            TEXTURE2D(_DepthTex);
            TEXTURE2D(_IdTex);
            SAMPLER(sampler_point_clamp);
            TEXTURE2D(_LampTex);
            TEXTURE2D(_MotionTex);
            TEXTURE2D(_PavingSource);
            TEXTURE2D(_SectRoutes);
            TEXTURE2D(_InnerDais);
            SAMPLER(sampler_linear_clamp);
            // độ mờ của từng vật che: số hiệu n ở điểm (n mod 256, n / 256), 0 = rõ, 1 = mờ hẳn
            TEXTURE2D(_TongMonFade);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float4 _PavingSource_TexelSize;
                float4 _PavingUV;
                float4 _Area;
                float4 _CourtRect;
                float _DepthHalf;
                float _TrainingCount;
                float4 _TrainingSites[10];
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

            // Lệch chỗ lấy màu (đơn vị màn hình) và phần sáng thêm (lấp lánh, bọt) ở điểm p của màn hình.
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

            // Tile the original Inner Gate paving at its Blender coordinates.
            // Project the 4 cm stone lift once, keeping the derivatives continuous
            // across every repeat and every junction with the existing courtyards.
            half3 Paving(float2 plan, float2 dx, float2 dy)
            {
                const float2 span = float2(6.6,9.0);
                float2 ground = plan - float2(0,.04 * 1.7320508);
                float2 source = (frac(ground / span + .5) - .5) * span;
                float2 paving = _PavingUV.xy + source * _PavingUV.zw;
                float2 px = paving * _PavingSource_TexelSize.zw;
                float2 size = clamp((abs(dx)+abs(dy)) * _PavingSource_TexelSize.zw,.42,1.0);
                float2 center = (frac(px) - .5) / size;
                paving = (floor(px)+.5+clamp(center,-.5,.5)) * _PavingSource_TexelSize.xy;
                return SAMPLE_TEXTURE2D_GRAD(_PavingSource, sampler_MainTex, paving, dx*.732, dy*.732).rgb;
            }

            half4 Frag(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                float encoded = SAMPLE_TEXTURE2D(_DepthTex, sampler_point_clamp, input.uv).r;
                float d = encoded * 2.0 * _DepthHalf - _DepthHalf;

                // Vật che đang mờ: hiện cảnh phía sau và không che nhân vật nữa (cả vật, không chỉ quanh nhân vật).
                float fade = 0.0;
                uint id = 0u;
                if (_TongMonLook.z > 0.5)
                {
                    id = (uint)round(SAMPLE_TEXTURE2D(_IdTex, sampler_point_clamp, input.uv).r * 65535.0);
                    fade = id > 0u ? LOAD_TEXTURE2D(_TongMonFade, uint2(id & 255u, id >> 8)).r : 0.0;
                }

                // Chỉ thay cọc cũ và bóng của nó bằng mặt sân B. Vật che khác vẫn giữ độ sâu riêng.
                float clean = 0.0;
                for (int i = 0; i < (int)_TrainingCount; ++i)
                {
                    float3 site = _TrainingSites[i].xyz;
                    if (id != 0u && id != (uint)site.z) continue;
                    float2 p = input.screen - site.xy;
                    float2 edge = min(p + float2(0.5, 0.4), float2(1.2, 2.0) - p);
                    clean = max(clean, smoothstep(0.0, 0.12, min(edge.x, edge.y)));
                }

                // chuyển động: lấy màu lệch đi một chút; điểm lệch tới phải cùng loại (lá với lá, nước với nước), nếu
                // không bờ, nền sau sẽ bị kéo vào trong vùng lá, vùng nước; vật đang mờ thì đứng yên (cảnh sau nó không lắc)
                float2 uv = input.uv;
                float3 extra = 0.0;
                float foam = 0.0;
                if (_TongMonMotion.w > 0.5)
                {
                    float3 here = Motion(input.uv);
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
                color = color * (1.0 + extra) + extra * 0.15;
                color = lerp(color, half3(0.93, 0.96, 0.97), foam * 0.55);

                half3 foreground = color;
                if (fade > 0.0 || clean > 0.0)
                {
                    half3 behind = SAMPLE_TEXTURE2D_BIAS(_BehindTex, sampler_MainTex, artUV, -0.45).rgb;
                    color = lerp(color, behind, max(clean, fade * _TongMonLook.y));
                }

                // Project onto flat terraces. Reading Y from the depth of every
                // grass blade would make the mortar wobble at path crossings.
                float z = input.screen.y * .8660254 - d * .5;
                float shelf = z<1.6 ? 0.0 : z<5.2 ? 3.2 : z<9.4 ? 7.2 : z<12.6 ? 11.6 : 13.6;
                if (fade > 0.0)
                {
                    float v = input.screen.y;
                    shelf = v < -18.0 ? 0.0 : v < 0.0 ? 3.2 : v < 14.0 ? 7.2 :
                            abs(input.screen.x)>30.0 ? 13.6 : 11.6;
                }
                float2 plan = float2(input.screen.x, input.screen.y * 2.0 - shelf * 1.7320508);
                float2 routeUV = plan / 160.0 + .5;
                // The Outer Gate road ends at 4.20 m, inside a 25 cm terrain
                // cell. Join only its last strip of grass to the stone on each side.
                if (shelf == 3.2 && abs(plan.x) >= 4.2 && abs(plan.x) < 4.3)
                    routeUV.x = sign(plan.x) * (4.3 / 160.0) + .5;
                float4 road = SAMPLE_TEXTURE2D_LOD(_SectRoutes, sampler_point_clamp, routeUV, 0);
                // A 25 cm collision cell can leave a few cm of grass in front
                // of a doorway. Continue the last course only on exposed ground.
                if (road.r>.99 && id==0u && abs(z-shelf)<.20)
                {
                    routeUV.y -= .25/160.0;
                    road = SAMPLE_TEXTURE2D_LOD(_SectRoutes, sampler_point_clamp, routeUV, 0);
                }
                float2 pavingScale = _PavingUV.zw * float2(1.0,2.0);
                float2 dx = ddx(input.screen) * pavingScale;
                float2 dy = ddy(input.screen) * pavingScale;
                if (road.b>.5 && abs(road.r * 25.5 - shelf)<.062)
                {
                    half3 slab = Paving(plan,dx,dy);
                    float4 edge = SAMPLE_TEXTURE2D_LOD(_SectRoutes, sampler_linear_clamp, routeUV, 0);
                    // Do not blend the grass of the B pass back through the
                    // paving when a tree in front of the player fades out.
                    float shade = lerp(.42,1.0,smoothstep(.045,.31,edge.g / max(.001,edge.b)));
                    float onPath = id==0u ? 1.0 - smoothstep(.19,.32,abs(z-shelf-.03)) : 0.0;
                    float visibility = max(onPath, fade * _TongMonLook.y);
                    // Only the grass verge gets a narrow worn edge. At a join
                    // with existing paving the stone continues at full strength.
                    float verge = edge.a / max(.001,edge.b) * .44 - .08;
                    float coverage = smoothstep(-.065,.045,verge);
                    shade *= .83 + .17*smoothstep(.0,.17,verge);
                    color = lerp(color, lerp(foreground, slab * shade, visibility), coverage);
                }
                float2 courtUV = (input.screen - _CourtRect.xy) * _CourtRect.zw + .5;
                if (all(abs(courtUV-.5)<.5))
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
                            color = Paving(plan,dx,dy);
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
                            color = lerp(foreground,Paving(plan,dx,dy),fade*_TongMonLook.y);
                    }
                }
                half3 lamps = SAMPLE_TEXTURE2D(_LampTex, sampler_linear_clamp, uv).rgb;
                half3 light = _TongMonSky.rgb;
                if (_SectLightCount > 0 && _TongMonSky.a > 0)
                {
                    // Faded foreground and removed training props expose the terrace behind.
                    float surface = clean > 0 || fade > .02 ? input.screen.y * 1.7320508 - 2 * shelf : d;
                    half3 spill = SectRadiance(float3(input.screen, surface));
                    color = color * light + (color * 1.33h + .041h) * spill;
                }
                else color *= light;
                color += lamps * (_TongMonLook.x * _TongMonSky.a);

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
