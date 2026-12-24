// Chuyển động của nền pixel thế giới mở. Mọi thứ tính theo điểm vẽ (24 điểm mỗi mét) và nhịp 12 hình mỗi giây, nên nước,
// lá, lửa động đậy từng điểm một như sprite, không trôi mượt lệch lưới.
//
// Lớp M do Tools/Blender/pixel_canh.py ghi (bảng MA trong tệp đó):
//   R  mã x 28: 1 lòng nước, 2 dải sát bờ, 3 mép bờ, 4 thác, 5 bọt, 6 dung nham, 7 lửa, 8 màn kết giới
//   G  độ sáng của nước (bóng cầu, bóng cây)
//   B  trên nước: hướng chảy trên màn hình (0 nước đứng, 1..255 là góc); chỗ khác: độ lay của tán lá
#ifndef PNVD_THE_GIOI_PIXEL_INCLUDED
#define PNVD_THE_GIOI_PIXEL_INCLUDED

float Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1.0, 0.0)), f.x),
                lerp(Hash(i + float2(0.0, 1.0)), Hash(i + float2(1.0, 1.0)), f.x), f.y);
}

int MotionKind(float3 m)
{
    return int(floor(m.r * 255.0 / 28.0 + 0.5));
}

// Toạ độ lấy màu: trong lòng điểm vẽ thì đứng yên, chỉ hoà với điểm bên cạnh trong đúng một điểm màn hình ở mép, nên
// nét vẫn sắc mà camera trôi chậm không làm điểm vẽ to nhỏ nhấp nháy.
float2 Crisp(float2 texel)
{
    float2 seam = floor(texel + 0.5);
    return seam + clamp((texel - seam) / max(fwidth(texel), float2(0.0001, 0.0001)), -0.5, 0.5);
}

// Vệt sáng ngắn trên mặt nước: mỗi ô 25 x 11 điểm một vệt, dài ngắn và loé lên theo nhịp riêng.
float Crest(float2 px, float t)
{
    float2 cell = float2(25.0, 11.0);
    float2 id = floor(px / cell);
    float seed = Hash(id);
    float2 mid = floor(float2(7.0 + 11.0 * seed, 2.0 + 7.0 * frac(seed * 37.0)));
    float2 q = abs(floor(px - id * cell) - mid);
    float wave = sin(2.3 * t + seed * 39.0);
    float span = floor(5.5 * wave + 1.0);
    if (q.y < 0.5 && q.x <= span) return q.x <= 1.0 && wave > 0.9 ? 0.72 : 0.29;
    if (wave > 0.94 && q.x < 0.5 && q.y <= 1.0 && seed > 0.69) return 0.68;
    return 0.0;
}

float Ripples(float2 q, float cloud, float t)
{
    return 0.27 * Noise(q * float2(0.089, 0.32) + float2(cloud * 0.64, 0.14 * sin(t)))
         + 0.13 * Noise(q * float2(0.17, 0.44));
}

float3 PixelWater(float2 px, int kind, float shade, float way, float t)
{
    float cloud = Noise(px * float2(0.021, 0.058) + float2(-0.13, 0.035) * t);
    float ripple;
    float2 drift;
    if (way > 0.002)
    {
        // Sông: hướng chảy đổi dần ở khúc quanh, nên không cộng dồn độ trôi mãi (hoa văn sẽ bị kéo dãn). Hai lớp gợn
        // thay phiên nhau, mỗi lớp trôi một quãng ngắn rồi bắt đầu lại lúc đang mờ hẳn.
        float angle = (way * 255.0 - 1.0) / 253.0 * 6.2831853;
        float2 flow = float2(cos(angle), sin(angle)) * 9.0;
        float beat = t / 4.0;
        float a = frac(beat);
        float b = frac(beat + 0.5);
        float w = abs(2.0 * a - 1.0);
        float one = Ripples(px - flow * 4.0 * (a - 0.5) + 37.0 * floor(beat), cloud, t);
        float two = Ripples(px - flow * 4.0 * (b - 0.5) + 37.0 * floor(beat + 0.5) + 211.0, cloud, t);
        ripple = 0.2 + (lerp(one, two, w) - 0.2) / sqrt(w * w + (1.0 - w) * (1.0 - w));
        // vệt sáng cần trôi liền: chia hướng thành mười sáu nấc
        float turn = floor(angle / 0.3926991 + 0.5) * 0.3926991;
        drift = float2(cos(turn), sin(turn)) * 9.0;
    }
    else
    {
        drift = float2(0.95, -0.24);
        ripple = Ripples(px - drift * t, cloud, t);
    }
    float value = 0.60 * cloud + ripple;
    float3 surface = value < 0.32 ? float3(0.011, 0.144, 0.208) : value < 0.45 ? float3(0.017, 0.206, 0.254)
        : value < 0.56 ? float3(0.024, 0.257, 0.296) : value < 0.67 ? float3(0.037, 0.30, 0.331) : float3(0.064, 0.358, 0.374);
    if (kind == 2) surface = lerp(surface, float3(0.087, 0.452, 0.39), 0.62);
    if (kind == 3) surface = ripple > 0.17 ? float3(0.34, 0.78, 0.62) : float3(0.023, 0.135, 0.147);
    if (kind == 1) surface += Crest(floor(px - drift * t), t) * float3(0.73, 0.98, 0.84);
    return surface * shade;
}

// Màn nước đổ: các sợi dọc đứng yên, vệt sáng chạy xuống với hai tốc độ.
float3 PixelFall(float2 px, float fall)
{
    float groove = Noise(float2(px.x * 0.22, 4.0));
    float crest = Noise(float2(px.x * 0.18, (px.y + floor(fall * 24.0)) * 0.05));
    float run = Noise(float2(px.x * 0.47, (px.y + floor(fall * 31.0)) * 0.069));
    float v = 0.35 * groove + 0.42 * crest + 0.23 * run;
    return v < 0.27 ? float3(0.016, 0.212, 0.312) : v < 0.39 ? float3(0.048, 0.373, 0.492) :
        v < 0.52 ? float3(0.146, 0.568, 0.69) : v < 0.64 ? float3(0.351, 0.793, 0.818) :
        v < 0.745 ? float3(0.651, 0.921, 0.907) : float3(0.925, 1.0, 0.977);
}

float3 PixelFoam(float2 px, float fall)
{
    float froth = 0.7 * Noise(px * float2(0.15, 0.21) + float2(fall * 0.54, -fall * 0.89))
                + 0.3 * Noise(px * float2(0.32, 0.43) - float2(0.44, 0.75) * fall);
    return froth < 0.25 ? float3(0.04, 0.322, 0.427) : froth < 0.4 ? float3(0.13, 0.59, 0.63)
        : froth < 0.52 ? float3(0.377, 0.807, 0.816) : froth < 0.64 ? float3(0.688, 0.949, 0.905) : float3(0.957, 1.0, 0.992);
}

// Nhịp sáng của dung nham, lửa, màn kết giới: nhân vào màu đã vẽ, chia nấc để không loang mịn.
float Pulse(float2 px, int kind, float t)
{
    if (kind == 6) return 0.84 + 0.10 * floor(4.0 * Noise(px * float2(0.028, 0.047) + float2(0.11, -0.16) * t));
    if (kind == 7) return 0.90 + 0.11 * floor(3.0 * Noise(float2(px.x * 0.12, px.y * 0.16 - t * 5.0)));
    if (kind == 8) return 0.86 + 0.14 * floor(3.0 * Noise(float2(px.x * 0.13, px.y * 0.022 - t * 0.55)));
    return 1.0;
}

// Tán lá lay từng điểm một theo đợt gió thổi từ tây sang đông; ngọn lửa liếm qua lại.
float2 Sway(float2 px, int kind, float leaf, float reach, float t)
{
    if (kind == 7) return float2(floor(2.0 * Noise(float2(3.0, px.y * 0.31 - t * 7.0)) - 0.5), 0.0);
    if (kind != 0 || leaf < 0.02) return float2(0.0, 0.0);
    float2 p = px / 24.0;
    float gust = 0.55 + 0.45 * sin(t * 0.55 - p.x * 0.06 + sin(t * 0.21 + p.y * 0.03) * 1.5);
    float2 sway = float2(sin(t * 1.8 + p.x * 0.45 + p.y * 0.3) * 0.7 + sin(t * 3.9 + p.x * 1.9 - p.y * 1.3) * 0.3,
                         0.3 * sin(t * 2.4 + p.x * 0.8 + p.y * 0.7));
    return floor(leaf * reach * 24.0 * gust * sway + 0.5);
}
#endif
