using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tetsugan, the basalt kanabo (docs/weapon-moves/tetsugan.md): a juggernaut, and the slowest weapon of the nine. He hauls the stone up, it hangs, and
    /// nothing stops it on the way down. Every ground press is this weapon's own.
    /// <list type="bullet">
    /// <item><b>The string</b>: Rib Check, Millstone, Overhead Drop. Each may be held back at the top of its windup (<see cref="WeaponStyle.holds"/>): the
    /// longer, the harder. There is no mashing them: the next one waits until the stone is out of the deck again.</item>
    /// <item><b>Armour</b>: once a heavy swing is on its way no blow stops it, not even a heavy one (<see cref="MoveDef.Unflinches"/>). Each still hurts.</item>
    /// <item><b>The brace</b> (<see cref="brace"/>, Back + Weapon held, <c>Fighter.HoldBrace</c>): armoured behind the stone for as long as he likes, and out of it into anything. Let go, or
    /// with a foe near: <see cref="Shove"/>. Forward: <see cref="drive"/>. Weapon again: <see cref="drop"/>. There is no end of it that leaves him open.</item>
    /// <item><b>The ground</b> (<c>Fighter.Tremor</c>): his armoured Weapon blows shake the deck, and whoever stands near staggers. The two that come down on it open a guard as well.</item>
    /// <item><b>The Special</b> (<see cref="mountain"/>): over his own head with the stone, and it lands on the foe.</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses are in TetsuganMoves.Poses.cs: they put the stone where the drawings have it (Tools/kage_combat/characters/kage_tetsugan.py), and the
    /// travel is the drawings' own steps. The stone alone strikes (<see cref="Collar"/>), on the Shoulder Drive and the shove the flat of its cap (<see cref="Cap"/>), and on the punch
    /// button's first blow the butt, which is in his fists.
    /// </summary>
    public sealed partial class TetsuganMoves : StyledMoves
    {
        /// <summary>Metres from the lead hand, at the top of the wrap, to the flat of the cap.</summary>
        public const float BladeLength = 0.9f;
        /// <summary>Where on that line the stone begins, and where its cap does.</summary>
        const float Collar = 0.13f, Cap = 0.7f;

        public const string CheckId = "tetsugan.check", SweepId = "tetsugan.sweep", DropId = "tetsugan.drop", BraceId = "tetsugan.brace", ShoveId = "tetsugan.shove", MountainId = "tetsugan.mountain";
        /// <summary>The brace: armoured from this frame on; the frames between which it waits, over and over; and how long the whole of it lasts, if nothing ends it before.</summary>
        public const int BraceSet = 4, BraceFrom = 15, BraceTo = 38, BraceTotal = 40;
        /// <summary>The earliest it turns into the shove, how long the button has to be up for that (a second press is the Overhead Drop's), and the longest he can hold it.</summary>
        public const int BraceLeast = 8, BraceLetGo = 5, BraceMost = 110;
        /// <summary>Metres ahead at which a rush sets off the shove, and at which anybody does.</summary>
        public const float RushReach = 1.8f, NearReach = 1.3f;
        public const int MountainCost = 25;

        /// <summary>The blow the butt lands, not the stone.</summary>
        internal static bool Butt(string moveId) => moveId == "cleaver.hack";

        public readonly MoveDef check, sweep, drop, drive, brace, barrel, heave, mountain, airDrop;
        /// <summary>The punch button and the boots. The ids are the family's: the moves are this weapon's.</summary>
        public readonly MoveDef hack, hack2, stepHack, lowHack, groundHew, airChop, kick, pushKick, lowKick, airKick;

        // Before Shove: static fields are set in the order they are written, and it is built with them
        static readonly HitPoint[] Stone = { HitPoint.Blade };
        static readonly HitPoint[] Fists = { HitPoint.FistF, HitPoint.Fist };
        static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        /// <summary>Stone Shove: what the brace turns into.</summary>
        public static readonly MoveDef Shove = BuildShove();

        // His own copy of the family's set: what he does with every weapon (KageArts), and the body moves.
        readonly CleaverMoves _c;

        static MoveDef BuildShove()
        {
            var m = new MoveDef(ShoveId, "Stone Shove", 40)
                .Hit(8, 11, Stone, 14, HitLevel.Mid, new Vector2(5.4f, 1f), stun: 38, hitstop: 12, shake: 0.4f, heavy: true, radius: 0.15f, postureMul: 2.2f)
                .Vector(StrikeVector.Thrust).Segment(Collar, 1f)
                .Unflinching(12)
                .Gust(8, new Vector2(12f, 0.6f), 0.16f)
                .Fx(6, 12, FxKind.TrailBlade).Fx(7, 7, FxKind.Dust).Sword().Cancel(26).CancelOnHit(20);
            Pose(m);
            Steps(m);
            Near(m, StoneStop);
            m.Step(9, self => self.Tremor(0.7f, 1.5f, 18, false));
            return m;
        }

        public TetsuganMoves(CleaverMoves family) : base(family)
        {
            _c = CleaverMoves.Build(KatanaMoves.Build());
            if (family.arts != null) KageArts.Teach(_c);
            ShareBodyMoves(_c);

            // ===================== THE STRING (Weapon): one circle that never stops, and all of it down =====================
            check = new MoveDef(CheckId, "Rib Check", 46)
                .Armour(6, 18)
                .Hit(16, 18, Stone, 15, HitLevel.Mid, new Vector2(1.6f, 0.1f), stun: 34, hitstop: 12, shake: 0.28f, heavy: true, radius: 0.13f, postureMul: 1.5f)
                .Vector(StrikeVector.Mid).Segment(Collar, 1f)
                .Gust(16, new Vector2(10f, -1f), 0.18f)
                .Fx(12, 19, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(33).CancelOnHit(28);

            // His back to the foe, and out of the turn into the head and shoulders
            sweep = new MoveDef(SweepId, "Millstone", 50)
                .Armour(0, 5).Unflinching(6, 21)
                .Hit(18, 21, Stone, 22, HitLevel.Mid, new Vector2(1.6f, 0.3f), stun: 40, hitstop: 13, shake: 0.4f, heavy: true, radius: 0.14f, postureMul: 1.9f)
                .Vector(StrikeVector.Mid).Segment(Collar, 1f)
                .Gust(18, new Vector2(13f, 2f), 0.2f)
                .Fx(13, 22, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword().Cancel(37).CancelOnHit(32);

            // Down on one knee with it
            drop = new MoveDef(DropId, "Overhead Drop", 58)
                .Armour(0, 7).Unflinching(8, 27)
                .Hit(22, 26, Stone, 38, HitLevel.Overhead, new Vector2(1.2f, -3f), stun: 42, hitstop: 16, shake: 0.72f, knockdown: true, heavy: true, radius: 0.15f, postureMul: 2.6f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(22, new Vector2(6f, -12f), 0.24f)
                .Fx(18, 27, FxKind.TrailBlade).Fx(25, 25, FxKind.Dust).Sword().Cancel(45).CancelOnHit(41);

            // ===================== WEAPON AND A DIRECTION =====================
            // In under it like a wrestler, all of him behind the flat of the cap
            drive = new MoveDef("tetsugan.drive", "Shoulder Drive", 52)
                .Armour(0, 5).Unflinching(6, 23)
                .Hit(18, 22, Stone, 25, HitLevel.Mid, new Vector2(2.4f, 0.5f), stun: 42, hitstop: 14, shake: 0.5f, heavy: true, radius: 0.16f, postureMul: 2.1f)
                .Vector(StrikeVector.Thrust).Segment(Collar, 1f)
                .Gust(18, new Vector2(13f, 0.4f), 0.2f)
                .Fx(6, 16, FxKind.AfterImage).Fx(16, 23, FxKind.TrailBlade).Fx(5, 5, FxKind.Dust).Fx(17, 17, FxKind.Dust).Sword().Cancel(38).CancelOnHit(33);

            // No blow of its own. What ends it is Fighter.HoldBrace; run out, it is the shove as well.
            brace = new MoveDef(BraceId, "Stone Brace", BraceTotal)
                .Armour(BraceSet, BraceTotal)
                .Fx(4, 4, FxKind.Dust).Sword();
            for (int f = 1; f <= BraceTo; f++) brace.Step(f, self => self.HoldBrace(this));

            // The wrong foot forward and folded over it: the shins go, and the rest of him comes up to meet the next one
            barrel = new MoveDef("tetsugan.barrel", "Low Barrel Roll", 48)
                .Armour(6, 20)
                .Hit(17, 20, Stone, 18, HitLevel.Low, new Vector2(0.4f, 9f), stun: 36, hitstop: 12, shake: 0.36f, knockdown: true, otg: true, heavy: true, radius: 0.15f, postureMul: 1.5f)
                .Vector(StrikeVector.Low).Segment(Collar, 0.89f)
                .Gust(17, new Vector2(10f, -2f), 0.18f)
                .Fx(12, 21, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Fx(19, 19, FxKind.Dust).Sword().Cancel(35).CancelOnHit(29);

            // Off one knee, and off the deck with it
            heave = new MoveDef("tetsugan.heave", "Underhand Heave", 52)
                .Armour(0, 6).Unflinching(7, 21)
                .Hit(18, 21, Stone, 26, HitLevel.Mid, new Vector2(1.1f, 7.2f), stun: 40, hitstop: 14, shake: 0.52f, launch: true, knockdown: true, heavy: true, radius: 0.15f, postureMul: 1.9f)
                .Vector(StrikeVector.Upward).Segment(Collar, 1f)
                .Gust(18, new Vector2(5f, 11f), 0.22f)
                .Fx(15, 23, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword().JumpCancel(28).Cancel(38).CancelOnHit(33);

            // The Special: over his own head with it, and the stone comes down last and hardest
            mountain = new MoveDef(MountainId, "Mountain Fall", 58)
                .Armour(0, 2).Unflinching(3, 27)
                .Hit(22, 26, Stone, 46, HitLevel.Overhead, new Vector2(1f, 5.4f), stun: 46, hitstop: 16, shake: 0.9f, knockdown: true, launch: true, otg: true, heavy: true, radius: 0.2f, postureMul: 2.8f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 0.93f)
                .Gust(22, new Vector2(7f, -13f), 0.28f)
                .Fx(8, 19, FxKind.AfterImage).Fx(12, 27, FxKind.TrailBlade).Fx(7, 7, FxKind.Dust).Fx(23, 23, FxKind.Dust).Sword().Cancel(45).CancelOnHit(40);
            mountain.hits[0].bounce = true;
            mountain.meterCost = MountainCost;

            airDrop = new MoveDef("tetsugan.airDrop", "Two-Hand Drop", 44)
                .Hit(12, 28, Stone, 25, HitLevel.Overhead, new Vector2(1.4f, -1.6f), stun: 36, hitstop: 14, shake: 0.5f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 1.9f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(12, new Vector2(5f, -11f), 0.18f)
                .Fx(9, 28, FxKind.TrailBlade).Sword().Air();

            // ===================== THE PUNCH BUTTON: the butt, the stone after it, a stride, a knee =====================
            hack = new MoveDef("cleaver.hack", "Butt Jab", 36)
                .Hit(12, 14, Fists, 10, HitLevel.High, new Vector2(1.1f, 0f), stun: 32, hitstop: 9, shake: 0.2f, radius: 0.18f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Gust(12, new Vector2(8f, -1f), 0.14f)
                .Fx(11, 11, FxKind.Dust).Sword().Cancel(26).CancelOnHit(22);

            hack2 = new MoveDef("cleaver.hack2", "Stone After It", 45)
                .Armour(5, 18)
                .Hit(16, 18, Stone, 16, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 38, hitstop: 12, shake: 0.3f, heavy: true, radius: 0.13f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(16, new Vector2(8f, -7f), 0.18f)
                .Fx(12, 19, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword().Cancel(32).CancelOnHit(27);

            stepHack = new MoveDef("cleaver.stepHack", "Striding Knock", 48)
                .Armour(4, 20)
                .Hit(18, 20, Stone, 17, HitLevel.Mid, new Vector2(1.4f, 0.1f), stun: 37, hitstop: 12, shake: 0.3f, heavy: true, radius: 0.14f, postureMul: 1.6f)
                .Vector(StrikeVector.Mid).Segment(Collar, 0.87f)
                .Gust(18, new Vector2(11f, -2f), 0.18f)
                .Fx(5, 13, FxKind.AfterImage).Fx(14, 21, FxKind.TrailBlade).Fx(6, 6, FxKind.Dust).Sword().Cancel(34).CancelOnHit(29);

            lowHack = new MoveDef("cleaver.lowHack", "Knee Knock", 44)
                .Hit(15, 17, Stone, 13, HitLevel.Low, new Vector2(0.8f, 0.1f), stun: 34, hitstop: 11, shake: 0.24f, radius: 0.14f, postureMul: 1.3f)
                .Vector(StrikeVector.Low).Segment(Collar, 1f)
                .Gust(15, new Vector2(9f, -2.5f), 0.16f)
                .Fx(12, 18, FxKind.TrailBlade).Sword().Cancel(31).CancelOnHit(26);

            // Down + Punch over a foe on the floor: drawn as the Overhead Drop, which it is
            groundHew = new MoveDef("cleaver.hew", "Grinding Drop", 56)
                .Armour(0, 7).Unflinching(8, 27)
                .Hit(22, 26, Stone, 24, HitLevel.Mid, new Vector2(0.4f, 1f), stun: 30, hitstop: 14, shake: 0.5f, otg: true, heavy: true, radius: 0.18f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(22, new Vector2(4.5f, -10f), 0.2f)
                .Fx(18, 27, FxKind.TrailBlade).Fx(25, 25, FxKind.Dust).Sword().Cancel(44).CancelOnHit(39);

            airChop = new MoveDef("cleaver.airChop", "Falling Knock", 36)
                .Hit(10, 16, Stone, 13, HitLevel.Overhead, new Vector2(1.6f, 0.5f), stun: 28, hitstop: 10, shake: 0.26f, radius: 0.13f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(10, new Vector2(7.5f, -6f), 0.14f)
                .Fx(8, 16, FxKind.TrailBlade).Sword().Air();

            // ===================== THE KICK BUTTON =====================
            kick = new MoveDef("cleaver.kick", "Boot", 36)
                .Hit(12, 14, Leg, 9, HitLevel.Mid, new Vector2(1.2f, 0.3f), stun: 32, hitstop: 8, shake: 0.18f, radius: 0.13f, postureMul: 1.2f)
                .Vector(StrikeVector.Mid)
                .Fx(10, 15, FxKind.TrailFootN).Cancel(25).CancelOnHit(21);

            pushKick = new MoveDef("cleaver.pushKick", "Gate Kick", 40)
                .Hit(13, 15, Leg, 10, HitLevel.Mid, new Vector2(3.2f, 0.4f), stun: 36, hitstop: 10, shake: 0.28f, heavy: true, radius: 0.14f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailFootN).Fx(12, 12, FxKind.Dust).Cancel(27).CancelOnHit(23);

            lowKick = _c.lowKick.Cancel(20);
            lowKick.hits[0].otg = true;
            lowKick.hits[0].stun = 22;
            airKick = _c.airKick;

            foreach (var m in new[] { check, sweep, drop, drive, brace, barrel, heave, mountain, airDrop, hack, hack2, stepHack, lowHack, groundHew, airChop, kick, pushKick }) Pose(m);
            foreach (var m in new[] { check, sweep, drop, drive, barrel, heave, mountain, hack, hack2, stepHack, lowHack, groundHew, kick, pushKick, lowKick }) Steps(m);
            // His steps end where the stone meets the foe, or the butt, or the sole
            foreach (var m in new[] { check, sweep, drop, drive, barrel, heave, mountain, hack2, stepHack, lowHack, groundHew }) Near(m, StoneStop);
            foreach (var m in new[] { hack, kick, pushKick, lowKick }) Near(m, FistStop);

            // The ground answers, a frame or two after the blow itself: whoever it met is reeling already, whoever only stood near staggers now
            sweep.Step(19, self => self.Tremor(0.6f, 1.7f, 20, false));
            drop.Step(25, self => self.Tremor(1.4f, 2.5f, 34, true));
            drive.Step(19, self => self.Tremor(0.8f, 1.7f, 20, false));
            heave.Step(19, self => self.Tremor(0.6f, 1.7f, 20, false));
            mountain.Step(24, self => self.Tremor(1.3f, 3.2f, 38, true));
            groundHew.Step(25, self => self.Tremor(1.4f, 2f, 26, true));
            Link();
        }

        /// <summary>Foot to foot, how near his own steps take him to a foe: where the stone meets him, and the butt or the boot.</summary>
        public const float StoneStop = 1.12f, FistStop = 0.85f;

        static void Near(MoveDef m, float stop)
        {
            for (int f = 0; f < m.total; f++) m.Step(f, self => self.KeepAtAxe(stop));
        }

        /// <summary>Weapon, Punch, Kick out of a move that landed or was guarded.</summary>
        static void To(MoveDef from, MoveDef s, MoveDef p, MoveDef k) => (from.chain[Btn.S], from.chain[Btn.P], from.chain[Btn.K]) = (s, p, k);

        /// <summary>Where every press leads: the butt and the boot back to the stone, a shove to the drive that gets him back, and what lies on the floor is rolled up off it.</summary>
        void Link()
        {
            To(check, sweep, hack2, kick);
            To(sweep, drop, hack2, pushKick);
            To(drop, barrel, barrel, lowKick);
            To(drive, heave, hack2, pushKick);
            To(barrel, heave, hack2, kick);
            To(heave, drop, hack2, pushKick);
            To(mountain, barrel, hack2, lowKick);

            To(hack, sweep, hack2, kick);
            To(hack2, drop, sweep, pushKick);
            To(stepHack, sweep, hack2, kick);
            To(lowHack, heave, hack2, pushKick);
            To(groundHew, barrel, barrel, lowKick);

            To(kick, sweep, hack2, pushKick);
            To(lowKick, heave, lowHack, kick);
            if (_c.arts is not { } arts) { To(pushKick, drive, stepHack, lowKick); To(Shove, drive, stepHack, pushKick); return; }
            To(pushKick, drive, stepHack, arts.turningKick);
            To(Shove, drive, stepHack, arts.turningKick);
            To(arts.turningKick.Cancel(20), drive, stepHack, lowKick);
            arts.turningKick.hits[0].kb = new Vector2(4.2f, 2.8f);         // no further than the drive reaches
            To(arts.compassHeel.Cancel(23), drop, hack, arts.returningHeel);
            To(arts.returningHeel.Cancel(23), drive, stepHack, lowKick);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b switch { Btn.S => airDrop, Btn.P => airChop, Btn.K => airKick, _ => null };
            if (b != Btn.S && b != Btn.X && _c.arts?.Select(b, fwd, dy, false, self) is { } art) return art;
            bool dash = self != null && self.IsForwardDash;
            var foe = self != null ? self.opponent : null;
            float away = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.X: return mountain;
                case Btn.S:
                    if (dy > 0) return heave;
                    if (dy < 0) return barrel;
                    return fwd < 0 ? brace : fwd > 0 || dash ? drive : check;
                case Btn.P:
                    if (dy < 0) return away < 1.9f && foe.state == FState.Down ? groundHew : lowHack;
                    if (fwd > 0 && away < 0.85f && foe.CanBeThrown) return throwGrab;
                    return dash ? drive : fwd > 0 ? stepHack : hack;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    return fwd > 0 ? pushKick : kick;
                default: return null;
            }
        }

        public override MoveDef Ability(string abilityId) => null;
        public override MoveDef BareHanded(MoveDef m) => _c.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    check, sweep, drop, drive, brace, Shove, barrel, heave, mountain, airDrop,
                    hack, hack2, stepHack, lowHack, groundHew, kick, pushKick, lowKick, airChop, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_c.arts != null) foreach (var m in _c.arts.All) yield return m;
            }
        }
    }
}
