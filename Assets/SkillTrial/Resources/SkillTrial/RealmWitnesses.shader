Shader "PhamNhanVanDao/Realm Witnesses"
{
    Properties
    {
        [PerRendererData] _MainTex("Watchtower",2D)="white"{}
        _Stage("Finale",Vector)=(0,0,0,0)
        _Light("Reflected light",Vector)=(0,1,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Stage, _Light;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float push=smoothstep(-1.42,-.08,_Stage.y)*(1-smoothstep(-.07,.48,_Stage.y));
                float height=.53+.112*_Stage.z+.062*_Stage.w+.043*push;
                float2 uv=i.uv;
                float edge=min(uv.x,1-uv.x);
                float2 pan=float2(.009*sin(74*_Stage.y),.015*cos(67*_Stage.y))*_Light.w;
                // The cliffs stay anchored to the two edges regardless of the device aspect ratio.
                float u=(edge + pan.x)*max(1,aspect/(height*2))+.09*(1-_Stage.x)+.043*push;
                float v=(uv.y-pan.y)/height+.17*(1-_Stage.x)+.012;
                clip(.356-u);
                clip(1-v);
                float2 q=float2(uv.x<.5 ? u : 1-u,v);
                float2 grid=round(float2(2,1)*height*415);
                float4 ledge=tex2D(_MainTex,(floor(q*grid)+.5)/grid);
                float backlight=smoothstep(.12,.32,u);
                float reflection=_Light.w*backlight;
                ledge.rgb*=.77+reflection*2.3;
                ledge.rgb+=_Light.rgb*reflection*.085;
                ledge.a*=_Stage.x*(1-smoothstep(.944,1,v));
                return ledge;
            }
            ENDCG
        }
    }
}
