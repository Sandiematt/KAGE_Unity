using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The beats of Sayo's moves (docs/act2-sprite-moves/sayo.md): the click and the tap, the count that runs from them to the cut, the warning in red, the coil of a blow of the body, the release, the
    /// blow itself and the sword going home. Each one rides her drawing on the clock of its move and is gone the moment the move is.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The scabbard's lacquer at mid value.</summary>
        static readonly Color SayoLacquer = KMath.Hex("#A33A5E");

        /// <summary>Where a blow comes to, as an angle in front of her: his head, his middle or his shins, or straight up at a jump.</summary>
        static float SayoToward(HitWindow w) => w.launch ? 72f : w.level switch
        {
            HitLevel.High => 34f, HitLevel.Overhead => 48f, HitLevel.Low => -42f, _ => 4f,
        };

        /// <summary>
        /// The count: a lune round <paramref name="at"/> on the side the blow comes to. It is wide at <paramref name="from"/>, closes from both ends and is a point on frame <paramref name="until"/>, as the
        /// blow goes live, so it says when and where. Silver with the kodachi's pink inside it; red, and doubled, for a blow no guard stops. Her second hand counts with two.
        /// </summary>
        void SayoCount(SayoMoment now, float from, float until, float toward, bool red, System.Func<Vector2> at, float radius = .46f, bool second = false)
        {
            if (until - from < 4f) return;
            float life = (now.m.total + 6) / 60f * 1.5f;
            if (SayoLight(now.m)) { SayoNeedle(now, from, until, toward, at, second, life); return; }
            bool two = second || red;
            Color lit = red ? UnguardableRed : SayoSilver, inner = red ? SayoSilver : SayoEdgeDeep;
            Track("SayoCount", MeshKit.Alpha, Order + 40, life, (rib, u) =>
            {
                if (!now.On || now.T >= until) return false;
                float t = now.T, left = (until - t) / (until - from), open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - from + 1f) / 4f));
                Vector2 c = at();
                float angle = now.Face > 0f ? toward : 180f - toward, span = (4f + 74f * left) * open, wide = .052f + .034f * (1f - left);
                // her stage is red as well: what warns in red stands in a broad black outline and has a white heart
                Lune(rib, c, radius, angle, span, wide, SayoInk, red ? .026f : .015f);
                Lune(rib, c, radius, angle, span, wide, lit);
                if (red) Lune(rib, c, radius - wide * .28f, angle, span * .74f, wide * .44f, inner);
                else Lune(rib, c, radius - wide * .62f, angle, span * .72f, wide * .38f, inner);
                if (!two) return true;
                Lune(rib, c, radius + .1f, angle, span * .62f, wide * .55f, SayoInk, red ? .02f : .012f);
                Lune(rib, c, radius + .1f, angle, span * .62f, wide * .55f, red ? UnguardableRed : SayoSilverShade);
                return true;
            });
        }

        /// <summary>One quick cut and nothing after it: First Draw, Low Return, Second Cut. It is counted with a needle; whatever is heavier, or goes on, with a lune.</summary>
        static bool SayoLight(MoveDef m) => m.hits.Count == 1 && !m.isThrow && !SayoHeavy(m.hits[0]) && m.hits[0].sword && SayoBladeStrikes(m.hits[0]) && m.hits[0].hitstop < 6;

        /// <summary>
        /// The count of a quick cut: a straight needle of light off <paramref name="at"/> that points where the blow comes to. It runs back towards her hand and is a point as the blow goes live. Her second
        /// hand counts with two, one over the other.
        /// </summary>
        void SayoNeedle(SayoMoment now, float from, float until, float toward, System.Func<Vector2> at, bool second, float life)
        {
            Track("SayoCount", MeshKit.Alpha, Order + 40, life, (rib, u) =>
            {
                if (!now.On || now.T >= until) return false;
                float t = now.T, left = (until - t) / (until - from), open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - from + 1f) / 4f));
                Vector2 d = KMath.Dir(now.Face > 0f ? toward : 180f - toward), n = new Vector2(-d.y, d.x), c = at() + d * .3f;             // clear of her own hands
                for (int i = 0; i < (second ? 2 : 1); i++)
                {
                    float len = (.08f + (i == 0 ? .66f : .46f) * left) * open, half = i == 0 ? .038f : .024f;
                    Vector2 a = c + n * (i * .13f), b = a + d * len;
                    InkSliver(rib, a, b, half, i == 0 ? SayoSilver : SayoSilverShade, .014f, .22f);
                    if (i == 0) Sliver(rib, a - n * half * .35f, b, half * .4f, SayoEdgeDeep, 0f, .22f);
                }
                return true;
            });
        }

        /// <summary>The count to blow <paramref name="w"/>.</summary>
        void SayoCount(SayoMoment now, float from, HitWindow w, System.Func<Vector2> at, float radius = .46f, bool second = false)
        {
            if (w != null) SayoCount(now, from, w.from, SayoToward(w), SayoRed(w), at, radius, second);
        }

        // =========================================================================================== the click and the tap

        /// <summary>
        /// The thumb pushes the guard off the scabbard: a click. A sliver of bare steel lights at the mouth with a star on it, three sparks jump, and the count begins. On Late Moon the clicks behind her
        /// back have no lune: the lines themselves count (<see cref="SayoLineHangs"/>).
        /// </summary>
        void SayoClick(SayoMoment now)
        {
            float from = now.T;
            var next = now.Next(from);
            bool lines = now.m.id == SayoAbilities.LateMoon, crossed = lines && from >= SayoAbilities.LinesHang;
            bool red = next != null && SayoRed(next);
            float big = crossed ? .28f : SayoLight(now.m) ? .22f : .44f;        // a quick cut has a small star, for its needle to be read
            Vector2 Mouth() => SayoAnchors.BladeOut(now.f) ? SayoAnchors.Blade(now.f, .12f) : SayoAnchors.Mouth(now.f);
            Vector2 Along() => (SayoAnchors.Blade(now.f, 0f) - SayoAnchors.Blade(now.f, 1f)).normalized;        // out of the scabbard
            Track("SayoClick", MeshKit.Alpha, Order + 44, .24f, (rib, u) =>
            {
                if (!now.On) return false;
                Vector2 p = Mouth(), d = Along();
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.3f + u * 2.2f)), thin = 1f - u * u, size = big * go * thin;
                InkSliver(rib, p - d * .03f, p + d * (.26f * go), .024f * thin, SayoSilver);
                SilverStar(rib, p, size, 8f, SayoInk, .013f);
                SilverStar(rib, p, size, 8f, red ? UnguardableRed : SayoSilver);
                return true;
            });
            Track("SayoClickCore", AddHDR(2.4f), Order + 45, .07f, (rib, u) => { if (!now.On) return false; SilverStar(rib, Mouth(), big * .8f * (1f - .5f * u), 8f, Color.white); return true; });
            Vector2 at = Mouth();
            for (int i = 0; i < 3; i++) Spark(at, KMath.Dir(90f + Random.Range(-50f, 50f)) * Random.Range(1.2f, 2.6f), SayoSilver, .018f, Random.Range(.12f, .2f));
            if (crossed) return;                // the lines count for themselves
            if (lines) { SayoCount(now, from, SayoAbilities.LinesHang - 8f, 4f, false, Mouth); return; }        // to the frame she goes
            if (now.m.id == SayoAbilities.SecondHandDraw) { SayoCount(now, from, SayoBeatOf(now.m, SayoAbilities.Cut, from + SayoMoves.Count), 78f, false, Mouth); return; }
            SayoCount(now, from, next, Mouth);
        }

        /// <summary>The scabbard is laid on the spine of the sword: a tap. Two short lunes ring off the place the two touch, gold for the wood and silver for the steel, and the count begins with both hands.</summary>
        void SayoTap(SayoMoment now)
        {
            float from = now.T;
            // Where the two touch. The ring stays there; her hands go on.
            Vector2 p = SayoAnchors.Scabbard(now.f, .62f, out var on) ? (on + SayoAnchors.Blade(now.f, .5f)) * .5f : SayoAnchors.Blade(now.f, .4f);
            Vector2 d = (SayoAnchors.Blade(now.f, 1f) - SayoAnchors.Blade(now.f, 0f)).normalized;
            Track("SayoTap", MeshKit.Alpha, Order + 44, .22f, (rib, u) =>
            {
                if (!now.On) return false;
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.25f + u * 1.6f)), thin = 1f - u * u, ang = KMath.Ang(new Vector2(-d.y, d.x));
                for (int side = -1; side <= 1; side += 2)
                {
                    float mid = side > 0 ? ang : ang + 180f, r = .14f + .24f * go;
                    Lune(rib, p, r, mid, 50f, .05f * thin, SayoInk, .012f);
                    Lune(rib, p, r, mid, 50f, .05f * thin, side > 0 ? SayoSilver : SayoBandGold);
                }
                SilverStar(rib, p, .32f * go * thin, 30f, SayoInk, .012f);
                SilverStar(rib, p, .32f * go * thin, 30f, SayoSilver);
                return true;
            });
            for (int i = 0; i < 4; i++) Spark(p, KMath.Dir(Random.Range(20f, 160f)) * Random.Range(1.2f, 2.8f), i % 2 == 0 ? SayoBandGold : SayoSilver, .018f, Random.Range(.12f, .2f));
            var next = now.Next(from);
            SayoCount(now, from, next, () => SayoAnchors.Chest(now.f) + new Vector2(now.Face * .2f, .05f), .48f, true);
            if (now.m.id == SayoAbilities.SecondHandDraw) SayoTwoCrescents(now, from);
        }

        /// <summary>The next blow of a string changes its height: the count starts again on the side it now comes to.</summary>
        void SayoDip(SayoMoment now) => SayoCount(now, now.T, now.Next(now.T), () => SayoAnchors.Chest(now.f) + new Vector2(now.Face * .2f, 0f), .48f, SayoSecond(now.f));

        static bool SayoSecond(Fighter f) => f != null && f.Phases != null && f.Phases.Index > 0;

        // =========================================================================================== red, and the body's blows

        /// <summary>
        /// No guard stops what comes: a red star with a white heart on the raised steel, red slivers standing off it like a held breath, and the count in red. For the scabbard behind his neck it is on her
        /// hands, and it is out when she has him or has missed him. It rides her until the blow.
        /// </summary>
        void SayoDanger(SayoMoment now)
        {
            var f = now.f;
            float from = now.T;
            var next = now.Next(from);
            float until = next != null ? next.from : now.m.isThrow ? now.m.grabFrame : now.m.total * .5f, life = (now.m.total + 6) / 60f * 1.5f;
            bool hands = now.m.isThrow;
            Vector2 At() => hands || !SayoAnchors.BladeOut(f) ? (SayoAnchors.HandR(f) + SayoAnchors.HandL(f)) * .5f : SayoAnchors.Blade(f, .55f);
            Track("SayoOverheadWarning", MeshKit.Alpha, Order + 60, life, (rib, u) =>
            {
                if (!now.On || now.T >= until) return false;
                float t = now.T, open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - from + 1f) / 6f)), left = Mathf.Clamp01((until - t) / Mathf.Max(1f, until - from));
                float beat = 1f + .1f * Mathf.Sin((t - from) * .7f), size = (.36f + .12f * left) * open * beat;
                Vector2 p = At();
                SilverStar(rib, p, size * 1.12f, 20f, SayoInk, .03f);
                SilverStar(rib, p, size * 1.12f, 20f, UnguardableRed);
                // four red slivers draw in towards it: where they meet is when it falls
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(65f + 90f * i);
                    float near = .14f + .34f * left;
                    InkSliver(rib, p + d * near, p + d * (near + .22f * open), .02f, UnguardableRed, .02f);
                }
                return true;
            });
            Track("SayoWarningCore", AddHDR(2f), Order + 61, life, (rib, u) =>
            {
                if (!now.On || now.T >= until) return false;
                SilverStar(rib, At(), .26f * Mathf.Clamp01((now.T - from + 1f) / 4f), 20f, Color.white);
                return true;
            });
            if (hands) SayoCount(now, from, until, 12f, true, () => SayoAnchors.Chest(f) + new Vector2(now.Face * .15f, 0f), .5f);        // to the frame she reaches for him
            else if (next != null && until - from <= 22f) SayoCount(now, from, next, () => SayoAnchors.Chest(f) + new Vector2(now.Face * .2f, .1f), .5f);
        }

        /// <summary>
        /// A blow of the body coils: the hilt, the end of the scabbard. It glints once, silver, and three level slivers are drawn in to the thing that will strike and are gone as it does. No lune: this is not
        /// the sword.
        /// </summary>
        void SayoGather(SayoMoment now)
        {
            var f = now.f;
            float from = now.T;
            var next = now.Next(from);
            string id = now.m.id;
            if (id == SayoAbilities.LateMoon) { SayoSheathes(now, from); return; }
            if (id == SayoAbilities.SecondHandDraw) { SayoScabbardTurns(now, from); return; }
            bool scabbard = id == SayoAbilities.Counter || next != null && SayoScabbardStrikes(next);
            float until = next != null ? next.from : id == SayoAbilities.Counter ? now.m.counterFrom : from + 10f;
            Vector2 At() => scabbard && SayoAnchors.Scabbard(f, 1f, out var end) ? end : SayoAnchors.Blade(f, -.12f);
            Track("SayoGather", MeshKit.Alpha, Order + 40, (now.m.total + 6) / 60f * 1.5f, (rib, u) =>
            {
                if (!now.On || now.T >= until) return false;
                float q = Mathf.Clamp01((now.T - from) / Mathf.Max(1f, until - from)), open = Mathf.Clamp01((now.T - from + 1f) / 4f);
                Vector2 p = At();
                for (int i = 0; i < 3; i++)
                {
                    float far = (.2f + .5f * (1f - KMath.Apply(Ease.InOutQuad, q))) * (1f + .25f * i), y = (i - 1) * (.17f - .1f * q);
                    Vector2 a = p + new Vector2(-now.Face * far, y);
                    InkSliver(rib, a - new Vector2(now.Face * .36f * open, 0f), a, .02f * open, i == 1 ? SayoSilver : scabbard ? SayoBandGold : SayoSilverShade, .011f, .7f);
                }
                float glint = .34f * Mathf.Sin(Mathf.Clamp01((now.T - from + 1f) / 9f) * Mathf.PI);
                SilverStar(rib, p, glint, 8f, SayoInk, .013f);
                SilverStar(rib, p, glint, 8f, SayoSilver);
                return true;
            });
        }

        // =========================================================================================== the release and the blow

        /// <summary>
        /// The sword leaves: two frames before the cut lands. Out of the scabbard a long white sliver runs from the mouth to where the cut will be. With the sword already out, the light runs up it once.
        /// </summary>
        void SayoRelease(SayoMoment now)
        {
            var f = now.f;
            var next = now.Next(now.T - 1f);
            if (now.m.id == SayoAbilities.LateMoon) { SayoCrossing(now); return; }
            if (SayoSecond(f) && now.m.id != SayoAbilities.SecondHandDraw || now.m.id == SayoAbilities.Overhead)
            {
                Track("SayoReleaseLight", AddHDR(2.2f), Order + 45, .06f, (rib, u) =>
                {
                    if (!now.On) return false;
                    Sliver(rib, SayoAnchors.Blade(f, .2f), SayoAnchors.Blade(f, 1.04f), .016f * (1f - u * .6f), Color.white, 0f, .75f);
                    return true;
                });
                return;
            }
            float rise = now.m.id == SayoAbilities.SecondHandDraw ? 86f : SayoRise(next);          // the one draw that isn't for him goes up
            Vector2 mouth = SayoAnchors.Mouth(f), way = KMath.Dir(now.Face > 0f ? rise : 180f - rise);
            bool red = next != null && SayoRed(next);
            Dyn("SayoRelease", MeshKit.Alpha, Order + 42, .1f, false, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.45f + u * 1.5f)), tail = Ramp(.2f, 1f, u);
                Vector2 a = mouth + way * (1.15f * tail), b = mouth + way * (1.25f * go);
                InkSliver(rib, a, b, .02f * (1f - u * u), red ? UnguardableRed : SayoSilver, .012f, .35f);
            });
        }

        static float SayoRise(HitWindow w) => w == null ? 6f : w.launch ? 58f : w.level == HitLevel.Low ? -24f : w.level == HitLevel.High ? 20f : 6f;

        /// <summary>
        /// A blow goes live, whether it touches or not. The blade paints its own cut (<see cref="SayoBladeTrail"/>); this adds what the blow does to the air and the deck: shavings along it, a line in the deck
        /// under one that comes down, the long late line of the cuts she is known for. What it does to him, and to the scene, waits until it has landed (<see cref="SayoProof"/>). Wood and hilt push lunes of force ahead. If another blow of the string follows with no tap between, its count begins.
        /// </summary>
        void SayoBlow(SayoMoment now)
        {
            var f = now.f;
            string id = now.m.id;
            if (id == SayoAbilities.SecondHandDraw) { SayoMoonCut(now); return; }
            if (now.m.isThrow) { SayoKnock(f.opponent != null ? f.opponent.Pos + Vector2.up * .1f : SayoAnchors.Floor(f), Vector2.up, true); return; }        // the deck's line comes with the throw (SayoLook.Quake)
            var w = now.Live();
            if (w == null || id == SayoAbilities.LateMoon) return;              // the lines have cues of their own
            bool blade = SayoBladeStrikes(w), heavy = SayoHeavy(w), red = SayoRed(w);
            if (blade)
            {
                Vector2 p = SayoAnchors.Blade(f, .85f);
                float floor = SayoDeck(f);
                SayoShavings(p, new Vector2(now.Face * 1.6f, .6f), heavy ? 5 : 2, floor);
                if (heavy)
                    for (int i = 0; i < 5; i++) Spark(p, new Vector2(now.Face * Random.Range(2f, 6.5f), Random.Range(-1f, 3f)), i % 2 == 0 ? SayoSilver : red ? UnguardableRed : SayoEdge, .022f, Random.Range(.14f, .26f));
                if (w.level == HitLevel.Overhead) SayoDeckLine(new Vector2(p.x, floor), now.Face, heavy ? 1.9f : 1.3f, red);
                if (id == SayoAbilities.Slow) SayoLateLine(now, w, 2.6f);           // both Kaeshi have their moon, and she has him at arm's length
                else if (id == SayoAbilities.Dash || id == SayoAbilities.QuietPierce) SayoLateLine(now, w, 3.4f);
            }
            else SayoPush(now, w);
            // Inside a string every blow counts to the next, where no tap or dip of the move does it already.
            var next = now.Next(now.T);
            if (next == null) return;
            string tap = SayoAbilities.CueFor(id, SayoAbilities.Tap), dip = SayoAbilities.CueFor(id, SayoAbilities.Dip), click = SayoAbilities.CueFor(id, SayoAbilities.Click);
            foreach (var cue in now.m.cues)
                if (cue.frame >= f.moveFrame && cue.frame < next.from && (cue.cue == tap || cue.cue == dip || cue.cue == click)) return;
            SayoDip(now);
        }

        /// <summary>The hilt or the end of the scabbard goes into him: three lunes, one in front of the other, pushed off the place that strikes. They run ahead, narrow and are gone in nine frames.</summary>
        void SayoPush(SayoMoment now, HitWindow w)
        {
            var f = now.f;
            bool scabbard = SayoScabbardStrikes(w);
            Vector2 p = f.Sprites != null ? SayoAnchors.Now(f).Contact : scabbard ? f.rig.World(B.HandN, f.NearBladeTipLocal) : SayoAnchors.HandR(f);
            float up = w.level == HitLevel.High ? 32f : w.level == HitLevel.Low ? -12f : 4f, ang = now.Face > 0f ? up : 180f - up;
            Vector2 d = KMath.Dir(ang);
            float size = SayoHeavy(w) ? 1.3f : 1f;
            Dyn("SayoPush", MeshKit.Alpha, Order + 42, .16f, false, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.25f + u)), thin = 1f - u * u;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 c = p + d * ((.04f + .17f * i) * size * (.4f + go));
                    float r = (.3f - .05f * i) * size, wide = (.075f - .014f * i) * size * thin;
                    Lune(rib, c - d * r * .5f, r, ang, 56f - 6f * i, wide, SayoInk, .012f);
                    Lune(rib, c - d * r * .5f, r, ang, 56f - 6f * i, wide, i == 0 ? SayoSilver : scabbard ? SayoBandGold : SayoSilverShade);
                }
            });
            for (int i = 0; i < 3; i++) Spark(p, KMath.Dir(ang + Random.Range(-40f, 40f)) * Random.Range(2f, 4.5f), scabbard ? SayoBandGold : SayoSilver, .02f, Random.Range(.1f, .18f));
        }

        /// <summary>
        /// The scabbard goes round his neck. The cue sounds on the frame she reaches for him, before anyone knows whether she has him, so this waits for the catch: only once he is in her hands does a lune of
        /// gold leaf lock behind him, and it holds until he is let go.
        /// </summary>
        void SayoCatch(SayoMoment now)
        {
            var f = now.f;
            float from = now.T;
            Track("SayoCatch", MeshKit.Alpha, Order + 42, 1.5f, (rib, u) =>
            {
                if (!now.On || now.T >= now.m.releaseFrame) return false;       // a miss plays another move
                if (f.opponent == null || f.opponent.state != FState.Thrown) return now.T < from + 4f;
                float q = Mathf.Clamp01((now.T - from) / 6f), shut = KMath.Apply(Ease.OutBack, q), thin = 1f - Ramp(now.m.releaseFrame - 8f, now.m.releaseFrame, now.T);
                Vector2 c = SayoAnchors.Scabbard(f, .5f, out var mid) ? mid : f.opponent.Pos + Vector2.up * 1.3f;
                float ang = now.Face > 0f ? 0f : 180f, r = .5f - .2f * shut;
                Lune(rib, c, r, ang, 70f, .05f * thin, SayoInk, .013f);
                Lune(rib, c, r, ang, 70f, .05f * thin, SayoBandGold);
                Lune(rib, c, r - .03f, ang, 50f, .02f * thin, SayoLacquer);
                if (q < 1f) SilverStar(rib, c, .26f * (1f - q), 25f, SayoSilver);
                return true;
            });
        }

        /// <summary>
        /// The sword goes home: a small star at the mouth of the scabbard and a line of light that runs down into it. In her second phase the sword stays out, and the light only runs along it.
        /// </summary>
        void SayoHome(SayoMoment now)
        {
            var f = now.f;
            if (now.m.id == SayoAbilities.Counter) return;                      // the window has closed: its bands say so
            Track("SayoHome", MeshKit.Alpha, Order + 40, .2f, (rib, u) =>
            {
                if (!now.On) return false;
                bool shut = !SayoAnchors.BladeOut(f);
                Vector2 grip = SayoAnchors.Blade(f, 0f), tip = SayoAnchors.Blade(f, 1f), p = shut ? SayoAnchors.Mouth(f) : Vector2.Lerp(grip, tip, 1f - u * .7f);
                float size = .15f * Mathf.Sin(Mathf.Clamp01(.2f + u) * Mathf.PI);
                if (shut) InkSliver(rib, Vector2.Lerp(p, tip, u * .8f), Vector2.Lerp(p, tip, Mathf.Clamp01(u * .8f + .25f)), .009f * (1f - u), SayoSilver, .009f);
                SilverStar(rib, p, size, 8f, SayoInk, .011f);
                SilverStar(rib, p, size, 8f, SayoSilver);
                return true;
            });
        }
    }
}
