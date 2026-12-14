Shader "PhamNhanVanDao/AirborneHero"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hero", 2D) = "white" {}
        _Robe ("Robe", Float) = 0
        _Lift ("Airborne", Float) = 1
        _Preview ("Wardrobe", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Robe, _Lift, _Preview;
            CBUFFER_END

            struct Interpolated
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Interpolated Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Interpolated o;
                o.position = TransformObjectToHClip(pos);
                o.uv = uv;
                o.tint = _Preview > .5 ? color : color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Interpolated i) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                // Hero_Locomotion has a baked shadow at ~0.60 alpha. The airborne
                // sprite uses a separate ground projection, including on stairs.
                if (_Lift > .5) texel.a *= smoothstep(.64h, .78h, texel.a);
                // Select blue embroidery and cloth in sRGB, preserving face, hair, trim and outlines.
                if (_Robe > .5)
                {
                    half3 cloth = texel.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                        cloth = LinearToSRGB(cloth);
                    #endif
                    half mask = smoothstep(.045h,.16h,cloth.b-cloth.r)
                              * smoothstep(.012h,.09h,cloth.g-cloth.r);
                    half v = max(cloth.b,cloth.g);
                    half3 dye = _Robe < 1.5 ? half3(1,.15,.12) :
                                _Robe < 2.5 ? half3(.18,1,.58) :
                                _Robe < 3.5 ? half3(.77,.32,1) : half3(.94,.98,1);
                    half3 woven = dye * v;
                    if (_Robe > 3.5) woven = pow(v,.66h) * dye;
                    woven = lerp(woven, half3(1,1,1), smoothstep(.65h,.98h,v)*.58h);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        woven = SRGBToLinear(woven);
                    #endif
                    texel.rgb = lerp(texel.rgb,woven,mask);
                }
                return texel * i.tint;
            }
            ENDHLSL
        }
    }
}