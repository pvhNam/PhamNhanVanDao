// Nền thế giới mở vẽ bằng pixel: một ô ảnh 24 điểm mỗi mét (Tools/Blender/pixel_canh.py) trên một tấm phẳng, vùng nào
// cũng dùng. Cách che nhân vật, làm mờ vật che, đèn đêm và ánh sáng chiêu thức giống nền tông môn (TongMonBackdrop.shader):
// độ sâu 16 bit của cảnh ghi vào bộ đệm sâu, số hiệu vật che tra bảng _TongMonFade, vật mờ đi thì hiện lớp B.
// Khác tông môn: ảnh lấy từng điểm, không trộn; nước, thác, bọt vẽ lại từng khung hình (TheGioiPixel.hlsl).
// Ô có lớp ánh sáng (G_, N_ của Tools/Blender/pixel_sang.py, từ khoá SUN_LIGHT) thì nắng, bóng đổ, màu cảnh đổi theo giờ
// (SunLight.hlsl, WorldSun.cs), nhạt dần về cách cũ ở mép giáp vùng chưa có; ô khác vẽ y như trước.
// Toạ độ thế giới: x = u, y = v của ảnh, z = độ sâu d (càng lớn càng xa camera).
Shader "PhamNhanVanDao/The Gioi Pixel"
{
    Properties
    {
        [MainTexture] _MainTex ("Màu (A)", 2D) = "white" {}
        _BehindTex ("Sau vật che (B)", 2D) = "white" {}
        _DepthTex ("Độ sâu 16 bit", 2D) = "white" {}
        [NoScaleOffset] _HiddenTex ("Độ sâu sau vật che 16 bit (E)", 2D) = "white" {}
        _IdTex ("Số hiệu vật che 16 bit", 2D) = "black" {}
        _LampTex ("Đèn đêm", 2D) = "black" {}
        _MotionTex ("Mã chuyển động (M)", 2D) = "black" {}
        [NoScaleOffset] _PlainTex ("Màu gốc không bóng nắng (G)", 2D) = "white" {}
        [NoScaleOffset] _FacingTex ("Hướng mặt, vật liệu (N)", 2D) = "black" {}
        _Area ("Vùng ô ảnh (u, v, rộng, cao)", Vector) = (0, 0, 32, 32)
        _DepthHalf ("Nửa dải độ sâu", Float) = 256
        [ToggleUI] _RealLamps ("Đèn thật: L_ chỉ có chỗ tự sáng", Float) = 0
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
            #pragma multi_compile_local_fragment _ SUN_LIGHT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/SkillTrial/Resources/SkillTrial/SkillRadiance.hlsl"
            #include "TheGioiPixel.hlsl"
            #if defined(SUN_LIGHT)
                #include "SunLight.hlsl"
                TEXTURE2D(_PlainTex);
                TEXTURE2D(_FacingTex);
            #endif

            TEXTURE2D(_MainTex);
            TEXTURE2D(_BehindTex);
            TEXTURE2D(_DepthTex);
            TEXTURE2D(_HiddenTex);
            TEXTURE2D(_IdTex);
            TEXTURE2D(_LampTex);
            TEXTURE2D(_MotionTex);
            SAMPLER(sampler_point_clamp);
            SAMPLER(sampler_linear_clamp);
            // độ mờ của từng vật che: số hiệu n ở điểm (n mod 256, n / 256), 0 = rõ, 1 = mờ hẳn
            TEXTURE2D(_TongMonFade);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float4 _Area;
                float _DepthHalf;
                float _RealLamps;
            CBUFFER_END

            // rgb: ánh sáng chung (màu × cường độ của Global Light 2D); a: độ tối (0 ngày, 1 đêm)
            float4 _TongMonSky;
            // x: độ sáng lớp đèn đêm; y: vật che mờ tới mức này (0..1); z: 1 khi bảng độ mờ đã có
            float4 _TongMonLook;
            // x: lá đung đưa xa nhất (đơn vị màn hình), y: nhịp gợn của nước, z: tốc độ thác chảy, w: 1 khi bật
            float4 _TongMonMotion;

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

            #if defined(SUN_LIGHT)
            // Màu của một điểm nền dưới nắng, trời lúc này. plain: màu gốc; behind: cảnh sau vật che đang mờ đi (hide phần);
            // glow: chỗ tự sáng và ánh chiêu thức; kind: mã chuyển động; facing: điểm ảnh của lớp N_.
            float3 Sunlit(float3 plain, float3 behind, float hide, float3 glow, float4 facing, int kind, float2 px,
                float d, float2 screen)
            {
                float packed = floor(facing.b * 255.0 + 0.5);
                float what = floor(packed / 64.0);
                if (kind > 0) what = kind <= 3 ? SUN_WATER : kind <= 5 ? SUN_FALLS : SUN_FIRE;
                float3 n = SunNormal(floor((facing.rg * 255.0 + 0.5) / 4.0), what);

                float2 shade = SunShade(px + 0.5);
                float3 lamp = 0.0, haze = 0.0;
                if (_RealLamps > 0.5) LampLight(px + 0.5, lamp, haze);
                float3 color = plain * (SunOn(n, what, shade.x, shade.y) + lamp * (0.4 + 0.6 * shade.y)) + SunRim(plain, px, d, what, shade.x);
                if (_MirrorOn.x > 0.5 && kind >= 1 && kind <= 3)
                {
                    float4 seen = _MirrorTex.Load(int3(int2(floor(px + 0.5 - _SunWindow.xy)), 0));
                    color = lerp(color, seen.rgb, seen.a);
                }
                // thác và bọt trắng đều, vật tự sáng (lửa, dung nham, màn kết giới) không tối đi theo trời
                if (what > 4.5 && what < 5.5) color = plain * (_SunSky.rgb * 1.05 + _SunColor.rgb * (0.62 * lerp(0.55, 1.0, shade.x)) + lamp);
                if (what > 5.5)
                {
                    // chia lại phần phơi sáng của giờ đó, không thì ban đêm dung nham, ngọn lửa cháy thành vệt trắng
                    color = plain * 1.05 / max(_SunGrade.z, 0.1);
                    glow *= 0.2;
                    // bông tuyết bay gần đèn thì bắt ánh đèn
                    if (kind == 8) color += plain * lamp * 2.5;
                }
                // lớp B vẽ bóng cố định, chỉ hiện mờ sau vật che: chiếu như mặt đất phẳng ngoài nắng
                if (hide > 0.0) color = lerp(color, behind * (SunOn(float3(0.0, 0.0, 1.0), SUN_GROUND, 1.0, 1.0) + lamp), hide);
                color = lerp(color, _SunMist.rgb, SunMistAt(px + 0.5));
                return SunGrade(color + glow + haze + SunRaysOn(color, px + 0.5), screen);
            }
            #endif

            half4 Frag(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                float2 texel = input.uv * size;
                float2 cell = clamp(floor(texel), 0.0, size - 1.0);
                float2 centre = (cell + 0.5) / size;
                float2 px = cell + floor(_Area.xy * size / _Area.zw + 0.5);     // số thứ tự điểm vẽ trong cả thế giới

                float encoded = SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_point_clamp, centre, 0).r;
                float d = encoded * 2.0 * _DepthHalf - _DepthHalf;
                // ảnh ghi độ sâu ở giữa điểm vẽ; mặt đất dốc 1,732 theo màn hình, nội suy để chân nhân vật không bị khấc
                d += (input.screen.y - _Area.y - centre.y * _Area.w) * 1.7320508;

                // Vật che đang mờ: hiện cảnh phía sau và không che nhân vật nữa (cả vật, không chỉ quanh nhân vật).
                float fade = 0.0;
                if (_TongMonLook.z > 0.5)
                {
                    uint id = (uint)round(SAMPLE_TEXTURE2D_LOD(_IdTex, sampler_point_clamp, centre, 0).r * 65535.0);
                    fade = id > 0u ? LOAD_TEXTURE2D(_TongMonFade, uint2(id & 255u, id >> 8)).r : 0.0;
                }

                float clock = floor(_Time.y * 12.0) / 12.0;
                float3 m = SAMPLE_TEXTURE2D_LOD(_MotionTex, sampler_point_clamp, centre, 0).rgb;
                int kind = MotionKind(m);
                bool moving = _TongMonMotion.w > 0.5 && fade <= 0.0;
                float2 shift = 0.0;
                if (moving)
                {
                    shift = Sway(px, kind, m.b, _TongMonMotion.x, clock);
                    // chỗ lấy màu phải cùng loại (lá với lá, lửa với lửa), không thì nền sau bị kéo vào tán lá
                    float3 there = SAMPLE_TEXTURE2D_LOD(_MotionTex, sampler_point_clamp, centre + shift / size, 0).rgb;
                    if (MotionKind(there) != kind || (kind == 0 && there.b < 0.02)) shift = 0.0;
                }
                float2 art = Crisp(texel + shift) / size;
                float3 color = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_clamp, art, 0).rgb;
                float pulse = 1.0;
                #if defined(SUN_LIGHT)
                    float3 plain = SAMPLE_TEXTURE2D_LOD(_PlainTex, sampler_linear_clamp, art, 0).rgb;
                #endif
                if (moving && kind > 0)
                {
                    // Trạng thái nghỉ của núm gợn sóng là 0,025 (TongMonBackdrop.rippleAmount): đúng tốc độ dòng nước vẽ sẵn
                    if (kind <= 3) color = PixelWater(px, kind, m.g, m.b, clock * _TongMonMotion.y * 40.0);
                    else if (kind == 4) color = PixelFall(px, clock * _TongMonMotion.z);
                    else if (kind == 5) color = PixelFoam(px, clock * _TongMonMotion.z);
                    else pulse = Pulse(px, kind, clock);
                    color *= pulse;
                    #if defined(SUN_LIGHT)
                        // nước vẽ sẵn bóng cầu, bóng cây ở kênh G: bỏ đi, bóng giờ tính theo nắng
                        plain = kind <= 3 ? color / max(m.g, 0.05) : kind <= 5 ? color : plain * pulse;
                    #endif
                }
                float3 behind = 0.0;
                if (fade > 0.0)
                {
                    behind = SAMPLE_TEXTURE2D_LOD(_BehindTex, sampler_linear_clamp, art, 0).rgb;
                    color = lerp(color, behind, fade * _TongMonLook.y);
                }

                float3 lamps = SAMPLE_TEXTURE2D_LOD(_LampTex, sampler_linear_clamp, art, 0).rgb * pulse;
                #if defined(SUN_LIGHT)
                    // bụi cỏ, đom đóm, tuyết vẽ đè lên nền: 1 là cỏ, 2 là chỗ tự sáng, 3 là bông tuyết
                    int grown = 0;
                    if (_SunSky.w > 0.5 && _GrassOn.x > 0.5 && fade <= 0.0)
                    {
                        float4 tuft = _GrassTex.Load(int3(int2(floor(px + 0.5 - _SunWindow.xy)), 0));
                        if (tuft.a < 0.0)
                        {
                            grown = tuft.a < -1.5 * GLOWING ? 3 : tuft.a < -0.5 * GLOWING ? 2 : 1;
                            d += tuft.a + float(grown - 1) * GLOWING;
                            color = plain = tuft.rgb;
                            lamps = 0.0;
                        }
                    }
                #endif
                float3 light = _TongMonSky.rgb;
                float3 glow = lamps * (_TongMonLook.x * _TongMonSky.a);
                if (_SectLightCount > 0 && _TongMonSky.a > 0)
                {
                    float3 spill = SectRadiance(float3(input.screen, d));
                    glow += (color * 1.33 + 0.041) * spill;
                }
                color = color * light + glow;
                #if defined(SUN_LIGHT)
                    if (_SunSky.w > 0.5)
                    {
                        float4 facing = SAMPLE_TEXTURE2D_LOD(_FacingTex, sampler_point_clamp, centre + shift / size, 0);
                        float packed = floor(facing.b * 255.0 + 0.5);
                        float part = (packed - floor(packed / 64.0) * 64.0) / 63.0;
                        if (part > 0.0)
                        {
                            int what = grown > 1 ? grown + 5 : grown == 1 || !moving ? 0 : kind;
                            if (grown > 0) facing = float4(124.0, 124.0, 128.0 + 63.0 * part, 255.0) / 255.0;
                            float3 now = Sunlit(plain, behind, fade * _TongMonLook.y, glow, facing, what, px,
                                encoded * 2.0 * _DepthHalf - _DepthHalf, input.positionCS.xy / _ScreenParams.xy);
                            color = lerp(color, now, part);
                        }
                    }
                #endif

                // Vật che mờ đi thì bậc đá, đá, đài trận phía sau nó vẫn che nhân vật (lớp E_); chỗ khác nhân vật đứng trước nền
                float ahead = encoded;
                if (fade > 0.02)
                {
                    ahead = SAMPLE_TEXTURE2D_LOD(_HiddenTex, sampler_point_clamp, centre, 0).r;
                    d += (ahead - encoded) * 2.0 * _DepthHalf;
                }
                float4 clip = TransformWorldToHClip(float3(input.screen, d));
                depth = clip.z / clip.w;
                if (ahead > 0.9999)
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
