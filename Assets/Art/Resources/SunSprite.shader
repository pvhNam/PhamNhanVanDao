// Hình đứng trong cảnh thế giới mở (nhân vật, quái, điểm hái): như Sprite-Lit-Default của URP, thêm ánh sáng theo giờ của
// SunLight.hlsl ở vùng đã có lớp ánh sáng: nắng chiếu theo hướng, bóng cây bóng nhà phủ lên người, viền sáng, cùng phối màu
// với nền. Vùng chưa có lớp đó thì ra đúng màu của Sprite-Lit-Default.
Shader "PhamNhanVanDao/Sun Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hình", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _Color ("Màu", Color) = (1, 1, 1, 1)
        // nhân vật chính có bóng vẽ sẵn dưới chân (độ đục chừng 0,6): bỏ đi ở chỗ có bóng thật
        _PaintedShadow ("Hình có bóng vẽ sẵn", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float3 world : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            #include "Assets/Art/TheGioi/SunLight.hlsl"

            SAMPLER(sampler_point_clamp);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _PaintedShadow;
            CBUFFER_END

            // rgb: ánh sáng chung của cách cũ (TongMonBackdrop.cs)
            float4 _TongMonSky;

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.world = TransformObjectToWorld(input.positionOS);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 result = CommonLitFragment(input, input.color);
                float4 plain = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (_PaintedShadow > 0.5 && _SunSky.w > 0.5)
                {
                    float2 px = input.world.xy * SUN_PPU;
                    float part = SunInside(px) ? SunScene(px).z : 0.0;
                    result.a *= lerp(1.0, smoothstep(0.64, 0.78, plain.a), part);
                }
                plain.rgb *= input.color.rgb;
                // phần đèn, chiêu thức mà cách cũ đã cộng thêm vào ánh sáng chung
                float3 extra = max(result.rgb - plain.rgb * _TongMonSky.rgb, 0.0);
                result.rgb = SunSprite(_MainTex, sampler_point_clamp, input.uv, plain.rgb, result.rgb, extra, input.world,
                    input.positionCS.xy / _ScreenParams.xy);
                return result;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
