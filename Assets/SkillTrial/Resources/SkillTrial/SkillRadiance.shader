Shader "PhamNhanVanDao/Skill Radiance"
{
    Properties { [PerRendererData] _MainTex ("PixelFX", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _TongMonSky;
            struct Varying
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varying Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varying o;
                o.pos = TransformObjectToHClip(pos);
                o.uv = uv;
                o.color = color * unity_SpriteColor;
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                // Let HDR bloom spread from the bright texels only. One point
                // sample keeps the pixel outline and never crosses atlas cells.
                half4 p = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv) * i.color;
                // Boost channels separately. Side colours in gold engraving and
                // the waves of the scripture stay below white at peak brightness.
                p.rgb += p.rgb * p.rgb * (_TongMonSky.a * .93h);
                return p;
            }
            ENDHLSL
        }
    }
}
