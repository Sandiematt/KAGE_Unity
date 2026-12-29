using static Kage.SayoAbilities;

namespace Kage
{
    /// <summary>
    /// Sayo chest to chest, three strings in each phase besides Pocket Cuts, Grip Strike, Both Hands and Hook and Fall (the owner, 2026-12-29; docs/act2-sprite-moves/sayo.md). They keep her
    /// count: whatever she does with hilt and scabbard, her steel lands <see cref="SayoMoves.Count"/> frames after the click, or the tap. In "Quiet Hand" the same silence ends
    /// in a level draw (Wrist Trap) or a low one (Low Courtesy). In "Second Hand" the two hands go through every height. How they are written: <see cref="BlowString"/>.
    /// </summary>
    static class SayoInside
    {
        /// <summary>The scabbard brought up under his wrist with both hands, as in Scabbard Throw, but he is not taken hold of.</summary>
        static MoveDef Trap() => new MoveDef("sayo.trap", "Trap", 40)
            .Key(5, SayoMoves.Open(-.02f, 1.02f), Ease.OutQuad).Key(16, SayoMoves.Open(-.03f, 1.04f))
            .Key(19, SayoMoves.Open(.74f, 1.18f, -22f).Hip(.15f, -.17f, -9f), Ease.OutExpo).Key(24, SayoMoves.Open(.74f, 1.20f, -22f).Hip(.15f, -.17f, -9f))
            .Travel(11, 18, .24f)
            .Hit(18, 22, Wrist, 3, HitLevel.High, UnityEngine.Vector2.zero, radius: .16f).Vector(StrikeVector.Upward);
        static readonly HitPoint[] Wrist = { HitPoint.Fist, HitPoint.Hilt };

        static MoveDef Cuts(this MoveDef m)
        {
            foreach (var w in m.hits) m.Beat(w.from, Cut);
            return m;
        }

        internal static void RegisterQuietHand()
        {
            MoveDef pocket = PocketMove, grip = SayoMoves.GripStrike, draw = SayoMoves.FirstDraw, sweep = SweepMove;

            // The grip in his ribs, the hilt under his chin with the click in it, and the draw on the count.
            BlowString.Inside(New(SheathedLesson, "Sheathed Lesson", 90)
                .Take(grip, 0, 24, 0).Light(3)
                .Take(pocket, 6, 23, 26).Light(3, .3f, 20)
                .Take(pocket, 24, 47, 44).Last(6, 2.0f)
                .Key(78, SayoMoves.Homing(), Ease.InOutQuad).Key(90, SayoMoves.Quiet(), Ease.InOutQuad).Travel(70, 84, -.26f)
                .Beat(4, Gather).Clicks(39).Cuts().Beat(84, Home).Sword(), 4.2, 1.1f);

            // His wrist caught on the scabbard and drawn in. Then nothing. Then the click: level.
            BlowString.Inside(New(WristTrap, "Wrist Trap", 80)
                .Take(Trap(), 0, 24, 0).Light(3, -.6f, 20)
                .Take(draw, 4, 34, 27).Last(7, 2.2f)
                .Key(69, SayoMoves.Homing(), Ease.InOutQuad).Key(80, SayoMoves.Quiet(), Ease.InOutQuad).Travel(60, 74, -.24f)
                .Beat(4, Gather).Clicks(27).Cuts().Beat(74, Home).Sword(), 4.6);

            // The same silence out of the hilt, and the draw goes for his shins.
            BlowString.Inside(New(LowCourtesy, "Low Courtesy", 82)
                .Take(pocket, 0, 23, 0).Light(3, .3f, 20)
                .Take(sweep, 4, 34, 27, .3f).Last(7, 1.6f)
                .Key(71, SayoMoves.Homing(), Ease.InOutQuad).Key(82, SayoMoves.Quiet(), Ease.InOutQuad).Travel(62, 76, -.24f)
                .Beat(4, Gather).Clicks(27).Cuts().Beat(76, Home).Fx(36, 36, FxKind.Dust).Sword(), 4.6);
        }

        internal static void RegisterSecondHand()
        {
            MoveDef both = BothHandsMove, hook = HookMove, fang = WholeFangMove, check = ScabbardCheckMove;

            // Behind his knee, at his jaw, a tap, and both hands across him.
            BlowString.Inside(New(UnderAndOver, "Under and Over", 90)
                .Take(hook, 0, 24, 0).Light(4, -.3f, 20).Wood()
                .Take(both, 25, 42, 25).Light(4)
                .Take(both, 43, 66, 50).Last(8, 2.2f)
                .Key(90, SayoMoves.Second(), Ease.InOutQuad).Travel(75, 86, -.30f)
                .Taps(2).Taps(45).Cuts().Beat(83, Home).Sword(), 4.0, 1.2f);

            // The scabbard at his head, and when his guard has gone up to it, his knee. Two blows and no more, so that she is on him again at once.
            BlowString.Inside(New(TurnedWrist, "Turned Wrist", 72)
                .Key(5, SayoMoves.Tapped(), Ease.OutQuad)
                .Take(fang, 50, 62, 14).Light(4).Wood()
                .Take(hook, 11, 24, 37).Last(8, 1.8f).Wood()
                .Key(72, SayoMoves.Second(), Ease.InOutQuad).Travel(56, 68, -.26f)
                .Taps(4).Taps(28).Cuts().Beat(66, Home).Fx(46, 46, FxKind.Dust).Sword(), 4.0);

            // Her way out with a blow: the end of the scabbard in his ribs, a tap, and all of it again with her weight behind it. She slides back off it.
            BlowString.Inside(New(LongKnock, "Long Knock", 70)
                .Take(both, 0, 24, 0).Light(4).Wood()
                .Take(check, 6, 30, 28).Last(7, 4.2f).Wood()
                .Key(70, SayoMoves.Second(), Ease.InOutQuad).Travel(53, 66, -.50f)
                .Taps(2).Taps(24).Cuts().Beat(64, Home), 5.0, .9f).WayOut();
        }
    }
}
