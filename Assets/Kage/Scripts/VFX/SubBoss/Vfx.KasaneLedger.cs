using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane's ledger and what it lies on: coins that pay out of his blows, the rules under Ledger Fang's cuts, the page he steps through, the line a coming blow is entered on, the
    /// mon he holds up in Contra Entry, and the deck: marks, dents, craters.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The pale paper of his ledger stole, alpha-blended so the page stays a page on the dark Echoes stage.</summary>
        public static readonly Color KasanePaper = KMath.Hex("#FBEBCB");
        /// <summary>A coin's lit rim: his rose-gold lifted, under the value that burns white.</summary>
        public static readonly Color KasaneCoinRim = KMath.Hex("#E2A98A");

        /// <summary>What lies on the deck or stands behind the fighters: above the street, under both of them.</summary>
        const int KasaneFloorOrder = AkariInk.FloorOrder + 4;

        struct Coin
        {
            public Vector2 p0, v;
            public float r, spin, phase, t1, t2;
            public Vector2 land, rest;
            public float vx2, vy2;
        }

        // =========================================================================================== coins

        /// <summary>
        /// <paramref name="n"/> engraved mon burst off <paramref name="p"/> along <paramref name="dir"/> and up. Each turns as it flies, from its face to its thick edge and back,
        /// falls, bounces once on <paramref name="floorY"/> with a small tick, lies flat and shrinks away (1.5 s). From chest height every coin is lying flat by about 1 s.
        /// </summary>
        public void KasaneCoinSpill(Vector2 p, Vector2 dir, int n, float floorY, Fighter owner = null)
        {
            if (n <= 0) return;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            const float g = 14f, life = 1.5f;
            var coins = new Coin[n];
            for (int i = 0; i < n; i++)
            {
                var c = new Coin
                {
                    p0 = p + Random.insideUnitCircle * 0.05f,
                    v = new Vector2(d.x * Random.Range(0.8f, 2.5f) + Random.Range(-0.7f, 0.7f), Random.Range(1.9f, 3.4f)),
                    r = Random.Range(0.055f, 0.078f), spin = Random.Range(10f, 17f), phase = Random.Range(0f, Mathf.PI),
                };
                float rest = floorY + 0.027f, h = Mathf.Max(0f, c.p0.y - rest);
                c.t1 = (c.v.y + Mathf.Sqrt(c.v.y * c.v.y + 2f * g * h)) / g;
                c.land = new Vector2(c.p0.x + c.v.x * c.t1, rest);
                c.vy2 = 0.28f * (g * c.t1 - c.v.y);
                c.vx2 = 0.45f * c.v.x;
                c.t2 = 2f * c.vy2 / g;
                c.rest = new Vector2(c.land.x + c.vx2 * c.t2, rest);
                coins[i] = c;
            }
            // behind both fighters: a coin in the air before Kage's face hides his eyes
            KasaneLoose("KasaneCoins", MeshKit.Alpha, KasaneFloorOrder + 8, owner, life, (rib, u, held) =>
            {
                float t = u * life, left = held * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((t - (life - 0.3f)) / 0.3f)));
                foreach (var c in coins)
                {
                    if (t >= c.t1 + c.t2) { KasaneMonFlat(rib, c.rest, c.r * left); continue; }
                    float s = t - c.t1;
                    Vector2 at = s < 0f ? c.p0 + c.v * t + Vector2.down * (0.5f * g * t * t) : c.land + new Vector2(c.vx2 * s, c.vy2 * s - 0.5f * g * s * s);
                    KasaneMon(rib, at, c.r * held, c.phase + c.spin * t, c.phase * 90f, 1f, false);
                }
            });
            KasaneLoose("KasaneCoinGlints", AddHDR(1.7f), KasaneFloorOrder + 9, owner, 1.1f, (rib, u, held) =>
            {
                float t = u * 1.1f;
                foreach (var c in coins)
                {
                    float s = t - c.t1, turn = Mathf.Abs(Mathf.Cos(c.phase + c.spin * t));
                    if (s < 0f && turn > 0.97f) KasaneGlintArt(rib, c.p0 + c.v * t + Vector2.down * (0.5f * g * t * t), 0.1f * (turn - 0.97f) / 0.03f, 30f, KasaneWeightCore, true);
                    if (s >= 0f && s < 0.07f) KasaneGlintArt(rib, new Vector2(c.land.x, floorY + 0.02f), 0.1f * (1f - s / 0.07f), 0f, KasaneWeightCore, true);
                }
            });
        }

        // =========================================================================================== Ledger Step: smoke and the page

        /// <summary>He leaves, and again where he comes down: ink runs away from his feet along the deck, with one breath of smoke and one ember in it.</summary>
        public void KasaneStepSmoke(Fighter f, Vector2 pos)
        {
            Vector2 feet = f != null && f.rig != null ? KasaneAnchors.Feet(f) : pos;
            KasaneInkSmoke(f, feet, 1.2f);
            Emit(_dust, feet + Vector2.up * 0.06f, new Vector2(0f, 0.3f), 0.16f, 0.13f, KasaneSmoke);
            Emit(_embers, feet + new Vector2(Random.Range(-0.15f, 0.15f), 0.1f), new Vector2(Random.Range(-0.3f, 0.3f), 0.6f), 0.028f, 0.3f, KasaneWeightGlow.WithA(0.8f));
        }

        /// <summary>Ink along the deck to both sides of <paramref name="p"/>, behind both fighters: six low wisps, no higher than an ankle.</summary>
        void KasaneInkSmoke(Fighter f, Vector2 p, float size) => KasaneWisps("KasaneInkSmoke", f, p, size, 0f, 6, Color.Lerp(KasaneSmoke, KasaneInk, 0.45f).WithA(0.92f), 0.2f);

        /// <summary>
        /// Low flat wisps that run out along the deck and are gone in <paramref name="life"/> seconds (a fifth: twelve frames). Each is a long lens lying on the stone: it thins to nothing behind and is
        /// soft at its head, and its tail catches up with it. <paramref name="way"/> sends them all to one side, 0 to both.
        /// </summary>
        void KasaneWisps(string name, Fighter f, Vector2 p, float size, float way, int n, Color col, float life)
        {
            float seed = Random.Range(0f, 40f);
            KasaneLoose(name, MeshKit.Alpha, KasaneFloorOrder + 4, f, life, (rib, u, left) =>
            {
                const int seg = 12;
                for (int i = 0; i < n; i++)
                {
                    float h0 = Hash(i, seed), h1 = Hash(i + 7, seed), side = Mathf.Abs(way) > 0.01f ? Mathf.Sign(way) : i % 2 == 0 ? 1f : -1f;
                    float t = Mathf.Clamp01((u - 0.12f * h1) / (1f - 0.12f * h1)), reach = size * (0.55f + 0.5f * h0);
                    float head = 0.12f + reach * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(0.2f + t)), tail = 0.02f + 0.8f * reach * KMath.Apply(Ease.InQuad, t);
                    float tall = size * (0.05f + 0.045f * h1) * (1f - t * t) * left, lift = 0.012f + 0.03f * (i / 2) * size;
                    if (tall < 0.004f || head - tail < 0.03f) continue;
                    rib.Break();
                    for (int k = 0; k <= seg; k++)
                    {
                        float s = k / (float)seg, body = Mathf.Sin(Mathf.Pow(s, 1.5f) * Mathf.PI), wave = 0.22f * Mathf.Sin(7f * s + 5f * h0 + 9f * u);
                        float x = p.x + side * Mathf.Lerp(tail, head, s), y = p.y + lift * s;
                        Color c = col.WithA(col.a * Mathf.Clamp01(s * 2.2f) * Mathf.Clamp01((1f - s) * 5f));
                        rib.Add(new Vector2(x, y + tall * body * (1f + wave)), new Vector2(x, y - 0.12f * tall * body), c, c);
                    }
                    rib.Break();
                }
            });
        }

        /// <summary>
        /// Ledger Step goes through his book: where he leaves (<paramref name="opening"/> false) and where he comes down, six loose leaves are blown out from under him. Cream slips no longer than a hand, which turn
        /// over once or twice, come down flat on the deck and are gone in a quarter of a second, before he draws back for the cut.
        /// </summary>
        public void KasaneLedgerPage(Fighter f, bool opening)
        {
            if (f == null || f.rig == null) return;
            const int Count = 6;
            Vector2 feet = KasaneAnchors.Feet(f);
            float seed = Random.Range(0f, 50f), life = opening ? 0.24f : 0.27f, ground = feet.y + 0.025f;
            KasaneLoose("KasaneLedgerPage", MeshKit.Alpha, KasaneFloorOrder + 5, f, life, (rib, u, held) =>
            {
                for (int i = 0; i < Count; i++)
                {
                    float side = (i + 0.5f) / Count * 2f - 1f, t = u * life, h0 = Hash(i, seed), h1 = Hash(i + 9, seed);
                    Vector2 p = Thrown(feet + new Vector2(side * 0.3f, 0.12f + 0.25f * h0), new Vector2(side * (4.4f + 1.6f * h0), 1.5f + 1.4f * h1), t, 2.4f, 26f, ground);
                    float left = held * Mathf.Min(1f, 0.4f + u * 8f) * (1f - KMath.Smooth01((u - 0.72f) / 0.28f)), turn = t * (20f + 9f * h1) + i, size = (0.1f + 0.03f * h1) * left;
                    if (size < 0.01f) continue;
                    bool down = p.y <= ground + 0.001f;
                    float lean = down ? 0f : side * 25f + 300f * t * (h0 - 0.5f), open = down ? 0.12f : Mathf.Max(0.14f, Mathf.Abs(Mathf.Cos(turn)));
                    KasaneSlip(rib, p, KMath.Dir(lean) * size, KMath.Dir(lean + 90f) * (size * 1.3f * open), !down && Mathf.Cos(turn) < 0f);
                }
            });
        }

        // =========================================================================================== Ledger Fang's rules, and the line a blow is entered on

        /// <summary>
        /// Ledger Fang: one accountant's rule under each cut, from behind the sickle out past its point, as the cut lands. The last one's is doubled, the double rule under a total. Ruled in
        /// three frames, it narrows away at once (0.15 s), behind both fighters and without the square stops of <see cref="KasaneEntry"/>: a line with stops warns of a blow to come.
        /// </summary>
        public void KasaneLedgerRules(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            for (int i = 0; i < m.hits.Count; i++)
            {
                var w = m.hits[i];
                bool total = m.hits.Count > 1 && i == m.hits.Count - 1;
                Vector2 a = default, b = default;
                float start = -1f, life = (m.total + 6) / 30f;
                Track("KasaneLedgerRule", MeshKit.Alpha, KasaneFloorOrder + 5, life, (rib, u) =>
                {
                    float now = u * life;
                    if (start < 0f)
                    {
                        if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                        if (f.MoveTime < w.from + 1f) return true;
                        Vector2 tip = KasanePart(f, w);
                        float face = f.facing >= 0f ? 1f : -1f, y = Mathf.Max(KasaneAnchors.Ground(f) + 0.1f, tip.y - 0.2f);
                        a = new Vector2(tip.x - face * 1.25f, y);
                        b = new Vector2(tip.x + face * 0.4f, y);
                        start = now;
                    }
                    float s = now - start;
                    if (s > 0.15f) return false;
                    float left = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((s - 0.06f) / 0.09f));
                    for (int k = 0; k < (total ? 2 : 1); k++)
                        KasaneRuleArt(rib, a + Vector2.down * (0.06f * k), b + Vector2.down * (0.06f * k), KMath.Apply(Ease.OutExpo, Mathf.Clamp01((s - k * 0.03f) / 0.06f)), 0.016f * left, KasaneCoinRim, false);
                    return true;
                });
            }
        }

        // A ruled line drawn as far as draw, with a square stop at each end.
        static void KasaneRuleArt(Ribbon rib, Vector2 a, Vector2 b, float draw, float half, Color col, bool stops = true)
        {
            if (draw <= 0.01f || half < 0.0015f) return;
            Vector2 end = Vector2.Lerp(a, b, draw), d = (b - a).normalized, n = new Vector2(-d.y, d.x);
            KasaneBar(rib, a - d * 0.012f, end + d * 0.012f, half + 0.011f, KasaneInk);
            KasaneBar(rib, a, end, half, col);
            if (!stops) return;
            for (int i = 0; i < 2; i++)
            {
                Vector2 p = i == 0 ? a : end;
                KasaneBar(rib, p - n * (half * 4.5f + 0.011f), p + n * (half * 4.5f + 0.011f), half + 0.011f, KasaneInk);
                KasaneBar(rib, p - n * (half * 4.5f), p + n * (half * 4.5f), half, col);
            }
        }

        /// <summary>
        /// A blow to come, entered in the book: from now until it opens, a rule runs out from him at the height it will come at and as far as it will reach, with one square for the first entry, two for
        /// the second and three for the third. One from above is ruled downwards. Gold, because each can be guarded.
        /// </summary>
        void KasaneEntry(Fighter f, int hit, float half)
        {
            var m = f != null ? f.move : null;
            if (m == null || hit >= m.hits.Count) return;
            var w = m.hits[hit];
            float from = f.MoveTime, to = w.from;
            var part = w.chainWhip ? KasaneAnchors.Part.Weight : KasaneAnchors.Part.Sickle;
            KasaneRide("KasaneEntry", MeshKit.Alpha, Order + 40, f, from, to, (rib, t) =>
            {
                if (!KasaneAnchors.On(f, part, w.from + 0.5f, out _, out var lands)) return;
                float u = Mathf.Clamp01((t - from) / Mathf.Max(1f, to - from)), draw = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / (w.level == HitLevel.Overhead ? 0.25f : 0.55f)));
                float face = f.facing, beat = u > 0.72f && Mathf.Repeat(t, 5f) < 2.5f ? 1.7f : 1f, w0 = half * beat * Mathf.Clamp01((1f - u) / 0.08f);
                bool above = w.level == HitLevel.Overhead;
                lands.y = Mathf.Max(lands.y, KasaneAnchors.Ground(f) + 0.12f);
                Vector2 a = above ? lands + Vector2.up * 1.05f : new Vector2(KasaneAnchors.Feet(f).x + face * 0.75f, lands.y);
                KasaneRuleArt(rib, a, lands, draw, w0, KasaneCoinRim);
                Vector2 along = (lands - a).normalized, side = above ? new Vector2(-face, 0f) : Vector2.up;
                KasaneRuleArt(rib, a - side * (half * 3.4f + 0.012f), lands - side * (half * 3.4f + 0.012f), draw * 0.82f, w0 * 0.45f, KasaneWeightGlow, false);
                for (int i = 0; i <= hit; i++)
                {
                    float pop = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - from - 3f * i) / 5f)) * Mathf.Min(1f, w0 / half);
                    Vector2 c = a + along * (0.14f + 0.17f * i) + side * 0.13f;
                    PolySolid(rib, c, 0.062f * pop + 0.012f, KasaneInk);
                    PolySolid(rib, c, 0.062f * pop, KasaneCoinRim);
                    PolySolid(rib, c, 0.026f * pop, KasaneInk);
                }
            });
        }

        static void PolySolid(Ribbon rib, Vector2 c, float r, Color col)
        {
            if (r > 0.004f) KasaneQuad(rib, c + new Vector2(-r, -r), c + new Vector2(r, -r), c + new Vector2(r, r), c + new Vector2(-r, r), col);
        }

        // =========================================================================================== Contra Entry

        /// <summary>
        /// Contra Entry, for as long as the chain between his fists turns a blow aside: the rim of a mon, no taller than his arm is long, rolls before it, open in the middle so he can be read through it. It
        /// snaps open in three frames and drops shut when the chain goes slack. When it catches a blow it breaks there and then, in the freeze (<see cref="KasaneTurnedAside"/>).
        /// </summary>
        void KasaneContra(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null) return;
            float from = f.MoveTime, to = m.counterTo > 0 ? m.counterTo + 1f : from + 28f;
            Vector2 Mid() => (KasaneAnchors.ChainFist(f) + KasaneAnchors.SickleFist(f)) * 0.5f + new Vector2(f.facing * 0.16f, 0f);
            KasaneRide("KasaneContra", MeshKit.Alpha, Order + 48, f, from, to + 7f, (rib, t) =>
            {
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - from + 1f) / 4f)), fall = Mathf.Clamp01((t - to) / 7f);
                float r = 0.5f * open * (1f - 0.25f * fall), narrow = Mathf.Lerp(0.5f, 0.06f, fall);
                KasaneShieldArt(rib, Mid() - Vector2.up * (1.1f * fall * fall), r, narrow, t * 3f, 0.11f * (1f - 0.5f * fall));
            });
            Vector2 ring = Mid();
            Track("KasaneContraCatch", MeshKit.Alpha, Order + 47, (m.total + 6) / 30f, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack) return false;
                if (f.move == m)
                {
                    ring = Mid();
                    return f.MoveTime < to + 1f;
                }
                // the answer is his move already, but its own first cue waits until the freeze is over
                if (f.move != null && f.move.id == KasaneAbilities.ContraAnswer) KasaneTurnedAside(f, ring);
                return false;
            });
            KasaneRide("KasaneContraHot", AddHDR(1.8f), Order + 49, f, from, to, (rib, t) =>
            {
                // the taut chain shivers with light, from one fist to the other
                Vector2 a = KasaneAnchors.ChainFist(f), b = KasaneAnchors.SickleFist(f);
                float run = Mathf.PingPong((t - from) / 9f, 1f), snap = 1f - Mathf.Clamp01((t - from) / 6f);
                KasaneGlintArt(rib, Vector2.Lerp(a, b, run), 0.13f + 0.25f * snap, KMath.Ang(b - a), KasaneWeightCore, true);
            });
        }

        // The rim of a mon seen from its side: an ellipse narrow wide, milled, with its four marks on the inside.
        static void KasaneShieldArt(Ribbon rib, Vector2 c, float r, float narrow, float roll, float w)
        {
            if (r < 0.05f || w < 0.006f) return;
            const int seg = 48;
            for (int layer = 0; layer < 3; layer++)
            {
                float e = layer == 0 ? 0.016f : 0f;
                Color col = layer == 0 ? KasaneInk : layer == 1 ? KasaneWeightGlow : KasaneCoinRim;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 d = KMath.Dir(i * 360f / seg + roll);
                    float outer = r + w * (i % 4 < 2 ? 0.5f : 0.32f) + e, inner = layer == 2 ? r + w * 0.1f : r - w * 0.5f - e;
                    rib.Add(c + new Vector2(d.x * outer * narrow, d.y * outer), c + new Vector2(d.x * inner * narrow, d.y * inner), col, col);
                }
                rib.Break();
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = KMath.Dir(i * 90f + roll * 1.6f), n = new Vector2(-d.y, d.x);
                Vector2 P(Vector2 q) => c + new Vector2(q.x * narrow, q.y) * r;
                KasaneQuad(rib, P(d * 0.93f - n * 0.05f), P(d * 0.93f + n * 0.05f), P(d * 0.74f + n * 0.05f), P(d * 0.74f - n * 0.05f), KasaneInk);
                KasaneQuad(rib, P(d * 0.76f - n * 0.17f), P(d * 0.76f + n * 0.17f), P(d * 0.67f + n * 0.17f), P(d * 0.67f - n * 0.17f), KasaneInk);
                KasaneQuad(rib, P(d * 0.745f - n * 0.15f), P(d * 0.745f + n * 0.15f), P(d * 0.685f + n * 0.15f), P(d * 0.685f - n * 0.15f), KasaneCoinRim);
            }
        }

        // Which playing of his answer has shown its catch already.
        Fighter _caughtBy;
        int _caughtEntry;

        /// <summary>
        /// A blow was caught on the taut chain: the mon breaks where it stood (<paramref name="ring"/>; without one, between his fists). On its first picture it is the whole ring in eight pieces, then those
        /// before him fly at whoever struck it and those on his own side drop away. Iron sparks run both ways along the chain. On real time, all of it in the freeze, and once for every catch.
        /// </summary>
        void KasaneTurnedAside(Fighter f, Vector2? ring = null)
        {
            if (_caughtBy == f && _caughtEntry == f.StateEntries) return;
            (_caughtBy, _caughtEntry) = (f, f.StateEntries);
            Vector2 a = KasaneAnchors.ChainFist(f), b = KasaneAnchors.SickleFist(f), c = ring ?? (a + b) * 0.5f + new Vector2(f.facing * 0.16f, 0f), along = (b - a).normalized;
            float ang = f.facing >= 0f ? 0f : 180f, face = f.facing;
            Dyn("KasaneTurnedAside", MeshKit.Alpha, Order + 59, 16f / 60f, true, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutCubic, u), wide = Mathf.Lerp(0.5f, 1f, KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 1.6f)));
                for (int i = 0; i < 8; i++)
                {
                    float at = 22.5f + 45f * i;
                    bool before = Mathf.Abs(at - 180f) > 90f;
                    float w = 0.12f * (before ? 1f - u * u : 1f - Mathf.Clamp01(u * 2f));
                    Vector2 from = before ? c + new Vector2(face * 0.24f * go, 0f) : c + Vector2.down * (0.5f * go);
                    KasaneRimPiece(rib, from, 0.5f + (before ? 0.3f * go : 0f), ang + at, 43f * (1f - 0.5f * u), w, 1f, wide);
                }
            });
            Dyn("KasaneTurnedAsideHot", AddHDR(2.1f), Order + 60, 7f / 60f, true, (rib, u) => KasaneGlintArt(rib, c + new Vector2(face * 0.12f, 0f), 0.5f * (1f - u * u), 20f, KasaneWeightCore, true));
            for (int i = 0; i < 10; i++)
                Spark(c, along * ((i % 2 == 0 ? 1f : -1f) * Random.Range(3f, 7f)) + new Vector2(face * Random.Range(0.5f, 2.5f), 0f), i % 3 == 0 ? KasaneWeightCore : KasaneWeightGlow, 0.026f, Random.Range(0.18f, 0.32f));
            GameFeel.Punch(0.05f);
        }

        // =========================================================================================== his own chain on his arm

        /// <summary>
        /// The cast touched nobody: the chain comes home and closes round his own forearm, turn on turn. Three short bows clamp shut on it one after another, iron dust falls out: he is stuck, hit him.
        /// </summary>
        void KasaneWrap(Fighter f, float size)
        {
            float from = f.MoveTime;
            KasaneRide("KasaneWrap", MeshKit.Alpha, Order + 52, f, from, from + 22f, (rib, t) =>
            {
                Vector2 fist = KasaneAnchors.ChainFist(f), c = fist - new Vector2(f.facing * 0.12f, -0.02f);
                for (int i = 0; i < 3; i++)
                {
                    float u = Mathf.Clamp01((t - from - i * 5f) / 9f);
                    if (u <= 0f || u >= 1f) continue;
                    float r = Mathf.Lerp(0.32f, 0.15f, KMath.Apply(Ease.InCubic, Mathf.Clamp01(u * 1.7f))) * size, w = 0.06f * size * (1f - KMath.Smooth01((u - 0.6f) / 0.4f));
                    for (int s = 0; s < 2; s++) KasaneRimPiece(rib, c + new Vector2(-f.facing * 0.09f * i, 0f), r, 35f + i * 50f + s * 180f, 96f, w, 0.75f);
                }
            });
            for (int i = 0; i < 4; i++)
                Embers(KasaneAnchors.ChainFist(f), new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.6f, 0.4f)), KasaneWeightGlow, 0.035f, Random.Range(0.35f, 0.6f));
        }

        // =========================================================================================== the deck

        /// <summary>A light one on the deck: short cracks, a few chips, dust.</summary>
        /// <remarks>With an <paramref name="owner"/> it belongs to his windup: it goes with the move when that is broken off, and has a wisp of dust in place of chips.</remarks>
        void KasaneDent(Vector2 p, float face, float size, Fighter owner = null)
        {
            float seed = Random.Range(0f, 40f);
            if (owner != null)
            {
                KasaneLoose("KasaneDent", MeshKit.Alpha, KasaneFloorOrder, owner, 0.4f, (rib, u, left) => KasaneCracksArt(rib, p, face, size * left, u, seed, 3));
                KasaneWisps("KasaneDust", owner, p, size, 0f, 4, KasaneDust, 0.22f);
                return;
            }
            Dyn("KasaneDent", MeshKit.Alpha, KasaneFloorOrder, 0.5f, false, (rib, u) => KasaneCracksArt(rib, p, face, size, u, seed, 3));
            CelDust(p, face, 0.9f * size, 3);
            for (int i = 0; i < 3; i++) Chip(p + Vector2.up * 0.03f, new Vector2(face * Random.Range(-1.4f, 1.8f), Random.Range(1.4f, 2.8f)), i % 2 == 0 ? KasaneStone : KasaneStoneLit, Random.Range(0.04f, 0.07f), Random.Range(0.35f, 0.5f));
        }

        static void KasaneCracksArt(Ribbon rib, Vector2 p, float face, float size, float u, float seed, int count)
        {
            float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.12f)), left = 1f - KMath.Apply(Ease.InCubic, u), ember = 1f - Mathf.Clamp01(u / 0.4f);
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < count; i++)
                {
                    float side = i % 2 == 0 ? face : -face, reach = (1.15f - 0.17f * i) * size, tilt = (i % 3 - 1) * 0.1f * size;
                    KasaneCrack(rib, p + Vector2.up * 0.02f, p + new Vector2(side * reach, 0.02f + tilt), 0.034f * size * (layer == 0 ? left : 0.42f * ember), open, seed + i * 3.1f, layer == 0 ? KasaneInk : KasaneCoinRim);
                }
        }

        // Whom his last great blow has touched: he, the move and which playing of it.
        Fighter _landedBy;
        MoveDef _landedMove;
        int _landedEntry;
        // The flat mark he has left for want of a hit, until that blow hits after all: its window stays open for some frames after it is down.
        Fighter _flatBy;
        int _flatEntry;
        Vector2 _flatAt;
        float _flatSize;

        /// <summary>One of his blows that knock down has hit (<see cref="KasaneLook"/>). Only then does the deck break under it.</summary>
        internal void KasaneLanded(Fighter f)
        {
            if (f == null) return;
            (_landedBy, _landedMove, _landedEntry) = (f, f.move, f.StateEntries);
            if (_flatBy != f || _flatEntry != f.StateEntries) return;
            _flatBy = null;
            KasaneCrater(_flatAt, f.facing, _flatSize);
        }

        bool KasaneHasLanded(Fighter f) => f != null && f.move != null && _landedBy == f && _landedMove == f.move && _landedEntry == f.StateEntries;

        /// <summary>A great blow goes into the deck: a crater if it has hit, else a mark no wider than a metre and flat.</summary>
        internal void KasaneGround(Fighter f, Vector2 p, float size)
        {
            float face = f != null ? f.facing : 1f;
            if (KasaneHasLanded(f)) { KasaneCrater(p, face, size); return; }
            KasaneDent(p, face, 0.42f);
            if (f != null) (_flatBy, _flatEntry, _flatAt, _flatSize) = (f, f.StateEntries, p, size);
        }

        /// <summary>
        /// The deck breaks under a blow that has landed, and is whole again half a second later. In two frames slabs stand on their edges round the dent, higher than they will stay, the cracks white-hot; they
        /// hang there for a breath and drop back all at once. A broken ring of stone runs out. It lies behind both fighters.
        /// </summary>
        public void KasaneCrater(Vector2 p, float face, float size)
        {
            float seed = Random.Range(0f, 40f);
            const float Life = 0.5f;
            Dyn("KasaneCrater", MeshKit.Alpha, KasaneFloorOrder + 1, Life, false, (rib, u) =>
            {
                float frame = u * Life * 60f, left = 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.55f) / 0.45f));
                for (int i = 0; i < 8; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f, k = i / 2;
                    float up = Mathf.Clamp01((frame + 1f - 0.5f * k) / 2f) * Mathf.Lerp(1.3f, 0.9f, KMath.Smooth01((frame - 2f) / 6f)) * left;
                    KasaneSlab(rib, p + new Vector2(side * (0.3f + 0.2f * k + 0.012f * Mathf.Min(frame, 6f)) * size, 0f), side, (0.27f - 0.035f * k) * size, (0.48f - 0.1f * k) * size, up, seed + i * 1.7f);
                }
                KasaneDisc(rib, p, 0.46f * size * left, 0.08f * size * left, KasaneInk, 0f, 20);
                KasaneCracksArt(rib, p, face, size * 1.2f, u, seed, 5);
            });
            Dyn("KasaneCraterHot", AddHDR(2f), KasaneFloorOrder + 2, 9f / 60f, false, (rib, u) =>
            {
                for (int i = 0; i < 5; i++)
                    KasaneCrack(rib, p + Vector2.up * 0.02f, p + new Vector2((i % 2 == 0 ? face : -face) * (1.38f - 0.2f * i) * size, 0.02f + (i % 3 - 1) * 0.12f * size), 0.026f * size * (1f - u), 1f, seed + i * 3.1f, KasaneWeightCore);
            });
            BrokenRing(p, 1.35f * size, KasaneWeightGlow, 0.24f);
            CelDust(p, 1f, 1.2f * size, 4);
            CelDust(p, -1f, 1.2f * size, 4);
            for (int i = 0; i < 8; i++)
                Chip(p + new Vector2(Random.Range(-0.3f, 0.3f) * size, 0.04f), new Vector2(Random.Range(-3f, 3f), Random.Range(2.8f, 5.6f)) * Mathf.Sqrt(size), i % 3 == 0 ? KasaneStoneLit : KasaneStone, Random.Range(0.06f, 0.11f) * size, Random.Range(0.32f, 0.5f));
        }

        /// <summary>How far a floor hazard's warning has run, 0..1, by its own count, or -1 once it strikes or is taken away.</summary>
        static float KasaneWarned(Transform follow, float u)
        {
            if (follow == null) return -1f;
            var h = follow.GetComponent<Hazard>();
            if (h == null) return Mathf.Clamp01(u);
            return h.Phase != HazardPhase.Telegraph ? -1f : Mathf.Clamp01(h.Age / Mathf.Max(1f, h.TelegraphFrames));
        }

        static bool KasaneStruckBy(Transform follow)
        {
            if (follow == null) return false;
            var h = follow.GetComponent<Hazard>();
            return h != null && h.Struck;
        }

        /// <summary>
        /// The Audit Slam's ground, on exactly the box it will strike: a double rule between two posts, filled from both ends to the middle as the wheel turns. Gold: it can be guarded.
        /// </summary>
        void KasaneSlamMark(Vector2 p, in CueArgs a)
        {
            var follow = a.follow;
            var owner = a.owner;
            float half = Mathf.Max(0.3f, a.size.x * 0.5f), life = Mathf.Max(0.1f, a.seconds) + 0.5f, span = Mathf.Max(0.1f, a.seconds);
            Track("KasaneSlamMark", MeshKit.Alpha, KasaneFloorOrder, life, (rib, u) =>
            {
                float t = KasaneWarned(follow, u * life / span);
                if (t < 0f)
                {
                    // It strikes: the mark becomes the crater. Taken away with a move that was stopped, it just goes.
                    if (KasaneStruckBy(follow)) KasaneSlamShock(owner, new Vector2(follow.position.x, p.y));
                    return false;
                }
                KasaneMarkArt(rib, new Vector2(follow.position.x, p.y), half, t, KasaneCoinRim, KasaneWeightGlow, KasaneGoldShade);
                return true;
            });
        }

        // A box on the deck: posts at its ends, two rules, and the fill that closes towards the middle.
        static void KasaneMarkArt(Ribbon rib, Vector2 c, float half, float fill, Color lit, Color body, Color deep)
        {
            float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(fill * 8f)), wide = half * open, flash = fill > 0.8f && Mathf.Repeat(fill * 40f, 2f) < 1f ? 1f : 0f;
            const float Up = 0.13f;                  // the box as it lies on the deck, seen from a little above
            Vector2 y = new Vector2(0f, Up), m = c + new Vector2(0f, 0.02f);
            KasaneQuad(rib, m + new Vector2(-wide, 0f), m + new Vector2(wide, 0f), m + new Vector2(wide, 0f) + y, m + new Vector2(-wide, 0f) + y, KasaneInk.WithA(0.55f));
            float done = wide * fill;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 o = m + new Vector2(s * wide, 0f);
                KasaneQuad(rib, o, o - new Vector2(s * done, 0f), o - new Vector2(s * done, 0f) + y, o + y, Color.Lerp(deep, body, Mathf.Max(fill, flash)).WithA(0.9f));
                // hatching over the filled part, as a clerk strikes out what is settled
                for (int i = 0; i < 6; i++)
                {
                    float x = (i + 0.5f) / 6f;
                    if (x > fill) break;
                    Vector2 h = o - new Vector2(s * wide * x, 0f);
                    KasaneBar(rib, h, h + y + new Vector2(s * 0.06f, 0f), 0.008f, KasaneInk);
                }
                // the post
                float tall = 0.34f * open * (1f + 0.25f * flash);
                KasaneBar(rib, o - new Vector2(0f, 0.012f), o + new Vector2(0f, tall + 0.012f), 0.032f, KasaneInk);
                KasaneBar(rib, o, o + new Vector2(0f, tall), 0.018f, lit);
                KasaneBar(rib, o + new Vector2(0f, tall), o + new Vector2(-s * 0.15f * open, tall), 0.028f, KasaneInk);
                KasaneBar(rib, o + new Vector2(0f, tall), o + new Vector2(-s * 0.14f * open, tall), 0.015f, lit);
            }
            KasaneBar(rib, m + new Vector2(-wide, 0f), m + new Vector2(wide, 0f), 0.013f, lit);
            KasaneBar(rib, m + new Vector2(-wide, 0f) + y, m + new Vector2(wide, 0f) + y, 0.008f, lit);
        }

        /// <summary>The stone breaks under the Audit Slam's weight, four frames after it. If it, or the weight, has hit: the crater, and coins jump out of it.</summary>
        void KasaneSlamShock(Fighter f, Vector2 p)
        {
            KasaneGround(f, p, 1.1f);
            if (!KasaneHasLanded(f)) { GameFeel.Shake(0.1f); return; }
            KasaneCoinSpill(p + Vector2.up * 0.1f, Vector2.up, 5, p.y, f);
            GameFeel.Kick(Vector2.down, 0.13f);
        }
    }
}
