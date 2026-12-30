using System;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A stroke of Mumei's brush on the drawn way of the point (docs/weapon-vfx/mumei.md). The way of a strike is known from its clip before it is
    /// swung: from the windup to where the blade slows or turns back. It is laid in the world as his drawing reaches it.
    /// </summary>
    public partial class Vfx
    {
        internal sealed class MumeiStroke
        {
            const int Most = 144, Between = 8;

            struct Place { public Vector2 tip, grip; public int slot; }

            readonly Place[] _plan = new Place[Most];                 // from his feet, facing right
            readonly Vector2[] _tip = new Vector2[Most], _grip = new Vector2[Most];
            readonly float[] _along = new float[Most];                // metres of the way up to here
            readonly Action<Ribbon, float> _draw;
            int _first, _last, _next, _laid, _contact, _hairs, _seed;
            float _width, _longest, _edge, _hold, _run, _lift, _side, _facing;
            bool _thrust;
            DynFx _fx;

            /// <summary>Its clip and strike, while his drawing still lays it.</summary>
            public SpriteClip Clip { get; private set; }
            /// <summary>The way the point goes where it strikes, in the world.</summary>
            public Vector2 Slant { get; private set; }

            public MumeiStroke() => _draw = Draw;

            /// <summary>
            /// Starts the stroke of <paramref name="strike"/>. <paramref name="limb"/>: a fist or a foot strikes, not the blade.
            /// <paramref name="rising"/>: a cut that throws the foe up is written from the contact on, not from its windup.
            /// </summary>
            public void Begin(Vfx vfx, SpriteClip clip, int strike, bool limb, bool rising, bool heavy, float facing, float scale, int order, int seed)
            {
                Clip = clip;
                _facing = facing < 0f ? -1f : 1f;
                _thrust = !limb && clip.TypeAt(strike) == "thrust";
                _seed = seed;
                _laid = 0;
                _side = 0f;
                if (limb) (_width, _longest, _edge, _hairs, _hold, _run, _lift) = heavy ? (.15f, 1.9f, 0f, 4, 2f, 6f, 6f) : (.1f, 1.5f, 0f, 3, 1f, 5f, 5f);
                else if (_thrust) (_width, _longest, _edge, _hairs, _hold, _run, _lift) = heavy ? (.2f, 1.75f, .012f, 6, 4f, 8f, 8f) : (.14f, 1.6f, .010f, 5, 2f, 7f, 6f);
                else (_width, _longest, _edge, _hairs, _hold, _run, _lift) = heavy ? (.265f, 3.3f, .012f, 7, 4f, 9f, 8f) : (.17f, 2.6f, .010f, 5, 2f, 7f, 6f);
                Plan(clip, strike, limb, rising, scale);
                if (_fx != null) _fx.t = _fx.life;                    // taken again before it had gone
                _fx = vfx.MumeiDraw("MumeiStroke", order, _hold + _run + _lift, false, _draw);
            }

            /// <summary>The strike is over or broken off: what is laid dries where it is.</summary>
            public void Leave() => Clip = null;

            void Plan(SpriteClip clip, int strike, bool limb, bool rising, float scale)
            {
                int from = clip.Slot(Mathf.Max(0, strike - (limb ? 2 : 1))), to = clip.Slot(Mathf.Min(clip.frameCount - .01f, strike + 1.99f)), n = 0;
                _contact = clip.Slot(strike);
                Vector2 At(float[] uv) => uv is { Length: >= 2 } ? SpriteFighterView.Anchor(clip, uv, default, 1f, scale) : default;
                Place Of(int slot)
                {
                    var image = clip.images[clip.drawings[slot]];
                    return new Place { tip = At(limb ? image.contact : image.Blade_Tip), grip = At(limb ? image.pivot : image.Blade_Hilt), slot = slot };
                }
                // The hand is carried straight and the blade turned, so a drawing or two for half a circle still gives a circle.
                int hit = 0;
                var a = Of(from);
                for (int slot = from; slot < to && n + Between < Most; slot++)
                {
                    if (slot == _contact) hit = n;
                    var b = Of(slot + 1);
                    Vector2 armA = a.tip - a.grip, armB = b.tip - b.grip;
                    float turn = KMath.Ang(armA), by = Mathf.DeltaAngle(turn, KMath.Ang(armB)), longA = armA.magnitude, longB = armB.magnitude;
                    for (int k = 0; k < Between; k++)
                    {
                        float t = k / (float)Between;
                        Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
                        _plan[n++] = new Place { grip = grip, tip = grip + KMath.Dir(turn + by * t) * Mathf.Lerp(longA, longB, t), slot = k == 0 ? slot : slot + 1 };
                    }
                    a = b;
                }
                if (_contact >= to) hit = n;
                _plan[n++] = a;

                // One sweep of it: back from the contact to the last turn of the hand, and on until the blade slows or leaves its line.
                Vector2 Way(int i) => (_plan[Mathf.Min(n - 1, i + 2)].tip - _plan[Mathf.Max(0, i - 2)].tip).normalized;
                _first = 0;
                if (rising) _first = hit;
                else
                    for (int i = hit; i > 3; i--)
                        if (Vector2.Dot(Way(i - 3), Way(i)) < -.1f) { _first = i; break; }
                Vector2 line = Way(rising ? Mathf.Min(n - 1, hit + 3) : Mathf.Max(_first, hit - 2));
                _last = n - 1;
                for (int i = hit + 2; i < n; i++)
                    if (Vector2.Dot(Way(i), line) < (rising ? 0f : .25f) || (i > hit + Between && (_plan[i].tip - _plan[i - 1].tip).sqrMagnitude < 3.6e-5f)) { _last = i; break; }
                if (_thrust) line = (_plan[hit].tip - _plan[hit].grip).normalized;
                Slant = new Vector2(line.x * _facing, line.y);
                _next = _first;
            }

            /// <summary>
            /// Lays the way up to a place in the clip's drawings, with his feet at <paramref name="feet"/>. What came before the first call lies behind
            /// him by <paramref name="speed"/>, his metres a second along x. The point of contact is there from the first call on.
            /// </summary>
            public void Lay(int slot, Vector2 feet, float speed)
            {
                slot = Mathf.Max(slot, _contact);
                bool began = _laid > 0;
                for (; _next <= _last && _plan[_next].slot <= slot && _laid < Most; _next++)
                {
                    var p = _plan[_next];
                    Vector2 at = feet;
                    if (!began) at.x -= Mathf.Clamp(speed * (slot - p.slot) / 45f, -.8f, .8f);
                    Vector2 tip = at + new Vector2(p.tip.x * _facing, p.tip.y), grip = at + new Vector2(p.grip.x * _facing, p.grip.y);
                    tip.y = Deck(tip.y);
                    _along[_laid] = 0f;
                    if (_laid > 0)
                    {
                        Vector2 way = tip - _tip[_laid - 1];
                        float step = way.magnitude;
                        if (step < .002f) continue;
                        _along[_laid] = _along[_laid - 1] + step;
                        _side += Vector2.Dot(Vector2.Perpendicular(way), grip - tip);        // which side of the way his hand is on
                    }
                    _tip[_laid] = tip;
                    _grip[_laid++] = grip;
                }
                if (_next > _last) Leave();
            }

            /// <summary>The deck bends a low cut along itself: no part of it goes under, and there is no corner where it comes down.</summary>
            static float Deck(float y)
            {
                const float low = .05f, bends = .35f;
                return y >= bends ? y : low + (bends - low) * Mathf.Exp((y - bends) / (bends - low));
            }

            void Draw(Ribbon rib, float t)
            {
                if (_laid < 2) return;
                float dry = MumeiEase(_hold, _hold + _run, t), gone = MumeiEase(_hold + _run * .55f, _hold + _run + _lift, t);
                Vector2 point = _tip[_laid - 1];
                if (_thrust)
                {
                    // one straight line with the blade in the middle of it, from behind his hand to well past the point
                    Vector2 grip = _grip[_laid - 1], blade = (point - grip).normalized, over = Vector2.Perpendicular(blade) * (_width * .45f * _facing);
                    float run = KMath.Apply(Ease.OutExpo, (t + 1f) / 4f);
                    MumeiStraight(grip - blade * .3f + over, point + blade * ((_longest - 1.1f) * run) + over, 0f, -_facing);
                }
                else
                {
                    float head = _along[_laid - 1], tail = Mathf.Max(0f, head - _longest);
                    if (head - tail < (_edge > 0f ? .22f : .6f)) return;       // a fist's or a boot's short way is said by the dot alone
                    for (int i = 0, j = 1; i <= MumeiPieces; i++)
                    {
                        float at = Mathf.Lerp(tail, head, i / (float)MumeiPieces);
                        while (j < _laid - 1 && _along[j] < at) j++;
                        _mumeiP[i] = Vector2.Lerp(_tip[j - 1], _tip[j], Mathf.InverseLerp(_along[j - 1], _along[j], at));
                    }
                    MumeiSmooth(_mumeiP, 3);
                    MumeiSides(_side < 0f ? -1f : 1f);
                }
                MumeiBrush(rib, _width, _seed, dry, gone, _hairs, _edge);
            }
        }
    }
}
