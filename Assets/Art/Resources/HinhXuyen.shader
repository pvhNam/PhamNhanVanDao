// Bóng xuyên của nhân vật: chỉ vẽ ở phần thân bị ảnh nền che (đất, đá, bờ dốc nằm trước), thành một hình mờ một màu,
// để người chơi luôn thấy mình đang đứng đâu. Dùng cho HinhXuyen.cs.
Shader "PhamNhanVanDao/HinhXuyen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hình", 2D) = "white" {}
        _Tint ("Màu bóng xuyên", Color) = (0.62, 0.82, 1.0, 0.5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off
            ZWrite Off
            // chỉ chỗ ảnh nền gần camera hơn thân nhân vật
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Assets/Art/TheGioi/SunLight.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Interpolated
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                float2 at : TEXCOORD1;
            };

            Interpolated Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Interpolated o;
                o.position = TransformObjectToHClip(pos);
                o.at = TransformObjectToWorld(pos).xy;
                o.uv = uv;
                o.tint = color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Interpolated i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                // hình nhân vật có bóng vẽ sẵn ở độ đục chừng 0,6: bỏ đi, chỉ giữ thân
                a = smoothstep(0.64h, 0.78h, a);
                // đứng trong cỏ thì cỏ che chân, không hiện bóng xuyên
                if (_GrassOn.x > 0.5 && _GrassTex.Load(int3(int2(floor(i.at * SUN_PPU - _SunWindow.xy)), 0)).a < 0.0) a = 0.0h;
                return half4(_Tint.rgb, _Tint.a * a * i.tint.a);
            }
            ENDHLSL
        }
    }
}
