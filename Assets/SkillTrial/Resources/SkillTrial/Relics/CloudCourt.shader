Shader "PhamNhanVanDao/CloudCourt"
{
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../CelestialSky.cginc"
            float _Flight;
            struct V { float4 p:SV_POSITION; float3 c:TEXCOORD0; float3 xyz:TEXCOORD1; };
            V vert(appdata_full v)
            {
                V o;
                float3 w=v.vertex.xyz;
                w.z+=1.6-1.08*_Flight;
                float scale=420/max(w.z,1);
                float rise=smoothstep(3.1,4.45,_Flight)+1-smoothstep(.39,1.42,_Flight);
                float3 p=float3(w.x*scale,56+(w.y-4.55)*scale-rise*412,633-540/max(w.z,1));
                o.p=UnityObjectToClipPos(float4(p,1));
                o.xyz=float3(p.xy,w.z);
                o.c=v.color.rgb;
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float2 p=i.xyz.xy;
                float depth=i.xyz.z;
                float dust=cloudCloud(p*.012+float2(_Flight*.31,0));
                float fog=saturate((depth-8)*.019+(dust-.43)*.87);
                float sun=filament(p.x/85);
                float3 c=i.c*(.64+.44*sun+.29*dust);
                c+=float3(.64,.29,.04)*sun*sun*.36;
                float3 haze=lerp(float3(.32,.13,.056),float3(1,.53,.16),saturate(sun+depth*.01));
                return float4(lerp(c,haze,fog),1);
            }
            ENDCG
        }
    }
}
