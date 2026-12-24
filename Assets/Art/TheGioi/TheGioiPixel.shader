// Nền thế giới mở vẽ bằng pixel: một ô ảnh 24 điểm mỗi mét (Tools/Blender/pixel_canh.py) trên một tấm phẳng, vùng nào
// cũng dùng. Cách che nhân vật, làm mờ vật che, đèn đêm và ánh sáng chiêu thức giống nền tông môn (TongMonBackdrop.shader):
// độ sâu 16 bit của cảnh ghi vào bộ đệm sâu, số hiệu vật che tra bảng _TongMonFade, vật mờ đi thì hiện lớp B.
// Khác tông môn: ảnh lấy từng điểm, không trộn; nước, thác, bọt vẽ lại từng khung hình (TheGioiPixel.hlsl).
// Toạ độ thế giới: x = u, y = v của ảnh, z = độ sâu d (càng lớn càng xa camera).
Shader "PhamNhanVanDao/The Gioi Pixel"
{
    Properties
    {
        [MainTexture] _MainTex ("Màu (A)", 2D) = "white" {}
        _BehindTex ("Sau vật che (B)", 2D) = "white" {}
        _DepthTex ("Độ sâu 16 bit", 2D) = "white" {}
        _IdTex ("Số hiệu vật che 16 bit", 2D) = "black" {}
        _LampTex ("Đèn đêm", 2D) = "black" {}
        _MotionTex ("Mã chuyển động (M)", 2D) = "black" {}
        _Area ("Vùng ô ảnh (u, v, rộng, cao)", Vector) = (0, 0, 32, 32)
        _DepthHalf ("Nửa dải độ sâu", Float) = 256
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
            #include "TheGioiPixel.hlsl"

            TEXTURE2D(_MainTex);
            TEXTURE2D(_BehindTex);
            TEXTURE2D(_DepthTex);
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
                if (moving && kind > 0)
                {
                    // Trạng thái nghỉ của núm gợn sóng là 0,025 (TongMonBackdrop.rippleAmount): đúng tốc độ dòng nước vẽ sẵn
                    if (kind <= 3) color = PixelWater(px, kind, m.g, m.b, clock * _TongMonMotion.y * 40.0);
                    else if (kind == 4) color = PixelFall(px, clock * _TongMonMotion.z);
                    else if (kind == 5) color = PixelFoam(px, clock * _TongMonMotion.z);
                    else pulse = Pulse(px, kind, clock);
                    color *= pulse;
                }
                if (fade > 0.0)
                {
                    float3 behind = SAMPLE_TEXTURE2D_LOD(_BehindTex, sampler_linear_clamp, art, 0).rgb;
                    color = lerp(color, behind, fade * _TongMonLook.y);
                }

                float3 lamps = SAMPLE_TEXTURE2D_LOD(_LampTex, sampler_linear_clamp, art, 0).rgb * pulse;
                float3 light = _TongMonSky.rgb;
                if (_SectLightCount > 0 && _TongMonSky.a > 0)
                {
                    float3 spill = SectRadiance(float3(input.screen, d));
                    color = color * light + (color * 1.33 + 0.041) * spill;
                }
                else color *= light;
                color += lamps * (_TongMonLook.x * _TongMonSky.a);

                float4 clip = TransformWorldToHClip(float3(input.screen, d));
                depth = clip.z / clip.w;
                if (fade > 0.02 || encoded > 0.9999)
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
