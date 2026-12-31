// Cỏ và đom đóm của thế giới mở: phần chung của các lượt Cỏ, Đom đóm, Quầng đom đóm trong SunShadow.shader (sau
// SunLight.hlsl). WorldSun.Grass.cs, WorldSun.Air.cs đặt các biến.
#ifndef PNVD_WORLD_AIR_INCLUDED
#define PNVD_WORLD_AIR_INCLUDED

#define GRASS_CELL float2(9.0, 7.0)     // mỗi ô chừng này điểm vẽ có nhiều nhất một bụi (WorldSun.Grass.cs, Cell)
#define FLY_CELL float2(66.0, 34.0)     // tương tự cho đom đóm (WorldSun.Air.cs, FlyCell)

Texture2D<float4> _MirrorHueTex;        // màu gốc của các ô nền trong khung
float4 _FlyGrid;            // xy: ô ở góc dưới trái; zw: số ô ngang, dọc
float4 _FlyOn;              // x: đông chừng nào (0 ban ngày); y: đồng hồ (giây)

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
#endif
