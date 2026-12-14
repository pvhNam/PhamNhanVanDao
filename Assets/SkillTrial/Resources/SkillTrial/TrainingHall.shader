Shader "PhamNhanVanDao/Training Hall"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Backdrop ("Background", Float) = 0
        _Flash ("Impact", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "CelestialSky.cginc"
            #include "MyriadSky.cginc"
            float4 _Sky, _Myriad;
            struct inputVertex { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct surface { float4 vertex : SV_POSITION; float3 normal : TEXCOORD0; float4 color : COLOR; float2 uv : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _Tint;
            float _Flash, _Backdrop;
            float4 _PlayerFoot, _TargetFoot, _AllyFoot, _BeastFoot, _FlankA, _FlankB;
            surface vert(inputVertex v)
            {
                surface o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            float shadow(float2 pos, float2 foot)
            {
                float2 d = (pos - foot - float2(7, 1)) / float2(47, 16);
                return exp(-dot(d, d) * 1.35) * .65;
            }
            float4 frag(surface i) : SV_Target
            {
                if (_Backdrop > .5)
                {
                    float2 p = (i.uv - .5) * float2(1008, 568);
                    float s = (1-.55*_PlayerFoot.z)*shadow(p,_PlayerFoot.xy) + shadow(p,_TargetFoot.xy) + shadow(p,_AllyFoot.xy) + _BeastFoot.z * shadow(p,_BeastFoot.xy);
                    s+=_FlankA.z*shadow(p,_FlankA.xy)+_FlankB.z*shadow(p,_FlankB.xy);
                    float3 ground = tex2D(_MainTex, i.uv).rgb;
                    ground*= (1-saturate(s))*.83;
                    if (_Sky.x>.001) ground=lerp(ground,empyrean(p,_Sky.y),_Sky.x);
                    if (_Myriad.w>.001) ground+=myriadSeal(p,_Myriad);
                    return float4(ground,1);
                }
                float3 n = normalize(i.normal);
                float sunny = saturate(dot(n,normalize(float3(-.53,.82,-.42))));
                float rim = pow(1 - saturate(abs(dot(n,normalize(float3(0,.52,-.85))))), 3);
                float3 base = i.color.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                    base = LinearToGammaSpace(base);
                #endif
                float3 lit = base * _Tint.rgb * (.61 + 1.03 * sunny) + rim * float3(.10,.24,.29);
                return float4(lerp(lit, float3(1,.81,.45), _Flash), 1);
            }
            ENDCG
        }
    }
}
