namespace Kage
{
    /// <summary>The borrowed face reads repeated strikes, mirrors openings, and answers the latest cut in place or across a step.</summary>
    public sealed class UtsushiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) =>
            v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 4) >= 2;

        public UtsushiStyle()
        {
            var t = BossTuning.Current;
            Rule("mirror the jump", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0f, 1.85f).KageAirborne().Cooldown(45).EveryFrame();
            Rule("sweep the flurry", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.5f).KageAirborne(false).KageMashing(3).When(v => !v.Kage.IsDown).Cooldown(80).EveryFrame();
            // Leave room for Echo Step and save the copied blow until Kage can be hit again.
            Rule("make room for echo step", StyleResponse.StepOut(10)).Within(0f, t.echoNear).When(v => v.Kage.IsDown);
            Rule("wait for the rise", StyleResponse.String(StyleStep.Wait(6))).When(v => v.Kage.IsDown);
            Rule("give ground", StyleResponse.StepOut(22))
                .Within(0f, 1.8f).OwnPostureAtLeast(0.65f).Chance(0.6f).Cooldown(60);
            Rule("borrowed counter", StyleResponse.Ability(UtsushiAbilities.Counter))
                .Within(0f, 1.7f).When(v => v.Phase >= 1).KageMashing(4).Chance(0.65f).Cooldown(90);
            Rule("corner mirror", StyleResponse.Ability(UtsushiAbilities.Counter))
                .Within(0f, 1.6f).When(v => v.Phase >= 1).OwnCornered().Chance(0.5f).Cooldown(110);
            Rule("split the guard", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0f, 1.75f).KageGuarding().Cooldown(70);
            Rule("cover the repeat", StyleResponse.String(StyleStep.Guard(14), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 1.45f).KageMashing(4).Cooldown(60);
            Rule("echo step", StyleResponse.Ability(UtsushiAbilities.Echo))
                .Within(t.echoNear, t.echoRange).Chance(t.echoChance);
            Rule("borrowed cut", StyleResponse.Ability(UtsushiAbilities.Copy))
                .Within(0f, t.copyRange).Chance(t.copyChance);
            Rule("stolen fang", StyleResponse.Ability(UtsushiAbilities.Fang))
                .Within(0.6f, 2.2f).When(v => v.Phase >= 1).Chance(0.55f).Cooldown(90);
            Rule("mirror crescent", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0.6f, 1.85f).Chance(0.42f).Cooldown(85);
            Rule("stolen blink", StyleResponse.Ability(UtsushiAbilities.Blink))
                .Within(2.1f, 4.5f).Chance(0.55f).Cooldown(110);
        }

        /// <summary>A mirror moves when he does: it doesn't come to a Kage whose next cut it knows.</summary>
        public override bool PicksItsMoment => true;

        /// <summary>Parries a strike seen twice in the last four starts or inside a flurry; slips unblockables with a timed step.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || AIInputSource.ReadsProjectile(blow) || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return v.Chance(0.55f) ? BlowRead.Dodge : BlowRead.Pass;
            if (Familiar(v, blow)) return v.Chance(0.78f) ? BlowRead.Parry : BlowRead.Dodge;
            return v.Chance(0.28f) ? BlowRead.Parry : BlowRead.Pass;
        }
    }
}
