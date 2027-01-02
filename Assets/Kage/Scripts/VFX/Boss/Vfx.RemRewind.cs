using UnityEngine;
using static Kage.ActOnePlaces;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Time runs back for Corrupted Rem (Memory Rewind, and Singularity Rewind in the last phase). He has kept the last half second as he was drawn in it. When a blow has not been, that stands in the air, and is
    /// gone through the wrong way round while he runs back: the newest first, each as he is at it again, and the cut he made drawn back in along the way it went.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemRewind()
        {
            RmOn(C.TimeKept, null, (_, f, _, _) => RemTime.Of(f));
            RmOn(C.RewindRuns, "rewind", (_, f, _, a) => RemTime.Of(f).RunsBack(a.dir.x, Mathf.RoundToInt(a.seconds * 60f)));
            RmOn(C.RewindEnds, "rewind_end", (_, f, _, _) => RemTime.Of(f).IsThere());
        }

        sealed partial class RemTime
        {
            const int Kept = 32, Ghosts = 7, GhostLasts = 11, EndsFor = 9;
            /// <summary>What he was on each of the last frames, round and round.</summary>
            readonly Shot[] _past = new Shot[Kept];
            /// <summary>The same as it was when time turned: the newest first.</summary>
            readonly Shot[] _undone = new Shot[Kept];
            /// <summary>The way his point went in them, as a bow round his breast and not from corner to corner: a drawing stands for several frames, and the next has the sword somewhere else.</summary>
            readonly Vector2[] _cut = new Vector2[72];
            int _next, _lastKept = Never, _undid, _ran, _runs, _there, _bends;
            float _way;

            /// <summary>Once a fight frame, after he is drawn.</summary>
            void Keep()
            {
                int now = Clock;
                if (now == _lastKept || _hides || _f.Vanished || !_f.IsAttacking || Age(_ran) >= 0) return;
                _lastKept = now;
                if (!Take(out var shot)) return;
                _past[_next] = shot;
                _next = (_next + 1) % Kept;
            }

            internal void RunsBack(float way, int frames)
            {
                int now = Clock;
                Begins();
                _undid = 0;
                for (int i = 1; i <= Kept; i++)
                {
                    var s = _past[(_next - i + Kept * 2) % Kept];
                    if (s.sprite == null || s.stamp > now || now - s.stamp > Kept + 2) break;
                    _undone[_undid++] = s;
                }
                Bow();
                (_ran, _runs, _there) = (Beat, Mathf.Max(6, frames), Never);
                _way = Mathf.Abs(way) > .05f ? Mathf.Sign(way) : -_f.facing;
            }

            void Bow()
            {
                _bends = 0;
                for (int i = 0, last = -1; i < _undid; i++)
                {
                    if (last >= 0 && (_undone[i].tip - _undone[last].tip).sqrMagnitude < .0025f) continue;
                    if (last < 0) _cut[_bends++] = _undone[i].tip;
                    else
                    {
                        Vector2 c = _undone[last].chest, d = _undone[i].chest, a = _undone[last].tip - c, b = _undone[i].tip - d;
                        float from = KMath.Ang(a), turn = Mathf.DeltaAngle(from, KMath.Ang(b));
                        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn) / 9f), 1, 20);
                        for (int k = 1; k <= steps && _bends < _cut.Length; k++)
                        {
                            float t = k / (float)steps;
                            _cut[_bends++] = Vector2.Lerp(c, d, t) + KMath.Dir(from + turn * t) * Mathf.Lerp(a.magnitude, b.magnitude, t);
                        }
                    }
                    last = i;
                }
            }

            internal void IsThere() { Begins(); _there = Beat; }

            void Rewinds()
            {
                int age = Age(_ran);
                if (age < 0 || age > _runs + GhostLasts) return;
                float u = Mathf.Clamp01(age / (float)_runs);
                if (_undid > 1) { Past(age); Unwinds(u); }
                if (age <= _runs)
                {
                    if (Take(out var s))
                        Show(s, new Torn { shift = .14f, share = .40f, gone = .25f, alpha = .85f, violet = 1f, fill = .35f, with = RmLight, seed = _ran + age / 2 * 131 }, s.order + 1);
                    Turns(u, age);
                }
                int end = Age(_there);
                if (end < 0 || end >= EndsFor) return;
                float v = end / (float)EndsFor;
                Vector2 c = Chest(_f);
                RmHoop(_front, c, Mathf.Lerp(.90f, .22f, TkQuick(v)), .030f * (1f - v * v), RmPale);
                RmSpark(_front, c, .55f * Mathf.Clamp01(1f - 1.6f * v), RmPale, 45f);
            }

            /// <summary>The pictures of him, and he goes through them: the next that he comes to is the brightest, and what is behind him goes out.</summary>
            void Past(int age)
            {
                for (int k = 0; k < Ghosts; k++)
                {
                    int i = Mathf.RoundToInt(k * (_undid - 1) / (float)(Ghosts - 1));
                    float turn = k * (_runs - 2f) / (Ghosts - 1), past = age - turn;
                    if (past > GhostLasts) continue;
                    float near = Mathf.Clamp01(1f + past / 5f), out_ = Mathf.Clamp01(past / GhostLasts);
                    float alpha = past < 0f ? Mathf.Lerp(.50f, 1f, near) : 1f - out_;
                    // he wound up almost on one spot: drawn there they would be one blot, so they stand a step apart along the way he goes
                    float off = -_way * .20f * (Ghosts - 1 - k);
                    Show(_undone[i], new Torn
                    {
                        shift = .06f + .45f * out_, share = past > 0f ? .8f : .2f, gone = .9f * out_, flat = .5f * out_, alpha = alpha, violet = 1f, fill = Mathf.Lerp(.50f, .72f, near * (1f - out_)),
                        with = past < -1.5f || past > 4f ? RmMid : RmLight, seed = _ran + k * 31 + (past > 0f ? age / 2 * 7 : 0), off = new Vector2(off, 0f),
                    }, Back + Ghosts - k);
                }
            }

            /// <summary>The way his point went, drawn in again from its end.</summary>
            void Unwinds(float u)
            {
                if (_bends < 2 || u >= 1f) return;
                float done = u * (_bends - 1);
                int first = Mathf.FloorToInt(done);
                Vector2 head = Vector2.Lerp(_cut[first], _cut[Mathf.Min(_bends - 1, first + 1)], done - first);
                for (int pass = 0; pass < 3; pass++)
                {
                    Color c = pass == 0 ? RmInk : pass == 1 ? RmLight : RmPale;
                    _front.Break();
                    for (int i = first; i < _bends; i++)
                    {
                        Vector2 p = i == first ? head : _cut[i], d = _cut[Mathf.Min(_bends - 1, i + 1)] - _cut[Mathf.Max(0, i - 1)], n = d.sqrMagnitude > 1e-6f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                        float w = .075f * Mathf.Pow(1f - Mathf.Clamp01((i - done) / Mathf.Max(6f, _bends - 1)), .8f) * (pass == 2 ? .38f : 1f) + (pass == 0 ? .016f : 0f);
                        _front.Add(p + n * w, p - n * w, c, c);
                    }
                    _front.Break();
                }
                RmSpark(_front, head, .34f, RmPale, -300f * u);
            }

            /// <summary>Round him an arrow that turns against the clock, and the lines of a picture that is run back, all to where he goes.</summary>
            void Turns(float u, int age)
            {
                Vector2 c = Chest(_f) + Vector2.down * .10f;
                float show = Mathf.Min(1f, age / 3f) * Mathf.Clamp01((1f - u) * 5f), turn = 90f + 620f * u, half = .038f * show, round = 1.12f - .22f * u;
                for (int i = 0; i < 2; i++)
                {
                    float head = turn + 180f * i, tail = head - 128f;
                    RmHoop(_behind, c, round, half, i == 0 ? RmLight : RmMid, 1f, tail, head);
                    Vector2 d = KMath.Dir(head), on = new(-d.y, d.x), at = c + d * round;
                    float s = .24f * show;
                    _behind.AddTriangle(at + on * (s * 1.25f), at + d * (s * .85f) - on * (s * .18f), at - d * (s * .85f) - on * (s * .18f), RmInk, RmInk, RmInk);
                    Color body = i == 0 ? RmLight : RmMid;
                    _behind.AddTriangle(at + on * s, at + d * (s * .62f) - on * (s * .08f), at - d * (s * .62f) - on * (s * .08f), body, body, body);
                }
                int seed = _ran + age / 3 * 17;
                for (int i = 0; i < 9; i++)
                {
                    float y = _f.Pos.y + .15f + 2.0f * TkDie(seed + i * 5), run = Mathf.Repeat(TkDie(seed + i * 3) + age * .09f, 1f), x = c.x + _way * Mathf.Lerp(-1.5f, 1.3f, run), len = .18f + .40f * TkDie(seed + i * 11), w = .012f * Mathf.Sin(Mathf.PI * run) * show;
                    TkBar(_front, new Vector2(x - len, y), new Vector2(x + len, y), w + .008f * show, RmInk);
                    TkBar(_front, new Vector2(x - len, y), new Vector2(x + len, y), w, i % 3 == 0 ? RmPale : RmLight);
                }
            }
        }
    }
}
