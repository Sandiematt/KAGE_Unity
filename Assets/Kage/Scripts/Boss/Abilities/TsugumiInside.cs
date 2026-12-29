using static Kage.TsugumiAbilities;

namespace Kage
{
    /// <summary>
    /// Tsugumi chest to chest, three strings in each phase besides Cold Call and Express (the owner, 2026-12-29; docs/act2-sprite-moves/tsugumi.md). In "Delivery" they are
    /// a knock at the door, a signature and the door shut in his face: whichever way he answers, she ends at throwing distance or has him open at it. In "Return to Sender" knee, knives
    /// and wings go high and low, and she stays. How they are written: <see cref="BlowString"/>.
    /// </summary>
    static class TsugumiInside
    {
        /// <summary>Speaks up as it starts, marks every blow, and lets the traces go out behind the last one.</summary>
        static MoveDef Told(this MoveDef m, string tell, params string[] blows)
        {
            m.Cue(4, tell, sound: false);
            for (int i = 0; i < m.hits.Count; i++)
                if (blows[i] == ColdCallBlowCue || blows[i] == KneeHitCue) m.Cue(m.hits[i].from, blows[i], sound: false);
                else m.Accent(m.hits[i].from, blows[i]);
            return m.Cue(m.hits[m.hits.Count - 1].to + 4, FadeCue, sound: false);
        }

        internal static void Register()
        {
            MoveDef call = TsugumiMoves.ColdCall, express = TsugumiMoves.Express;
            MoveDef slit = TsugumiMoves.SlitMove(), sweep = TsugumiMoves.DoorstepMove(), talon = TsugumiMoves.TalonMove(), knee = TsugumiMoves.KneeInside(), wings = Wingbeat();
            var kick = PushAway.Kick(ReturnedId, "Returned Unopened", TsugumiMoves.Ready, 6);

            // ---------------------------------------------------------------- Delivery
            // The elbow under his chin, a beat, and the heel at the ankles he stands on. High, then low.
            BlowString.Inside(new MoveDef(KnockTwiceId, "Knock Twice", 78)
                .Take(call, 0, 23, 0).Light(3)
                .Take(sweep, 8, 28, 26).Last(6, 1.8f)
                .Key(78, TsugumiMoves.Ready(), Ease.InOutQuad).Travel(56, 70, -.45f)
                .Told(ColdCallTellCue, ColdCallBlowCue, SweepCutCue), 4.0, 1.2f);

            // His foot pinned, the rings of both knives behind his belt and a pull, and out of the pull, late, the knife across him.
            BlowString.Inside(new MoveDef(SignedForId, "Signed For", 88)
                .Take(call, 24, 40, 6, 2.4f).Light(2, .2f)
                .Take(call, 41, 59, 23).Light(3, -.8f)
                .Take(slit, 8, 25, 47).Last(6, 2.2f)
                .Key(88, TsugumiMoves.Ready(), Ease.InOutQuad).Travel(68, 82, -.50f)
                .Told(ColdCallTellCue, ColdCallBlowCue, ColdCallBlowCue, SlitCutCue).Sword(), 5.0);

            // Her way out with a blow: the elbow, and then a heel on his chest that she goes off backwards, to where she throws from.
            BlowString.Inside(new MoveDef(DoorShutId, "Door Shut", 74)
                .Take(call, 0, 23, 0).Light(3)
                .Take(kick, 6, 27, 26).Last(5, 4.2f)
                .Key(74, TsugumiMoves.Ready(), Ease.InOutQuad).Travel(48, 60, -1.10f)
                .Told(ReturnedTellCue, ColdCallBlowCue, ReturnedHeelCue).Fx(48, 48, FxKind.Dust), 5.0, .9f).WayOut();

            // ---------------------------------------------------------------- Return to Sender
            // Down at his face, the thigh, and the knee up under what is left of his guard.
            BlowString.Inside(new MoveDef(PostageDueId, "Postage Due", 84)
                .Take(talon, 0, 23, 0).Light(3)
                .Take(express, 39, 55, 24).Light(3)
                .Take(knee, 5, 30, 41).Last(8)
                .Key(84, TsugumiMoves.Sender(), Ease.InOutQuad)
                .Told(TalonTellCue, TalonCutCue, ExpressStabCue, KneeHitCue).Sword(), 3.6, 1.2f);

            // The thigh, the hook up under his ribs, a held breath with the mantle shut, and the wings open in his face.
            BlowString.Inside(new MoveDef(SmallPrintId, "Small Print", 88)
                .Take(express, 39, 55, 5).Light(3)
                .Take(talon, 24, 44, 22).Light(3)
                .Take(wings, 6, 30, 48).Last(8, 4.2f)
                .Key(88, TsugumiMoves.Sender(), Ease.InOutQuad)
                .Told(ExpressTellCue, ExpressStabCue, TalonCutCue, WingBurstCue).Accent(48, WingFoldCue).Sword(), 4.6).WayOut();

            // The knee, and both knives a breath after it. Two blows and no more, so that she is on him again at once.
            BlowString.Inside(new MoveDef(HomeAddressId, "Home Address", 72)
                .Take(knee, 0, 30, 0).Light(4, .3f, 21)
                .Take(express, 56, 76, 32).Last(9)
                .Key(72, TsugumiMoves.Sender(), Ease.InOutQuad)
                .Told(KneeTellCue, KneeHitCue, ExpressStabCue).Sword(), 3.6);
        }

        /// <summary>What they lead into. Asked once all her abilities are there.</summary>
        internal static void Strings()
        {
            var t = ActTwoSubBossLadder.Tsugumi;
            t.Chain(ColdCallId, FanId, BackstepTossId);
            t.Chain(KnockTwiceId, SignedForId, BackstepTossId, DashCutId);
            t.Chain(SignedForId, DoorShutId, KnockTwiceId, BackstepTossId);
            t.Chain(DoorShutId, FanId, DashCutId, StepId);
            t.Chain(ExpressId, OverflightId, PostageDueId, GlassScissorId);
            t.Chain(PostageDueId, HomeAddressId, GlassScissorId, OverflightId);
            t.Chain(HomeAddressId, SmallPrintId, OverflightId, GlassScissorId);
            t.Chain(SmallPrintId, LungeId, ReturnPostId, GlassScissorId);
        }
    }
}
