// Mặt nước soi bóng của thế giới mở: trời, mây, trăng, sao và cách mặt nước gợn. Dùng trong hai lượt Soi, Vệt của
// SunShadow.shader (sau SunLight.hlsl), nên tính một lần cho mỗi điểm vẽ, không phải cho mỗi điểm màn hình; nền chỉ đọc kết
// quả ở _MirrorTex (TheGioiPixel.shader). WorldSun.Mirror.cs đặt các biến. Mọi thứ theo nhịp 12 hình mỗi giây như nước.
#ifndef PNVD_WATER_MIRROR_INCLUDED
#define PNVD_WATER_MIRROR_INCLUDED

float4 _MirrorSky;          // rgb: màu trời dưới nước lúc này; w: trời phủ lên màu nước chừng nào
float4 _MirrorCloud;        // rgb: màu mây; w: 0 ngày, 1 đêm hẳn
float4 _MirrorGlow;         // x: chỗ tự sáng (L_) sáng chừng này lúc này, 0 ban ngày; y: đồng hồ của nước (giây);
                            // zw: chỗ trăng in xuống nước (điểm vẽ)

// Mặt nước gợn: mỗi hàng điểm lệch ngang vài điểm. calm: 1 nước đứng, 0 nước chảy.
float2 MirrorRipple(float2 px, float calm)
{
    float t = _MirrorGlow.y;
    float roll = SunNoise(px * float2(0.034, 0.31) + float2(0.21, -0.85) * t);
    float lap = SunNoise(px * float2(0.052, 0.23) + float2(-0.33, 0.52) * t + 31.7);
    return floor(float2((roll - 0.5) * lerp(8.0, 5.0, calm), (lap - 0.5) * 3.0) + 0.5);
}

// Trời dưới nước ở điểm px đã lệch away theo gợn
float3 MirrorSky(float2 px, float2 away)
{
    float t = _MirrorGlow.y;
    float2 p = px + away * 2.0;
    // mây trôi: ba lớp nhiễu, chia nấc
    float2 c = p * float2(0.0075, 0.0165) + float2(-0.016, 0.003) * t;
    float puff = 0.62 * SunNoise(c) + 0.26 * SunNoise(c * 2.3 + 7.1)
               + 0.12 * SunNoise(c * 5.1 + float2(0.02 * t, 3.7));
    float3 sky = lerp(_MirrorSky.rgb, _MirrorCloud.rgb, floor(saturate((puff - 0.52) * 4.4) * 4.0 + 0.5) / 4.0);
    if (_MirrorCloud.w > 0.01)
    {
        // trăng đi theo người nhìn, vỡ ra theo từng gợn; quanh trăng nước hửng lên
        float2 m = p + float2(away.x, 0.0) - _MirrorGlow.zw;
        float far = length(m);
        float disc = far < 21.0 ? 1.0 : 0.0;
        float spot = SunNoise(m * 0.13 + 5.3) > 0.62 ? 0.82 : 1.0;
        float halo = floor(saturate(1.0 - far / 95.0) * 5.0 + 0.5) / 5.0;
        // sao: thưa, mỗi ngôi một điểm, nhấp nháy theo nhịp riêng
        float2 cell = float2(37.0, 25.0);
        float2 id = floor(p / cell);
        float seed = SunHash(id + 0.31);
        float2 star = floor(cell * float2(frac(seed * 71.3), frac(seed * 37.9)));
        float2 q = abs(floor(p - id * cell) - star);
        float blink = 0.5 + 0.5 * sin(t * (1.1 + seed) + seed * 40.0);
        float shine = seed > 0.42 && q.x + q.y < 0.5 ? blink * blink : 0.0;
        sky += _MirrorCloud.w * (float3(0.62, 0.72, 0.95) * shine + float3(0.95, 0.93, 0.80) * (disc * spot)
             + float3(0.10, 0.14, 0.24) * (halo * halo));
    }
    return sky;
}

// Hình soi phủ lên màu nước chừng nào. band: 1 lòng nước, 2 dải sát bờ, 3 mép bờ; hit: phần trời bị vật che.
float MirrorShare(float2 px, float band, float calm, float hit)
{
    // trời chỉ phủ nhẹ để nước giữ màu ngọc, vật soi xuống thì rõ hơn; chỗ sóng dựng lên thì thấy nước nhiều hơn
    float share = lerp(_MirrorSky.w, 0.68, hit) * (band < 1.5 ? 1.0 : band < 2.5 ? 0.72 : 0.2);
    float crest = SunNoise(px * float2(0.062, 0.39) + float2(0.28, 0.61) * _MirrorGlow.y + 11.0);
    return share * (crest > 0.70 ? 0.70 : crest > 0.62 ? 0.86 : 1.0) * lerp(0.72, 1.0, calm);
}
#endif
