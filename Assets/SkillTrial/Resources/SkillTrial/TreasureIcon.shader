Shader "PhamNhanVanDao/TreasureIcon"
{
    Properties { [PerRendererData] _MainTex ("Texture",2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            Varyings Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR)
            {
                Varyings o;
                o.vertex=TransformObjectToHClip(p);
                o.uv=uv;
                o.tint=col;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                // Remove the brown radial tile behind each icon in the supplied sheets.
                float3 c=tex.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=LinearToSRGB(c);
                #endif
                c*=255;
                float k=max(abs(c.g-.69*c.r),abs(c.b-.397*c.r));
                tex.a*=smoothstep(2.8,6.0,k+max(c.r-65,0)+max(17-c.r,0));
                return tex*i.tint;
            }
            ENDHLSL
        }
    }
}
