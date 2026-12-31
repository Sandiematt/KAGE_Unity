using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Seven kicks. A hand on the boards tells each: behind the body, the kick goes to the head; ahead of the far foot with the back turned, the heel comes over; both
    /// hands, it sweeps; one after the other at a run, it goes over Kage and kicks from the other side. Without a hand it is one of the two quick ones for close by.
    /// Frames, poses and reach are those of the drawings (docs/act3-sprite-moves/order_dancer.md).
    /// </summary>
    public sealed class OrderDancerMoves : FoeMoves
    {
        public const string Inside = "dancer.inside", Snap = "dancer.snap", Push = "dancer.push", High = "dancer.high", Sweep = "dancer.sweep", Heel = "dancer.heel",
            Cross = "dancer.cross", Slip = "dancer.slip";
        /// <summary>The frames of the dodge in which nothing touches the body.</summary>
        public const int UnderFrom = 3, UnderTo = 19;

        // The cartwheel, as it is drawn (Tools/kage_combat/characters/order_dancer.py): the steps in, the hands on the boards, the turn upside down, and the far foot down.
        const int StepsFrom = 4, HandsFrom = 20, Turns = 40, Lands = 48;
        /// <summary>Metres: how far the steps carry it, how far beyond Kage it ends, how much room it needs there, and the shortest and the longest way over.</summary>
        const float StepsIn = .913f, Beyond = 1.32f, Room = 1.1f, Shortest = 2.05f, Longest = 3.5f;
        /// <summary>The far foot comes down this far short of where the fighter will stand, and the drawing with it: the last frames over make up for it, so that the hips never go back.</summary>
        const float FootFirst = 1.1f;

        readonly MoveDef snap, push, high, sweep, heel, cross, slip, inside;
        static readonly HitPoint[] Foot = { HitPoint.FootN, HitPoint.ShinN };
        static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        // The kick is the near leg's. The far foot stays on its board.
        static Pose Ginga() => new Pose().Hip(-.02f, -.08f, -6).Chest(-10).Head(8).FootN(-.5f, .2f, -42).FootF(.4f, .13f).HandN(.14f, 1.16f).HandF(.36f, .92f);
        static Pose Knee(float x = .06f, float lean = 4) => new Pose().Hip(x, .02f, lean).Chest(lean).Head(-lean).LegN(82, -100, 0).FootF(.36f, .13f).HandN(-.2f, 1.02f).HandF(.32f, 1.1f);
        /// <summary>The leg out: hips, lean, the near ankle and the way its toes point.</summary>
        static Pose Out(float hipX, float hipY, float lean, float x, float y, float toes) =>
            new Pose().Hip(hipX, hipY, lean).Chest(lean * 1.5f).Head(-lean).FootN(x, y, toes).FootF(.42f, .13f, -6).HandN(-.14f, .92f).HandF(.24f, 1.08f);
        /// <summary>Down on the far hand, turned away.</summary>
        static Pose Planted(float hipX, float hipY, float lean, float legN, float shinN) =>
            new Pose().Hip(hipX, hipY, lean).Chest(lean * 1.1f).Head(-10).LegN(legN, shinN).FootF(.42f, .13f).HandN(.2f, .9f).HandF(-.3f, .2f);
        static Pose Kicked(float hipX, float hipY, float lean, float x, float y, float toes) => Out(hipX, hipY, lean, x, y, toes).HandF(-.26f, .24f).HandN(.2f, 1f);
        /// <summary>Low over the boards with a hand on them.</summary>
        static Pose Low(float hipX = .16f, float back = -.62f) => new Pose().Hip(hipX, -.3f, -14).Chest(-26).Head(24).FootN(back, .2f, -48).FootF(.06f, .13f).HandN(.52f, .1f).HandF(.2f, .1f);
        static Pose Swept(float y) => new Pose().Hip(.6f, y, 4).Chest(-6).Head(6).FootN(1.18f, .14f, 9).FootF(.04f, .13f).HandN(.7f, .9f).HandF(.1f, .1f);
        /// <summary>One knee nearly on the boards after the heel: open for as long as it takes to get up.</summary>
        static Pose Spent() => new Pose().Hip(.06f, -.26f, -18).Chest(-44).Head(26).FootN(-.52f, .22f, -40).FootF(.4f, .13f).HandN(.62f, .5f).HandF(-.02f, .24f);
        static Pose Wheel(float turn, float legN, float legF, float up = .3f) => new Pose().Hip(0, up, turn).Chest(turn < -100 ? 0 : -14).Head(0).LegN(legN, -12).LegF(legF, -12).HandN(.12f, .1f).HandF(-.12f, .1f);
        static Pose Back(float hipX, float hipY, float lean) => new Pose().Hip(hipX, hipY, lean).Chest(lean).Head(-lean).FootN(-.1f, .14f, -10).FootF(.4f, .13f).HandN(-.1f, 1.3f).HandF(-.36f, .12f);

        public OrderDancerMoves(MoveSet family) : base(family)
        {
            snap = new MoveDef(Snap, "First Step", 46).Move(0, 1, 0f)
                .Key(5, Ginga().Hip(.02f, -.06f, -8).HandN(.4f, 1.18f)).Key(11, Knee())
                .Key(15, Out(.52f, -.02f, 8, 1.1f, .86f, 62), Ease.InCubic).Key(17, Out(.52f, 0, 10, 1.06f, 1.05f, 75), Ease.Linear).Key(19, Out(.5f, 0, 10, 1.04f, 1.1f, 80), Ease.Linear)
                .Key(27, Knee(.18f)).Key(46, Ginga(), Ease.InOutQuad)
                .Hit(15, 19, Leg, 4, HitLevel.Mid, new Vector2(1.7f, .2f), stun: 16, hitstop: 5, shake: .09f, radius: .1f).Vector(StrikeVector.Thrust)
                .Fx(2, 2, FxKind.Glint).Fx(13, 20, FxKind.TrailFootN);

            // The way out for one who is crowded: the knee comes up, and the sole goes straight ahead.
            push = PushAway.Blow(new MoveDef(Push, "Send Back", 62).Move(0, 1, 0f)
                .Key(6, Ginga().Hip(0, -.04f, -2)).Key(12, Knee(0, 8).HandN(.3f, 1.2f)).Key(17, Knee(.1f, 14))
                .Key(20, Out(.64f, .04f, 14, 1.2f, 1.1f, 72), Ease.InCubic).Key(23, Out(.66f, .05f, 16, 1.2f, 1.16f, 76), Ease.Linear).Key(25, Out(.66f, .05f, 16, 1.18f, 1.12f, 74), Ease.Linear)
                .Key(36, Knee(.2f, 8)).Key(62, Ginga(), Ease.InOutQuad).Fx(18, 26, FxKind.TrailFootN), 18, 25, Leg, 7);        // from the knee on: at full stretch the leg is past a Kage who touches him

            high = new MoveDef(High, "Bell Height", 74).Move(0, 1, 0f)
                .Key(9, new Pose().Hip(-.02f, -.2f, 6).Chest(10).Head(-4).FootN(-.12f, .14f).FootF(.42f, .13f).HandN(.4f, 1.24f).HandF(-.16f, .7f))
                .Key(14, Planted(.06f, -.2f, 24, 40, -110)).Key(23, Planted(.2f, -.1f, 34, 66, -96))
                .Key(28, Kicked(.42f, .02f, 22, .86f, 1.2f, 80), Ease.InCubic).Key(31, Kicked(.42f, .02f, 24, .84f, 1.12f, 75), Ease.Linear).Key(33, Kicked(.4f, 0, 26, .82f, 1.05f, 70), Ease.Linear)
                .Key(44, Planted(.02f, -.14f, 20, -34, -20)).Key(74, Ginga(), Ease.InOutQuad)
                .Hit(28, 33, Foot, 9, HitLevel.High, new Vector2(3.2f, .5f), stun: 21, hitstop: 7, shake: .2f, heavy: true, radius: .11f, postureMul: 1.2f).Vector(StrikeVector.HighOverhead)
                .Fx(12, 12, FxKind.Glint).Fx(25, 34, FxKind.TrailFootN);

            sweep = new MoveDef(Sweep, "Low Rope", 66).Move(0, 1, 0f)
                .Key(8, Low()).Key(18, Low()).Key(22, Low(.36f, -.2f))
                .Key(25, Swept(-.36f), Ease.InCubic).Key(30, Swept(-.38f), Ease.Linear)
                .Key(44, Low(.3f, .5f)).Key(66, Ginga(), Ease.InOutQuad)
                .Hit(25, 30, Foot, 6, HitLevel.Low, new Vector2(1.6f, .8f), stun: 20, hitstop: 6, shake: .13f, radius: .1f).Vector(StrikeVector.Low)
                .Fx(8, 8, FxKind.Glint).Fx(22, 31, FxKind.TrailFootN);

            // Everything goes into it. Stopped, parried or missed, it leaves the dancer down on one hand for a second.
            heel = new MoveDef(Heel, "Stilled Clapper", 110).Move(0, 1, 0f)
                .Key(9, new Pose().Hip(-.12f, -.12f, 4).Chest(6).Head(0).FootN(-.5f, .13f).FootF(.36f, .13f).HandN(-.4f, .7f).HandF(.2f, 1.4f))
                .Key(20, new Pose().Hip(.04f, -.06f, 26).Chest(44).Head(-10).FootN(-.46f, .13f).FootF(.42f, .13f).HandN(-.1f, 1f).HandF(-.4f, .4f))
                .Key(27, Planted(.1f, -.04f, 42, -10, -40)).Key(32, Planted(.2f, -.04f, 46, 40, -60))
                .Key(36, Kicked(.42f, -.02f, 26, .9f, .86f, 70), Ease.InCubic).Key(39, Kicked(.42f, 0, 28, .88f, 1.04f, 78), Ease.Linear).Key(41, Kicked(.42f, 0, 28, .86f, 1.1f, 80), Ease.Linear)
                .Key(50, Spent()).Key(84, Spent()).Key(110, Ginga(), Ease.InOutQuad)
                .Hit(36, 41, Foot, 12, HitLevel.Mid, new Vector2(3.8f, .7f), stun: 26, hitstop: 9, shake: .3f, knockdown: true, heavy: true, radius: .12f, postureMul: 1.6f).Vector(StrikeVector.Mid)
                .Fx(22, 22, FxKind.Glint).Fx(32, 43, FxKind.TrailFootN).Cue(50, OrderDancerLook.Down);
            heel.hits[0].parriedStun = 58;

            cross = new MoveDef(Cross, "Over the Rope", 128).Move(0, 1, 0f)
                .Key(4, Ginga().Hip(.06f, -.1f, -8)).Key(12, new Pose().Hip(.1f, -.16f, -20).Chest(-24).Head(14).Feet(.3f, -.3f).HandN(.66f, 1f).HandF(-.3f, 1.2f))
                .Key(HandsFrom, new Pose().Hip(.2f, -.08f, -62).Chest(-30).Head(20).LegN(20, -20).LegF(-60, -20).HandN(.6f, .1f).HandF(.8f, .5f))
                .Key(30, Wheel(-120, 30, -40)).Key(Turns, Wheel(-180, 60, -60))
                .Key(Lands, Wheel(-70, 40, -30, .1f)).Key(60, new Pose().Hip(.3f, -.12f, -26).Chest(-30).Head(20).FootN(-.24f, .13f).FootF(.36f, .13f).HandN(.7f, .6f).HandF(.5f, .5f))
                .Key(68, Ginga().Hip(-.04f, -.06f, 10).Chest(12)).Key(75, Knee(.14f, 16))
                .Key(80, Out(.55f, .02f, 14, 1.04f, 1.14f, 76), Ease.InCubic).Key(83, Out(.55f, .04f, 16, 1, 1.22f, 80), Ease.Linear).Key(85, Out(.55f, .04f, 16, .96f, 1.24f, 80), Ease.Linear)
                .Key(100, Knee(.1f)).Key(128, Ginga(), Ease.InOutQuad)
                .NoPush(StepsFrom, Lands + 6)
                .Hit(80, 85, Foot, 8, HitLevel.High, new Vector2(3f, .5f), stun: 21, hitstop: 7, shake: .2f, heavy: true, radius: .11f, postureMul: 1.2f).Vector(StrikeVector.Mid)
                .Fx(17, 17, FxKind.Glint).Fx(64, 64, FxKind.Glint).Fx(77, 86, FxKind.TrailFootN).Cue(Lands, OrderDancerLook.Lands);
            cross.Step(StepsFrom, SetsOff);
            for (int k = StepsFrom; k <= Lands; k++) cross.Step(k, GoesOver);

            slip = new MoveDef(Slip, "Under the Bell", 78).Move(0, 1, 0f)
                .Key(4, Back(-.1f, -.1f, 12)).Key(12, Back(-.08f, -.26f, 34)).Key(19, Back(-.04f, -.28f, 38))
                .Key(26, Kicked(.3f, -.1f, 34, .86f, .9f, 60), Ease.InCubic).Key(29, Kicked(.28f, -.06f, 34, .76f, 1f, 70), Ease.Linear).Key(31, Kicked(.26f, -.04f, 34, .7f, 1.02f, 70), Ease.Linear)
                .Key(46, Back(-.08f, -.24f, 30)).Key(78, Ginga(), Ease.InOutQuad)
                .Invuln(UnderFrom, UnderTo)
                .Hit(26, 31, Leg, 6, HitLevel.Mid, new Vector2(2.6f, .3f), stun: 19, hitstop: 6, shake: .14f, radius: .11f).Vector(StrikeVector.Upward)
                .Fx(9, 9, FxKind.Glint).Fx(23, 32, FxKind.TrailFootN);

            inside = CloseString.Make(Inside, "First Step, Low Rope", 88, new(snap, 16, 5), new(sweep, 47, 7)).Move(0, 1, 0f).Fx(3, 3, FxKind.Glint);
        }

        // ---------------------------------------------------------------- over Kage

        sealed class Way { public float From, Over, To, Side; }
        static readonly ConditionalWeakTable<Fighter, Way> Ways = new();

        static void SetsOff(Fighter f)
        {
            var way = Ways.GetOrCreateValue(f);
            (way.From, way.Side) = (f.Pos.x, f.facing);
            way.Over = way.From + way.Side * StepsIn;
        }

        /// <summary>Whether there is floor behind Kage to come down on. At a wall, and at the end of a ledge, it kicks from this side.</summary>
        static bool HasRoom(Fighter f)
        {
            if (f == null || f.opponent == null) return false;
            float to = f.opponent.Pos.x + Mathf.Sign(f.opponent.Pos.x - f.Pos.x) * Room;
            return to >= f.StandMin && to <= f.StandMax && f.SameFloor(f.opponent);
        }

        /// <summary>
        /// The game carries it as the drawing walks: the steps in, then over the hands to the far side of where Kage stands. Upside down it turns round, in the drawing
        /// on the same frame, and comes down with its face to him.
        /// </summary>
        static void GoesOver(Fighter f)
        {
            var way = Ways.GetOrCreateValue(f);
            float t = f.MoveTime, x;
            if (t < Turns - 4)
            {
                float kage = f.opponent != null ? f.opponent.Pos.x : way.From + way.Side * 1.4f;
                float ahead = Mathf.Clamp((kage - way.From) * way.Side + Beyond, Shortest, Longest);
                way.To = Mathf.Clamp(way.From + way.Side * ahead, f.StandMin, f.StandMax);
            }
            if (t <= HandsFrom) x = Mathf.Lerp(way.From, way.Over, Mathf.InverseLerp(StepsFrom, HandsFrom, t));
            else
            {
                float down = Mathf.InverseLerp(Turns, Lands, t);
                x = Mathf.Lerp(way.Over, way.To - way.Side * FootFirst, Mathf.InverseLerp(HandsFrom, Turns, t)) + way.Side * FootFirst * down * down;
            }
            f.rb.linearVelocity = new Vector2(t >= Lands ? 0f : (x - f.rb.position.x) / Time.fixedDeltaTime, f.rb.linearVelocity.y);
            if (t >= Turns && f.facing * way.Side > 0f) f.SetFacing(-way.Side, true);
        }

        // ---------------------------------------------------------------- which one

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S when dy < 0 => sweep,
            Btn.S when fwd > 0 => HasRoom(self) ? cross : high,
            Btn.S => high,
            Btn.P => heel,
            Btn.K => snap,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { snap, high, sweep, heel, cross };
        public override MoveDef Ability(string id) => id switch { Inside => inside, Push => push, Slip => slip, _ => null };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("first step", new AiTuning.PatternBand(4, 1.4f, 62), new PatternStep(Btn.K)),
            new AttackPattern("bell height", new AiTuning.PatternBand(4, 1.2f, 88), new PatternStep(Btn.S)),
            new AttackPattern("low rope", new AiTuning.PatternBand(4, 1.5f, 84), new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("stilled clapper", new AiTuning.PatternBand(3, 1.25f, 150), new PatternStep(Btn.P)),
            new AttackPattern("over the rope", new AiTuning.PatternBand(4, 2.1f, 200) { near = 1f }, new PatternStep(Btn.S, 1)),
        };
    }
}
