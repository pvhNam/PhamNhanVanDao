// Dò bóng nắng của thế giới mở, chạy trước khi vẽ cảnh (WorldSun.cs), trên lưới điểm vẽ 24 điểm mỗi mét:
//   0 Cảnh    độ sâu, vật liệu của các ô nền trong khung, kể cả phần ngoài màn hình ở phía mặt trời (vật ở đó đổ bóng vào)
//   1 Hình    thêm nhân vật, quái, điểm hái vào ảnh trên để họ cũng đổ bóng
//   2 Bóng    mỗi điểm đi về phía mặt trời xem có vật chắn không; khe hẹp thì ít sáng trời
//   3 Dọn     điểm lẻ loi giữa đám khác loại thì theo đám đông; nhân thêm bóng mây, tính sương
//   4 Đèn     đèn đêm (WorldSun.Lamps.cs): mỗi đèn một ô vuông trùm tầm rọi, cộng dồn ánh sáng tới từng điểm, có vật chắn
//             thì tối
//   5 Quầng   quầng sáng của đèn trong sương, phần nằm giữa mắt và điểm đó
//   6 Màu     màu gốc của các ô nền trong khung, để mặt nước soi (WorldSun.Mirror.cs)
//   7 Hình    màu của người, quái, chồng lên ảnh trên
//   8 Soi     mỗi điểm nước dò theo tia dội lên xem soi thấy vật nào, chiếu sáng vật đó
//   9 Vệt     vệt đèn đêm kéo dài trên mặt nước, cộng dồn
//  10 Cỏ      từng bụi cỏ mọc trên thảm cỏ, lay theo gió, rẽ ra quanh chân người và quái (WorldSun.Grass.cs)
//  11 Đom đóm, 12 quầng sáng của đom đóm (WorldSun.Air.cs)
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
        #include "Assets/Art/TheGioi/WaterMirror.hlsl"
        #include "Assets/Art/TheGioi/WorldAir.hlsl"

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
                float4 motion = _MotionTex.Load(c);
                float code = floor(motion.r * 255.0 / 28.0 + 0.5);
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
                bool water = code > 0.5 && code < 3.5;
                return float4(d, water ? SunPackWater(code, motion.b > 0.002) : SunPack(kind, facing), part, _SunTile.y > 0.5 ? SunDepth(kind, facing) : kind > 3.5 ? 0.0 : 2.2);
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
                float lit = sum.x > 5.0 ? 1.0 : sum.y / (10.0 - sum.x);
                float2 p = floor(position.xy) + 0.5 + _SunWindow.xy;
                float4 s = SunScene(p);
                return float4(lit * SunCloud(float3(p / SUN_PPU, s.x), p), middle.y, SunFog(p, s.x, s.y), 1.0);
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

        // Mặt nước soi bóng (WorldSun.Mirror.cs): bốn lượt dưới đây chạy sau đèn, trên cùng lưới điểm
        Pass
        {
            Name "Mirror Hue"
            Tags { "LightMode" = "SunMirrorHue" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Texture2D<float4> _PlainTex;
            Texture2D<float4> _LampTex;
            float4 _Area;
            float4 _SunTile;        // y: 1 khi ô có lớp ánh sáng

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

            // rgb: màu gốc, a = 0; chỗ đang tự sáng thì rgb là màu ánh sáng, a là độ mạnh
            float4 Frag(Varyings i) : SV_Target
            {
                int3 c = int3(int2(floor(i.texel)), 0);
                float4 color = float4(_SunTile.y > 0.5 ? _PlainTex.Load(c).rgb : 0.0, 0.0);
                float3 glow = _LampTex.Load(c).rgb;
                float top = max(glow.r, max(glow.g, glow.b));
                if (top * _MirrorGlow.x > 0.06) color = float4(glow / top, top);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Mirror Sprite"
            Tags { "LightMode" = "SunMirrorSprite" }
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Texture2D<float4> _MainTex;
            float4x4 _SunModel;
            float4 _SunRect;
            float4 _SunUV;
            float _SunCut;
            float4 _SunTint;        // rgb: màu riêng của hình; w: áo của nhân vật chính (như _Robe trong AirborneHero.shader)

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

            float3 Dye(float3 color, float robe)
            {
                float3 cloth = SunToDisplay(color);
                float mask = smoothstep(0.045, 0.16, cloth.b - cloth.r) * smoothstep(0.012, 0.09, cloth.g - cloth.r);
                float v = max(cloth.b, cloth.g);
                float3 dye = robe < 1.5 ? float3(1.0, 0.15, 0.12) : robe < 2.5 ? float3(0.18, 1.0, 0.58)
                    : robe < 3.5 ? float3(0.77, 0.32, 1.0) : float3(0.94, 0.98, 1.0);
                float3 woven = dye * (robe > 3.5 ? pow(max(v, 0.0), 0.66) : v);
                woven = lerp(woven, float3(1.0, 1.0, 1.0), smoothstep(0.65, 0.98, v) * 0.58);
                return lerp(color, SunToLinear(woven), mask);
            }

            float4 Frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                // hình người, quái mịn hơn lưới này: lấy trung bình cả điểm vẽ, không thì mắt, viền nhấp nháy khi đi
                float2 wide = abs(float2(ddx(i.texel.x), ddy(i.texel.y))) / 3.0;
                float3 sum = 0.0;
                float count = 0.0;
                [unroll] for (int y = -1; y <= 1; y++)
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        float4 one = _MainTex.Load(int3(int2(floor(i.texel + float2(x, y) * wide)), 0));
                        if (one.a >= _SunCut) { sum += one.rgb; count += 1.0; }
                    }
                clip(_MainTex.Load(int3(int2(floor(i.texel)), 0)).a - _SunCut);
                depth = ToBuffer(i.d);
                float3 color = sum / max(count, 1.0);
                if (_SunTint.w > 0.5) color = Dye(color, _SunTint.w);
                return float4(color * _SunTint.rgb, 0.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Mirror"
            Tags { "LightMode" = "SunMirror" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _SunView;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                return Place(lerp(_SunView.xy, _SunView.zw, Corner(id)));
            }

            // Camera chúc 30° nên tia nhìn dội khỏi mặt nước đi thẳng lên trên màn hình: lên một mét màn hình thì sâu thêm
            // 0,577 m. Dò dọc cột điểm đó, gặp vật đầu tiên thì nước soi vật ấy.
            // Ra: rgb là thứ mặt nước soi (vật, trời, mây, trăng), a là phủ lên màu nước chừng nào
            #define MIRROR_SLOPE (0.57735027 / SUN_PPU)
            #define MIRROR_ROWS 456.0       // vật nằm cao hơn chỗ nước này tới 19 m trên màn hình

            // Vật ở hàng n phía trên có chắn tia không; gap: tia đã đi thêm mấy hàng từ lần hỏi trước. Tia đi sau lưng người
            // thì chỗ ấy ảnh không có gì để hỏi (người che mất): hỏi ngay bên cạnh, side là lệch sang bao nhiêu điểm.
            bool Meets(float2 p, float d, float n, float gap, out float side)
            {
                side = 0.0;
                float4 s = SunScene(p + float2(0.0, n));
                float behind = d + MIRROR_SLOPE * n - s.x;
                // mặt nước khác (suối đổ vào sông, chênh vài phân) không phải vật để soi
                float thick = abs(s.y - SUN_WATER) < 0.5 ? -1000.0 : s.w + 0.05;
                if (s.y > 6.5)
                {
                    // hình đứng ngả ngược chiều tia nên tia lướt qua nhanh gấp đôi: bước dài thì nới ra, dò lại từng hàng sau
                    thick = 0.06 + (gap > 1.5 ? MIRROR_SLOPE * gap : 0.0);
                    if (behind - MIRROR_SLOPE * gap >= thick)
                    {
                        side = 27.0;
                        s = SunScene(p + float2(side, n));
                        if (s.y > 6.5) { side = -27.0; s = SunScene(p + float2(side, n)); }
                        behind = d + MIRROR_SLOPE * n - s.x;
                        thick = s.y > 6.5 ? -1000.0 : s.w + 0.05;
                    }
                }
                return behind > 0.03 && behind - MIRROR_SLOPE * gap < thick;
            }

            float4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                float2 p = floor(position.xy) + 0.5 + _SunWindow.xy;
                float4 s = SunScene(p);
                float4 seen = 0.0;
                if (abs(s.y - SUN_WATER) < 0.5 && s.z > 0.0)
                {
                    float calm, band = SunWaterBand(s.y, calm);
                    float2 at = p, away = MirrorRipple(p, calm);
                    // chỗ lệch tới không phải mặt nước thì soi thẳng
                    float4 moved = SunScene(p + away);
                    if (abs(moved.y - SUN_WATER) < 0.5 && moved.z > 0.0) { p += away; s = moved; }
                    float rows = min(_SunWindow.y + _SunWindow.w - p.y - 1.0, MIRROR_ROWS);
                    float n = 0.0, last = 0.0, found = 0.0, side = 0.0;
                    [loop] for (int i = 0; i < 90 && n < rows; i++)
                    {
                        last = n;
                        n += min(1.0 + floor(n / 14.0), 9.0);
                        if (Meets(p, s.x, n, n - last, side))
                        {
                            // lùi lại tìm đúng hàng đầu tiên, để hình soi nét tới từng điểm
                            float other = 0.0;
                            [loop] for (float k = last + 1.0; k <= n; k += 1.0)
                                if (Meets(p, s.x, k, 1.0, other)) { found = k; break; }
                            if (found > 0.0) side = other;
                            else if (SunScene(p + float2(side, n)).y < 6.5) found = n;
                            // tia chỉ đi sát sau lưng người: đi tiếp
                            if (found > 0.0) break;
                        }
                    }
                    if (found > 0.0)
                    {
                        float2 q = p + float2(side, found);
                        float4 there = SunScene(q);
                        float4 hue = _MirrorHueTex.Load(int3(int2(floor(q - _SunWindow.xy)), 0));
                        float kind = floor(there.y + 0.001);
                        float3 light;
                        if (kind > 6.5)
                            light = (_SunSky.rgb * 0.82 + _SunBounce.rgb * 0.24) * 1.25 + _SunColor.rgb * 0.55;
                        else if (kind > 5.5)
                            light = 1.05 / max(_SunGrade.z, 0.1);
                        else
                            light = SunOn(SunUnpack(there.y, kind), kind, SunShadow(q, there.x, 0.2, 30, 0.5, 1.0) * SunCloud(float3(q / SUN_PPU, there.x), q), 0.9);
                        // tia đi từ dưới lên mà mặt ấy quay lên trời: soi thấy gầm cầu, mặt dưới tán lá, tối hơn
                        float under = kind > 5.5 ? 0.0 : dot(SunUnpack(there.y, kind), float3(0.0, 0.8660254, 0.5));
                        light *= under > 0.0 ? (kind > 0.5 && kind < 2.5 ? 0.62 : 0.26) : 0.9;
                        if (_LampOn.x > 0.5)
                        {
                            // đèn chỉ tính cho phần đang hiện: sát mép trên màn hình thì nhạt dần, cuộn tới không bật lên
                            float3 lamp, haze;
                            LampLight(q, lamp, haze);
                            light += lamp * saturate((_SunView.w - q.y) / 36.0);
                        }
                        seen.rgb = hue.a > 0.0 ? hue.rgb * (hue.a * _MirrorGlow.x) : hue.rgb * light;
                        // cuối tầm dò và sát mép ảnh thì nhạt dần vào trời
                        float left = min(MIRROR_ROWS - found, _SunWindow.y + _SunWindow.w - q.y);
                        seen.a = floor(saturate(left / 40.0) * 6.0 + 0.5) / 6.0;
                        seen.rgb *= seen.a;
                    }
                    seen = float4(seen.rgb + MirrorSky(at, away) * (1.0 - seen.a), MirrorShare(at, band, calm, seen.a));
                }
                return seen;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Mirror Lamps"
            Tags { "LightMode" = "SunMirrorLamps" }
            ZWrite Off
            ZTest Always
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _SunView;

            // Vệt đèn dưới nước dài về phía người nhìn: nằm trong khoảng 22 m dưới đèn, hẹp hai bên
            LampVaryings Vert(uint id : SV_VertexID, uint lamp : SV_InstanceID)
            {
                LampVaryings o;
                float2 at = _LampAt[lamp].xy;
                // dung nham sáng cả mặt (w âm), không phải một ngọn đèn: không có vệt
                float wide = _LampWay[lamp].w < 0.0 ? -100.0 : 0.5 + 0.40 * _LampRgb[lamp].w;
                float2 low = max(floor((at - float2(wide, 22.0)) * SUN_PPU), _SunView.xy);
                float2 high = max(min(ceil((at + float2(wide, 0.0)) * SUN_PPU), _SunView.zw), low);
                if (wide < 0.0) high = low;
                o.positionCS = Place(lerp(low, high, Corner(id)));
                o.lamp = lamp;
                return o;
            }

            float4 Frag(LampVaryings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float4 s = SunScene(p);
                float4 at = _LampAt[i.lamp];
                float4 rgb = _LampRgb[i.lamp];
                float3 light = 0.0;
                if (abs(s.y - SUN_WATER) < 0.5 && s.z > 0.0)
                {
                    // bóng đèn dưới mặt nước nằm thấp hơn đèn 1,732 lần chênh cao
                    float calm, band = SunWaterBand(s.y, calm);
                    p += MirrorRipple(p, calm);
                    float2 spot = p / SUN_PPU;
                    float tall = (0.8660254 * at.y - 0.5 * at.z) - (0.8660254 * spot.y - 0.5 * s.x);
                    float below = at.y - 1.7320508 * tall - spot.y;     // chỗ này gần người nhìn hơn bóng đèn chừng này mét
                    float side = abs(spot.x - at.x);
                    float size = rgb.w;
                    float wide = 0.10 + 0.09 * size + 0.05 * max(below, 0.0);
                    float along = below > 0.0 ? exp(-below / (0.6 + 0.55 * size)) : exp(below / 0.22);
                    // vỡ thành từng khúc ngang theo gợn, càng xa bóng đèn càng thưa
                    float broken = SunNoise(p * float2(0.075, 0.50) + float2(0.35, 1.3) * _MirrorGlow.y);
                    float power = tall < 0.05 ? 0.0 : along * saturate(1.35 - 1.35 * side / wide) / (1.0 + 0.10 * tall)
                        * saturate((broken - 0.62 + 0.75 * along) * 5.0);
                    power = floor(power * 6.0 + 0.5) / 6.0;
                    if (power > 0.01)
                    {
                        // vật đứng giữa đèn và chỗ nước này thì không có vệt
                        float3 to = at.xyz - float3(spot, s.x);
                        float far = length(to);
                        to /= far;
                        float clear = 1.0;
                        [loop] for (int k = 0; k < 14; k++)
                        {
                            float t = 0.25 + (far - abs(_LampWay[i.lamp].w) - 0.25) * (float(k) + 0.5) / 14.0;
                            float4 b = SunScene(p + to.xy * t * SUN_PPU);
                            float behind = s.x + to.z * t - b.x;
                            if (t > 0.25 && behind > 0.12 && behind < b.w && b.y < 3.5) { clear = 0.0; break; }
                        }
                        light = rgb.rgb * (power * clear * 0.75);
                    }
                }
                return float4(light, 0.0);
            }
            ENDHLSL
        }

        // ---- Cỏ, đom đóm (WorldSun.Grass.cs, WorldSun.Air.cs): ảnh _GrassTex, nền đọc rồi vẽ đè lên chỗ đó

        Pass
        {
            Name "Grass"
            Tags { "LightMode" = "SunGrassField" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #define PRESS_MAX 64                // WorldSun.Grass.cs, MostPresses
            Texture2D<float4> _GrassArt;        // tám hình bụi cỏ 17 x 16 điểm xếp ngang, 0 trống, 1 tới 5 từ tối tới sáng
            float4 _GrassGrid;                  // xy: ô cỏ ở góc dưới trái; zw: số ô ngang, dọc
            float4 _GrassWind;                  // x: đồng hồ của gió (giây), y: gió mạnh chừng nào, z: số chỗ đang bị rẽ
            float4 _GrassPress[PRESS_MAX];      // xyz: chỗ chân (u, v, d); w: bán kính (mét)
            float4 _GrassPush[PRESS_MAX];       // x: đẩy ra mạnh chừng nào, âm là đang bật trở lại; y: ép rạp xuống; z: phần giữa rạp hẳn

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float4 root : TEXCOORD0;    // xy: gốc bụi (điểm vẽ); z: độ sâu; w: hạt giống
                nointerpolation float4 tip : TEXCOORD1;     // x: ngọn lệch ngang (điểm), y: cao (điểm), z: sáng thêm vì gió
                nointerpolation float3 hue : TEXCOORD2;
                nointerpolation float3 shape : TEXCOORD3;   // x: hình thứ mấy, y: hình đó cao mấy điểm, z: chỗ hoa
            };

            Varyings Vert(uint id : SV_VertexID, uint tuft : SV_InstanceID)
            {
                Varyings o;
                o.positionCS = float4(2.0, 2.0, 0.0, 1.0);
                o.root = 0.0;
                o.tip = 0.0;
                o.hue = 0.0;
                o.shape = 0.0;
                // hàng phía bắc vẽ trước: bụi phía nam đè lên
                uint across = uint(_GrassGrid.z);
                float2 cell = _GrassGrid.xy + float2(tuft % across, _GrassGrid.w - 1.0 - float(tuft / across));
                float2 tag = fmod(cell + 8192.0, 4096.0);
                float seed = SunHash(tag + 0.19);
                float2 root = cell * GRASS_CELL + floor(GRASS_CELL * float2(SunHash(tag + 3.7), SunHash(tag + 9.1))) + 0.5;

                // cỏ mọc thành từng đám: giữa đám cao, ra mép thấp dần; ngoài đám lác đác vài bụi lùn
                float field = 0.66 * SunNoise(root * float2(0.0085, 0.0155) + 40.0) + 0.34 * SunNoise(root * float2(0.031, 0.056));
                float tall = smoothstep(0.43, 0.62, field);
                if (seed > 0.05 + 1.05 * tall) return o;
                float3 hue = 0.0;
                if (!SunInside(root) || Meadow(root, hue) < 0.5) return o;
                // quanh đó cũng phải là cỏ: mặt đường, bậc, bờ nước, chân công trình để lộ hẳn
                float near = Meadow(root + float2(-8.0, 1.0), hue) + Meadow(root + float2(8.0, -1.0), hue)
                           + Meadow(root + float2(1.0, 7.0), hue) + Meadow(root + float2(-1.0, -6.0), hue);
                float far = Meadow(root + float2(-15.0, -4.0), hue) + Meadow(root + float2(15.0, 4.0), hue)
                          + Meadow(root + float2(-4.0, 13.0), hue) + Meadow(root + float2(4.0, -10.0), hue);
                if (near < 3.5) return o;
                // bốn hình cao, hai hình vừa, hai hình lùn
                float big = tall * lerp(0.62, 1.0, SunHash(tag + 5.3)) * (0.25 + 0.75 * far * 0.25);
                // sát mép đường, bậc ở phía bắc: chỉ mọc bụi thấp, ngọn không phủ lên lối đi
                float3 none = 0.0;
                if (Meadow(root + float2(0.0, 12.0), none) + Meadow(root + float2(5.0, 12.0), none) < 1.5) big = min(big, 0.2);
                else if (Meadow(root + float2(0.0, 17.0), none) + Meadow(root + float2(6.0, 17.0), none) < 1.5) big = min(big, 0.5);
                float pick = SunHash(tag + 6.1);
                float art = big > 0.60 ? floor(pick * 4.0) : big > 0.30 ? 4.0 + floor(pick * 2.0) : 6.0 + floor(pick * 2.0);
                o.shape = float3(art, art < 3.5 ? 16.0 : art < 5.5 ? 11.0 : art < 6.5 ? 7.0 : 6.0, art < 0.5 ? 7.0 : art < 1.5 ? 6.0 : art < 2.5 ? 12.0 : 5.0);
                float height = o.shape.y / SUN_PPU;

                // gió từ tây sang: cả đám rạp theo từng đợt sóng, thêm chút rung riêng của từng bụi
                float t = _GrassWind.x;
                float2 at = root / SUN_PPU;
                float wave = SunNoise(at * float2(0.34, 0.62) - float2(1.15, 0.18) * t);
                float gust = saturate(wave * 1.5 - 0.38) * (0.62 + 0.38 * sin(t * 0.55 - at.x * 0.06));
                float2 lean = float2(0.10 + 0.62 * gust + 0.10 * sin(t * 3.1 + seed * 40.0), 0.0) * _GrassWind.y;

                // rẽ ra hai bên chân người, quái
                float depth = SunScene(root).x;
                float flat_ = 0.0;
                float2 push = 0.0;
                for (int i = 0; i < int(_GrassWind.z); i++)
                {
                    float2 away = (at - _GrassPress[i].xy) * float2(1.0, 2.0);
                    float r = length(away) / _GrassPress[i].w;
                    // chân đang ở trên không, hay ở bậc khác, thì không động tới cỏ
                    if (r > 1.0 || abs(depth - 1.7320508 * (at.y - _GrassPress[i].y) - _GrassPress[i].z) > 0.55) continue;
                    float w = 1.0 - smoothstep(_GrassPush[i].z, 1.0, r);
                    push += away / max(r * _GrassPress[i].w, 0.05) * (w * _GrassPush[i].x);
                    flat_ = max(flat_, w * _GrassPush[i].y);
                }
                float force = length(push);
                push *= min(force, 1.0) / max(force, 0.001);
                lean = lerp(lean, 0.0, min(force, 1.0)) + push * 0.96;
                float bent = length(lean);
                if (bent > 0.96) { lean *= 0.96 / bent; bent = 0.96; }
                // cọng nghiêng trong không gian rồi mới chiếu lên màn hình: nghiêng về camera thì thấp xuống
                float up = 0.5 * lean.y + sqrt(1.0 - bent * bent);
                up = max(up * (1.0 - 0.85 * flat_), 0.16);
                o.root = float4(root, depth, seed);
                o.tip = float4(floor(lean.x * (1.0 - 0.35 * flat_) * height * SUN_PPU + 0.5), max(floor(min(up, 1.0) * height * SUN_PPU + 0.5), 1.0), gust * (1.0 - min(force, 1.0)), tall);
                o.hue = hue / (1.0 + near + far);
                float2 low = root + float2(min(o.tip.x, 0.0) - 9.0, -1.0);
                float2 high = root + float2(max(o.tip.x, 0.0) + 9.0, o.tip.y + 1.0);
                o.positionCS = Place(lerp(floor(low), ceil(high), Corner(id)));
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float2 q = floor(p - i.root.xy + 0.5);
                // hình vẽ sẵn, dời từng hàng theo chỗ ngọn lệch, bớt hàng khi rạp xuống
                float row = floor((q.y + 0.5) * i.shape.y / i.tip.y);
                clip(min(q.y + 0.5, 15.5 - row));
                float x = q.x + 8.0 - floor(i.tip.x * pow(saturate(row / i.shape.y), 1.6) + 0.5);
                clip(min(x + 0.5, 16.5 - x));
                float tone = floor(_GrassArt.Load(int3(int(i.shape.x) * 17 + int(x), int(row), 0)).r * 5.1 + 0.5);
                // vài bụi cao có hoa nhỏ ở ngọn
                float kind = frac(i.root.w * 57.0);
                float2 f = float2(x - i.shape.z, i.shape.y - 1.0 - row);
                bool bloom = kind < 0.07 && i.shape.x < 3.5 && f.x >= 0.0 && f.x <= 1.0 && f.y >= 0.0 && f.y <= 1.0;
                clip(bloom ? 1.0 : tone - 0.5);
                float3 color = i.hue * (tone < 1.5 ? float3(0.29, 0.35, 0.62) : tone < 2.5 ? float3(0.48, 0.57, 0.74) : tone < 3.5 ? float3(0.86, 0.90, 0.86)
                    : tone < 4.5 ? float3(1.48, 1.34, 1.04) : float3(2.20, 1.68, 1.30));
                if (tone > 3.5) color *= 1.0 + 0.45 * i.tip.z;
                if (bloom) color = (kind < 0.025 ? float3(0.86, 0.84, 0.74) : kind < 0.05 ? float3(0.90, 0.62, 0.10) : float3(0.56, 0.34, 0.78)) * (f.y < 0.5 ? 1.0 : 0.70);
                float rel = i.root.z - 0.57735027 * max(q.y, 0.0) / SUN_PPU - SunScene(p).x;
                clip(q.y > 0.5 ? -0.004 - rel : 0.1 - rel);
                return float4(color, min(rel, -0.01));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Fireflies"
            Tags { "LightMode" = "SunFireflies" }
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float4 at : TEXCOORD0;      // xy: điểm vẽ; z: độ sâu; w: độ sáng
                nointerpolation float3 tint : TEXCOORD1;
            };

            Varyings Vert(uint id : SV_VertexID, uint fly : SV_InstanceID)
            {
                Varyings o;
                float3 at;
                float power = Firefly(fly, at, o.tint);
                float2 px = floor(at.xy * SUN_PPU) + 0.5;
                o.at = float4(px, at.z, power);
                o.positionCS = power > 0.1 ? Place(px + (Corner(id) * 2.0 - 1.0) * 1.5) : float4(2.0, 2.0, 0.0, 1.0);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float2 q = abs(p - i.at.xy);
                float rel = i.at.z - SunScene(p).x;
                // sáng nhất thì hiện thành dấu cộng, yếu thì một điểm
                clip(min(-0.004 - rel, (i.at.w > 0.62 ? 1.5 : 0.5) - q.x - q.y));
                float3 color = q.x + q.y < 0.5 ? lerp(i.tint, 1.0, 0.55 * i.at.w) : i.tint * 0.62;
                return float4(color, rel - GLOWING);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Firefly Glow"
            Tags { "LightMode" = "SunFireflyGlow" }
            ZWrite Off
            ZTest Always
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #define GLOW_WIDE 21.0

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float4 at : TEXCOORD0;
                nointerpolation float3 tint : TEXCOORD1;
            };

            Varyings Vert(uint id : SV_VertexID, uint fly : SV_InstanceID)
            {
                Varyings o;
                float3 at;
                float power = Firefly(fly, at, o.tint);
                float2 px = floor(at.xy * SUN_PPU) + 0.5;
                o.at = float4(px, at.z, power);
                o.positionCS = power > 0.02 ? Place(px + (Corner(id) * 2.0 - 1.0) * GLOW_WIDE) : float4(2.0, 2.0, 0.0, 1.0);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor(i.positionCS.xy) + 0.5 + _SunWindow.xy;
                float edge = saturate(1.0 - length(p - i.at.xy) / GLOW_WIDE);
                // vật đứng trước con đom đóm thì che quầng của nó
                float open = smoothstep(-0.6, 0.1, SunScene(p).x - i.at.z);
                return float4(i.tint * (0.085 * i.at.w * edge * edge * open), 0.0);
            }
            ENDHLSL
        }
    }
}
