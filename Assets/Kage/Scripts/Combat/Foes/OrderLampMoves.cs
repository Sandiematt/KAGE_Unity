using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Two casts, a ring when crowded, one long round of the lamp, and the iron foot of the pole. In every one of them the lamp flares before it strikes (<see cref="OrderLampLook.Flare"/>).
    /// What burns on the floor is <see cref="LampFires"/>'. The pole is one length to either end, so Blade is its foot in the blows that strike with that one. Frames, poses and reach are those of
    /// the drawings (docs/act3-sprite-moves/order_lamp.md).
    /// </summary>
    public sealed class OrderLampMoves : FoeMoves
    {
        public const string Tongue = "lamp.tongue", Lob = "lamp.lob", Ring = "lamp.ring", Sweep = "lamp.sweep", Inside = "lamp.inside", Butt = "lamp.butt";

        /// <summary>The frame the marks of the tongue lie down on, the one the lamp touches the floor on, and the one the ember leaves it on.</summary>
        internal const int Marks = 12, Touches = 40, Leaves = 43;
        /// <summary>Where the ember leaves the lamp from: metres ahead of the feet and over them.</summary>
        internal static readonly Vector2 FromLamp = new(.47f, 3.2f);

        readonly MoveDef tongue, lob, ring, sweep, inside, butt;
        static readonly HitPoint[] Lamp = { HitPoint.Blade };
        static readonly HitPoint[] Foot = { HitPoint.Blade };

        static Pose Stands() => new Pose().Hip(0, -.04f, -2).Chest(-5).Head(4).Feet(.22f, -.24f).HandF(.5f, 1f).Blade(91).Grip();
        /// <summary>The body over planted feet, and the pole: the upper fist at (x, y), and which way the end that strikes points from there.</summary>
        static Pose At(float hip, float drop, float chest, float x, float y, float aim) =>
            new Pose().Hip(hip, drop, chest * .4f).Chest(chest).Head(-chest * .5f).Feet(.3f, -.24f).HandF(x, y).Blade(aim).Grip();

        /// <summary>
        /// What an onlooker takes a cast for: something flies, so a mind reads it as a throw and the turns of a group fight count it as a blow. The fire itself is laid by
        /// <see cref="LampFires.Cast"/>.
        /// </summary>
        static readonly ProjectileDef Sign = new() { id = "lamp.sign", hit = new HitWindow { level = HitLevel.Mid } };

        /// <summary>The fire that bursts off the floor all round, for whoever the foot of the pole has not met.</summary>
        static readonly HazardDef Round = new()
        {
            id = "lamp.ring.fire", telegraphFrames = 16, withMove = true, endsWithMove = true, strikeFrames = 4, size = new Vector2(3.3f, 1.1f), strikeCue = OrderLampLook.Burst,
            hit = new HitWindow { dmg = 5, level = HitLevel.Mid, kb = new Vector2(PushAway.Shove, .5f), stun = PushAway.Stun, hitstop = 7, shake = .2f, heavy = true },
            canHit = (_, t) => t is not Fighter { state: FState.Hitstun or FState.Blockstun or FState.Launched },
        };

        public OrderLampMoves(MoveSet family) : base(family)
        {
            tongue = Cast(new MoveDef(Tongue, "Lit Wick", 84), Touches)
                .Key(10, At(-.1f, -.06f, 4, .24f, 1.3f, 118)).Key(30, At(-.12f, -.08f, 6, .16f, 1.34f, 127))
                .Key(36, At(0, -.12f, -14, .42f, 1.24f, 60), Ease.InCubic).Key(40, At(.1f, -.22f, -30, .62f, .8f, -8), Ease.OutQuad).Key(54, At(.1f, -.23f, -29, .6f, .8f, -8))
                .Key(66, At(.04f, -.08f, -10, .5f, 1f, 44)).Key(84, Stands(), Ease.InOutQuad)
                .Step(Marks, LampFires.Runs).Cue(6, OrderLampLook.Flare).Cue(Touches, OrderLampLook.Sets);

            lob = Cast(new MoveDef(Lob, "Thrown Ember", 80), Leaves)
                .Key(10, At(-.12f, -.08f, 8, .18f, 1.24f, 124)).Key(30, At(-.14f, -.12f, 12, .06f, 1.3f, 150))
                .Key(36, At(-.04f, -.04f, 0, .22f, 1.42f, 108), Ease.InCubic).Key(40, At(.04f, 0, -10, .4f, 1.45f, 62), Ease.Linear).Key(48, At(.1f, -.08f, -22, .6f, 1.12f, 10), Ease.OutQuad)
                .Key(62, At(.05f, -.05f, -10, .5f, 1.04f, 58)).Key(80, Stands(), Ease.InOutQuad)
                .Cue(6, OrderLampLook.Flare).Cue(Leaves, OrderLampLook.Flies);

            ring = new MoveDef(Ring, "Ring of Oil", 62).Move(0, 1, 0f)
                .Key(7, At(-.02f, 0, 6, .52f, 1.36f, -86)).Key(13, At(0, .02f, 8, .56f, 1.38f, -85))
                .Key(18, At(.05f, -.2f, -16, .68f, 1.1f, -89), Ease.InCubic).Key(28, At(.05f, -.22f, -18, .68f, 1.1f, -89)).Key(42, At(.02f, -.1f, -10, .6f, 1.06f, -89)).Key(62, Stands(), Ease.InOutQuad)
                .Hazard(2, Round, 0f).Step(2, LampFires.Rings)
                .Hit(18, 23, Foot, 5, HitLevel.Mid, new Vector2(PushAway.Shove, .5f), stun: PushAway.Stun, hitstop: 7, shake: .2f, heavy: true, radius: .16f, postureMul: 1.3f)
                .Vector(StrikeVector.HighOverhead).Segment(.35f, 1f).Cue(2, OrderLampLook.Flare).Fx(14, 24, FxKind.TrailBlade);

            sweep = new MoveDef(Sweep, "Long Round", 66).Move(0, 1, 0f)
                .Key(12, At(-.1f, -.1f, 6, .06f, 1.02f, 156)).Key(20, At(-.1f, -.12f, 4, -.02f, .98f, 186))
                .Key(26, At(.06f, -.14f, -18, .5f, .98f, -20), Ease.InCubic).Key(29, At(.07f, -.14f, -20, .6f, .98f, -19), Ease.Linear).Key(31, At(.07f, -.14f, -18, .54f, .98f, -17), Ease.Linear)
                .Key(42, At(.05f, -.1f, -8, .42f, 1.02f, 40)).Key(66, Stands(), Ease.InOutQuad)
                .Hit(26, 31, Lamp, 9, HitLevel.Mid, new Vector2(3.8f, .4f), stun: 23, hitstop: 8, shake: .2f, heavy: true, radius: .17f, postureMul: 1.2f)
                .Vector(StrikeVector.Mid).Segment(.4f, 1f).Cue(8, OrderLampLook.Flare).Fx(22, 32, FxKind.TrailBlade);

            inside = new MoveDef(Inside, "Foot of the Pole", 88).Move(0, 1, 0f)
                .Key(6, At(-.05f, -.05f, 6, .24f, 1.12f, -40)).Key(12, At(-.06f, -.06f, 4, .1f, 1.12f, -14))
                .Key(16, At(.06f, -.08f, -14, .33f, 1.14f, -6), Ease.InCubic).Key(20, At(.06f, -.08f, -14, .33f, 1.14f, -6), Ease.Linear)
                .Key(29, At(.02f, -.18f, -16, .2f, 1.1f, -44))
                .Key(34, At(.07f, -.05f, -4, .33f, 1.12f, 0), Ease.InCubic).Key(37, At(.07f, -.04f, 0, .33f, 1.18f, 14), Ease.Linear).Key(38, At(.07f, -.04f, 0, .33f, 1.2f, 18), Ease.Linear)
                .Key(50, At(.03f, 0, 6, .5f, 1.38f, -82))
                .Key(56, At(.08f, -.14f, -16, .9f, 1.1f, -90), Ease.InCubic).Key(64, At(.08f, -.15f, -18, .9f, 1.1f, -90)).Key(74, At(.04f, -.08f, -8, .6f, 1.06f, -90)).Key(88, Stands(), Ease.InOutQuad)
                .Hit(16, 20, Foot, 3, HitLevel.Mid, new Vector2(.5f, 0), stun: 13, hitstop: 5, shake: .08f, radius: .1f).Vector(StrikeVector.Thrust).Segment(.25f, 1f)
                .Hit(34, 38, Foot, 3, HitLevel.Mid, new Vector2(.6f, .1f), stun: 14, hitstop: 5, shake: .1f, radius: .1f).Vector(StrikeVector.Upward).Segment(.25f, 1f)
                .Hit(56, 60, Foot, 5, HitLevel.Low, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .2f, heavy: true, radius: .15f, postureMul: 1.3f).Vector(StrikeVector.Low).Segment(.55f, 1f)
                .Fx(6, 6, FxKind.Glint).Fx(26, 26, FxKind.Glint).Fx(44, 44, FxKind.Glint)
                .Fx(14, 21, FxKind.TrailBlade).Fx(32, 39, FxKind.TrailBlade).Fx(54, 61, FxKind.TrailBlade);

            butt = new MoveDef(Butt, "Stand Back", 42).Move(0, 1, 0f)
                .Key(6, At(-.05f, -.05f, 6, .24f, 1.12f, -40)).Key(12, At(-.06f, -.06f, 4, .1f, 1.12f, -14))
                .Key(16, At(.06f, -.08f, -14, .33f, 1.14f, -6), Ease.InCubic).Key(20, At(.06f, -.08f, -14, .33f, 1.14f, -6), Ease.Linear)
                .Key(29, At(.04f, -.06f, -6, .4f, 1.06f, -52)).Key(42, Stands(), Ease.InOutQuad)
                .Hit(16, 20, Foot, 4, HitLevel.Mid, new Vector2(5.2f, .3f), stun: 20, hitstop: 7, shake: .14f, radius: .1f, postureMul: 1.2f).Vector(StrikeVector.Thrust).Segment(.25f, 1f)
                .Armour(4, 20).Fx(4, 4, FxKind.Glint).Fx(14, 21, FxKind.TrailBlade);
        }

        static MoveDef Cast(MoveDef m, int at)
        {
            (m.projectileFrame, m.projectile) = (at, Sign);
            return m.Move(0, 1, 0f);
        }

        /// <summary>One of the two that send fire out.</summary>
        internal static bool Casts(MoveDef m) => m != null && m.projectile == Sign;

        /// <summary>A cast is on its way and has no fire of its own on the floor yet: it counts with those that burn.</summary>
        internal static bool WillLay(Fighter f) => f.state == FState.Attack && Casts(f.move) && f.MoveTime < (f.move.id == Tongue ? Marks : Leaves);

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S or Btn.P => sweep,
            Btn.K => butt,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { sweep, butt };
        public override MoveDef Ability(string id) => CloseString.Find(id, tongue, lob, ring, inside, butt);

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("long round", new AiTuning.PatternBand(5, 2.1f, 110) { near = 1.05f }, new PatternStep(Btn.S)),
            new AttackPattern("stand back", new AiTuning.PatternBand(4, 1.45f, 80), new PatternStep(Btn.K)),
        };
    }
}
