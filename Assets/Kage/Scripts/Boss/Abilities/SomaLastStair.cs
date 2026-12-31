using System.Runtime.CompilerServices;
using UnityEngine;
using static Kage.SomaAbilities;
using static Kage.SomaMoves;

namespace Kage
{
    /// <summary>
    /// The Last Stair, his ultimate (<see cref="PhaseDef.lastStand"/>), once, below a quarter of his health: two breaths, and both are true. The first goes through the place where Kage stands, from
    /// wherever Soma is. Then he looks where Kage is <i>now</i> (<see cref="Look"/>), and the second is for that place: over him, near him, or after him. It is the only blow of the fight that
    /// goes by what Kage did, and it says so: his head turns, and there are 40 frames from the look to the edge.
    /// <para>If neither found anything, not even a guard, he has nothing left. He kneels, open for longer than anybody in the act.</para>
    /// The moves are plain ones, each of which puts on the next.
    /// </summary>
    public static class SomaLastStair
    {
        /// <summary>He takes it from here on, a share of his health.</summary>
        public const float At = 0.25f;
        /// <summary>Metres: a Kage no further off than this is near.</summary>
        public const float Near = 2.0f;
        const int FirstAt = 62, FirstTo = 68, Sees = 8;

        /// <summary>What the first breath met, and where the second goes.</summary>
        sealed class Stair { public bool met; public MoveDef next; }
        static readonly ConditionalWeakTable<Fighter, Stair> Stairs = new();

        static Pose Lowered() => Both(Standing().Feet(0.20f, -0.18f), 0.12f, 0.92f, -62f, 0.30f, 0.94f, -48f);
        static Pose Passed() => Both(Cut(), 0.60f, 1.02f, 2f, 0.50f, 0.86f, -8f);

        /// <summary>The first breath: both swords lowered, the hall quiet. The foot, and he goes through Kage with everything he has.</summary>
        internal static readonly MoveDef First = GonryuCues.Beats(new MoveDef(LastStair, "The Last Stair", 96)
            .Key(12, Lowered(), Ease.InOutQuad)
            .Key(36, Both(Standing().Feet(0.20f, -0.18f).Chest(6f), 0.10f, 0.94f, -64f, 0.28f, 0.96f, -50f))
            .Key(44, Both(Coiled(), -0.30f, 1.16f, 184f, 0.36f, 1.04f, 20f), Ease.OutQuad)
            .Key(58, Both(Sunk().Hip(-0.06f, -0.26f, 4f), -0.34f, 1.10f, 186f, 0.38f, 1.02f, 20f))
            .Key(FirstAt, Both(Cut(), 0.58f, 1.02f, 1f, 0.44f, 0.90f, -4f), Ease.OutExpo)
            .Key(FirstTo, Passed())
            .Key(96, Passed())
            .Invuln(1, 3)          // by these the phase knows that it has come (PhaseController.LastStandSpent): without them it would be forced again as he looks round
            .Unflinching(FirstTo)
            .Travel(36, 44, 0.12f).Move(56, 70, 17.0f).Move(71, 71, 0f).NoPush(56, 72)
            .Hit(FirstAt, FirstTo, Odachi, 12, HitLevel.Mid, new Vector2(1.4f, 2.4f), stun: 30, hitstop: 13, shake: 0.44f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.8f)
            .Vector(StrikeVector.Mid).Segment(0f, 1f)
            .Step(1, f => Stairs.GetOrCreateValue(f).met = false)
            .Step(90, f => Stairs.GetOrCreateValue(f).met = f.MoveConnected)
            .Step(95, f => f.StartMove(Look))
            .Mark(12, SomaCues.StairBreath).Mark(38, LastStair + SomaCues.Foot)
            .Gust(FirstAt - 2, new Vector2(16f, 1f), 0.40f).Fx(14, 14, FxKind.Glint).Fx(38, 38, FxKind.Dust).Fx(56, 70, FxKind.AfterImage).Fx(60, 69, FxKind.TrailBlade).Fx(60, 69, FxKind.TrailBladeN).Fx(FirstAt, FirstAt, FxKind.Dust).Sword(), 58);

        /// <summary>He stands where the first one left him, his back to where he came from, and turns his head. Where Kage is on frame 8 is where the second breath goes, whatever he does after it.</summary>
        internal static readonly MoveDef Look = GonryuCues.Beats(new MoveDef(LastLook, "The Look", 28)
            .Key(6, Both(Level().Head(-10f), 0.44f, 1.00f, -12f, 0.36f, 0.92f, -12f), Ease.InOutQuad)
            .Key(28, Both(Wide(), 0.10f, 1.10f, 40f, 0.40f, 1.00f, 10f), Ease.InOutQuad)
            .Unflinching(28)
            .Step(Sees, See).Step(27, f => f.StartMove(Stairs.GetOrCreateValue(f).next ?? After))
            .Mark(Sees, SomaCues.StairLook).Fx(Sees, Sees, FxKind.Glint).Sword(), 24);

        static void See(Fighter f)
        {
            var stair = Stairs.GetOrCreateValue(f);
            var kage = f.opponent;
            if (kage == null) { stair.next = After; return; }
            float way = kage.Pos.x - f.Pos.x;
            if (Mathf.Abs(way) > 0.05f) f.SetFacing(Mathf.Sign(way), true);
            stair.next = !kage.Grounded ? Above : Mathf.Abs(way) <= Near ? Close : After;
        }

        /// <summary>He is in the air: both blades straight up.</summary>
        internal static readonly MoveDef Above = Second(new MoveDef(LastAbove, "Over Him", 96)
            .Key(14, Both(Sunk().Head(-14f), -0.04f, 0.90f, -34f, 0.24f, 0.82f, -26f), Ease.InOutQuad)
            .Key(31, Both(Sunk().Head(-18f), -0.06f, 0.86f, -36f, 0.22f, 0.80f, -28f))
            .Key(34, Both(Tall().Head(-14f), 0.42f, 1.34f, 50f, 0.48f, 1.44f, 46f), Ease.OutExpo)
            .Key(40, Both(Tall().Head(-18f), 0.16f, 1.72f, 84f, 0.28f, 1.72f, 78f))
            .Key(60, Both(Tall().Head(-12f), 0.12f, 1.68f, 90f, 0.32f, 1.60f, 72f))
            .Key(96, Open(), Ease.InOutQuad)
            .Hit(34, 40, Odachi, 14, HitLevel.Mid, new Vector2(1.6f, 6.4f), stun: 32, hitstop: 13, shake: 0.44f, launch: true, heavy: true, radius: 0.13f, postureMul: 1.8f)
            .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
            .Gust(34, new Vector2(2f, 13f), 0.26f));

        /// <summary>He is near: the swallow's rising line, and nothing before it.</summary>
        internal static readonly MoveDef Close = Second(new MoveDef(LastNear, "Near Him", 96)
            .Key(14, Both(Deep(), 0.30f, 0.62f, -30f, -0.18f, 0.84f, 190f), Ease.InOutQuad)
            .Key(31, Both(Deep(), 0.26f, 0.60f, -32f, -0.20f, 0.84f, 192f))
            .Key(34, Both(Cut(), 0.68f, 0.94f, 6f, 0.52f, 0.82f, -6f), Ease.OutExpo)
            .Key(37, Both(Level().Chest(4f), 0.60f, 1.28f, 34f, 0.50f, 0.82f, -8f), Ease.Linear)
            .Key(40, Both(Tall(), 0.34f, 1.56f, 62f, 0.42f, 0.90f, -8f), Ease.Linear)
            .Key(60, Both(Tall(), 0.12f, 1.66f, 84f, 0.36f, 1.00f, -4f))
            .Key(96, Open(), Ease.InOutQuad)
            .Travel(24, 35, 0.30f)
            .Hit(34, 40, Odachi, 14, HitLevel.Mid, new Vector2(2.4f, 5.6f), stun: 32, hitstop: 13, shake: 0.44f, launch: true, heavy: true, radius: 0.10f, postureMul: 1.8f)
            .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
            .Gust(34, new Vector2(4f, 12f), 0.26f));

        /// <summary>He has got away: both hands on the odachi, and down after him. Under it there is room.</summary>
        internal static readonly MoveDef After = Second(new MoveDef(LastFar, "After Him", 96)
            .Key(14, Two(Tall(), -0.12f, 1.72f, 112f), Ease.InOutQuad)
            .Key(31, Two(Tall().Chest(13f), -0.15f, 1.76f, 116f))
            .Key(34, Two(Cut(), 0.40f, 1.38f, 38f), Ease.InCubic)
            .Key(37, Two(Cut(), 0.60f, 0.94f, -3f), Ease.Linear)
            .Key(40, Two(Deep(), 0.60f, 0.62f, -18f), Ease.Linear)
            .Key(64, Two(Deep(), 0.58f, 0.60f, -18f))
            .Key(96, Open(), Ease.InOutQuad)
            .Travel(18, 35, 2.0f)
            .Hit(34, 40, Odachi, 14, HitLevel.Overhead, new Vector2(2.6f, 2.0f), stun: 32, hitstop: 14, shake: 0.48f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 2.0f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Gust(34, new Vector2(4f, -14f), 0.26f));

        /// <summary>What the three have in common: nothing stops him before the edge, and if this one has found nothing either he has nothing left.</summary>
        static MoveDef Second(MoveDef m) => GonryuCues.Beats(m.Unflinching(40)
            .Step(58, f => { if (!f.MoveConnected && !Stairs.GetOrCreateValue(f).met) f.StartMove(Spent); })
            .Mark(2, SomaCues.Second).Fx(14, 14, FxKind.Glint).Fx(32, 41, FxKind.TrailBlade).Fx(34, 34, FxKind.Dust).Sword(), 31);

        /// <summary>The odachi in the deck, both hands on it, and he on one knee. He can hardly be said to be fighting. It matters little by then, and he knows it.</summary>
        internal static readonly MoveDef Spent = GonryuCues.Beats(new MoveDef(LastSpent, "Nothing Left", 150)
            .Key(16, Two(P().Hip(0.02f, -0.46f, -4f).Chest(-14f).Head(-8f).FootN(0.36f, 0.13f).FootF(-0.38f, 0.10f, -60f), 0.34f, 1.02f, -84f), Ease.InOutQuad)
            .Key(124, Two(P().Hip(0.02f, -0.46f, -4f).Chest(-17f).Head(-12f).FootN(0.36f, 0.13f).FootF(-0.38f, 0.10f, -60f), 0.34f, 1.01f, -84f))
            .Key(150, Open(), Ease.InOutQuad)
            .Mark(16, SomaCues.StairKneel).Fx(16, 16, FxKind.Dust).Sword(), 16);

        /// <summary>The moves are made with the class: nothing here comes from a button or a slot. Touching it is enough.</summary>
        internal static void Register() { }

        /// <summary>Every move of it, for tools that want all of his.</summary>
        internal static MoveDef[] All => new[] { First, Look, Above, Close, After, Spent };
    }
}
