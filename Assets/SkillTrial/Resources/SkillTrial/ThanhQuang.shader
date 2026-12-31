Shader "PhamNhanVanDao/ThanhQuang"
{
    Properties { _MainTex ("Pixel frames", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _TongMonSky;
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Varying { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varying Vert(float3 pos:POSITION,half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                Varying o;
                o.pos=TransformObjectToHClip(pos);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color.rgb=SRGBToLinear(color.rgb);
                #endif
                o.color=color;
                o.uv=uv;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                half4 c = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                c.rgb += c.rgb * c.rgb * (_TongMonSky.a * .78h);
                return c;
            }
            ENDHLSL
        }
    }
}
