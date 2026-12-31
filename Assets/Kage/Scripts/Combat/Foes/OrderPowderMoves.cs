using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Three ways to be rid of a keg, a ram with the whole load, a boot, and one string of the fists. The kegs are the arena's (<see cref="ArenaThings"/>): each comes off the
    /// rack, is lit at the match in his teeth and leaves his hands on the frames of the drawings (docs/act3-sprite-moves/order_powder.md). A blow of Kage's before that,
    /// and it lies burning at the bearer's own feet.
    /// </summary>
    public sealed class OrderPowderMoves : FoeMoves
    {
        public const string Lob = "powder.lob", Roll = "powder.roll", Leave = "powder.leave", Ram = "powder.ram", Kick = "powder.kick", Inside = "powder.inside", Alight = "powder.alight";

        /// <summary>Where the middle of a keg's base is as it leaves his hands: metres ahead of his feet and over them.</summary>
        internal static readonly Vector2 FromLob = new(.345f, 1.73f), FromRoll = new(.63f, .03f), FromLeave = new(.59f, .01f);
        /// <summary>Frames from the light to the burst, should it fall from his hands before he is rid of it.</summary>
        internal const int Short = 70;

        readonly MoveDef lob, bowl, leave, ram, kick, inside, alight;
        static readonly HitPoint[] Load = { HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] Right = { HitPoint.Fist };
        static readonly HitPoint[] Left = { HitPoint.FistF };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose Stands() => new Pose().Hip(0, -.12f, -3).Chest(-8).Head(6).Feet(.38f, -.38f).HandN(.42f, 1.08f).HandF(.54f, .94f);
        /// <summary>His body over planted feet: hips at (x, y), chest bent by <paramref name="chest"/> (minus is forward), and his fists.</summary>
        static Pose At(float x, float y, float chest, float nearX, float nearY, float farX, float farY) =>
            new Pose().Hip(x, y, chest * .4f).Chest(chest).Head(-chest * .5f).Feet(.38f, -.38f).HandN(nearX, nearY).HandF(farX, farY);
        /// <summary>Off the floor behind the load.</summary>
        static Pose Flung(float x) => new Pose().Hip(x, -.08f, -22).Chest(-34).Head(30).LegN(-14, -62).LegF(-46, -48).HandN(1f, .98f).HandF(.96f, 1.02f);

        /// <summary>What an onlooker takes a keg for: something flies, so a mind reads it as a throw and the turns of a group fight count it as a blow. What flies is the keg.</summary>
        static readonly ProjectileDef Sign = new() { id = "powder.keg", hit = new HitWindow { level = HitLevel.Mid } };

        public OrderPowderMoves(MoveSet family) : base(family)
        {
            lob = Keg(new MoveDef(Lob, "High Keg", 84), brings: 20, lights: 34, leaves: 46)
                .Key(10, At(-.06f, -.12f, 6, -.05f, 1.6f, .1f, 1.62f)).Key(20, At(-.06f, -.14f, 8, -.2f, 1.62f, -.08f, 1.68f))
                .Key(31, At(-.04f, -.12f, 0, .46f, .82f, .56f, .8f)).Key(40, At(-.08f, -.32f, -18, .44f, .5f, .54f, .5f))
                .Key(46, At(0, 0, 10, .3f, 1.78f, .44f, 1.78f), Ease.InCubic).Key(56, At(0, 0, 8, .32f, 1.68f, .48f, 1.64f)).Key(84, Stands(), Ease.InOutQuad);

            bowl = Keg(new MoveDef(Roll, "Rolling Keg", 70), brings: 14, lights: 24, leaves: 36)
                .Key(7, At(-.06f, -.12f, 6, -.05f, 1.6f, .1f, 1.62f)).Key(14, At(-.05f, -.14f, 8, -.2f, 1.62f, -.08f, 1.68f))
                .Key(22, At(-.04f, -.12f, 0, .46f, .82f, .56f, .8f)).Key(31, At(-.12f, -.3f, -24, -.12f, .52f, .42f, .6f))
                .Key(36, At(.12f, -.36f, -34, .66f, .32f, .4f, .68f), Ease.InCubic).Key(42, At(.14f, -.36f, -30, .7f, .5f, .32f, .8f)).Key(70, Stands(), Ease.InOutQuad);

            // He hops while both boots are drawn off the floor, and lands outside its reach.
            leave = Keg(new MoveDef(Leave, "Mind the Step", 64), brings: 10, lights: 18, leaves: 24)
                .Key(5, At(-.06f, -.12f, 6, -.05f, 1.6f, .1f, 1.62f)).Key(10, At(-.03f, -.14f, 8, -.2f, 1.62f, -.08f, 1.68f))
                .Key(16, At(-.02f, -.12f, 0, .46f, .82f, .56f, .8f)).Key(24, At(-.08f, -.42f, -26, .4f, .3f, .7f, .3f), Ease.InCubic)
                .Key(30, At(-.06f, -.1f, -4, .5f, .86f, .7f, .82f)).Key(44, At(-.08f, -.24f, -8, .5f, 1f, .66f, .94f)).Key(64, Stands(), Ease.InOutQuad)
                .Travel(29, 43, -1.5f).Cue(28, OrderPowderLook.Heave).Cue(44, OrderPowderLook.Lands);

            // He is off the floor from 25 to 40, and moves then alone. Afterwards he is bent double under it, the load before him: the time to strike it.
            ram = new MoveDef(Ram, "Rack First", 82).Move(0, 1, 0f)
                .Key(12, At(-.12f, -.24f, -26, .42f, .7f, .56f, .64f)).Key(22, At(-.26f, -.34f, -32, .3f, .6f, .46f, .56f))
                .Key(26, Flung(.02f)).Key(30, Flung(.2f), Ease.InCubic).Key(39, Flung(.24f), Ease.Linear)
                .Key(43, At(0, -.38f, -40, .7f, .5f, .8f, .48f)).Key(58, At(-.04f, -.34f, -32, .5f, .6f, .66f, .52f)).Key(82, Stands(), Ease.InOutQuad)
                .Travel(25, 39, 1.55f)
                .Hit(30, 39, Load, 8, HitLevel.Mid, new Vector2(5f, 1.4f), stun: 26, hitstop: 9, shake: .3f, knockdown: true, heavy: true, radius: .17f, postureMul: 1.8f)
                .Vector(StrikeVector.Thrust)
                .Fx(12, 12, FxKind.Glint).Fx(27, 41, FxKind.TrailBlade).Cue(24, OrderPowderLook.Heave).Cue(41, OrderPowderLook.Lands);

            kick = new MoveDef(Kick, "Off My Load", 46).Move(0, 1, 0f)
                .Key(8, At(.14f, -.08f, 4, .3f, 1.1f, .5f, 1.1f).LegN(84, -104, 8)).Key(12, At(.2f, -.02f, 10, .2f, 1.1f, .5f, 1.12f).LegN(96, -92, 8))
                .Key(16, Booted(1.02f, .82f), Ease.InCubic).Key(21, Booted(1f, .8f), Ease.Linear)
                .Key(29, At(.16f, -.06f, 2, .3f, 1.08f, .5f, 1.04f).LegN(60, -80, 0)).Key(46, Stands(), Ease.InOutQuad)
                .Hit(16, 21, Boot, 7, HitLevel.Mid, new Vector2(5.2f, .5f), stun: 22, hitstop: 7, shake: .16f, radius: .12f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust).Fx(6, 6, FxKind.Glint).Fx(14, 22, FxKind.TrailBlade);

            inside = new MoveDef(Inside, "Heavy Hands", 92).Move(0, 1, 0f)
                .Key(12, At(-.1f, -.14f, 4, -.14f, 1.06f, .4f, .98f))
                .Key(18, At(.18f, -.15f, -14, .76f, 1.14f, .36f, 1f), Ease.InCubic).Key(20, At(.18f, -.15f, -14, .8f, 1.13f, .34f, .98f), Ease.Linear).Key(23, At(.17f, -.16f, -14, .76f, 1.04f, .32f, .9f), Ease.Linear)
                .Key(32, At(.12f, -.24f, -18, .36f, 1f, .3f, .5f))
                .Key(38, At(.16f, -.1f, 0, .34f, 1.04f, .68f, 1.12f), Ease.InCubic).Key(40, At(.16f, -.1f, 2, .3f, 1.1f, .66f, 1.32f), Ease.Linear).Key(43, At(.15f, -.1f, 4, .26f, 1.2f, .56f, 1.46f), Ease.Linear)
                .Key(56, At(0, -.02f, 10, .06f, 1.72f, .2f, 1.74f)).Key(58, At(0, -.02f, 10, .06f, 1.72f, .2f, 1.74f))
                .Key(62, At(.16f, -.16f, -24, .84f, 1.12f, .9f, 1.14f), Ease.InCubic).Key(64, At(.16f, -.22f, -34, .86f, .86f, .92f, .86f), Ease.Linear).Key(67, At(.15f, -.28f, -38, .8f, .6f, .86f, .6f), Ease.Linear)
                .Key(76, At(.1f, -.24f, -28, .62f, .72f, .74f, .7f)).Key(92, Stands(), Ease.InOutQuad)
                .Hit(18, 23, Right, 4, HitLevel.Mid, new Vector2(.5f, 0), stun: 13, hitstop: 5, shake: .08f, radius: .11f).Vector(StrikeVector.Mid)
                .Hit(38, 43, Left, 4, HitLevel.Mid, new Vector2(.5f, .1f), stun: 15, hitstop: 5, shake: .1f, radius: .11f).Vector(StrikeVector.Upward)
                .Hit(62, 67, Load, 7, HitLevel.Overhead, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .22f, heavy: true, radius: .12f, postureMul: 1.3f).Vector(StrikeVector.HighOverhead)
                .Fx(6, 6, FxKind.Glint).Fx(48, 48, FxKind.Glint)
                .Fx(16, 24, FxKind.TrailBlade).Fx(36, 44, FxKind.TrailBlade).Fx(60, 68, FxKind.TrailBlade);

            // The rack burns. No blow is in it: what comes is the burst (ArenaThings.Powder.cs).
            alight = new MoveDef(Alight, "Alight", ArenaThings.RackFuse).Move(0, 1, 0f)
                .Key(16, At(-.06f, -.08f, 10, -.22f, 1.5f, .4f, 1.4f)).Key(34, At(-.06f, -.14f, -6, .4f, 1.02f, .5f, 1.2f)).Key(50, At(-.05f, -.06f, 12, -.2f, 1.54f, .6f, 1.24f))
                .Key(66, At(.02f, -.14f, -10, .4f, 1f, .44f, 1.24f)).Key(88, At(-.08f, -.32f, -22, .28f, 1.24f, .48f, 1.28f)).Key(ArenaThings.RackFuse, At(-.08f, -.34f, -22, .28f, 1.22f, .48f, 1.26f));
        }

        static Pose Booted(float x, float y) => new Pose().Hip(.24f, -.02f, 12).Chest(12).Head(-10).FootN(x, y, 50).FootF(.38f, .13f).HandN(.14f, 1.1f).HandF(.52f, 1.14f);

        static MoveDef Keg(MoveDef m, int brings, int lights, int leaves)
        {
            (m.projectileFrame, m.projectile) = (leaves, Sign);
            return m.Move(0, 1, 0f).Step(brings, f => f.ctx?.Things?.Bring(f, Rules.RoadThing.Keg)).Step(lights, f => f.ctx?.Things?.LightsHis(f));
        }

        /// <summary>One of the three that are done with a keg: it stays in his hands through them.</summary>
        internal static bool Throws(MoveDef m) => m != null && m.projectile == Sign;

        /// <summary>He has begun with a keg, and it does not burn yet: it counts with those that do.</summary>
        internal static bool WillLight(Fighter f) => f.state == FState.Attack && Throws(f.move) && f.Thing is not { Burns: true } && f.moveFrame < f.move.projectileFrame;

        /// <summary>He is bent double and the load points ahead: then it is the first thing a blow from the front meets.</summary>
        internal static bool LoadAhead(Fighter f) => f.state == FState.Attack && f.move?.id == Ram && f.MoveTime is > 14f and < 66f;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S or Btn.P => ram,
            Btn.K => kick,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { ram, kick };
        public override MoveDef Ability(string id) => CloseString.Find(id, lob, bowl, leave, kick, inside, alight);
        /// <summary>Whoever fights with his fists can use no move that shoots (<see cref="Fighter.Armed"/>). A keg is not shot: he throws it with those hands.</summary>
        public override MoveDef BareHanded(MoveDef m) => Throws(m) ? m : base.BareHanded(m);

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("rack first", new AiTuning.PatternBand(4, 2.5f, 170) { near = 1.1f }, new PatternStep(Btn.S)),
            new AttackPattern("off my load", new AiTuning.PatternBand(5, 1.25f, 90), new PatternStep(Btn.K)),
        };
    }
}
