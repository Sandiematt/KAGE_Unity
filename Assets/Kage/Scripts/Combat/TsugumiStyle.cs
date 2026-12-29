using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How Tsugumi fights (docs/act2-sprite-moves/tsugumi.md). In "Delivery" she keeps throwing distance: the fan, a cut behind it, one or two touches at different
    /// heights and away again. In "Return to Sender" she does not go away any more: knee, knives and dives, over him and back, with her knives coming home in
    /// between. She reads what he repeats, takes what he misses, and never stands and waits: between two attacks her feet move. A Kage who comes
    /// to her door finds it open since 2026-12-29: elbow, heel, rings and knee, and no hole of more than about a second between two blows.
    /// </summary>
    public sealed class TsugumiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Reader.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 4) > 0;

        const float FanReach = 4.85f;
        /// <summary>
        /// The chance each frame that she acts on something that goes on for a while, a guard held up or a dash: after a fifth of a second on average, sometimes at once
        /// and sometimes not at all. A big chance asked sixty times a second is a certainty.
        /// </summary>
        const float Notices = 0.08f;

        public override bool ReactDuringFootwork => true;
        /// <summary>Her windups are long enough to be read, so she begins none in front of a cut she knows is coming.</summary>
        public override bool PicksItsMoment => true;

        /// <summary>A jump in with the one blow she has in the air. The shared AI's own jumps hardly get a turn since she presses on (2026-12-29).</summary>
        static readonly StyleResponse FromAbove = StyleResponse.String(StyleStep.Press(Btn.None, 1, 1), StyleStep.Walk(1, 14), StyleStep.Press(Btn.S));

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public TsugumiStyle()
        {
            // ---------------------------------------------------------------- on sight, in both
            Rule("rising knife", StyleResponse.Ability(TsugumiAbilities.RisingKnifeId))
                .Within(0f, 1.75f).KageAirborne().When(v => CommittedJump(v.Kage))
                .Chance(BossTuning.Current.risingKnifeGate ? BossTuning.Current.risingKnifeChance : 1f).EveryFrame();

            // as the Sender she is seldom idle when he jumps, so the knee goes up from further off and is not left to chance once she has seen him
            Rule("homing knee", StyleResponse.Ability(TsugumiAbilities.RisingKnifeId))
                .Within(1.75f, 2.4f).KageAirborne().When(v => Sender(v) && CommittedJump(v.Kage)).EveryFrame();

            // ---------------------------------------------------------------- on sight, Delivery
            Rule("corner escape", StyleResponse.Ability(TsugumiAbilities.StepId)).Within(0f, 1.75f).OwnCornered().When(Delivery).EveryFrame();
            Rule("catch the retreat", StyleResponse.Ability(TsugumiAbilities.StepId))
                .Within(1.25f, 4.4f).When(v => Delivery(v) && Withdrawing(v.Self, v.Kage)).EveryFrame();
            Rule("cut into a dash", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.3f, 3.65f).When(v => Delivery(v) && v.Kage.state == FState.Dash).EveryFrame();
            Rule("steel into a jump or dash", StyleResponse.Ability(TsugumiAbilities.FanId))
                .Within(1.55f, FanReach).AlsoAntiAir().When(v => Delivery(v) && (CommittedJump(v.Kage) || v.Kage.state == FState.Dash)).EveryFrame();
            Rule("a miss at arm's length", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K)))
                .Within(0f, 1.55f).When(v => Delivery(v) && Missed(v, 17)).Cooldown(70).EveryFrame();
            Rule("a miss from afar", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.55f, 3.4f).When(v => Delivery(v) && Missed(v, 21)).EveryFrame();
            Rule("three heights on a failing guard", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K), StyleStep.Press(Btn.P, -1)))
                .Within(0f, 1.45f).KageAirborne(false).When(v => Delivery(v) && Failing(v)).Cooldown(110).EveryFrame();
            Rule("over a low guard", StyleResponse.Move(Btn.P, fwd: -1))
                .Within(0f, 1.4f).KageGuarding().When(v => Delivery(v) && v.Kage.LowGuard).Chance(Notices).Cooldown(110).EveryFrame();
            Rule("under a high guard", StyleResponse.Move(Btn.K))
                .Within(0f, 1.25f).KageGuarding().When(v => Delivery(v) && !v.Kage.LowGuard).Chance(Notices).Cooldown(90).EveryFrame();

            // ---------------------------------------------------------------- on sight, Return to Sender
            Rule("out of the corner over his head", StyleResponse.Ability(TsugumiAbilities.OverflightId)).Within(0f, 2.2f).OwnCornered().When(Sender).EveryFrame();
            Rule("after him", StyleResponse.Ability(TsugumiAbilities.LungeId))
                .Within(1.8f, 4.5f).When(v => Sender(v) && Withdrawing(v.Self, v.Kage)).EveryFrame();
            Rule("knee into a dash", StyleResponse.Move(Btn.K))
                .Within(1.0f, 2.7f).When(v => Sender(v) && v.Kage.state == FState.Dash).Chance(Notices).Cooldown(60).EveryFrame();
            Rule("a miss under her wings", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .Within(0f, 1.5f).When(v => Sender(v) && Missed(v, 17)).Cooldown(70).EveryFrame();
            Rule("a miss a leap away", StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Press(Btn.S)))
                .Within(1.5f, 2.6f).When(v => Sender(v) && Missed(v, 18)).Cooldown(70).EveryFrame();
            Rule("face, floor and sky on a failing guard", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S, dy: -1), StyleStep.Press(Btn.P, -1)))
                .Within(0f, 1.45f).KageAirborne(false).When(v => Sender(v) && Failing(v)).Cooldown(130).EveryFrame();
            Rule("stoop on a low guard", StyleResponse.Move(Btn.P, fwd: -1))
                .Within(0f, 2.2f).KageGuarding().When(v => Sender(v) && v.Kage.LowGuard).Chance(Notices).Cooldown(120).EveryFrame();
            Rule("skim a high guard", StyleResponse.String(StyleStep.Press(Btn.S, dy: -1), StyleStep.Press(Btn.K)))
                .Within(0f, 2.0f).KageGuarding().When(v => Sender(v) && !v.Kage.LowGuard).Chance(Notices).Cooldown(100).EveryFrame();

            // ---------------------------------------------------------------- chest to chest (TsugumiInside), and never a hole in it
            Rule("his string is spent: a knock", StyleResponse.Ability(TsugumiAbilities.KnockTwiceId))
                .Within(0f, 1.2f).When(v => Delivery(v) && ActTwoTempo.Guarded(v)).Chance(0.2f).Cooldown(90).EveryFrame();
            Rule("crowded: the door shut in his face", StyleResponse.Ability(TsugumiAbilities.DoorShutId))
                .Within(0f, 1.05f).OwnCornered(false).When(v => Delivery(v) && ActTwoTempo.Crowds(v)).AtOwnRisk().Chance(0.07f).Cooldown(200).EveryFrame();
            Rule("too long: sign for it", StyleResponse.Ability(TsugumiAbilities.SignedForId))
                .Within(0f, 1.1f).When(v => Delivery(v) && Late(v, 70)).AtOwnRisk().Chance(0.5f).Cooldown(60).EveryFrame();
            Rule("too long: a knock", StyleResponse.Ability(TsugumiAbilities.KnockTwiceId))
                .Within(0f, 1.1f).When(v => Delivery(v) && Late(v, 70)).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("too long: a touch", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K)))
                .Within(0f, 1.4f).When(v => Delivery(v) && Late(v, 78)).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("too long: in with the dart", StyleResponse.String(StyleStep.Press(Btn.S, 1), StyleStep.Press(Btn.K)))
                .Within(1.1f, 2.5f).When(v => Delivery(v) && Late(v, 70)).AtOwnRisk().Cooldown(60).EveryFrame();
            // from further off she used to run at him, a second without a blow and into his: at her own distance she throws, or cuts through it
            Rule("too long: the fan", StyleResponse.Ability(TsugumiAbilities.FanId))
                .Within(1.9f, FanReach).When(v => Delivery(v) && Late(v, 30)).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("too long: the dash cut", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.6f, 3.65f).When(v => Delivery(v) && Late(v, 30)).AtOwnRisk().Cooldown(60).EveryFrame();

            Rule("his string is spent: postage due", StyleResponse.Ability(TsugumiAbilities.PostageDueId))
                .Within(0f, 1.2f).When(v => Sender(v) && ActTwoTempo.Guarded(v)).Chance(0.25f).Cooldown(80).EveryFrame();
            Rule("crowded: the small print", StyleResponse.Ability(TsugumiAbilities.SmallPrintId))
                .Within(0f, 1.05f).When(v => Sender(v) && ActTwoTempo.Crowds(v)).AtOwnRisk().Chance(0.07f).Cooldown(180).EveryFrame();
            Rule("too long: her home address", StyleResponse.Ability(TsugumiAbilities.HomeAddressId))
                .Within(0f, 1.1f).When(v => Sender(v) && Late(v, 45)).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("too long: postage due", StyleResponse.Ability(TsugumiAbilities.PostageDueId))
                .Within(0f, 1.1f).When(v => Sender(v) && Late(v, 45)).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("too long: face and floor", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S, dy: -1)))
                .Within(0f, 1.4f).When(v => Sender(v) && Late(v, 52)).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("too long: the knee", StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Press(Btn.S)))
                .Within(1.1f, 2.7f).When(v => Sender(v) && Late(v, 45)).AtOwnRisk().Cooldown(50).EveryFrame();

            // ---------------------------------------------------------------- when she decides
            Rule("hold for the beat", StyleResponse.String(StyleStep.Wait(1)))
                .Within(0f, 1.55f).When(v => v.Reader.OwnsCurrentAttack && v.Kage.IsAttacking);

            // Delivery
            Rule("Courier's Fan at throwing distance", StyleResponse.Ability(TsugumiAbilities.FanId)).Within(1.9f, FanReach).When(Delivery).Chance(0.85f);
            Rule("dash in behind the fan", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.65f, 3.4f).When(v => Delivery(v) && v.Self.AbilitySeen(TsugumiAbilities.FanId)).Chance(0.5f);
            Rule("an empty hand held out", StyleResponse.Ability(TsugumiAbilities.UndeliveredId))
                .Within(0f, 1.8f).KageGuarding(false).When(v => Delivery(v) && (v.Reader.AttacksWithin(120) >= 2 || v.KageApproaching)).Chance(0.45f).Cooldown(300);
            Rule("backstep toss under pressure", StyleResponse.Ability(TsugumiAbilities.BackstepTossId))
                .Within(0f, 1.9f).OwnCornered(false).When(v => Delivery(v) && (v.OwnPosture >= 0.45f || v.KageApproaching)).Chance(0.55f).Cooldown(120);
            Rule("dart and out", StyleResponse.String(StyleStep.Press(Btn.S, 1), StyleStep.Walk(-1, 14)))
                .Within(1.3f, 2.4f).KageAirborne(false).OwnCornered(false).When(Delivery).Chance(0.5f).Cooldown(100);
            Rule("a touch and out", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Walk(-1, 14)))
                .Within(0f, 1.5f).KageAirborne(false).OwnCornered(false).When(Delivery).Chance(0.45f).Cooldown(70);
            Rule("belt and ankle and out", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K), StyleStep.Walk(-1, 14)))
                .Within(0f, 1.4f).KageAirborne(false).OwnCornered(false).When(Delivery).Chance(0.45f).Cooldown(110);
            // the same draw as ever, a step back instead of the cut, and the seal from above
            Rule("a step late, from above", StyleResponse.String(StyleStep.Walk(-1, 7), StyleStep.Press(Btn.P, -1)))
                .Within(0.7f, 1.5f).KageAirborne(false).When(Delivery).Chance(0.35f).Cooldown(170);
            Rule("make room to throw", StyleResponse.StepOut(14)).Within(0f, 2.2f).When(Delivery).Chance(0.7f).Cooldown(90);
            Rule("dart in and knock", StyleResponse.String(StyleStep.Press(Btn.S, 1), StyleStep.Ability(TsugumiAbilities.KnockTwiceId)))
                .Within(1.1f, 2.4f).KageAirborne(false).When(v => Delivery(v) && Ready(v, TsugumiAbilities.KnockTwiceId)).Chance(0.5f).Cooldown(150);
            Rule("airmail", FromAbove).Within(1.6f, 2.7f).KageAirborne(false).When(Delivery).AtOwnRisk().Chance(0.15f).Cooldown(420);
            Rule("in and out of throwing distance", StyleResponse.String(StyleStep.Walk(1, 9), StyleStep.Walk(-1, 11))).Within(2.2f, FanReach).When(Delivery).Cooldown(90);

            // Return to Sender
            Rule("dead letters", StyleResponse.Ability(TsugumiAbilities.DeadLettersId))
                .Within(0.8f, 5.0f).KageAirborne(false).When(v => Sender(v) && AbilityHolds(v, TsugumiAbilities.DeadLettersId)).Chance(0.75f);
            Rule("knives that come back", StyleResponse.Ability(TsugumiAbilities.ReturnPostId)).Within(1.7f, 5.2f).When(Sender).Chance(0.7f);
            Rule("Return to Sender at range", StyleResponse.Ability(TsugumiAbilities.LungeId)).Within(1.8f, 4.5f).When(Sender).Chance(0.65f).Cooldown(120);
            Rule("shut wings", StyleResponse.Ability(TsugumiAbilities.FalseAddressId))
                .Within(0f, 1.8f).KageGuarding(false).When(v => Sender(v) && (v.Reader.AttacksWithin(120) >= 2 || v.OwnPosture >= 0.5f)).Chance(0.45f).Cooldown(330);
            Rule("over him and into his back", StyleResponse.Ability(TsugumiAbilities.OverflightId))
                .Within(0.3f, 2.4f).KageAirborne(false).When(Sender).Chance(0.5f).Cooldown(120);
            Rule("glass scissor in Return to Sender", StyleResponse.Ability(TsugumiAbilities.GlassScissorId))
                .Within(0.4f, 2.2f).KageAirborne(false).When(Sender).Chance(0.55f).Cooldown(110);
            Rule("stoop from a step away", StyleResponse.Move(Btn.P, fwd: -1)).Within(1.0f, 2.6f).KageAirborne(false).When(Sender).Chance(0.35f).Cooldown(190);
            Rule("knee and knives", StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Press(Btn.S)))
                .Within(1.0f, 2.5f).KageAirborne(false).When(Sender).Chance(0.55f).Cooldown(100);
            Rule("a falling post", FromAbove).Within(1.6f, 2.7f).KageAirborne(false).When(Sender).AtOwnRisk().Chance(0.15f).Cooldown(420);
            Rule("knee, and the small print", StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Ability(TsugumiAbilities.SmallPrintId)))
                .Within(1.0f, 2.5f).KageAirborne(false).When(v => Sender(v) && Ready(v, TsugumiAbilities.SmallPrintId)).Chance(0.4f).Cooldown(170);
            Rule("face and floor", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S, dy: -1)))
                .Within(0f, 1.5f).KageAirborne(false).When(Sender).Chance(0.5f).Cooldown(100);
            Rule("floor and knee", StyleResponse.String(StyleStep.Press(Btn.K, dy: -1), StyleStep.Press(Btn.K)))
                .Within(0f, 2.0f).KageAirborne(false).When(Sender).Chance(0.45f).Cooldown(120);
            // his guard goes up for the knee that does not come, and she is on the floor
            Rule("a hop, and low", StyleResponse.String(StyleStep.Walk(-1, 6), StyleStep.Press(Btn.S, dy: -1)))
                .Within(0.8f, 1.9f).KageAirborne(false).When(Sender).Chance(0.4f).Cooldown(150);
            // from further out the shared AI runs in
            Rule("close in", StyleResponse.StepIn(10)).Within(1.3f, 2.2f).When(Sender).Cooldown(16);
        }

        // Every rule of a phase asks one of these two. Neither holds over a Kage who lies there or is getting up: that is the shared AI's, with her strings for it.
        static bool Delivery(StyleView v) => v.Phase == 0 && Up(v);
        /// <summary>Not before she has shown the change (<see cref="PhaseController.InStance"/>).</summary>
        static bool Sender(StyleView v) => v.Phase > 0 && v.Self.Phases is { InStance: true } && Up(v);

        static bool Up(StyleView v) => !v.Kage.IsDown && v.Kage.state is not (FState.Launched or FState.Thrown) &&
            !(v.Kage.IsAttacking && (v.Kage.move == v.Kage.moves.getUp || v.Kage.move == v.Kage.moves.getUpFront));

        /// <summary>His guard is nearly gone, or gone, and he is not in the middle of a blow she is answering.</summary>
        static bool Failing(StyleView v) => (v.KagePosture >= 0.75f || v.Kage.GuardBroken) && !v.Reader.OwnsCurrentAttack;

        /// <summary>His blow is spent, it touched nothing, and at least <paramref name="left"/> frames of it are still to come: hers lands before he is free.</summary>
        static bool Missed(StyleView v, int left) =>
            v.Kage.IsAttacking && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) && v.Kage.TicksUntil(v.Kage.move.total) >= left;

        /// <summary>It could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string id) => AIInputSource.SlotOf(v.Self, id) is var slot and > 0 && v.Self.AbilityReady(slot);

        /// <summary>The ability's own situation (<see cref="AbilityDef.when"/>), which a rule does not ask by itself.</summary>
        static bool AbilityHolds(StyleView v, string id) => AbilityCatalog.Get(id)?.when?.Invoke(v.Self, v.Kage) != false;

        /// <summary>After a parry she waits as long as the shared AI does, so that he can guard again, and answers at two heights.</summary>
        public override StyleResponse AfterParry(StyleView v) => v.Phase == 0 ? DeliveryAnswer : SenderAnswer;
        static readonly StyleResponse DeliveryAnswer = StyleResponse.String(StyleStep.Wait(13), StyleStep.Press(Btn.S), StyleStep.Press(Btn.K));
        static readonly StyleResponse SenderAnswer = StyleResponse.String(StyleStep.Wait(13), StyleStep.Press(Btn.K), StyleStep.Press(Btn.S));

        /// <summary>
        /// Reads a flurry or a recently repeated cut and parries it. What she does not know she steps out of in Delivery; as the Sender she stands her ground
        /// behind her guard as often as she steps.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.hits.Count == 0) return BlowRead.Pass;
            bool habit = Familiar(v, blow);
            var window = v.Reader.CurrentWindow;
            bool parryable = window != null ? window.level != HitLevel.Unblockable : blow.hits.Exists(h => h.level != HitLevel.Unblockable);
            if (!parryable) return BlowRead.Dodge;
            if (habit) return BlowRead.Parry;
            return v.Phase > 0 && v.Chance(0.5f) ? BlowRead.Guard : BlowRead.Dodge;
        }

        static bool CommittedJump(Fighter target) => !target.Grounded && target.state is FState.Air or FState.Attack;

        /// <summary>A grounded Kage moving away from Tsugumi has committed to giving her the lane.</summary>
        internal static bool Withdrawing(Fighter self, Fighter target) =>
            target.Grounded && target.state is FState.Walk or FState.Run or FState.Skid or FState.Dash
            && target.LogicVelocity.x * Mathf.Sign(target.Pos.x - self.Pos.x) > 0.9f;
    }
}
