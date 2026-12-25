using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Yari's swings: a piece of the wheel, drawn by the blade itself. The hub is his hands, the rim runs through the drawn point, and a spoke lights
    /// each time the blade passes a multiple of 30 degrees. Then the three strands run off, one after another.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// One blow of a move as it is swung. It is told of the move when the move begins, samples the drawings from a few frames ahead of the blow, however
        /// slow the screen is, and paints what they passed through. Kept and used again by <see cref="NichirinFx"/>.
        /// </summary>
        internal sealed class NichirinStroke
        {
            /// <summary>A cut in the picture plane, one that goes round him level with the deck, Sun Wheel's whole turn, a thrust, a blow of the body.</summary>
            internal enum Kind { Arc, Level, Spin, Thrust, Limb }
            internal enum Layer { Front, Behind, Light }

            const int Most = 72;
            const float Lead = 5f;                      // frames of the swing ahead of the blow that still belong to it
            const float Disc = .64f;                    // where along the glaive its sun disc sits
            /// <summary>Sun Wheel's rim, and how high its hub stands so that it rolls on the deck.</summary>
            internal const float WheelRim = 1.25f, WheelHub = WheelRim + .07f;
            const float LevelRim = 2.02f, LevelDepth = .30f, LevelHeight = .46f;

            Fighter _f;
            MoveDef _m;
            Kind _kind;
            int _entry, _signs, _old;
            float _face, _from, _contact, _to, _spinFrom, _weight;
            bool _strong;

            // the blade about the hub, place by place: degrees unwrapped, metres off, and when. Local, as the pen has it.
            readonly float[] _ang = new float[Most], _far = new float[Most], _time = new float[Most];
            int _n;
            Vector2 _hub, _tip, _disc, _feet;
            float _frame, _seen, _moved, _deck;
            float _shut, _met, _ended;                  // when the point stopped, the blow began and the move was left; below 0: not yet
            bool _gone;

            internal int Generation { get; private set; }

            /// <param name="contact">The first frame of the blow and <paramref name="to"/> its last.</param>
            /// <param name="signs">Spokes the disc on the glaive lights while he winds up.</param>
            /// <param name="old">Quarters of the wheel the string has cut already.</param>
            internal void Begin(Fighter f, MoveDef m, Kind kind, int contact, int to, bool strong, float weight, int signs, int old = 0)
            {
                Generation++;
                (_f, _m, _kind, _strong, _weight, _signs, _old) = (f, m, kind, strong, weight, signs, old);
                (_contact, _to, _from, _spinFrom) = (contact, to, Mathf.Max(0f, contact - Lead), m.hits.Count > 0 ? m.hits[0].to - 2f : contact);
                _entry = f.StateEntries;
                _face = f.rig.facing;
                _deck = f.rig.groundY;
                _n = 0;
                _frame = _moved = 0f;
                _seen = _shut = _met = _ended = -1f;
                _gone = false;
                _feet = Stands;
            }

            /// <summary>
            /// Whether the drawn blade comes round into a blow on frame <paramref name="contact"/> of the move he is in, or goes straight in. The name of a move
            /// does not say: the spear's pokes are drawn as short cuts.
            /// </summary>
            internal static bool Turns(Fighter f, MoveDef m, int contact, int to, bool otherwise)
            {
                if (f.Sprites == null) return otherwise;
                var clip = f.Sprites.Shows(m).Item1;
                float Lean(float frame)
                {
                    var image = clip.images[clip.At(clip.Exposure(m, frame))];
                    return KMath.Ang(new Vector2(image.Blade_Tip[0] - image.Blade_Hilt[0], image.Blade_Tip[1] - image.Blade_Hilt[1]));
                }
                float before = Lean(contact - 4f), at = Lean(contact), after = Lean(Mathf.Min(to, contact + 4f));
                return Mathf.Abs(Mathf.DeltaAngle(before, at)) + Mathf.Abs(Mathf.DeltaAngle(at, after)) > 35f;
            }

            /// <summary>Seconds of his own time it may take in all.</summary>
            internal float Life => (_to + 55f) / 60f / Mathf.Clamp(_f.PlaybackRate, .4f, 1f);

            /// <summary>The wheel has closed: what is drawn from here on is the halo.</summary>
            internal void Close() => _gone = true;

            Vector2 Stands => _f.Sprites != null ? _f.Sprites.Stands : _f.Pos;

            bool Live => _f != null && _f.rig != null && _f.IsAttacking && _f.move == _m && _f.StateEntries == _entry && _f.rig.facing * _face > 0f;

            // The weapon, or the limb and its hip, on a frame of the move as if he stood at feet. False where the drawing does not say.
            bool Drawn(float frame, Vector2 feet, out Vector2 grip, out Vector2 tip)
            {
                grip = tip = default;
                bool limb = _kind == Kind.Limb;
                if (_f.Sprites is not { } s)
                {
                    if (limb) return false;
                    (grip, tip) = (NichirinPen.In(_f.SeenWeapon(0f), _face), NichirinPen.In(_f.SeenWeapon(1f), _face));
                    return true;
                }
                var clip = s.Shows(_m).Item1;
                var image = clip.images[clip.At(clip.Exposure(_m, frame))];
                float[] a = limb ? image.pivot : image.Blade_Hilt, b = limb ? image.contact : image.Blade_Tip;
                if (a is not { Length: >= 2 } || b is not { Length: >= 2 }) return false;
                if (limb && image.Blade_Tip is { Length: >= 2 } blade && Mathf.Abs(b[0] - blade[0]) + Mathf.Abs(b[1] - blade[1]) < 1e-4f) return false;
                grip = NichirinPen.In(SpriteFighterView.Anchor(clip, a, feet, s.Facing, s.Scale), _face);
                tip = NichirinPen.In(SpriteFighterView.Anchor(clip, b, feet, s.Facing, s.Scale), _face);
                return true;
            }

            // Every layer asks on the same picture. The first one follows him.
            void Follow(float now)
            {
                float frame = _f != null ? Mathf.Max(_f.MoveTime, _f.moveFrame) : 0f;
                if (now == _seen && frame == _frame) return;
                if (!Live)
                {
                    if (_ended < 0f)
                    {
                        _ended = now;
                        if (_shut < 0f) _shut = now;
                    }
                    _seen = now;
                    return;
                }
                Vector2 feet = Stands;
                float was = _frame, then = _seen < 0f ? now : _seen;
                for (float at = Mathf.Max(was, _from); frame >= _from; at = Mathf.Min(at + .5f, frame))
                {
                    float t = frame > was ? Mathf.InverseLerp(was, frame, at) : 1f;
                    if (_shut < 0f && at <= _to + 1f) Sample(at, Vector2.Lerp(_feet, feet, t), Mathf.Lerp(then, now, t));
                    if (at >= frame) break;
                }
                if (_shut < 0f && frame > _to + 1f) _shut = now;
                if (_met < 0f && Drawn(frame, feet, out var g, out var p)) _disc = Vector2.Lerp(g, p, Disc);
                (_frame, _seen, _feet) = (frame, now, feet);
            }

            void Sample(float at, Vector2 feet, float time)
            {
                if (at >= _contact && _met < 0f) _met = time;
                if (!Drawn(at, feet, out var grip, out var tip)) return;
                _tip = tip;
                bool held = at >= _contact + 1f && at - _moved >= 1.5f;         // the cut is out, and the blade has stopped
                float stands = NichirinPen.In(feet, _face).x;
                switch (_kind)
                {
                    case Kind.Thrust:
                        _hub = grip;
                        return;
                    case Kind.Level:
                    {
                        // seen from the side a level turn is a line: the place along it says how far round he is, on the side towards the viewer
                        _hub = new Vector2(stands + .16f, _deck + LevelHeight);
                        float round = 360f - Mathf.Acos(Mathf.Clamp((tip.x - _hub.x) / LevelRim, -1f, 1f)) * Mathf.Rad2Deg;
                        if (_n > 0 && at < _contact && round < _ang[_n - 1] - .6f) _n = 0;      // still going back
                        if (_n == 0 || round > _ang[_n - 1] + .6f) Put(round, 1f, time, at);
                        else if (held) _shut = time;
                        return;
                    }
                    case Kind.Spin:
                        // the hub leaves his hands and stands where the wheel rolls
                        _hub = Vector2.Lerp(grip, new Vector2(.5f * (grip.x + stands + .3f), _deck + WheelHub), KMath.Smooth01((at - _spinFrom) / 6f));
                        break;
                    default:
                        _hub = grip;
                        break;
                }
                Vector2 r = tip - _hub;
                if (r.sqrMagnitude < .04f) return;
                if (_n == 0) { Put(KMath.Ang(r), r.magnitude, time, at); return; }
                float last = _ang[_n - 1], ang = last + Mathf.DeltaAngle(last, KMath.Ang(r)), turned = ang - last;
                if (_kind == Kind.Spin)
                {
                    if (turned < -.6f) Put(ang, r.magnitude, time, at);
                    return;
                }
                if (Mathf.Abs(turned) < .6f)
                {
                    _far[_n - 1] = r.magnitude;
                    if (held) _shut = time;
                    return;
                }
                if (_n > 1 && turned * (last - _ang[_n - 2]) < 0f)
                {
                    // it turned back: ahead of the blow that was the windup, after it the cut is over
                    if (at > _contact) { _shut = time; return; }
                    (_ang[0], _far[0], _time[0]) = (last, _far[_n - 1], _time[_n - 1]);
                    _n = 1;
                }
                Put(ang, r.magnitude, time, at);
            }

            void Put(float ang, float far, float time, float at)
            {
                if (_n == Most)
                {
                    _n--;
                    System.Array.Copy(_ang, 1, _ang, 0, _n);
                    System.Array.Copy(_far, 1, _far, 0, _n);
                    System.Array.Copy(_time, 1, _time, 0, _n);
                }
                // a held blade starts to turn from where it is, not from when it came there
                if (_n == 1 && at - _moved > 1.5f) _time[0] = time - 1f / 60f;
                (_ang[_n], _far[_n], _time[_n]) = (ang, far, time);
                _n++;
                _moved = at;
            }

            // How far off and when the blade was at an angle. Asked for in its own order.
            void Look(float ang, ref int j, out float far, out float time)
            {
                bool up = _ang[_n - 1] > _ang[0];
                while (j < _n - 2 && (up ? _ang[j + 1] < ang : _ang[j + 1] > ang)) j++;
                float t = Mathf.InverseLerp(_ang[j], _ang[j + 1], ang);
                far = Mathf.Lerp(_far[j], _far[j + 1], t);
                time = Mathf.Lerp(_time[j], _time[j + 1], t);
            }

            // The place of an angle on the rim now. Sun Wheel's path settles into a true circle a moment after the blade has passed.
            Vector2 Rim(float ang, float far, float age)
            {
                Vector2 d = KMath.Dir(ang);
                if (_kind == Kind.Level) return _hub + new Vector2(d.x * LevelRim, d.y * LevelDepth);
                if (_kind == Kind.Spin) far = Mathf.Lerp(far, Mathf.Lerp(1.43f, WheelRim, KMath.Smooth01((_frame - _spinFrom) / 6f)), KMath.Smooth01(age / .07f));
                return _hub + d * far;
            }

            /// <summary>Draws one layer of it at <paramref name="now"/> seconds of the effect's clock. False once there is nothing left to draw.</summary>
            internal bool Paint(NichirinPen pen, float now, Layer layer)
            {
                Follow(now);
                if (_gone || (_met < 0f && _ended >= 0f)) return false;         // the halo has taken over, or it was broken off ahead of the blow
                if (_met < 0f && layer == Layer.Front) Sign(pen);
                if (_kind == Kind.Thrust)
                {
                    if (_met < 0f) return true;
                    float life = _strong ? 18f : _weight < 1f ? 11f : 15f, frame = (now - _met) * 60f;
                    if (_ended >= 0f) frame = Mathf.Max(frame, life - 6f + (now - _ended) * 60f);
                    if (frame < life) NichirinThrust(pen, layer, _hub, _tip, frame, life, _strong, _weight, _deck);
                    return frame < life;
                }
                float close = _shut < 0f ? 0f : now - _shut;
                if (close > .34f) return false;
                if (_n < 2) return true;
                float a0 = _ang[0], a1 = _ang[_n - 1];
                // the newest of it: most of the wheel for Sun Wheel, no more than half of one for a cut, or it would lie across him
                if (_kind == Kind.Spin) a0 = Mathf.Min(a0, a1 + 300f);
                else a0 = Mathf.Clamp(a0, a1 - 175f, a1 + 175f);
                if (Mathf.Abs(a1 - a0) < 12f) return true;

                bool behind = _kind == Kind.Spin;                   // the whole wheel stands behind them both; a cut is in front
                if (layer == Layer.Behind && _old > 0 && _met >= 0f) Quarters(pen, now - _met, Mathf.Max(a0, a1));
                if (layer == Layer.Light ? behind : behind != (layer == Layer.Behind)) return true;

                int j = 0;
                for (int i = 0; i < NichirinPath.N; i++)
                {
                    float ang = Mathf.Lerp(a0, a1, i / (NichirinPath.N - 1f));
                    Look(ang, ref j, out float far, out float time);
                    Vector2 p = Rim(ang, far, now - time);
                    NichirinPath.At[i] = new Vector2(p.x, Mathf.Max(p.y, _deck + .03f));
                }
                NichirinPath.Measure();
                float length = NichirinPath.Length;
                if (layer == Layer.Light) { Glow(pen, length, close); return true; }

                // three strands: each one's head comes a little after the last one's, and when the blade has stopped they run off in the same order
                Vector3 head = default, tail = default;
                for (int k = 0; k < 3; k++)
                {
                    head[k] = length - .12f * k * (1f - KMath.Smooth01(close / .05f));
                    tail[k] = length * KMath.Smooth01((close - .03f - .04f * k) / .14f);
                }
                if (_kind == Kind.Limb)
                {
                    // a kick has no blade: one strand follows the boot
                    NichirinCord(pen, .02f, .03f, head, tail, KMath.Smooth01(close / .2f), -now * 9f, .6f, .4f, .2f, 1);
                    return true;
                }
                Spokes(pen, now, a0, a1);
                NichirinCord(pen, .05f * _weight, .03f * _weight, head, tail, KMath.Smooth01(close / .2f), -now * 9f);
                return true;
            }

            void Spokes(in NichirinPen pen, float now, float a0, float a1)
            {
                float lo = Mathf.Min(a0, a1), hi = Mathf.Max(a0, a1);
                bool up = a1 > a0, spin = _kind == Kind.Spin, level = _kind == Kind.Level;
                int first = Mathf.CeilToInt((lo - 4f) / 30f), last = Mathf.FloorToInt((hi + .01f) / 30f), j = 0;
                for (int i = 0; i <= last - first; i++)
                {
                    float s = (up ? first + i : last - i) * 30f;
                    Look(Mathf.Clamp(s, lo, hi), ref j, out float far, out float time);
                    float age = now - time, open = NichirinOpen((age + 1f / 60f) / .05f), gone = KMath.Smooth01((age - .13f) / .13f);
                    // Sun Wheel's stay lit, shorter, until the wheel closes or comes to nothing
                    if (spin) gone = Mathf.Max(.45f * KMath.Smooth01((age - .1f) / .1f), _shut < 0f ? 0f : KMath.Smooth01((now - _shut) / .13f));
                    if (gone >= 1f) continue;
                    Vector2 d = KMath.Dir(s), p = Rim(s, far, age);
                    p.y = Mathf.Max(p.y, _deck + .05f);
                    float shown = 1f;
                    if (level)
                    {
                        Vector2 flat = new(d.x, d.y * .42f);
                        shown = flat.magnitude;
                        d = flat / shown;
                    }
                    NichirinRay(pen, p + d * (spin ? .07f : .075f * _weight + .25f * gone), d, (_strong ? .52f : .36f) * shown * open * (1f - (spin ? 1f : .35f) * gone),
                        (_strong ? .07f : .054f) * (1f - gone * gone), age < .1f, _deck);
                    // for a moment the rest of the spoke shows, towards his hands
                    float inner = 1f - KMath.Smooth01(age / .1f);
                    if (inner > 0f && !level) NichirinNeedle(pen, _hub + d * (far * (1f - .42f * inner)), _hub + d * (far - .06f), .012f * _weight);
                }
            }

            // What the string has cut so far turns with the blade: it shows behind them both as the next blow lands, a thinner cord.
            void Quarters(in NichirinPen pen, float age, float from)
            {
                float gone = KMath.Smooth01((age - .05f) / .16f);
                if (gone >= 1f) return;
                // no further round than the deck
                float far = _far[_n - 1], to = Mathf.Min(from + 90f * _old, 180f + Mathf.Asin(Mathf.Clamp01((_hub.y - _deck - .05f) / far)) * Mathf.Rad2Deg);
                if (to < from + 12f) return;
                NichirinPath.Rim(_hub, far, far, to, from, _deck + .03f);
                float length = NichirinPath.Length;
                var tail = new Vector3(KMath.Smooth01((age - .04f) / .15f), KMath.Smooth01((age - .07f) / .15f), KMath.Smooth01((age - .10f) / .15f)) * length;
                NichirinCord(pen, .036f, .02f, Vector3.one * length, tail, 0f, -age * 9f);
                for (float s = Mathf.Ceil((from + 8f) / 30f) * 30f; s <= to; s += 30f)
                    NichirinRay(pen, _hub + KMath.Dir(s) * (far + .07f + .15f * gone), KMath.Dir(s), .24f * NichirinOpen((age + 1f / 60f) / .05f) * (1f - .5f * gone),
                        .042f * (1f - gone), false, _deck);
            }

            // The edge the blade has just left is white-hot.
            void Glow(in NichirinPen pen, float length, float close)
            {
                float a = (1f - close / .06f) * NichirinLight;
                if (a <= 0f || _kind == Kind.Limb) return;
                float from = length - Mathf.Min(length * .5f, .9f);
                pen.Break();
                for (int i = 0; i < NichirinPath.N; i++)
                {
                    float q = Mathf.InverseLerp(from, length, NichirinPath.Run[i]);
                    if (q <= 0f) continue;
                    float w = .018f * _weight * Mathf.Sqrt(q) * (1f - KMath.Smooth01((q - .9f) / .1f));
                    pen.Add(NichirinPath.At[i] + NichirinPath.Side[i] * w, NichirinPath.At[i] - NichirinPath.Side[i] * w, NichirinHot.WithA(a * q * q));
                }
                pen.Break();
            }

            // The windup's sign: the disc on the glaive lights spoke by spoke, one a frame, and draws them in as the blow falls.
            void Sign(in NichirinPen pen)
            {
                float first = Mathf.Max(1f, _contact - 2f - _signs), leave = 1f - Mathf.Clamp01((_frame - _contact + 2f) / 2f);
                if (_frame < first || leave <= 0f) return;
                for (int k = 0; k < _signs; k++)
                {
                    float age = _frame - first - k;
                    if (age < 0f) break;
                    Vector2 d = KMath.Dir(90f - 30f * k);
                    NichirinRay(pen, _disc + d * .115f, d, .10f * NichirinOpen((age + .5f) / 2f) * leave, .019f, age < 3f);
                }
            }
        }

        /// <summary>Sets a stroke going that has been told of its blow (<see cref="NichirinStroke.Begin"/>).</summary>
        internal void NichirinSwing(NichirinStroke stroke, Fighter f)
        {
            int generation = stroke.Generation;
            float life = stroke.Life, face = f.rig.facing;
            void Paint(string name, Material mat, int order, NichirinStroke.Layer layer) =>
                Track(name, mat, order, life, (rib, u) => stroke.Generation == generation && stroke.Paint(new NichirinPen(rib, face), u * life, layer));
            Paint("Nichirin wheel", MeshKit.Alpha, NichirinBehind(f), NichirinStroke.Layer.Behind);
            Paint("Nichirin cord", MeshKit.Alpha, NichirinFront, NichirinStroke.Layer.Front);
            Paint("Nichirin light", AddHDR(1.9f), NichirinGlow, NichirinStroke.Layer.Light);
        }

        /// <summary>
        /// A thrust is one spoke of the wheel, straight off the point, and the wheel seen from its edge: a narrow ring that opens at the point and runs back
        /// over the shaft. Its far half is behind them. The strong one sends two rings.
        /// </summary>
        static void NichirinThrust(in NichirinPen pen, NichirinStroke.Layer layer, Vector2 grip, Vector2 tip, float frame, float life, bool strong, float weight, float deck)
        {
            Vector2 d = (tip - grip).normalized, n = new(-d.y, d.x);
            float u = frame / life, k = (strong ? 1.45f : 1f) * weight, along = KMath.Ang(d);
            if (layer == NichirinStroke.Layer.Light)
            {
                float a = (1f - frame / 4f) * NichirinLight;
                if (a > 0f) NichirinStar(pen, tip + d * .06f, .17f * k, 4, along, .2f, NichirinHot.WithA(a));
                return;
            }
            if (layer == NichirinStroke.Layer.Front)
            {
                NichirinRay(pen, tip + d * (.05f + .35f * u * u), d, .62f * k * NichirinOpen((frame + 1f) / 4f) * (1f - .5f * u * u),
                    .055f * k * (1f - u * u), u < .45f, deck);
                float v = (frame - 1f) / (life - 3f);
                if (v >= 0f && v < 1f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 s = KMath.Dir(along + 30f * side);
                        NichirinRay(pen, tip + s * (.07f + .2f * v) - d * .03f, s, .27f * k * NichirinOpen(v * 2f) * (1f - .5f * v * v), .036f * k * (1f - v * v), v < .4f, deck);
                    }
            }
            float half = layer == NichirinStroke.Layer.Front ? 1f : -1f;
            const float Edge = .26f;                    // how much of its depth a ring seen from its edge shows
            for (int ring = 0; ring < (strong ? 2 : 1); ring++)
            {
                float v = (frame - 2f * ring) / (life - ring);
                if (v < 0f || v >= 1f) continue;
                float r = (.22f + .24f * NichirinOpen(v * 2f)) * (1f - .25f * ring) * k, open = KMath.Smooth01((v - .45f) / .55f);
                Vector2 hub = Vector2.Lerp(tip, grip, .10f + .62f * NichirinOpen(v * .9f) * (1f - .35f * ring));
                for (int i = 0; i < NichirinPath.N; i++)
                {
                    float a = Mathf.PI * i / (NichirinPath.N - 1f);
                    NichirinPath.At[i] = hub + n * (r * Mathf.Cos(a)) + d * (r * Edge * half * Mathf.Sin(a));
                }
                NichirinPath.Measure();
                float length = NichirinPath.Length, off = .5f * length * open;
                NichirinCord(pen, .020f * k, .0135f * k, Vector3.one * (length - off), Vector3.one * off, open * .8f, -frame * .3f, .22f * k, .05f, .05f);
                for (int i = half > 0f ? 0 : 1; i <= (half > 0f ? 6 : 5); i++)
                {
                    float a = i * Mathf.PI / 6f, gone = KMath.Smooth01((v - .12f - .03f * Mathf.Abs(a - Mathf.PI * .5f)) / .7f);
                    Vector2 e = n * Mathf.Cos(a) + d * (Edge * half * Mathf.Sin(a));
                    float shown = e.magnitude;
                    NichirinRay(pen, hub + e * (r + .045f), e / shown, .13f * k * shown * NichirinOpen(v * 4f) * (1f - gone), .026f * k * (1f - gone), v < .4f, deck);
                }
            }
        }
    }
}
