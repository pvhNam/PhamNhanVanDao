// Cỏ, đom đóm, tia nắng, tuyết rơi của thế giới mở: phần chung của các lượt cùng tên trong SunShadow.shader (sau
// SunLight.hlsl). WorldSun.Grass.cs, WorldSun.Air.cs, WorldSun.Weather.cs đặt các biến.
#ifndef PNVD_WORLD_AIR_INCLUDED
#define PNVD_WORLD_AIR_INCLUDED

#define GRASS_CELL float2(9.0, 7.0)     // mỗi ô chừng này điểm vẽ có nhiều nhất một bụi (WorldSun.Grass.cs, Cell)
#define FLY_CELL float2(66.0, 34.0)     // tương tự cho đom đóm (WorldSun.Air.cs, FlyCell)
#define RAY_CELL float2(30.0, 20.0)     // tương tự cho tia nắng (WorldSun.Weather.cs, RayCell)
#define SNOW_CELL float2(24.0, 17.0)    // tương tự cho bông tuyết (WorldSun.Weather.cs, SnowCell)
#define SNOW_TOP 7.0                    // tuyết rơi từ chừng này mét trên mặt đất (WorldSun.Weather.cs, SnowTop)
#define PUFF_CELL float2(1.9, 2.3)      // mỗi ô chừng này mét mặt bằng có một cụm mây (WorldSun.Sea.cs, PuffCell)

Texture2D<float4> _MirrorHueTex;        // màu gốc của các ô nền trong khung
float4 _FlyGrid;            // xy: ô ở góc dưới trái; zw: số ô ngang, dọc
float4 _FlyOn;              // x: đông chừng nào (0 ban ngày); y: đồng hồ (giây)

float4 _RayGrid;            // như _FlyGrid, cho tia nắng
float4 _RayOn;              // x: tia sáng chừng nào lúc này; y: đồng hồ (giây)
float4 _SnowGrid;           // như _FlyGrid, cho tuyết
float4 _SnowOn;             // xy: góc dưới trái, zw: cỡ của phần đang hiện (điểm vẽ)
float4 _SnowAt;             // tuyết dày chừng nào ở bốn góc của phần đó: dưới trái, dưới phải, trên trái, trên phải
float4 _SnowWay;            // x: đồng hồ (giây); y: gió thổi dạt ngang chừng nào; z: 1 khi là cánh hoa rơi quanh _BloomAt
float4 _BloomAt;            // biển hoa: xy tâm trên màn hình (mét), z bán kính, w 1 khi có
float4 _SeaGrid;            // biển mây: x cột đầu, y hàng phía bắc nhất, z số cột
float4 _SeaWay;             // x: đồng hồ (giây); y: mây đã trôi sang đông mấy mét

// Chỗ này là thảm cỏ (đất, màu xanh lá, khá phẳng) thì cộng màu vào hue và trả về 1
float Meadow(float2 px, inout float3 hue)
{
    float4 s = SunScene(px);
    if (s.z <= 0.0 || s.y > 0.5) return 0.0;
    float4 c = _MirrorHueTex.Load(int3(int2(floor(px - _SunWindow.xy)), 0));
    if (c.a > 0.0 || c.g < c.r * 1.22 || c.g < c.b * 1.12 || SunUnpack(s.y, 0.0).z < 0.80) return 0.0;
    hue += c.rgb;
    return 1.0;
}

// Con đom đóm thứ fly đang ở đâu: at là chỗ (u, v, d) trong cảnh, trả về độ sáng lúc này (0: không có con nào)
float Firefly(uint fly, out float3 at, out float3 tint)
{
    at = 0.0;
    tint = 0.0;
    uint across = uint(_FlyGrid.z);
    float2 cell = _FlyGrid.xy + float2(fly % across, fly / across);
    float2 tag = fmod(cell + 8192.0, 4096.0);
    float seed = SunHash(tag + 0.43);
    float2 home = floor((cell + float2(SunHash(tag + 2.3), SunHash(tag + 7.7))) * FLY_CELL) + 0.5;
    // tụ thành từng đám, chỗ có chỗ không
    float crowd = smoothstep(0.30, 0.56, SunNoise(home * float2(0.0042, 0.0080) + 91.0));
    if (seed > crowd * _FlyOn.x || !SunInside(home)) return 0.0;
    float4 s = SunScene(home);
    float3 hue = 0.0;
    float kind = floor(s.y + 0.001);
    if (s.z <= 0.0 || (kind < 0.5 && Meadow(home, hue) < 0.5) || (kind > 2.5 && kind != SUN_WATER)) return 0.0;
    float t = _FlyOn.y;
    float turn = seed * 91.0;
    float along = 10.0 * sin(t * 0.29 + turn * 1.9) / SUN_PPU;
    float lift = 0.35 + 0.95 * SunHash(tag + 5.1) + 0.18 * sin(t * 0.9 + turn);
    at = float3((home.x + 26.0 * sin(t * 0.37 + turn) + 9.0 * sin(t * 1.13 + turn * 2.7)) / SUN_PPU,
                home.y / SUN_PPU + along + 0.8660254 * lift, s.x + 1.7320508 * along - 0.5 * lift);
    tint = lerp(float3(0.50, 1.0, 0.16), float3(1.0, 0.80, 0.22), step(0.72, SunHash(tag + 1.7)));
    return smoothstep(-0.25, 0.70, sin(t * (0.75 + 0.6 * SunHash(tag + 8.9)) + turn * 3.0));
}

// Tia nắng thứ ray: rơi xuống khe hở giữa tán lá (chỗ ngoài nắng mà ngay bên cạnh là bóng cây), hoặc lọt qua kẽ lá xuống
// giữa bóng cây. Bóng nhà, bóng núi thì không có tia. Trả về độ sáng (0: không có tia). foot: chỗ chạm đất (điểm vẽ, độ
// sâu), w là nửa bề ngang (điểm vẽ); high: tia dài mấy mét lên tới tán lá.
float SunRay(uint ray, out float4 foot, out float high)
{
    foot = 0.0;
    high = 0.0;
    uint across = uint(_RayGrid.z);
    float2 cell = _RayGrid.xy + float2(ray % across, ray / across);
    float2 tag = fmod(cell + 8192.0, 4096.0);
    float2 at = floor((cell + float2(SunHash(tag + 4.1), SunHash(tag + 6.7))) * RAY_CELL) + 0.5;
    // tụ thành chùm, chỗ có chỗ không
    float crowd = smoothstep(0.26, 0.62, SunNoise(at * float2(0.011, 0.019) + 23.0));
    float seed = SunHash(tag + 0.61);
    if (seed > 0.10 + 0.90 * crowd || !SunInside(at)) return 0.0;
    float4 s = SunScene(at);
    if (s.z <= 0.0 || s.y > 4.5) return 0.0;
    float3 h = SunView(_SunDir.xyz);
    float2 side = normalize(float2(-h.y, h.x));
    float wide = 3.5 + 10.0 * SunHash(tag + 2.9) * SunHash(tag + 8.3);

    // từ chính chỗ này và bốn chỗ hai bên đi ngược lên phía mặt trời xem có gặp tán lá không
    float leaves = 0.0, under = 0.0;
    [loop] for (int i = 0; i < 5; i++)
    {
        float2 q = at + side * (i == 4 ? 0.0 : (i < 2 ? 1.0 : -1.0) * (i == 0 || i == 2 ? wide + 8.0 : wide + 26.0));
        float d = s.x + 1.7320508 * (q.y - at.y) / SUN_PPU;
        [loop] for (int k = 0; k < 15; k++)
        {
            float t = 1.0 + 0.55 * float(k);
            float4 c = SunScene(q + h.xy * t * SUN_PPU);
            float behind = d + h.z * t - c.x;
            if (c.y > 0.5 && c.y < 1.5 && behind > 0.10 && behind < c.w) { leaves += 1.0; high += t; under = i == 4 ? 1.0 : 0.0; break; }
        }
    }
    if (leaves < 0.5) return 0.0;
    high = clamp(high / leaves + 1.6, 2.6, 7.5);

    // khe hẹp dần lại thì tia yếu dần, không tắt phụt
    float lit = 0.0;
    [loop] for (int j = -3; j <= 3; j++)
    {
        float2 q = at + side * (float(j) * (wide * 0.35 + 0.7));
        lit += SunShadow(q, SunScene(q).x, 0.3, 44, 0.5, 0.0);
    }
    foot = float4(at, s.x, wide);
    float breath = 0.72 + 0.28 * sin(_RayOn.y * (0.22 + 0.25 * seed) + seed * 51.0);
    float open = saturate(lit / 7.0 * 1.25 - 0.2);
    // kẽ lá thì nhỏ và ít hơn khe hở thật
    float gap = under * saturate((0.62 - seed / (0.10 + 0.90 * crowd)) * 4.0) * 0.62;
    return _RayOn.x * breath * (0.45 + 0.55 * min(leaves / 3.0, 1.0)) * max(open, gap)
        * SunCloud(float3(at / SUN_PPU, s.x), at) * (0.55 + 0.45 * SunHash(tag + 9.7))
        // rơi xuống tán lá khác: chỉ khi nắng xiên, trưa thì thành vệt trắng vô cớ trên lá
        * (s.y > 0.5 && s.y < 1.5 ? 0.6 * (1.0 - smoothstep(0.45, 0.75, _SunDir.z)) : 1.0);
}

// Chỗ này (mét màn hình) nằm trong biển hoa tới đâu: 0 ngoài, 1 giữa. Mép lởm chởm, có vạt thưa vạt dày
float FlowerSea(float2 at)
{
    if (_BloomAt.w < 0.5) return 0.0;
    float2 far = (at - _BloomAt.xy) * float2(1.0, 2.0);
    float r = length(far) / _BloomAt.z + 0.34 * (SunNoise(at * float2(0.28, 0.5) + 7.0) - 0.5);
    return (1.0 - smoothstep(0.72, 1.0, r)) * smoothstep(0.16, 0.34, SunNoise(at * float2(0.45, 0.85) + 31.0) + 0.12);
}

// Hoa của một bụi trong biển hoa: mỗi bụi vài bông, cùng vạt cùng màu. at: điểm trong hình bụi cỏ
bool SeaFlower(float2 at, float4 root, float3 shape, float sea, inout float3 petal)
{
    bool found = false;
    float patch_ = SunNoise(root.xy * float2(0.012, 0.024) + 11.0) + 0.10 * (frac(root.w * 71.0) - 0.5);
    float3 hue = patch_ < 0.36 ? float3(0.92, 0.30, 0.46) : patch_ < 0.52 ? float3(0.95, 0.80, 0.82) : patch_ < 0.66 ? float3(0.60, 0.36, 0.86)
        : float3(0.96, 0.62, 0.16);
    [loop] for (int k = 0; k < 4; k++)
    {
        float pick = frac(root.w * (173.0 + 61.0 * float(k)));
        if (pick > 0.35 + 0.65 * sea) continue;
        float2 c = float2(3.0 + floor(frac(root.w * (29.0 + 17.0 * float(k))) * 11.0), max(shape.y - 1.0 - floor(frac(root.w * (47.0 + 23.0 * float(k))) * shape.y * 0.55), 3.0));
        float2 q = abs(at - c);
        // bông năm điểm: bốn cánh quanh nhuỵ
        if (q.x + q.y > 1.5) continue;
        found = true;
        petal = q.x + q.y < 0.5 ? float3(1.0, 0.78, 0.22) : hue * (at.y < c.y ? 0.66 : at.y > c.y ? 1.12 : 0.92);
    }
    return found;
}

// Biển mây dọc chân kết giới của dải núi tuyết: x, mặt mây cao mấy mét, mép bắc ở y nào. Đo từ Huyen_Tinh_Height, _Fly: mép
// bắc cách chỗ chân tới được chừng 1,5 m, mặt mây ngang chân cột kết giới. Đổi địa hình Huyền Tinh thì đo lại
#define SEA_MARKS 15
static const float3 SEA[SEA_MARKS] =
{
    float3(-84.0, 22.8, 157.0), float3(-76.0, 26.3, 156.0), float3(-70.0, 29.6, 149.0), float3(-64.0, 33.7, 144.3),
    float3(-58.0, 35.2, 140.8), float3(-46.0, 35.9, 139.8), float3(-38.0, 34.2, 142.8), float3(-22.0, 33.2, 145.3),
    float3(-6.0, 31.8, 148.8), float3(2.0, 30.7, 150.6), float3(10.0, 29.4, 152.6), float3(18.0, 28.6, 154.3),
    float3(34.0, 27.2, 156.3), float3(50.0, 26.4, 157.8), float3(66.0, 25.8, 159.1)
};
float2 SeaEdge(float x)
{
    float2 at = SEA[0].yz;
    [unroll] for (int k = 1; k < SEA_MARKS; k++) at = lerp(at, SEA[k].yz, saturate((x - SEA[k - 1].x) / (SEA[k].x - SEA[k - 1].x)));
    return at;
}

// Cụm mây thứ puff: at là tâm (u, v, d), size là bán kính (mét, 0: không có), inner: 0 ở mép biển mây, 1 giữa. Trả về hạt giống
float CloudPuff(uint puff, out float3 at, out float size, out float inner)
{
    uint across = uint(_SeaGrid.z);
    float2 cell = float2(_SeaGrid.x + float(puff % across), _SeaGrid.y - float(puff / across));
    float2 tag = fmod(cell + 8192.0, 4096.0);
    float seed = SunHash(tag + 0.37);
    float2 q = (cell + 0.15 + 0.7 * float2(SunHash(tag + 4.9), SunHash(tag + 8.3))) * PUFF_CELL;
    q.x += _SeaWay.y;
    float2 edge = SeaEdge(q.x);
    float shore = edge.y - q.y;
    inner = saturate((shore - 1.2) / 6.5);
    float t = _SeaWay.x;
    // sóng mây dài, và mỗi cụm tự nhô lên thụt xuống chậm
    float wave = SunNoise(q * float2(0.085, 0.11) + float2(-0.05, 0.02) * t);
    size = shore < 1.2 ? 0.0 : lerp(1.05, 1.15 + 1.35 * SunHash(tag + 6.1) * (0.55 + 0.75 * wave), inner);
    float z = edge.x - 2.3 * (1.0 - inner) * (1.0 - inner) + 1.5 * (wave - 0.5) + 0.22 * sin(t * 0.33 + seed * 40.0) - 0.45 * size;
    at = SunView(float3(q, z));
    return seed;
}

// Bông tuyết thứ flake: at là chỗ (điểm vẽ, độ sâu) lúc này, trả về cỡ (0: không có, 1 một điểm, 2 bốn điểm, 3 dấu cộng)
float Snowflake(uint flake, out float3 at)
{
    at = 0.0;
    uint across = uint(_SnowGrid.z);
    float2 cell = _SnowGrid.xy + float2(flake % across, flake / across);
    float2 tag = fmod(cell + 8192.0, 4096.0);
    float2 home = (cell + float2(SunHash(tag + 1.3), SunHash(tag + 5.9))) * SNOW_CELL;
    float2 part = saturate((home - _SnowOn.xy) / _SnowOn.zw);
    float thick = lerp(lerp(_SnowAt.x, _SnowAt.y, part.x), lerp(_SnowAt.z, _SnowAt.w, part.x), part.y);
    bool petal = _SnowWay.z > 0.5;
    // cánh hoa: dày dưới tán, bay dạt sang đông một quãng rồi thưa hẳn
    if (petal) thick *= 1.0 - smoothstep(0.35, 1.0, length((home / SUN_PPU - _BloomAt.xy - float2(2.0, 0.0)) * float2(1.0, 2.0)) / _BloomAt.z);
    if (SunHash(tag + 0.77) >= thick) return 0.0;
    float size = SunHash(tag + 7.3);
    // mỗi bông rơi rồi nằm lại trên đất một chốc
    float speed = (1.05 + 0.75 * size + 0.35 * SunHash(tag + 3.1)) * (petal ? 0.62 : 1.0);
    float turn = SunHash(tag + 9.4);
    float round_ = SNOW_TOP / speed + 0.7;
    float fall = SNOW_TOP - speed * (frac(_SnowWay.x / round_ + turn) * round_);
    float up = max(fall, 0.0);
    float sway = min(up, 1.0) * (petal ? 2.6 : 1.0) * (0.10 * sin(_SnowWay.x * 1.7 + turn * 40.0) + 0.05 * sin(_SnowWay.x * 3.9 + turn * 90.0));
    // chỗ đáp nằm ngoài khung thì coi như đất phẳng kéo dài
    float2 near = clamp(home, _SunWindow.xy + 1.0, _SunWindow.xy + _SunWindow.zw - 1.0);
    float4 s = SunScene(near);
    if (s.z <= 0.0 || (fall < 0.0 && s.y > 3.5)) return 0.0;
    float d = s.x + 1.7320508 * (home.y - near.y) / SUN_PPU;
    at = float3(floor(home + float2(sway - _SnowWay.y * up, 0.8660254 * up) * SUN_PPU) + 0.5, d - 0.5 * up - 0.02);
    return size > 0.90 ? 3.0 : size > 0.62 ? 2.0 : 1.0;
}
#endif
