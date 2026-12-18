Shader "PhamNhanVanDao/WeaponPixel"
{
    Properties { [PerRendererData] _MainTex ("Art", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            struct Varying
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 col : COLOR;
            };
            Varying Vert(float3 pos:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR)
            {
                Varying v;
                v.pos=TransformObjectToHClip(pos);
                v.uv=uv;
                v.col=col;
                return v;
            }

            // Resolve the rotated footprint of a screen pixel. Transparent texels
            // contribute to coverage only, so the bright edges keep their hue.
            half4 Frag(Varying i) : SV_Target
            {
                float2 u=ddx(i.uv), v=ddy(i.uv);
                float2 footprint=(abs(u)+abs(v))*_MainTex_TexelSize.zw;
                half4 center=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,i.uv,0);
                if(max(footprint.x,footprint.y)<1.02) return center*i.col;
                half4 total=0;
                [unroll] for(int y=0;y<3;y++)
                [unroll] for(int x=0;x<3;x++)
                {
                    float2 uv=i.uv+((x-1)*u+(y-1)*v)*.34;
                    half4 c=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,uv,0);
                    total+=half4(c.rgb*c.a,c.a);
                }
                half3 color=total.rgb/max(.001h,total.a);
                color=lerp(color,center.rgb,center.a*.22h);
                half coverage=saturate((total.a/9-.155h)*1.51h);
                return half4(color,coverage)*i.col;
            }
            ENDHLSL
        }
    }
}
