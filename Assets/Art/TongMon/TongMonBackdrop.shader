// Nền Thanh Huyền Tông: một ô ảnh render từ Blender (Tools/Blender/tong_mon.py) trên một tấm phẳng.
// Mỗi điểm ảnh ghi lại độ sâu thật của cảnh (ảnh độ sâu 16 bit), nên nhân vật và sprite đứng sau nhà, tường, cây
// bị che đúng chỗ. Quanh nhân vật, vật nằm trước nhân vật mờ đi thành lớp B (cảnh khi không có vật che, vẫn giữ
// bóng đổ) và không che nữa. Ban đêm: màu nhân với ánh sáng chung (DayNightCycle) cộng lớp đèn đêm.
// Toạ độ thế giới: x = u, y = v của ảnh, z = độ sâu d (càng lớn càng xa camera).
Shader "PhamNhanVanDao/Tong Mon Backdrop"
{
    Properties
    {
        [MainTexture] _MainTex ("Màu (A)", 2D) = "white" {}
        _BehindTex ("Sau vật che (B)", 2D) = "white" {}
        _DepthTex ("Độ sâu 16 bit", 2D) = "white" {}
        _LampTex ("Đèn đêm", 2D) = "black" {}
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BehindTex);
            TEXTURE2D(_DepthTex);
            SAMPLER(sampler_point_clamp);
            TEXTURE2D(_LampTex);
            SAMPLER(sampler_linear_clamp);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _DepthHalf;
            CBUFFER_END

            // rgb: ánh sáng chung (màu × cường độ của Global Light 2D); a: độ tối (0 ngày, 1 đêm)
            float4 _TongMonSky;
            // xy: chân nhân vật trên màn hình (u, v); z: độ sâu chân; w: bán kính vùng nhìn xuyên (0 = tắt)
            float4 _TongMonHero;
            // x: độ sáng lớp đèn đêm; y: độ mờ của vật che quanh nhân vật (0..1)
            float4 _TongMonLook;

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
                float encoded = SAMPLE_TEXTURE2D(_DepthTex, sampler_point_clamp, input.uv).r;
                float d = encoded * 2.0 * _DepthHalf - _DepthHalf;
                half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;

                // Nhìn xuyên: trong vòng quanh thân nhân vật, phần cao hơn bàn chân, chỗ nào vật nằm trước nhân vật
                // thì hiện lớp B và không che nhân vật nữa.
                float see = 0.0;
                if (_TongMonHero.w > 0.0)
                {
                    float2 chest = _TongMonHero.xy + float2(0.0, 0.8);
                    float2 rel = (input.screen - chest) * float2(1.0, 0.8);
                    float ring = 1.0 - smoothstep(_TongMonHero.w * 0.65, _TongMonHero.w, length(rel));
                    float above = smoothstep(-0.1, 0.2, input.screen.y - _TongMonHero.y);
                    float front = step(d, _TongMonHero.z - 0.3) * step(encoded, 0.9999);
                    see = ring * above * front;
                    half3 behind = SAMPLE_TEXTURE2D(_BehindTex, sampler_MainTex, input.uv).rgb;
                    color = lerp(color, behind, see * _TongMonLook.y);
                }

                half3 lamps = SAMPLE_TEXTURE2D(_LampTex, sampler_linear_clamp, input.uv).rgb;
                color = color * _TongMonSky.rgb + lamps * (_TongMonLook.x * _TongMonSky.a);

                float4 clip = TransformWorldToHClip(float3(input.screen, d));
                depth = clip.z / clip.w;
                if (see > 0.5 || encoded > 0.9999)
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
