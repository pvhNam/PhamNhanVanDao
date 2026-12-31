Shader "ThanhHuyenTong/ImperialEdict"
{
    Properties
    {
        [PerRendererData] _MainTex ("Gaze", 2D) = "white" {}
        _DragonTex ("Kim Long", 2D) = "black" {}
        _WheelTex ("Seal", 2D) = "black" {}
        _Phase ("Cast", Range(0,1)) = 0
    }
    SubShader
    {
        // Same render queue as UI/Default so the child captions stay in front.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off ZTest [unity_GUIZTestMode] Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _DragonTex, _WheelTex;
            float _Phase;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(appdata_img v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                return o;
            }

            float4 art(sampler2D tex, float2 uv)
            {
                float4 c=tex2D(tex,saturate(float2(uv.x,1.-uv.y)));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=LinearToGammaSpace(c.rgb);
                #endif
                return c;
            }

            // BEGIN EDICT
            float glint(float2 d)
            {
                return exp(-length(d)*.073)+.78*exp(-abs(d.x)*.019-abs(d.y)*.56);
            }

            float4 edictArt(float2 uv, float t)
            {
                float2 p=floor((uv-.5)*float2(1440.,300.))+.5;
                float unfold=smoothstep(0.,.17,t)*(1.-smoothstep(.80,1.,t));
                float rim=147.*unfold-abs(p.y);
                float draw=smoothstep(.01,.26,t);
                float roar=smoothstep(.23,.51,t);
                float flare=exp(-abs(t-.44)*13.);
                float3 gold=float3(1.,.62,.19);
                float3 fire=float3(1.,.28,.025);

                // Three depths: distant revolving seal, two duelling profiles and a hot edge.
                float a=t*.62;
                float2 rot=float2(p.x*cos(a)-p.y*sin(a),p.x*sin(a)+p.y*cos(a));
                float4 seal=art(_WheelTex,rot/(530.-100.*draw)+.5);
                float3 ink=float3(.037,.028,.09)+float3(.24,.041,.015)*smoothstep(55.,260.,length(p));
                ink+=gold*seal.a*(.11+.34*smoothstep(78.,190.,length(p)));
                ink+=fire*flare*.14;
                float slant=p.x+.236*p.y;
                float seam=abs(slant)-308.;
                float2 face=(p-float2(-499.-159.*(1.-draw)+24.*t,4.))/(.53+.15*t+.05*flare);
                float3 eyes=art(_MainTex,(face+float2(840.,463.))/float2(1672.,941.)).rgb;
                eyes+=float3(1.,.74,.29)*(.26+1.9*flare)*glint(float2(abs(face.x)-162.,face.y));
                float2 head=(p-float2(552.+189.*(1.-draw)-16.*t,-4.-32.*roar))
                           /float2(-466.-45.*t,466.+45.*t)+.5;
                float jaw=floor(3.99*roar*(1.-.7*smoothstep(.69,.94,t)));
                float row=floor(jaw*.5);
                float4 dragon=art(_DragonTex,(float2(jaw-2.*row,row)+clamp(head,.003,.997))*.5);
                dragon.a*=step(max(abs(head.x-.5),abs(head.y-.5)),.5);
                float3 scales=lerp(float3(.20,.043,.028),dragon.rgb,dragon.a);
                scales+=gold*(.55+1.35*flare)*glint((head-float2(.68,.484))*461.);
                float3 rgb=lerp(ink,lerp(eyes,scales,step(0.,p.x)),smoothstep(0.,3.,seam));
                rgb*=1.-.46*smoothstep(79.,150.,abs(p.y));
                rgb+=fire*(.65+.27*flare)*exp(-abs(seam)*.072);
                rgb+=gold*(step(abs(seam),2.)+.5*step(abs(seam+9.),1.));

                float2 motes=p+float2(t*118.,t*208.);
                float2 cell=floor(motes/float2(61.,39.));
                float rnd=frac(dot(cell,float2(.71231,.19373))+cell.x*cell.y*.071);
                float2 dust=frac(motes/float2(61.,39.))-.15-.7*float2(rnd,frac(31.*rnd));
                rgb+=gold*step(.42,rnd)*exp(-length(dust*float2(28.,21.)))*smoothstep(73.,174.,length(p));
                float ornament=abs(p.x)+abs(p.y-73.);
                rgb+=gold*(step(ornament,6.)+step(abs(p.y-73.),1.)*step(10.,abs(p.x))*(1.-smoothstep(23.,175.,abs(p.x))));
                rgb+=gold*glint(float2(abs(p.x)-310.,p.y-147.+294.*t))*.78;
                rgb+=gold*(1.25*step(abs(rim),2.)+.65*step(abs(rim-7.),1.));
                rgb+=fire*.67*exp(-abs(rim)*.09);
                return float4(rgb,smoothstep(-3.,0.,rim)*smoothstep(0.,.034,unfold));
            }
            // END EDICT

            float4 frag(Varyings i):SV_Target
            {
                float4 c=edictArt(float2(i.uv.x,1.-i.uv.y),_Phase);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
