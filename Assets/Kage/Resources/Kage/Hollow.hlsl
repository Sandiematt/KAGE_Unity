// The violet of Act IV's echoes: how bright a colour is, on the ramp of EchoPalette (VFX/EchoPalette.cs has the same sums: change both). Effects go through HollowFx, drawings of fighters through HollowInk.
#ifndef KAGE_HOLLOW
#define KAGE_HOLLOW

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// EchoPalette's Dark, Mid, Light and Rim, in sRGB. A sprite's shader has its own (_HollowDark...), set from the same.
static const float3 EchoDark = float3(0.1059, 0.0627, 0.1804), EchoMid = float3(0.4824, 0.2745, 0.8314), EchoLight = float3(0.7804, 0.6078, 1), EchoRim = float3(0.9451, 0.8706, 1);
// Unblockable, UnblockableDark and UnblockableLit
static const float3 EchoNoGuard = float3(1, 0.3098, 0.8471), EchoNoGuardDark = float3(0.2314, 0.0392, 0.3490), EchoNoGuardLit = float3(1, 0.6157, 0.9216);

float3 HollowRamp(float v, float3 dark, float3 mid, float3 light, float3 rim)
{
    return v < 0.40 ? lerp(dark, mid, v / 0.40) : v < 0.72 ? lerp(mid, light, (v - 0.40) / 0.32) : lerp(light, rim, saturate((v - 0.72) / 0.28));
}

// An effect's colour in violet. What is violet or magenta already goes through as it is: those are the act's own colours and its signs, and the magenta of a blow that no guard stops must stay magenta.
// Light over 1 stays over 1. kind 2 also lets ivory through, the sign of a safe floor; kind 3 is a warning (Vfx.Voices). additive: black adds nothing, and must not begin to.
float3 HollowFx(float3 c, float kind, float additive)
{
    float over = max(1, max(c.r, max(c.g, c.b)));
    float3 n = max(c, 0) / over;
    float most = max(n.r, max(n.g, n.b));
    float3 h = n / max(most, 1e-4);
    float blue = h.b / max(h.r, 1e-4), green = h.g / max(h.r, 1e-4);
    float violet = smoothstep(0.95, 1.05, blue) * smoothstep(0.02, 0.10, h.r - h.g);
    float magenta = smoothstep(0.58, 0.66, blue) * (1 - smoothstep(0.95, 1.05, blue)) * (1 - smoothstep(0.24, 0.40, green)) * smoothstep(0.08, 0.20, most);      // a dark one is some wine-red of the original's
    float ivory = kind > 1.5 ? smoothstep(0.88, 0.91, green) * (1 - smoothstep(0.965, 0.985, green)) * smoothstep(0.76, 0.80, blue) * (1 - smoothstep(0.92, 0.95, blue)) : 0;
    float3 seen = LinearToSRGB(n);
    float v = dot(seen, float3(0.299, 0.587, 0.114));
    if (kind > 2.5)         // a warning that nothing stops it: magenta on black, with no white in it
    {
        float3 warns = SRGBToLinear(v < 0.34 ? lerp(EchoNoGuardDark, EchoNoGuard, v / 0.34) : lerp(EchoNoGuard, EchoNoGuardLit, saturate((v - 0.60) / 0.40)));
        return warns * lerp(1, saturate(v * 8), additive) * over;
    }
    float3 to = SRGBToLinear(HollowRamp(v, EchoDark, EchoMid, EchoLight, EchoRim));
    to *= lerp(1, saturate(v * 8), additive);
    return lerp(to, n, saturate(max(violet, max(magenta, ivory)))) * over;
}

// ---- drawings of fighters
float _HollowAmount, _GlitchSeed, _GlitchAmp;
float4 _HollowDark, _HollowMid, _HollowLight, _HollowRim;

// Ink stays ink: the lowest tenth goes from black to the dark of the ramp, so that an outline is darker than the darkest cloth beside it. What is saturated and bright
// (red lacquer, a lit edge) counts for a little more than its brightness, or pure red would come out as dark as black cloth.
float3 HollowInk(float3 c)
{
    float3 seen = LinearToSRGB(saturate(c));
    float most = max(seen.r, max(seen.g, seen.b)), least = min(seen.r, min(seen.g, seen.b));
    float v = dot(seen, float3(0.299, 0.587, 0.114));
    v = max(v, smoothstep(0.80, 0.98, most) * (most - least) * 0.42);
    float3 to = HollowRamp(v, _HollowDark.rgb, _HollowMid.rgb, _HollowLight.rgb, _HollowRim.rgb);
    to *= lerp(0.16, 1, smoothstep(0.015, 0.11, v));
    return lerp(c, SRGBToLinear(to), _HollowAmount);
}

// How far a line of the picture is torn to the side, in pixels: whole ones, in bands of a few lines, most of which stand still. row: the line.
float HollowTear(float row)
{
    if (_GlitchAmp <= 0) return 0;
    float band = floor(row / 7 + frac(_GlitchSeed * 0.37) * 5);
    float h = frac(sin(band * 12.9898 + _GlitchSeed * 78.233) * 43758.5453);
    float way = frac(h * 91.7) * 2 - 1;
    return step(0.62, h) * (way < 0 ? floor(way * _GlitchAmp) : ceil(way * _GlitchAmp));
}

#endif
