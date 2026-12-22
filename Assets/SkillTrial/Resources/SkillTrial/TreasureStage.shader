Shader "PhamNhanVanDao/TreasureStage"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pixel landscape", 2D) = "white" {}
        _Accent ("Treasure glow", Color) = (0.5,0.9,0.75,1)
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Accent;
            struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct raster { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            raster vert(app v)
            {
                raster o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }

            float fog(float2 p, float offset, float seed)
            {
                float x = p.x + offset;
                float wave = sin(x*.054 + seed) + .48*sin(x*.14) + .21*cos(x*.295 + seed);
                float billow = (4+wave*3.5) - abs(p.y-1.8*wave);
                return floor(4*smoothstep(0,9,billow))*.25;
            }

            half4 frag(raster i) : SV_Target
            {
                float t = _Time.y;
                float2 p=floor(float2(i.uv.x,1-i.uv.y)*float2(256,188));
                float4 scene = tex2D(_MainTex,i.uv);
                float3 rgb=scene.rgb;
                if(scene.a>.7 && scene.a<.9)
                {
                    float m = fog(p-float2(0,51),-t*3.1,1) * .14;
                    m += fog(p-float2(0,83),t*4.8,12) * .14;
                    m += fog(p-float2(0,104),-t*5,6) * .17;
                    rgb=lerp(rgb,float3(.64,1,.96),m);
                }
                else if(scene.a>.55 && scene.a<.70)
                    rgb*=.68+.45*sin(dot(p,float2(2.87,4.39))+t*2.1);
                else if(scene.a<.32)
                {
                    float2 polar=(p-float2(128,148))/float2(64,14);
                    float gleam=pow(.5+.5*sin(dot(polar,float2(4,2))+t*1.85),4);
                    rgb=lerp(rgb,rgb*_Accent.rgb*1.7,.43)+_Accent.rgb*gleam*.16;
                }

                float2 lamp=(float2(abs(p.x-127.5),p.y)-float2(86.5,114))/float2(15,16);
                rgb+=float3(1,.42,.05)*.27*exp2(-2.3*dot(lamp,lamp))*(.92+.08*cos(t*4));
                float2 v=(p-float2(128,99))/float2(155,114);
                rgb*=1-.37*saturate(dot(v,v));
                return half4(rgb,1)*i.color;
            }
            ENDCG
        }
    }
}
