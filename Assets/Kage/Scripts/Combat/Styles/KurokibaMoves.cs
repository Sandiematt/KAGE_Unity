using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-moves/kurokiba.md): every Weapon press is its own; the punch button and the boots are the cleaver family's, and their links into a cut lead
    /// to the axe instead.
    /// <list type="bullet">
    /// <item><b>The string</b>: Short Chop, Poll Strike, Diagonal Hew. The edge down, the blunt poll back up, the edge down again.</item>
    /// <item><b>The hook</b> (<see cref="hook"/>, Forward + Weapon): two windows. On the way out only the front of the edge strikes, far ahead, and it chops. On the way home the inside of the
    /// beard does, nearer in: a foe on his way back is pulled one short step, into Punch range (<see cref="HookPull"/>, set in <see cref="KurokibaStyle"/>). One too heavy to come
    /// brings Kage to him instead, with <see cref="Haul"/> (<c>Fighter.FollowHook</c>). Landed, it lets a press cut in from <see cref="HookOpens"/>; missed, nothing shortens it.</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses are in KurokibaMoves.Poses.cs: they put the axe where the drawings have it (Tools/kage_combat/characters/kage_kurokiba.py), and the
    /// travel is the drawings' own steps.
    /// </summary>
    public sealed partial class KurokibaMoves : StyledMoves
    {
        /// <summary>Metres from the lead hand to the front of the edge.</summary>
        public const float BladeLength = 0.85f;
        /// <summary>Where on that line the parts of the axe lie: the head from the socket out, its outer edge alone, the inside of the beard, and the poll.</summary>
        const float Head = 0.42f, Outer = 0.94f, BeardFrom = 0.3f, BeardTo = 0.49f, PollFrom = 0.5f, PollTo = 0.74f;

        public const string HookId = "kurokiba.hook";
        /// <summary>The window of the hook that pulls: the second one, on the way home.</summary>
        public const int HookWindow = 1;
        /// <summary>The way home, and the frame from which a press may follow a hook that landed.</summary>
        public const int HookBack = 20, HookBackEnd = 28, HookOpens = 32;
        /// <summary>The short step a foe is pulled, metres and frames, and the distance at which it stops: arm's length, where the punch button reaches him.</summary>
        public const float PullMetres = 0.6f, PullStop = 0.92f;
        /// <summary>Metres ahead of his feet at which the inside of the beard bites.</summary>
        public const float BeardReach = 1.12f;
        public const int PullFrames = 8;
        /// <summary>A foe that a blow moves less than this share as far as it moves Kage does not come (Garan, Raikon, the Ironclad, the Husk): Kage goes to him.</summary>
        public const float MovedAtLeast = 0.6f;
        /// <summary>Until this frame the Step In is held to arm's length from the foe.</summary>
        public const int HaulSteps = 20;

        /// <summary>The blows that no edge lands: the poll's and the haft's.</summary>
        internal static bool Blunt(string moveId) => moveId is "kurokiba.poll" or "cleaver.hack2" or "kurokiba.check" or "kurokiba.haul";

        public readonly MoveDef chop, poll, hew, hook, check, reap, rise, wedge;

        // Before Haul: static fields are set in the order they are written, and it is built with them
        static readonly HitPoint[] Axe = { HitPoint.Blade };
        static readonly HitPoint[] Haft = { HitPoint.FistF, HitPoint.Fist };

        /// <summary>The Step In: the hook holds somebody who will not come, so Kage hauls himself to him and gives him the haft.</summary>
        public static readonly MoveDef Haul = BuildHaul();

        // His own copy of the family's moves, so that their poses and links can be the axe's without changing them for Onikiri.
        readonly CleaverMoves _c;

        static MoveDef BuildHaul()
        {
            var m = new MoveDef("kurokiba.haul", "Step In", 36)
                .Hit(12, 15, Haft, 6, HitLevel.Mid, new Vector2(0.5f, 0.2f), stun: 26, hitstop: 8, shake: 0.26f, heavy: true, radius: 0.14f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Armour(0, 15)
                .Gust(12, new Vector2(8f, 0.6f), 0.14f)
                .Fx(5, 5, FxKind.Dust).Fx(12, 12, FxKind.Dust).Sword().Cancel(19);
            Pose(m);
            StepIn(m);
            for (int f = 0; f <= HaulSteps; f++) m.Step(f, self => self.HaulStep());
            return m;
        }

        public KurokibaMoves(CleaverMoves family) : base(family)
        {
            _c = CleaverMoves.Build(KatanaMoves.Build());
            if (family.arts != null) KageArts.Teach(_c);
            ShareBodyMoves(_c);

            chop = new MoveDef("kurokiba.chop", "Short Chop", 42)
                .Hit(15, 18, Axe, 9, HitLevel.Mid, new Vector2(1.6f, 0.1f), stun: 21, hitstop: 7, shake: 0.18f, radius: 0.11f, postureMul: 1.1f)
                .Vector(StrikeVector.HighOverhead).Segment(Head, 1f)
                .Gust(15, new Vector2(8f, -5f), 0.15f)
                .Fx(13, 19, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(20);

            // The head goes back up unturned, so its blunt side leads
            poll = new MoveDef("kurokiba.poll", "Poll Strike", 38)
                .Hit(12, 15, Axe, 10, HitLevel.High, new Vector2(1f, 0.6f), stun: 25, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.13f, postureMul: 1.5f)
                .Vector(StrikeVector.Upward).Segment(PollFrom, PollTo)
                .Gust(12, new Vector2(5f, 7f), 0.15f)
                .Fx(10, 16, FxKind.TrailBlade).Sword().Cancel(19);

            hew = new MoveDef("kurokiba.hew", "Diagonal Hew", 60)
                .Armour(10, 27)
                .Hit(22, 27, Axe, 21, HitLevel.Mid, new Vector2(2.4f, -2.6f), stun: 32, hitstop: 12, shake: 0.48f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead).Segment(Head, 1f)
                .Gust(22, new Vector2(8f, -10f), 0.2f)
                .Fx(19, 28, FxKind.TrailBlade).Fx(23, 23, FxKind.Dust).Sword();

            // Out: the edge alone, past the foe or into one who is far off. Home: the inside of the beard.
            hook = new MoveDef(HookId, "Overreaching Hook", 66)
                .Hit(17, 19, Axe, 7, HitLevel.Mid, new Vector2(2.6f, 0.2f), stun: 20, hitstop: 5, shake: 0.14f, radius: 0.06f)
                .Vector(StrikeVector.HighOverhead).Segment(Outer, 1f)
                .Hit(HookBack, HookBackEnd, Axe, 8, HitLevel.Mid, new Vector2(0.6f, 0.1f), stun: 32, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.16f, postureMul: 1.2f)
                .Vector(StrikeVector.Mid).Segment(BeardFrom, BeardTo)
                .Gust(17, new Vector2(10f, -4f), 0.16f).Gust(HookBack + 1, new Vector2(-9f, 1f), 0.16f)
                .Fx(15, 29, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Fx(24, 24, FxKind.Dust).Sword();
            for (int f = HookBack + 1; f <= HookBackEnd + PullFrames; f++) hook.Step(f, self => self.FollowHook(hook.hits[HookWindow], Haul));
            for (int f = HookBack; f <= HookBackEnd; f++) hook.Step(f, self => self.BringAlong());
            hook.Step(HookBackEnd + 1, self => self.HookCameHome());

            check = new MoveDef("kurokiba.check", "Haft Check", 33)
                .Armour(4, 12)
                .Hit(9, 12, Haft, 6, HitLevel.Mid, new Vector2(5.4f, 0.4f), stun: 20, hitstop: 7, shake: 0.2f, radius: 0.14f, postureMul: 1.25f)
                .Vector(StrikeVector.Thrust)
                .Gust(9, new Vector2(9f, 0.4f), 0.14f)
                .Fx(9, 9, FxKind.Dust).Sword().Cancel(17);

            reap = new MoveDef("kurokiba.reap", "Ankle Reap", 46)
                .Hit(14, 18, Axe, 10, HitLevel.Low, new Vector2(0.8f, 1.6f), stun: 24, hitstop: 8, shake: 0.22f, knockdown: true, otg: true, radius: 0.12f, postureMul: 1.1f)
                .Vector(StrikeVector.Low).Segment(Head, 1f)
                .Gust(14, new Vector2(9f, -2f), 0.16f)
                .Fx(11, 19, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(27);

            rise = new MoveDef("kurokiba.rise", "Rising Edge", 49)
                .Armour(6, 18)
                .Hit(15, 20, Axe, 15, HitLevel.Mid, new Vector2(1.5f, 6.4f), stun: 30, hitstop: 10, shake: 0.36f, launch: true, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.4f)
                .Vector(StrikeVector.Upward).Segment(Head, 1f)
                .Gust(15, new Vector2(5f, 10f), 0.2f)
                .Fx(13, 22, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().JumpCancel(25);

            wedge = new MoveDef("kurokiba.wedge", "Falling Wedge", 46)
                .Hit(11, 32, Axe, 16, HitLevel.Overhead, new Vector2(1.4f, -1.6f), stun: 28, hitstop: 11, shake: 0.38f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.45f)
                .Vector(StrikeVector.HighOverhead).Segment(Head, 1f)
                .Gust(11, new Vector2(5f, -10f), 0.18f)
                .Fx(9, 32, FxKind.TrailBlade).Sword().Air();

            foreach (var m in new[] { chop, poll, hew, hook, check, reap, rise, wedge, _c.hack, _c.stepHack, _c.hack2, _c.lowHack, _c.hew, _c.airChop }) Pose(m);
            foreach (var m in new[] { _c.hack, _c.stepHack, _c.lowHack, _c.hew, _c.airChop }) m.Segment(Head, 1f);      // the grip never strikes
            _c.hack2.Segment(PollFrom, PollTo);

            chop.chain[Btn.S] = poll;
            chop.chain[Btn.K] = _c.pushKick;            // off him
            poll.chain[Btn.S] = hew;
            poll.chain[Btn.K] = _c.pushKick;
            check.chain[Btn.S] = hook;                  // shoved off, and caught as he goes
            check.chain[Btn.P] = _c.hack;
            reap.chain[Btn.S] = rise;
            Haul.chain[Btn.S] = chop;
            Haul.chain[Btn.P] = _c.hack;
            Haul.chain[Btn.K] = _c.kick;
            LinkFamily();
            TakeSteps();
        }

        /// <summary>The links of his hands and boots that led into one of the family's big cuts lead to the axe.</summary>
        void LinkFamily()
        {
            _c.hack.chain[Btn.S] = poll;
            _c.stepHack.chain[Btn.S] = poll;
            _c.hack2.chain[Btn.P] = hew;
            _c.hack2.chain[Btn.S] = hew;
            _c.lowHack.chain[Btn.S] = rise;
            _c.kick.chain[Btn.S] = hew;
            if (_c.arts != null) _c.arts.turningKick.chain[Btn.S] = hook;       // after the foe it sent away
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (b == Btn.X) return null;
            if (air) return b == Btn.S ? wedge : _c.Select(b, fwd, dy, true, self);
            if (b != Btn.S)
            {
                var m = _c.Select(b, fwd, dy, false, self);
                return m == _c.charge ? hook : m == _c.pommel ? _c.kick : m;
            }
            if (dy > 0) return rise;
            if (dy < 0) return reap;
            if (fwd < 0) return check;
            return fwd > 0 || (self != null && self.IsForwardDash) ? hook : chop;
        }

        public override MoveDef Ability(string abilityId) => null;
        public override MoveDef BareHanded(MoveDef m) => _c.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    chop, poll, hew, hook, Haul, check, reap, rise, wedge,
                    _c.hack, _c.hack2, _c.stepHack, _c.lowHack, _c.hew, _c.kick, _c.pushKick, _c.lowKick, _c.airChop, _c.airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_c.arts != null) foreach (var m in _c.arts.All) yield return m;
            }
        }
    }
}
