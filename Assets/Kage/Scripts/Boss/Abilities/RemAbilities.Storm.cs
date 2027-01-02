using UnityEngine;
using static Kage.CorruptedRemMoves;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>Phase III: the change, and what was Raikon's.</summary>
    public static partial class RemAbilities
    {
        static partial void RegisterStorm()
        {
            EclipseMove = new MoveDef(EclipseDomain, "Domain Expansion: Abyssal Eclipse", 150).TrueTime()
                .Key(10, Hands(Tall(), .26f, 1.32f, .27f, 1.32f)).Key(40, Hangs()).Key(62, Hands(Coiled(), .2f, 1.2f, .22f, 1.2f))
                .Key(74, Hands(Afloat(), .61f, 1.62f, -.56f, 1.54f), Ease.OutExpo).Key(96, Tall().Head(26f)).Key(116, Tall().Head(20f)).Key(132, Hangs()).Key(150, Hangs())
                .Invuln(0, 132).NoPush(0, 116).Step(0, TurnsToHim).Silence(62, 74)
                .Mark(10, RemCues.EclipsePrays).Mark(62, RemCues.EclipseSilence).Mark(74, RemCues.EclipseOpens)
                .Mark(96, RemCues.EclipseRoars).Mark(132, RemCues.EclipseHangs);
            GonryuCues.Beats(EclipseMove, 74);

            var blink = new MoveDef(VoidBlinkFlurry, "Void Blink Flurry", 124).TrueTime()
                .Key(6, Deep()).Key(20, Claw(Deep(), 1.70f, .30f)).Key(38, Coiled()).Key(52, Claw(Driven(), 1.75f, 1.25f))
                .Key(70, Fours()).Key(79, Hands(Afloat(), .2f, 1.9f, .12f, 1.8f)).Key(88, Claw(Deep(), 1.15f, .50f)).Key(124, Hangs())
                .VanishAgain(6, 8).VanishAgain(38, 40).VanishAgain(70, 72).NoPush(6, 93)
                .Step(9, f => RemMind.Of(f)?.Rift(38, 1.32f, false)).Step(41, f => RemMind.Of(f)?.Rift(70, 1.40f, true))
                .Step(73, f => RemMind.Of(f)?.Rift(106, .85f, false))
                .Floats((73, 2.30f), (79, 2.30f), (88, 0f))
                .Mark(6, RemCues.BlinkOut).Mark(9, RemCues.BlinkIn).Mark(38, RemCues.BlinkOut).Mark(41, RemCues.BlinkIn).Mark(70, RemCues.BlinkOut).Mark(73, RemCues.BlinkIn)
                .Rend(20, 23, HitLevel.Low, 7, 1.70f, .30f, last: false, stun: 6)
                .Rend(52, 55, HitLevel.Mid, 8, 1.75f, 1.25f, last: false, stun: 6)
                .Rend(88, 93, HitLevel.Overhead, 12, 1.15f, .50f, push: 1f, stun: 5);
            Art(Eclipse, blink, 9, 13, 0f, 9f, .85f).weight = 1.15f;

            var verdict = new MoveDef(EclipseVerdict, "Eclipse Verdict", 132).TrueTime()
                .Key(12, Hands(Tall(), .2f, 1.8f, .4f, 1.7f)).Key(36, Hands(Wide(), .6f, 1.7f, -.5f, 1.6f)).Key(74, Coiled())
                .Key(80, Afloat()).Key(88, Leaning().FootN(1f, 1.1f)).Key(103, Deep()).Key(132, Hangs())
                .Step(12, f => RemMind.Of(f)?.Bolt(50)).Step(24, f => RemMind.Of(f)?.Bolt(74)).Step(36, f => RemMind.Of(f)?.Bolt(98))
                .Step(74, TurnsToHim).NoPush(12, 87).Travel(78, 88, 2.20f).NoNearer(78, 88, .8f).Floats((74, 0f), (80, 1.50f), (89, 0f))
                .Blow(88, 92, HitLevel.Mid, 10, 1.00f, 1.10f, push: 1f, stun: 6);
            Art(Eclipse, verdict, 12, 14, .5f, 7f, 1f);

            var cage = new MoveDef(VoidSpearCage, "Void Spear Cage", 136).TrueTime()
                .Key(10, Tall().FootN(.22f, .6f)).Key(18, Deep()).Key(46, Coiled()).Key(58, Claw(Driven(), 1.7f, 1.2f))
                .Key(80, Coiled()).Key(92, Claw(Driven(), 1.7f, 1.2f)).Key(110, Deep()).Key(136, Hangs())
                .Step(18, f => RemMind.Of(f)?.CloseCage()).Step(50, f => RemMind.Of(f)?.CrossCage(false)).Step(84, f => RemMind.Of(f)?.CrossCage(true))
                .Step(124, f => RemMind.Of(f)?.OpenCage()).VanishAgain(46, 49).VanishAgain(80, 83).NoPush(46, 96)
                .Mark(46, RemCues.BlinkOut).Mark(50, RemCues.BlinkIn).Mark(80, RemCues.BlinkOut).Mark(84, RemCues.BlinkIn)
                .Rend(58, 62, HitLevel.Mid, 9, 1.70f, 1.20f, last: false, stun: 12)
                .Doom(92, 96, HitLevel.Mid, 12, 1.70f, 1.20f);
            Art(Eclipse, cage, 18, 16, 0f, 7f, .97f);

            var fall = new MoveDef(AbyssalGuillotine, "Abyssal Guillotine", 124).TrueTime()
                .Key(12, Deep()).Key(18, Afloat()).Key(70, Hands(Afloat(), .3f, 1.88f, .2f, 1.8f)).Key(78, Claw(Fours(), 1f, .4f)).Key(98, Deep()).Key(124, Hangs())
                .Floats((12, 0f), (18, 5.00f), (70, 5.00f), (78, 0f)).NoPush(12, 83).Vanish(18, 69).Invuln(18, 69)
                .Mark(12, RemCues.GuillotineRises).Mark(18, RemCues.BlinkOut).Step(18, f => RemMind.Of(f)?.Eye())
                .Silence(58, 70).Step(70, f => RemMind.Of(f)?.Drop()).Mark(70, RemCues.BlinkIn)
                .Doom(78, 83, HitLevel.Overhead, 15, 1.00f, .40f, push: 1f, stun: 5)
                .Step(83, f => RemMind.Of(f)?.Waves());
            Art(Eclipse, fall, 12, 15, .45f, 10f, 1f);

            var mirage = new MoveDef(HollowMirage, "Hollow Mirage", 100).TrueTime()
                .Key(12, Leaning()).Key(30, Driven()).Key(48, Deep()).Key(52, Coiled()).Key(70, Claw(Driven(), 1.75f, 1.2f)).Key(100, Hangs())
                .Invuln(0, 18).VanishAgain(48, 51).NoPush(48, 74)
                .Step(12, f => Shows(f, RemCues.MirageSplits, f.Pos, .30f, new Vector2((f.opponent ?? f).Pos.x - f.Pos.x, 0f)))
                .Step(30, f => Shows(f, RemCues.MirageBreaks, (f.opponent ?? f).Pos)).Mark(48, RemCues.BlinkOut)
                .Step(52, f => Beside(f, 1.35f)).Mark(52, RemCues.BlinkIn).Rend(70, 74, HitLevel.Mid, 12, 1.75f, 1.20f);
            var escape = Art(Eclipse, mirage, 12, 18, 0f, 6f, 1f);
            escape.escapeAfterHits = RaikonAscendant.FeintAfterHits;
        }

        static bool SetPiece(Fighter f, Fighter k) => k != null && RemMind.Peek(f)?.LastWasLong != true;
    }

    public sealed partial class RemMind
    {
        // Each cast owns its reservations. Interrupting it cancels the marks and returns the frames it never used.
        MoveDef _casting;
        internal bool LastWasLong { get; private set; }

        partial void HearsStorm(CombatEvent e)
        {
            if (e.Type != CombatEventType.MoveStarted || e.Source != _f) return;
            LastWasLong = e.MoveId is VoidRain or FivefoldVerdict or EclipsePrison or EclipseCollapse or TenfoldBeats;
            CancelCast();
        }

        void CancelCast()
        {
            if (_casting == null) return;
            Unbooks(_casting);
            _casting = null;
        }

        // Returns a delay in fight frames. The third sky bolt waits for the kick's last active frame plus Apart.
        int Reserve(int frame)
        {
            if (_over || Kage == null || !_f.IsAttacking || _f.move == null) return -1;
            int wanted = _f.TicksUntil(frame);
            int free = FirstFree(Now + wanted, Mathf.Max(0, _f.TicksUntil(_f.move.total) - wanted - 1));
            if (free < 0) return -1;
            _casting = _f.move;
            Books(free, _casting);
            return free - Now;
        }

        static HitWindow EclipseHit(int damage, bool doom = false, int stun = 6, float push = .5f, StrikeVector way = StrikeVector.Mid) => new()
        {
            dmg = damage, level = doom ? HitLevel.Unblockable : HitLevel.Mid, stun = stun, kb = new Vector2(push, 0f),
            keepsFeet = true, hitstop = damage >= 10 ? 9 : 4, heavy = damage >= 10, postureMul = .55f, strikeVector = way,
        };

        Hazard Lay(int frame, Vector2 ground, Vector2 size, HitWindow hit, string mark, string strike, int follows = 0,
            System.Action<Hazard, Fighter> touch = null, System.Func<Hazard, IHittable, bool> canHit = null)
        {
            int delay = Reserve(frame);
            if (delay < 0) return null;
            return Hazard.Spawn(_ctx, _f, new HazardDef
            {
                id = strike ?? _f.move.id, hit = hit, endsWithMove = true, telegraphFrames = delay, size = size, followFrames = follows,
                telegraphCue = mark, strikeCue = strike, noHit = touch != null, touch = touch, canHit = canHit,
            }, ground);
        }

        // As with Takashi's giant, the mark is a hazard. Pale blows themselves go through the parryable projectile defence.
        HitResult? Pale(Hazard h, Fighter who, Vector2 way)
        {
            if (who != Kage || _over) return null;
            var hit = h.Def.hit;
            float side = Mathf.Sign(who.Pos.x - _f.Pos.x);
            Vector2 point = who.Pos + Vector2.up * Mathf.Min(1.05f, h.Def.size.y * .8f);
            var info = new HitInfo
            {
                attacker = _f, w = hit, moveId = h.Def.id, window = -1, origin = HitOrigin.Projectile, parryable = true,
                dmg = DamageCalc.For(_f, who, hit.dmg, false, false), kb = new Vector2(side * hit.kb.x, 0f), contact = point, zone = HitZone.Body,
                strikeVector = hit.strikeVector, hasStrikeGeometry = true, strikePoint = HitPoint.Ring, strikeBase = point - way, strikeTip = point + way, swingDir = way, strikeTime = -1f,
            };
            return ExternalHit.Deliver(_f, who, info, out var r) == ExternalHit.Outcome.Missed ? null : r;
        }

        Vector2 Deck(float x) => new(x, _f.Floor);
        Vector2 Across => new((_f.StageLeft + _f.StageRight) * .5f, _f.Floor);
        Vector2 Whole => new(_f.StageRight - _f.StageLeft + 1f, 6f);

        internal void Rift(int strike, float offset, bool behind)
        {
            if (Kage == null) return;
            float old = _f.Pos.x;
            if (behind) Beside(_f, offset);
            else NearMark(Kage.Pos.x, offset);
            float x = _f.Pos.x;
            // A long line is always low enough to jump. A short blink still leaves a stroke through his mark.
            float end = Mathf.Abs(old - x) < 1.6f ? x + _f.facing * 1.8f : old;
            Lay(strike, Deck((x + end) * .5f), new Vector2(Mathf.Abs(x - end), .46f), EclipseHit(5, true), RemCues.RiftLine, RemCues.RiftLineBreaks);
        }

        void NearMark(float x, float offset)
        {
            float side = Mathf.Abs(_f.Pos.x - x) > .05f ? Mathf.Sign(_f.Pos.x - x) : -_f.facing;
            float near = Standing(_f, x + offset * side);
            if (Mathf.Abs(near - x) < .55f) near = Standing(_f, x - offset * side);
            _f.Warp(new Vector2(near, _f.Pos.y), x);
        }

        internal void Bolt(int frame)
        {
            if (Kage != null) Lay(frame, Deck(Kage.Pos.x), new Vector2(.52f, 5f), EclipseHit(6, true, way: StrikeVector.HighOverhead), RemCues.SkyRift, RemCues.SkyBolt, 22, canHit: FeetInside);
        }

        // A hand or the tail of a dodge that still overlaps the mark cannot pull him back into it.
        static bool FeetInside(Hazard h, IHittable t) => t is Fighter k && Mathf.Abs(k.Pos.x - h.Centre.x) <= h.Def.size.x * .5f;

        public Vector2 CageCentre { get; private set; }
        public int CageFrom { get; private set; } = -1;
        public int CageUntil { get; private set; } = -1;
        float _cageSide;

        float CentreFor(float x, float half) => _f.StandMax - _f.StandMin < 2f * half ? Across.x : Mathf.Clamp(x, _f.StandMin + half, _f.StandMax - half);

        internal void CloseCage()
        {
            if (Kage == null || _over) return;
            const float radius = RaikonAscendant.CageRadius;
            CageCentre = Deck(CentreFor(Kage.Pos.x, radius));
            _cageSide = _f.Pos.x < CageCentre.x ? -1f : 1f;
            (CageFrom, CageUntil) = (Now, Now + _f.TicksUntil(124));
            Kage.Cage(_f, CageCentre.x - radius, CageCentre.x + radius);
            Shows(_f, RemCues.CageFalls, CageCentre, .2f, new Vector2(5f, 3f));
            Shows(_f, RemCues.CageStands, CageCentre, (CageUntil - Now) / 60f, new Vector2(5f, 3f));
        }

        internal void CrossCage(bool back)
        {
            if (CageFrom < 0) return;
            float side = back ? _cageSide : -_cageSide;
            _f.Warp(Deck(CageCentre.x + side * RaikonAscendant.CageChordAt), CageCentre.x);
        }

        internal void OpenCage()
        {
            if (CageFrom < 0) return;
            if (Kage != null && Kage.CagedBy == _f) Kage.Uncage();
            CageFrom = CageUntil = -1;
            Shows(_f, RemCues.CageGone, CageCentre, size: new Vector2(5f, 3f));
        }

        Hazard _eye;
        internal void Eye()
        {
            if (Kage == null || _over) return;
            // Only the claw strikes. The eye remembers the floor and follows through frame 58.
            _eye = Hazard.Spawn(_ctx, _f, new HazardDef
            {
                id = AbyssalGuillotine, endsWithMove = true, telegraphFrames = 60, followFrames = 41, noHit = true,
                size = new Vector2(2f, .8f), telegraphCue = RemCues.GuillotineEye, strikeCue = RemCues.GuillotineLands,
            }, Deck(Kage.Pos.x));
        }
        internal void Drop()
        {
            if (_eye != null) NearMark(_eye.Centre.x, RaikonAscendant.ZenithLandOffset);
        }

        static readonly ProjectileDef Wave = new()
        {
            id = RemCues.AbyssWave, groundWave = true, radius = .22f, lifeFrames = 40, speed = 14f,
            hit = EclipseHit(7, true, 15, 2f, StrikeVector.Low), flightCue = RemCues.AbyssWave, hitCue = RemCues.AbyssWaveMeets, endCue = RemCues.AbyssWaveSpent,
            steer = p => { if (!Plays(p.Owner, AbyssalGuillotine)) p.Kill(); else p.Harmless = p.Age <= Apart; },
            canHit = FlightFree, onHit = FlightHit,
        };

        // The two halves of a wave share one hit. The travelling edge only has a frame to book once it reaches someone.
        static bool FlightFree(Projectile p, IHittable t) => Peek(p.Owner) is { } m && ReferenceEquals(t, m.Kage) && m.FirstFree(m.Now, 0) == m.Now;
        static void FlightHit(Projectile p, IHittable t, HitResult r)
        {
            var mind = Peek(p.Owner);
            if (mind != null && !mind._over) mind.Books(mind.Now, p);
        }

        internal void Waves()
        {
            if (_over) return;
            var at = Deck(_f.Pos.x) + Vector2.up * .20f;
            Projectile.Spawn(_ctx, _f, Wave, at, -1f);
            Projectile.Spawn(_ctx, _f, Wave, at, 1f);
        }

        partial void TickStorm()
        {
            if (_casting != null && (!_f.IsAttacking || _f.move != _casting)) CancelCast();
            if (!Plays(_f, VoidSpearCage)) OpenCage();
            if (!Plays(_f, AbyssalGuillotine)) _eye = null;
        }

        partial void EntersStorm(int phase)
        {
            OpenCage();
            _eye = null;
            LastWasLong = false;
            CancelCast();
            _books.Clear();
        }

        partial void OverEclipse()
        {
            EntersStorm(-1);
            EntersRings(-1);
            EntersSeverance(-1);
        }
    }
}
