// The breath of a fighter who stands still (IdleBreath.cs), as a bend of his finished picture: chest and shoulders rise and widen a little, the head
// follows a moment later, all of him above the knees sways by less than that, and the tails of his scarf run in the wind. Feet and legs stand.
// Everything is counted from his chest in units of his sheet (75 pixels), x ahead of him. A picture pixel at p shows what was drawn at p - Breathe(p).
// Tools/kage_combat/breath.py has the same sums: change both.
#ifndef KAGE_BREATH
#define KAGE_BREATH

float4 _BreathAt;       // xy: his chest in the world, z: units a metre, minus when he faces left, w: how much of all this there is, 0 to 1
float4 _BreathBy;       // units: the lift of the chest, the lift of the head, the swell to either side, the sway
float4 _BreathBody;     // units below the chest: his hips, his feet; z: the wave of the scarf, w: a second wave on it
float4 _BreathWave;     // the clocks of the two waves
float4 _BreathBlade;    // the ends of the weapon in his right hand, in units from the chest: it is never bent by the scarf behind it
float4 _BreathOff;      // of the one in his left

float BreathOff(float2 p, float4 blade)
{
    float2 ab = blade.zw - blade.xy, ap = p - blade.xy;
    return length(ap - ab * saturate(dot(ap, ab) / max(dot(ab, ab), 1e-6)));
}

// Metres, for a place in the world.
float2 Breathe(float2 world)
{
    // Without a breath all of this is nothing (IdleBreath.Give), and dividing by its scale would leave no number at all: Raikon was gone the moment he stopped standing.
    if (_BreathAt.w <= 0 || _BreathAt.z == 0) return 0;
    float2 p = (world - _BreathAt.xy) * float2(_BreathAt.z, abs(_BreathAt.z));
    float up = smoothstep(_BreathBody.x, .1, p.y), head = smoothstep(.12, .42, p.y);
    float2 by;
    by.y = up * lerp(_BreathBy.x, _BreathBy.y, head);
    by.x = _BreathBy.z * smoothstep(_BreathBody.x, -.05, p.y) * (1 - smoothstep(.02, .4, p.y)) * p.x / (abs(p.x) + .3)
         + _BreathBy.w * smoothstep(_BreathBody.y + .3, .4, p.y);
    // The scarf: a band behind his shoulders. The waves run to its tips.
    float back = -p.x;
    float loose = smoothstep(.3, 1.7, back) * smoothstep(-1, -.55, p.y) * (1 - smoothstep(.4, .75, p.y));
    if (loose > 0)
    {
        loose *= smoothstep(.2, .55, min(BreathOff(p, _BreathBlade), BreathOff(p, _BreathOff)));
        by += loose * float2(.25 * _BreathBody.w * sin(back * 3.1 - _BreathWave.y),
            _BreathBody.z * sin(back * 3.7 - _BreathWave.x + p.y * 1.6) + _BreathBody.w * sin(back * 6.1 - _BreathWave.y - p.y * 2.3));
    }
    return by * _BreathAt.w * float2(1 / _BreathAt.z, 1 / abs(_BreathAt.z));
}

#endif
