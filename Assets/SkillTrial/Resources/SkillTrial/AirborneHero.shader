Shader "PhamNhanVanDao/AirborneHero"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hero", 2D) = "white" {}
        _Robe ("Robe", Float) = 0
        _Lift ("Airborne", Float) = 1
        _Preview ("Wardrobe", Float) = 0
        [HideInInspector] _BodyMask ("Foreground", 2D) = "black" {}
        [HideInInspector] _Vision ("Spirit pass",Float) = 0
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
            #if !defined(HERO_SPIRIT)
                // Open world only: the same sun, shadow and grading as the ground (WorldSun.cs). Inactive while _SunSky.w is 0.
                #include "Assets/Art/TheGioi/SunLight.hlsl"
                SAMPLER(sampler_point_clamp);
            #endif
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            #if defined(HERO_SPIRIT)
                TEXTURE2D(_BodyMask);
                SAMPLER(sampler_BodyMask);
            #endif

            CBUFFER_START(UnityPerMaterial)
                float _Robe, _Lift, _Preview, _Vision;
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
                #if defined(HERO_SPIRIT)
                    // An inverted image in the water, disturbed by thin horizontal ripples.
                    if (_Vision==2)
                    {
                        float y=floor(i.uv.y*227);
                        i.uv.x+=.006*sin(y*2.73+_SpiritLight.y*3)+.013*sin(y*.33+_SpiritLight.y*4);
                    }
                #endif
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
                    if (_Vision>0)
                    {
                        float3 hue=_Vision==3 ? i.tint.rgb : lerp(float3(1,.54,.08),float3(.29,.59,1),growth);
                        float bright=dot(texel.rgb,float3(.25,.58,.17));
                        float3 lines=hue*(.18+bright*.91+light*.25)+saturate(bright-.48)*.75;
                        texel.rgb=lerp(lines,texel.rgb,_Vision==3 ? .07 : .17+.21*awaken);
                        texel.rgb+=hue*(rim*1.3+.19*pulse)+rim*.27+awaken*(flare*1.6+maskEye*.77);
                        texel.a=max(texel.a,rim*.91)*smoothstep(.155,.46,i.uv.y);
                        if (_Vision==3) return half4(texel.rgb,texel.a*i.tint.a);
                        if (_Vision==2)
                            return half4(texel.rgb,texel.a*i.tint.a*(1-i.uv.y*.88)*(.74+.23*sin(i.uv.y*287+moment*3)));
                        texel.a*=.93;
                    }
                    else
                    {
                    float3 spirit=texel.rgb * float3(.39,.78,.7) + jade*(.038+light*.1);
                    // Retain the equipped robe underneath a moving jade translucency.
                    texel.rgb = lerp(texel.rgb,spirit,strength*(.85-.55*awaken));
                    texel.rgb += lit*(rim*.93 + .14*light*growth + .085*pulse*growth);
                    texel.rgb += awaken*(jade*core*.53 + float3(.63,1,.91)*flare*1.6 + maskEye*.96);
                    texel.a = max(texel.a,rim*.86);
                    // Dissolve the lower robe into mist as the torso grows beyond the seated body.
                    texel.a *= lerp(1,smoothstep(.19,.5,i.uv.y)*(.82+.15*awaken),growth);
                    }
                    // The world sprite is underneath the transparent canvas. Cut its exact silhouette out of the projection.
                    float2 frontUV = _BodyUV.xy + pos * _BodyUV.zw;
                    float front = SAMPLE_TEXTURE2D(_BodyMask,sampler_BodyMask,frontUV).a;
                    float inBody = step(abs(pos.x),76)*step(abs(pos.y-83),86);
                    texel.a *= 1-inBody*smoothstep(.63,.79,front);
                #endif
                #if !defined(HERO_SPIRIT)
                    // Dressed and airborne poses bypass the scene's 2D lighting.
                    float3 spill = 0;
                    if (_Preview < .5 && _SectLightCount > 0)
                        spill = (texel.rgb * .38h + .052h) * SectRadiance(i.world);
                    // The feet shadow painted in the sheet gives way to the traced one.
                    float2 px = i.world.xy * SUN_PPU;
                    float part = _Preview < .5 && _SunSky.w > .5 && SunInside(px) ? SunScene(px).z : 0;
                    texel.a *= lerp(1, smoothstep(.64, .78, texel.a), part);
                    float3 plain = texel.rgb * i.tint.rgb;
                    spill *= i.tint.rgb;
                    float3 sunny = SunSprite(_MainTex, sampler_point_clamp, i.uv, plain, plain + spill, spill, i.world,
                        i.position.xy / _ScreenParams.xy);
                    return half4(_Preview < .5 ? sunny : plain + spill, texel.a * i.tint.a);
                #else
                    return texel * i.tint;
                #endif
            }
            ENDHLSL
        }
    }
}
