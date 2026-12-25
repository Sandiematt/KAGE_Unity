using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>One move of hers from the moment an effect began on it. The effect goes when <see cref="On"/> is false: the move is over, cut short or started again.</summary>
    internal readonly struct SayoMoment
    {
        public readonly Fighter f;
        public readonly MoveDef m;
        readonly int entry;

        public SayoMoment(Fighter f)
        {
            this.f = f;
            m = f.move;
            entry = f.StateEntries;
        }

        public bool On => f != null && f.rig != null && f.state == FState.Attack && f.move == m && f.StateEntries == entry;
        /// <summary>The move's own clock: it holds in hit-stop and follows a faster phase.</summary>
        public float T => f.MoveTime;
        public float Face => f.facing >= 0f ? 1f : -1f;

        /// <summary>The first blow of the move that has still to come at <paramref name="t"/>, or null.</summary>
        public HitWindow Next(float t)
        {
            HitWindow next = null;
            foreach (var w in m.hits)
                if (w.from > t && (next == null || w.from < next.from)) next = w;
            return next;
        }

        /// <summary>The blow that is live now, or null.</summary>
        public HitWindow Live()
        {
            foreach (var w in m.hits)
                if (f.moveFrame >= w.from && f.moveFrame <= w.to) return w;
            return null;
        }
    }

    /// <summary>
    /// Sayo, the Quiet Hand (Act II sub-boss II): <b>a cut that arrives late</b> (docs/act2-subbosses-vfx.md, docs/act2-sprite-moves/sayo.md). Everything in her fight is counted: the cut lands a
    /// fixed time after the guard clicks, or after the scabbard is tapped on the sword. So her effects count with her. A lune closes round the click and is gone as the cut lands, on the side the cut
    /// comes to. Her blade leaves a flash, then a hair, and only then does the cut open, with indigo night in it. In between, nothing moves.
    /// <para><b>The scene is not hers to change.</b> While she prepares, everything she shows is small: on the blade, close to her, or flat on the deck. Only a cut that has landed on him reaches the scene, for half a second:
    /// a moon stands behind the two of them and falls in two along it (<see cref="SayoProof"/>).</para>
    /// <para>Flat values, hard edges and an indigo-black outline, like her drawings. Everything hangs on the drawing (<see cref="SayoAnchors"/>) and on the move's own clock
    /// (<see cref="SayoMoment"/>). Red is for what no guard stops, and for nothing else.</para>
    /// <para>This file: the cues, the blows that land or are guarded, and the looks between moves. Vfx.SayoCount.cs has the beats, Vfx.SayoMoon.cs the moon, Vfx.SayoKasumi.cs the stillness, the counter and the
    /// late line, Vfx.SayoLateMoon.cs the ultimate and the phase change, Vfx.SayoShapes.cs the shapes, Vfx.SayoDrawing.cs her drawing and her blade.</para>
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color SayoEdge = SayoPalette.Rim;                 // the kodachi's lit edge
        public static readonly Color SayoEdgeDeep = SayoPalette.Mist;            // the kodachi's edge glow
        public static readonly Color SayoSilver = KMath.Hex("#EFF3EF");          // her silver forelock, the light's core
        public static readonly Color SayoSilverShade = KMath.Hex("#B6C0D5");

        /// <summary>Behind both fighters and in front of the stage: her moon, and nothing that waits.</summary>
        const int SayoBehind = 702;

        /// <summary>Where night goes: in front of her moon and behind both fighters. Kage is black, and navy in front of him hides him.</summary>
        static int SayoUnder(Fighter f) => f != null && f.rig != null ? BehindBoth(f, 6) : SayoBehind + 8;

        /// <summary>The height of the deck she stands on, or will land on.</summary>
        static float SayoDeck(Fighter f) => f == null || f.rig == null ? 0f : f.Grounded ? f.Pos.y : f.rig.groundY;

        /// <summary>The clock her drawn cuts age by: fight time, so a hit-stop holds them.</summary>
        internal static float SayoClock => SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;

        /// <summary>What a blow of hers strikes with: the kodachi, the scabbard, or both.</summary>
        internal static bool SayoBladeStrikes(HitWindow w) => System.Array.IndexOf(w.points, HitPoint.Blade) >= 0;
        internal static bool SayoScabbardStrikes(HitWindow w) => System.Array.IndexOf(w.points, HitPoint.BladeN) >= 0;
        static bool SayoHeavy(HitWindow w) => w.heavy || w.knockdown || w.launch || w.critical || SayoRed(w);
        /// <summary>Red: no guard stops it.</summary>
        static bool SayoRed(HitWindow w) => w.unguardable || w.level == HitLevel.Unblockable;

        /// <summary>How the cut of a blow is painted: a quick one opens by a hair, a full one by a finger, a heavy one wide. The scabbard is wood and opens nothing.</summary>
        internal static SayoCut.Style SayoStyle(HitWindow w, bool scabbard)
        {
            bool heavy = SayoHeavy(w);
            const float bow = .13f, whole = 3.4f, knock = 1.1f;     // of the scabbard's way only the end shows: all of it is a ribbon wound round her
            bool thrust = w.strikeVector == StrikeVector.Thrust;
            if (scabbard) return new SayoCut.Style { bow = bow, length = knock, thrust = thrust, flash = heavy ? .12f : .09f, open = 0f, life = .1f, lit = SayoBandGold, back = SayoLacquer };
            var cut = new SayoCut.Style { bow = bow, length = whole, thrust = thrust, flash = .095f, open = .026f, life = .12f, lit = SayoSilver, back = SayoRed(w) ? UnguardableRed : SayoEdgeDeep };
            if (thrust) (cut.flash, cut.open, cut.life) = (.085f, .05f, .13f);
            else if (heavy) (cut.flash, cut.open, cut.life) = (.16f, .085f, .15f);
            else if (w.hitstop >= 6 || w.dmg >= 8) (cut.flash, cut.open, cut.life) = (.12f, .05f, .13f);
            return cut;
        }

        /// <summary>Paints <paramref name="cut"/> until it has closed. The follower goes on adding to it while the blade passes.</summary>
        internal void SayoPaint(SayoCut cut, SayoCut.Style style, Fighter f)
        {
            float floor = SayoDeck(f) + .03f;
            // A blow that throws her out of her move takes the cut with it.
            bool Over() => f == null || f.state != FState.Attack || cut.Count > 0 && cut.Gone(SayoClock, style.life);
            Track("SayoCut", MeshKit.Alpha, Order + 22, 1.5f, (rib, u) => { if (Over()) return false; cut.Draw(rib, SayoClock, style, floor, SayoCut.Pass.Flash); return true; });
            if (style.lit != SayoSilver) return;                    // wood has no white edge, and opens nothing
            Track("SayoCutCore", AddHDR(2.2f), Order + 24, 1.5f, (rib, u) =>
            {
                if (Over() || cut.Count > 0 && SayoClock - cut.LastTime >= .08f) return false;
                cut.Draw(rib, SayoClock, style, floor, SayoCut.Pass.Core);
                return true;
            });
            Track("SayoCutNight", MeshKit.Alpha, SayoUnder(f), 1.5f, (rib, u) => { if (Over()) return false; cut.Draw(rib, SayoClock, style, floor, SayoCut.Pass.Night); return true; });
        }

        // =========================================================================================== the cues

        /// <summary>
        /// Every cue of hers: <paramref name="id"/> is the move's id for the cue on its first frame, or "move:beat" for a named one (<see cref="SayoAbilities.Beats"/>). A cue of a move she is no
        /// longer in plays nothing.
        /// </summary>
        public void SayoMoveCue(string id, Vector2 pos, in CueArgs a)
        {
            int colon = id.IndexOf(':');
            string moveId = colon < 0 ? id : id.Substring(0, colon), beat = colon < 0 ? "" : id.Substring(colon + 1);
            var f = a.owner;
            if (beat == SayoAbilities.Line) { SayoLineHangs(f, a.follow, pos, a.size, a.seconds); return; }
            if (beat == SayoAbilities.Fall) { SayoLineFalls(f, pos, a.size); return; }
            if (f == null || f.rig == null || f.move == null || f.move.id != moveId) return;
            var now = new SayoMoment(f);
            switch (beat)
            {
                case SayoAbilities.Click: SayoClick(now); break;
                case SayoAbilities.Tap: SayoTap(now); break;
                case SayoAbilities.Danger: SayoDanger(now); break;
                case SayoAbilities.Gather: SayoGather(now); break;
                case SayoAbilities.Dip: SayoDip(now); break;
                case SayoAbilities.Still: SayoStill(now); break;
                case SayoAbilities.Draw: SayoRelease(now); break;
                case SayoAbilities.Cut: SayoBlow(now); break;
                case SayoAbilities.Grab: SayoCatch(now); break;
                case SayoAbilities.Home: SayoHome(now); break;
            }
        }

        // =========================================================================================== contact & guard

        /// <summary>
        /// The kodachi landed: a white sliver through him along the cut, a star of steel, sparks on along the blow and shavings of light that fall. It is over in ten
        /// frames: what stays is the cut itself, behind him.
        /// </summary>
        public void SayoNick(Vector2 p, Vector2 dir, bool heavy) => SayoNick(p, dir, heavy, 0f);

        void SayoNick(Vector2 p, Vector2 dir, bool heavy, float deck)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, n = new Vector2(-d.y, d.x);
            float size = heavy ? 1.1f : .75f, lean = Random.Range(-1f, 1f) * .12f;
            Vector2 way = (d + n * (lean + (heavy ? .3f : .16f))).normalized;
            Dyn("SayoNick", MeshKit.Alpha, Order + 56, heavy ? .16f : .12f, true, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.35f + u * 2.4f)), tail = Ramp(.35f, 1f, u), thin = 1f - u * u;
                Vector2 a = p - way * (.42f * size * (1f - tail)), b = p + way * (.95f * size * go);
                a = Vector2.Lerp(a, b, tail * .8f);
                InkSliver(rib, a, b, .034f * size * thin, SayoSilver, .014f, .4f);
                Sliver(rib, Vector2.Lerp(a, b, .3f), b, .012f * size * thin, SayoEdgeDeep);
                SilverStar(rib, p, .3f * size * go * thin, 12f, SayoInk, .013f);
                SilverStar(rib, p, .3f * size * go * thin, 12f, SayoSilver);
            });
            Dyn("SayoNickCore", AddHDR(2.4f), Order + 58, .05f, true, (rib, u) => SilverStar(rib, p, .26f * size, 12f, Color.white));
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 7 : 3); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-28f, 28f)) * Random.Range(3.5f, heavy ? 9f : 6f), i % 3 == 0 ? SayoEdge : SayoSilver, .022f, Random.Range(.14f, .28f));
            SayoShavings(p, d * (heavy ? 2.4f : 1.5f), heavy ? 6 : 2, deck);
        }

        /// <summary>Wood on him, the scabbard or the hilt: no cut. Two lunes of force go on through him, with a few splinters of gold.</summary>
        void SayoKnock(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float size = heavy ? 1.25f : 1f, ang = KMath.Ang(d);
            Dyn("SayoKnock", MeshKit.Alpha, Order + 56, .15f, true, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.3f + u * 1.6f)), thin = 1f - u * u;
                for (int i = 0; i < 2; i++)
                {
                    float r = (.16f + .15f * i) * size * (.5f + .5f * go), span = 62f - 14f * i;
                    Vector2 c = p + d * (go * (.05f + .12f * i) * size);
                    Lune(rib, c, r, ang, span, .055f * size * thin, SayoInk, .012f);
                    Lune(rib, c, r, ang, span, .055f * size * thin, i == 0 ? SayoSilver : SayoBandGold);
                }
                SilverStar(rib, p, .17f * size * thin, 40f, SayoInk, .012f);
                SilverStar(rib, p, .17f * size * thin, 40f, SayoSilver);
            });
            for (int i = 0; i < 4; i++)
                Spark(p, KMath.Dir(ang + Random.Range(-55f, 55f)) * Random.Range(2.5f, 5f), SayoBandGold, .022f, Random.Range(.12f, .2f));
        }

        /// <summary>A blow of hers stopped on a guard: two lunes spring apart along it, back to back, and sparks run out both ways. It stays clearly less than a hit.</summary>
        public void SayoGuardTick(Vector2 p, Vector2 dir) => SayoGuarded(p, dir, false, false);

        void SayoGuarded(Vector2 p, Vector2 dir, bool heavy, bool wood)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, across = new Vector2(-d.y, d.x);
            float size = heavy ? 1.35f : 1f, ang = KMath.Ang(d);
            Color outer = wood ? SayoBandGold : SayoSilver;
            Dyn("SayoGuard", MeshKit.Alpha, Order + 56, .13f, true, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.3f + u * 1.8f)), thin = 1f - u * u;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 c = p + d * (side * (.27f + .1f * go) * size);         // back to back, and springing apart
                    float mid = side > 0 ? ang + 180f : ang;
                    Lune(rib, c, .24f * size, mid, 58f * go, .04f * size * thin, SayoInk, .012f);
                    Lune(rib, c, .24f * size, mid, 58f * go, .04f * size * thin, side > 0 ? outer : SayoSilverShade);
                }
            });
            Dyn("SayoGuardCore", AddHDR(2.2f), Order + 58, .05f, true, (rib, u) => Sliver(rib, p - across * (.2f * size), p + across * (.2f * size), .012f, Color.white));
            for (int i = 0; i < (heavy ? 7 : 4); i++)
                Spark(p, across * ((i % 2 == 0 ? 1f : -1f) * Random.Range(2.2f, 5f)) - d * Random.Range(.4f, 1.6f), i % 2 == 0 ? outer : SayoSilver, .02f, Random.Range(.12f, .24f));
        }

        struct Shaving { public Vector2 at, v; public float turn, spin, half; public bool dark; }

        /// <summary>What a cut leaves over: splinters of silver and indigo that are thrown <paramref name="v"/> m/s, turn, narrow and drop to the deck. One effect for all of them, no particles.</summary>
        void SayoShavings(Vector2 p, Vector2 v, int n, float floor, float life = .3f)
        {
            var bits = new Shaving[n];
            for (int i = 0; i < n; i++)
                bits[i] = new Shaving
                {
                    at = p + Random.insideUnitCircle * .1f, v = v * Random.Range(.5f, 1.2f) + new Vector2(Random.Range(-.7f, .7f), Random.Range(.6f, 2.2f)),
                    turn = Random.Range(0f, 180f), spin = Random.Range(-420f, 420f), half = Random.Range(.045f, .1f), dark = i % 3 == 2,
                };
            Dyn("SayoShavings", MeshKit.Alpha, SayoBehind + 10, life, false, (rib, u) =>
            {
                foreach (var b in bits)
                {
                    Vector2 at = Thrown(b.at, b.v, u * life, 2.2f, 8.5f, floor + .02f);
                    bool down = at.y <= floor + .021f;
                    Vector2 d = KMath.Dir(down ? 0f : b.turn + b.spin * u * life) * b.half;
                    InkSliver(rib, at - d, at + d, .013f * (1f - u * u), b.dark ? SayoIndigo : SayoSilver, .008f);
                }
            });
        }

        // =========================================================================================== between moves, and the second hand

        /// <summary>Between moves: nothing in Quiet Hand. In Second Hand, now and then, the light runs once along the kodachi.</summary>
        public void SayoAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || Random.value > .14f || f.state == FState.Attack || !SayoAnchors.BladeOut(f)) return;
            Track("SayoBladeLight", MeshKit.Alpha, Order + 24, .26f, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state == FState.Attack) return false;
                Vector2 at = SayoAnchors.Blade(f, Mathf.Lerp(.25f, 1f, KMath.Apply(Ease.InOutQuad, u)));
                float size = .15f * Mathf.Sin(u * Mathf.PI);
                SilverStar(rib, at, size, 8f, SayoInk, .01f);
                SilverStar(rib, at, size, 8f, SayoSilver);
                return true;
            });
        }

        /// <summary>
        /// Second Hand begins (<see cref="SubBossAura"/>): a hairline of silver opens across her eyes and closes, and nothing else. The picture belongs to the draw of the move that opens the phase, which waits until she has come out of her
        /// reel (<see cref="SayoMoonCut"/>).
        /// </summary>
        public void SayoPhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing >= 0f ? 1f : -1f;
            Track("SayoEyes", MeshKit.Alpha, Order + 36, .3f, (rib, u) =>
            {
                if (f == null || f.rig == null) return false;
                float k = Mathf.Sin(u * Mathf.PI);
                Vector2 at = SayoAnchors.Eyes(f);
                InkSliver(rib, at - new Vector2(face * .1f * k, 0f), at + new Vector2(face * .3f * k, 0f), .013f * k, SayoSilver, .008f, .35f);
                return true;
            });
        }
    }

    /// <summary>Sayo's combat look: a cut for every blow of her drawn blade and scabbard, and her own contacts. Steel cuts, wood knocks.</summary>
    public sealed class SayoLook : CombatLook
    {
        sealed class NoTrail : WeaponTrail
        {
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) { }
            public override void Dispose() { }
        }

        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new SayoBladeTrail(f) : new NoTrail();

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.SayoLands(a, p, dir, w, crit);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.SayoStopped(a, p, dir, w);
            return true;
        }

        /// <summary>Her moves carry their own tells on the same frames: the click, the tap, the red star.</summary>
        public override bool Glint(Fighter f) => true;

        /// <summary>The deck answers her with a line, not a ring.</summary>
        public override bool Quake(Fighter f, Vector2 ground)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.SayoDeckLine(ground, f.facing, 1.5f, false);
            return true;
        }
    }

    public partial class Vfx
    {
        /// <summary>Steel, not wood: her blade, or one of the late lines of her ultimate, which the hilt at her hip stands for in the move's data.</summary>
        static bool SayoSteel(Fighter a, HitWindow w) => w.sword && (w.points != null && SayoBladeStrikes(w) || a != null && a.move != null && a.move.id == SayoAbilities.LateMoon);

        internal void SayoLands(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            if (SayoSteel(a, w)) SayoNick(p, dir, SayoHeavy(w) || crit, SayoDeck(a));
            else SayoKnock(p, dir, w.heavy || w.knockdown || crit);
            SayoProof(a, p, w);
        }

        internal void SayoStopped(Fighter a, Vector2 p, Vector2 dir, HitWindow w) => SayoGuarded(p, dir, w.heavy, !SayoSteel(a, w));
    }
}
