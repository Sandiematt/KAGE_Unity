using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The way the sickle's point or the weight went, place by place, and when. <see cref="Even"/> lays <see cref="Places"/> even places along it, swung round the hand
    /// between two drawings and rounded, so a path made of 45 pictures a second has no corners. Nothing is allocated once it is made.
    /// </summary>
    internal sealed class KasaneSwing
    {
        internal const int Places = 44, Most = 48;
        readonly Vector2[] _hold = new Vector2[Most], _end = new Vector2[Most];
        readonly float[] _time = new float[Most];
        int _n;

        // Worked out and used within one call, on the main thread.
        internal static readonly Vector2[] At = new Vector2[Places], Hand = new Vector2[Places], Across = new Vector2[Places];
        internal static readonly float[] Born = new float[Places], Speed = new float[Places], Wide = new float[Places], Run = new float[Places];

        internal int Count => _n;
        internal float Travel { get; private set; }
        internal Vector2 End => _n > 0 ? _end[_n - 1] : default;
        internal Vector2 Way => _n > 1 ? _end[_n - 1] - _end[_n - 2] : Vector2.zero;
        internal float Last => _n > 0 ? _time[_n - 1] : float.MinValue;
        internal float Shut { get; private set; } = -1f;
        internal bool Open => _n > 0 && Shut < 0f;

        internal void Clear() { _n = 0; Travel = 0f; Shut = -1f; }
        internal void Close(float now) { if (Open) Shut = now; }

        /// <summary>The next place. False, and nothing kept, when the weapon turned back: that is another cut. <paramref name="any"/> takes it whatever way it goes.</summary>
        internal bool Add(Vector2 hold, Vector2 end, float time, bool any = false)
        {
            if (_n > 0)
            {
                float far = (end - _end[_n - 1]).magnitude;
                if (far < 0.03f) return true;
                if (!any && _n > 1 && !CutPath.SameSwing(_hold[_n - 2], _end[_n - 2], _hold[_n - 1], _end[_n - 1], hold, end)) return false;
                Travel += far;
            }
            if (_n == Most)
            {
                _n--;
                System.Array.Copy(_hold, 1, _hold, 0, _n);
                System.Array.Copy(_end, 1, _end, 0, _n);
                System.Array.Copy(_time, 1, _time, 0, _n);
            }
            _hold[_n] = hold;
            _end[_n] = end;
            _time[_n++] = time;
            return true;
        }

        /// <summary>Lays the newest <paramref name="length"/> metres of it into <see cref="At"/> and the arrays beside it. False when it is too short to be a cut.</summary>
        internal bool Even(float length, float floor) => _n > 1 && Vfx.KasaneEven(_hold, _end, _time, _n, length, floor, At, Hand, Born, Speed);
    }

    /// <summary>
    /// What follows Kasane's iron while it cuts, taken from his drawings: the sickle leaves a pink crescent with a saw-toothed back, the weight a heavy gold band that breaks into
    /// links from its tail. Both have a hot edge and an ink outline, get narrower as they die and are gone 10 frames after the iron has passed. It runs on fight time, so it
    /// holds still in a hit-stop. A move that opens no trail window of its own gets one from three frames before each of its blows.
    /// </summary>
    public sealed class KasaneBladeTrail : WeaponTrail
    {
        const int Lead = 6;                         // move frames of the swing before the window that still belong to the cut

        readonly GameObject _go;
        readonly Ribbon _ink, _hot;
        readonly Fighter _f;
        readonly KasaneSwing[] _cuts = { new(), new(), new() };
        readonly KasaneAnchors.Part[] _parts = new KasaneAnchors.Part[3];
        readonly float[] _weight = new float[3], _seed = new float[3];
        readonly bool[] _red = new bool[3];
        int _live;
        bool _was;
        MoveDef _move;
        float _frame, _facing, _flareUntil;
        Vector2 _feet;

        public KasaneBladeTrail(Transform parent, int order, Fighter f)
        {
            _f = f;
            _go = new GameObject("KasaneBladeTrail");
            _go.transform.SetParent(parent, false);
            _ink = new Ribbon("KasaneBladeTrail_0", _go.transform, MeshKit.Alpha, order);
            _hot = new Ribbon("KasaneBladeTrail_1", _go.transform, Vfx.I != null ? Vfx.I.AddHDR(2.2f) : MeshKit.Additive, order + 1);
            if (Application.isPlaying) _go.AddComponent<MeshOwner>().meshes.AddRange(new[] { _ink.mesh, _hot.mesh });
        }

        public override void Flare() => _flareUntil = Time.unscaledTime + 0.07f;

        /// <summary>The blow this frame belongs to: the one that is live or comes next, of those that land with the sickle or the weight.</summary>
        static HitWindow Blow(MoveDef m, float frame)
        {
            HitWindow best = null;
            foreach (var w in m.hits)
                if (frame <= w.to + 2.5f && System.Array.IndexOf(w.points, HitPoint.Blade) >= 0 && (best == null || w.from < best.from)) best = w;
            return best;
        }

        public override void Tick(bool emit, Vector2 inner, Vector2 outer)
        {
            float now = SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;
            var s = _f != null ? _f.Sprites : null;
            float facing = s != null ? s.Facing : _f != null ? _f.facing : 1f;
            bool gone = _f == null || _f.rig == null || _f.Vanished || s != null && (!s.Body.enabled || s.Body.forceRenderingOff);
            if (gone || facing * _facing < 0f) foreach (var cut in _cuts) cut.Clear();
            _facing = facing;

            var move = !gone && _f.IsAttacking ? _f.move : null;
            var blow = move != null ? Blow(move, _f.MoveTime) : null;
            if (move != _move) _was = false;
            // from three frames ahead of the blow, whether or not the move asks: the cut stands on the frame that hits
            emit = blow != null && (emit || _f.MoveTime >= blow.from - 3f) && _f.MoveTime <= blow.to + 1.5f;
            if (emit)
            {
                var part = blow.chainWhip ? KasaneAnchors.Part.Weight : KasaneAnchors.Part.Sickle;
                Vector2 feet = KasaneAnchors.Stands(_f);
                if (_was && _parts[_live] != part) _was = false;
                if (!_was)
                {
                    Next(now, part, blow);
                    _frame = Mathf.Max(0f, Mathf.Min(_f.MoveTime, blow.from - Lead));
                    _feet = feet;
                }
                // every drawing since the last screen frame, however slow the screen is
                float rate = Mathf.Max(0.1f, _f.PlaybackRate);
                for (float at = _frame; ; at = Mathf.Min(at + 0.75f, _f.MoveTime))
                {
                    float t = Mathf.InverseLerp(_frame, _f.MoveTime, at);
                    if (KasaneAnchors.On(_f, part, at, out var hold, out var end, Vector2.Lerp(_feet, feet, _was ? t : 1f)))
                        Put(hold, end, now - (_f.MoveTime - at) / (60f * rate), part, blow);
                    if (at >= _f.MoveTime) break;
                }
                _frame = _f.MoveTime;
                _feet = feet;
            }
            else _cuts[_live].Close(now);
            _was = emit;
            _move = move;

            float floor = (_f != null && _f.rig != null ? _f.rig.groundY : 0f) + 0.03f, flare = Mathf.Clamp01((_flareUntil - Time.unscaledTime) / 0.07f);
            bool ahead = emit && _f.MoveTime < blow.from;
            _ink.Begin(); _hot.Begin();
            for (int i = 0; i < _cuts.Length; i++)
            {
                var cut = _cuts[i];
                float life = 0.13f + 0.03f * _weight[i];
                if (cut.Count == 0 || now - cut.Last > life) continue;
                bool weight = _parts[i] == KasaneAnchors.Part.Weight;
                // ahead of the blow only a swing well under way shows, so the first drawings leave no flag on the point
                float grown = i == _live && ahead ? KMath.Smooth01(Mathf.InverseLerp(1f, 1.8f, cut.Travel)) : KMath.Smooth01(Mathf.InverseLerp(0.25f, 0.6f, cut.Travel));
                if (grown <= 0f || !cut.Even((weight ? 2.2f : 2.9f) * (0.8f + 0.25f * _weight[i]), floor)) continue;
                float width = (weight ? 0.15f : 0.2f) * _weight[i] * grown;
                float shut = cut.Open ? 0f : Mathf.Clamp01((now - cut.Shut) / 0.06f);
                Vfx.KasaneCutArt(_ink, _hot, now, life, width, weight, _red[i], _seed[i], shut, flare, _f != null && _f.rig != null ? _f.rig.transform.lossyScale.y : 1f);
            }
            _ink.End(); _hot.End();
        }

        void Next(float now, KasaneAnchors.Part part, HitWindow w)
        {
            _cuts[_live].Close(now);
            _live = (_live + 1) % _cuts.Length;
            _cuts[_live].Clear();
            _parts[_live] = part;
            _weight[_live] = (w.heavy || w.launch || w.knockdown || w.critical ? 1.3f : 1f) * (CombatLook.PhaseTwo(_f) ? 1.12f : 1f) *
                (_f.move != null && _f.move.id is KasaneAbilities.Execution or KasaneAbilities.Closed ? 1.25f : 1f);
            _red[_live] = w.level == HitLevel.Unblockable;
            _seed[_live] = Random.value;
        }

        void Put(Vector2 hold, Vector2 end, float time, KasaneAnchors.Part part, HitWindow w)
        {
            var cut = _cuts[_live];
            if (cut.Count > 0 && !cut.Open) return;         // spent
            if (cut.Add(hold, end, time)) return;
            // It turned back. Ahead of the blow that was the windup, and the cut begins here; after it, what the iron does next is no cut.
            if (_f.MoveTime > w.from + 1.5f) { cut.Close(time); return; }
            var corner = cut.End;
            cut.Clear();
            cut.Add(hold, corner, time - 1f / 60f);
            cut.Add(hold, end, time);
        }

        public override void Dispose()
        {
            if (_go == null) return;
            if (Application.isPlaying) Object.Destroy(_go); else Object.DestroyImmediate(_go);
        }
    }

    public partial class Vfx
    {
        static readonly Vector2[] KasaneTmpA = new Vector2[64], KasaneTmpB = new Vector2[64];
        static readonly float[] KasaneAlong = new float[64];

        /// <summary>
        /// Lays even places along the newest <paramref name="length"/> metres of a path of <paramref name="n"/> drawings. Between two of them the iron turns round the hand
        /// that swings it. Then the whole is rounded.
        /// </summary>
        internal static bool KasaneEven(Vector2[] hold, Vector2[] end, float[] time, int n, float length, float floor, Vector2[] at, Vector2[] hand, float[] born, float[] speed)
        {
            KasaneAlong[0] = 0f;
            for (int k = 1; k < n; k++)
            {
                Vector2 ra = end[k - 1] - hold[k - 1], rb = end[k] - hold[k];
                float turn = Mathf.Abs(Vector2.SignedAngle(ra, rb)) * Mathf.Deg2Rad * 0.5f * (ra.magnitude + rb.magnitude);
                bool swings = Mathf.Min(ra.magnitude, rb.magnitude) > 0.35f;
                KasaneAlong[k] = KasaneAlong[k - 1] + Mathf.Max((end[k] - end[k - 1]).magnitude, swings ? turn : 0f);
            }
            float whole = KasaneAlong[n - 1];
            if (whole < 0.2f) return false;
            float start = Mathf.Max(0f, whole - length);
            int places = at.Length, j = 0;
            for (int i = 0; i < places; i++)
            {
                float want = Mathf.Lerp(start, whole, i / (places - 1f));
                while (j < n - 2 && KasaneAlong[j + 1] < want) j++;
                float t = Mathf.InverseLerp(KasaneAlong[j], KasaneAlong[j + 1], want);
                Vector2 ra = end[j] - hold[j], rb = end[j + 1] - hold[j + 1], h = Vector2.Lerp(hold[j], hold[j + 1], t);
                bool swings = Mathf.Min(ra.magnitude, rb.magnitude) > 0.35f;
                hand[i] = h;
                at[i] = swings ? h + KMath.Dir(KMath.Ang(ra) + Vector2.SignedAngle(ra, rb) * t) * Mathf.Lerp(ra.magnitude, rb.magnitude, t) : Vector2.Lerp(end[j], end[j + 1], t);
                born[i] = Mathf.Lerp(time[j], time[j + 1], t);
                speed[i] = (KasaneAlong[j + 1] - KasaneAlong[j]) / Mathf.Max(1f / 120f, time[j + 1] - time[j]);
            }
            for (int pass = 0; pass < 7; pass++)
            {
                for (int i = 0; i < places; i++) KasaneTmpA[i] = at[i];
                for (int i = 0; i < places; i++) KasaneTmpB[i] = hand[i];
                for (int i = 1; i < places - 1; i++)
                {
                    at[i] = KasaneTmpA[i - 1] * 0.25f + KasaneTmpA[i] * 0.5f + KasaneTmpA[i + 1] * 0.25f;
                    hand[i] = KasaneTmpB[i - 1] * 0.25f + KasaneTmpB[i] * 0.5f + KasaneTmpB[i + 1] * 0.25f;
                }
            }
            for (int i = 0; i < places; i++) if (at[i].y < floor) at[i] = new Vector2(at[i].x, floor);
            return true;
        }

        /// <summary>
        /// Paints the path in <see cref="KasaneSwing.At"/>. The sickle: a crescent, light outside and deep inside, whose back is a saw; the teeth go deeper as it dies until only they
        /// are left. The weight: a band with a groove down its middle that pinches at every link and comes apart there. Outline and body go into <paramref name="ink"/>, the hot edge into
        /// <paramref name="hot"/>; either may be null.
        /// </summary>
        internal static void KasaneCutArt(Ribbon ink, Ribbon hot, float now, float life, float width, bool weight, bool red, float seed, float shut, float flare, float scale)
        {
            Vector2[] at = KasaneSwing.At, hand = KasaneSwing.Hand, across = KasaneSwing.Across;
            float[] born = KasaneSwing.Born, speed = KasaneSwing.Speed, wide = KasaneSwing.Wide, run = KasaneSwing.Run;
            int n = at.Length, first = -1;
            run[0] = 0f;
            for (int i = 1; i < n; i++) run[i] = run[i - 1] + (at[i] - at[i - 1]).magnitude;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                Vector2 way = (at[Mathf.Min(n - 1, i + 1)] - at[Mathf.Max(0, i - 1)]).normalized, inward = hand[i] - at[i];
                Vector2 side = new Vector2(-way.y, way.x);
                float turned = Vector2.Dot(side, inward);
                if (turned < 0f) side = -side;
                across[i] = side;
                turned = Mathf.Abs(turned) / Mathf.Max(0.05f, inward.magnitude);        // 1 where it swings round the hand, 0 where it is thrown out along the arm
                float age = Mathf.Clamp01((now - born[i]) / (life * (0.55f + 0.45f * u)));
                wide[i] = 0f;
                if (age >= 1f) { first = -1; continue; }
                if (first < 0) first = i;
                float tail = KMath.Smooth01((u - first / (n - 1f)) / 0.55f + 0.03f), point = 1f - KMath.Smooth01((u - 0.86f) / 0.14f) * Mathf.Lerp(0.7f, 1f, shut);
                float w = width * Mathf.Lerp(weight ? 0.42f : 0.5f, 1f, KMath.Smooth01((turned - 0.12f) / 0.6f)) * tail * point * KMath.Smooth01((speed[i] - 3f) / 9f) * (1f - age * age);
                if (weight)
                {
                    float link = Mathf.Abs(Mathf.Sin((run[n - 1] - run[i]) / 0.24f * Mathf.PI));       // pinched at every link, counted from the weight
                    w *= Mathf.Lerp(1f, link, Mathf.Clamp01(0.12f + 1.5f * age + 0.5f * (1f - u)));
                }
                else
                {
                    float tooth = Mathf.Repeat((run[n - 1] - run[i]) / 0.17f + seed, 1f);              // a saw's slope: long up, straight down
                    w *= 1f - (0.24f + 0.7f * age) * tooth;
                }
                wide[i] = w;
            }
            if (first < 0 || n - first < 3) return;

            float line = 0.018f * Mathf.Min(1.4f, scale);
            Color body = red ? UnguardableRed : weight ? KasaneCoinRim : KasaneSickle, deep = red ? KasaneLedgerRed : weight ? KasaneWeightGlow : KasaneSickleDeep;
            if (ink != null)
            {
                KasaneStrip(ink, first, -1f, 1f, line, line * 1.3f, 0f, KasaneInk);
                KasaneStrip(ink, first, 0f, 1f, 0f, 0f, 0.004f, deep);
                KasaneStrip(ink, first, 0f, weight ? 0.52f : 0.6f, 0f, 0f, 0.004f, body);
                if (weight) KasaneStrip(ink, first, 0.56f, 0.72f, 0f, 0f, 0.03f, KasaneInk);
            }
            // the hot edge goes first
            if (hot != null) KasaneStrip(hot, Mathf.Max(first, n / 5), 0f, 0.24f + 0.3f * flare, 0f, 0f, 0.012f, red ? KasaneWeightCore : weight ? KasaneCoinRim : KasaneSickleCore);
        }

        // A strip of the band between two shares of its width, pushed out by e0 and e1 metres. Nothing where the band is thinner than least.
        static void KasaneStrip(Ribbon rib, int first, float from, float to, float e0, float e1, float least, Color c)
        {
            Vector2[] at = KasaneSwing.At, across = KasaneSwing.Across;
            float[] wide = KasaneSwing.Wide;
            rib.Break();
            for (int i = first; i < at.Length; i++)
            {
                float w = wide[i];
                if (w <= Mathf.Max(0.003f, least)) { rib.Break(); continue; }
                float edge = Mathf.Min(1f, w / 0.05f);
                Vector2 a = at[i] + across[i] * (Mathf.Max(0f, from) * w - e0 * edge), b = at[i] + across[i] * (to * w + e1 * edge);
                rib.Add(a, b, c, c);
            }
            rib.Break();
        }
    }
}
