using UnityEngine;

namespace Kage
{
    /// <summary>The sky of the domain that never holds still: the swords that hang in it, sink and turn their points to Kage, and the quick ones that rain through between them.</summary>
    public sealed partial class TakashiDomainScene
    {
        /// <summary>How high the field of the far swords is, in halves of the view.</summary>
        const float FarHigh = 1.91f;
        const float NearLow = -.66f, NearHigh = 2.1f;
        const int Hanging = 52, Raining = 12;

        struct SkySword { public float x, y, len, lean, alpha, fall, hour, turn, taken; }
        readonly SkySword[] _hung = new SkySword[Hanging + Raining];
        float _rallied;
        bool _rally;

        void HangSwords()
        {
            for (int i = 0; i < _hung.Length; i++)
            {
                bool rains = i >= Hanging;
                _hung[i] = new SkySword
                {
                    x = (H(i, 45) - .5f) * 5.2f, y = H(i, 4) * NearHigh, len = rains ? .15f + .10f * H(i) : .17f + .34f * H(i), lean = .9f * (H(i, 8) - .5f), alpha = rains ? .34f + .25f * H(i, 8) : .26f + .48f * H(i, 8),
                    // most sink as in water, each at its own pace; a few come down like rain
                    fall = rains ? .85f + .75f * H(i, 6) : .018f + .070f * H(i, 6) * H(i, 7), hour = H(i, 21) * Tau, turn = .25f + .55f * H(i, 31), taken = -1f,
                };
            }
        }

        /// <summary>Kage in the picture, in its own units.</summary>
        Vector2 Sees(Vector2 world) => new((world.x - Root.position.x - View.center.x) / _scale, (world.y - Root.position.y - View.center.y) / _scale);

        /// <summary>The one that hangs best over that place goes: it flares, and shoots up out of the picture.</summary>
        internal void Detach(float worldX)
        {
            float to = Sees(new Vector2(worldX, 0f)).x, best = float.MaxValue;
            int taken = 0;
            for (int i = 0; i < Hanging; i++)
            {
                if (_hung[i].taken >= 0f) continue;
                float y = Height(i), off = Mathf.Abs(_hung[i].x - to) + (y is > .15f and < .95f ? 0f : 3f) - _hung[i].len;
                if (off < best) (best, taken) = (off, i);
            }
            _hung[taken].taken = Age;
        }

        internal void Rally(bool on) => _rally = on;

        float Height(int i) => Mathf.Repeat(_hung[i].y - _hung[i].fall * Age, NearHigh) + NearLow;

        void Swords(float dt)
        {
            _rallied = Mathf.MoveTowards(_rallied, _rally ? 1f : 0f, dt * (_rally ? 2.6f : 1.1f));
            float stand = KMath.Smooth01(_rallied);
            var r = _near;
            r.Begin();
            Vector2 him = Sees(Kage.Pos + Vector2.up * 1.1f) - (Vector2)r.renderer.transform.localPosition;
            for (int i = 0; i < _hung.Length; i++)
            {
                ref var s = ref _hung[i];
                if (Mathf.Abs(s.x) > _wide + .35f) continue;
                float y = Height(i), ends = Mathf.Clamp01(Mathf.Min(y - NearLow, NearLow + NearHigh - y) * 6f), size = 1f, alpha = s.alpha * ends;
                Vector2 p = new(s.x + .026f * Mathf.Sin(Age * s.turn + s.hour), y + .020f * Mathf.Sin(Age * (s.turn + .31f) + s.hour * 2f));
                float lean = s.lean;
                if (i < Hanging)
                {
                    // it leans to him, and sways about that
                    float aim = Mathf.Clamp(Mathf.Atan2(him.x - p.x, Mathf.Max(.15f, p.y - him.y)), -.95f, .95f);
                    lean = Mathf.Lerp(s.lean, aim, .62f) + .13f * Mathf.Sin(Age * s.turn * 1.3f + s.hour);
                    // called: all of them upright, and bright
                    lean *= 1f - .88f * stand;
                    alpha = Mathf.Lerp(alpha, Mathf.Min(1f, alpha * 1.7f), stand);
                }
                else lean *= .25f;
                bool taken = s.taken >= 0f;
                if (taken)
                {
                    float since = Age - s.taken, up = Mathf.Max(0f, since - .22f) * 3.4f;
                    if (since > 1.1f) { s.y = _hung[i].y = Mathf.Repeat(NearHigh - .02f + s.fall * Age, NearHigh); s.taken = -1f; continue; }
                    (alpha, size) = (Mathf.Lerp(alpha, 1f, since * 9f), 1f + .35f * Mathf.Clamp01(since * 6f));
                    p.y += up * up;
                    lean *= 1f - Mathf.Clamp01(since * 5f);
                }
                var d = new Vector2(Mathf.Sin(lean), -Mathf.Cos(lean)) * (s.len * size);
                Blade(r, p, d, alpha);
                if (i < Hanging && !taken) continue;
                // the way it came: a hair of light
                Line(r, p - d * .30f, p - d * (taken ? 2.2f : 1.9f), .004f, Paint(Hot).WithA(alpha * .7f), 0);
            }
            r.End();
        }
    }
}
