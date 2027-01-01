// 켜질 때 효과: 별빛이 빨라지다가 화면을 뚫고 나온다. ps_3_0, build.sh 가 warp.ps 로 만든다
sampler2D Input : register(s0); sampler2D Desk : register(s1); float t : register(c0); float asp : register(c1);
#define PI 3.14159265
#define T0 0.78
float h1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float s01(float a, float b, float x) { return saturate((x - a) / (b - a)); }
float3 desk(float2 q) { return tex2Dlod(Desk, float4(saturate(q), 0, 0)).rgb; }
float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p = (uv - .5) * float2(asp, 1); float r = length(p), an = atan2(p.y, p.x + 1e-6) / (2 * PI) + .5, u = s01(0, T0, t), trav = .25 * t + 1.9 * pow(u, 5); float3 sky = 0; float g = t - T0;
    [loop] for (int L = 0; L < 3; L++)
    {
        float cnt = 70 + L * 55, id = floor(an * cnt), fa = frac(an * cnt) - .5, rnd = h1(id + L * 91), z = frac(rnd * 7 + trav * (1 + .5 * rnd)), rr = .02 + z * z * 1.5, len = .006 + 1.1 * u * u * u * z * z + .02 * z;
        float q = smoothstep(rr - len, rr, r) * step(r, rr + .002), k = fa * (3.2 - 1.4 * u); sky += q * exp(-k * k * 3) * lerp(float3(.45, .65, 1), float3(1, .95, .75), h1(id + 5)) * (.25 + 1.5 * z) * (.5 + 1.2 * u) * step(.35, h1(id * 1.7 + L));
    }
    sky *= s01(0, .1, t); sky += float3(.55, .72, 1) * pow(u, 7) * (.1 / (r + .05)); float3 c = sky;
    if (g > 0)
    {
        float qx = s01(0, .62, g), q = qx >= 1 ? 1 : 1 - pow(2, -10 * qx), v = exp(-7.5 * g) * (1 - s01(.45, .66, g)), rad = 2.3 * pow(s01(0, .26, g), 1.5), e = (r - rad) / .1, ring = exp(-e * e) * exp(-3 * g) * (1 - s01(.4, .6, g));
        float2 uv2 = uv - p / max(r, 1e-3) / float2(asp, 1) * ring * .085; float x = max(0, g - .03); float2 sh = .013 * exp(-11 * x) * float2(sin(x * 95), cos(x * 118)) * step(.03, g) * (1 - s01(.45, .66, g)); float ca = .075 * v + ring * .02, zm = lerp(2.6, 1, q), j = h2(uv * 977 + t); float3 s = 0;
        [loop] for (int i = 0; i < 14; i++) { float2 w = (uv2 - .5) * (1 - .55 * v * (i + j) / 14) / zm; s.r += desk(.5 + sh + w * (1 - ca)).r; s.g += desk(.5 + sh + w).g; s.b += desk(.5 + sh + w * (1 + ca)).b; }
        c = lerp(sky * (1 - s01(.1, .3, g)), s / 14, smoothstep(rad, rad - .03, r)); c += ring * float3(.5, .75, 1) * .9 * exp(-5 * g); float f = (g - .02) / .03; c += float3(.85, .93, 1) * .55 * exp(-f * f);
    }
    c = c / (1 + max(0, c - 1) * .6); return float4(saturate(c), 1);
}
