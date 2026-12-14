Shader "PhamNhanVanDao/Relic"
{
    Properties
    {
        _MainTex ("Design",2D)="white"{}
        _Glow ("Light",Vector)=(.1,.7,1,.25)
        _Serpent ("Scales",Float)=0
        _Formation ("Sword formation",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Glow;
            float _Serpent, _Formation;
            struct outputData {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float2 local:TEXCOORD2;};
            outputData vert(appdata_base v)
            {
                outputData o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
                o.uv=v.texcoord.xy;
                o.local=v.vertex.xy;
                return o;
            }
            float4 frag(outputData i):SV_Target
            {
                float3 n=normalize(i.normal);
                n*=sign(n.z);
                float rim=pow(1-abs(n.z),2.3);
                float3 base=tex2D(_MainTex,i.uv).rgb;
                float spec=pow(saturate(dot(n,normalize(float3(sin(_Time.y*2)*.6,.23,1)))),17);
                if(_Serpent>.5)
                {
                    float2 uv=i.uv*float2(19,61);
                    uv.y+=frac(floor(uv.x)*.5);
                    float2 d=frac(uv)-.5;
                    float lip=abs(d.y+.83*d.x*d.x-.23);
                    float edge=1-smoothstep(.01,.13,lip);
                    base=lerp(float3(.012,.006,.05),float3(.26,.13,.49),.19+.51*saturate(n.y+.21)+.29*d.y);
                    base+=float3(.22,.11,.29)*edge;
                    base+=float3(.87,.67,.65)*smoothstep(.34,.8,-n.y)*.62;
                    base+=float3(.85,.26,1)*rim;
                }
                float glint=pow(saturate(1-abs(i.local.y-frac(_Time.y*.69)*1.27)*7),3);
                float3 color=base*(.8+.56*max(0,dot(n,float3(-.6,.47,.62)))) + spec*.17;
                color+=_Glow.rgb*(rim*.6+.15+glint*.7)*_Glow.a;
                if (_Formation>.5)
                {
                    // Keep the facets, centre stone and filigree of the Kim Van mesh.
                    // Small blades need distinct, stable values at the trial camera scale.
                    float h=i.local.y;
                    float ruby=step(1.5,_Formation);
                    float3 metal=lerp(float3(.30,.53,.82),float3(1,.025,.07),ruby);
                    float edge=abs(i.local.x)*47;
                    float facet=saturate(.5+n.x*.6+n.y*.42);
                    float3 blade=metal*(.42+.67*facet)+base*.24;
                    blade+=float3(.71,.84,1)*smoothstep(.62,.91,edge)*.61;
                    blade+=float3(.5,.74,.96)*(.23*spec+.34*glint);
                    float3 bronze=float3(.91,.42,.086)*(.24+.74*facet)+base*.36;
                    float3 handle=float3(.015,.028,.081)+base*.08;
                    float3 fitting=(h>.776 && h<.931)?handle:bronze;
                    if (abs(i.local.x)<.014 && abs(h-.729)<.026)
                        fitting=lerp(float3(.016,.56,1),float3(1,.02,.13),ruby);
                    color=h<.677 && abs(i.local.x)<.029 ? blade : fitting;
                }
                return float4(color,1);
            }
            ENDCG
        }
    }
}
