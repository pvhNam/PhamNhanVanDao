Shader "PhamNhanVanDao/Fortress Mesh"
{
    Properties
    {
        _FortressNight ("Night", Range(0, 1)) = 0
        _AncientStone ("Ancient stone and ornaments", 2D) = "white" {}
        _HouseMaterials ("Imported architecture", 2D) = "white" {}
        _UseHouseAtlas ("Use imported architecture textures", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_AncientStone);
            SAMPLER(sampler_AncientStone);
            TEXTURE2D(_HouseMaterials);
            SAMPLER(sampler_HouseMaterials);

            CBUFFER_START(UnityPerMaterial)
                half _FortressNight;
                float _UseHouseAtlas;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 textureCell : TEXCOORD1;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 textureCell : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = input.uv;
                output.textureCell = input.textureCell;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 sun = normalize(half3(-0.46, -0.16, -0.87));
                half illumination = 0.62 + 0.62 * saturate(dot(normalize(input.normalWS), sun));
                half3 nightTint = lerp(half3(1, 1, 1), half3(0.29, 0.39, 0.59), _FortressNight);
                float2 repeated = frac(input.uv);
                float2 uv = input.textureCell + float2(.002,.004) + repeated * float2(.246,.492);
                half3 surface;
                if (_UseHouseAtlas > .5)
                {
                    // The FBX stores the integer tile index in vertex alpha. Keep the
                    // original repeating UVs for the roof and wood grain.
                    float tile = round(input.color.a * 15.0);
                    float2 cell = float2(fmod(tile, 4.0), floor(tile / 4.0)) * .25;
                    float2 houseUv = cell + (.00390625 + repeated * .2421875);
                    surface = SAMPLE_TEXTURE2D_GRAD(_HouseMaterials, sampler_HouseMaterials, houseUv,
                        ddx(input.uv) * .2421875, ddy(input.uv) * .2421875).rgb;
                }
                else
                    surface = SAMPLE_TEXTURE2D(_AncientStone, sampler_AncientStone, uv).rrr;
                return half4(input.color.rgb * surface * illumination * nightTint, 1);
            }
            ENDHLSL
        }
    }
}
