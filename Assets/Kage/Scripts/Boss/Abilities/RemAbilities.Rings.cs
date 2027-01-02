using UnityEngine;
using static Kage.CorruptedRemMoves;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>Phase III: what was Akari's.</summary>
    public static partial class RemAbilities
    {
        static partial void RegisterRings()
        {
            var prison = new MoveDef(EclipsePrison, "Eclipse Prison", 172).TrueTime()
                .Key(12, Tall()).Key(22, Hands(Driven(), .61f, 1.3f, .64f, 1.2f)).Key(48, Wide()).Key(58, Coiled()).Key(66, Fist(Driven(), .95f, 1.3f))
                .Key(84, Coiled()).Key(102, Leaning().FootN(1f, 1.5f)).Key(124, Deep()).Key(132, Afloat()).Key(140, Driven().FootN(.95f, .6f)).Key(172, Hangs())
                .Step(22, f => RemMind.Of(f)?.ShutPrison()).Step(30, f => RemMind.Of(f)?.Pulse(48))
                .Step(66, f => RemMind.Of(f)?.Pulse(84)).Step(102, f => RemMind.Of(f)?.Pulse(120)).Step(124, f => RemMind.Of(f)?.FreePrison())
                .Step(56, TurnsToHim).Step(92, TurnsToHim).Step(123, TurnsToHim)
                .Travel(58, 66, .60f).Travel(94, 102, .50f).Travel(124, 140, .90f).Floats((124, 0f), (132, .90f), (140, 0f))
                .Blow(66, 69, HitLevel.Mid, 6, .95f, 1.30f, last: false, stun: 7)
                .Blow(102, 105, HitLevel.High, 7, 1.00f, 1.50f, last: false, stun: 7)
                .Blow(140, 145, HitLevel.Overhead, 13, .95f, .60f, down: true);
            Art(Eclipse, prison, 22, 24, 0f, 3.2f, .76f, SetPiece).weight = .76f;

            var blitz = new MoveDef(VoidNodeBlitz, "Void-Node Blitz", 126).TrueTime()
                .Key(8, Coiled()).Key(18, Driven().FootN(.7f, .92f)).Key(36, Deep()).Key(46, Claw(Driven(), 1.55f, 1.2f))
                .Key(64, Coiled()).Key(70, Afloat()).Key(76, Leaning().FootN(1f, 1.5f)).Key(94, Deep()).Key(126, Hangs())
                .NodePass(8, 34, .68f).NodePass(36, 62, 1.28f).NodePass(64, 94, .90f)
                .NoPush(8, 81).Floats((64, 0f), (70, 1.00f), (78, 0f))
                .Blow(18, 22, HitLevel.Mid, 7, .70f, 1.20f, last: false, stun: 6)
                .Rend(46, 50, HitLevel.Mid, 7, 1.55f, 1.20f, last: false, stun: 6)
                .Blow(76, 81, HitLevel.High, 10, 1.00f, 1.50f, stun: 6, push: 1f);
            Art(Eclipse, blitz, 8, 13, 0f, 6f, .8f).weight = 1.1f;

            var cyclone = new MoveDef(VoidCyclone, "Void Cyclone", 110).TrueTime()
                .Key(12, Coiled()).Key(20, Leaning().FootN(1f, 1.2f)).Key(26, Wide()).Key(32, Leaning().FootF(1f, 1.2f))
                .Key(38, Wide()).Key(44, Leaning().FootN(1f, 1.2f)).Key(52, Coiled()).Key(58, Leaning().FootF(1.05f, 1.5f)).Key(72, Wide()).Key(110, Hangs())
                .Travel(12, 58, 3.40f).NoNearer(12, 58, .75f)
                .Blow(20, 23, HitLevel.Mid, 5, 1.00f, 1.20f, last: false, stun: 5)
                .Blow(32, 35, HitLevel.Mid, 5, 1.00f, 1.20f, last: false, stun: 5)
                .Blow(44, 47, HitLevel.Mid, 5, 1.00f, 1.20f, last: false, stun: 6)
                .Blow(58, 63, HitLevel.High, 10, 1.05f, 1.50f, push: 1.8f, stun: 8)
                .Step(72, f => RemMind.Of(f)?.SpinRings());
            Art(Eclipse, cyclone, 12, 13, 0f, 4.4f, .8f).weight = 1.1f;

            var upper = new MoveDef(HollowUpper, "Hollow Upper", 80).TrueTime()
                .Key(2, Deep()).Key(12, Leaning()).Key(26, Fours()).Key(36, Coiled()).Key(46, Claw(Tall(), 1.35f, 1.7f)).Key(80, Hangs())
                .Invuln(2, 24).Mark(2, RemCues.FlipsAway).Travel(4, 20, -1.60f).Floats((4, 0f), (12, .90f), (20, 0f))
                .Step(26, TurnsToHim).Travel(36, 46, 2.10f).NoNearer(36, 46, .95f)
                .Doom(46, 51, HitLevel.High, 13, 1.35f, 1.70f, RemWay.Up, launch: true);
            var escape = Art(Eclipse, upper, 26, 15, 0f, 2.25f, 1f);
            escape.escapeAfterHits = 3;

            var collapse = new MoveDef(EclipseCollapse, "Eclipse Collapse", 156).TrueTime()
                .Key(16, Coiled()).Key(24, Hands(Afloat(), .52f, 1.7f, -.54f, 1.6f)).Key(104, Hands(Afloat(), .24f, 1.2f, .25f, 1.2f))
                .Key(108, Hands(Afloat(), .6f, 1.55f, -.64f, 1.35f), Ease.OutExpo).Key(130, Deep()).Key(156, Hangs())
                .Floats((16, 0f), (36, 1.20f), (112, 1.20f), (130, 0f)).NoPush(16, 130)
                .Step(24, f => Shows(f, RemCues.CollapseDraws, f.Pos + Vector2.up * 1.2f, 80f / 60f, follow: f.transform))
                .Step(32, f => RemMind.Of(f)?.Collapse());
            Art(Eclipse, collapse, 24, 26, .6f, 14f, .70f, SetPiece).weight = .70f;
        }

        static MoveDef NodePass(this MoveDef m, int from, int strikes, float far)
        {
            m.Step(from, f => RemMind.Of(f)?.PlantNode(strikes, far));
            for (int i = 1; i <= 8; i++)
            {
                float u = i / 8f;
                m.Step(from + i, f => RemMind.Of(f)?.PassNode(u));
            }
            return m;
        }
    }

    public sealed partial class RemMind
    {
        public Vector2 PrisonCentre { get; private set; }
        public int PrisonFrom { get; private set; } = -1;
        public int PrisonUntil { get; private set; } = -1;
        public int PulsesParried { get; private set; }
        static readonly Vector2 PrisonSize = new(AkariFight.CageWidth, 2.4f);

        internal void ShutPrison()
        {
            if (Kage == null || _over) return;
            const float half = AkariFight.CageWidth / 2f;
            PrisonCentre = Deck(CentreFor(Kage.Pos.x, half));
            (PrisonFrom, PrisonUntil, PulsesParried) = (Now, Now + _f.TicksUntil(124), 0);
            Kage.Cage(_f, PrisonCentre.x - half, PrisonCentre.x + half);
            Shows(_f, RemCues.PrisonShuts, PrisonCentre, (PrisonUntil - Now) / 60f, PrisonSize);
        }

        internal void Pulse(int strike)
        {
            if (PrisonFrom >= 0) Lay(strike, PrisonCentre, PrisonSize, EclipseHit(4), RemCues.PrisonPulse, RemCues.PulseHits, touch: MeetsPulse);
        }

        void MeetsPulse(Hazard h, Fighter who)
        {
            if (PrisonFrom < 0 || Pale(h, who, Vector2.down) != HitResult.Parried || ++PulsesParried < AkariFight.CageBrokenBy) return;
            FreePrison(true);
            _f.Stagger(60);
        }

        internal void FreePrison(bool broken = false)
        {
            if (PrisonFrom < 0) return;
            if (Kage != null && Kage.CagedBy == _f) Kage.Uncage();
            PrisonFrom = PrisonUntil = -1;
            Shows(_f, broken ? RemCues.PrisonBreaks : RemCues.PrisonEnds, PrisonCentre, broken ? 1f : 0f, PrisonSize);
        }

        float _nodeFrom, _nodeTo;
        internal void PlantNode(int strikes, float far)
        {
            if (Kage == null) return;
            _nodeFrom = _f.Pos.x;
            float side = Kage.Pos.x > _nodeFrom ? 1f : -1f;
            _nodeTo = Standing(_f, Kage.Pos.x + side * far);
            if ((_nodeTo - Kage.Pos.x) * side < .55f) _nodeTo = Standing(_f, Kage.Pos.x - side * far);
            Lay(strikes, Deck(_nodeFrom), new Vector2(1.44f, 2.25f), EclipseHit(4), RemCues.NodePlanted, RemCues.NodeSnaps,
                touch: (h, who) => Pale(h, who, Vector2.down));
        }

        internal void PassNode(float u)
        {
            if (Kage != null) _f.Warp(new Vector2(Mathf.Lerp(_nodeFrom, _nodeTo, KMath.Smooth01(u)), _f.Pos.y), Kage.Pos.x);
        }

        static readonly ProjectileDef Returning = new()
        {
            id = RemCues.OrchidRing, hit = EclipseHit(5), radius = .26f, speed = 12f, lifeFrames = 36, parryable = true, ignoreBounds = true,
            flightCue = RemCues.OrchidRing, hitCue = RemCues.OrchidRingMeets, endCue = RemCues.OrchidRingSpent,
            steer = CircleBack, canHit = FlightFree, onHit = FlightHit,
        };

        static void CircleBack(Projectile p)
        {
            if (!Plays(p.Owner, VoidCyclone)) { p.Kill(); return; }
            // Ten frames wide of his shoulders before they go for Kage. They meet at the point they left.
            p.Harmless = p.Age <= 10;
            float speed = p.Age <= 10 ? 2.4f : p.Age <= 22 ? 14f : -(24f + 12f * 14f) / 14f;
            p.Velocity = Vector2.right * (p.Dir * speed);
        }

        internal void SpinRings()
        {
            if (_over) return;
            Projectile.Spawn(_ctx, _f, Returning, _f.Pos + Vector2.up * 1.20f, _f.facing);
            Projectile.Spawn(_ctx, _f, Returning, _f.Pos + Vector2.up * .90f, -_f.facing);
        }

        public Vector2 IvoryCentre { get; private set; }
        public int IvoryUntil { get; private set; } = -1;

        void Ivory(string cue, int until)
        {
            if (Kage == null || _over) return;
            const float half = AkariFight.SafeHalf;
            // He floats clear. The longer side of the road is always open, including at a wall.
            float x = Kage.Pos.x, side = x < Across.x ? 1f : -1f;
            IvoryCentre = Deck(CentreFor(x + side * Mathf.Min(2.1f, AkariFight.SafeWithin), half));
            IvoryUntil = Now + _f.TicksUntil(until);
            Shows(_f, cue, IvoryCentre, (IvoryUntil + 1 - Now) / 60f, new Vector2(half * 2f, .2f));
        }

        bool OnIvory(Fighter who) => who != null && IvoryUntil >= Now && Mathf.Abs(who.Pos.x - IvoryCentre.x) <= AkariFight.SafeHalf;

        internal void Collapse()
        {
            Ivory(RemCues.SafeGround, 108);
            Lay(108, Across, Whole, EclipseHit(15, true, 24, 3f), RemCues.CollapseMark, RemCues.CollapseBursts,
                canHit: (_, t) => t is Fighter k && !OnIvory(k));
        }

        partial void EntersRings(int phase)
        {
            FreePrison();
            IvoryUntil = -1;
            PulsesParried = 0;
        }

        partial void TickRings()
        {
            if (!Plays(_f, EclipsePrison) || Kage == null || Kage.CagedBy != _f) FreePrison();
            if (IvoryUntil < 0) return;
            int until = Plays(_f, EclipseCollapse) ? 108 : Plays(_f, TenfoldBeats) ? AkariFight.BeatFrame(9) : -1;
            IvoryUntil = _f.moveFrame <= until ? Now + _f.TicksUntil(until) : -1;
        }
    }
}
