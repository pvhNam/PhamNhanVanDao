Shader "PhamNhanVanDao/DiHoa"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pixel fire", 2D) = "white" {}
        _Flow ("Source cel, next cel, fraction, phase", Vector) = (0,1,0,0)
        _Pulse ("Charge", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Flow;
                float _Pulse;
            CBUFFER_END
            struct Varying
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varying Vert(float3 pos:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Varying o;
                o.pos=TransformObjectToHClip(pos);
                // The renderer always uses the first tile as the carrier.
                o.uv=uv*float2(15,8)-float2(0,7);
                o.color=color*unity_SpriteColor;
                return o;
            }
            half4 SampleCel(float2 localUV, float cel)
            {
                float row=floor(cel/15.0);
                float2 tile=float2(cel-row*15.0,7-row);
                float2 uv=(tile+clamp(localUV,.005,.995))/float2(15,8);
                half4 s=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                // Interpolate emitted light, never the RGB of transparent texels.
                return half4(s.rgb*s.a,s.a);
            }
            half4 Frag(Varying i):SV_Target
            {
                float2 uv=i.uv;
                float height=saturate((uv.y-.27)*1.65);
                // Idle motion is already baked per spirit. Only let a hit
                // stretch the rising gas. The foot remains fixed on the floor.
                float lift=height*height*_Pulse;
                uv.x+=.008*lift*sin(11.0*height-2.0*_Flow.w+3.0*uv.x);
                uv.y-=.028*lift;
                half4 p=lerp(SampleCel(uv,_Flow.x),SampleCel(uv,_Flow.y),_Flow.z);
                p.rgb*=i.color.rgb * (1.08h+_Pulse*.27h);
                return p*i.color.a;
            }
            ENDHLSL
        }
    }
}
