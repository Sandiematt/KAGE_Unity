using UnityEngine;
using static Kage.TakashiAbilities;

namespace Kage
{
    /// <summary>
    /// The Echo Susanoo, second part (see Vfx.TakashiSusanoo.cs): how it comes and goes, the air round it, the sea behind its blade, the seams in the deck, and the black sun.
    /// </summary>
    public partial class Vfx
    {
        // ---------------------------------------------------------------- it comes
        /// <summary>He is folded together, and light comes to him over the deck from all sides. Ribs of it lie round him already, drawn by nobody, a little wider with each breath.</summary>
        void TitanGather(Fighter f)
        {
            if (f == null) return;
            var w = TitanWatch.Of(f);
            Track("TitanGather", MeshKit.Alpha, Order + 22, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || w.Now != TitanWatch.State.Gathers) return false;
                float u = Mathf.Clamp01(w.Age / (float)Mathf.Max(1, w.Frames)), t = w.Age;
                Vector2 p = new(f.Pos.x, f.Floor), him = p + Vector2.up * 1.25f;
                // streams along the deck and out of the air into him
                for (int i = 0; i < 24; i++)
                {
                    float v = Mathf.Repeat(t * (.014f + .016f * u) + Hash(i, 1), 1f), a = i < 10 ? i % 2 * 180f + 24f * Hash(i, 2) * (i % 2 == 0 ? 1f : -1f) : 30f + 120f * Hash(i, 3), far = 4.6f + 1.6f * Hash(i, 4);
                    float show = Mathf.Sin(Mathf.PI * v) * Mathf.Clamp01(u * 3f);
                    Vector2 from = him + KMath.Dir(a) * (far * (1f - v)), to = him + KMath.Dir(a + 10f) * (far * Mathf.Max(0f, 1f - v - .15f));
                    if (from.y < p.y + .05f) from.y = p.y + .05f;
                    if (to.y < p.y + .05f) to.y = p.y + .05f;
                    TitanStroke(r, from, to, (from + to) * .5f + Vector2.up * .14f, .055f * show, Lit(TitanAmber, show), Lit(i % 3 == 0 ? TitanFoam : TitanGold, show));
                }
                // the ribs that are not there yet
                float ribs = Mathf.Clamp01((u - .32f) / .6f), beat = 1f + .07f * Mathf.Sin(t * .42f) * ribs;
                for (int s = -1; s <= 1 && ribs > 0f; s += 2)
                    for (int i = 0; i < 5; i++)
                    {
                        float k = Mathf.Clamp01(ribs * 1.6f - i * .15f);
                        if (k <= 0f) continue;
                        float y = .55f + .52f * i, out_ = (1.10f + .20f * i) * beat * KMath.Apply(Ease.OutQuad, k);
                        TitanStroke(r, p + new Vector2(s * out_ * .52f, y + .40f), p + new Vector2(s * out_ * .30f, y - .30f), p + new Vector2(s * out_ * 1.62f, y + .06f), -s * .17f * k, Lit(TitanAmber, .9f * k), Lit(TitanGold, k));
                    }
                for (int i = 0; i < 9; i++) TitanTongue(r, p + new Vector2((i - 4) * .36f, 0f), (.35f + .9f * u) * (.6f + .4f * Mathf.Sin(t * .31f + i * 1.9f)), .36f, .08f * Mathf.Sin(t * .2f + i), .9f * Mathf.Clamp01(u * 2f));
                return true;
            });
            TitanDark(f, w);
        }

        /// <summary>The sky goes dark from its edges while it is coming and while it is there. Under the fighters, over the stage.</summary>
        void TitanDark(Fighter f, TitanWatch w)
        {
            if (f.ctx?.Camera == null || _titanDark == f && f.ctx.Clock.Frame - _titanSeen is >= 0 and < 8) return;
            _titanDark = f;
            _titanSeen = f.ctx.Clock.Frame;
            float deep = 0f;
            Track("TitanDark", MeshKit.Alpha, -880, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || f.ctx?.Camera == null || f.ctx.Camera.cam == null) return false;
                bool on = w.Now is TitanWatch.State.Gathers or TitanWatch.State.Stands;
                deep = Mathf.MoveTowards(deep, on ? w.Now == TitanWatch.State.Gathers ? .8f : 1f : 0f, .02f);
                if (!on && deep <= 0f) { _titanDark = null; return false; }
                _titanSeen = f.ctx.Clock.Frame;
                var cam = f.ctx.Camera.cam;
                Vector2 c = cam.transform.position;
                float hy = cam.orthographicSize * 1.08f, hx = hy * cam.aspect;
                // the core that draws the light in takes the rest of it
                float more = f.IsAttacking && f.move.id == EclipseBeam && f.MoveTime is > 30f and < 62f ? .22f * Mathf.Clamp01((f.MoveTime - 30f) / 24f) : 0f;
                float edge = (.50f + more) * deep, none = .10f * deep + more * .8f;
                // one shade for each point, darker to the sides and upward. The camera goes on after this is laid, so it reaches well past the picture, as dark there as at its edge
                Color At(int x, int y)
                {
                    float side = Mathf.Clamp01((Mathf.Abs(DarkX[x]) - .30f) / .70f), high = Mathf.Clamp01((DarkY[y] - .15f) / .85f);
                    return TitanVoid.WithA(Mathf.Lerp(none, edge, 1f - (1f - side) * (1f - high)));
                }
                Vector2 On(int x, int y) => c + new Vector2(DarkX[x] * hx, DarkY[y] * hy);
                for (int y = 0; y < DarkY.Length - 1; y++)
                    for (int x = 0; x < DarkX.Length - 1; x++)
                    {
                        r.AddTriangle(On(x, y), On(x + 1, y), On(x + 1, y + 1), At(x, y), At(x + 1, y), At(x + 1, y + 1));
                        r.AddTriangle(On(x, y), On(x + 1, y + 1), On(x, y + 1), At(x, y), At(x + 1, y + 1), At(x, y + 1));
                    }
                Color warm = TitanAmber.WithA(.16f * deep + more * .2f);
                Quad(r, c + new Vector2(-hx * 2.4f, -hy), c + new Vector2(hx * 2.4f, -hy), c + new Vector2(hx * 2.4f, hy * .1f), c + new Vector2(-hx * 2.4f, hy * .1f), warm, TitanAmber.WithA(0f));
                return true;
            });
        }
        static readonly float[] DarkX = { -2.4f, -1f, -.65f, -.30f, .30f, .65f, 1f, 2.4f }, DarkY = { -2.4f, .15f, .55f, 1f, 2.4f };
        Fighter _titanDark;
        int _titanSeen;

        /// <summary>The air about it while it stands: embers that rise, tongues out of the deck at the hem of its flames.</summary>
        internal void TitanAir(Fighter f, TitanWatch w)
        {
            if (f == null) return;
            TitanDark(f, w);
            int last = -1;
            Track("TitanAir", MeshKit.Alpha, BehindBoth(f, 12), float.PositiveInfinity, (r, _) =>
            {
                if (f == null || w.Now != TitanWatch.State.Stands) return false;
                if (f.ctx != null) w.AirAt = f.ctx.Clock.Frame;
                float t = w.Age;
                Vector2 p = new(f.Pos.x, f.Floor);
                for (int i = 0; i < 8; i++)
                {
                    float beat = Mathf.Repeat(t / 46f + Hash(i, 8), 1f), x = (i - 3.5f) * .62f + .3f * (Hash(i + (int)(t / 46f + Hash(i, 8)), 5) - .5f);
                    TitanTongue(r, p + new Vector2(x, 0f), (.55f + .7f * Hash(i, 4)) * Mathf.Sin(Mathf.PI * beat), .34f, .18f * Mathf.Sin(t * .05f + i), .85f);
                }
                if (w.Age / 7 != last)
                {
                    last = w.Age / 7;
                    Embers(p + new Vector2(Random.Range(-3.6f, 3.6f), Random.Range(0f, 1.2f)), new Vector2(Random.Range(-.35f, .35f), Random.Range(.7f, 1.7f)), Random.value < .3f ? TitanFoam : TitanFire, Random.Range(.05f, .11f), Random.Range(1.2f, 2.4f));
                }
                return true;
            });
        }

        /// <summary>It is thrown open: a column of light as high as it is, the deck up all round, and everything loose goes outward.</summary>
        void TitanBurst(Fighter f)
        {
            if (f == null) return;
            var p = new Vector2(f.Pos.x, f.Floor);
            int behind = BehindBoth(f, 14);
            Dyn("TitanBurst", MeshKit.Alpha, behind, .62f, false, (r, u) =>
            {
                float up = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 3f)), thin = 1f - KMath.Apply(Ease.InOutQuad, Mathf.Clamp01((u - .12f) / .88f));
                // rays out of his breast, each a splinter with a dark edge; none goes into the deck
                Vector2 c = p + Vector2.up * 1.9f;
                for (int layer = 0; layer < 3; layer++)
                    for (int i = 0; i < 19; i++)
                    {
                        float a = -14f + 208f * (i + .7f * Hash(i, 3)) / 19f, l = (4.2f + 5.5f * Hash(i, 5)) * up, w = (.16f + .34f * Hash(i, 6)) * thin * (layer == 0 ? 1f : layer == 1 ? .72f : .30f);
                        Vector2 d = KMath.Dir(a), n = new(-d.y, d.x), q = c + d * (l * .42f), tip = c + d * (l * (1f - .07f * layer)), root = c + d * (.5f + 2.2f * u);
                        if (tip.y < p.y) continue;
                        var k = layer == 0 ? TitanInk : layer == 1 ? i % 2 == 0 ? TitanFire : TitanGold : TitanFoam;
                        r.AddTriangle(root, q + n * w, q - n * w, k, k, k);
                        r.AddTriangle(tip, q + n * w, q - n * w, k, k, k);
                    }
            });
            TitanPillar(p, 9.5f, 4.6f, .62f, 0f, 77, behind + 1);
            TitanWave(p, 7f, .6f, TitanGold);
            TitanWave(p, 4.4f, .42f, TitanFoam);
            TitanBreaks(p, p.x - 4.2f, p.x + 4.2f, 1.1f, 1.5f);
            for (int i = 0; i < 6; i++) TitanPillar(p + new Vector2((i < 3 ? -1f : 1f) * (1.5f + 1.1f * (i % 3)), 0f), 3.2f - .7f * (i % 3), .55f, .6f, .03f + .04f * (i % 3), i + 21);
            TitanShards(p + Vector2.up * .3f, Vector2.up, 26, 9f, .2f, 1.1f, false);
            TitanEmbers(p, 46, 3.6f, 5f);
            Dust(p + Vector2.right * 2f, 2.4f, 1.5f);
            Dust(p - Vector2.right * 2f, 2.4f, -1.5f);
            GameFeel.Shake(1f);
            GameFeel.Punch(.12f);
            GameFeel.Flash(new Color(1f, .94f, .74f, 1f), .16f);
        }

        /// <summary>It falls in: ribbons of fire from everywhere it was, in a turn, into his shoulders and his sword.</summary>
        void TitanFall(Fighter f)
        {
            if (f == null) return;
            var w = TitanWatch.Of(f);
            var t = TitanOf(f);
            Track("TitanFall", MeshKit.Alpha, Order + 36, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || w.Now != TitanWatch.State.Falls) return false;
                float u = Mathf.Clamp01(w.Age / (float)w.Frames);
                Vector2 p = new(f.Pos.x, f.Floor), him = p + new Vector2(0f, 1.95f), hilt = p + new Vector2(f.facing * .30f, 1.10f);
                if (t != null && u < .5f) for (int i = 0; i < 6; i++) TitanCrackTree(r, t, CrackAt[i], i, Mathf.Clamp01(u * 5f), .06f, 1f - u * 2f, false);
                for (int i = 0; i < 16; i++)
                {
                    float late = .30f * Hash(i, 2), v = Mathf.Clamp01((u - late) / (.98f - late)), a = -20f + 220f * i / 15f, far = 2.6f + 2.8f * Hash(i, 3);
                    if (v <= 0f || v >= 1f) continue;
                    Vector2 to = i % 4 == 0 ? hilt : him, c = p + Vector2.up * 2.6f;
                    WardenInk.Start();
                    for (int k = 0; k <= 12; k++)
                    {
                        float q = Mathf.Clamp01(KMath.Apply(Ease.InCubic, v) * 1.12f - .62f * k / 12f * (1f - v * .35f)), wide = .105f * Mathf.Sin(Mathf.PI * Mathf.Pow(k / 12f, .7f)) * (1f - .3f * v);
                        var start = c + KMath.Dir(a) * far;
                        if (start.y < p.y + .1f) start.y = p.y + .1f;
                        Vector2 off = start - to;
                        WardenInk.To(to + KMath.Rot(off, (i % 2 == 0 ? 150f : -150f) * q) * (1f - q), wide * .65f, wide * .35f);
                    }
                    WardenInk.Lay(r, -1f, 1f, .05f, TitanWine, TitanWine);
                    WardenInk.Lay(r, -1f, .8f, 0f, TitanFire, TitanFire);
                    WardenInk.Lay(r, -.7f, .2f, 0f, i % 3 == 0 ? TitanFoam : TitanGold, TitanGold);
                }
                return true;
            });
            TitanShards(f.Pos + Vector2.up * 3.4f, Vector2.up, 26, 4f, .22f, .9f, true);
            GameFeel.Shake(.4f);
        }

        // ---------------------------------------------------------------- the sea behind the blade
        /// <summary>The swell: for as long as it warns, water of light climbs the great blade from the guard to the point, and breaks into foam there.</summary>
        void TitanSwells(Fighter f)
        {
            if (TitanOf(f) is not { } t || f.move == null) return;
            var m = f.move;
            const float from = 28f, to = 54f;
            Track("TitanSwells", MeshKit.Alpha, Order + 26, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || t == null || !f.IsAttacking || f.move != m || f.MoveTime >= to) return false;
                float time = f.MoveTime, u = Mathf.Clamp01((time - from) / (to - from)), up = KMath.Apply(Ease.OutQuad, u);
                // the water on both sides of the blade, its crests wandering to the point
                for (int layer = 0; layer < 4; layer++)
                {
                    float k = layer switch { 0 => 1.22f, 1 => 1f, 2 => .70f, _ => .34f };
                    var c = layer switch { 0 => TitanWine, 1 => TitanFire, 2 => TitanGold, _ => TitanFoam };
                    r.Break();
                    for (int i = 0; i <= 26; i++)
                    {
                        float v = i / 26f, x = 5.25f * v * up + .55f, body = (.18f + .58f * u) * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 1.5f) * .93f + .07f), crest = .5f + .5f * Mathf.Sin(v * 21f - time * .62f);
                        float a = body * k * (.62f + .55f * crest * crest), b = body * k * (.40f + .30f * (1f - crest));
                        r.Add(t.OnBlade(new Vector2(x, a)), t.OnBlade(new Vector2(x, -b)), c, layer == 1 ? TitanWine : c);
                    }
                    r.Break();
                }
                // and what it draws up out of the air to get there
                Vector2 tip = t.AlongBlade(.25f + .75f * up);
                for (int i = 0; i < 12; i++)
                {
                    float v = Mathf.Repeat(time * (.035f + .02f * u) + Hash(i, 1), 1f), a = 360f * Hash(i, 2), far = (1.4f + 1.9f * Hash(i, 3)) * (1f - v), show = Mathf.Sin(Mathf.PI * v);
                    Vector2 q = tip + KMath.Dir(a) * far, z = tip + KMath.Dir(a + 34f) * (far * .55f);
                    TitanStroke(r, q, z, tip + KMath.Dir(a + 10f) * (far * .95f), .07f * show * (.4f + u), Lit(TitanWine, show), Lit(i % 2 == 0 ? TitanFoam : TitanGold, show));
                }
                return true;
            });
        }

        /// <summary>
        /// The wave that stands in the air behind a swing of the great blade, laid along the way its edge goes: burgundy underneath, gold on it, and at the outer edge ivory foam that breaks into claws. It is as
        /// far as the blade is, by his move clock, and then it runs out from behind.
        /// </summary>
        static readonly Vector2[] _seaHand = new Vector2[73], _seaTip = new Vector2[73];

        void TitanSea(Fighter f, TakashiSusanooView t, float from, float to, float life, float broad = 1f)
        {
            var m = f.move;
            string id = m.id;
            float over = -1f;
            Track("TitanSea", MeshKit.Alpha, Order + 28, 3f, (r, u) =>
            {
                if (f == null || t == null) return false;
                float clock = u * 3f, head = f.IsAttacking && f.move == m ? Mathf.Min(f.MoveTime, to) : to;
                if (head >= to && over < 0f) over = clock;
                float gone = over < 0f ? 0f : Mathf.Clamp01((clock - over) / life);
                if (gone >= 1f) return false;
                float tail = Mathf.Lerp(from, to, KMath.Apply(Ease.InQuad, gone) * .96f);
                if (head - tail < .2f) return true;
                const int cuts = 72;
                float thin = 1f - .5f * gone, low = f.Floor + .03f;
                for (int i = 0; i <= cuts; i++)
                {
                    float at = Mathf.Lerp(tail, head, i / (float)cuts);
                    (_seaHand[i], _seaTip[i]) = (t.BladeOf(id, at, 0f), t.BladeOf(id, at, 1f));
                }
                // a place on it: how far along its way, and how far out along the blade
                Vector2 Sea(int i, float u_)
                {
                    var q = Vector2.LerpUnclamped(_seaHand[i], _seaTip[i], u_);
                    if (q.y < low) q.y = low;
                    return q;
                }
                float Body(int i) => Mathf.Sin(Mathf.PI * .5f * Mathf.Pow(i / (float)cuts, .8f)) * thin;
                // claws: each tooth rises slowly along the way and breaks off at once
                float Tooth(float v, float n, float shift) { float x = Mathf.Repeat(v * n + shift, 1f); return x * x * x; }
                for (int layer = 0; layer < 5; layer++)
                {
                    (float a, float b, float deep, float n) = layer switch { 0 => (.560f, 1.085f, .11f, 5f), 1 => (.585f, 1.06f, .11f, 5f), 2 => (.735f, 1.05f, .10f, 7f), 3 => (.835f, 1.05f, .075f, 9f), _ => (.930f, 1.07f, .065f, 11f) };
                    var c = layer switch { 0 => TitanInk, 1 => TitanWine, 2 => TitanFire, 3 => TitanGold, _ => TitanFoam };
                    r.Break();
                    for (int i = 0; i <= cuts; i++)
                    {
                        float v = i / (float)cuts, body = Body(i), inner = Mathf.Lerp(1.02f, a, broad) - deep * broad * Tooth(v, n / broad, .15f * layer);
                        r.Add(Sea(i, Mathf.Lerp(.98f, b, body)), Sea(i, Mathf.Lerp(.98f, inner, body)), c, c);
                    }
                    r.Break();
                }
                // the lines a brush would leave in it
                for (int line = 0; line < 6; line++)
                {
                    float out_ = line switch { 0 => .63f, 1 => .68f, 2 => .77f, 3 => .805f, 4 => .875f, _ => .965f }, from_ = .12f + .10f * Hash(line, 4), to_ = .80f + .19f * Hash(line, 7);
                    var c = line < 2 ? TitanFire : line < 4 ? TitanWine : line == 4 ? TitanFire : TitanAmber;
                    r.Break();
                    for (int i = 0; i <= cuts; i++)
                    {
                        float v = i / (float)cuts, k = Mathf.Clamp01((v - from_) / (to_ - from_)), w = .0055f * Mathf.Sin(Mathf.PI * k) * thin, mid = Mathf.Lerp(.98f, Mathf.Lerp(1.02f, out_, broad) + .012f * Mathf.Sin(v * 17f + line), Body(i));
                        if (v < from_ || v > to_) continue;
                        r.Add(Sea(i, mid + w), Sea(i, mid - w), c, c);
                    }
                    r.Break();
                }
                // and over its edge the foam reaches forward in claws, each with a smaller one in its crook
                for (int i = 0; i < 12; i++)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt((i + .55f + .5f * Hash(i, 3)) / 12.6f * cuts), 1, cuts - 1);
                    float size = (.42f + .46f * Hash(i, 4)) * Body(at) * (1f - .35f * gone);
                    if (size < .05f) continue;
                    Vector2 foot = Sea(at, 1.03f), d = Sea(at + 1, 1.03f) - Sea(at - 1, 1.03f), n = (_seaTip[at] - _seaHand[at]).normalized;
                    d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right * f.facing;
                    float side = Vector2.Dot(new Vector2(-d.y, d.x), n) > 0f ? 1f : -1f;
                    Vector2 tip = foot + d * (size * 1.25f) + n * (size * (.28f + .5f * gone)), over_ = foot + n * (size * 1.35f) + d * (size * .15f);
                    TitanStroke(r, foot - d * (size * .55f), tip, over_, side * .30f * size, TitanWine, TitanFoam, low);
                    TitanStroke(r, foot - d * (size * .05f), foot + d * (size * .95f) - n * (size * .10f), foot + n * (size * .62f) + d * (size * .35f), side * .16f * size, TitanWine, TitanGold, low);
                    // drops torn off it
                    Vector2 drop = tip + d * (size * (.35f + 1.2f * gone)) + n * (size * (.2f + .6f * Hash(i, 9)));
                    float s = .055f * size * (1f + Hash(i, 6));
                    r.AddTriangle(drop + n * s, drop + d * (s * 2f), drop - n * s, TitanFoam, TitanFoam, TitanFoam);
                    r.AddTriangle(drop + n * s, drop - d * s, drop - n * s, TitanFoam, TitanFoam, TitanFoam);
                }
                return true;
            });
        }

        void TitanSwings(Fighter f, Vector2 p, Vector2 size)
        {
            if (f == null) return;
            if (TitanOf(f) is { } t && f.move != null) TitanSea(f, t, 50.2f, 64f, .34f);
            float way = f.facing, half = size.x * .5f;
            TitanWave(p + new Vector2(way * half * .6f, 0f), 3.2f, .45f, TitanFoam);
            TitanBreaks(p - new Vector2(way * half, 0f), p.x - half, p.x + half, .7f, .8f);
            for (int i = 0; i < 3; i++) TitanPillar(p + new Vector2(way * (half * (.1f + .4f * i)), 0f), .9f + .35f * i, .34f, .4f, .05f + .05f * i, i + 31);
            TitanEmbers(p, 20, half, 3f);
            Dust(p + new Vector2(way * half, 0f), 2f, way);
            GameFeel.Shake(.5f);
            GameFeel.Punch(.07f);
            GameFeel.Kick(new Vector2(way, -.2f), .14f);
        }

        /// <summary>
        /// The wave that has broken off the blade and runs on: a back of burgundy and gold, hollow in front, and a lip of ivory that reaches over in claws. It stands a little higher than it strikes, its hollow is
        /// where it strikes.
        /// </summary>
        void TitanCrestRuns(Vector2 from, in CueArgs a)
        {
            var on = a.follow;
            if (on == null) return;
            float way = a.dir.x >= 0f ? 1f : -1f, born = 0f;
            var p = on.GetComponent<Projectile>();
            Track("TitanCrest", MeshKit.Alpha, Order + 27, float.PositiveInfinity, (r, _) =>
            {
                if (on == null || p == null || !p.Alive) return false;
                born = p.Age;
                float grow = .55f + .45f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(born / 9f)), end = Mathf.Clamp01((p.Def.lifeFrames - born) / 14f), h = 1.62f * grow * (.45f + .55f * end), t = born;
                Vector2 o = on.position;
                Vector2 At(float x, float y) => o + new Vector2(way * x, y);
                float Back(float v) => -1.75f * Mathf.Pow(1f - v, 1.9f) - .06f + .05f * Mathf.Sin(v * 9f - t * .5f);
                float Front(float v) => .34f - .52f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.05f)) + .46f * v * v * v;
                for (int layer = 0; layer < 4; layer++)
                {
                    float back = layer switch { 0 => 1.05f, 1 => 1f, 2 => .74f, _ => .40f }, rim = layer == 0 ? .055f : 0f;
                    var c = layer switch { 0 => TitanInk, 1 => TitanWine, 2 => TitanFire, _ => TitanGold };
                    r.Break();
                    for (int i = 0; i <= 14; i++)
                    {
                        float v = i / 14f, front = Front(v) + rim, x = Mathf.Lerp(front, Back(v), back);
                        r.Add(At(x - rim, h * v * (1f + rim * .5f)), At(front, h * v * (1f + rim * .5f)), c, c);
                    }
                    r.Break();
                }
                // bands on its back, as the waves on his armour
                for (int i = 0; i < 3; i++)
                {
                    float s = .34f + .2f * i;
                    TitanStroke(r, At(-1.35f + .35f * i, h * .05f), At(-.05f + .06f * i, h * (.90f - .06f * i)), At(-.52f + .16f * i, h * s * .62f), -.06f * way, TitanWine, TitanFoam);
                }
                // the lip and its claws
                TitanStroke(r, At(-.34f, h * .86f), At(.74f, h * .74f), At(.36f, h * 1.24f), -.26f * way, TitanWine, TitanFoam);
                for (int i = 0; i < 6; i++)
                {
                    float v = i / 5f, sway = .05f * Mathf.Sin(t * .55f + i * 1.7f), s = .34f - .03f * i;
                    Vector2 foot = At(Mathf.Lerp(-.30f, .66f, v), h * (1.02f - .24f * v * v + .03f * Mathf.Sin(i * 2f)));
                    TitanStroke(r, foot, foot + new Vector2(way * (s * 1.05f + sway), -s * (.25f + .7f * v)), foot + new Vector2(way * s * .75f, s * .55f), -.10f * way, TitanWine, TitanFoam);
                }
                // the foot of it tears along the deck
                for (int i = 0; i < 6; i++)
                {
                    float v = Mathf.Repeat(t * .09f + i / 6f, 1f);
                    TitanTongue(r, At(.42f - 2.3f * v, 0f), .34f * (1f - v) * grow, .26f, -way * .22f, 1f - v);
                }
                return true;
            });
        }

        void TitanCrestBreaks(Vector2 p, float way)
        {
            p.y = Mathf.Max(0f, p.y);
            Dyn("TitanFoam", MeshKit.Alpha, Order + 27, .42f, false, (r, u) =>
            {
                float go = KMath.Apply(Ease.OutQuad, u);
                for (int i = 0; i < 11; i++)
                {
                    float a = 18f + 144f * i / 10f, l = (.7f + .8f * Hash(i, 3)) * go, s = (.20f + .12f * Hash(i, 4)) * (1f - u);
                    Vector2 foot = p + new Vector2(KMath.Dir(a).x * l * 1.3f, KMath.Dir(a).y * l * .95f + .15f - .8f * u * u);
                    if (foot.y < p.y) foot.y = p.y;
                    TitanStroke(r, foot, foot + KMath.Dir(a - 30f) * (s * 1.6f), foot + KMath.Dir(a + 30f) * s, .5f * s, TitanWine, i % 3 == 0 ? TitanGold : TitanFoam);
                }
            });
            TitanWave(p, 1.6f, .35f, TitanFoam);
            TitanEmbers(p, 10, .8f, 2.2f);
        }

        // ---------------------------------------------------------------- the blade in the deck
        void TitanCleft(Fighter f, Vector2 p, Vector2 size)
        {
            if (f == null) return;
            float way = f.facing, half = size.x * .5f;
            if (TitanOf(f) is { } t && f.move != null) TitanSea(f, t, 51f, 60.5f, .42f, .55f);
            TitanBreaks(p, p.x - half, p.x + half, 1.3f, 1.55f);
            for (int i = 0; i < 6; i++) TitanPillar(p + new Vector2(way * Mathf.Lerp(-half, half, (i + .5f) / 6f), 0f), 2.1f + 1.2f * Mathf.Sin(Mathf.PI * (i + .5f) / 6f), .46f, .55f, .02f + .022f * i, i + 41);
            Dyn("TitanCleft", MeshKit.Alpha, Order + 23, .5f, false, (r, u) =>
            {
                float w = .30f * (1f - KMath.Apply(Ease.InQuad, u));
                TitanStroke(r, p + new Vector2(-half, .05f), p + new Vector2(half, .05f), p + new Vector2(0f, .09f), w, TitanInk, TitanFoam);
            });
            TitanWave(p, 5.4f, .55f, TitanGold);
            TitanShards(p + Vector2.up * .2f, Vector2.up, 24, 9f, .21f, 1f, false);
            TitanEmbers(p, 30, half, 4.4f);
            Dust(p + Vector2.right * half, 2.2f, 1f);
            Dust(p - Vector2.right * half, 2.2f, -1f);
            GameFeel.Shake(.95f);
            GameFeel.Punch(.11f);
            GameFeel.Kick(Vector2.down, .18f);
        }

        /// <summary>A seam that runs along the deck: molten as far as it has come, flames on its head no higher than it strikes, and it cools behind.</summary>
        void TitanMolten(Vector2 from, in CueArgs a)
        {
            var on = a.follow;
            var p = on != null ? on.GetComponent<Projectile>() : null;
            if (p == null) return;
            float way = a.dir.x >= 0f ? 1f : -1f, last = from.x, over = -1f;
            Track("TitanMolten", MeshKit.Alpha, Order + 25, 4f, (r, u) =>
            {
                bool runs = on != null && p != null && p.Alive;
                if (runs) last = on.position.x;
                else if (over < 0f) over = u * 4f;
                float cool = over < 0f ? 0f : Mathf.Clamp01((u * 4f - over) / .7f), t = u * 240f;
                if (cool >= 1f) return false;
                float tail = Mathf.Lerp(Mathf.Abs(last - from.x) > 5f ? last - way * 5f : from.x, last, cool), l = Mathf.Min(tail, last), h = Mathf.Max(tail, last);
                if (h - l < .05f) return true;
                var deck = new Vector2(0f, from.y);
                TitanZigzag(r, deck, l, h, .085f * (1f - cool * .7f), .0f, TitanFire, 5);
                TitanZigzag(r, deck, l, h, .040f * (1f - cool), .004f, TitanFoam, 5);
                int n = Mathf.Min(14, Mathf.CeilToInt((h - l) / .36f));
                for (int i = 0; i < n; i++)
                {
                    float back = i * .36f + .1f, x = last - way * back;
                    if (x < l || x > h) continue;
                    float k = (1f - back / 5.2f) * (1f - cool);
                    TitanTongue(r, new Vector2(x, from.y), (.16f + .24f * k) * (.7f + .3f * Mathf.Sin(t * .22f + i * 2.1f)), .24f, -way * .16f, k);
                }
                if (runs)
                {
                    TitanTongue(r, new Vector2(last + way * .04f, from.y), .46f + .05f * Mathf.Sin(t * .5f), .42f, -way * .26f, 1f);
                    TitanStroke(r, new Vector2(last - way * .5f, from.y + .05f), new Vector2(last + way * .32f, from.y + .10f), new Vector2(last, from.y + .42f), -.12f * way, TitanWine, TitanFoam, from.y);
                }
                return true;
            });
        }

        // ---------------------------------------------------------------- the black sun
        /// <summary>The core draws the light in: black, rimmed with gold, bigger with each breath, and every ray of the stage on its way into it. Only the one blow that nothing stops begins like this.</summary>
        void TitanCore(Fighter f)
        {
            if (TitanOf(f) is not { } t || f.move == null) return;
            var m = f.move;
            Track("TitanCore", MeshKit.Alpha, Order + 34, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || t == null || !f.IsAttacking || f.move != m || f.MoveTime >= 63f) return false;
                float time = f.MoveTime, u = Mathf.Clamp01((time - 34f) / 28f);
                var c = t.CoreAt;
                for (int i = 0; i < 44; i++)
                {
                    float v = Mathf.Repeat(time * (.020f + .035f * u) * (.7f + .6f * Hash(i, 1)) + Hash(i, 2), 1f), q = v * v, a = 360f * (i + Hash(i, 3) * .8f) / 44f, far = (4.4f + 2.6f * Hash(i, 4)) * (1f - q) + .5f, l = (.9f + 2.4f * v) * (.45f + .55f * u);
                    float show = Mathf.Clamp01(v * 5f) * Mathf.Clamp01(u * 5f), w = (.045f + .06f * Hash(i, 5)) * (.45f + .55f * u);
                    Vector2 d = KMath.Dir(a + 16f * v), n = new(-d.y, d.x), head = c + d * far, back = c + KMath.Dir(a + 16f * v - 3f) * (far + l);
                    if (back.y < f.Floor) continue;
                    var k = i % 4 == 0 ? TitanFoam : i % 2 == 0 ? TitanGold : TitanFire;
                    r.AddTriangle(head + n * w, head - n * w, back, Lit(k, show), Lit(k, show), Lit(k, 0f));
                }
                float size = (.40f + .52f * u) * (1f + .05f * Mathf.Sin(time * 1.1f) * u);
                TitanDisc(r, c, size * 1.42f, size * 1.30f, TitanFire, time);
                TitanDisc(r, c, size * 1.28f, size * 1.18f, TitanFoam, -time);
                TitanDisc(r, c, size * 1.10f, size * 1.10f, TitanVoid, 0f);
                return true;
            });
        }

        // a round with small teeth when its two radii differ
        static void TitanDisc(Ribbon r, Vector2 c, float outer, float inner, Color k, float turn)
        {
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a = 360f * i / n + turn * 2f, b = a + 360f / n;
                r.AddTriangle(c, c + KMath.Dir(a) * (i % 2 == 0 ? outer : inner), c + KMath.Dir(b) * (i % 2 == 0 ? inner : outer), k, k, k);
            }
        }

        /// <summary>The wave: out of the core down into his joined hands, and from them level along the whole lane, black, with gold on both edges and ivory torn along it. As high as it strikes and no higher.</summary>
        void TitanBeam(Fighter f)
        {
            if (f == null || f.move == null) return;
            var m = f.move;
            var t = TitanOf(f);
            float way = f.facing, x0 = f.Pos.x + way * .7f, deck = f.Floor;
            const float from = 62f, to = 71f, rest = 79f, longest = 12f, high = .66f;
            Track("TitanBeam", MeshKit.Alpha, Order + 35, float.PositiveInfinity, (r, _) =>
            {
                if (f == null || !f.IsAttacking || f.move != m || f.MoveTime >= rest) return false;
                float time = f.MoveTime, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((time - from + 1f) / 5f)), shut = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((time - to) / (rest - to)));
                float end = longest * go, mid = .335f, half = high * .5f * shut;
                // what feeds it
                if (t != null)
                {
                    Vector2 c = t.CoreAt, h = new(x0, deck + mid);
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float k = (layer == 0 ? 1f : layer == 1 ? .82f : .62f) * shut;
                        var col = layer == 0 ? TitanFire : layer == 1 ? TitanFoam : TitanVoid;
                        r.Break();
                        for (int i = 0; i <= 10; i++)
                        {
                            float v = i / 10f, w = Mathf.Lerp(.62f, .34f, Mathf.Sqrt(v)) * k * (1f + .07f * Mathf.Sin(v * 13f - time * 2f));
                            Vector2 at = Vector2.Lerp(c, h, v) + new Vector2(-way * .30f * Mathf.Sin(Mathf.PI * v), 0f);
                            r.Add(at - Vector2.right * w, at + Vector2.right * w, col, col);
                        }
                        r.Break();
                    }
                    TitanDisc(r, h, .50f * shut, .44f * shut, TitanGold, time);
                    TitanDisc(r, h, .36f * shut, .36f * shut, TitanVoid, 0f);
                    TitanDisc(r, c, .92f * shut, .82f * shut, TitanGold, time);
                    TitanDisc(r, c, .74f * shut, .74f * shut, TitanVoid, 0f);
                }
                const int cuts = 46;
                for (int layer = 0; layer < 5; layer++)
                {
                    float k = layer switch { 0 => 1.0f, 1 => .97f, 2 => .84f, 3 => .74f, _ => .56f };
                    var col = layer switch { 0 => TitanWine, 1 => TitanFire, 2 => TitanGold, 3 => TitanFoam, _ => TitanVoid };
                    r.Break();
                    for (int i = 0; i <= cuts; i++)
                    {
                        float v = i / (float)cuts, x = end * v, nose = Mathf.Sqrt(Mathf.Clamp01((1f - v) * 9f)) * Mathf.Sqrt(Mathf.Clamp01(v * 16f + .10f)), wave = layer < 4 ? .07f * Mathf.Sin(x * 3.1f - time * 1.9f + layer) : .12f * Mathf.Sin(x * 2.3f - time * 2.4f);
                        r.Add(new Vector2(x0 + way * x, deck + mid + half * k * nose * (1f - Mathf.Max(0f, wave))), new Vector2(x0 + way * x, deck + mid - half * k * nose * (1f + Mathf.Min(0f, wave))), col, col);
                    }
                    r.Break();
                }
                // torn threads inside the black
                for (int i = 0; i < 16; i++)
                {
                    float v = Mathf.Repeat(Hash(i, 2) + time * (.06f + .05f * Hash(i, 3)), 1f), x = end * v, l = .7f + 1.2f * Hash(i, 4), y = mid + half * .46f * (Hash(i, 5) * 2f - 1f), w = .022f * shut;
                    if (x + l > end) continue;
                    Vector2 a = new(x0 + way * x, deck + y), b = new(x0 + way * (x + l), deck + y);
                    var k = i % 3 == 0 ? TitanFoam : TitanGold;
                    r.AddTriangle(a, b + Vector2.up * w, b - Vector2.up * w, Lit(k, 0f), k, k);
                }
                return true;
            });
            var p = new Vector2(x0, deck);
            TitanWave(p, 2.6f, .4f, TitanGold);
            TitanBreaks(p, way > 0f ? x0 : x0 - longest, way > 0f ? x0 + longest : x0, .7f, .5f);
            TitanEmbers(p + new Vector2(way * 4f, 0f), 30, 4.5f, 2.4f);
            Dust(p, 2.2f, -way);
            GameFeel.Shake(.85f);
            GameFeel.Punch(.09f);
            GameFeel.Kick(new Vector2(way, 0f), .17f);
        }
    }
}
