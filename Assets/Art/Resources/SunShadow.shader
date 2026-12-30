// Dò bóng nắng của thế giới mở, chạy trước khi vẽ cảnh (WorldSun.cs), trên lưới điểm vẽ 24 điểm mỗi mét:
//   0 Cảnh    độ sâu, vật liệu của các ô nền trong khung, kể cả phần ngoài màn hình ở phía mặt trời (vật ở đó đổ bóng vào)
//   1 Hình    thêm nhân vật, quái, điểm hái vào ảnh trên để họ cũng đổ bóng
//   2 Bóng    mỗi điểm đi về phía mặt trời xem có vật chắn không; khe hẹp thì ít sáng trời
//   3 Dọn     điểm lẻ loi giữa đám khác loại thì theo đám đông
//   4 Đèn     đèn đêm (WorldSun.Lamps.cs): mỗi đèn một ô vuông trùm tầm rọi, cộng dồn ánh sáng tới từng điểm, có vật chắn
//             thì tối
//   5 Quầng   quầng sáng của đèn trong sương, phần nằm giữa mắt và điểm đó
// Ảnh ra có hàng 0 ở phía nam (dưới), đọc bằng Load với số thứ tự điểm trừ _SunWindow.xy.
Shader "PhamNhanVanDao/Sun Shadow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Cull Off
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/Art/TheGioi/SunLight.hlsl"

        // hai tam giác của một hình chữ nhật, (0, 0) tới (1, 1)
        float2 Corner(uint id)
        {
            return float2(id == 1u || id == 2u || id == 4u ? 1.0 : 0.0, id == 2u || id == 4u || id == 5u ? 1.0 : 0.0);
        }

        // điểm vẽ (đếm trong cả thế giới) sang toạ độ của ảnh đang vẽ; hàng 0 của ảnh là phía nam ở mọi loại máy
        float4 _SunTarget;      // xy: cỡ ảnh (điểm)
        float4 Place(float2 px)
        {
            float2 clip = (px - _SunWindow.xy) / _SunTarget.xy * 2.0 - 1.0;
            #if UNITY_UV_STARTS_AT_TOP
                clip.y = -clip.y;
            #endif
            return float4(clip, 0.0, 1.0);
        }

        // Đèn đêm: mỗi đèn là một bản (SV_InstanceID) của ô vuông trùm chừng wide mét quanh nó
        #define LAMP_MAX 64         // WorldSun.Lamps.cs, MostLamps
        float4 _LampAt[LAMP_MAX];   // xyz: chỗ của đèn (u, v, d); w: rọi xa nhất (mét)
        float4 _LampRgb[LAMP_MAX];  // rgb: màu nhân độ mạnh lúc này; w: cỡ của đèn (mét)
        float4 _LampWay[LAMP_MAX];  // xyz: hướng rọi (u, v, d), 0 là mọi phía; w: quanh đèn chừng này mét không vật nào chắn,
                                    // số âm: đèn không có quầng

        struct LampVaryings
        {
            float4 positionCS : SV_POSITION;
            nointerpolation uint lamp : TEXCOORD0;
        };

        LampVaryings LampQuad(uint id, uint lamp, float wide, float4 view)
        {
            LampVaryings o;
            float2 at = _LampAt[lamp].xy;
            float2 low = max(floor((at - wide) * SUN_PPU), view.xy);
            float2 high = max(min(ceil((at + wide) * SUN_PPU), view.zw), low);
            o.positionCS = Place(lerp(low, high, Corner(id)));
            o.lamp = lamp;
            return o;
        }

        // độ sâu cảnh −256..256 sang bộ đệm sâu
        float ToBuffer(float d)
        {
            float t = saturate((d + 256.0) / 512.0);
            #if UNITY_REVERSED_Z
                return 1.0 - t;
            #else
                return t;
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Scene"
            Tags { "LightMode" = "SunScene" }
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Texture2D<float4> _DepthTex;
            Texture2D<float4> _FacingTex;
            Texture2D<float4> _MotionTex;
            float4 _Area;           // u, v, rộng, cao (mét màn hình)
            float4 _SunTile;        // x: nửa dải độ sâu; y: 1 khi ô có lớp hướng mặt; z: điểm mỗi mét của ảnh

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texel : TEXCOORD0;
            };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                float2 corner = Corner(id);
                o.positionCS = Place((_Area.xy + corner * _Area.zw) * SUN_PPU);
                o.texel = corner * _Area.zw * SUN_PPU;
                return o;
            }

            float4 Frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                int3 c = int3(int2(floor(i.texel)), 0);
                float d = _DepthTex.Load(c).r * 2.0 * _SunTile.x - _SunTile.x;
                float code = floor(_MotionTex.Load(c).r * 255.0 / 28.0 + 0.5);
                float kind = SUN_SOLID;
                float part = 0.0;
                float4 facing = 0.0;
                if (_SunTile.y > 0.5)
                {
                    facing = _FacingTex.Load(c);
                    float packed = floor(facing.b * 255.0 + 0.5);
                    kind = floor(packed / 64.0);
                    part = (packed - kind * 64.0) / 63.0;
                }
                if (code > 0.5) kind = code < 3.5 ? SUN_WATER : code < 5.5 ? SUN_FALLS : SUN_FIRE;
                depth = ToBuffer(d);
                return float4(d, SunPack(kind, facing), part, _SunTile.y > 0.5 ? SunDepth(kind, facing) : kind > 3.5 ? 0.0 : 2.2);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Sprite"
            Tags { "LightMode" = "SunSprite" }
            ZWrite On
            ZTest LEqual
            // giữ phần ánh sáng (B) của nền phía sau
            ColorMask RG
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Texture2D<float4> _MainTex;
            float4x4 _SunModel;     // hình sang cảnh (u, v, d)
            float4 _SunRect;        // khung hình: góc dưới trái, góc trên phải, đơn vị của hình
            float4 _SunUV;          // khung hình trên ảnh (điểm ảnh)
            float _SunCut;          // độ đục từ chừng này mới là thân

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texel : TEXCOORD0;
                float d : TEXCOORD1;
            };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                float2 corner = Corner(id);
                float3 p = mul(_SunModel, float4(lerp(_SunRect.xy, _SunRect.zw, corner), 0.0, 1.0)).xyz;
                o.positionCS = Place(p.xy * SUN_PPU);
                o.texel = lerp(_SunUV.xy, _SunUV.zw, corner);
                o.d = p.z;
                return o;
            }

            float4 Frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                clip(_MainTex.Load(int3(int2(floor(i.texel)), 0)).a - _SunCut);
                depth = ToBuffer(i.d);
                return float4(i.d, SUN_SPRITE, 0.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Shadow"
            Tags { "LightMode" = "SunShadow" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _SunView;        // phần đang hiện trên màn hình: góc dưới trái, góc trên phải (điểm vẽ)

            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                return Place(lerp(_SunView.xy, _SunView.zw, Corner(id)));
            }

            float4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                float2 p = floor(position.xy) + 0.5 + _SunWindow.xy;
                float4 s = SunScene(p);
                if (s.z <= 0.0) return float4(1.0, 1.0, 0.0, 1.0);
                bool grass = s.y > 1.5 && s.y < 2.5;
                float jitter = SunHash(fmod(floor(p), 4096.0) + 0.37);
                float lit = SunShadow(p, s.x, grass ? 0.35 : 0.16, 160, jitter, 1.0);

                // khe, chân tường: đếm chỗ quanh đó nhô về phía camera
                float near = 0.0;
                [unroll] for (int i = 0; i < 9; i++)
                {
                    float g = float(i) * 2.399;
                    float r = 2.5 + float(i) * 1.7;
                    float gap = s.x - SunScene(p + float2(cos(g), sin(g) * 0.8 + 0.25) * r).x;
                    if (s.y < 0.5) gap -= 0.9 * r / SUN_PPU;
                    near += gap > 0.10 && gap < 1.9 ? 1.0 : 0.0;
                }
                return float4(lit, 1.0 - 0.46 * SunStep(near / 9.0, 5.0), 0.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Clean"
            Tags { "LightMode" = "SunClean" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Texture2D<float4> _SunRawTex;
            float4 _SunView;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                return Place(lerp(_SunView.xy, _SunView.zw, Corner(id)));
            }

            float4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                int2 c = int2(floor(position.xy));
                int2 lo = int2(_SunView.xy - _SunWindow.xy);
                int2 hi = int2(_SunView.zw - _SunWindow.xy) - 1;
                float4 middle = _SunRawTex.Load(int3(c, 0));
                // mỗi điểm theo số đông quanh nó: ngoài nắng (1) hay trong bóng; cuối bóng dài thì bóng nhạt dần (dưới 1)
                float2 sum = middle.x > 0.995 ? float2(1.0, 0.0) : float2(0.0, middle.x);
                [unroll] for (int j = -1; j <= 1; j++)
                    [unroll] for (int i = -1; i <= 1; i++)
                    {
                        float one = _SunRawTex.Load(int3(clamp(c + int2(i, j), lo, hi), 0)).x;
                        sum += one > 0.995 ? float2(1.0, 0.0) : float2(0.0, one);
                    }
                return float4(sum.x > 5.0 ? 1.0 : sum.y / (10.0 - sum.x), middle.y, 0.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Lamps"
            Tags { "LightMode" = "SunLamps" }
            ZWrite Off
            ZTest Always
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _SunView;

            LampVaryings Vert(uint id : SV_VertexID, uint lamp : SV_InstanceID) { return LampQuad(id, lamp, _LampAt[lamp].w, _SunView); }

            // Đi từ điểm p (độ sâu d) tới đèn: gặp vật thì chỉ còn chút sáng dội lại. Vướng sát mép vật thì chỉ tối một
            // phần, không thì đầu bóng của vật thấp bị răng cưa. people = 0: bỏ qua người và quái.
            float Clear(float2 p, float d, float3 to, float far, float people)
            {
                float open = 1.0;
                float last = 0.16;
                // mỗi bước chừng bốn điểm vẽ, đèn ở xa thì bước dài hơn
                int steps = far < 0.3 ? 0 : int(clamp(ceil(far * 6.0), 3.0, 28.0));
                [loop] for (int i = 0; i < steps; i++)
                {
                    float t = 0.16 + (far - 0.16) * (float(i) + 0.5) / float(steps);
                    float reach = abs(to.z) * (t - last);
                    last = t;
                    float4 s = SunScene(p + to.xy * t * SUN_PPU);
                    float behind = d + to.z * t - s.x;
                    bool person = s.y > 6.5;
                    bool thin = (s.y > 1.5 && s.y < 2.5) || (s.y > 3.5 && s.y < 6.5);
                    float deep = saturate((behind - 0.07 - 0.03 * t) / (0.10 + 0.04 * t));
                    if (!thin && deep > 0.0 && behind - reach < (person ? 0.5 * people : s.w) && (people > 0.5 || !person))
                    {
                        // tán lá để lọt chút sáng
                        open = min(open, lerp(1.0, s.y > 0.5 && s.y < 1.5 ? 0.35 : 0.10, deep));
                        if (deep > 0.99) break;
                    }
                }
                return open;
            }

            // Hướng mặt của người, quái: hình phẳng, phồng tròn theo hình bao
            float3 Round(float2 p)
            {
                float2 lean = 0.0;
                [unroll] for (int i = 1; i <= 3; i++)
                {
                    float r = float(i) * 1.8;
                    lean.x += (SunScene(p - float2(r, 0.0)).y > 6.5 ? 1.0 : 0.0) - (SunScene(p + float2(r, 0.0)).y > 6.5 ? 1.0 : 0.0);
                    lean.y += (SunScene(p - float2(0.0, r)).y > 6.5 ? 1.0 : 0.0) - (SunScene(p + float2(0.0, r)).y > 6.5 ? 1.0 : 0.0);
                }
                lean /= 3.0;
                return normalize(float3(lean.x * 1.1, -0.62, 0.52 + lean.y * 0.5));
            }

            float4 Frag(LampVaryings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float4 s = SunScene(p);
                float4 at = _LampAt[i.lamp];
                float4 rgb = _LampRgb[i.lamp];
                float4 way = _LampWay[i.lamp];
                float size = rgb.w;
                float3 light = 0.0;
                float3 to = at.xyz - float3(p / SUN_PPU, s.x);
                float far = max(length(to), 0.02);
                if (s.z > 0.0 && far < at.w)
                {
                    to /= far;
                    float kind = floor(s.y + 0.001);
                    bool person = kind > 6.5;
                    float3 n = person ? Round(p) : SunUnpack(s.y, kind);
                    float turn = dot(SunView(n), to);
                    // lá, cỏ mỏng và người thì sáng cả phần quay đi; tường, đất thì phải quay về phía đèn
                    if (person) turn = turn * 0.62 + 0.36;
                    else if (kind > 0.5 && kind < 2.5) turn = turn * 0.60 + 0.38;
                    else turn = turn * 0.86 + 0.16;
                    turn = saturate(turn);
                    if (dot(way.xyz, way.xyz) > 0.5) turn *= saturate(0.28 - dot(way.xyz, to));
                    float edge = 1.0 - far * far / (at.w * at.w);
                    float fall = 0.15 * size * size / (far * far + 0.35 + 0.05 * size * size) * edge * edge;
                    if (turn * fall * max(rgb.r, max(rgb.g, rgb.b)) > 0.0015)
                        light = rgb.rgb * (turn * fall * Clear(p, s.x, to, far - abs(way.w), person ? 0.0 : 1.0));
                }
                return float4(light, 0.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Haze"
            Tags { "LightMode" = "SunHaze" }
            ZWrite Off
            ZTest Always
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _SunView;

            // quầng rộng chừng này mét; cửa sổ (đèn có hướng) và dung nham (w âm) không có quầng
            float Wide(uint lamp)
            {
                float4 way = _LampWay[lamp];
                return dot(way.xyz, way.xyz) > 0.5 || way.w < 0.0 ? 0.0 : min(_LampAt[lamp].w, 0.7 + 0.95 * _LampRgb[lamp].w);
            }

            LampVaryings Vert(uint id : SV_VertexID, uint lamp : SV_InstanceID) { return LampQuad(id, lamp, Wide(lamp), _SunView); }

            // phần sương giữa mắt và điểm này được đèn rọi: tích phân 1 / r² dọc tia nhìn
            float4 Frag(LampVaryings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float4 at = _LampAt[i.lamp];
                float4 rgb = _LampRgb[i.lamp];
                float h = length(p / SUN_PPU - at.xy);
                float edge = saturate(1.0 - h / max(Wide(i.lamp), 0.01));
                float soft = sqrt(h * h + 0.03 + 0.012 * rgb.w * rgb.w);
                float seen = atan((SunScene(p).x - at.z) / soft) + 1.5708;
                return float4(rgb.rgb * (0.0056 * rgb.w * seen / soft * edge * edge), 0.0);
            }
            ENDHLSL
        }
    }
}
