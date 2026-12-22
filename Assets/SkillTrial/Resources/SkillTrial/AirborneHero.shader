Shader "PhamNhanVanDao/AirborneHero"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hero", 2D) = "white" {}
        _Robe ("Robe", Float) = 0
        _Lift ("Airborne", Float) = 1
        _Preview ("Wardrobe", Float) = 0
        [HideInInspector] _BodyMask ("Foreground", 2D) = "black" {}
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
            #pragma multi_compile_local _ HERO_SPIRIT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "SkillRadiance.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            #if defined(HERO_SPIRIT)
                TEXTURE2D(_BodyMask);
                SAMPLER(sampler_BodyMask);
            #endif

            CBUFFER_START(UnityPerMaterial)
                float _Robe, _Lift, _Preview;
                float4 _SpiritRect, _BodyUV, _SpiritLight;
            CBUFFER_END

            struct Interpolated
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                float3 world : TEXCOORD1;
            };

            Interpolated Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Interpolated o;
                o.position = TransformObjectToHClip(pos);
                o.world = TransformObjectToWorld(pos);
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
                #if defined(HERO_SPIRIT)
                    // Same face and wardrobe as the character sheet. Only the ethereal layer uses this pass.
                    float2 pos = _SpiritRect.xy + i.uv * _SpiritRect.zw;
                    float growth = _SpiritLight.x;
                    float moment = _SpiritLight.y;
                    float pulse = _SpiritLight.z;
                    float2 dx = float2(.008,0);
                    float2 dy = float2(0,.006);
                    float nearA = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+dx).a;
                    float nearB = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-dx).a;
                    float nearC = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+dy).a;
                    float nearD = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-dy).a;
                    float rim = saturate(max(max(nearA,nearB),max(nearC,nearD))-min(min(nearA,nearB),min(nearC,nearD)));
                    float light = pow(saturate(.5+.5*cos(23*i.uv.y-3.2*moment+2.1*cos(14*i.uv.x))),9);
                    float3 halo = lerp(float3(.08,.96,.87),float3(1,.71,.29),.5+.5*sin(moment+i.uv.y*13));
                    // The eyes light at the instant the spirit fully forms. Coordinates refer to HeroFront.
                    float age = _SpiritLight.w;
                    float awaken = smoothstep(-.055,.13,age);
                    float2 eye = float2(abs(i.uv.x-.5)-.062, i.uv.y-.648);
                    float maskEye = (1-smoothstep(.024,.037,abs(eye.x))) * (1-smoothstep(.009,.021,abs(eye.y)));
                    float core = exp(-length(eye*float2(20,28))*2);
                    float flare = exp(-abs(eye.y)*380-abs(eye.x)*8)*exp(-abs(age-.15)*3.6);
                    float3 jade = float3(.12,1,.73);
                    float3 lit = lerp(jade,float3(1,.81,.25),saturate(1.5*(i.uv.y-.22)+.22*sin(13*i.uv.x+moment)));
                    float strength=growth*saturate(.86+.14*sin(moment*2));
                    float3 spirit=texel.rgb * float3(.39,.78,.7) + jade*(.038+light*.1);
                    // Retain the equipped robe underneath a moving jade translucency.
                    texel.rgb = lerp(texel.rgb,spirit,strength*(.85-.55*awaken));
                    texel.rgb += lit*(rim*.93 + .14*light*growth + .085*pulse*growth);
                    texel.rgb += awaken*(jade*core*.53 + float3(.63,1,.91)*flare*1.6 + maskEye*.96);
                    texel.a = max(texel.a,rim*.86);
                    // Dissolve the lower robe into mist as the torso grows beyond the seated body.
                    texel.a *= lerp(1,smoothstep(.19,.5,i.uv.y)*(.82+.15*awaken),growth);
                    // The world sprite is underneath the transparent canvas. Cut its exact silhouette out of the projection.
                    float2 frontUV = _BodyUV.xy + pos * _BodyUV.zw;
                    float front = SAMPLE_TEXTURE2D(_BodyMask,sampler_BodyMask,frontUV).a;
                    float inBody = step(abs(pos.x),76)*step(abs(pos.y-83),86);
                    texel.a *= 1-inBody*smoothstep(.63,.79,front);
                #endif
                #if !defined(HERO_SPIRIT)
                    // Dressed and airborne poses bypass the scene's 2D lighting.
                    if (_Preview < .5 && _SectLightCount > 0)
                        texel.rgb += (texel.rgb * .38h + .052h) * SectRadiance(i.world);
                #endif
                return texel * i.tint;
            }
            ENDHLSL
        }
    }
}
