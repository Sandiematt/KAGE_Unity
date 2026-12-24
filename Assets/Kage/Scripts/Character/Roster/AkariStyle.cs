using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's fight (ADR-0012 foe style; spec §4 strings, §7 rhythm and reads): only her fans, her petals and her ninjutsu. Every move she plays is one
    /// of her abilities pressed by a rule here (the shared AI never picks one: their <c>when</c> is false); the shared AI keeps her guard and parry.
    /// <list type="bullet">
    /// <item><b>Press and rest</b> (by phase): she presses for 3.4–6.4 s (signatures and strings), then rests .35–1.1 s, opening the gap to 280 px and
    /// trying a ranged ability on a .9 roll. In phase I two hits on her within 1.2 s while pressing cut the press short; from phase II they don't.</item>
    /// <item><b>Reads</b> (every frame): a guard held .5 s within 560 px → .7 roll: Lotus Prison (phase II on, past 90 px), Ashibari, the Hazy Moon
    /// (phase II on, .5), Spring Gale (60–320 px, .6), Utsusemi; Kage in the air → Rising Bloom within 160 px, Skyward Bloom from 300 to 560 px,
    /// Sky Petals (.7) between, and the bloom there when the darts are spent; the same blow of his three times → Kawarimi (one .9 roll a blow); after her evade, the Utsusemi cross behind him on the phase's
    /// roll (one a dodge).</item>
    /// <item><b>Evade</b> (<see cref="ReadBlow"/>): a blow of his within 230 px → the back step on the phase's evade roll and cooldown; else the phase's
    /// parry roll, higher for every time he has just thrown the same blow.</item>
    /// <item><b>No free hits</b> (2026-12-15, owner: "make it hard"; docs/akari-fans-combat.md, "Difficulty"): a blow of his that is spent within her reach is
    /// punished on the phase's roll, once a blow; a Kage who mashes meets her crossed fans and the cut behind them; out of a hit she answers at once, with
    /// the cross behind him, the crossed fans or a Shadow Flip, never the same one twice running; a third blow in a row is her substitution
    /// (<see cref="AkariFight.KawarimiAfterHits"/>). While he is down she swings at nothing: she lays the ground he gets up on.</item>
    /// <item><b>Follow-ups</b>: a Kage she launched is met in the air. A corner is hers: out of her own with the cross, his laid with Withered Bloom or
    /// a Petal Storm (phase II on).</item>
    /// <item><b>Strings</b> (§4's table, weighted, by phase): a gem tell, two to four fan cuts with their authored waits, then a back dash, a beat for
    /// the follow-up after a launcher, or (phase II on) a guess: low, overhead (behind its own gem glint) or behind him. Her fan arts ride here too:
    /// Spring Gale, the Hazy Moon (phase II on, alone or after a probe) and the Peony Wheel (phase III); close in, when no signature is picked and
    /// the walks to an unshown signature did not go, the moon (phase II on) and the wheel (phase III) come before the strings, and from mid range
    /// she closes behind Spring Gale (.35) instead of walking in bare (AkariFight.FanArts.cs).</item>
    /// <item><b>Signatures</b>: tried first on most decisions (.8 rising to .95 by phase). A signature not yet shown this phase weighs ten times
    /// a shown one. After 20 s, fresh signatures take priority and she steps into range for them (her
    /// effects carry the fight; 2026-12-06, owner: her designed effects were rarely seen). Mirror of Petals weighs extra in the Requiem. Range and
    /// cooldown still apply.</item>
    /// <item>A catch-all spacing rule keeps her at about 200 px, so a decision always ends in a rule of hers.</item>
    /// </list>
    /// </summary>
    public sealed class AkariStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        static float M(double px) => AkariFight.M(px);
        static int F(double s) => AkariFight.F(s);

        // ---- the phase table (spec §7, retuned 2026-12-06 so her kit carries the fight and she outclasses Raikon, and 2026-12-15 for the owner's
        // "make it hard"): press, rest, string roll, signature roll, evade roll and cooldown, the cross after an evade
        static readonly float[] PressMin = { 3.4f, 4.2f, 5.0f }, PressMax = { 4.4f, 5.4f, 6.4f };
        static readonly float[] RestMin = { 0.7f, 0.5f, 0.35f }, RestMax = { 1.1f, 0.8f, 0.55f };
        static readonly float[] StringRoll = { 0.55f, 0.6f, 0.65f };
        static readonly float[] SignatureRoll = { 0.8f, 0.85f, 0.9f, 0.95f };
        /// <summary>
        /// The cross after her evade is one roll a dodge (2026-12-21: it re-rolled every free frame for half a second, so .6 was nearly always); the
        /// table is raised so she still crosses most of the time, and now says how often.
        /// </summary>
        static readonly float[] EvadeRoll = { 0.5f, 0.58f, 0.66f }, EvadeCd = { 1.4f, 1.15f, 0.95f }, CrossAfterEvade = { 0.75f, 0.85f, 0.92f };
        /// <summary>Kawarimi against the same blow again: one roll a blow of his (it rolled on each of his first three frames).</summary>
        const float KawarimiRoll = 0.9f;
        /// <summary>The back dash's frames (LocomotionTuning.backDashFrames, 15) and one: an ability pressed inside a dash is dropped.</summary>
        const int BackDashWait = 16;
        /// <summary>The parry roll against a blow she read and did not step from, plus this much for each time he threw it in his last four.</summary>
        static readonly float[] ParryRoll = { 0.24f, 0.32f, 0.4f };
        const float ParryPerRepeat = 0.12f, ParryCap = 0.65f;
        /// <summary>The attacks in the reader's four seconds that bring her fans up against him (ordinary play is about six).</summary>
        const int CoverMash = 5;
        /// <summary>The punish of a spent blow (one roll a blow), the answer out of a hit (one roll a hit) and the crossed fans against a masher.</summary>
        static readonly float[] PunishRoll = { 0.6f, 0.75f, 0.9f }, AnswerRoll = { 0.6f, 0.75f, 0.9f }, CoverRoll = { 0.5f, 0.6f, 0.7f };
        /// <summary>A signature not yet shown this phase weighs this many times a shown one, and she walks into its band to play it.</summary>
        const float UnshownWeight = 10f;
        /// <summary>How often the moon and the wheel are thought of while a signature he has not seen is ready.</summary>
        const float WhileFresh = .3f;
        /// <summary>The rest's one ranged try from distance.</summary>
        const float RestRangedChance = 0.9f;

        public const string BoundRule = "Kage bound in her lotus: she waits for it to close";
        public const string GuardLotusRule = "a held guard: Lotus Prison";
        public const string GuardSweepRule = "a held guard: Ashibari under it";
        public const string GuardCrossRule = "a held guard: Utsusemi behind it";
        public const string KawarimiRule = "the same blow again: Kawarimi";
        public const string PressureCrossRule = "quick follow-up: slip through and cut back";
        public const string PressureStepRule = "quick follow-up: back step and return";
        public const string RiseRule = "Kage in the air, close: Rising Bloom";
        public const string KiteRule = "Kage in the air, further: Skyward Bloom";
        public const string GuardMoonRule = "a held guard: the Hazy Moon";
        public const string GuardGaleRule = "a held guard: Spring Gale";
        public const string WheelRule = "press, close: the Peony Wheel";
        public const string MoonRule = "press, close: the Hazy Moon";
        public const string GaleRule = "press, mid range: Spring Gale";
        public const string SkyRule = "Kage in the air: Sky Petals";
        public const string CrossAfterEvadeRule = "after her evade: the Utsusemi cross";
        public const string RestOpenRule = "rest: opens the gap";
        public const string RestRangedRule = "rest: a ranged ability from distance";
        public const string RestHoldRule = "rest: holds, fans spread";
        public const string PunishRule = "his blow spent: fan3 into fan4";
        public const string WaitOutRule = "his blow read: she waits it out";
        public const string PunishRiseRule = "his blow spent: Rising Bloom";
        public const string PunishStepRule = "his blow spent, a step away: the stepping cut";
        public const string AnswerCrossRule = "out of a hit: the Utsusemi cross";
        public const string AnswerCoverRule = "out of a hit: the crossed fans";
        public const string AnswerFlipRule = "out of a hit: Shadow Flip";
        public const string DownRule = "Kage down: the ground he gets up on";
        public const string CoverRule = "Kage mashing: the crossed fans";
        public const string JuggleRule = "Kage launched, close: Falling Blossom";
        public const string JuggleLowRule = "Kage launched, low: the falling petal cut";
        public const string JuggleSkyRule = "Kage launched: Sky Petals";
        public const string OwnCornerRule = "her back to the wall: the cross past him";
        public const string CornerTrapRule = "his back to the wall: Withered Bloom round him";
        public const string CornerStormRule = "his back to the wall: a Petal Storm on him";
        public const string WaltzRule = "fan range: the Petal Waltz";
        public const string ApproachRule = "press: closes to fan range";
        public const string SpacingRule = "spacing: about 200 px";
        public const string UnshownInRule = "press: closes into an unshown signature's band";
        public const string UnshownOutRule = "press: opens out to an unshown signature's band";

        /// <summary>
        /// The moves she may play: every move of her fight (normals, signatures, style moves, shifts, the Requiem and their parts) and the shared
        /// footwork and reactions every fighter has (the back step her evade and string endings use, the slide, the get-ups). No family button:
        /// the shared punish is off for her (<see cref="SharedPunish"/>) and her strings are abilities.
        /// </summary>
        public static string[] Moves
        {
            get
            {
                AkariFight.Register();
                var all = new List<string>(AkariFight.AllMoveIds);
                foreach (var id in Shared) if (!all.Contains(id)) all.Add(id);
                return all.ToArray();
            }
        }

        /// <summary>The shared footwork and reactions (KatanaMoves' ids, every family's): the back step, the slide and the two get-ups.</summary>
        static readonly string[] Shared = { "backflip", "roll", "getUp", "getUpFront" };

        // ---- the strings (spec §4): steps, band (JS px), weight, the first phase that has it
        sealed class Str
        {
            public string name; public StyleResponse response; public float near, far, weight; public int from, to = 3;
            public Guess guess;
            /// <summary>
            /// The ability the string hangs on (the one it ends on, or the cooldown ability inside it): one on its cooldown would leave the string
            /// hanging or skip its point, so it is not picked.
            /// </summary>
            public string end;
        }

        /// <summary>How a mixed string ends: under a standing guard, over a crouching one, or behind either.</summary>
        enum Guess { None, Low, Overhead, Cross }

        static readonly Str[] Strings = BuildStrings();

        static Str[] BuildStrings()
        {
            StyleStep A(string id) => StyleStep.Ability(id);
            StyleStep W(double s) => StyleStep.Wait(F(s));
            var back = StyleStep.Dash(-1);
            var beat = W(0.4);          // after a launcher: the follow-up in the air cuts into it
            var all = new List<Str>
            {
                new() { name = "Probe and withdraw", near = 0, far = 175, weight = 2f, from = 0, to = 0,
                    response = StyleResponse.String(A(AkariFight.TellId), A(AkariFight.Fan1Id), A(AkariFight.Fan2Id), back) },
                new() { name = "Rise, hesitate, descend", near = 0, far = 175, weight = 1.6f, from = 0,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan3Id), W(0.3), A(AkariFight.Fan2DiagDownId), back) },
                new() { name = "Advancing crosscut", near = 150, far = 300, weight = 1.4f, from = 0, to = 0,
                    response = StyleResponse.String(A(AkariFight.TellId), StyleStep.Walk(1, 8), A(AkariFight.Fan1FwdId), A(AkariFight.Fan2Id), back) },
                new() { name = "Utsusemi", near = 110, far = 360, weight = 1.2f, from = 0,
                    response = StyleResponse.Ability(AkariFight.UtsusemiId) },
                // the return is fan2, not the falling petal cut: that knocked him down and the launcher passed over him (2026-12-21)
                new() { name = "Return cut into rising diagonal", near = 0, far = 175, weight = 2.2f, from = 1,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan1Id), A(AkariFight.Fan2Id), W(0.24), A(AkariFight.Fan4DiagUpId), beat) },
                new() { name = "High feint and falling cut", near = 0, far = 175, weight = 1.4f, from = 1,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan4Id), W(0.28), A(AkariFight.Fan1Id), A(AkariFight.Fan2DiagDownId), back) },
                new() { name = "Sweep, reverse and rise", near = 0, far = 175, weight = 2.4f, from = 2, end = AkariFight.AshibariId,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.AshibariId), A(AkariFight.Fan2Id), W(0.22), A(AkariFight.Fan3UpId), beat) },
                // the fan arts (AkariFight.FanArts.cs): the gale from mid range, the moon's high/low guess (alone, or after a probe) and the wheel
                new() { name = "Spring Gale", near = 60, far = 320, weight = 1.2f, from = 0, end = AkariFight.SpringGaleId,
                    response = StyleResponse.Ability(AkariFight.SpringGaleId) },
                new() { name = "Hazy Moon", near = 0, far = 190, weight = 1.6f, from = 1, end = AkariFight.HazyMoonId,
                    response = StyleResponse.Ability(AkariFight.HazyMoonId) },
                new() { name = "Probe into the Hazy Moon", near = 0, far = 175, weight = 1.0f, from = 1, end = AkariFight.HazyMoonId,
                    response = StyleResponse.String(A(AkariFight.TellShortId), A(AkariFight.Fan1Id), A(AkariFight.HazyMoonId)) },
                new() { name = "Peony Wheel", near = 0, far = 200, weight = 1.8f, from = 2, end = AkariFight.PeonyWheelId,
                    response = StyleResponse.Ability(AkariFight.PeonyWheelId) },
            };
            // from phase II the probe and the crosscut end in a guess instead of the back step: the same two cuts, then under his guard (36 %), over
            // it (36 %) or behind it (28 %). Each ending has a tell he can read: the sweep's crouch, the cross's crouch, and a gem glint before the
            // overhead (the falling petal cut strikes on its fourth frame: bare, it was a knockdown nobody could see coming; 2026-12-21)
            void Mixed(string name, double near, double far, float weight, params StyleStep[] opening)
            {
                void End(Guess guess, float share, string id, StyleStep? lead, params StyleStep[] tail)
                {
                    var steps = new List<StyleStep>(opening);
                    if (lead.HasValue) steps.Add(lead.Value);
                    steps.Add(A(id));
                    steps.AddRange(tail);
                    all.Add(new Str { name = $"{name}: {guess}", near = (float)near, far = (float)far, weight = weight * share, from = 1, guess = guess, end = id,
                        response = StyleResponse.String(steps.ToArray()) });
                }
                End(Guess.Low, .36f, AkariFight.AshibariId, null, beat);
                End(Guess.Overhead, .36f, AkariFight.Fan2DiagDownId, A(AkariFight.TellShortId), back);
                End(Guess.Cross, .28f, AkariFight.UtsusemiId, null);
            }
            Mixed("Probe", 0, 175, 2.4f, A(AkariFight.TellId), A(AkariFight.Fan1Id), A(AkariFight.Fan2Id));
            Mixed("Crosscut", 150, 300, 1.7f, A(AkariFight.TellId), StyleStep.Walk(1, 8), A(AkariFight.Fan1FwdId), A(AkariFight.Fan2Id));
            return all.ToArray();
        }

        /// <summary>Her signatures in pick order (phase I, II, III); the ranged ones are what a rest may try from distance.</summary>
        static readonly string[] Signatures = Concat(AkariFight.PhaseISignatures, AkariFight.PhaseIISignatures, AkariFight.PhaseIIISignatures);
        static readonly HashSet<string> Ranged = new()
        {
            AkariFight.PoisonKunaiId, AkariFight.ReturningBloomId, AkariFight.KunaiFanId, AkariFight.PetalStormId, AkariFight.PoisonTrapId,
            AkariFight.PetalTornadoId, AkariFight.LotusBindId,
            AkariFight.FoldingSkyId,
        };

        static string[] Concat(params string[][] parts)
        {
            var l = new List<string>();
            foreach (var p in parts) l.AddRange(p);
            return l.ToArray();
        }

        // ---- per fighter state (a style is made once per fighter)
        bool _pressing = true;
        int _switchAt = -1;
        int _evadeReadyAt, _evadedAt = -9999;
        int _guardSince = -1, _guardReadAt = -9999;
        bool _guardRead;
        float _lastHealth = -1f;
        int _lastHitAt = -9999;
        bool _rangedTried;
        int _frame = -1;
        string _sigPick, _restPick;
        int _strPick = -1, _unshown = 2;
        // one roll per blow of his, one per hit on her, one per dodge of hers
        MoveDef _readMove, _kawarimiMove;
        int _kawarimiFrame, _crossRolledFor = -9999;
        bool _kawarimiRoll, _crossAfter;
        int _readFrame, _hurtAt = -9999, _answeredHurt = -9999, _answerAt = -1;
        bool _punish;
        Answer _answer, _lastAnswer;

        /// <summary>What she does on the first frame she is free after a hit.</summary>
        enum Answer { None, Cross, Cover, Flip }

        public AkariStyle()
        {
            // ---- every frame: the bind, the guard read, Kawarimi, anti-air, the cross after an evade
            Rule(BoundRule, StyleResponse.String(StyleStep.Wait(10)))
                .When(v => Update(v) && v.Kage.IsBound && v.Kage.BoundBy == v.Self).EveryFrame();

            Rule(GuardLotusRule, StyleResponse.Ability(AkariFight.LotusBindId))
                .When(v => GuardRead(v) && v.Phase >= 1 && v.Distance > M(90) && v.Distance <= M(880)).EveryFrame();
            Rule(GuardSweepRule, StyleResponse.Ability(AkariFight.AshibariId))
                .When(v => GuardRead(v) && v.Distance <= M(190)).EveryFrame();
            // the sweep on its cooldown: the moon's high/low guess (phase II on), else from mid range the gale that bites his guard
            Rule(GuardMoonRule, StyleResponse.Ability(AkariFight.HazyMoonId))
                .When(v => GuardRead(v) && v.Phase >= 1 && v.Distance <= M(190)).Chance(0.5f).EveryFrame();
            Rule(GuardGaleRule, StyleResponse.Ability(AkariFight.SpringGaleId))
                .When(v => GuardRead(v) && v.Distance >= M(60) && v.Distance <= M(320)).Chance(0.6f).EveryFrame();
            Rule(GuardCrossRule, StyleResponse.Ability(AkariFight.UtsusemiId))
                .When(v => GuardRead(v) && v.Distance <= M(360)).EveryFrame();

            // Phase I anticipates the follow-up from the rhythm. Save the substitution for a true combo.
            Rule(PressureCrossRule, StyleResponse.Ability(AkariFight.UtsusemiEvadeId))
                .KageCornered(false).When(QuickFollowUp).EveryFrame();
            // the wait lets the back dash end: an ability pressed inside the dash was dropped, so the return cut never came (2026-12-21)
            Rule(PressureStepRule, StyleResponse.String(StyleStep.Dash(-1), StyleStep.Wait(BackDashWait), StyleStep.Ability(AkariFight.Fan1FwdId)))
                .When(QuickFollowUp).Cooldown(60).EveryFrame();

            Rule(KawarimiRule, StyleResponse.Ability(AkariFight.KawarimiId))
                .When(v => Update(v) && v.Kage.IsAttacking && v.Kage.move != null && v.Kage.moveFrame <= 3 && v.Distance <= M(400)
                           && v.Reader.Repeats(v.Kage.move.id, 3) >= 2 && KawarimiRead(v))
                .EveryFrame();

            // the scoops rise almost straight up: past 160 px they pass under a jump (2026-12-21: the rule reached 215 px), so the thrown bloom takes it
            Rule(RiseRule, StyleResponse.Ability(AkariFight.RisingBloomId))
                .KageAirborne().Within(0f, M(160)).When(v => Update(v) && !Juggled(v.Kage)).EveryFrame();
            // a jump from far off (300 px on) meets the thrown bloom; nearer, the darts, and the bloom when they are spent. With delayed reads the
            // first anti-air rule that could fire spends the jump's read, so the bloom takes no roll of its own and never stands ahead of the darts
            // in their own range
            Rule(KiteRule, StyleResponse.Ability(AkariFight.SkywardBloomId))
                .KageAirborne().Within(M(300), M(560)).When(v => Update(v) && !Juggled(v.Kage)).EveryFrame();
            Rule(SkyRule, StyleResponse.Ability(AkariFight.SkyPetalsId))
                .KageAirborne().Within(M(140), M(460)).When(v => Update(v) && !Juggled(v.Kage)).Chance(0.7f).Cooldown(30).EveryFrame();
            Rule(KiteRule + " (the darts spent)", StyleResponse.Ability(AkariFight.SkywardBloomId))
                .KageAirborne().Within(M(160), M(300)).When(v => Update(v) && !Juggled(v.Kage)).EveryFrame();

            // ---- every frame: no free hits. A launched Kage is met in the air, a spent blow of his is punished, and out of a hit she answers at once
            Rule(JuggleRule, StyleResponse.Ability(AkariFight.FanAirId))
                .Within(0f, M(200)).When(v => Update(v) && AirLeft(v) >= 17).Cooldown(50).EveryFrame();
            Rule(JuggleLowRule, StyleResponse.Ability(AkariFight.Fan2DiagDownId))
                .Within(0f, M(175)).When(v => Update(v) && AirLeft(v) >= 7).Cooldown(50).EveryFrame();
            Rule(JuggleSkyRule, StyleResponse.Ability(AkariFight.SkyPetalsId))
                .Within(M(200), M(460)).When(v => Update(v) && AirLeft(v) >= 20).Cooldown(50).EveryFrame();
            Rule(PunishRiseRule, StyleResponse.Ability(AkariFight.RisingBloomId))
                .Within(0f, M(180)).When(Opening).EveryFrame();
            Rule(PunishRule, StyleResponse.String(StyleStep.Ability(AkariFight.Fan3Id), StyleStep.Ability(AkariFight.Fan4Id)))
                .Within(0f, M(175)).When(Opening).EveryFrame();
            Rule(PunishStepRule, StyleResponse.String(StyleStep.Ability(AkariFight.Fan1FwdId), StyleStep.Ability(AkariFight.Fan2Id)))
                .Within(M(175), M(290)).When(Opening).EveryFrame();
            Rule(AnswerCrossRule, StyleResponse.Ability(AkariFight.UtsusemiEvadeId))
                .When(v => AnswerOf(v) == Answer.Cross).EveryFrame();
            Rule(AnswerCoverRule + " into Rising Bloom", Behind(16, true))
                .When(v => AnswerOf(v) == Answer.Cover && Off(v, AkariFight.RisingBloomId)).EveryFrame();
            Rule(AnswerCoverRule, Behind(16, false))
                .When(v => AnswerOf(v) == Answer.Cover).EveryFrame();
            Rule(AnswerFlipRule, StyleResponse.Ability(AkariFight.ShadowFlipId))
                .When(v => AnswerOf(v) == Answer.Flip).EveryFrame();

            Rule(CrossAfterEvadeRule, StyleResponse.Ability(AkariFight.UtsusemiEvadeId))
                .Within(0f, M(230)).When(v => Update(v) && Now(v) - _evadedAt < 30 && CrossAfterEvadeRead(v)).EveryFrame();
            Rule(CrossAfterEvadeRule + " (from further)", StyleResponse.Ability(AkariFight.UtsusemiId))
                .Within(M(230), M(380)).When(v => Update(v) && Now(v) - _evadedAt < 30 && CrossAfterEvadeRead(v)).EveryFrame();

            // ---- he is swinging and she has read it: she starts nothing into the blow, so its recovery is hers (the punish cuts into this wait)
            Rule(WaitOutRule, StyleResponse.String(StyleStep.Wait(3))).Within(0f, M(290)).When(v => Reads(v) && !Spent(v.Kage));

            // ---- he is down, where nothing of hers can touch him: a trap, a storm or the falling needles where he will stand, else she walks to fan
            // range and waits for him. A signature he has not seen yet goes before a repeat: his fall is the time to open the gap for it, or to cast it
            Rule(DownRule + " (room)", StyleResponse.DashOut()).When(v => Down(v) && NeedsRoom(v)).Cooldown(20);
            foreach (var id in new[] { AkariFight.PoisonTrapId, AkariFight.PetalStormId, AkariFight.FoldingSkyId })
            {
                string sid = id;
                Rule(DownRule + ": " + sid, StyleResponse.Ability(sid))
                    .When(v => Down(v) && !Fresh(v) && InPool(v, sid) && Ready(v, sid, out _) && (sid != AkariFight.PoisonTrapId || TrapsOut(v) == 0)).Chance(0.7f);
            }
            Rule(DownRule + " (in)", StyleResponse.StepIn(8)).Within(M(200), 99f).When(v => Down(v) && !Fresh(v));
            Rule(DownRule + " (hold)", StyleResponse.String(StyleStep.Wait(6))).When(v => Down(v) && !Fresh(v));

            // ---- pressing or resting: the corners, and the crossed fans against a masher
            Rule(OwnCornerRule, StyleResponse.Ability(AkariFight.UtsusemiId))
                .OwnCornered().Within(0f, M(380)).When(Update).Chance(0.6f).Cooldown(60);
            Rule(CornerTrapRule, StyleResponse.Ability(AkariFight.PoisonTrapId))
                .KageCornered().Within(M(100), M(800)).When(v => Update(v) && v.Phase >= 1 && !Fresh(v) && TrapsOut(v) == 0).Chance(0.5f).Cooldown(300);
            Rule(CornerStormRule, StyleResponse.Ability(AkariFight.PetalStormId))
                .KageCornered().Within(0f, M(900)).When(v => Update(v) && v.Phase >= 1 && !Fresh(v)).Chance(0.5f).Cooldown(300);
            Rule(CoverRule + " into Rising Bloom", Behind(20, true))
                .KageMashing(CoverMash).Within(0f, M(185)).When(v => Update(v) && !NeedsRoom(v) && Off(v, AkariFight.RisingBloomId) && v.Chance(CoverRoll[Tier(v)] * v.Edge)).Cooldown(60);
            Rule(CoverRule, Behind(20, false))
                .KageMashing(CoverMash).Within(0f, M(185)).When(v => Update(v) && !NeedsRoom(v) && v.Chance(CoverRoll[Tier(v)] * 0.5f * v.Edge)).Cooldown(60);

            // ---- rest: open the gap, maybe a ranged try, else hold
            Rule(RestOpenRule, StyleResponse.DashOut())
                .Within(0f, M(200)).When(v => Update(v) && !_pressing).Cooldown(20);
            Rule(RestOpenRule + " (walk)", StyleResponse.StepOut(14))
                .Within(0f, M(280)).When(v => Update(v) && !_pressing);
            foreach (var id in Signatures)
            {
                if (!Ranged.Contains(id)) continue;
                string sid = id;
                Rule(RestRangedRule + ": " + sid, StyleResponse.Ability(sid))
                    .When(v => Update(v) && !_pressing && RestRanged(v) == sid).AtOwnRisk();
            }
            Rule(RestHoldRule, StyleResponse.String(StyleStep.Wait(14)))
                .When(v => Update(v) && !_pressing);

            // ---- press: the signatures, the strings, the waltz
            foreach (var id in Signatures)
            {
                string sid = id;
                Rule("press: " + sid, StyleResponse.Ability(sid)).When(v => Update(v) && _pressing && SigPick(v) == sid).AtOwnRisk();
            }
            // a signature not shown this phase is ready but out of its band: she walks into the band to play it
            Rule(UnshownInRule, StyleResponse.StepIn(14)).When(v => Update(v) && _pressing && Unshown(v) > 0).Chance(0.75f);
            // a Kage who chases her down never lets a walk open the gap for her long throws: she dashes out
            Rule(UnshownOutRule, StyleResponse.DashOut()).When(v => Update(v) && _pressing && Unshown(v) < 0).Chance(0.75f).Cooldown(30);
            Rule(UnshownOutRule + " (walk)", StyleResponse.StepOut(14)).When(v => Update(v) && _pressing && Unshown(v) < 0).Chance(0.75f);
            // close in, no signature picked, and the walks to an unshown signature's band (asked first) did not go: the Hazy Moon from phase II, the
            // Peony Wheel in phase III. Not once fresh signatures wait (Fresh), so they take nothing from her long-range signatures; but one of
            // those waits most of the time against a Kage who never lets her go, and now and then the two go first
            Rule(WheelRule, StyleResponse.Ability(AkariFight.PeonyWheelId))
                .Within(0f, M(190)).When(v => Update(v) && _pressing && v.Phase >= 2 && (!Fresh(v) || v.Chance(WhileFresh))).Chance(0.5f);
            Rule(MoonRule, StyleResponse.Ability(AkariFight.HazyMoonId))
                .Within(0f, M(185)).When(v => Update(v) && _pressing && v.Phase >= 1 && (!Fresh(v) || v.Chance(WhileFresh))).Chance(0.5f);
            // from mid range she closes behind the gust instead of walking in bare
            Rule(GaleRule, StyleResponse.Ability(AkariFight.SpringGaleId))
                .Within(M(150), M(320)).When(v => Update(v) && _pressing && !Fresh(v)).Chance(0.35f);
            for (int i = 0; i < Strings.Length; i++)
            {
                int si = i;
                Rule("press: " + Strings[si].name, Strings[si].response).When(v => Update(v) && _pressing && StrPick(v) == si);
            }
            Rule(WaltzRule, StyleResponse.Ability(AkariFight.Fan5Id))
                .Within(M(40), M(170)).When(v => Update(v) && _pressing).Chance(0.25f).Cooldown(300);
            Rule(ApproachRule, StyleResponse.StepIn(12))
                .Within(M(175), 99f).When(v => Update(v) && _pressing);

            // ---- the catch-all: about 200 px
            Rule(SpacingRule, StyleResponse.StepOut(8)).Within(0f, M(120));
            Rule(SpacingRule + " (in)", StyleResponse.StepIn(8)).Within(M(240), 99f);
            Rule(SpacingRule + " (hold)", StyleResponse.String(StyleStep.Wait(8)));
        }

        // ---------------------------------------------------------------------------------------------- the defensive read
        // The launcher in a sword string can arrive while she is still reeling from the first cut.
        // Recognise its repeated opener after a knockdown as well as a run of quick attacks.
        static bool Pressure(ActTwoReader reader, MoveDef move) =>
            reader.AttacksWithin(54) >= 2 || (reader.AttacksWithin(180) >= 4 && reader.Repeats(move.id, 4) > 0);

        // If she was committed when the flurry caught her, pay for the hit and slip the next cut.
        // Shares Utsusemi's cooldown with the neutral dodge. A lone multi-hit move cannot trigger it.
        internal static bool CanSlipPressure(Fighter self, HitInfo hit)
        {
            var k = self.opponent;
            return hit.origin == HitOrigin.Melee && hit.attacker == k && AkariFight.PhaseOf(self) == 0 &&
                   self.input is AIInputSource { passive: false, Style: AkariStyle } ai &&
                   k != null && k.InAttackMove && k.Grounded && !k.move.HasProjectile && k.move.hits.Count > 0 &&
                   Pressure(ai.Reader, k.move) && Mathf.Abs(self.Pos.x - k.Pos.x) <= M(230) && !AIInputSource.WallBehind(k, self);
        }

        // Count actual attacks, not button presses or windows of a single move. She has to be free,
        // on her feet and in reach. A pause resets the read and the return cut has normal recovery.
        static bool QuickFollowUp(StyleView v)
        {
            var k = v.Kage;
            var hit = v.Reader.CurrentWindow;
            return v.Phase == 0 && v.Self.Grounded && k.Grounded && hit != null && !k.move.HasProjectile &&
                   Pressure(v.Reader, k.move) && k.TicksUntil(hit.from) <= ActTwoReader.DodgeLead &&
                   k.InStrikeRange(k.move, hit, v.Self, v.Distance);
        }

        /// <summary>
        /// A blow of his within 230 px: the back step on the phase's evade roll (its cooldown), else the phase's parry roll, raised by every time the same
        /// blow is in his last four (a Kage who finds one good cut and keeps throwing it feeds her), else the shared profile's guard.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            Update(v);
            int now = Now(v), t = Tier(v);
            if (v.Distance <= M(230) && now >= _evadeReadyAt && v.Chance(EvadeRoll[t] * v.Edge))
            {
                _evadeReadyAt = now + F(EvadeCd[t]);
                _evadedAt = now;
                return BlowRead.Dodge;
            }
            float parry = Mathf.Min(ParryCap, ParryRoll[t] + ParryPerRepeat * v.Reader.Repeats(blow.id, 4));
            return v.Chance(parry * v.Edge) ? BlowRead.Parry : BlowRead.Pass;
        }

        /// <summary>A parried blow is answered at once: the counter cut.</summary>
        public override StyleResponse AfterParry(StyleView v) => StyleResponse.Ability(AkariFight.FanCounterId);

        /// <summary>She slips out of a string she knows, behind him if she can. On guard for the next one she evaded a third as often.</summary>
        public override bool StepsAside => true;
        // past him and cut; only while that is on its cooldown, the fan in his face before he is near enough to swing
        static readonly StyleResponse[] Through = { StyleResponse.Ability(AkariFight.UtsusemiEvadeId) },
            Fanned = { StyleResponse.String(StyleStep.Ability(AkariFight.Fan1FwdId), StyleStep.Ability(AkariFight.Fan2Id)) };
        public override IReadOnlyList<StyleResponse> Slips(StyleView v) => Off(v, AkariFight.UtsusemiEvadeId) ? Through : Fanned;

        /// <summary>Nor does she stand and cast while he walks up to her, unless it is something he has not seen (<see cref="SigPick"/>).</summary>
        public override bool PicksItsMoment => true;

        /// <summary>Her strings are exactly the presses above: no shared jump-follow or chain link.</summary>
        public override bool SharedFollowUps => false;
        public override bool SharedPunish => false;      // her punishes are her own rules, never the family's jab

        /// <summary>The bind, the guard read, the punish, the follow-up and the anti-air may cut into a standalone walk or wait.</summary>
        public override bool ReactDuringFootwork => true;

        // ---------------------------------------------------------------------------------------------- bookkeeping (once a frame)
        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;
        static int Tier(StyleView v) => Mathf.Clamp(v.Phase, 0, 2);
        static bool Juggled(Fighter k) => k.state is FState.Hitstun or FState.Launched or FState.Down;
        /// <summary>His attack is past its last active frame (in recovery): the punish window.</summary>
        static bool Spent(Fighter k)
        {
            if (!k.IsAttacking || k.move == null || k.move.hits.Count == 0) return false;
            int last = 0;
            foreach (var w in k.move.hits) last = Mathf.Max(last, w.to);
            return k.moveFrame > last + 2;
        }

        /// <summary>She has read the blow he is in and means to punish it: one roll a blow.</summary>
        bool Reads(StyleView v)
        {
            Update(v);
            var k = v.Kage;
            if (!k.IsAttacking || k.move == null || k.move.hits.Count == 0) { _readMove = null; return false; }
            if (k.move != _readMove || k.moveFrame < _readFrame) _punish = v.Chance(PunishRoll[Tier(v)] * v.Edge);
            _readMove = k.move;
            _readFrame = k.moveFrame;
            return _punish;
        }

        /// <summary>The substitution against the same blow again: one roll for each blow of his (held while the blow is in its first frames).</summary>
        bool KawarimiRead(StyleView v)
        {
            var k = v.Kage;
            if (k.move != _kawarimiMove || k.moveFrame < _kawarimiFrame) _kawarimiRoll = v.Chance(KawarimiRoll * v.Edge);
            _kawarimiMove = k.move;
            _kawarimiFrame = k.moveFrame;
            return _kawarimiRoll;
        }

        /// <summary>The cross after her evade: one roll for each dodge (both distances' rules share it).</summary>
        bool CrossAfterEvadeRead(StyleView v)
        {
            if (_crossRolledFor != _evadedAt)
            {
                _crossRolledFor = _evadedAt;
                _crossAfter = v.Chance(CrossAfterEvade[Tier(v)] * v.Edge);
            }
            return _crossAfter;
        }

        /// <summary>The blow she read is spent, with enough of its recovery left to hit.</summary>
        bool Opening(StyleView v)
        {
            if (!Reads(v) || !Spent(v.Kage) || v.Kage.move.total - v.Kage.moveFrame < 4) return false;
            _answeredHurt = _hurtAt;            // the punish is her answer to the hit she has just taken too
            return true;
        }

        /// <summary>
        /// The first frame she is free after a hit: one roll, then one of the answers that can start from here, never the one she gave last. Held for
        /// that frame (each answer's rule asks it).
        /// </summary>
        Answer AnswerOf(StyleView v)
        {
            Update(v);
            int now = Now(v);
            if (_hurtAt <= _answeredHurt) return _answerAt == now ? _answer : Answer.None;
            _answeredHurt = _hurtAt;
            _answerAt = now;
            _answer = Answer.None;
            if (now - _hurtAt >= 90 || v.Distance > M(230) || !v.Chance(AnswerRoll[Tier(v)] * v.Edge)) return _answer;
            float Open(Answer a, string id, float weight) =>
                a == _lastAnswer || (id != null && !Off(v, id)) ? 0f : weight;
            var weights = new List<float>
            {
                Open(Answer.Cross, AkariFight.UtsusemiEvadeId, 1f), Open(Answer.Cover, null, v.Distance <= M(190) ? 0.9f : 0f), Open(Answer.Flip, AkariFight.ShadowFlipId, NeedsRoom(v) ? 3f : 0.8f),
            };
            int k = Weighted(v, weights);
            if (k >= 0 && weights[k] > 0f) _answer = _lastAnswer = (Answer)(k + 1);
            return _answer;
        }

        /// <summary>
        /// Twenty seconds into the phase a signature he has not seen still waits on distance: the answers that hold her close to him give way to the ones
        /// that open the gap, so a Kage who never lets her go still sees her long throws.
        /// </summary>
        bool NeedsRoom(StyleView v) => Rotating(v) && Unshown(v) < 0;

        /// <summary>Twenty seconds into the phase, or twelve from phase III on, which has more than twice the first one's: what he has not seen yet comes first.</summary>
        static bool Rotating(StyleView v) => v.Self.FramesWithAbilities >= F(v.Phase >= 2 ? 12 : 20);

        /// <summary>A signature of the phase's he has not seen is off its cooldown, whatever the distance.</summary>
        static bool Fresh(StyleView v)
        {
            if (!Rotating(v)) return false;
            foreach (var id in Signatures) if (InPool(v, id) && !v.Self.AbilitySeen(id) && Off(v, id)) return true;
            return false;
        }

        bool Down(StyleView v) => Update(v) && v.Kage.state == FState.Down;

        /// <summary>The frames until a launched Kage reaches the floor (0 when he is not launched): what a follow-up has to land in.</summary>
        static float AirLeft(StyleView v)
        {
            var k = v.Kage;
            if (k.state != FState.Launched || k.rb == null) return 0f;
            float g = Mathf.Max(0.1f, -Physics2D.gravity.y * k.rb.gravityScale), vy = k.rb.linearVelocity.y, h = Mathf.Max(0f, k.Pos.y - v.Self.Pos.y);
            return (vy + Mathf.Sqrt(vy * vy + 2f * g * h)) / g * 60f;
        }

        /// <summary>The crossed fans held <paramref name="frames"/>, then the cut behind them: Rising Bloom, or fan3 into fan4.</summary>
        static StyleResponse Behind(int frames, bool bloom) => bloom
            ? StyleResponse.String(StyleStep.Guard(frames), StyleStep.Ability(AkariFight.RisingBloomId))
            : StyleResponse.String(StyleStep.Guard(frames), StyleStep.Ability(AkariFight.Fan3Id), StyleStep.Ability(AkariFight.Fan4Id));

        /// <summary>The ability is off its cooldown (a string that ends on it would otherwise hang).</summary>
        static bool Off(StyleView v, string id) => v.Self.AbilityReady(AIInputSource.SlotOf(v.Self, id));

        static int TrapsOut(StyleView v) => AkariDirector.Peek(v.Self)?.Traps.Count ?? 0;

        /// <summary>Advances press/rest, the hit count and the guard timer; always true (so it can lead a rule's test).</summary>
        bool Update(StyleView v)
        {
            int now = Now(v);
            if (now == _frame) return true;
            _frame = now;
            _sigPick = null;
            _restPick = null;
            _strPick = -1;
            _unshown = 2;
            _guardRead = false;
            var self = v.Self;
            int t = Tier(v);

            // phase I: two hits within 1.2 s while pressing, a short rest. From phase II hitting her no longer buys one.
            if (_lastHealth >= 0f && self.health < _lastHealth - 0.01f)
            {
                if (t == 0 && _pressing && now - _lastHitAt <= F(1.2)) StartRest(v, Range(v, 0.5f, 0.8f));
                _lastHitAt = _hurtAt = now;
            }
            _lastHealth = self.health;

            // press ↔ rest
            if (_switchAt < 0) _switchAt = now + F(Range(v, PressMin[t], PressMax[t]));
            if (now >= _switchAt)
            {
                if (_pressing) StartRest(v, Range(v, RestMin[t], RestMax[t]));
                else { _pressing = true; _switchAt = now + F(Range(v, PressMin[t], PressMax[t])); }
            }

            // a held guard
            if (v.KageGuarding) { if (_guardSince < 0) _guardSince = now; }
            else _guardSince = -1;
            return true;
        }

        void StartRest(StyleView v, float seconds)
        {
            _pressing = false;
            _rangedTried = false;
            _switchAt = Now(v) + F(seconds);
        }

        /// <summary>A float in [a, b] from the style's rolls (a few halvings of <see cref="StyleView.Chance"/>).</summary>
        static float Range(StyleView v, float a, float b)
        {
            float u = 0f, step = 0.5f;
            for (int i = 0; i < 6; i++, step *= 0.5f) if (v.Chance(0.5f)) u += step;
            return Mathf.Lerp(a, b, u);
        }

        /// <summary>The guard read fires this frame: his guard held .5 s within 560 px, one .7 roll per .75 s of guarding.</summary>
        bool GuardRead(StyleView v)
        {
            Update(v);
            int now = Now(v);
            if (_guardSince < 0 || now - _guardSince < F(0.5) || v.Distance > M(560)) return false;
            if (now - _guardReadAt >= F(0.75))
            {
                _guardReadAt = now;
                _guardRead = v.Chance(0.7f * v.Edge);
            }
            return _guardRead && now == _guardReadAt;
        }

        // ---------------------------------------------------------------------------------------------- the picks
        bool Ready(StyleView v, string id, out AbilityDef def)
        {
            def = AkariFight.Ability(id);
            if (def == null) return false;
            int slot = AIInputSource.SlotOf(v.Self, id);
            if (slot <= 0 || !v.Self.AbilityReady(slot)) return false;
            return v.Distance >= def.range.x && v.Distance <= def.range.y;
        }

        /// <summary>A signature's weight in a pick: its roll, ten times over while it is unshown this phase, and the phase's favourites.</summary>
        static float SignatureWeight(StyleView v, string id, AbilityDef def)
        {
            int phase = v.Phase;
            float weight = Mathf.Max(0.05f, def.chance) * (v.Self.AbilitySeen(id) ? 1f : UnshownWeight);
            // she is rarely this far from a Kage who chases her: what can only be thrown from here goes before what she can show him anywhere
            if (def.range.x >= M(180) && Rotating(v) && !v.Self.AbilitySeen(id)) weight *= 4f;
            if (id == AkariFight.FoldingSkyId) return weight * (1.25f + phase);
            if (id is AkariFight.DemonReelId or AkariFight.NightParadeId) return weight * (phase == 3 ? 5f : 3f);
            if (phase == 1 && id is AkariFight.PetalTornadoId or AkariFight.PetalBurstId or AkariFight.PetalStormId)
                return weight * 4f;
            if (phase >= 2 && id == AkariFight.PetalStormId) return weight * (phase == 3 ? 9f : 3f);
            if (phase == 3 && id == AkariFight.MirrorClonesId) return weight * 3f;
            return weight;
        }

        /// <summary>A signature of the phase's pool (Lotus Prison too, from phase II).</summary>
        static bool InPool(StyleView v, string id) => v.Self.AbilityEnabled(id) && (id != AkariFight.LotusBindId || v.Phase >= 1);

        /// <summary>
        /// She doesn't cast into the cut of a player she has read, but for what he has not seen when it is time to show it (<see cref="Rotating"/>): that is worth a
        /// blow. Without it a masher saw 14 of phase II's 17 signatures in 90 s.
        /// </summary>
        static bool IntoHisCut(StyleView v, string id, AbilityDef def) => !(Rotating(v) && !v.Self.AbilitySeen(id)) &&
            v.Self.input is AIInputSource ai && ai.WouldBeCut(v.Self, v.Kage, v.Distance, def.move);

        /// <summary>The phase's signature roll, then a weighted pick among the ready moves in range.</summary>
        string SigPick(StyleView v)
        {
            if (_sigPick != null) return _sigPick.Length == 0 ? null : _sigPick;
            _sigPick = "";
            if (!v.Chance(SignatureRoll[Mathf.Clamp(v.Phase, 0, 3)])) return null;
            var ids = new List<string>();
            var weights = new List<float>();
            bool rotate = Rotating(v);
            bool fresh = false;
            foreach (var id in Signatures)
            {
                if (!InPool(v, id) || !Ready(v, id, out var def) || IntoHisCut(v, id, def)) continue;
                if (rotate && !fresh && !v.Self.AbilitySeen(id))
                {
                    ids.Clear();
                    weights.Clear();
                    fresh = true;
                }
                if (fresh && v.Self.AbilitySeen(id)) continue;
                ids.Add(id);
                weights.Add(SignatureWeight(v, id, def));
            }
            // Leave room for the spacing rules even when a familiar long-range cast is ready.
            if (rotate && !fresh && Unshown(v) != 0 && v.Chance(.65f)) return null;
            int k = Weighted(v, weights);
            if (k >= 0) _sigPick = ids[k];
            return _sigPick.Length == 0 ? null : _sigPick;
        }

        /// <summary>The string of this decision (or -1): the phase's string roll, then a weighted pick among the strings in band.</summary>
        int StrPick(StyleView v)
        {
            if (_strPick != -1) return _strPick;
            _strPick = -2;
            if (!v.Chance(StringRoll[Tier(v)])) return _strPick;
            var idx = new List<int>();
            var weights = new List<float>();
            for (int i = 0; i < Strings.Length; i++)
            {
                var s = Strings[i];
                if (v.Phase < s.from || v.Phase > s.to || v.Distance < M(s.near) || v.Distance > M(s.far)) continue;
                if (!s.response.CanStart(v.Self, v.Kage)) continue;
                if (s.end != null && !Off(v, s.end)) continue;
                idx.Add(i);
                weights.Add(s.weight * GuessTilt(v, s.guess));
            }
            int k = Weighted(v, weights);
            if (k >= 0) _strPick = idx[k];
            return _strPick;
        }

        /// <summary>
        /// A guess leans on the guard he is showing: under a standing one, over a crouching one, and a little behind either. The low guess is
        /// Ashibari's unguardable sweep, which a crouching guard does not stop either, so it does not give way to one (it did, at .4).
        /// </summary>
        static float GuessTilt(StyleView v, Guess guess)
        {
            if (!v.KageGuarding) return 1f;
            return guess switch
            {
                Guess.Low => v.Kage.LowGuard ? 1f : 2f,
                Guess.Overhead => v.Kage.LowGuard ? 2f : 0.4f,
                Guess.Cross => 1.4f,
                _ => 1f,
            };
        }

        /// <summary>A rest's one ranged try (.9) once she stands 280 px off.</summary>
        string RestRanged(StyleView v)
        {
            if (_restPick != null) return _restPick.Length == 0 ? null : _restPick;
            _restPick = "";
            if (_rangedTried || v.Distance < M(280)) return null;
            _rangedTried = true;
            if (!v.Chance(RestRangedChance)) return null;
            var ids = new List<string>();
            var weights = new List<float>();
            bool rotate = Rotating(v), fresh = false;       // the one moment she stands far off: her long throws he has not seen come first here too
            foreach (var id in Signatures)
            {
                if (!Ranged.Contains(id) || !InPool(v, id)) continue;
                if (!Ready(v, id, out var def) || IntoHisCut(v, id, def)) continue;
                bool seen = v.Self.AbilitySeen(id);
                if (rotate && !fresh && !seen) { ids.Clear(); weights.Clear(); fresh = true; }
                if (fresh && seen) continue;
                ids.Add(id);
                weights.Add(SignatureWeight(v, id, def));
            }
            int k = Weighted(v, weights);
            if (k >= 0) _restPick = ids[k];
            return k >= 0 ? ids[k] : null;
        }

        /// <summary>
        /// A signature of the phase's pool not yet shown this phase is off cooldown but out of its band: +1 when she must close in, -1 when she
        /// must open out, 0 when there is none (or one is already in its band: the signature pick plays it).
        /// </summary>
        int Unshown(StyleView v)
        {
            if (_unshown != 2) return _unshown;
            _unshown = 0;
            float best = float.MaxValue;
            foreach (var id in Signatures)
            {
                if (!InPool(v, id) || v.Self.AbilitySeen(id)) continue;
                var def = AkariFight.Ability(id);
                int slot = AIInputSource.SlotOf(v.Self, id);
                if (def == null || slot <= 0 || !v.Self.AbilityReady(slot)) continue;
                if (v.Distance >= def.range.x && v.Distance <= def.range.y) { _unshown = 0; return 0; }
                float gap = v.Distance < def.range.x ? def.range.x - v.Distance : v.Distance - def.range.y;
                if (gap >= best) continue;
                best = gap;
                _unshown = v.Distance < def.range.x ? -1 : 1;
            }
            return _unshown;
        }

        /// <summary>A weighted pick by successive rolls (item i with w_i / the weight left): -1 when there is nothing to pick.</summary>
        static int Weighted(StyleView v, List<float> weights)
        {
            float left = 0f;
            foreach (var w in weights) left += w;
            for (int i = 0; i < weights.Count; i++)
            {
                if (left <= 0f) break;
                if (i == weights.Count - 1 || v.Chance(weights[i] / left)) return i;
                left -= weights[i];
            }
            return -1;
        }
    }
}
