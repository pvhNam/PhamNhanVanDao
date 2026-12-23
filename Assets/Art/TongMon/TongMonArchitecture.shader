Shader "PhamNhanVanDao/Tong Mon Architecture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pixel", 2D) = "white" {}
        [NoScaleOffset] _ArtSheet ("Architecture sheet", 2D) = "white" {}
        [HideInInspector] _UseArtSheet ("Use fixed sheet", Float) = 0
        [HideInInspector] _WriteDepth ("Depth", Float) = 1
        [HideInInspector] _WindowMask ("Window mask", Float) = 0
        [HideInInspector] _Foliage ("Vegetation", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite [_WriteDepth]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Assets/SkillTrial/Resources/SkillTrial/SkillRadiance.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ArtSheet);
            SAMPLER(sampler_ArtSheet);
            half _UseArtSheet;
            float4 _TongMonSky;
            half _WindowMask;
            half _Foliage;
            float4 _TongMonMotion;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half4 tint : COLOR;
            };

            // CayRungPixel uses eight rows, with the rocks in row zero (bottom).
            // Bend the shared mesh in world space so mirrored trees follow the
            // same gust. Keep the original UVs for point-sampled pixel art.
            float2 Breeze(float2 world, float2 uv)
            {
                float row = floor(uv.y * 8);
                float2 local = frac(uv * 8);
                float side = abs(local.x * 2 - 1);
                float h = local.y;
                // Fix the first strip to the ground, including moss and the
                // stones painted under the willows. Shrubs are shorter.
                if (row < .5 || h <= (row == 1 ? .09375 : .125)) return 0;

                float t = _Time.y;
                float phase = t * 1.28 - dot(world, float2(.165, .082));
                float gust = .80 + .20 * sin(t * .64 - world.x * .091 + world.y * .048);
                float air = sin(phase) + .27 * sin(phase * 1.76 + world.y * .29);
                float flutter = sin(phase * 2.32 + world.x * 1.13 - world.y * .65);
                float bend = smoothstep(.20, .97, h);
                float tips = smoothstep(.23, .66, h) * (.42 + .58 * side);
                float softness = 1;
                if (row == 1) // low shrubs
                {
                    bend = smoothstep(.10, .37, h);
                    tips = bend;
                    softness = .44;
                }
                else if (row == 2) // flexible bamboo culms
                {
                    bend = smoothstep(.12, 1, h);
                    softness = 1.38;
                }
                else if (row == 4) softness = .63; // old pine

                float dx = bend * air + .21 * tips * flutter;
                if (row == 3)
                {
                    // Hanging willow boughs trail the crown. Leave the central
                    // trunk still and taper the motion off before the ground.
                    float fringe = smoothstep(.15,.5,side) * smoothstep(.125,.28,h)
                                 * (1 - smoothstep(.28,.59,h));
                    dx += fringe * (.72 * sin(phase - .94) + .18 * flutter);
                }
                float dy = tips * (.105 * sin(phase * 1.64 + world.x * .81) - .07 * air * air);
                float strength = _TongMonMotion.x * softness * gust * (_Foliage > 1.5 ? 1.15 : 1.78);
                return float2(dx,dy) * strength;
            }

            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                if ((_Foliage == 1 || _Foliage == 2) && _TongMonMotion.w > .5 && _TongMonMotion.x > 0)
                    o.world.xy += Breeze(o.world.xy, uv);
                o.clip = TransformWorldToHClip(o.world);
                o.tint = color * unity_SpriteColor;
                if (_Foliage == 2) o.tint = half4(.71,.84,.87,1);
                if (_Foliage == 3) o.tint = color; // Loose leaves use per-vertex opacity.
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                // A running editor may refresh this shader before the scene
                // recreates its materials. Those old instances still use _MainTex.
                half4 art = _UseArtSheet > .5h
                    ? SAMPLE_TEXTURE2D(_ArtSheet, sampler_ArtSheet, uv)
                    : SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                clip(art.a - .09h);
                // Fronts are cutouts. Their remaining alpha stores light from
                // inside the paper windows, independent of the building fade.
                half shine = (1.0h - art.a) * _WindowMask;
                art.a = max(art.a, _WindowMask);
                half3 color = art.rgb * _TongMonSky.rgb;
                if (_TongMonSky.a > 0)
                {
                    color += (art.rgb * 1.33h + .04h) * SectRadiance(i.world);
                    color += _TongMonSky.a * shine * art.rgb * half3(1.68,1.22,.86);
                    // Four lanterns in the tam quan and ember tips above the altar.
                    float2 p = float2(abs(i.world.x), i.world.y);
                    float2 d = abs(p - float2(3.85,-23.73));
                    float2 side = abs(p - float2(8.27,-26.81));
                    float glow = 1 - smoothstep(.21,.5,min(length(d),length(side)));
                    float ember = 1 - smoothstep(.2,.54,length(p - float2(7.5,30.66)));
                    float metal = smoothstep(.09,.48,art.r);
                    color += _TongMonSky.a * metal * half3(2.6,.86,.16) * (glow + .57 * ember);
                }
                return half4(color, art.a) * i.tint;
            }
            ENDHLSL
        }
    }
}
