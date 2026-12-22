#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_Crescent);
SAMPLER(sampler_Crescent);
TEXTURE2D(_Bristles);
SAMPLER(sampler_Bristles);

CBUFFER_START(UnityPerMaterial)
float _Age;
float _Shape;
float _Heavy;
float _Hold;
float _Life;
CBUFFER_END

struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

Varyings Vert(Attributes i)
{
    Varyings o;
    o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
    o.uv = i.uv;
    o.color = i.color;
    return o;
}

half4 Frag(Varyings i) : SV_Target
{
    float2 uv = i.uv;
    // 0 slash, 1 thrust, 2 ring, 3 kick. Impact geometry has its own vertex colors.
    if (_Shape > 4.5) return i.color;
    bool kick = _Shape > 2.5, ring = !kick && _Shape > 1.5, thrust = !kick && !ring && _Shape > .5;
    float brushNoise = SAMPLE_TEXTURE2D(_Bristles,sampler_Bristles,uv).r;
    // A kick loads its brush toward the foot.
    float mask = SAMPLE_TEXTURE2D(_Crescent,sampler_Crescent,float2(kick ? pow(uv.x,1.7) : uv.x,uv.y)).r;
    float across = abs(uv.y * 2 - 1);
    if (ring) mask = 1 - across - 0.14 * sin(uv.x * 44);
    else if (thrust) mask = 1 - across / max(0.002, uv.x < .375 ? uv.x / .375 : (1 - uv.x) / .625);
    bool wisps = kick || thrust || (ring && _Heavy > .5); // The heavy ring is the pierce.
    float wipe = step(uv.x, saturate(_Age / .05));
    float dissolve = saturate((_Age - _Hold) / max(.001,_Life - _Hold));
    #if !defined(INK)
        // The light burns out first and leaves ink wisps behind.
        if (wisps) dissolve = saturate(dissolve * 1.45);
    #endif
    float grain = brushNoise, erosion = dissolve;
    if (wisps)
    {
        // Spread the noise over the whole fade, eating in from the tail.
        grain = saturate((brushNoise - .16) / .68);
        erosion = saturate(dissolve * 1.35 - .35 * uv.x);
    }
    float exposed = step(erosion, grain) * wipe;
    float coverage = mask + (kick ? .82 : .53) * (brushNoise - .5);
    #if defined(INK)
        return half4(.003, .001, .006, exposed * step(.09, coverage));
    #else
        float3 hue = lerp(float3(.018,.86,1.54),float3(2.4,.045,.018),_Heavy);
        float3 center = lerp(float3(2.3,3.4,4.1),float3(4.6,1.94,.29),_Heavy);
        float3 col = lerp(hue,center,step(kick ? .66 : .75,coverage));
        return half4(col * step(kick ? .5 : .39,coverage) * exposed * (1.0-dissolve*.65), 0);
    #endif
}
