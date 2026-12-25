using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane's normal moves, and the poses his abilities (<see cref="KasaneAbilities"/>) share with them. The move sheet is
    /// docs/act2-sprite-moves/kasane.md: his drawings and his effects are made from it.
    /// <para>
    /// "The Ledger", his first phase: squared up, the sickle low in front of him and the chain wound on his left forearm. He keeps Kage at the end of
    /// the chain, makes one entry at a time and waits for a mistake.
    /// </para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Tally: a step and a level hook at the belt.</description></item>
    /// <item><term>K, or P, K or S with down</term><description>Dotted Line: a heel on his foot and an elbow from above.</description></item>
    /// <item><term>S or P + up</term><description>Upstroke: out of a crouch, the hook ripped into the sky. Against a jump.</description></item>
    /// </list>
    /// <para>
    /// "Balanced Accounts", his second: the chain is let out, the weight turns beside him and the sickle waits over his shoulder. He comes to Kage. No move of
    /// the first phase is left, so every one begins and ends in the stance he is drawn in (<see cref="KasaneAbilities.Balanced"/>).
    /// </para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Debit: the sickle off his shoulder, down through the chest, a long step with it.</description></item>
    /// <item><term>K, or S or P + up</term><description>Strung Up: the weight slung out at the height of a head and on up into the sky. Ducked, or it takes a jump out of the air.</description></item>
    /// <item><term>P, K or S with down</term><description>Dead Weight: the weight in his fist to the ribs, then dropped from above.</description></item>
    /// </list>
    /// He has no throw: his hands are full of iron.
    /// </summary>
    public sealed class KasaneMoves : FoeMoves
    {
        public readonly MoveDef tally, upstroke, debit, strungUp;

        static readonly HitPoint[] Blade = { HitPoint.Blade };

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        static Pose P() => new Pose();
        /// <summary>The stance of "The Ledger" (Fighter.SubBossStance), how every move of it begins and ends.</summary>
        internal static Pose Ledger() => P().Hip(-0.04f, -0.11f, 4f).Chest(6f).Head(-4f).Feet(0.33f, -0.32f).HandN(0.12f, 1.14f).HandF(0.28f, 0.90f).Blade(46f);
        /// <summary>The stance of "Balanced Accounts": the sickle over his shoulder, the left fist low with the weight turning under it.</summary>
        internal static Pose Balance() => P().Hip(-0.05f, -0.12f, 5f).Chest(8f).Head(-5f).Feet(0.35f, -0.34f).HandN(0.24f, 0.94f).HandF(0.04f, 1.42f).Blade(128f);
        /// <summary>Weight on the back foot, the shoulders turned away.</summary>
        internal static Pose Coil() => P().Hip(-0.08f, -0.19f, 6f).Chest(10f).Head(-5f).Feet(0.32f, -0.35f);
        /// <summary>Behind a blow at chest height.</summary>
        internal static Pose Drive() => P().Hip(0.13f, -0.17f, -10f).Chest(-21f).Head(11f).Feet(0.46f, -0.31f);
        /// <summary>The same with everything he has, for a hand that lands far out.</summary>
        internal static Pose Reach() => P().Hip(0.17f, -0.20f, -13f).Chest(-27f).Head(14f).Feet(0.50f, -0.33f);
        /// <summary>Drawn up to his full height for a blow from above.</summary>
        internal static Pose Tall() => P().Hip(-0.05f, -0.07f, 7f).Chest(14f).Head(-8f).Feet(0.31f, -0.33f);
        /// <summary>Bent over the front leg behind it.</summary>
        internal static Pose Bowed() => P().Hip(0.13f, -0.25f, -12f).Chest(-31f).Head(17f).Feet(0.48f, -0.32f);
        /// <summary>Down on the back leg, and sunk over the front one, for what goes along the deck.</summary>
        internal static Pose Low() => P().Hip(-0.08f, -0.32f, 7f).Chest(-8f).Head(8f).Feet(0.34f, -0.37f);
        internal static Pose Sunk() => P().Hip(0.13f, -0.38f, -10f).Chest(-32f).Head(18f).Feet(0.50f, -0.33f);

        /// <summary>The left arm thrown out behind the weight.</summary>
        internal static Pose Cast(float x, float y) => Reach().HandN(x, y).HandF(0.02f, 0.94f).Blade(-150f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new KasaneMoves(family);

        public KasaneMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- The Ledger
            tally = new MoveDef(KasaneAbilities.Tally, "Tally", 49)
                .Key(8, Coil().HandF(-0.20f, 1.02f).Blade(186f).HandN(0.28f, 1.12f), Ease.OutQuad)
                .Key(16, Coil().HandF(-0.22f, 1.02f).Blade(188f).HandN(0.28f, 1.12f))
                .Key(19, Drive().HandF(0.62f, 0.92f).Blade(-4f).HandN(-0.12f, 1.00f), Ease.OutExpo)
                .Key(21, Drive().HandF(0.62f, 0.92f).Blade(-4f).HandN(-0.12f, 1.00f))
                .Key(24, Drive().HandF(0.50f, 0.90f).Blade(14f).HandN(-0.14f, 0.98f), Ease.InCubic)
                .Key(30, Drive().HandF(0.40f, 0.90f).Blade(30f).HandN(-0.12f, 0.98f))
                .Key(49, Ledger(), Ease.InOutQuad)
                .Travel(9, 18, 0.42f).Travel(32, 44, -0.10f)
                .Hit(19, 24, Blade, 6, HitLevel.Mid, new Vector2(1.6f, 0.2f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Gust(19, new Vector2(9f, 0.5f), 0.16f).Fx(17, 25, FxKind.TrailBlade).Sword().Cancel(32);

            upstroke = new MoveDef(KasaneAbilities.Upstroke, "Upstroke", 57)
                .Key(8, Low().Chest(-18f).HandF(-0.14f, 0.66f).Blade(-150f).EdgeUp().HandN(0.36f, 1.02f), Ease.OutQuad)
                .Key(16, Low().Chest(-18f).HandF(-0.16f, 0.66f).Blade(-150f).EdgeUp().HandN(0.36f, 1.02f))
                .Key(19, Drive().HandF(0.58f, 0.92f).Blade(6f).EdgeUp().HandN(-0.10f, 0.96f), Ease.OutExpo)
                .Key(21, Drive().HandF(0.58f, 0.92f).Blade(6f).EdgeUp().HandN(-0.10f, 0.96f))
                .Key(25, Tall().Hip(0.08f, -0.05f, 3f).HandF(0.36f, 1.70f).Blade(74f).EdgeUp().HandN(-0.10f, 0.92f), Ease.InCubic)
                .Key(33, Tall().Hip(0.07f, -0.05f, 3f).HandF(0.30f, 1.74f).Blade(88f).EdgeUp().HandN(-0.08f, 0.94f))
                .Key(57, Ledger(), Ease.InOutQuad)
                .Travel(12, 18, 0.26f).Travel(36, 50, -0.16f)
                .Hit(19, 25, Blade, 8, HitLevel.Mid, new Vector2(1.6f, 5.4f), stun: 26, hitstop: 8, shake: 0.24f, launch: true, heavy: true, radius: 0.11f)
                .Vector(StrikeVector.Upward)
                .Gust(19, new Vector2(4f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(17, 26, FxKind.TrailBlade).Fx(19, 19, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- Balanced Accounts
            debit = new MoveDef(KasaneAbilities.Debit, "Debit", 53)
                .Key(9, Tall().HandF(-0.10f, 1.62f).Blade(142f).HandN(0.32f, 1.00f), Ease.OutQuad)
                .Key(17, Tall().HandF(-0.12f, 1.62f).Blade(144f).HandN(0.32f, 1.00f))
                .Key(20, Drive().HandF(0.62f, 1.00f).Blade(-8f).HandN(-0.10f, 0.96f), Ease.OutExpo)
                .Key(22, Drive().HandF(0.62f, 1.00f).Blade(-8f).HandN(-0.10f, 0.96f))
                .Key(25, Bowed().HandF(0.50f, 0.60f).Blade(-42f).HandN(-0.12f, 0.94f), Ease.InCubic)
                .Key(31, Bowed().HandF(0.46f, 0.56f).Blade(-48f).HandN(-0.12f, 0.94f))
                .Key(53, Balance(), Ease.InOutQuad)
                .Travel(8, 19, 0.56f).Travel(35, 47, -0.10f)
                .Hit(20, 25, Blade, 7, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 24, hitstop: 7, shake: 0.18f, radius: 0.10f, postureMul: 1.15f)
                .Vector(StrikeVector.Mid)
                .Gust(20, new Vector2(8f, -6f), 0.16f).Fx(18, 26, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword().Cancel(33);

            strungUp = new MoveDef(KasaneAbilities.StrungUp, "Strung Up", 62)
                .Key(9, Low().HandN(-0.24f, 0.86f).HandF(0.04f, 1.20f).Blade(132f), Ease.OutQuad)
                .Key(17, Low().HandN(-0.26f, 0.86f).HandF(0.04f, 1.20f).Blade(132f))
                .Key(20, Drive().HandN(0.56f, 1.092f).HandF(-0.06f, 1.12f).Blade(140f), Ease.OutExpo)
                .Key(22, Drive().HandN(0.56f, 1.092f).HandF(-0.06f, 1.12f).Blade(140f))
                .Key(27, Tall().Hip(0.05f, -0.05f, 2f).HandN(0.30f, 1.62f).HandF(-0.06f, 1.16f).Blade(140f), Ease.InQuad)
                .Key(36, Tall().Hip(0.05f, -0.05f, 2f).HandN(0.28f, 1.64f).HandF(-0.06f, 1.16f).Blade(140f))
                .Key(62, Balance(), Ease.InOutQuad)
                .Chain(5, 0.42f, -90f, bow: 0.10f)
                .Chain(17, 0.46f, -150f, bow: 0.12f)
                .Chain(20, 1.14f, 0f, e: Ease.OutExpo)
                .Chain(22, 1.16f, 8f)
                .Chain(27, 1.20f, 62f, e: Ease.Linear)
                .Chain(40, 0.80f, 20f, bow: -0.12f)
                .Chain(54, 0.38f, -70f)
                .Hit(20, 27, Blade, 6, HitLevel.High, new Vector2(-1.6f, -4.5f), stun: 24, hitstop: 8, shake: 0.20f, heavy: true, radius: KasaneAbilities.HeadCast)
                .ChainWhip(0.25f).Vector(StrikeVector.Upward)
                .Gust(20, new Vector2(5f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(19, 19, FxKind.Dust).Sword();

            KasaneAbilities.Beats(tally, 16);
            KasaneAbilities.Beats(upstroke, 16);
            KasaneAbilities.Beats(debit, 17);
            KasaneAbilities.Beats(strungUp, 17);

            // a hook that lands, or is stopped, runs on; the second blow has a windup of its own
            tally.chain[Btn.S] = upstroke;
            debit.chain[Btn.K] = strungUp;
        }

        /// <summary>He has settled into "Balanced Accounts". Until its entry begins the chain is still on his arm and his buttons play the moves of the first phase: none is ever empty.</summary>
        static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            if (Settled(self)) return b switch
            {
                Btn.P or Btn.S => dy > 0 ? strungUp : dy < 0 ? Art(KasaneAbilities.DeadWeight) : debit,
                Btn.K => dy < 0 ? Art(KasaneAbilities.DeadWeight) : strungUp,
                _ => null,
            };
            return b switch
            {
                Btn.P or Btn.S => dy > 0 ? upstroke : dy < 0 ? Art(KasaneAbilities.DottedLine) : tally,
                Btn.K => Art(KasaneAbilities.DottedLine),
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { tally, upstroke, debit, strungUp };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // one entry, and he looks at what it did
                new AttackPattern("tally", Tally, new PatternStep(Btn.P)),
                new AttackPattern("tally and up", TallyUp, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("dotted line", Line, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish line", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
                new AttackPattern("wake line", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
            }
            : new[]
            {
                // the sickle and the weight by turns
                new AttackPattern("debit and credit", Both, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K)),
                new AttackPattern("debit", Debit, new PatternStep(Btn.P)),
                new AttackPattern("strung up", Sling, new PatternStep(Btn.K)),
                new AttackPattern("dead weight", Weight, new PatternStep(Btn.K, vertical: -1)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish weight", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
                new AttackPattern("wake weight", t.wake, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Tally = new(3f, 1.9f, 50), TallyUp = new(2f, 1.6f, 90), Line = new(2f, 1.15f, 90),
            Both = new(3f, 1.7f, 80), Debit = new(2.5f, 2.0f, 50), Sling = new(2f, 2.3f, 90), Weight = new(1.5f, 1.15f, 110);
    }
}
