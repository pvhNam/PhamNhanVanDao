Shader "PhamNhanVanDao/Realm PixelFX"
{
    Properties
    {
        [PerRendererData] _MainTex ("Skill atlas", 2D) = "white" {}
        _BodyMask ("Foreground", 2D) = "black" {}
        _Hero ("Foot and height", Vector) = (.5,.5,.2,0)
        _BodyUV ("Sprite pivot and scale", Vector) = (0,0,0,0)
        [HideInInspector] _Glyph ("Spirit script",Float) = 0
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
            sampler2D _MainTex, _BodyMask;
            float4 _Hero, _BodyUV;
            float _Glyph;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
                half4 tint : COLOR;
            };
            v2f vert(appdata_full input)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.uv = input.texcoord.xy;
                o.tint = input.color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half4 fx = tex2D(_MainTex,i.uv);
                if (_Glyph>.5)
                {
                    half ink=smoothstep(.21h,.68h,max(fx.g,fx.b));
                    half glow=0;
                    for(int j=0;j<4;j++)
                    {
                        float2 offset=float2(j%2==0 ? .006 : 0, j%2!=0 ? .0011 : 0)*(j<2 ? 1 : -1);
                        glow+=tex2D(_MainTex,i.uv+offset).b;
                    }
                    return half4(lerp(half3(.085,.35,1),i.tint.rgb+.56h,ink),
                        saturate(ink+glow*.37h)*i.tint.a);
                }
                // Keep the source palette on white quads. Coloured quads remap light levels,
                // keeping the bright cores of the original hand-animated frames.
                half hi = max(fx.r,max(fx.g,fx.b));
                half lo = min(fx.r,min(fx.g,fx.b));
                half value = .28h * hi + .72h * dot(fx.rgb,half3(.25h,.55h,.20h));
                half3 palette = lerp(i.tint.rgb * value,half3(1,1,1),lo*lo*.78h);
                half paint = saturate((1-min(i.tint.r,min(i.tint.g,i.tint.b)))*2);
                fx.rgb = lerp(fx.rgb,palette,paint);
                // These sprites are in a HUD above the world. Keep the seated player's silhouette clear.
                float2 p = (i.screen.xy/i.screen.w-_Hero.xy)*float2(_ScreenParams.x/_ScreenParams.y,1)*166/max(.01,_Hero.z);
                half cover = tex2D(_BodyMask,_BodyUV.xy+p*_BodyUV.zw).a;
                half inside = step(abs(p.x),76)*step(abs(p.y-83),86);
                fx.a *= i.tint.a * (1-inside*smoothstep(.52,.76,cover));
                return fx;
            }
            ENDCG
        }
    }
}
