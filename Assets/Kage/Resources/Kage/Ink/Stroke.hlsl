#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_Bristles);
SAMPLER(sampler_Bristles);

CBUFFER_START(UnityPerMaterial)
float4 _WeaponBody, _WeaponHot, _WeaponDeep;
float _Age, _Flow;
float _Shape;
float _Palette;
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

// 0 slash, 1 thrust, 2 low, 3 spin, 4 kick, 5 palm, 6 burst, 7 pierce ring, 8 flat, 9 dust puff.
// InkImpact.Painted mirrors the shapes below, so hits land exactly where paint is.
half4 Frag(Varyings i) : SV_Target
{
    if (_Shape > 7.5 && _Shape < 8.5) return i.color;
    float u = i.uv.x, v = i.uv.y;
    // Carry the bristles towards the moving point even when a drawing is held. The fighter clock
    // stops on impact. Do not use shader time, which would make his trail swim through hitstop.
    float strand = u - _Flow * .85;
    float noise = SAMPLE_TEXTURE2D(_Bristles,sampler_Bristles,frac(float2(strand, v * .42 + .17))).r;
    float clump = SAMPLE_TEXTURE2D(_Bristles,sampler_Bristles,frac(float2(strand * .6 + .31, v * .13 + .52))).r;
    float jag = noise - .5, tuft = clump - .5;

    if (_Shape > 8.5)
    {
        // A soft smear of dust, eaten by the bristles. Its red channel seeds the streaks.
        #if defined(INK)
            float2 at = frac(i.uv * float2(.7, .3) + i.color.r * float2(31, 17));
            float grit = SAMPLE_TEXTURE2D(_Bristles,sampler_Bristles,at).r - .5;
            float r = length(i.uv * 2 - 1);
            return half4(i.color.rgb, i.color.a * step(r, 1) * smoothstep(0, .55, 1 - r + grit * 1.9));
        #else
            return 0;
        #endif
    }

    bool weapon = _WeaponBody.a > .5;
    bool thrust = _Shape > .5 && _Shape < 1.5, spin = _Shape > 2.5 && _Shape < 3.5;
    bool kick = _Shape > 3.5 && _Shape < 4.5, ring = _Shape > 6.5;
    bool burst = _Shape > 5.5 && !ring, cone = _Shape > 4.5 && !ring, dark = !weapon && _Palette > 1.5;
    float inside = 0, core = 0, faint = 0;
    // tone runs from the palette hue to the hot centre, deep toward the shaded side.
    float tone = 0, deep = 0;

    if (ring)
    {
        float c = 1 - abs(v * 2 - 1) - .14 * sin(u * 44) + .55 * jag;
        inside = step(.09, c);
        core = step(.34, c);
        tone = smoothstep(.5, .9, c);
        deep = 1 - smoothstep(.34, .62, c);
    }
    else if (cone)
    {
        // A directional shock cone: clean crescents leave the palm one after another, bowed along
        // the push and tapering to points, joined by thin rays. Bristles only fray the back edges.
        float a = v * 2 - 1, side = abs(a), bent = u + .3 * a * a;
        [unroll] for (int k = 0; k < 3; k++)
        {
            float on = step(.014 * k, _Age);
            float taper = sqrt(max(0, 1 - side * side / .92));
            float nose = .44 + .27 * k, thick = (.1 + .035 * k) * taper;
            float d = (nose - bent) / max(.001, thick);
            // d runs 0 at the leading edge to 1 at the trailing one.
            float body = on * step(0, d) * step(d + max(0, d - .45) * jag * 1.3, 1);
            inside = max(inside, body);
            float lit = body * step(.13, d) * step(d + jag * .25, .62);
            core = max(core, lit);
            tone = max(tone, lit * (1 - smoothstep(.13, .4, d)));
        }
        // Rays run from the palm to the last front, thinnest at both ends.
        float fan = a / max(.12, u + .1);
        float ray = abs(frac(fan * (burst ? 2.5 : 2) + .5) - .5) / (burst ? 2.5 : 2);
        float run = smoothstep(.02, .3, u) * (1 - smoothstep(.55, .92, u));
        float beam = step(side, .3 * (1 - u) + .04 + .34 * u * run) * step(ray, .055 * run) * step(u, .92);
        // A dark spearhead of ink at the palm gives the cone its root.
        float root = step(side, .5 * (1 - smoothstep(0, .42, u)) * smoothstep(0, .05, u) + jag * .1) * step(u, .42);
        inside = max(inside, max(beam, root));
        core = max(core, max(beam * step(ray, .024 * run), root * step(side + jag * .12, .2 * (1 - u * 2.4))));
        tone = max(tone, root * (1 - smoothstep(0, .16, side)));
        deep = (1 - tone) * .25;
    }
    else if (thrust)
    {
        // A long point in front, flames licking back off the tail.
        float q = u < .7 ? pow(max(u, 0) / .7, .7) : saturate((1 - u) / .3);
        float flame = jag * (.12 + .5 * (1 - u)) + (tuft + .42 * sin(u * 29 - (weapon ? _Flow : _Age) * 48 + step(.5, v) * 2.4)) * (1 - u);
        float a = abs(v * 2 - 1), r = a / max(.001, q) - flame;
        inside = step(r, .92);
        core = step(r, dark ? .34 : .52);
        tone = (1 - smoothstep(.04, .42, r)) * smoothstep(.22, .46, u);
        deep = smoothstep(.2, .5, r);
        faint = step(r, .8) * step(.58, noise);
        // Two thin speed lines ride beside the spear.
        float speed = step(abs(a - .86), .05) * step(.3, u) * step(u, .84) * step(.42, clump);
        inside = max(inside, speed);
        core = max(core, speed * step(abs(a - .86), .025));
        deep *= 1 - speed;
    }
    else
    {
        // Crescents keep their outer edge on the reach and thin from the inside.
        float x = saturate(u);
        float p = spin ? smoothstep(0, .34, x) * (1 - smoothstep(.93, 1.0, x))
                       : pow(max(0, sin(PI * pow(x, _Shape > 3.5 ? 1.3 : _Shape > 1.5 ? 1.55 : 1.5))), _Shape > 1.5 && _Shape < 2.5 ? .55 : .65);
        float t = (.97 - v) / max(.001, .94 * p);
        float back = spin && !weapon ? 1 - smoothstep(.44, .6, x) : 0;
        inside = step(.02, p) * step(0, t + jag * .5 + tuft * .7) * step(t + jag * .5, 1);
        float body = t + jag * .3 + tuft * .25;
        core = step(.13, body) * step(body, lerp(dark ? .4 : kick ? .52 : .64, .34, back));
        tone = smoothstep(.1, .23, body) * (1 - smoothstep(.23, kick ? .42 : .5, body)) * smoothstep(.15, .5, p) * (1 - back);
        deep = smoothstep(.3, .62, body);
        faint = step(.6, body) * step(body, .96) * step(.64, noise);
        // Wind lines trail behind the leg.
        if (kick) faint = max(faint, step(abs(body - .7), .035) * step(.4, clump));
    }

    // Sprite sweeps already end at today's blade. Reveal the head immediately and let the tail catch up.
    float wipe = weapon && !cone && !ring ? 1 : step(u, saturate(_Age / .05));
    float dissolve = saturate((_Age - _Hold) / max(.001, _Life - _Hold));
    #if !defined(INK)
        // The light burns out first and leaves ink wisps behind.
        dissolve = saturate(dissolve * 1.45);
    #endif
    // Eat in from the tail, streak by streak.
    float exposed = step(saturate(dissolve * 1.35 - .35 * u), saturate((noise * .7 + clump * .3 - .2) / .6)) * wipe * inside;
    #if defined(INK)
        return half4(weapon ? _WeaponDeep.rgb : float3(.003, .001, .006), exposed);
    #else
        float3 hue, center, shade;
        if (weapon) { hue = _WeaponBody.rgb * 1.35; center = _WeaponHot.rgb * 2.4; shade = _WeaponDeep.rgb; }
        else if (_Palette < .5) { hue = float3(.008,.5,1.15); center = float3(.62,2.3,3.1); shade = float3(.002,.09,.42); }
        else if (_Palette < 1.5)
        {
            // Crimson turns to gold toward the leading end.
            hue = lerp(float3(1.45,.012,.022), float3(1.9,.3,.015), cone || thrust || ring ? 0 : smoothstep(.62, .96, u));
            center = thrust ? float3(3,1.75,1.5) : float3(3.1,.95,.04);
            shade = float3(.36,.001,.012);
        }
        else { hue = float3(.42,.001,.026); center = float3(2.4,.04,.09); shade = float3(.028,0,.004); }
        // Painted: a smooth run from the shaded side to the hot line, streaked by the bristles.
        float3 paint = lerp(lerp(hue, shade, deep), center, tone) * (.72 + .56 * noise);
        float3 col = max(core * paint, faint * hue * (dark ? .2 : .34));
        return half4(col * exposed * (1 - dissolve * .6), 0);
    #endif
}
