// Ánh sáng theo giờ của thế giới mở: hướng nắng, bóng đổ, màu trời, phối màu. WorldSun.cs đặt các biến ở đây mỗi khung
// hình; vùng nào chưa có lớp ánh sáng (ảnh G_, N_ của Tools/Blender/pixel_sang.py) thì _SunSky.w = 0 và mọi thứ vẽ như cũ.
//
// Hướng thế giới: x đông, y bắc, z lên trời. Màn hình: u = x, v = 0,5 y + 0,866 z, độ sâu d = 0,866 y − 0,5 z (mét).
// Mọi phép dò bóng chạy trên lưới điểm vẽ của cảnh (24 điểm mỗi mét) nên mép bóng là bậc điểm, không mờ nhoè.
#ifndef PNVD_SUN_LIGHT_INCLUDED
#define PNVD_SUN_LIGHT_INCLUDED

#define SUN_PPU 24.0
#define SUN_GROUND 0.0      // vật liệu của một điểm: đất, tán lá, cỏ hoa thấp, vật cứng, nước, thác, vật tự sáng, sprite
#define SUN_LEAF 1.0
#define SUN_GRASS 2.0
#define SUN_SOLID 3.0
#define SUN_WATER 4.0
#define SUN_FALLS 5.0
#define SUN_FIRE 6.0
#define SUN_SPRITE 7.0

float4 _SunDir;             // xyz: hướng tới mặt trời hoặc mặt trăng; w: dò bóng xa nhất (mét)
float4 _SunColor;           // rgb: màu nắng (tuyến tính); w: 0 ngày, 1 đêm
float4 _SunSky;             // rgb: ánh sáng từ bầu trời; w: 1 khi trên màn hình có vùng dùng ánh sáng này
float4 _SunBounce;          // rgb: ánh sáng hắt từ mặt đất lên; w: 1 khi nắng xiên tới mức bóng dài hơn tầm dò
float4 _SunShadowTint;      // rgb: cộng vào vùng tối của hình
float4 _SunHighTint;        // rgb: nhân vào vùng sáng của hình
float4 _SunGrade;           // x: độ tươi; y: tương phản; z: phơi sáng; w: tối bốn góc
float4 _SunWindow;          // xy: điểm vẽ ở góc dưới trái của hai ảnh dưới đây; zw: số điểm đang dùng
Texture2D<float4> _SunSceneTex;     // x: độ sâu; y: vật liệu, phần lẻ là hướng mặt (SunPack); z: phần ánh sáng mới (0 ở
                                    // vùng chưa có, 1 trong lòng vùng); w: vật dày bao nhiêu mét về phía sau (ảnh nền
                                    // chỉ có mặt trước của cảnh)
Texture2D<float4> _SunShadeTex;     // x: 1 ngoài nắng, 0 trong bóng; y: phần ánh sáng trời lọt vào khe

// Đèn đêm (WorldSun.Lamps.cs, lượt Đèn của SunShadow.shader), cùng lưới điểm với hai ảnh trên
float4 _LampOn;             // x: 1 khi có đèn đang sáng trên màn hình
Texture2D<float4> _LampLightTex;    // rgb: ánh đèn chiếu tới điểm đó
Texture2D<float4> _LampHazeTex;     // rgb: quầng sáng của đèn trong sương, phần nằm trước điểm đó

// Mặt nước soi bóng (WorldSun.Mirror.cs, lượt Soi của SunShadow.shader), cùng lưới điểm
float4 _MirrorOn;           // x: 1 khi đã có hình soi
Texture2D<float4> _MirrorTex;       // rgb: thứ mặt nước soi; a: phủ lên màu nước chừng nào

// Cỏ mọc lúc chạy và đom đóm (WorldSun.Grass.cs, WorldSun.Air.cs; lượt Cỏ, Đom đóm của SunShadow.shader), cùng lưới điểm
float4 _GrassOn;            // x: 1 khi ảnh dưới đây dùng được
Texture2D<float4> _GrassTex;        // rgb: màu gốc; a: gần camera hơn nền chừng nào (mét, số âm), 0 là không có gì; trừ
                                    // thêm GLOWING thì là chỗ tự sáng, trừ hai lần thì là bông tuyết
#define GLOWING 100.0

// Bóng mây và sương (WorldSun.Air.cs)
float4 _SunCloud;           // xy: mây đã trôi chừng nào (mét); z: bóng mây che nắng tới mức này; w: quang mây hay nhiều mây
float4 _SunMist;            // rgb: màu sương lúc này; w: dày chừng nào
float4 _SunMistWay;         // x: đồng hồ của sương (giây)

// Tia nắng xuyên tán lá (WorldSun.Weather.cs, lượt Tia nắng của SunShadow.shader), cùng lưới điểm
float4 _SunRays;            // rgb: màu của tia; w: 1 khi ảnh dưới đây dùng được
Texture2D<float> _SunRaysTex;       // tia nằm trước điểm đó sáng chừng nào

float3 SunToLinear(float3 c)
{
    float3 low = c / 12.92;
    float3 high = pow(max((c + 0.055) / 1.055, 0.0), 2.4);
    return float3(c.r <= 0.04045 ? low.r : high.r, c.g <= 0.04045 ? low.g : high.g, c.b <= 0.04045 ? low.b : high.b);
}

float3 SunToDisplay(float3 c)
{
    c = max(c, 0.0);
    float3 low = c * 12.92;
    float3 high = 1.055 * pow(c, 1.0 / 2.4) - 0.055;
    return float3(c.r <= 0.0031308 ? low.r : high.r, c.g <= 0.0031308 ? low.g : high.g, c.b <= 0.0031308 ? low.b : high.b);
}

float SunHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float SunNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SunHash(i), SunHash(i + float2(1.0, 0.0)), f.x),
                lerp(SunHash(i + float2(0.0, 1.0)), SunHash(i + float2(1.0, 1.0)), f.x), f.y);
}

float SunStep(float x, float n) { return floor(x * n + 0.5) / n; }

// Hướng thế giới sang khung màn hình (u, v, d)
float3 SunView(float3 h) { return float3(h.x, 0.5 * h.y + 0.8660254 * h.z, 0.8660254 * h.y - 0.5 * h.z); }

// Hướng mặt ghi trong lớp N_ (phải, lên trong khung màn hình, 63 nấc) sang hướng thế giới. what: vật liệu.
float3 SunNormal(float2 steps, float what)
{
    float2 tilt = (steps - 31.0) / 31.0;
    float front = sqrt(max(1.0 - dot(tilt, tilt), 0.0));
    float3 n = float3(tilt.x, 0.5 * tilt.y - 0.8660254 * front, 0.8660254 * tilt.y + 0.5 * front);
    if (what > 3.5) n = float3(0.0, 0.0, 1.0);
    if (what < 0.5) n = n + float3(0.0, 0.0, 0.35);
    return normalize(n);
}

// Gói hướng mặt vào phần lẻ của số vật liệu, luôn dưới 0,5 nên so vật liệu với các mốc x,5 vẫn đúng
float SunPack(float kind, float4 facing)
{
    float2 steps = floor((facing.rg * 255.0 + 0.5) / 4.0);
    return kind + (steps.x * 64.0 + steps.y) / 8400.0;
}

float3 SunUnpack(float packed, float kind)
{
    float all = floor((packed - kind) * 8400.0 + 0.5);
    float x = floor(all / 64.0);
    return SunNormal(float2(x, all - x * 64.0), kind);
}

// Nước không cần hướng mặt nên phần lẻ ghi dải nước (1 lòng nước, 2 sát bờ, 3 mép bờ) và nước đứng hay chảy
float SunPackWater(float band, bool flowing) { return SUN_WATER + (band * 2.0 + (flowing ? 1.0 : 0.0)) / 32.0; }

float SunWaterBand(float packed, out float calm)
{
    float all = floor((packed - SUN_WATER) * 32.0 + 0.5);
    float band = floor(all / 2.0);
    calm = 1.0 - (all - band * 2.0);
    return band;
}

// Điểm vẽ px (đếm trong cả thế giới) có nằm trong khung đang dò không
bool SunInside(float2 px)
{
    float2 c = px - _SunWindow.xy;
    return c.x >= 0.0 && c.y >= 0.0 && c.x < _SunWindow.z && c.y < _SunWindow.w;
}

float4 SunScene(float2 px)
{
    float2 c = clamp(floor(px - _SunWindow.xy), 0.0, _SunWindow.zw - 1.0);
    return _SunSceneTex.Load(int3(int2(c), 0));
}

float2 SunShade(float2 px)
{
    float2 c = clamp(floor(px - _SunWindow.xy), 0.0, _SunWindow.zw - 1.0);
    return _SunShadeTex.Load(int3(int2(c), 0)).xy;
}

// Bóng mây trôi trên đất: phần nắng còn lại ở chỗ at (u, v, d). Tính trên mặt bằng, dời theo hướng nắng để tường, mái và
// đất dưới chân nó cùng một bóng. px: điểm vẽ, để mép các nấc lấm tấm như mép bóng đèn.
float SunCloud(float3 at, float2 px)
{
    if (_SunCloud.z < 0.01) return 1.0;
    float2 ground = float2(at.x, 0.5 * at.y + 0.8660254 * at.z)
                  - _SunDir.xy * ((0.8660254 * at.y - 0.5 * at.z) / max(_SunDir.z, 0.35)) - _SunCloud.xy;
    float puff = 0.60 * SunNoise(ground * 0.042) + 0.28 * SunNoise(ground * 0.11 + 5.7) + 0.12 * SunNoise(ground * 0.29 + 2.3);
    float grain = SunHash(fmod(floor(px * 0.5), 2048.0) + 0.53) - 0.5;
    float shade = floor(saturate((puff - _SunCloud.w) * 9.0) * 4.0 + 0.5 + grain * 0.45) / 4.0;
    return 1.0 - _SunCloud.z * saturate(shade);
}

// Sương là là mặt đất ở điểm vẽ px: 0 không có, 1 dày nhất. Trên nước thì dày hơn, mái nhà và ngọn cây nhô lên khỏi sương.
float SunFog(float2 px, float d, float kind)
{
    if (_SunMist.w < 0.005) return 0.0;
    float2 ground = float2(px.x, 0.5 * px.y + 0.8660254 * d * SUN_PPU) / SUN_PPU;
    float t = _SunMistWay.x;
    float veil = 0.62 * SunNoise(ground * float2(0.050, 0.135) + float2(-0.050, 0.012) * t)
               + 0.38 * SunNoise(ground * float2(0.135, 0.330) + float2(-0.095, -0.020) * t + 17.0);
    veil = smoothstep(0.38, 0.80, veil);
    // tán lá: hạt thì lấm tấm, nấc thì thành vệt thẳng đứng (cả cây chung một chỗ trên mặt đất), nên để liền
    if (kind > 0.5 && kind < 1.5) return 0.24 * veil;
    float low = kind > 6.5 ? 0.6 : kind > 3.5 ? 1.0 : kind > 2.5 ? 0.45 : kind > 1.5 ? 0.8 : 0.72;
    if (kind > 2.5 && kind < 3.5)
    {
        // thân cây, tường, tháp: cả mặt đứng chung một chỗ trên mặt đất, nên phải biết điểm này cao bao nhiêu mét so với
        // chỗ thấp nhất nhìn thấy bên dưới nó. Càng cao thì sương càng loãng, từ 7 m trở lên gần như hết
        float high = 0.0;
        [unroll] for (int i = 1; i <= 8; i++)
        {
            float2 q = px - float2(0.0, float(i) * SUN_PPU);
            float drop = 0.8660254 * float(i) + 0.5 * (SunScene(q).x - d);
            high = max(high, SunInside(q) ? drop : 0.0);
        }
        low *= 1.0 - 0.85 * smoothstep(2.0, 7.0, high);
    }
    float grain = SunHash(fmod(floor(px), 2048.0) + 0.29) - 0.5;
    return saturate(floor(veil * low * 12.0 + 0.5 + grain * 0.6) / 12.0);
}

// Sương đã tính sẵn ở điểm vẽ px (lượt Dọn của SunShadow.shader), nhân với độ dày lúc này
float SunMistAt(float2 px)
{
    float2 c = clamp(floor(px - _SunWindow.xy), 0.0, _SunWindow.zw - 1.0);
    return _SunShadeTex.Load(int3(int2(c), 0)).z * _SunMist.w;
}

// Tia nắng nằm giữa mắt và điểm vẽ px, chia nấc như ánh đèn: cộng vào màu color của điểm đó. Phần lớn là làm vật phía sau
// ửng nắng lên, chỉ một phần là màu của tia, để cảnh không bạc đi.
float3 SunRaysOn(float3 color, float2 px)
{
    float3 ray = 0.0;
    if (_SunRays.w > 0.5 && SunInside(px))
    {
        float power = _SunRaysTex.Load(int3(int2(floor(px - _SunWindow.xy)), 0));
        float grain = SunHash(fmod(floor(px * 0.5), 2048.0) + 0.17) - 0.5;
        ray = _SunRays.rgb * (floor(power * 9.0 + 0.5 + grain * 0.4) / 9.0);
    }
    return ray * (0.55 + 1.7 * color);
}

// Độ dày của một điểm nền: cây cỏ thấp mỏng, nước không chắn nắng, đất và vật theo nấc ghi trong lớp N_ (pixel_sang.py, DAY)
float SunDepth(float kind, float4 facing)
{
    if (kind > 1.5 && kind < 2.5) return 0.35;
    if (kind > 3.5) return 0.0;
    float2 low = fmod(floor(facing.rg * 255.0 + 0.5), 4.0);
    return 0.35 * pow(45.0, (low.x * 4.0 + low.y) / 15.0);
}

// Đi từ điểm vẽ p (độ sâu d) về phía mặt trời, gặp vật thì là bóng. people = 0: bỏ qua người và quái (dùng cho chính họ).
// Hình có phần lẻ (nhân vật chính) thì luôn bỏ qua: bóng của họ vẽ riêng, đúng dáng người (lượt Dáng của SunShadow.shader).
float SunShadow(float2 p, float d, float start, int steps, float jitter, float people)
{
    if (max(_SunColor.r, _SunColor.b) < 0.01) return 1.0;
    float3 h = SunView(_SunDir.xyz);
    float lit = 1.0;
    float last = start;
    [loop] for (int i = 0; i < steps; i++)
    {
        float k = (float(i) + jitter) / float(steps);
        float t = start + _SunDir.w * k * (0.45 + 0.55 * k);
        // tia đi sâu thêm chừng này từ bước trước: tính cả đoạn, không thì tia bước qua vật mỏng, bóng thủng lấm tấm
        float reach = abs(h.z) * (t - last);
        last = t;
        float2 q = p + h.xy * t * SUN_PPU;
        if (!SunInside(q)) break;
        float4 s = SunScene(q);
        float behind = d + h.z * t - s.x;
        if (behind > 0.07 + 0.02 * t && behind - reach < (s.y > 6.5 ? 0.5 * people : s.w) && s.y < (people > 0.5 ? 7.1 : 6.5))
        {
            // bóng dài hơn tầm dò thì nhạt dần ở cuối, không cụt thành một đường thẳng
            lit = _SunBounce.w * smoothstep(0.65, 1.0, t / _SunDir.w);
            break;
        }
    }
    return lit;
}

// Chia nấc như tranh vẽ: mỗi nấc sáng hơn nấc trước chừng ratio lần, mép nấc lấm tấm từng ô 2 x 2 điểm
float3 LampSteps(float3 light, float2 px, float least, float ratio)
{
    float top = max(light.r, max(light.g, light.b));
    if (top < least) return 0.0;
    float grain = SunHash(fmod(floor(px * 0.5), 2048.0) + 0.71) - 0.5;
    float level = floor(log(top / least) / log(ratio) + grain * 0.55 + 0.5);
    return level < 0.0 ? 0.0 : light * (least * pow(ratio, level) / top);
}

// Ánh đèn đêm tới điểm vẽ px: light nhân với màu của vật, haze cộng thẳng (quầng sáng trong sương)
void LampLight(float2 px, out float3 light, out float3 haze)
{
    light = 0.0;
    haze = 0.0;
    if (_LampOn.x > 0.5 && SunInside(px))
    {
        int3 at = int3(int2(floor(px - _SunWindow.xy)), 0);
        light = _LampLightTex.Load(at).rgb;
        haze = _LampHazeTex.Load(at).rgb;
        // nhiều đèn chồng nhau thì dồn dần, không cháy trắng; giữ sắc của đèn
        light = LampSteps(light / (1.0 + 0.45 * max(light.r, max(light.g, light.b))), px, 0.0045, 1.36);
        haze = LampSteps(haze / (1.0 + 1.2 * max(haze.r, max(haze.g, haze.b))), px, 0.0015, 1.5);
    }
}

// Ánh sáng tới một mặt: n là hướng mặt trong thế giới, lit là nắng (0 trong bóng), open là phần trời thấy được
float3 SunOn(float3 n, float kind, float lit, float open)
{
    float facing = dot(n, _SunDir.xyz);
    float s;
    if (kind > 0.5 && kind < 1.5) s = 0.30 + 0.70 * clamp(facing * 0.72 + 0.38, 0.0, 1.25);
    else if (kind > 1.5 && kind < 2.5) s = 0.74;
    else s = clamp(facing * 1.18, 0.0, 1.35);
    // đất, tuyết phẳng chia nấc dày hơn: sáu nấc thì hướng mặt chỉ lệch chút là nhảy nấc, cả bãi lấm tấm
    float3 sun = _SunColor.rgb * (SunStep(s, kind < 0.5 ? 24.0 : 6.0) * lit);
    if (kind > 0.5 && kind < 2.5)
    {
        // lá, cỏ mỏng: nắng từ phía sau xuyên qua
        float through = clamp(dot(float3(0.0, -0.866, 0.5), -_SunDir.xyz) + 0.55, 0.0, 1.0);
        sun += _SunColor.rgb * float3(0.95, 1.0, 0.35) *
               ((kind < 1.5 ? 0.42 : 0.12) * through * lerp(0.35, 1.0, lit) * (1.0 - _SunColor.w));
    }
    float3 sky = (_SunSky.rgb * (0.62 + 0.38 * n.z) + _SunBounce.rgb * ((1.0 - n.z) * 0.5)) * open;
    return sky + sun * lerp(1.0, open, 0.35);
}

// Viền sáng ở mép vật quay về phía mặt trời. px, d: điểm đang vẽ.
float3 SunRim(float3 albedo, float2 px, float d, float kind, float lit)
{
    if (kind < 0.5 || kind > 3.5) return 0.0;
    float2 toward = normalize(SunView(_SunDir.xyz).xy + 0.0001);
    float2 c = floor(px) + 0.5;
    float side = min(SunScene(c + toward * 1.42).x, SunScene(c + float2(toward.x > 0.0 ? 1.0 : -1.0, 0.0)).x) - d;
    float top = SunScene(c + float2(0.0, 1.0)).x - d;
    bool edge = side > 0.35;
    if (top > 0.35 && _SunDir.y + _SunDir.z * 0.3 > 0.15) edge = true;
    if (!edge) return 0.0;
    return (albedo * 0.75 + 0.10) * _SunColor.rgb * (lerp(0.15, 1.0, lit) * (kind > 1.5 && kind < 2.5 ? 0.25 : 0.62));
}

// Phối màu của vùng theo giờ: phơi sáng, đường cong phim, độ tươi, tương phản, màu vùng tối, vùng sáng, tối bốn góc.
// screen: 0..1 trên màn hình. Vào và ra đều là màu tuyến tính.
float3 SunGrade(float3 color, float2 screen)
{
    float3 x = max(color * _SunGrade.z, 0.0);
    x = x * (1.0 + x * 0.16) / (1.0 + x * 0.42) * 1.09;
    // chỗ sáng nhất dồn dần về trắng, không cắt cụt: tuyết, cát giữa trưa còn thấy nét
    x = min(x, 0.7) + 0.3 * (1.0 - exp(-max(x - 0.7, 0.0) / 0.3));
    float3 g = SunToDisplay(x);
    float light = dot(g, float3(0.30, 0.59, 0.11));
    g = clamp(lerp(float3(light, light, light), g, _SunGrade.x), 0.0, 1.0);
    g = lerp(g, g * g * (3.0 - 2.0 * g), _SunGrade.y);
    g += _SunShadowTint.rgb * ((1.0 - smoothstep(0.0, 0.55, light)) * smoothstep(0.0, 0.12, light) * 0.38);
    g = max((g - 0.018) * 1.018, 0.0);
    g *= lerp(float3(1.0, 1.0, 1.0), _SunHighTint.rgb, smoothstep(0.35, 0.95, light));
    float2 v = screen - 0.5;
    g *= 1.0 - _SunGrade.w * dot(v, v);
    return SunToLinear(clamp(g, 0.0, 1.0));
}

// Người, quái, vật đứng trong cảnh. texture: hình; plain: màu hình đã nhân màu riêng; before: màu theo cách chiếu sáng cũ;
// extra: ánh sáng thêm (đèn, chiêu thức) mà before đã cộng; world: (u, v, d) của điểm đang vẽ.
float3 SunSprite(Texture2D image, SamplerState point_, float2 uv, float3 plain, float3 before, float3 extra, float3 world,
    float2 screen)
{
    // một mét sang phải, lên trên màn hình là bao nhiêu trên ảnh: tính từ chính hình đang vẽ nên lật, xoay vẫn đúng
    float2 right = ddx(uv) / (abs(ddx(world.x)) > 1e-7 ? ddx(world.x) : 1.0);
    float2 up = ddy(uv) / (abs(ddy(world.y)) > 1e-7 ? ddy(world.y) : 1.0);
    if (_SunSky.w < 0.5) return before;
    float2 p = floor(world.xy * SUN_PPU) + 0.5;
    float part = SunInside(p) ? SunScene(p).z : 0.0;
    if (part <= 0.0) return before;

    // Hình phẳng: phồng tròn theo bề ngang, chỗ gần mép phải quay sang phải…
    float2 lean = 0.0;
    [unroll] for (int i = 1; i <= 3; i++)
    {
        float r = 0.075 * float(i);
        lean.x += image.SampleLevel(point_, uv - right * r, 0).a - image.SampleLevel(point_, uv + right * r, 0).a;
        lean.y += image.SampleLevel(point_, uv - up * r, 0).a - image.SampleLevel(point_, uv + up * r, 0).a;
    }
    lean = clamp(lean / 3.0, -1.0, 1.0);
    float3 n = normalize(float3(lean.x * 0.95, -0.62, 0.52 + lean.y * 0.45));
    float lit = SunShadow(p, world.z, 0.25, 36, 0.5, 0.0) * SunCloud(world, p);
    float facing = dot(n, _SunDir.xyz);
    float3 light = (_SunSky.rgb * (0.62 + 0.38 * n.z) + _SunBounce.rgb * ((1.0 - n.z) * 0.5)) * 1.25
                 + _SunColor.rgb * (SunStep(clamp(facing * 1.05 + 0.12, 0.0, 1.35), 7.0) * lit);
    float2 toward = normalize(SunView(_SunDir.xyz).xy + 0.0001);
    float2 beyond = uv + (right * toward.x + up * toward.y) * (1.42 / SUN_PPU);
    float2 beside = uv + right * ((toward.x > 0.0 ? 1.0 : -1.0) / SUN_PPU);
    float edge = max(image.SampleLevel(point_, beyond, 0).a, image.SampleLevel(point_, beside, 0).a) < 0.5 ? 1.0 : 0.0;
    // đèn đêm: đọc ở chính điểm này; đang bay cao thì điểm trên ảnh là mặt đất tít bên dưới, không phải người
    float3 lamp, haze;
    LampLight(p, lamp, haze);
    float near = 1.0 - smoothstep(2.0, 4.0, abs(SunScene(p).x - world.z));
    light += lamp * near;
    float3 color = plain * light + (plain * 0.75 + 0.10) * _SunColor.rgb * (edge * lerp(0.15, 1.0, lit) * 0.6);
    color = lerp(color, _SunMist.rgb, SunMistAt(p) * near);
    return lerp(before, SunGrade(color + extra + (haze + SunRaysOn(color, p)) * near, screen), part);
}
#endif
