using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Husk's effects on Act II's roads (docs/act2-sprite-moves/hollow_husk.md): the deck breaks under it. Three furrows behind its knuckles where
    /// others draw one blade's arc, stone that lifts off the boards while it gathers a heave, cracks with violet light in them, a thick ring that goes out along
    /// the deck, slabs that heave up. Act II's sky is bright, so every body is laid over it in saturated violet with a dark rim, and only the cores add light.
    /// <para>
    /// The cues come from <see cref="EchoHuskBout"/>, which only the chapter's <see cref="EchoHuskStyle"/> makes, and from its two own moves
    /// (<see cref="EchoHuskMoves"/>), which only that style starts. Act I's Husk plays none of them.
    /// </para>
    /// What rides a move reads the move's clock and the drawn fist, and ends when the move is cut short. What has struck the deck stays where it struck.
    /// At most six of these live at once for one Husk, and ten puffs of dust.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The additive factor of every light layer here.</summary>
        const float HuskLight = 1.7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterEchoHuskCues()
        {
            EffectCues.Register(EchoHuskBout.GatherCue, (Vector2 p, in CueArgs a) => I.HuskGather(a.owner));
            EffectCues.Register(EchoHuskBout.SwingCue, (Vector2 p, in CueArgs a) => I.HuskSwing(a.owner));
            EffectCues.Register(EchoHuskBout.PressCue, (Vector2 p, in CueArgs a) => I.HuskPress(a.owner));
            EffectCues.Register(EchoHuskBout.QuakeCue, (Vector2 p, in CueArgs a) => I.HuskQuake(a.owner, 1f, true));
            EffectCues.Register(EchoHuskBout.ScrapeCue, (Vector2 p, in CueArgs a) => I.HuskQuake(a.owner, 0.5f, false));
            EffectCues.Register(EchoHuskBout.HitCue, (Vector2 p, in CueArgs a) => I.HuskImpact(p, a.dir, a.scale, false));
            EffectCues.Register(EchoHuskBout.BlockCue, (Vector2 p, in CueArgs a) => I.HuskImpact(p, a.dir, a.scale, true));

            EffectCues.Register(EchoHuskMoves.ClutchTellCue, "tell_danger", (Vector2 p, in CueArgs a) => I.HuskClutch(a.owner));
            EffectCues.Register(EchoHuskMoves.ClutchDropCue, (Vector2 p, in CueArgs a) => I.HuskQuake(a.owner, 0.8f, true));
            EffectCues.Register(EchoHuskMoves.TremorTellCue, "boss_garan_charge_earth", (Vector2 p, in CueArgs a) => I.HuskGather(a.owner));
            EffectCues.Register(EchoHuskMoves.FaultCue, "boss_garan_shiko_stomp", (Vector2 p, in CueArgs a) => I.HuskFault(a.owner));
            EffectCues.Register(EchoHuskMoves.MarkCue, (Vector2 p, in CueArgs a) => { });       // the fault draws where each shock comes up
            EffectCues.Register(EchoHuskMoves.ShockCue, "boss_garan_fissure", (Vector2 p, in CueArgs a) => I.HuskShock(p, a.dir.x));
        }

        /// <summary>The two layers of one effect: what covers and what shines. <paramref name="draw"/> is asked for each with the other's pen empty, and gets the seconds since the cue.</summary>
        void HuskPair(string name, int order, float life, System.Func<EchoHuskInk.Pen, EchoHuskInk.Pen, float, bool> draw)
        {
            Track(name, MeshKit.Alpha, order, life, (rib, u) => draw(new EchoHuskInk.Pen(rib), default, u * life));
            Track(name + "Light", AddHDR(HuskLight), order + 1, life, (rib, u) => draw(default, new EchoHuskInk.Pen(rib), u * life));
        }

        static float HuskSeed() => Random.Range(0f, 40f);

        /// <summary>The middle of the striking fist as it is drawn, and its knuckles.</summary>
        static (Vector2 middle, Vector2 knuckles) HuskFist(Fighter f)
        {
            Vector2 knuckles = f.Sprites != null ? f.Sprites.Contact : (Vector2)f.rig.World(B.HandN, Vector2.zero);
            Vector2 shoulder = f.SeenHips + Vector2.up * 0.35f;
            return (knuckles + (shoulder - knuckles).normalized * 0.14f, knuckles);
        }

        static Vector2 HuskFeet(Fighter f) => new(f.Sprites != null ? f.Sprites.X : f.Pos.x, f.Pos.y);

        static bool HuskIn(Fighter f, MoveDef m) => f != null && f.rig != null && f.state == FState.Attack && f.move == m;

        // ---------------------------------------------------------------- what rides a move
        /// <summary>Three furrows behind the knuckles for as long as the fist travels, which close up after it. Behind its body, but for the scoop, which passes in front of its feet.</summary>
        void HuskSwing(Fighter f)
        {
            if (f == null || !HuskIn(f, f.move) || f.move.hits.Count == 0) return;
            var m = f.move;
            var w = m.hits[0];
            float until = Mathf.Min(w.to, w.from + (w.heavy ? 4 : 2)), weight = !w.heavy ? 0.6f : w.knockdown ? 1f : 0.85f;
            bool scoop = w.level == HitLevel.Low;
            Vector2 feet = HuskFeet(f);
            float face = f.facing, ended = -1f;
            var way = new List<Vector2>(16);
            const float Fade = 10f / 60f;
            HuskPair("HuskSwing", scoop ? Order + 52 : f.rig.baseOrder - 4, m.total / 60f + 0.4f, (ink, light, now) =>
            {
                bool swings = ended < 0f && HuskIn(f, m) && f.MoveTime <= until + 0.5f;
                if (swings)
                {
                    Vector2 at = HuskFist(f).middle - feet;
                    at.x *= face;
                    // a fist that has all but stopped would put a knot in the line
                    if (way.Count == 0 || (at - way[^1]).sqrMagnitude > 0.0081f) way.Add(at);
                }
                else if (ended < 0f) ended = now;
                float gone = ended < 0f ? 0f : (now - ended) / Fade;
                if (gone >= 1f) return false;
                EchoHuskInk.Swing(ink.At(feet, face), light.At(feet, face), way, new Vector2(0f, 1.15f), gone, weight);
                return true;
            });
        }

        /// <summary>
        /// The tell of a heave: broken rings close on the raised fist, and what lies on the deck lifts, to drop as the blow goes. Before the Tremor the deck glimmers
        /// where its shocks will come up.
        /// </summary>
        void HuskGather(Fighter f)
        {
            if (f == null || !HuskIn(f, f.move) || f.move.hits.Count == 0) return;
            var m = f.move;
            float from = f.MoveTime, to = m.hits[0].from - 4f, seed = HuskSeed(), cut = -1f, q = 0f;
            bool tremor = m.id == EchoHuskMoves.Tremor;
            HuskPair("HuskGather", Order + 40, m.total / 60f + 0.3f, (ink, light, now) =>
            {
                bool gathers = cut < 0f && HuskIn(f, m) && f.MoveTime < to;
                if (!gathers && cut < 0f) cut = now;
                float after = cut < 0f ? -1f : (now - cut) * 60f;
                if (after >= EchoHuskInk.PebblesDrop || (after >= 0f && light.On) || f == null) return false;
                if (gathers) q = Mathf.InverseLerp(from, to, f.MoveTime);        // stopped, its stones drop from where they had got to
                Vector2 feet = HuskFeet(f);
                float face = f.facing;
                EchoHuskInk.Gather(ink.At(feet, face), light.At(feet, face), Local(HuskFist(f).middle, feet, face), q, now * 60f, seed, after, tremor, 0f);
                return true;
            });
        }

        static Vector2 Local(Vector2 world, Vector2 origin, float face) => new((world.x - origin.x) * face, world.y - origin.y);

        /// <summary>The air packed up ahead of its fists as it walks its weight in, or, smaller, ahead of its boot. It stays behind where the blow went through.</summary>
        void HuskPress(Fighter f)
        {
            if (f == null || !HuskIn(f, f.move) || f.move.hits.Count == 0) return;
            var m = f.move;
            var w = m.hits[0];
            float start = w.from - 5f, face = f.facing, seed = HuskSeed(), left = -1f, leftAt = 0f, size = w.heavy ? 1f : 0.55f;
            Vector2 at = HuskFist(f).knuckles;
            HuskPair("HuskPress", Order + 42, m.total / 60f, (ink, light, now) =>
            {
                float t = HuskIn(f, m) ? f.MoveTime - start : -1f;
                if (left < 0f && t >= 0f && t < 7f) at = HuskFist(f).knuckles;
                else if (left < 0f && (t >= 7f || !HuskIn(f, m)))
                {
                    if (t < 5f) return false;       // stopped before it struck
                    left = now; leftAt = t;
                }
                if (left >= 0f) t = leftAt + (now - left) * 60f;
                if (t > EchoHuskInk.PressEnds) return false;
                EchoHuskInk.Press(ink.At(at, face), light.At(at, face), t, seed, size);
                return true;
            });
        }

        /// <summary>
        /// The Clutch. While it reaches: red, for no guard stops it, round its fists and along the deck as far as they will get. Once it holds him: two violet
        /// jaws, until it lets go.
        /// </summary>
        void HuskClutch(Fighter f)
        {
            if (f == null || !HuskIn(f, f.move)) return;
            var m = f.move;
            float from = f.MoveTime, seed = HuskSeed(), cut = -1f, dropped = -1f, x0 = f.Pos.x, q = 0f;
            Vector2 at = default;
            HuskPair("HuskClutch", Order + 40, m.total / 60f + 0.3f, (ink, light, now) =>
            {
                if (f == null) return false;
                float t = HuskIn(f, m) ? f.MoveTime : -1f, face = f.facing;
                Vector2 feet = HuskFeet(f);
                if (dropped < 0f && t > EchoHuskMoves.ClutchTakes && t < EchoHuskMoves.ClutchDrops)
                {
                    at = HuskFist(f).knuckles - new Vector2(0.08f * face, 0f);
                    EchoHuskInk.Vice(ink.At(at, face), light.At(at, face), t - EchoHuskMoves.ClutchTakes);
                    return true;
                }
                if (dropped < 0f && t >= EchoHuskMoves.ClutchDrops) dropped = now;
                if (dropped >= 0f)
                {
                    float v = EchoHuskMoves.ClutchDrops - EchoHuskMoves.ClutchTakes + (now - dropped) * 60f;
                    if (v > EchoHuskInk.ViceEnds) return false;
                    EchoHuskInk.Vice(ink.At(at, face), light.At(at, face), v);
                    return true;
                }
                if (t < 0f && cut < 0f) cut = now;          // it took hold of nobody, or was stopped
                float after = cut < 0f ? -1f : (now - cut) * 60f;
                if (after >= EchoHuskInk.PebblesDrop || (after >= 0f && light.On)) return false;
                if (cut < 0f) q = Mathf.InverseLerp(from, 22f, t);
                float reach = 1.6f - Mathf.Abs(f.Pos.x - x0);
                EchoHuskInk.Gather(ink.At(feet, face), light.At(feet, face), Local(HuskFist(f).middle, feet, face), q, now * 60f, seed, after, false, reach);
                return true;
            });
        }

        // ---------------------------------------------------------------- what stays where it struck
        void HuskQuake(Fighter f, float size, bool ring)
        {
            if (f == null || f.rig == null) return;
            float seed = HuskSeed(), face = f.facing;
            Vector2 at = f.Pos;
            HuskPair("HuskQuake", Order + 44, EchoHuskInk.QuakeEnds / 60f, (ink, light, now) =>
            {
                if (now <= 0f && f != null) at.x = HuskFist(f).knuckles.x;       // the cue comes before the blow is drawn
                EchoHuskInk.Quake(ink.At(at, face), light.At(at, face), now * 60f, seed, size, ring);
                return true;
            });
        }

        /// <summary>The Tremor: the quake under its fists, and the fault that runs out from it to where each shock comes up.</summary>
        void HuskFault(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float seed = HuskSeed(), face = f.facing;
            Vector2 feet = f.Pos;
            var m = f.move;
            float fists = 1f, stopped = float.MaxValue;
            HuskPair("HuskFault", Order + 44, EchoHuskInk.FaultEnds / 60f, (ink, light, now) =>
            {
                if (now <= 0f && f != null) fists = Mathf.Clamp((HuskFist(f).knuckles.x - feet.x) * face, 0.6f, 1.3f);
                if (stopped == float.MaxValue && !HuskIn(f, m)) stopped = now * 60f;        // the shocks still to come go with the move
                EchoHuskInk.Fault(ink.At(feet, face), light.At(feet, face), now * 60f, seed, fists, stopped);
                return true;
            });
            for (int i = 0; i < 4; i++) HuskDust(feet + new Vector2(fists * face, 0f), (i - 1.5f) * 0.9f, 1f);
            GameFeel.Shake(0.22f);
        }

        void HuskShock(Vector2 at, float face)
        {
            float seed = HuskSeed();
            if (face == 0f) face = 1f;
            Track("HuskShock", MeshKit.Alpha, Order + 46, EchoHuskInk.ShockEnds / 60f, (rib, u) =>
            {
                EchoHuskInk.Shock(new EchoHuskInk.Pen(rib).At(at, face), u * EchoHuskInk.ShockEnds, seed);
                return true;
            });
            HuskDust(at, -0.8f, 0.9f);
            HuskDust(at, 0.8f, 0.9f);
            GameFeel.Shake(0.08f);
        }

        void HuskDust(Vector2 at, float vx, float scale) =>
            Emit(_dust, at + new Vector2(vx * 0.12f, 0.06f), new Vector2(vx * Random.Range(0.8f, 1.2f), Random.Range(0.25f, 0.6f)), Random.Range(0.24f, 0.36f) * scale,
                Random.Range(0.4f, 0.55f), EchoHuskInk.StoneDust);

        /// <summary>A blow felt, or with <paramref name="guarded"/> stopped. On real time, so it opens in the hit-stop.</summary>
        void HuskImpact(Vector2 at, Vector2 way, float size, bool guarded)
        {
            float seed = HuskSeed(), ends = guarded ? 7f : 10f;
            Dyn("HuskImpact", MeshKit.Alpha, Order + 58, ends / 60f, true, (rib, u) => EchoHuskInk.Impact(new EchoHuskInk.Pen(rib).At(at, 1f), way, u * ends, seed, size, guarded));
        }
    }

    /// <summary>
    /// The shapes, in metres and frames of 60 a second, from a place on the deck or on the body and facing right; a <see cref="Pen"/> puts them where they
    /// belong. They were first drawn over the Husk's own sheets in a picture of Act II and are the same sums here.
    /// </summary>
    static class EchoHuskInk
    {
        public const float PebblesDrop = 12f, PressEnds = 15f, ViceEnds = 14f, QuakeEnds = 58f, FaultEnds = 74f, ShockEnds = 24f;

        static readonly Color Dark = KMath.Hex("#150F2A"), Deep = KMath.Hex("#3B2A8C"), Body = KMath.Hex("#6A4BE8"), Lit = KMath.Hex("#A992FF"), Hot = KMath.Hex("#F1ECFF"),
            Stone = KMath.Hex("#6C6286"), StoneDark = KMath.Hex("#3A3350"), Lip = KMath.Hex("#9A78B8"), RedDark = KMath.Hex("#4A0618");
        public static readonly Color StoneDust = new(0.50f, 0.44f, 0.56f, 0.5f);

        /// <summary>A ribbon seen from a place and a facing. An empty one draws nothing.</summary>
        public readonly struct Pen
        {
            readonly Ribbon _rib;
            readonly Vector2 _at;
            readonly float _face;

            public Pen(Ribbon rib) : this(rib, Vector2.zero, 1f) { }
            Pen(Ribbon rib, Vector2 at, float face) { _rib = rib; _at = at; _face = face; }

            public bool On => _rib != null;
            public Pen At(Vector2 at, float face) => new(_rib, at, face);

            Vector2 World(Vector2 p) => new(_at.x + p.x * _face, _at.y + p.y);
            public void Break() => _rib?.Break();
            public void Add(Vector2 a, Vector2 b, Color ca, Color cb) => _rib?.Add(World(a), World(b), ca, cb);
            public void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc) => _rib?.AddTriangle(World(a), World(b), World(c), ca, cb, cc);
            public void Blob(Vector2 c, float rx, float ry, Color col, float solid, int seg = 16) => _rib?.AddSoftBlob(World(c), rx, ry, col, solid, seg);
        }

        static Color C(Color c, float a) => new(c.r, c.g, c.b, Mathf.Clamp01(a));
        static float Inv(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));
        static float Smooth(float t) => KMath.Smooth01(t);
        static float OutQ(float t) => KMath.Apply(Ease.OutQuad, t);
        static float OutC(float t) => KMath.Apply(Ease.OutCubic, t);
        static float OutX(float t) => KMath.Apply(Ease.OutExpo, t);
        /// <summary>A number from 0 to 1 that is always the same for the same place in the same effect.</summary>
        static float H(float n, float seed)
        {
            float x = Mathf.Sin(n * 12.9898f + seed * 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
        /// <summary>A sine that is never below 0, for a power of it.</summary>
        static float SinPos(float x) => Mathf.Max(0f, Mathf.Sin(x));

        // ---------------------------------------------------------------- the swing
        static readonly List<Vector2> _way = new(96);
        static readonly List<float> _run = new(96);

        /// <summary>The fist's way from the places it was seen at: turned round the shoulder where it swings, straight where it thrusts, and never through the deck.</summary>
        static void Way(List<Vector2> seen, Vector2 pivot)
        {
            _way.Clear();
            for (int k = 0; k + 1 < seen.Count; k++)
            {
                Vector2 a = seen[k], b = seen[k + 1], da = a - pivot, db = b - pivot;
                float ra = da.magnitude, rb = db.magnitude, aa = KMath.Ang(da), d = Mathf.DeltaAngle(aa, KMath.Ang(db));
                bool turn = Mathf.Min(ra, rb) > 0.45f && Mathf.Abs(d) > 8f;
                int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(turn ? Mathf.Abs(d) / 9f : 0f, (b - a).magnitude / 0.12f)), 1, 14);
                for (int i = _way.Count == 0 ? 0 : 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    Vector2 p = turn ? pivot + KMath.Dir(aa + d * t) * Mathf.Lerp(ra, rb, t) : Vector2.Lerp(a, b, t);
                    p.y = Mathf.Max(p.y, 0.19f);
                    _way.Add(p);
                }
            }
        }

        public static void Swing(Pen ink, Pen light, List<Vector2> seen, Vector2 pivot, float gone, float weight)
        {
            Way(seen, pivot);
            if (_way.Count < 3) return;
            _run.Clear();
            _run.Add(0f);
            for (int i = 1; i < _way.Count; i++) _run.Add(_run[i - 1] + (_way[i] - _way[i - 1]).magnitude);
            float whole = _run[^1], longest = Mathf.Min(whole, 1.75f * weight), thick = Mathf.Sqrt(weight);
            if (whole < 0.12f) return;
            Furrow(ink, light, 0, 0.135f, 0.115f, 1f, whole, longest, pivot, gone, thick);
            Furrow(ink, light, 1, -0.01f, 0.13f, 0.82f, whole, longest, pivot, gone, thick);
            Furrow(ink, light, 2, -0.155f, 0.10f, 0.6f, whole, longest, pivot, gone, thick);
        }

        /// <summary>One knuckle's furrow, pointed behind and blunt at the fist. The inner ones are shorter, and each tail runs up to the fist as it goes.</summary>
        static void Furrow(Pen ink, Pen light, int which, float off, float wide, float share, float whole, float longest, Vector2 pivot, float gone, float thick)
        {
            float tail = whole - longest * share;
            tail = Mathf.Lerp(tail, whole, OutQ(gone) * 0.96f);
            if (whole - tail < 0.03f) return;
            const int N = 16;
            for (int layer = 0; layer < 3; layer++)
            {
                var pen = layer == 2 ? light : ink;
                if (!pen.On) continue;
                pen.Break();
                int k = 1;
                for (int i = 0; i <= N; i++)
                {
                    float s = i / (float)N, at = Mathf.Lerp(tail, whole, s);
                    while (k < _run.Count - 1 && _run[k] < at - 1e-6f) k++;
                    Vector2 p = Vector2.Lerp(_way[k - 1], _way[k], (at - _run[k - 1]) / Mathf.Max(1e-5f, _run[k] - _run[k - 1]));
                    Vector2 d = _way[k] - _way[Mathf.Max(0, k - 2)];
                    Vector2 side = d.sqrMagnitude > 1e-10f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                    if (Vector2.Dot(side, p - pivot) < 0f) side = -side;
                    float body = Mathf.Pow(Mathf.Min(1f, s * 2.4f), 0.7f) * (1f - 0.35f * Mathf.Max(0f, s - 0.82f) / 0.18f);
                    float w = wide * thick * body * (1f - 0.55f * gone) * 0.5f, rough = 1f + 0.16f * Mathf.Sin(s * 19f + which * 2.1f) * (1f - s);
                    float a = Mathf.Min(1f, s * 3.2f) * (1f - gone * gone * gone);
                    Vector2 c = p + side * (off * thick + 0.02f * (1f - s));
                    if (layer == 0) pen.Add(c + side * (w * rough + 0.022f * body), c - side * (w * rough + 0.022f * body), C(Dark, 0.9f * a), C(Dark, 0.9f * a));
                    else if (layer == 1)
                        pen.Add(c + side * (w * rough), c - side * (w * rough), C(Color.Lerp(Deep, Lit, Mathf.Pow(s, 1.8f)), 0.98f * a), C(Color.Lerp(Deep, Body, Mathf.Pow(s, 0.8f)), 0.98f * a));
                    else pen.Add(c + side * (w * 0.72f), c + side * (w * 0.1f), C(Hot, 0.75f * a * s * s * s), C(Body, 0f));
                }
                pen.Break();
            }
        }

        // ---------------------------------------------------------------- the gathering before a heave
        /// <summary>A piece of the deck: five corners, darker below, its upper edges lit.</summary>
        static void Chip(Pen pen, Vector2 c, float size, float rot, float a, float seed, float lit)
        {
            if (!pen.On || a <= 0f || size <= 0f) return;
            const int N = 5;
            Vector2 Corner(int i)
            {
                float r = size * (0.62f + 0.42f * H(i + 3, seed));
                Vector2 d = KMath.Dir(rot + i * 360f / N + 14f * H(i + 9, seed));
                return c + new Vector2(d.x * r, d.y * r * 0.78f);
            }
            Color middle = C(Color.Lerp(StoneDark, Stone, 0.55f), a);
            for (int i = 0; i < N; i++)
            {
                Vector2 p = Corner(i), q = Corner((i + 1) % N);
                float rise = p.y + q.y - 2f * c.y;
                Color col = C(Color.Lerp(StoneDark, Stone, Mathf.Clamp01(0.5f + 0.5f * rise / (size * 1.2f))), a);
                pen.Tri(c, p, q, middle, col, col);
                if (rise <= size * 0.5f) continue;
                Vector2 into = (c - (p + q) * 0.5f).normalized * (size * 0.16f);
                pen.Break();
                pen.Add(p, p + into, C(Lit, a * lit), C(Lit, 0f));
                pen.Add(q, q + into, C(Lit, a * lit), C(Lit, 0f));
                pen.Break();
            }
        }

        static void Arc(Pen pen, Vector2 c, float r, float mid, float sweep, float w, Color outer, Color inner, float sy = 1f)
        {
            if (!pen.On) return;
            const int N = 12;
            pen.Break();
            for (int i = 0; i <= N; i++)
            {
                float s = i / (float)N, p = i == 0 || i == N ? 0f : Mathf.Pow(SinPos(s * Mathf.PI), 0.6f);
                Vector2 d = KMath.Dir(mid + (s - 0.5f) * sweep);
                d.y *= sy;
                pen.Add(c + d * (r + w * 0.5f * p), c + d * (r - w * 0.5f * p), outer, inner);
            }
            pen.Break();
        }

        /// <summary>
        /// <paramref name="q"/>: 0 to 1 over the wind-up. <paramref name="t"/>: frames since it began. <paramref name="after"/>: frames since the blow went, below 0 before.
        /// <paramref name="red"/>: over 0 for a hold no guard stops, and how far ahead it gets.
        /// </summary>
        public static void Gather(Pen ink, Pen light, Vector2 fist, float q, float t, float seed, float after, bool shocks, float red)
        {
            bool warns = red > 0f;
            Color main = warns ? Vfx.UnguardableRed : Body, deep = warns ? RedDark : Dark, lit = warns ? Vfx.UnguardableRed : Lit;
            if (after < 0f)
            {
                float grow = Smooth(q / (warns ? 0.2f : 0.3f));
                for (int k = 0; k < 3; k++)                     // broken rings closing on the fist, each quicker than the last
                {
                    float u = Mathf.Repeat(q * (1.6f + q) + k / 3f, 1f), r = Mathf.Lerp(0.62f, 0.24f, Smooth(u)), a = Mathf.Sin(u * Mathf.PI) * grow;
                    float turn = 200f * k + t * (k % 2 == 1 ? 2.2f : -2.2f), w = (0.045f + 0.055f * u) * (0.6f + 0.4f * q);
                    for (int half = 0; half < 2; half++)
                    {
                        Arc(ink, fist, r, turn + 180f * half, 105f, w + 0.03f, C(deep, 0.8f * a), C(deep, 0.8f * a));
                        Arc(ink, fist, r, turn + 180f * half, 100f, w, C(lit, 0.95f * a), C(main, 0.9f * a));
                        Arc(light, fist, r - 0.01f, turn + 180f * half, 80f, w * 0.4f, C(Hot, 0.55f * a * q), C(main, 0f));
                    }
                }
                if (q > 0.72f) light.Blob(fist, 0.2f * q, 0.2f * q, C(main, 0.5f * Inv(0.72f, 1f, q)), 0.2f);
                if (warns)                                       // and along the deck, how far its hands will get
                {
                    Vector2 a = new(0.45f, -0.07f), b = new(0.45f + (red - 0.45f) * OutC(q / 0.5f), -0.07f);
                    float w = 0.03f * (0.7f + 0.3f * Mathf.Sin(t * 0.9f));
                    for (int layer = 0; layer < 2; layer++)
                    {
                        float m = w * (layer == 0 ? 1.8f : 1f);
                        Color col = layer == 0 ? deep : main;
                        ink.Break();
                        ink.Add(a + Vector2.up * (m * 0.3f), a - Vector2.up * (m * 0.3f), C(col, 0f), C(col, 0f));
                        ink.Add(b + Vector2.up * m, b - Vector2.up * m, C(col, (layer == 0 ? 0.8f : 1f) * grow), C(col, (layer == 0 ? 0.8f : 1f) * grow));
                        ink.Break();
                    }
                }
                if (shocks && light.On)                          // a hairline glimmer where the shocks will come up
                    foreach (var (x, _) in EchoHuskMoves.Shocks)
                        Crack(light, new Vector2(x - 0.34f, -0.09f), new Vector2(x + 0.34f, -0.09f), 4, 0.02f, Smooth((q - 0.35f) / 0.5f) * (0.6f + 0.4f * Mathf.Sin(t * 0.5f + x * 3f)), seed + x, Body);
            }
            for (int i = 0; i < 6; i++)                          // what lies on the deck lifts, and drops as the blow goes
            {
                float size = 0.035f + 0.03f * H(i + 20, seed), a = Smooth(q / 0.25f);
                float up = (0.10f + 0.26f * H(i + 40, seed)) * Smooth((q - 0.1f * H(i, seed + 1f)) / 0.8f) + 0.012f * Mathf.Sin(t * 0.35f + i * 1.7f) * q;
                if (after >= 0f)
                {
                    up = Mathf.Max(0f, up - 11f * (after / 60f) * (after / 60f));
                    a = 1f - Inv(7f, PebblesDrop, after);
                }
                Chip(ink, new Vector2(-0.62f + 0.27f * i + 0.12f * H(i, seed), size * 0.5f + up), size, 40f * i + t * (1.5f + i % 3), a, seed + i, 0.9f);
            }
        }

        // ---------------------------------------------------------------- the deck breaks
        /// <summary>A break in stone from <paramref name="a"/> to <paramref name="b"/>: a few long straight pieces with a hard kink between them, wide where it starts, a point where it ends (<paramref name="upto"/> of the way).</summary>
        static void Crack(Pen pen, Vector2 a, Vector2 b, int n, float w, float alpha, float seed, Color col, float upto = 1f)
        {
            if (!pen.On || alpha <= 0.003f || upto <= 0f || w <= 0.001f) return;
            const float Jag = 0.05f;
            Vector2 Corner(int i)
            {
                if (i == 0) return a;
                if (i == n) return b;
                float s = i / (float)n + 0.35f / n * (H(i + 7, seed) - 0.5f) * 2f;
                return a + (b - a) * s + Vector2.up * (Jag * (i % 2 == 1 ? 1f : -1f) * (0.35f + 0.65f * H(i + 1, seed)));
            }
            col = C(col, alpha);
            pen.Break();
            for (int i = 0; i <= n; i++)
            {
                float s = i / (float)n;
                Vector2 p = Corner(i);
                bool last = s > upto;
                if (last)
                {
                    float t = (upto - (i - 1) / (float)n) * n;
                    if (t <= 0f) break;
                    p = Vector2.Lerp(Corner(i - 1), p, t);
                    s = upto;
                }
                float ww = w * Mathf.Pow(Mathf.Max(0f, 1f - s / Mathf.Max(0.001f, upto)), 0.6f) * (0.7f + 0.6f * H(i + 30, seed));
                pen.Add(p + Vector2.up * (ww * 0.8f), p - Vector2.up * ww, col, col);
                if (last) break;
            }
            pen.Break();
        }

        /// <summary>One crack with all that belongs to it: the lit lip below, the dark, the violet that shows in it while it is fresh, and a fork.</summary>
        static void Broken(Pen ink, Pen light, Vector2 a, Vector2 b, int n, float w, float seed, float grow, float close, float glow, bool fork)
        {
            if (close >= 1f) return;
            Crack(ink, a - Vector2.up * (w * 0.55f), b - Vector2.up * (w * 0.3f), n, w, 0.5f * (1f - close), seed, Lip, grow);
            Crack(ink, a, b, n, w, 1f - 0.3f * close, seed, Dark, grow);
            Crack(light, a, b, n, w * 0.55f, glow, seed, Body, grow * 0.92f);
            if (!fork || grow <= 0.45f) return;
            Vector2 from = Vector2.Lerp(a, b, Mathf.Lerp(0.38f, 0.6f, H(3f, seed)));
            Vector2 to = from + (b - a) * 0.28f + Vector2.up * ((H(5f, seed) > 0.35f ? -1f : 1f) * Mathf.Abs(b.x - a.x) * 0.10f - 0.02f);
            float g = Inv(0.45f, 1f, grow);
            Crack(ink, from, to, 2, w * 0.55f, 1f - 0.3f * close, seed + 2f, Dark, g);
            Crack(light, from, to, 2, w * 0.28f, glow, seed + 2f, Body, g);
        }

        static readonly (float x, float y, float w)[] Rays = { (1.30f, 0.01f, 0.052f), (-1.0f, 0f, 0.048f), (0.86f, -0.27f, 0.040f), (-0.60f, -0.25f, 0.036f), (0.12f, -0.40f, 0.034f) };

        /// <summary>The place its fists meet the deck, <paramref name="f"/> frames after they did.</summary>
        public static void Quake(Pen ink, Pen light, float f, float seed, float size, bool ring) => Quake(ink, light, Vector2.zero, f, seed, size, ring);

        static void Quake(Pen ink, Pen light, Vector2 c, float f, float seed, float size, bool ring)
        {
            if (f < 0f || f >= QuakeEnds) return;
            float grow = OutX((f + 1f) / 8f), close = Inv(42f, QuakeEnds, f), glow = Mathf.Pow(1f - Inv(2f, 30f, f), 1.5f);
            Vector2 o = c + new Vector2(0f, -0.07f * size);
            for (int i = 0; i < Rays.Length; i++)
            {
                float r = size * (0.85f + 0.3f * H(i, seed));
                Broken(ink, light, o, o + new Vector2(Rays[i].x, Rays[i].y) * r, i < 2 ? 4 : 3, Rays[i].w * size * (1f - close), seed + i * 3f, grow, close, glow, i < 4);
            }
            // the dent under the fists
            const int N = 9;
            float d = size * 0.17f * grow * (1f - close);
            Vector2 Rim(int i)
            {
                float g = 2f * Mathf.PI * i / N;
                return o + new Vector2(Mathf.Cos(g) * d * (1f + 0.5f * H(i, seed + 2f)), Mathf.Sin(g) * d * 0.36f * (1f + 0.5f * H(i + 4, seed + 2f)));
            }
            if (d > 0.005f)
                for (int i = 0; i < N; i++)
                {
                    ink.Tri(o, Rim(i), Rim((i + 1) % N), Dark, Dark, Dark);
                    light.Tri(o, Rim(i), Rim((i + 1) % N), C(Body, glow), C(Body, 0f), C(Body, 0f));
                }
            if (ring && f < 22f) Ring(ink, light, o, f / 22f, f, seed, size);
            int chips = Mathf.RoundToInt(8f * size);
            for (int i = 0; ink.On && i < chips; i++)            // broken stone: up, over, and it lies there
            {
                float vx = (H(i, seed + 5f) - 0.42f) * 3.6f * size, vy = (2.2f + 2.4f * H(i + 11, seed + 5f)) * Mathf.Sqrt(size), t = f / 60f;
                const float K = 1.4f, G = 13f;
                float y0 = -0.03f - 0.15f * H(i + 3, seed), x = c.x + (H(i + 5, seed) - 0.5f) * 0.3f + vx * (1f - Mathf.Exp(-K * t)) / K;
                float y = Mathf.Max(y0, y0 + vy * t - 0.5f * G * t * t), lands = vy * 2f / G * 60f, s = (0.045f + 0.065f * H(i + 17, seed)) * Mathf.Pow(size, 0.6f);
                Chip(ink, new Vector2(x, c.y + y + s * 0.35f), s, i * 47f + Mathf.Min(f, lands) * (i % 2 == 1 ? 9f : -7f), 1f - Inv(40f, 54f, f), seed + i * 3f, 0.5f + 0.5f * (1f - Inv(0f, 20f, f)));
            }
        }

        /// <summary>The weight goes out along the deck: a thick flat ring that breaks up as it runs, and stands up at both its ends.</summary>
        static void Ring(Pen ink, Pen light, Vector2 o, float u, float f, float seed, float size)
        {
            float r = size * Mathf.Lerp(0.22f, 1.5f, OutC(u)), a = 1f - Mathf.Pow(u, 1.6f), w = size * Mathf.Lerp(0.34f, 0.05f, OutQ(u));
            const int N = 40;
            for (int layer = 0; layer < 3; layer++)
            {
                var pen = layer == 2 ? light : ink;
                if (!pen.On) continue;
                pen.Break();
                for (int i = 0; i <= N; i++)
                {
                    float g = 2f * Mathf.PI * i / N, gap = 0.5f + 0.5f * Mathf.Sin(g * 3f + seed) * Mathf.Sin(g * 5f + seed * 2f), hold = Mathf.Clamp01((gap - u * 0.95f) * 5f + 0.6f);
                    Vector2 e = new(Mathf.Cos(g), Mathf.Sin(g) * 0.21f), q = o + new Vector2(0f, 0.02f);
                    float ww = w * (0.35f + 0.65f * hold) * hold;
                    if (layer == 0) pen.Add(q + e * (r + 0.03f * hold), q + e * (r - ww - 0.02f * hold), C(Dark, 0.75f * a * hold), C(Dark, 0f));
                    else if (layer == 1) pen.Add(q + e * r, q + e * (r - ww), C(Lit, a * hold), C(Body, 0.30f * a * hold));
                    else pen.Add(q + e * r, q + e * (r - ww * 0.3f), C(Hot, 0.55f * a * a * hold), C(Body, 0f));
                }
                pen.Break();
            }
            float height = size * Mathf.Lerp(0.40f, 0.15f, u) * Smooth(Inv(1f, 5f, f));
            Wall(ink, light, o + new Vector2(-(r - 0.02f), 0.04f), -1f, height, a);
            Wall(ink, light, o + new Vector2(r - 0.02f, 0.04f), 1f, height, a);
        }

        /// <summary>A front of pressure that stands up from the deck: thick at the foot, its crest curling the way it runs.</summary>
        static void Wall(Pen ink, Pen light, Vector2 foot, float face, float height, float a)
        {
            if (a <= 0.01f || height <= 0.03f) return;
            const int N = 10;
            float top = Mathf.Sin(Mathf.PI * 0.56f);
            for (int layer = 0; layer < 3; layer++)
            {
                var pen = layer == 2 ? light : ink;
                if (!pen.On) continue;
                pen.Break();
                for (int i = 0; i <= N; i++)
                {
                    float s = i / (float)N;
                    Vector2 p = foot + new Vector2(face * height * (0.10f + 0.62f * Mathf.Pow(s, 2.2f)), height * Mathf.Sin(s * Mathf.PI * 0.56f) / top);
                    Vector2 back = new(-face * height * (0.62f * Mathf.Pow(1f - s, 1.1f) + 0.015f), -0.10f * height * s);
                    if (layer == 0) pen.Add(p + new Vector2(face * 0.03f, 0.02f), p + back * 1.12f, C(Dark, 0.8f * a), C(Dark, 0f));
                    else if (layer == 1) pen.Add(p, p + back, C(Color.Lerp(Lit, Body, Mathf.Pow(s, 0.7f)), a), C(Deep, 0.35f * a * (1f - s)));
                    else pen.Add(p, p + back * 0.16f, C(Hot, 0.6f * a * (1f - s)), C(Body, 0f));
                }
                pen.Break();
            }
        }

        // ---------------------------------------------------------------- the tremor
        /// <summary>
        /// The quake under its fists, <paramref name="fists"/> metres ahead of its feet, and the crack that runs out along the deck from there. The crack is under each shock's place six
        /// frames before it comes up, so there is something to jump over. It runs no further once the move is <paramref name="stopped"/>, in the same frames.
        /// </summary>
        public static void Fault(Pen ink, Pen light, float f, float seed, float fists, float stopped)
        {
            if (f < 0f || f >= FaultEnds) return;
            const float Early = 6f;
            float ran = Mathf.Min(f, stopped);
            Quake(ink, light, new Vector2(fists, 0f), f, seed, 0.8f, true);
            var shocks = EchoHuskMoves.Shocks;
            var (lastX, lastAt) = shocks[^1];
            float end = lastX + 0.45f, head = end, fromAt = 0f, fromX = fists + 0.1f;
            for (int k = 0; k <= shocks.Length; k++)
            {
                float toAt = k < shocks.Length ? shocks[k].after - Early : lastAt, toX = k < shocks.Length ? shocks[k].ahead + 0.05f : end;
                if (ran <= toAt) { head = Mathf.Lerp(fromX, toX, Inv(fromAt, toAt, ran)); break; }
                (fromAt, fromX) = (toAt, toX);
            }
            float close = Inv(56f, FaultEnds, f), glow = 1f - Inv(26f, 52f, f);
            Broken(ink, light, new Vector2(fists, -0.10f), new Vector2(end, -0.10f), 9, 0.07f * (1f - close), seed + 31f, Mathf.Clamp01((head - fists) / (end - fists)), close, glow, false);
            if (f < lastAt && f < stopped) Wall(ink, light, new Vector2(head - 0.1f, -0.08f), 1f, 0.24f, 1f);      // what drives it: a hump of pressure on the deck
            for (int k = 0; k < shocks.Length; k++)
            {
                float t = f - shocks[k].after + Early;
                if (t <= 0f || ran <= shocks[k].after - Early) continue;
                Vector2 c = new(shocks[k].ahead, -0.10f);
                float g = OutX(t / 8f), w = 0.038f * (1f - close);
                Broken(ink, light, c, c + new Vector2(-0.30f, -0.17f), 2, w, seed + k * 7f, g, close, glow, false);
                Broken(ink, light, c, c + new Vector2(0.26f, -0.22f), 2, w, seed + k * 7f + 1f, g, close, glow, false);
                Broken(ink, light, c, c + new Vector2(0.30f, 0.055f), 2, w, seed + k * 7f + 2f, g, close, glow, false);
            }
        }

        /// <summary>Slabs of the deck heave up with the pressure behind them, stand a moment and sink back. <paramref name="f"/>: frames since it struck.</summary>
        public static void Shock(Pen ink, float f, float seed)
        {
            if (f < 0f || f >= ShockEnds) return;
            float up = OutX((f + 1f) / 4f) * (1f - Smooth(Inv(8f, 22f, f))), a = 1f - Inv(17f, ShockEnds, f), burst = 1f - Inv(6f, 12f, f), spent = Inv(3f, 12f, f);
            for (int k = 0; burst > 0f && k < 5; k++)            // tongues of it stand out of the crack, and are the first to go
            {
                float x = (k - 2) * 0.13f, height = (0.64f - 0.13f * Mathf.Abs(k - 2) + 0.1f * H(k, seed)) * OutX((f + 1.5f) / 5f) * (1f - 0.75f * spent * spent);
                Vector2 foot = new(x, -0.02f), way = new(x * 0.7f * height, height + 0.02f), side = new Vector2(-way.y, way.x).normalized * (0.09f * (1f - 0.6f * Inv(2f, 12f, f)));
                ink.Tri(foot + side * 1.35f, foot - side * 1.35f, foot + way * 1.04f, C(Dark, 0.7f * burst), C(Dark, 0.7f * burst), C(Dark, 0f));
                ink.Tri(foot + side, foot - side, foot + way, C(Body, 0.95f * burst), C(Body, 0.95f * burst), C(Body, 0.8f * burst));
                ink.Tri(foot + side * 0.42f, foot - side * 0.42f, foot + way * 0.62f, C(Hot, 0.95f * burst), C(Hot, 0.95f * burst), C(Hot, 0.5f * burst));
            }
            for (int k = 0; k < 4; k++)                          // four slabs, tilted away from the middle
            {
                float side = k < 2 ? -1f : 1f, far = k is 0 or 3 ? 1f : 0.42f, tilt = side * (16f + 26f * far) + 8f * (H(k, seed) - 0.5f);
                float wide = 0.11f + 0.03f * H(k + 4, seed), tall = 0.42f - 0.17f * far + 0.06f * H(k + 8, seed);
                Vector2 o = new(side * (0.31f * far + 0.03f), -0.06f - tall * 0.9f * (1f - up)), d = KMath.Dir(90f - tilt), n = new Vector2(d.y, -d.x) * wide;
                Vector2 Out(Vector2 p) => new(p.x, Mathf.Max(p.y, -0.10f));     // what is still in the deck isn't seen
                Vector2 p0 = Out(o - n), p1 = Out(o + n), p2 = Out(o + n * 0.72f + d * (tall * (0.86f + 0.2f * H(k + 2, seed)))), p3 = Out(o - n * 0.8f + d * tall), lip = new(0f, -0.028f);
                ink.Tri(p0, p1, p2, C(StoneDark, a), C(StoneDark, a), C(Stone, a));
                ink.Tri(p0, p2, p3, C(StoneDark, a), C(Stone, a), C(Stone, a));
                ink.Break();
                ink.Add(p3, p3 + lip, C(Lit, a), C(Lit, 0.1f * a));
                ink.Add(p2, p2 + lip, C(Lit, a), C(Lit, 0.1f * a));
                ink.Break();
            }
        }

        // ---------------------------------------------------------------- the blow that lands
        /// <summary>Short and hard: blunt wedges driven out from under the knuckles, pressed flat along the blow. They split off as splinters and are gone in ten frames.</summary>
        public static void Impact(Pen ink, Vector2 way, float f, float seed, float size, bool guarded)
        {
            float u = f / (guarded ? 7f : 10f);
            if (u < 0f || u >= 1f) return;
            Vector2 d = way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.right, n = new(-d.y, d.x);
            float r = size * (guarded ? 0.27f : 0.40f), grow = OutX((f + 1.6f) / 4f), off = Inv(0.25f, 1f, u);
            int spikes = guarded ? 5 : 9;
            Vector2 Put(float deg, float far) => d * (Mathf.Cos(deg * Mathf.Deg2Rad) * far * 0.78f) + n * (Mathf.Sin(deg * Mathf.Deg2Rad) * far);
            for (int layer = 0; layer < 4; layer++)
            {
                if (layer == 3 && u > 0.5f) break;
                float m = layer switch { 0 => 1.16f, 1 => 1f, 2 => 0.74f, _ => 0.50f };
                Color col = C(layer switch { 0 => Dark, 1 => Body, 2 => Lit, _ => Hot }, (layer == 0 ? 0.9f : 1f) * (1f - off * off * off * off));
                for (int i = 0; i < spikes; i++)
                {
                    float mid = guarded ? 120f + 120f * i / (spikes - 1) : 360f * i / spikes + 26f * (H(i, seed) - 0.5f);      // thrown back off a guard
                    float half = (25f + 9f * H(i + 9, seed)) * (1f - 0.82f * off) * (layer == 0 ? 1.12f : 1f), far = r * (0.86f + 0.55f * H(i + 5, seed));
                    float root = r * (0.30f + 1.05f * off * (0.8f + 0.4f * H(i + 2, seed))), tip = far * grow * (1f + 0.45f * off) * m;
                    if (tip - root < 0.02f) continue;
                    if (off > 0f) half = Mathf.Atan2(r * 0.45f * half * Mathf.Deg2Rad, root) * Mathf.Rad2Deg;                // no wider than it was as it flies
                    ink.Tri(Put(mid - half, root), Put(mid + half, root), Put(mid, tip), col, col, col);
                }
                if (off <= 0f) ink.Blob(Vector2.zero, r * 0.42f * m, r * 0.42f * m, col, 0.92f, 9);
            }
        }

        // ---------------------------------------------------------------- its weight, and its hands
        /// <summary>The air packed up ahead of its fists: one blunt front, and what it drags along above and below. <paramref name="f"/>: 0 as it leans in, 5 as the blow goes live.</summary>
        public static void Press(Pen ink, Pen light, float f, float seed, float size)
        {
            if (f < 0f || f > PressEnds) return;
            float grow = OutQ((f + 1f) / 6f), gone = Inv(7f, PressEnds, f), a = grow * (1f - Mathf.Pow(gone, 1.5f)), r = size * (0.50f + 0.10f * grow + 0.22f * gone);
            Vector2 o = new(-size * (0.26f - 0.10f * gone), 0f);
            const int N = 14;
            for (int layer = 0; layer < 3; layer++)
            {
                var pen = layer == 2 ? light : ink;
                if (!pen.On) continue;
                pen.Break();
                for (int i = 0; i <= N; i++)
                {
                    float s = i / (float)N * 2f - 1f, g = s * 74f * Mathf.Deg2Rad, prof = 1f - Mathf.Pow(Mathf.Abs(s), 2.2f), w = size * (0.20f * prof + 0.02f) * (1f - 0.75f * gone);
                    float open = a * (gone <= 0f ? 1f : Mathf.Clamp01((Mathf.Abs(s) - gone * 0.9f) * 6f + 0.2f));       // it opens in the middle
                    Vector2 e = new(Mathf.Cos(g) * 0.80f, Mathf.Sin(g)), q = o + e * r;
                    if (layer == 0) pen.Add(q + e * (0.026f * size), q - e * (w + 0.024f * size), C(Dark, 0.85f * open), C(Dark, 0.35f * open));
                    else if (layer == 1) pen.Add(q, q - e * w, C(Lit, open), C(Body, 0.75f * open));
                    else pen.Add(q - e * 0.01f, q - e * (w * 0.34f), C(Hot, 0.7f * open * prof), C(Body, 0f));
                }
                pen.Break();
            }
            for (int i = 0; i < 6; i++)
            {
                int row = i / 2;
                float y = (i % 2 == 1 ? 1f : -1f) * size * (0.26f + 0.13f * row + 0.04f * H(i, seed)), x1 = o.x + r * 0.80f * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y / (r * r))) - 0.05f;
                float run = size * (0.55f - 0.10f * row + 0.2f * H(i + 4, seed)) * grow, w = size * (0.034f - 0.007f * row) * (1f - gone);
                Vector2 p = new(x1 - run * (1f - gone), y * 1.04f), q = new(x1 - run * gone * 0.2f, y);
                ink.Tri(q + Vector2.up * (w * 1.6f), q - Vector2.up * (w * 1.6f), p, C(Dark, 0.8f * a), C(Dark, 0.8f * a), C(Dark, 0f));
                ink.Tri(q + Vector2.up * w, q - Vector2.up * w, p, C(Body, a), C(Body, a), C(Body, 0f));
            }
        }

        /// <summary>Two jaws close on what its fists hold, and shake with the strain. <paramref name="f"/>: frames since they closed, 10 as they let go.</summary>
        public static void Vice(Pen ink, Pen light, float f)
        {
            if (f < 0f || f > ViceEnds) return;
            float shut = OutX((f + 1f) / 4f), a = 1f - Inv(9f, ViceEnds, f), shake = 0.012f * Mathf.Sin(f * 2.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 o = new(side * Mathf.Lerp(0.34f, 0.05f, shut) + shake, 0f);
                float mid = 90f - 90f * side;
                for (int k = 0; k < 2; k++)
                {
                    float r = 0.36f + 0.13f * k, al = k == 0 ? a : 0.6f * a, w = 0.10f - 0.03f * k;
                    Arc(ink, o, r, mid, 128f, w + 0.04f, C(Dark, 0.8f * al), C(Dark, 0.8f * al), 1.05f);
                    Arc(ink, o, r, mid, 120f, w, C(Lit, 0.98f * al), C(Body, 0.95f * al), 1.05f);
                }
                Arc(light, o, 0.33f, mid, 90f, 0.035f, C(Hot, 0.8f * a), C(Body, 0f), 1.05f);
            }
        }
    }
}
