Shader "PhamNhanVanDao/MyriadLight"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 p:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            V vert(appdata_full v)
            {
                V o;
                o.p=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                o.uv=v.texcoord.xy;
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float2 v=i.uv;
                float x=abs(v.x),y=abs(v.y);
                float beam=exp(-x*x*116)*smoothstep(1,.73,y);
                float halo=exp(-x*x*5-y*y*2.5)*smoothstep(1,.86,y);
                return float4(i.color.rgb*i.color.a*(beam+.4*halo),0);
            }
            ENDCG
        }
    }
}
