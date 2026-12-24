#ifndef BAYBAY_CANYON
#define BAYBAY_CANYON
// Bầu không khí hoàng hôn dùng chung: màu trời, sương xa và sương đáy hẻm.
static const float3 SunDir = float3(.9806, .1373, .1398);

float3 Haze(float3 dir)
{
    float2 h = normalize(dir.xz + 1e-4), s = normalize(SunDir.xz);
    float k = saturate(dot(h, s) * .5 + .5);
    float3 c = lerp(float3(.085, .055, .21), float3(.30, .085, .20), smoothstep(.05, .5, k));
    c = lerp(c, float3(1.0, .205, .085), smoothstep(.45, .97, k));
    return c + float3(.30, .17, .03) * pow(k, 30);
}
// strength < 1 giữ máy bay rõ hơn cảnh vật
float3 Atmos(float3 col, float3 w, float strength)
{
    float3 v = w - _WorldSpaceCameraPos; float d = max(length(v), .01);
    float a = (1 - exp(-pow(d / 430, 1.5))) * .93;
    float m = smoothstep(20, -26, w.y) * .95 * saturate(.35 + d / 160);
    return lerp(col, Haze(v / d), (1 - (1 - a) * (1 - m)) * strength);
}
float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}
#endif
