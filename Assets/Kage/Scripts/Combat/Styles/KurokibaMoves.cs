using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-moves/kurokiba.md): an executioner who comes and gets you, slowly. Every ground press is this weapon's own, and the head
    /// of the axe is always the last thing of him to move and the last to stop.
    /// <list type="bullet">
    /// <item><b>The string</b>: Short Chop, Poll Strike, Diagonal Hew. The edge down, the blunt poll up, the edge down again, and a step under each of them: every blow begins on the feet
    /// the last one ended on.</item>
    /// <item><b>The hook</b> (<see cref="hook"/>, Forward + Weapon): two windows, and a pause between them in which it has bitten and he sets his heels. On the way out the
    /// head chops, as far ahead as he can throw it. On the way home the inside of the beard drags whoever it met, standing or running, to arm's length (<see cref="HookPull"/>, set in <see cref="KurokibaStyle"/>). One too heavy to come, or armoured, brings Kage to
    /// him instead, with <see cref="Haul"/> (<c>Fighter.FollowHook</c>). Landed, it lets any press cut in from <see cref="HookOpens"/>, and Weapon
    /// out of either is <see cref="cleave"/>, the Execution.</item>
    /// <item><b>The Special</b> (<see cref="drop"/>): off both feet and down on him, from wherever the axe can be thrown.</item>
    /// <item><b>His distance</b> (<c>Fighter.KeepAtAxe</c>): his steps end where the head of the axe meets the foe, not in the foe's chest.</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses are in KurokibaMoves.Poses.cs: they put the axe where the drawings have it (Tools/kage_combat/characters/kage_kurokiba.py), and the
    /// travel is the drawings' own steps.
    /// </summary>
    public sealed partial class KurokibaMoves : StyledMoves
    {
        /// <summary>Metres from the lead hand to the front of the edge.</summary>
        public const float BladeLength = 0.85f;
        /// <summary>Where on that line the parts of the axe lie: the head from the socket out, the inside of the beard, and the poll with the haft under it, which comes up between the two of them. Socket: from here on what strikes is still the axe.</summary>
        const float Head = 0.42f, BeardFrom = 0.3f, BeardTo = 0.49f, PollFrom = 0f, PollTo = 0.86f, Socket = 0.2f;

        public const string HookId = "kurokiba.hook", HaulId = "kurokiba.haul", HewId = "kurokiba.hew", CleaveId = "kurokiba.cleave", DropId = "kurokiba.drop";
        /// <summary>The window of the hook that pulls: the second one, on the way home.</summary>
        public const int HookWindow = 1;
        /// <summary>The way home, and the frame from which a press may follow a hook that landed.</summary>
        public const int HookBack = 28, HookBackEnd = 34, HookOpens = 36;
        /// <summary>How far a foe is dragged at most, metres and frames, and the distance at which it stops: arm's length, where every next blow reaches him.</summary>
        public const float PullMetres = 1.2f, PullStop = 0.92f;
        /// <summary>Metres ahead of his feet at which the inside of the beard bites.</summary>
        public const float BeardReach = 1.12f;
        public const int PullFrames = 8;
        /// <summary>The distances, foot to foot, between which the edge of the hook meets a foe: the sign on the axe shows it (KurokibaFx).</summary>
        public const float HookNear = 0.9f, HookFar = 2.35f;
        /// <summary>A foe that a blow moves less than this share as far as it moves Kage does not come (Garan, Raikon, the Ironclad, the Husk): Kage goes to him.</summary>
        public const float MovedAtLeast = 0.6f;
        /// <summary>Until this frame the Step In is held to arm's length from the foe, and from this one any press may follow it.</summary>
        public const int HaulSteps = 20, HaulOpens = 20;
        public const int DropCost = 25;

        /// <summary>The blows that no edge lands: the poll's and the haft's.</summary>
        internal static bool Blunt(string moveId) => moveId is "kurokiba.poll" or "cleaver.hack2" or "kurokiba.check" or HaulId;

        public readonly MoveDef chop, poll, hew, hook, cleave, check, reap, rise, wedge, drop;
        /// <summary>The punch button, the haft choked up in one hand, and the boots. The ids are the family's: the moves are this weapon's.</summary>
        public readonly MoveDef hack, hack2, stepHack, lowHack, groundHew, airChop, kick, pushKick, lowKick, airKick;

        // Before Haul: static fields are set in the order they are written, and it is built with them
        static readonly HitPoint[] Axe = { HitPoint.Blade };
        static readonly HitPoint[] Haft = { HitPoint.FistF, HitPoint.Fist };
        static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        /// <summary>The Step In: the hook holds somebody who will not come, so Kage hauls himself to him and gives him the haft.</summary>
        public static readonly MoveDef Haul = BuildHaul();

        // His own copy of the family's set: what he does with every weapon (KageArts), and the body moves.
        readonly CleaverMoves _c;

        static MoveDef BuildHaul()
        {
            var m = new MoveDef(HaulId, "Step In", 42)
                .Hit(12, 15, Haft, 12, HitLevel.Mid, new Vector2(0.4f, 0.2f), stun: 42, hitstop: 12, shake: 0.36f, heavy: true, radius: 0.48f, postureMul: 2.2f)        // he has him on the hook, at arm's length: it cannot miss
                .Vector(StrikeVector.Thrust)
                .Unflinching(20)
                .Gust(12, new Vector2(9f, 1.2f), 0.14f)
                .Fx(3, 3, FxKind.Dust).Fx(11, 11, FxKind.Dust).Sword().Cancel(HaulOpens);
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

            // ===================== THE STRING (Weapon) =====================
            // Over his head with both hands, and the rear foot comes through under it
            chop = new MoveDef("kurokiba.chop", "Short Chop", 44)
                .Armour(6, 17)
                .Hit(15, 17, Axe, 15, HitLevel.Mid, new Vector2(0.9f, 0.1f), stun: 34, hitstop: 11, shake: 0.26f, heavy: true, radius: 0.13f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(15, new Vector2(8f, -5f), 0.18f)
                .Fx(12, 18, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(31).CancelOnHit(27);

            // Ripped back up from where the chop ended, the blunt side first
            poll = new MoveDef("kurokiba.poll", "Poll Strike", 46)
                .Armour(6, 18)
                .Hit(16, 18, Axe, 17, HitLevel.Mid, new Vector2(1.5f, 0.4f), stun: 40, hitstop: 12, shake: 0.34f, heavy: true, radius: 0.15f, postureMul: 2f)
                .Vector(StrikeVector.Upward).Segment(PollFrom, PollTo)
                .Gust(16, new Vector2(5f, 7f), 0.18f)
                .Fx(13, 19, FxKind.TrailBlade).Sword().Cancel(33).CancelOnHit(28);

            // The knee up, the axe down his back, and the foot and the edge come down together
            hew = new MoveDef(HewId, "Diagonal Hew", 56)
                .Armour(0, 7).Unflinching(8, 26)
                .Hit(21, 25, Axe, 36, HitLevel.Mid, new Vector2(1.8f, -2.6f), stun: 40, hitstop: 15, shake: 0.62f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 2.3f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(21, new Vector2(8f, -10f), 0.22f)
                .Fx(17, 26, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Fx(23, 23, FxKind.Shockwave).Sword().Cancel(44).CancelOnHit(39);

            // ===================== WEAPON AND A DIRECTION =====================
            // Out: the head, thrown at whoever stands there. Home: the inside of the beard, and he goes back on his heels with it.
            hook = new MoveDef(HookId, "Overreaching Hook", 56)
                .Armour(4, 20)
                .Hit(18, 20, Axe, 11, HitLevel.Mid, new Vector2(0.05f, 0f), stun: 36, hitstop: 11, shake: 0.28f, heavy: true, radius: 0.13f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(0.01f, 1f)      // his hand too (from 0 the first point is 18 cm out): a foe doubled over by a boot is nearer than the head of the axe
                .Hit(HookBack, HookBackEnd, Axe, 14, HitLevel.Mid, new Vector2(0.2f, 0.1f), stun: 46, hitstop: 12, shake: 0.42f, heavy: true, radius: 0.2f, postureMul: 1.9f)
                .Vector(StrikeVector.Mid).Segment(BeardFrom, BeardTo)
                .Gust(18, new Vector2(10f, -4f), 0.18f).Gust(HookBack + 1, new Vector2(-12f, 1f), 0.2f)
                .Fx(15, HookBackEnd + 1, FxKind.TrailBlade).Fx(18, 18, FxKind.Dust).Fx(HookBack - 2, HookBack - 2, FxKind.Dust).Fx(HookBack + 1, HookBack + 1, FxKind.Dust).Sword();
            for (int f = HookBack; f <= HookBackEnd; f++) hook.Step(f, self => self.BringAlong(hook.hits[0]));
            for (int f = HookBack + 1; f <= HookBackEnd + PullFrames; f++) hook.Step(f, self => self.FollowHook(hook.hits[HookWindow], Haul));
            hook.Step(HookBackEnd + 1, self => self.HookCameHome());

            // Out of the hook, and out of the Step In: as high as he can get it, and straight down through whoever it has brought him
            cleave = new MoveDef(CleaveId, "Execution", 56)
                .Armour(0, 4).Unflinching(5, 25)
                .Hit(20, 24, Axe, 44, HitLevel.Overhead, new Vector2(1f, -3.4f), stun: 44, hitstop: 15, shake: 0.74f, knockdown: true, heavy: true, radius: 0.15f, postureMul: 2.8f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(20, new Vector2(7f, -13f), 0.26f)
                .Fx(16, 25, FxKind.TrailBlade).Fx(21, 21, FxKind.Dust).Fx(22, 22, FxKind.Shockwave).Sword().Cancel(44).CancelOnHit(39);

            check = new MoveDef("kurokiba.check", "Haft Check", 38)
                .Armour(3, 15)
                .Hit(12, 15, Haft, 9, HitLevel.Mid, new Vector2(3.2f, 0.3f), stun: 34, hitstop: 11, shake: 0.28f, heavy: true, radius: 0.18f, postureMul: 1.8f)
                .Vector(StrikeVector.Thrust)
                .Gust(12, new Vector2(9f, 0.4f), 0.14f)
                .Fx(12, 12, FxKind.Dust).Sword().Cancel(28).CancelOnHit(24);

            // Once right round, folded over it. Whoever lies there is picked up by it, whoever stands loses his feet.
            reap = new MoveDef("kurokiba.reap", "Ankle Reap", 48)
                .Hit(17, 20, Axe, 16, HitLevel.Low, new Vector2(0.3f, 9f), stun: 36, hitstop: 12, shake: 0.32f, knockdown: true, otg: true, heavy: true, radius: 0.15f, postureMul: 1.4f)
                .Vector(StrikeVector.Low).Segment(Socket, 1f)
                .Gust(17, new Vector2(9f, -2f), 0.18f)
                .Fx(13, 21, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword().Cancel(34).CancelOnHit(29);

            rise = new MoveDef("kurokiba.rise", "Rising Edge", 50)
                .Armour(0, 6).Unflinching(7, 21)
                .Hit(17, 21, Axe, 24, HitLevel.Mid, new Vector2(1.1f, 7f), stun: 38, hitstop: 14, shake: 0.5f, launch: true, knockdown: true, heavy: true, radius: 0.15f, postureMul: 1.9f)
                .Vector(StrikeVector.Upward).Segment(Socket, 1f)
                .Gust(17, new Vector2(5f, 10f), 0.22f)
                .Fx(14, 23, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword().JumpCancel(28).Cancel(37).CancelOnHit(32);

            // The Special: off both feet with it, and all of him comes down behind the edge
            drop = new MoveDef(DropId, "Executioner's Drop", 56)
                .Armour(0, 5).Unflinching(6, 27)
                .Hit(22, 26, Axe, 46, HitLevel.Overhead, new Vector2(1.2f, 5.2f), stun: 44, hitstop: 15, shake: 0.8f, knockdown: true, launch: true, otg: true, heavy: true, radius: 0.18f, postureMul: 2.7f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 0.76f)
                .Gust(22, new Vector2(7f, -12f), 0.26f)
                .Fx(8, 18, FxKind.AfterImage).Fx(18, 27, FxKind.TrailBlade).Fx(7, 7, FxKind.Dust).Fx(25, 25, FxKind.Shockwave).Fx(25, 25, FxKind.Dust).Sword().Cancel(44).CancelOnHit(39);
            drop.hits[0].bounce = true;
            drop.meterCost = DropCost;

            wedge = new MoveDef("kurokiba.wedge", "Falling Wedge", 44)
                .Hit(12, 28, Axe, 24, HitLevel.Overhead, new Vector2(1.4f, -1.6f), stun: 34, hitstop: 14, shake: 0.48f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 1.9f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(12, new Vector2(5f, -10f), 0.18f)
                .Fx(10, 28, FxKind.TrailBlade).Sword().Air();

            // ===================== THE PUNCH BUTTON: the haft choked up, one hand =====================
            hack = new MoveDef("cleaver.hack", "Short Hack", 36)
                .Hit(12, 14, Axe, 11, HitLevel.High, new Vector2(1.5f, -0.1f), stun: 32, hitstop: 8, shake: 0.18f, radius: 0.13f, postureMul: 1.2f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(12, new Vector2(9f, -5f), 0.15f)
                .Fx(10, 15, FxKind.TrailBlade).Fx(10, 10, FxKind.Dust).Sword().Cancel(26).CancelOnHit(22);

            hack2 = new MoveDef("cleaver.hack2", "Poll Return", 40)
                .Hit(14, 16, Axe, 13, HitLevel.Mid, new Vector2(1.5f, 0.3f), stun: 38, hitstop: 10, shake: 0.24f, radius: 0.19f, postureMul: 1.6f)
                .Vector(StrikeVector.Upward).Segment(PollFrom, 0.62f)
                .Gust(14, new Vector2(8f, 4f), 0.15f)
                .Fx(11, 17, FxKind.TrailBlade).Sword().Cancel(29).CancelOnHit(25);

            stepHack = new MoveDef("cleaver.stepHack", "Striding Hack", 46)
                .Armour(4, 19)
                .Hit(17, 19, Axe, 16, HitLevel.Mid, new Vector2(1.3f, 0f), stun: 36, hitstop: 11, shake: 0.28f, heavy: true, radius: 0.14f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(17, new Vector2(10f, -4f), 0.18f)
                .Fx(4, 12, FxKind.AfterImage).Fx(14, 20, FxKind.TrailBlade).Fx(5, 5, FxKind.Dust).Sword().Cancel(33).CancelOnHit(28);

            lowHack = new MoveDef("cleaver.lowHack", "Knee Hack", 40)
                .Hit(13, 15, Axe, 12, HitLevel.Low, new Vector2(0.8f, 0.1f), stun: 34, hitstop: 10, shake: 0.2f, radius: 0.13f, postureMul: 1.2f)
                .Vector(StrikeVector.Low).Segment(Socket, 1f)
                .Gust(13, new Vector2(9f, -2.5f), 0.15f)
                .Fx(10, 16, FxKind.TrailBlade).Sword().Cancel(28).CancelOnHit(24);

            // Down + Punch over a foe on the floor: drawn as the Diagonal Hew, which it is
            groundHew = new MoveDef("cleaver.hew", "Crushing Hew", 54)
                .Armour(4, 26)
                .Hit(21, 25, Axe, 22, HitLevel.Mid, new Vector2(0.4f, 1f), stun: 28, hitstop: 13, shake: 0.44f, otg: true, heavy: true, radius: 0.16f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(21, new Vector2(4.5f, -9.5f), 0.2f)
                .Fx(17, 26, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword().Cancel(43).CancelOnHit(38);

            airChop = new MoveDef("cleaver.airChop", "Diving Chop", 36)
                .Hit(10, 16, Axe, 13, HitLevel.Overhead, new Vector2(1.6f, 0.5f), stun: 28, hitstop: 9, shake: 0.2f, radius: 0.13f)
                .Vector(StrikeVector.HighOverhead).Segment(Socket, 1f)
                .Gust(10, new Vector2(7.5f, -5f), 0.14f)
                .Fx(8, 16, FxKind.TrailBlade).Sword().Air();

            // ===================== THE KICK BUTTON =====================
            kick = new MoveDef("cleaver.kick", "Boot", 35)
                .Hit(12, 14, Leg, 9, HitLevel.Mid, new Vector2(1.2f, 0.3f), stun: 32, hitstop: 8, shake: 0.16f, radius: 0.13f, postureMul: 1.1f)
                .Vector(StrikeVector.Mid)
                .Fx(10, 15, FxKind.TrailFootN).Cancel(25).CancelOnHit(21);

            pushKick = new MoveDef("cleaver.pushKick", "Shove Kick", 40)
                .Hit(13, 15, Leg, 10, HitLevel.Mid, new Vector2(3.4f, 0.4f), stun: 38, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.14f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailFootN).Fx(12, 12, FxKind.Dust).Cancel(27).CancelOnHit(23);

            lowKick = _c.lowKick.Cancel(20);
            lowKick.hits[0].otg = true;
            lowKick.hits[0].stun = 22;
            airKick = _c.airKick;

            foreach (var m in new[] { chop, poll, hew, hook, cleave, check, reap, rise, drop, wedge, hack, stepHack, hack2, lowHack, groundHew, airChop, kick, pushKick }) Pose(m);
            TakeSteps();
            // The boots close in until the foot is on him, the axe until its head is
            foreach (var m in new[] { chop, poll, hew, hook, cleave, check, reap, rise, drop, hack, hack2, stepHack, lowHack, groundHew })
                for (int f = 0; f < m.total; f++) m.Step(f, self => self.KeepAtAxe(AxeStop));
            foreach (var m in new[] { kick, pushKick, lowKick })
                for (int f = 0; f < m.total; f++) m.Step(f, self => self.KeepAtAxe(BootStop));
            Link();
        }

        /// <summary>Foot to foot, how near his own steps take him to a foe: where the head of the axe meets him, and the boot.</summary>
        public const float AxeStop = 1.0f, BootStop = 0.85f;

        /// <summary>Weapon, Punch, Kick out of a move that landed or was guarded.</summary>
        static void To(MoveDef from, MoveDef s, MoveDef p, MoveDef k) => (from.chain[Btn.S], from.chain[Btn.P], from.chain[Btn.K]) = (s, p, k);

        /// <summary>
        /// Where every press leads. The boot leads back to the axe and the axe to the boot, a shove leads to the hook that gets him back, and what lies on the floor is picked up by the reap.
        /// </summary>
        void Link()
        {
            To(chop, poll, hack2, kick);
            To(poll, hew, check, pushKick);
            To(hew, reap, reap, lowKick);
            To(cleave, reap, reap, lowKick);
            To(check, hook, hack, pushKick);
            To(reap, rise, hack, kick);
            To(rise, hew, hack2, pushKick);
            To(drop, poll, hack, kick);
            To(Haul, cleave, hack, kick);

            To(hack, poll, hack2, kick);
            To(stepHack, poll, hack2, kick);
            To(hack2, hew, hew, pushKick);
            To(lowHack, rise, hack2, pushKick);
            To(groundHew, reap, reap, lowKick);

            To(kick, poll, hack2, pushKick);
            To(lowKick, rise, lowHack, kick);
            if (_c.arts is not { } arts) { To(pushKick, hook, stepHack, lowKick); return; }
            To(pushKick, hook, stepHack, arts.turningKick);
            To(arts.turningKick.Cancel(20), hook, stepHack, lowKick);
            arts.turningKick.hits[0].kb = new Vector2(4.2f, 2.8f);         // no further than the hook reaches
            To(arts.compassHeel.Cancel(23), hew, hack, arts.returningHeel);
            To(arts.returningHeel.Cancel(23), hook, stepHack, lowKick);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b switch { Btn.S => wedge, Btn.P => airChop, Btn.K => airKick, _ => null };
            if (b != Btn.S && b != Btn.X && _c.arts?.Select(b, fwd, dy, false, self) is { } art) return art;
            bool dash = self != null && self.IsForwardDash;
            var foe = self != null ? self.opponent : null;
            float away = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.X: return drop;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return reap;
                    return fwd < 0 ? check : fwd > 0 || dash ? hook : chop;
                case Btn.P:
                    if (dy < 0) return away < 1.9f && foe.state == FState.Down ? groundHew : lowHack;
                    if (fwd > 0 && away < 0.85f && foe.CanBeThrown) return throwGrab;
                    return dash ? hook : fwd > 0 ? stepHack : hack;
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
                    chop, poll, hew, hook, Haul, cleave, check, reap, rise, drop, wedge,
                    hack, hack2, stepHack, lowHack, groundHew, kick, pushKick, lowKick, airChop, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_c.arts != null) foreach (var m in _c.arts.All) yield return m;
            }
        }
    }
}
