using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;
using static Kage.KasaneMoves;

namespace Kage
{
    /// <summary>
    /// Kasane throws the weight with his near hand and keeps the sickle in the far one to reap what it catches. The move sheet, with every blow in metres, is
    /// docs/act2-sprite-moves/kasane.md. His two phases share no attack.
    /// <list type="bullet">
    /// <item><b>The Ledger</b>: three casts at three heights, one answer to each (the flick at the head is ducked, the Ledger Chain at the hip is jumped or
    /// parried, the Ledger Sweep along the deck is jumped or met with a low guard), and the chain on his arm for as long as a miss costs him. The Overhead Hook, Ledger Fang,
    /// a stance that turns a pressed blow aside, and five answers chest to chest.</item>
    /// <item><b>Balanced Accounts</b>: he comes in behind the turning weight. The Audit Slam, a vault through smoke, an ankle hooked and dragged in, a step
    /// away that is paid for, one string through all three heights, five answers chest to chest, and The Account Is Closed.</item>
    /// </list>
    /// Frames are the move's own. He plays them 1.18 times as fast in his first phase and 1.23 in his second (<see cref="ActTwoSubBossLadder.Kasane"/>), and a
    /// windup a little faster still, so they are longer than the rule asks: what is left of them is never under it on Normal.
    /// </summary>
    public static class KasaneAbilities
    {
        // ---------------------------------------------------------------- ids. Sounds, callouts, voice lines, fight lines and clips go by them.
        public const string Chain = "kasaneChain", Fang = "ledgerFang", Step = "ledgerStep";
        public const string Flick = "kasane.weightFlick", Hook = "kasane.overheadHook", Reap = "kasane.criticalReap", FlickReap = "kasane.flickReap";
        public const string Sweep = "kasane.ledgerSweep", Slam = "kasane.auditSlam";
        /// <summary>His shove in the first phase (<see cref="PushAway"/>): a heel that puts him back at the end of the chain.</summary>
        public const string Dun = "kasane.finalNotice";
        public const string Contra = "kasane.contraEntry", ContraAnswer = "kasane.contraEntry.answer", Countersign = "kasane.countersign", DottedLine = "kasane.dottedLine";
        public const string Garnish = "kasane.garnish", DoubleEntry = "kasane.doubleEntry", LateFee = "kasane.lateFee";
        public const string Collateral = "kasane.collateral", DeadWeight = "kasane.deadWeight";
        /// <summary>Chest to chest, three more in each phase (<see cref="KasaneInside"/>).</summary>
        public const string WoundFist = "kasane.woundFist", Overdue = "kasane.overdue", StampedTwice = "kasane.stampedTwice",
            HauledIn = "kasane.hauledIn", TrippedUp = "kasane.trippedUp", CompoundInterest = "kasane.compoundInterest";
        /// <summary>His shove in the second phase: the taut chain between both fists.</summary>
        public const string Foreclosure = "kasane.foreclosure";
        public const string Closed = "kasane.closedAccount", Execution = "kasane.execution", Settle = "kasane.balance";
        /// <summary>His normal moves (<see cref="KasaneMoves"/>).</summary>
        public const string Tally = "kasane.tally", Upstroke = "kasane.upstroke", Debit = "kasane.debit", StrungUp = "kasane.strungUp";
        public const string SlamShock = "kasane.auditSlam.shock", SlamShockCue = "kasane.auditSlam.shock";
        public const string ClosedStamp = "kasane.closedAccount.stamp";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>): the chain let out, the sickle over his shoulder.</summary>
        public const string Balanced = "balanced";

        /// <summary>What he may do in "The Ledger", and in "Balanced Accounts".</summary>
        public static readonly string[] LedgerKit = { Chain, Flick, Hook, Sweep, Fang, Dun, Contra, Countersign, DottedLine, WoundFist, Overdue, StampedTwice };
        public static readonly string[] AccountsKit = { Slam, Step, Garnish, DoubleEntry, LateFee, Foreclosure, Collateral, DeadWeight, HauledIn, TrippedUp, CompoundInterest, Closed };

        // ---------------------------------------------------------------- cues
        /// <summary>
        /// The sickle's effects (docs/act2-subbosses-vfx.md, "Kasane" and "Signature pass"): Ledger Fang's two glints, arcs and ledger rules, the hook's
        /// arc, Ledger Step's smoke and ledger page.
        /// </summary>
        public const string FangCue = "ledgerFang.sickle", HookCue = "kasane.overheadHook.sickle";
        public const string StepLeaveCue = "ledgerStep.leave", StepReturnCue = "ledgerStep.return";
        /// <summary>Between the cuts of Ledger Fang: the sickle has dropped, the next one is at the ankle.</summary>
        public const string FangLowCue = "ledgerFang.low";
        /// <summary>A cast that caught nobody: the chain comes home round his own arm.</summary>
        public const string ChainWrapCue = "kasaneChain.wrap", FlickWrapCue = "kasane.weightFlick.wrap", SweepWrapCue = "kasane.ledgerSweep.wrap", ClosedWrapCue = "kasane.closedAccount.wrap";
        /// <summary>The counter stance: the chain snaps taut, and goes slack again when nobody struck it.</summary>
        public const string ContraOpenCue = "kasane.contraEntry.open", ContraShutCue = "kasane.contraEntry.shut", ContraAnswerCue = "kasane.contraEntry.answer";
        /// <summary>He sets his feet and hauls, whoever is on the hook.</summary>
        public const string GarnishHaulCue = "kasane.garnish.haul";
        /// <summary>The three heights of Double Entry: a mark in the windup of each.</summary>
        public const string EntryHighCue = "kasane.doubleEntry.high", EntryLowCue = "kasane.doubleEntry.low", EntryTotalCue = "kasane.doubleEntry.total";
        public const string LateLeaveCue = "kasane.lateFee.leave", LateLandCue = "kasane.lateFee.land";
        /// <summary>The weight closed in his fist and held over his head.</summary>
        public const string DeadLiftCue = "kasane.deadWeight.lift";
        /// <summary>The phase change, shot by shot.</summary>
        public const string SettleDropCue = "kasane.balance.drop", SettleWheelCue = "kasane.balance.wheel", SettleScaleCue = "kasane.balance.scale", SettleLevelCue = "kasane.balance.level", SettleReadyCue = "kasane.balance.ready";
        /// <summary>The ultimate: the wheel opens, the tell of each of its three casts, the seal on the floor and the foot that brings it down.</summary>
        public const string ClosedWheelCue = "kasane.closedAccount.wheel", ClosedHighCue = "kasane.closedAccount.high", ClosedLowCue = "kasane.closedAccount.low",
            ClosedMidCue = "kasane.closedAccount.mid", ClosedMarkCue = "kasane.closedAccount.mark", ClosedStampCue = "kasane.closedAccount.stamp";
        /// <summary>The catch in the ultimate: hooked, hauled, and the last entry over his head before it falls.</summary>
        public const string ExecutionCatchCue = "kasane.execution.catch", ExecutionHaulCue = "kasane.execution.haul", ExecutionRaiseCue = "kasane.execution.raise", ExecutionSealCue = "kasane.execution.seal";

        /// <summary>
        /// The marks his two floor hazards lie under while they warn (<see cref="HazardDef.telegraphCue"/>), on exactly the ground they strike. The slam's can be guarded, so it is not
        /// the game's red strip; the seal can't be.
        /// </summary>
        public const string SlamMarkCue = "kasane.auditSlam.mark", ClosedSealCue = "kasane.closedAccount.seal";

        /// <summary>What <see cref="Beats"/> adds to a move's id: the tell, the frame it lets go, each blow (<c>.contact</c>, <c>.contact2</c>, <c>.contact3</c>), and the frame it is spent.</summary>
        public const string Windup = ".windup", Release = ".release", Contact = ".contact", Fade = ".fade";

        static readonly string[] Named =
        {
            FangLowCue, ChainWrapCue, FlickWrapCue, SweepWrapCue, ClosedWrapCue, ContraOpenCue, ContraShutCue, ContraAnswerCue, GarnishHaulCue, EntryHighCue, EntryLowCue, EntryTotalCue,
            LateLeaveCue, LateLandCue, DeadLiftCue, SettleDropCue, SettleWheelCue, SettleScaleCue, SettleLevelCue, SettleReadyCue, ClosedWheelCue, ClosedHighCue, ClosedLowCue, ClosedMidCue,
            ClosedMarkCue, ClosedStampCue, SlamMarkCue, ClosedSealCue, ExecutionCatchCue, ExecutionHaulCue, ExecutionRaiseCue, ExecutionSealCue,
        };

        static readonly HitPoint[] Blade = { HitPoint.Blade };
        static readonly HitPoint[] LeftFist = { HitPoint.Fist };
        static readonly HitPoint[] BothFists = { HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] Pommel = { HitPoint.Hilt };
        static readonly HitPoint[] Heel = { HitPoint.FootN, HitPoint.ShinN };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };
        static readonly HitPoint[] Knee = { HitPoint.KneeN };
        static readonly HitPoint[] Crest = { HitPoint.Head };

        // Contact is the combat look's (KasaneLook); the named contact cues stay registered and draw nothing.
        static void Quiet(Vector2 pos, in CueArgs args) { }

        static string SoundOf(string cue) => cue switch
        {
            SettleWheelCue or ClosedWheelCue or DeadLiftCue => "boss_kasane_wheel",
            EntryHighCue or EntryLowCue or EntryTotalCue or ClosedHighCue or ClosedLowCue or ClosedMidCue
                or Chain + Release or Flick + Release or Sweep + Release or Garnish + Release or LateFee + Release => "boss_kasane_cast",
            Fang + Release or Hook + Release or Reap + Release or FlickReap + Release => "boss_kasane_sickle",
            ContraOpenCue or ExecutionCatchCue or SettleLevelCue => "boss_kasane_lock",
            ChainWrapCue or FlickWrapCue or SweepWrapCue or ClosedWrapCue or ContraShutCue => "boss_kasane_slack",
            GarnishHaulCue or ExecutionHaulCue or ExecutionRaiseCue => "boss_kasane_haul",
            ClosedStampCue or ExecutionSealCue or SettleDropCue => "boss_kasane_stamp",
            _ => null,
        };

        /// <summary>A cue drawn by the one entry point of his effects (Vfx.KasaneCues.cs). An id it has nothing for draws nothing.</summary>
        static string Drawn(string cue)
        {
            EffectCues.Register(cue, SoundOf(cue), (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneCue(cue, pos, args));
            return cue;
        }

        /// <summary>
        /// The mark under a floor hazard: the thin strip every hazard of the game has, over exactly the ground that will be struck, and his own drawing on it. The strip is there
        /// whatever the drawing does, so nothing of his ever comes out of an unmarked floor. Gold can be guarded, red can't.
        /// </summary>
        static void Marked(string cue, Color tint, string sound = null)
        {
            void Draw(Vector2 pos, in CueArgs args)
            {
                var strip = args;
                strip.tint = tint;
                Hazard.PlayTelegraph(pos, strip);
                Vfx.I?.KasaneCue(cue, pos, args);
            }
            if (sound == null) EffectCues.Register(cue, Draw);
            else EffectCues.Register(cue, sound, Draw);
        }

        static void RegisterCues()
        {
            EffectCues.Register(FangCue, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneLedgerFang(args.owner));
            EffectCues.Register(HookCue, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneSickleCuts(args.owner));
            EffectCues.Register(StepLeaveCue, (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.KasaneStepSmoke(args.owner, pos);
                Vfx.I?.KasaneLedgerPage(args.owner, false);
                Vfx.I?.KasaneSickleCuts(args.owner);
            });
            EffectCues.Register(StepReturnCue, (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.KasaneStepSmoke(args.owner, pos);
                Vfx.I?.KasaneLedgerPage(args.owner, true);
            });
            EffectCues.Register(SlamShockCue, "boss_kasane_stamp", (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneIronHit(pos, Vector2.right, true));
            foreach (var cue in Named) Drawn(cue);
            Marked(SlamMarkCue, Vfx.KasaneWeightGlow);
            Marked(ClosedSealCue, KasanePartSet.SealRed, "tell_danger");       // no guard stops it, and no blow of a move sounds a tell for it
        }

        /// <summary>
        /// The beats every one of his moves has a cue for: the first frame of its tell, the frame it lets go (<paramref name="release"/>), each blow, and the frame after the last one.
        /// A tell or a contact the move has under its old name keeps it.
        /// </summary>
        internal static MoveDef Beats(MoveDef m, int release)
        {
            void Add(int frame, string cue)
            {
                foreach (var c in m.cues) if (c.cue == cue) return;
                Drawn(cue);
                if (SoundOf(cue) != null) m.Accent(frame, cue);
                else m.Cue(frame, cue, sound: false);
            }
            Add(1, m.id + Windup);
            Add(release, m.id + Release);
            for (int i = 0; i < m.hits.Count; i++) Add(m.hits[i].from, m.id + Contact + (i == 0 ? "" : (i + 1).ToString()));
            if (m.hits.Count > 0) Add(m.hits[m.hits.Count - 1].to + 1, m.id + Fade);
            return m;
        }

        /// <summary>
        /// The radius of a cast that is ducked, metres. It flies level at 1.57 m, so its lower edge is 8 cm over a crouched Kage (1.41 m, a low guard) and 6 cm or more under the top of his
        /// head on his feet in every stance he has (1.56 m with the cleaver, 1.64 m with the katana). There is no more room than that: what one gains the other loses.
        /// </summary>
        internal const float HeadCast = 0.08f;

        /// <summary>The accent on the weight from the first frame of the cast, under the name it always had.</summary>
        static void Accent(MoveDef m)
        {
            EffectCues.Register(m.id + Windup, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneWeightAccent(args.owner));
            m.Cue(1, m.id + Windup, sound: false);
        }

        /// <summary>A move under the name and cues it had before he got a set of his own. Ranges are in the pixels of the first game.</summary>
        static AbilityDef RegisterMove(MoveDef move, int release, double cd, double near, double far, double chance)
        {
            EffectCues.Register(move.id + Contact, Quiet);
            move.Cue(move.hits[0].from, move.id + Contact, sound: false);
            Beats(move, release);
            return Reg(move.id, move, cd, Metres(near), Metres(far), (float)chance);
        }

        /// <summary>A new one, with its range in metres.</summary>
        static AbilityDef Art(MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null) =>
            Reg(Beats(move, release).id, move, cd, near, far, chance, when);

        /// <summary>For a Kage who stands against him (AIInputSource.FightInside).</summary>
        static void Inside(MoveDef move, int release, double cd) => Art(move, release, cd, 0f, CloseQuarters.Far, 1f).inside = true;

        /// <summary>Kage has started two quick blows at him within a second and is in front of him.</summary>
        static bool Pressed(Fighter self, Fighter kage) =>
            self != null && kage != null && kage.LightAttacksWithin(60) >= 2 && (kage.Pos.x - self.Pos.x) * self.facing > 0f;

        /// <summary>The share of his health from which he closes the account.</summary>
        public const float ClosesAt = 0.36f;
        static bool Closing(Fighter self, Fighter kage) => self != null && self.health <= self.maxHealth * ClosesAt;

        // ================================================================ The Ledger
        static Pose Wheel(float x, float y) => Tall().HandN(x, y).HandF(0.20f, 0.92f).Blade(40f);
        /// <summary>The chain has come home round his own forearm: bent over it, both hands busy.</summary>
        static Pose Tangled() => P().Hip(-0.03f, -0.22f, -3f).Chest(-16f).Head(12f).Feet(0.34f, -0.34f).HandN(0.20f, 0.96f).HandF(0.24f, 0.80f).Blade(70f);
        static Pose P() => new Pose();

        /// <summary>
        /// Ledger Chain: one slow wheel over his head, then the weight goes out at the height of a hip. A catch hauls Kage in (<see cref="CriticalReap"/>).
        /// A miss or a guard costs him the time to get his own chain off his arm.
        /// </summary>
        static MoveDef LedgerChain() => new MoveDef(Chain, "Ledger Chain", 79)
            .Key(8, Wheel(-0.06f, 1.62f), Ease.OutQuad)
            .Key(27, Wheel(0.02f, 1.66f))
            .Key(30, Cast(0.46f, 0.68f), Ease.OutExpo)
            .Key(38, Cast(0.46f, 0.68f))
            .Key(54, Tangled(), Ease.InOutQuad)
            .Key(68, Tangled())
            .Key(79, Ledger(), Ease.InOutQuad)
            .Chain(6, 0.46f, -90f, bow: 0.10f)
            .Chain(27, 0.50f, -90f, bow: 0.12f, spinDeg: -540f, e: Ease.Linear)
            .Chain(30, 1.52f, -4f, spinDeg: -720f, e: Ease.OutExpo)
            .Chain(35, 1.52f, -5f, spinDeg: -720f)
            .Chain(46, 0.95f, -38f, bow: -0.12f, spinDeg: -720f, e: Ease.InQuad)
            .Chain(56, 0.36f, -60f, spinDeg: -720f)
            .Chain(79, 0.20f, -90f, spinDeg: -720f)
            .Travel(26, 30, 0.10f).Travel(56, 68, -0.10f)
            .Hit(30, 35, Blade, 6, HitLevel.Mid, Vector2.zero, stun: 52, radius: 0.13f, postureMul: 1.9f)
            .ChainWhip(0.30f).Vector(StrikeVector.Thrust)
            .Accent(50, ChainWrapCue)
            .Gust(30, new Vector2(10f, 0.5f), 0.18f).Fx(30, 30, FxKind.Dust).Sword();

        /// <summary>Weight Flick: half a turn of the wrist by his ear and out at the height of a head. Whoever ducks is under it.</summary>
        static MoveDef WeightFlick() => new MoveDef(Flick, "Weight Flick", 51)
            .Key(7, Coil().HandN(-0.12f, 1.28f).HandF(0.26f, 0.90f).Blade(44f), Ease.OutQuad)
            .Key(16, Coil().HandN(-0.14f, 1.30f).HandF(0.26f, 0.90f).Blade(44f))
            .Key(19, Drive().HandN(0.58f, 1.094f).HandF(0.10f, 0.92f).Blade(30f), Ease.OutExpo)
            .Key(25, Drive().HandN(0.58f, 1.094f).HandF(0.10f, 0.92f).Blade(30f))
            .Key(38, Tangled().Chest(-6f), Ease.InOutQuad)
            .Key(51, Ledger(), Ease.InOutQuad)
            .Chain(5, 0.30f, -90f, bow: 0.06f)
            .Chain(16, 0.34f, -90f, bow: 0.08f, spinDeg: -170f, e: Ease.InQuad)
            .Chain(19, 1.14f, 0f, spinDeg: -360f, e: Ease.OutExpo)
            .Chain(24, 1.14f, 0f, spinDeg: -360f)
            .Chain(32, 0.70f, -34f, bow: -0.08f, spinDeg: -360f, e: Ease.InQuad)
            .Chain(40, 0.30f, -60f, spinDeg: -360f)
            .Chain(51, 0.20f, -90f, spinDeg: -360f)
            .Travel(15, 19, 0.08f).Travel(32, 42, -0.08f)
            .Hit(19, 23, Blade, 4, HitLevel.High, Vector2.zero, stun: 33, radius: HeadCast)
            .ChainWhip(0.18f).Vector(StrikeVector.Thrust)
            .Accent(36, FlickWrapCue).Sword();

        /// <summary>The weight has bitten: he sets his feet, hauls Kage in hand over hand and reaps him as he arrives.</summary>
        static MoveDef ReapOf(MoveDef m) => m
            .Key(4, Cast(0.44f, 0.74f), Ease.OutQuad)
            .Key(10, Coil().Hip(-0.13f, -0.25f, 9f).Chest(14f).Feet(0.42f, -0.38f).HandN(-0.10f, 1.00f).HandF(-0.10f, 0.76f).Blade(-150f), Ease.InOutQuad)
            .Key(19, Coil().Hip(-0.14f, -0.26f, 9f).Chest(12f).Feet(0.42f, -0.38f).HandN(-0.20f, 0.94f).HandF(-0.14f, 0.74f).Blade(-150f))
            .Key(22, Drive().HandF(0.56f, 0.82f).Blade(-8f).HandN(-0.10f, 0.98f), Ease.OutExpo)
            .Key(27, Drive().Chest(-10f).HandF(0.46f, 1.32f).Blade(56f).HandN(-0.12f, 0.96f), Ease.InCubic)
            .Key(33, Drive().Chest(-8f).HandF(0.42f, 1.38f).Blade(64f).HandN(-0.12f, 0.96f))
            .Key(m.total, Ledger(), Ease.InOutQuad)
            .Pull(3, 19, 14f)
            .Travel(16, 21, 0.24f).Travel(36, 46, -0.14f);

        static MoveDef CriticalReap() => ReapOf(new MoveDef(Reap, "Sickle Reap", 59))
            .Hit(22, 27, Blade, 8, HitLevel.Mid, new Vector2(1.8f, 0.6f), stun: 24, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.13f)
            .Vector(StrikeVector.Upward).Crit().Gust(22, new Vector2(6f, 7f), 0.18f).Sword();

        static MoveDef QuickReap() => ReapOf(new MoveDef(FlickReap, "Sickle Reap", 53))
            .Hit(22, 27, Blade, 5, HitLevel.Mid, new Vector2(1.5f, 0.3f), stun: 20, hitstop: 7, shake: 0.18f, radius: 0.13f)
            .Vector(StrikeVector.Upward).Gust(22, new Vector2(5f, 6f), 0.16f).Sword();

        /// <summary>The cast, and what a catch starts. Only a landed cast does: guarded, parried or missed, the rest of it plays (<see cref="MoveDef.contactRequiresHit"/>).</summary>
        static MoveDef Catches(MoveDef cast, MoveDef reap)
        {
            string caught = reap.id + ".catch";
            EffectCues.Register(caught, "boss_kasane_lock", (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneCatch(args.owner, pos));
            reap.Accent(0, caught);
            EffectCues.Register(reap.id + Contact, Quiet);
            reap.Cue(reap.hits[0].from, reap.id + Contact, sound: false);
            Beats(reap, 19);
            cast.onContact = reap;
            cast.contactRequiresHit = true;
            return cast;
        }

        static MoveDef OverheadHook() => new MoveDef(Hook, "Overhead Hook", 63)
            .Key(9, Tall().HandF(-0.04f, 1.74f).Blade(128f).HandN(0.26f, 1.06f), Ease.OutQuad)
            .Key(20, Tall().HandF(-0.02f, 1.78f).Blade(122f).HandN(0.26f, 1.06f))
            .Key(24, Bowed().HandF(0.65f, 1.08f).Blade(-7f).HandN(-0.06f, 1.00f), Ease.InCubic)
            .Key(26, Bowed().HandF(0.72f, 0.88f).Blade(-38f).HandN(-0.06f, 1.00f))
            .Key(29, Bowed().Hip(0.13f, -0.32f, -13f).HandF(0.65f, 0.46f).Blade(-45f).HandN(-0.08f, 0.94f), Ease.Linear)
            .Key(38, Bowed().Hip(0.12f, -0.32f, -13f).HandF(0.48f, 0.56f).Blade(-50f).HandN(-0.08f, 0.94f))
            .Key(63, Ledger(), Ease.InOutQuad)
            .Travel(12, 23, 0.38f).Travel(42, 54, -0.12f)
            .Hit(24, 29, Blade, 7, HitLevel.Overhead, new Vector2(0.8f, 0f), stun: 24, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.10f, postureMul: 1.45f)
            .Vector(StrikeVector.HighOverhead)
            .Cue(1, HookCue, sound: false)
            .Gust(24, new Vector2(5f, -10f), 0.18f).Fx(6, 6, FxKind.Glint).Fx(22, 30, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

        /// <summary>
        /// Ledger Fang. The sickle glints twice by his ear before two quick cuts, as his tip says. The first comes level at the belt. Then it drops behind his knee, which has a
        /// cue of its own (<see cref="FangLowCue"/>), and the second is at the ankle.
        /// </summary>
        static MoveDef LedgerFang(JsBossAbility js)
        {
            int cut = Frames(js.Windup);        // 30
            var m = new MoveDef(Fang, "Ledger Fang", 79)
                .Key(9, Coil().HandF(-0.12f, 1.28f).Blade(150f).HandN(0.30f, 1.10f), Ease.OutQuad)
                .Key(27, Coil().HandF(-0.14f, 1.30f).Blade(156f).HandN(0.30f, 1.10f))
                .Key(30, Drive().HandF(0.62f, 0.94f).Blade(-6f).HandN(-0.10f, 1.00f), Ease.OutExpo)
                .Key(34, Drive().HandF(0.52f, 0.90f).Blade(10f).HandN(-0.12f, 0.98f), Ease.InCubic)
                .Key(41, Low().Hip(0.00f, -0.30f, 2f).HandF(-0.14f, 0.70f).Blade(-164f).HandN(0.32f, 0.98f), Ease.InOutQuad)
                .Key(43, Low().Hip(0.00f, -0.30f, 2f).HandF(-0.14f, 0.70f).Blade(-164f).HandN(0.32f, 0.98f))
                .Key(46, Sunk().HandF(0.60f, 0.50f).Blade(-20f).HandN(-0.08f, 0.86f), Ease.OutExpo)
                .Key(50, Sunk().HandF(0.48f, 0.46f).Blade(-12f).HandN(-0.10f, 0.86f), Ease.InCubic)
                .Key(57, Sunk().HandF(0.42f, 0.48f).Blade(-8f).HandN(-0.10f, 0.86f))
                .Key(79, Ledger(), Ease.InOutQuad)
                .Travel(18, 29, 0.62f).Travel(38, 45, 0.40f).Travel(60, 72, -0.14f)
                .Hit(30, 34, Blade, 5, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 18, hitstop: 5, shake: 0.12f, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Hit(46, 50, Blade, 8, HitLevel.Low, new Vector2(2.0f, 0.4f), stun: 24, hitstop: 7, shake: 0.20f, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Low)
                .Cue(1, FangCue, sound: false).Cue(37, FangLowCue, sound: false)
                .Gust(30, new Vector2(9f, 0f), 0.14f).Gust(46, new Vector2(8f, -3f), 0.14f)
                .Fx(28, 35, FxKind.TrailBlade).Fx(44, 51, FxKind.TrailBlade).Sword();
            Debug.Assert(m.hits[0].from == cut, "Ledger Fang's first cut is timed by the first game's table");
            m.hits[0].dmg = Dmg(js.DmgRange[0]);
            m.hits[1].dmg = Dmg(js.DmgRange[1]);
            return m;
        }

        /// <summary>Ledger Sweep: down on his back leg, and the weight goes out along the deck.</summary>
        static MoveDef LedgerSweep() => new MoveDef(Sweep, "Ledger Sweep", 57)
            .Key(8, Low().HandN(-0.22f, 0.72f).HandF(0.22f, 0.84f).Blade(54f), Ease.OutQuad)
            .Key(18, Low().HandN(-0.24f, 0.72f).HandF(0.22f, 0.84f).Blade(54f))
            .Key(21, Sunk().HandN(0.52f, 0.54f).HandF(-0.02f, 0.82f).Blade(-150f), Ease.OutExpo)
            .Key(28, Sunk().HandN(0.52f, 0.54f).HandF(-0.02f, 0.82f).Blade(-150f))
            .Key(42, Tangled().Hip(-0.02f, -0.28f, 0f), Ease.InOutQuad)
            .Key(57, Ledger(), Ease.InOutQuad)
            .Chain(6, 0.42f, -100f, bow: 0.10f)
            .Chain(18, 0.46f, -150f, bow: 0.12f)
            .Chain(21, 1.22f, -14f, bow: -0.05f, e: Ease.OutExpo)
            .Chain(26, 1.22f, -14f)
            .Chain(38, 0.70f, -32f, bow: -0.06f, e: Ease.InQuad)
            .Chain(48, 0.32f, -62f)
            .Chain(57, 0.20f, -90f)
            .Hit(21, 26, Blade, 6, HitLevel.Low, new Vector2(1.3f, 0.2f), stun: 24, hitstop: 6, shake: 0.14f, radius: 0.13f, postureMul: 1.25f)
            .ChainWhip(0.30f).Vector(StrikeVector.Low)
            .Accent(40, SweepWrapCue)
            .Gust(21, new Vector2(8f, -3f), 0.16f).Fx(21, 21, FxKind.Dust).Sword();

        /// <summary>His heel: the knee comes up and stays up, then the boot goes straight out. The rules of a shove are <see cref="PushAway"/>'s.</summary>
        internal static MoveDef FinalNotice() => new MoveDef(Dun, "Final Notice", 57)
            .Key(8, Ledger().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(96f, -112f, 10f).FootF(-0.18f, 0.13f), Ease.OutQuad)
            .Key(19, Ledger().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(98f, -112f, 10f).FootF(-0.18f, 0.13f))
            .Key(22, Ledger().Hip(0.34f, -0.03f, 16f).Chest(15f).Head(-8f).LegN(86f, -3f, 14f).FootF(-0.04f, 0.13f), Ease.OutExpo)
            .Key(27, Ledger().Hip(0.34f, -0.03f, 16f).Chest(15f).Head(-8f).LegN(86f, -3f, 14f).FootF(-0.04f, 0.13f))
            .Key(57, Ledger(), Ease.InOutQuad)
            .Travel(10, 18, 0.20f).Travel(34, 46, -0.20f)
            .Hit(19, 25, Boot, 6, HitLevel.Mid, new Vector2(PushAway.Shove, 0.5f), stun: PushAway.Stun, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.14f, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust).Armour(0, 25)
            .Fx(3, 3, FxKind.Glint).Fx(18, 26, FxKind.TrailFootN);

        /// <summary>
        /// Contra Entry: the chain snapped taut from fist to fist in front of him. A blow from the front that meets it is turned aside and countersigned.
        /// Left alone it hurts nobody, and he stands open behind it.
        /// </summary>
        static MoveDef ContraEntry()
        {
            var m = new MoveDef(Contra, "Contra Entry", 66)
                .Key(8, Coil().Hip(-0.03f, -0.17f, 3f).Chest(0f).HandN(0.30f, 1.40f).HandF(0.36f, 0.86f).Blade(20f), Ease.OutQuad)
                .Key(38, Coil().Hip(-0.05f, -0.18f, 3f).Chest(1f).HandN(0.30f, 1.42f).HandF(0.36f, 0.86f).Blade(20f))
                .Key(48, Tangled(), Ease.InOutQuad)
                .Key(66, Ledger(), Ease.InOutQuad)
                .Cue(1, Drawn(Contra + Windup), sound: false).Accent(10, ContraOpenCue).Accent(39, ContraShutCue)
                .Fx(3, 3, FxKind.Glint).Sword();
            m.counterFrom = 10;
            m.counterTo = 38;
            m.counterFrontOnly = true;
            m.counterAnswer = Beats(Signed(new MoveDef(ContraAnswer, "Contra Entry", 73)), 16);
            m.counterAnswer.Cue(0, ContraAnswerCue, sound: false);
            return m;
        }

        /// <summary>Countersign: the forearm with the chain on it, then the sickle's ring, both short. Also what Contra Entry answers with.</summary>
        internal static MoveDef Signed(MoveDef m) => m
            .Key(7, Coil().HandN(-0.12f, 1.12f, 40f).HandF(0.24f, 0.86f).Blade(60f), Ease.OutQuad)
            .Key(16, Coil().HandN(-0.14f, 1.12f, 40f).HandF(0.24f, 0.86f).Blade(60f))
            .Key(21, Drive().HandN(0.52f, 1.04f, 120f).HandF(0.10f, 0.84f).Blade(70f), Ease.OutQuad)
            .Key(23, Drive().HandN(0.52f, 1.03f, 120f).HandF(0.10f, 0.84f).Blade(70f))
            .Key(30, Coil().HandN(0.30f, 1.14f, 30f).HandF(-0.18f, 0.94f).Blade(150f), Ease.InOutQuad)
            .Key(35, Coil().HandN(0.30f, 1.14f, 30f).HandF(-0.18f, 0.94f).Blade(150f))
            .Key(38, Reach().HandN(-0.10f, 1.00f, 10f).HandF(0.78f, 0.92f).Blade(168f), Ease.OutQuad)
            .Key(41, Reach().HandN(-0.10f, 1.00f, 10f).HandF(0.80f, 0.94f).Blade(170f))
            .Key(73, Ledger(), Ease.InOutQuad)
            .Travel(10, 18, 0.28f).Travel(28, 35, 0.14f).Travel(48, 64, -0.30f)
            .Hit(19, 23, LeftFist, 3, HitLevel.High, new Vector2(0.5f, 0f), stun: 21, hitstop: 5, shake: 0.10f, radius: 0.13f)
            .Vector(StrikeVector.Mid)
            .Hit(36, 41, Pommel, 5, HitLevel.Mid, new Vector2(2.6f, 0.3f), stun: 22, hitstop: 8, shake: 0.20f, heavy: true, radius: 0.14f, postureMul: 1.3f)
            .Vector(StrikeVector.Thrust)
            .Fx(18, 24, FxKind.TrailFist).Sword();

        /// <summary>Dotted Line: sign here. A heel on his foot, and while he looks down an elbow from above.</summary>
        internal static MoveDef SignHere() => new MoveDef(DottedLine, "Dotted Line", 81)
            .Key(8, P().Hip(-0.02f, -0.05f, 9f).Chest(8f).Head(-4f).LegN(94f, -96f, 10f).FootF(-0.14f, 0.13f).HandN(0.30f, 1.16f, 40f).HandF(0.10f, 0.86f).Blade(70f), Ease.OutQuad)
            .Key(16, P().Hip(-0.02f, -0.05f, 9f).Chest(8f).Head(-4f).LegN(96f, -96f, 10f).FootF(-0.14f, 0.13f).HandN(0.30f, 1.17f, 40f).HandF(0.10f, 0.86f).Blade(70f))
            .Key(21, P().Hip(0.10f, -0.20f, -7f).Chest(-15f).Head(8f).FootN(0.55f, 0.13f).FootF(-0.26f, 0.14f, -16f).HandN(0.24f, 1.12f, 40f).HandF(0.08f, 0.84f).Blade(70f), Ease.OutQuad)
            .Key(23, P().Hip(0.10f, -0.20f, -7f).Chest(-15f).Head(8f).FootN(0.55f, 0.13f).FootF(-0.26f, 0.14f, -16f).HandN(0.22f, 1.12f, 40f).HandF(0.08f, 0.84f).Blade(70f))
            .Key(33, Tall().HandN(0.08f, 1.72f, 110f).HandF(0.16f, 0.88f).Blade(60f), Ease.InOutQuad)
            .Key(42, Tall().HandN(0.07f, 1.74f, 110f).HandF(0.16f, 0.88f).Blade(60f))
            .Key(46, Bowed().HandN(0.54f, 1.00f, 100f).HandF(0.02f, 0.82f).Blade(70f), Ease.OutQuad)
            .Key(49, Bowed().HandN(0.54f, 0.88f, 100f).HandF(0.02f, 0.82f).Blade(70f))
            .Key(81, Ledger(), Ease.InOutQuad)
            .Travel(10, 18, 0.24f).Travel(32, 43, 0.18f).Travel(57, 73, -0.30f)
            .Hit(19, 23, Heel, 3, HitLevel.Low, new Vector2(0.4f, 0f), stun: 21, hitstop: 5, shake: 0.12f, radius: 0.13f)
            .Vector(StrikeVector.Low)
            .Hit(44, 49, LeftFist, 6, HitLevel.Overhead, new Vector2(2.4f, 0.2f), stun: 22, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.16f, postureMul: 1.3f)
            .Vector(StrikeVector.HighOverhead)
            .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFootN).Fx(19, 19, FxKind.Dust).Fx(26, 26, FxKind.Glint).Fx(43, 50, FxKind.TrailFist).Sword();

        // ================================================================ Balanced Accounts
        /// <summary>Audit Slam: the weight wheeled up over his crest and brought down on the deck. The stone breaks under it four frames later.</summary>
        static MoveDef AuditSlam() => new MoveDef(Slam, "Audit Slam", 79)
            .Key(8, Tall().HandN(-0.02f, 1.70f).HandF(0.02f, 1.10f).Blade(134f), Ease.OutQuad)
            .Key(30, Tall().HandN(0.04f, 1.74f).HandF(0.02f, 1.10f).Blade(134f))
            .Key(34, Bowed().Hip(0.15f, -0.32f, -13f).HandN(0.46f, 0.70f).HandF(-0.02f, 1.02f).Blade(140f), Ease.OutExpo)
            .Key(46, Bowed().Hip(0.15f, -0.32f, -13f).HandN(0.46f, 0.70f).HandF(-0.02f, 1.02f).Blade(140f))
            .Key(79, Balance(), Ease.InOutQuad)
            .Armour(8, 34)
            .Chain(6, 0.44f, -90f, bow: 0.12f)
            .Chain(30, 0.56f, -90f, bow: 0.16f, spinDeg: -540f, e: Ease.Linear)
            .Chain(34, 1.04f, -32f, spinDeg: -720f, e: Ease.OutExpo)
            .Chain(46, 1.04f, -33f, spinDeg: -720f)
            .Chain(60, 0.70f, -50f, bow: -0.08f, spinDeg: -720f, e: Ease.InQuad)
            .Chain(79, 0.40f, -90f, spinDeg: -720f)
            .Hit(34, 39, Blade, 8, HitLevel.Overhead, new Vector2(1.6f, 0.6f), stun: 28, hitstop: 11, shake: 0.42f, knockdown: true, heavy: true, radius: 0.16f, postureMul: 2.2f)
            .ChainWhip(0.36f).Vector(StrikeVector.HighOverhead)
            .HazardAlso(1, Shock, 1.95f)        // not Hazard: that would end the windup on frame 1, and on Hard the deck would break before the weight is down
            .Gust(34, new Vector2(4f, -11f), 0.20f).Fx(6, 6, FxKind.Glint).Fx(34, 34, FxKind.Dust).Sword();

        /// <summary>The deck round the weight. It stands marked from the first frame of the windup, and it never breaks when he is knocked out of the blow.</summary>
        static readonly HazardDef Shock = new()
        {
            id = SlamShock,
            telegraphFrames = 37, withMove = true, endsWithMove = true,
            strikeFrames = 8,
            size = new Vector2(1.8f, 0.5f),
            hit = new HitWindow
            {
                dmg = 5, level = HitLevel.Mid, kb = new Vector2(1.8f, 2.6f),
                stun = 22, hitstop = 6, shake = 0.25f, knockdown = true, heavy = true, postureMul = 1.2f,
            },
            telegraphCue = SlamMarkCue, strikeCue = SlamShockCue,
        };

        /// <summary>Ledger Step: he sinks into smoke, vaults over Kage's head and comes down behind him. He has to turn and draw back before he cuts.</summary>
        static MoveDef LedgerStep(JsBossAbility js)
        {
            int step = Frames(js.Windup);       // 26
            var m = new MoveDef(Step, "Ledger Step", 97)
                .Key(9, Low().Hip(-0.06f, -0.28f, 7f).HandF(0.02f, 0.92f).Blade(-120f).HandN(0.22f, 0.86f), Ease.OutQuad)
                .Key(25, Low().Hip(-0.05f, -0.40f, 5f).HandF(0.02f, 0.80f).Blade(-124f).HandN(0.24f, 0.74f))
                .Key(31, P().Hip(0.02f, -0.02f, -14f).Chest(-24f).Head(12f).LegN(78f, -104f, 10f).LegF(34f, -96f, 10f).HandF(-0.10f, 1.40f).Blade(150f).HandN(0.44f, 1.10f), Ease.OutQuad)
                .Key(38, P().Hip(0.02f, -0.04f, -8f).Chest(-20f).Head(10f).LegN(66f, -84f, 10f).LegF(30f, -70f, 10f).HandF(-0.12f, 1.44f).Blade(152f).HandN(0.40f, 1.06f))
                .Key(43, Low().Hip(-0.02f, -0.40f, 2f).HandF(-0.10f, 1.10f).Blade(150f).HandN(0.32f, 0.86f), Ease.OutQuad)
                .Key(59, Coil().HandF(-0.18f, 1.12f).Blade(160f).HandN(0.34f, 1.02f), Ease.InOutQuad)
                .Key(62, Drive().HandF(0.62f, 0.94f).Blade(-6f).HandN(-0.10f, 0.98f), Ease.OutExpo)
                .Key(67, Drive().HandF(0.48f, 0.90f).Blade(16f).HandN(-0.12f, 0.96f), Ease.InCubic)
                .Key(74, Drive().HandF(0.42f, 0.92f).Blade(28f).HandN(-0.12f, 0.96f))
                .Key(97, Balance(), Ease.InOutQuad)
                .Vault(26, 42, Metres(js.Dist), 1.55f, 0.5f, 0.25f)
                .NoPush(26, 42).Invuln(27, 41)
                .Travel(55, 61, 0.16f)
                .Hit(62, 67, Blade, 6, HitLevel.Mid, new Vector2(2.0f, 0.2f), stun: 24, hitstop: 7, shake: 0.18f, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Cue(26, StepLeaveCue, sound: false).Cue(42, StepReturnCue, sound: false)
                .Gust(62, new Vector2(9f, 0f), 0.16f).Fx(42, 42, FxKind.Dust).Fx(60, 68, FxKind.TrailBlade).Sword();
            Debug.Assert(m.vaultFrom == step, "Ledger Step leaves on the frame of the first game's table");
            m.hits[0].dmg = Dmg(js.Dmg);
            return m;
        }

        /// <summary>
        /// Garnishment: the weight drops behind him and scoops out along the deck for an ankle. Whoever it takes comes with it, over the floor to his feet, and
        /// the sickle is on its way up. It comes whether the hook holds or not, so a miss is a long time open.
        /// </summary>
        internal static MoveDef Garnishment() => new MoveDef(Garnish, "Garnishment", 86)
            .Key(9, Low().HandN(-0.22f, 0.78f).HandF(0.02f, 1.18f).Blade(132f), Ease.OutQuad)
            .Key(18, Low().HandN(-0.26f, 0.76f).HandF(0.02f, 1.18f).Blade(132f))
            .Key(22, Sunk().HandN(0.51f, 0.54f).HandF(-0.02f, 0.96f).Blade(142f), Ease.OutExpo)
            .Key(28, Sunk().HandN(0.51f, 0.54f).HandF(-0.02f, 0.96f).Blade(142f))
            .Key(36, Coil().Hip(-0.14f, -0.27f, 10f).Chest(14f).Feet(0.42f, -0.39f).HandN(-0.12f, 1.00f).HandF(-0.12f, 0.76f).Blade(-150f).EdgeUp(), Ease.InOutQuad)
            .Key(45, Coil().Hip(-0.15f, -0.28f, 10f).Chest(12f).Feet(0.42f, -0.39f).HandN(-0.22f, 0.92f).HandF(-0.16f, 0.74f).Blade(-150f).EdgeUp())
            .Key(48, Drive().HandF(0.58f, 0.78f).Blade(-6f).EdgeUp().HandN(-0.12f, 0.96f), Ease.OutExpo)
            .Key(53, Tall().Hip(0.10f, -0.09f, 0f).HandF(0.42f, 1.50f).Blade(62f).EdgeUp().HandN(-0.12f, 0.94f), Ease.InCubic)
            .Key(61, Tall().Hip(0.09f, -0.09f, 0f).HandF(0.38f, 1.56f).Blade(72f).EdgeUp().HandN(-0.12f, 0.94f))
            .Key(86, Balance(), Ease.InOutQuad)
            .Chain(5, 0.44f, -90f, bow: 0.10f)
            .Chain(18, 0.50f, -156f, bow: 0.14f)
            .Chain(22, 1.30f, -13f, bow: -0.05f, e: Ease.OutExpo)
            .Chain(27, 1.30f, -13f)
            .Chain(38, 0.56f, -34f, e: Ease.InOutQuad)
            .Chain(45, 0f, -60f)
            .Extend(0, 0f)
            .Travel(44, 47, 0.16f).Travel(64, 78, -0.16f)
            .Hit(22, 27, Blade, 4, HitLevel.Low, new Vector2(-6.2f, 0f), stun: 42, hitstop: 6, shake: 0.14f, radius: 0.13f)
            .ChainWhip(0.40f).Vector(StrikeVector.Low)
            .Hit(48, 53, Blade, 8, HitLevel.Mid, new Vector2(1.8f, 4.6f), stun: 26, hitstop: 9, shake: 0.28f, launch: true, heavy: true, radius: 0.11f)
            .Vector(StrikeVector.Upward)
            .Accent(30, GarnishHaulCue)
            .Gust(22, new Vector2(8f, -3f), 0.16f).Gust(48, new Vector2(4f, 9f), 0.18f)
            .Fx(22, 22, FxKind.Dust).Fx(46, 54, FxKind.TrailBlade).Sword();

        /// <summary>Double Entry, his string: the weight at the head, the sickle at the ankle, then both hands from above. Every entry has its opposite.</summary>
        static MoveDef DoubleEntryString() => new MoveDef(DoubleEntry, "Double Entry", 112)
            .Key(8, Coil().HandN(-0.18f, 1.24f).HandF(0.00f, 1.22f).Blade(134f), Ease.OutQuad)
            .Key(17, Coil().HandN(-0.20f, 1.24f).HandF(0.00f, 1.22f).Blade(134f))
            .Key(21, Drive().HandN(0.58f, 1.094f).HandF(-0.12f, 1.04f).Blade(146f), Ease.OutExpo)
            .Key(27, Drive().HandN(0.58f, 1.094f).HandF(-0.12f, 1.04f).Blade(146f))
            .Key(35, Low().Hip(-0.01f, -0.31f, 3f).HandF(-0.16f, 0.70f).Blade(-164f).HandN(0.30f, 0.94f), Ease.InOutQuad)
            .Key(39, Low().Hip(-0.01f, -0.31f, 3f).HandF(-0.17f, 0.70f).Blade(-164f).HandN(0.30f, 0.94f))
            .Key(42, Sunk().HandF(0.60f, 0.50f).Blade(-20f).HandN(-0.08f, 0.86f), Ease.OutExpo)
            .Key(47, Sunk().HandF(0.46f, 0.46f).Blade(-12f).HandN(-0.10f, 0.86f), Ease.InCubic)
            .Key(58, Tall().HandF(-0.06f, 1.76f).Blade(130f).HandN(0.06f, 1.66f), Ease.InOutQuad)
            .Key(66, Tall().HandF(-0.05f, 1.79f).Blade(126f).HandN(0.07f, 1.69f))
            .Key(70, Bowed().Hip(0.16f, -0.25f, -12f).HandF(0.69f, 0.96f).Blade(-20f).HandN(0.52f, 0.92f), Ease.InCubic)
            .Key(76, Bowed().Hip(0.15f, -0.34f, -13f).HandF(0.93f, 0.19f).Blade(-45f).HandN(0.44f, 0.56f), Ease.OutQuad)
            .Key(86, Bowed().Hip(0.14f, -0.34f, -13f).HandF(0.50f, 0.54f).Blade(-52f).HandN(0.42f, 0.54f))
            .Key(112, Balance(), Ease.InOutQuad)
            .Chain(5, 0.40f, -90f, bow: 0.10f)
            .Chain(17, 0.44f, -90f, bow: 0.12f, spinDeg: -180f, e: Ease.InQuad)
            .Chain(21, 1.06f, 0f, spinDeg: -360f, e: Ease.OutExpo)
            .Chain(27, 1.06f, 0f, spinDeg: -360f)
            .Chain(37, 0.34f, -56f, spinDeg: -360f, e: Ease.InOutQuad)
            .Chain(112, 0.38f, -90f, spinDeg: -360f)
            .Extend(0, 0f)
            .Travel(17, 21, 0.10f).Travel(33, 41, 0.42f).Travel(54, 68, 0.62f).Travel(90, 104, -0.16f)
            .Hit(21, 26, Blade, 4, HitLevel.High, new Vector2(0.4f, 0f), stun: 24, hitstop: 5, shake: 0.12f, radius: HeadCast)
            .ChainWhip(0.20f).Vector(StrikeVector.Mid)
            .Hit(42, 47, Blade, 5, HitLevel.Low, new Vector2(0.8f, 0f), stun: 24, hitstop: 6, shake: 0.16f, radius: 0.10f)
            .Vector(StrikeVector.Low)
            .Hit(70, 76, Blade, 9, HitLevel.Overhead, new Vector2(2.0f, -2.4f), stun: 30, hitstop: 11, shake: 0.42f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.4f)
            .Vector(StrikeVector.HighOverhead)
            .Accent(3, EntryHighCue).Accent(31, EntryLowCue).Accent(49, EntryTotalCue)
            .Gust(21, new Vector2(10f, 0f), 0.16f).Gust(42, new Vector2(8f, -3f), 0.16f).Gust(70, new Vector2(5f, -11f), 0.20f)
            .Fx(3, 3, FxKind.Glint).Fx(40, 48, FxKind.TrailBlade).Fx(49, 49, FxKind.Glint).Fx(68, 77, FxKind.TrailBlade).Fx(74, 74, FxKind.Dust).Sword();

        /// <summary>Late Fee: pressed, he is gone over the next blow in one long hop back, and the weight comes to where he stood.</summary>
        static MoveDef LateFeeCast() => new MoveDef(LateFee, "Late Fee", 81)
            .Key(3, Low().HandF(0.02f, 1.24f).Blade(130f).HandN(0.26f, 0.90f), Ease.OutQuad)
            .Key(10, P().Hip(-0.04f, -0.04f, 10f).Chest(4f).Head(4f).LegN(62f, -84f, 6f).LegF(22f, -70f, 6f).HandF(0.00f, 1.36f).Blade(132f).HandN(0.36f, 1.10f), Ease.OutQuad)
            .Key(22, Low().Hip(-0.06f, -0.38f, 6f).HandF(0.00f, 1.14f).Blade(132f).HandN(0.10f, 0.94f), Ease.InOutQuad)
            .Key(30, Wheel(-0.10f, 1.56f).HandF(0.00f, 1.16f).Blade(134f), Ease.InOutQuad)
            .Key(37, Wheel(-0.08f, 1.60f).HandF(0.00f, 1.16f).Blade(134f))
            .Key(41, Cast(0.46f, 0.68f).HandF(-0.06f, 1.02f).Blade(146f), Ease.OutExpo)
            .Key(49, Cast(0.46f, 0.68f).HandF(-0.06f, 1.02f).Blade(146f))
            .Key(81, Balance(), Ease.InOutQuad)
            .Move(4, 18, -5.4f, 3.9f, setY: true).Move(19, 19, 0f)
            .NoPush(3, 18).Invuln(3, 17)
            .Chain(18, 0.30f, -90f, bow: 0.08f)
            .Chain(37, 0.48f, -90f, bow: 0.12f, spinDeg: -540f, e: Ease.InQuad)
            .Chain(41, 1.36f, -4f, spinDeg: -720f, e: Ease.OutExpo)
            .Chain(46, 1.36f, -5f, spinDeg: -720f)
            .Chain(60, 0.80f, -40f, bow: -0.10f, spinDeg: -720f, e: Ease.InQuad)
            .Chain(81, 0.38f, -90f, spinDeg: -720f)
            .Hit(41, 46, Blade, 7, HitLevel.Mid, new Vector2(1.8f, 0.3f), stun: 26, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.13f, postureMul: 1.3f)
            .ChainWhip(0.32f).Vector(StrikeVector.Thrust)
            .Cue(3, LateLeaveCue, sound: false).Cue(22, LateLandCue, sound: false)
            .Gust(41, new Vector2(10f, 0f), 0.18f).Fx(4, 4, FxKind.Dust).Fx(22, 22, FxKind.Dust).Sword();

        /// <summary>Collateral: a knee under the ribs, then the horns of his crest.</summary>
        internal static MoveDef CollateralBlows() => new MoveDef(Collateral, "Collateral", 68)
            .Key(8, Tall().HandN(0.52f, 1.10f, 20f).HandF(0.12f, 1.26f).Blade(126f), Ease.OutQuad)
            .Key(17, Tall().HandN(0.54f, 1.10f, 20f).HandF(0.12f, 1.26f).Blade(126f))
            .Key(22, P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(100f, -118f, 10f).FootF(-0.06f, 0.14f, -18f).HandN(0.26f, 0.94f, 10f).HandF(-0.04f, 1.18f).Blade(134f), Ease.OutQuad)
            .Key(24, P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(106f, -118f, 10f).FootF(-0.06f, 0.14f, -18f).HandN(0.24f, 0.92f, 10f).HandF(-0.04f, 1.18f).Blade(134f))
            .Key(33, Tall().Hip(-0.08f, -0.10f, 10f).Chest(18f).Head(-14f).HandN(0.40f, 1.12f, 20f).HandF(-0.06f, 1.18f).Blade(134f), Ease.InOutQuad)
            .Key(38, Tall().Hip(-0.09f, -0.10f, 10f).Chest(19f).Head(-14f).HandN(0.40f, 1.12f, 20f).HandF(-0.06f, 1.18f).Blade(134f))
            .Key(41, P().Hip(0.14f, -0.38f, -16f).Chest(-40f).Head(14f).Feet(0.52f, -0.34f).HandN(0.32f, 0.62f, 10f).HandF(0.10f, 0.74f).Blade(158f), Ease.OutQuad)
            .Key(45, P().Hip(0.14f, -0.40f, -16f).Chest(-42f).Head(14f).Feet(0.52f, -0.34f).HandN(0.30f, 0.60f, 10f).HandF(0.08f, 0.72f).Blade(158f))
            .Key(68, Balance(), Ease.InOutQuad)
            .Travel(10, 19, 0.36f).Travel(32, 39, 0.16f).Travel(50, 64, -0.28f)
            .Hit(20, 24, Knee, 4, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.16f)
            .Vector(StrikeVector.Upward)
            .Hit(39, 45, Crest, 7, HitLevel.High, new Vector2(2.8f, 0.3f), stun: 24, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.17f, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust)
            .Fx(3, 3, FxKind.Glint).Fx(19, 25, FxKind.TrailFootN).Fx(39, 39, FxKind.Dust).Sword();

        /// <summary>Dead Weight: the weight closed in his left fist, once into the ribs, and once with both hands from above.</summary>
        internal static MoveDef DeadWeightBlows() => new MoveDef(DeadWeight, "Dead Weight", 75)
            .Key(8, Coil().HandN(-0.20f, 0.82f, 10f).HandF(0.06f, 1.26f).Blade(130f), Ease.OutQuad)
            .Key(17, Coil().HandN(-0.22f, 0.82f, 10f).HandF(0.06f, 1.26f).Blade(130f))
            .Key(22, Drive().HandN(0.62f, 0.80f).HandF(-0.08f, 1.14f).Blade(140f), Ease.OutQuad)
            .Key(24, Drive().HandN(0.62f, 0.84f).HandF(-0.08f, 1.14f).Blade(140f))
            .Key(35, Tall().HandN(0.06f, 1.76f, 70f).HandF(-0.02f, 1.66f).Blade(120f), Ease.InOutQuad)
            .Key(44, Tall().HandN(0.06f, 1.78f, 70f).HandF(-0.02f, 1.68f).Blade(118f))
            .Key(48, Bowed().Hip(0.17f, -0.26f, -13f).HandN(0.68f, 0.83f, -30f).HandF(0.54f, 0.96f).Blade(100f), Ease.OutQuad)
            .Key(52, Bowed().Hip(0.17f, -0.32f, -13f).HandN(0.69f, 0.68f, -50f).HandF(0.52f, 0.72f).Blade(96f))
            .Key(75, Balance(), Ease.InOutQuad)
            .Travel(10, 19, 0.34f).Travel(34, 45, 0.18f).Travel(57, 71, -0.28f)
            .Hit(20, 24, LeftFist, 4, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 21, hitstop: 6, shake: 0.14f, radius: 0.14f)
            .Vector(StrikeVector.Mid)
            .Hit(46, 52, BothFists, 7, HitLevel.Overhead, new Vector2(2.2f, 0.2f), stun: 24, hitstop: 10, shake: 0.30f, heavy: true, radius: 0.16f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead)
            .Accent(26, DeadLiftCue)
            .Fx(3, 3, FxKind.Glint).Fx(19, 25, FxKind.TrailFist).Fx(26, 26, FxKind.Glint).Fx(45, 53, FxKind.TrailFist).Fx(50, 50, FxKind.Dust).Sword();

        /// <summary>His shove with the chain let out: a hand's length of it between his fists, and all of him behind it.</summary>
        internal static MoveDef ForeclosureShove() => new MoveDef(Foreclosure, "Foreclosure", 59)
            .Key(8, Coil().Hip(-0.10f, -0.23f, 8f).HandN(-0.04f, 1.16f).HandF(0.02f, 0.96f).Blade(110f), Ease.OutQuad)
            .Key(19, Coil().Hip(-0.12f, -0.24f, 8f).HandN(-0.08f, 1.16f).HandF(-0.02f, 0.96f).Blade(110f))
            .Key(23, Reach().HandN(0.76f, 1.02f).HandF(0.74f, 0.88f).Blade(96f), Ease.OutExpo)
            .Key(28, Reach().HandN(0.76f, 1.02f).HandF(0.74f, 0.88f).Blade(96f))
            .Key(59, Balance(), Ease.InOutQuad)
            .Travel(12, 20, 0.26f).Travel(34, 48, -0.24f)
            .Hit(20, 26, BothFists, 6, HitLevel.Mid, new Vector2(PushAway.Shove, 0.5f), stun: PushAway.Stun, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.14f, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust).Armour(0, 26)
            .Fx(3, 3, FxKind.Glint).Fx(19, 27, FxKind.TrailFist).Fx(20, 20, FxKind.Dust).Sword();

        /// <summary>
        /// The Account Is Closed, once he has little left to lose. The wheel opens over his head, and three casts go out as far as the chain does: at the head, along the
        /// deck, at the hip. While the third is in the air his seal opens under Kage, and he stamps it. Any cast that lands ends it there and hauls Kage in
        /// (<see cref="ExecutionString"/>); a guarded one does not. After it he stands in his own chain for longer than after anything else he does.
        /// </summary>
        static MoveDef ClosedAccount() => new MoveDef(Closed, "The Account Is Closed", 228)
            .Key(12, Wheel(-0.04f, 1.60f).HandF(-0.06f, 1.12f).Blade(138f), Ease.InOutQuad)
            .Key(42, Wheel(0.00f, 1.70f).HandF(-0.06f, 1.14f).Blade(138f))
            .Key(46, Drive().HandN(0.58f, 1.094f).HandF(-0.12f, 1.04f).Blade(146f), Ease.OutExpo)
            .Key(53, Drive().HandN(0.58f, 1.094f).HandF(-0.12f, 1.04f).Blade(146f))
            .Key(64, Low().HandN(-0.24f, 0.76f).HandF(0.00f, 1.10f).Blade(136f), Ease.InOutQuad)
            .Key(70, Low().HandN(-0.26f, 0.76f).HandF(0.00f, 1.10f).Blade(136f))
            .Key(74, Sunk().HandN(0.52f, 0.54f).HandF(-0.02f, 0.96f).Blade(142f), Ease.OutExpo)
            .Key(81, Sunk().HandN(0.52f, 0.54f).HandF(-0.02f, 0.96f).Blade(142f))
            .Key(91, Wheel(-0.08f, 1.56f).HandF(-0.06f, 1.12f).Blade(138f), Ease.InOutQuad)
            .Key(98, Wheel(-0.06f, 1.62f).HandF(-0.06f, 1.12f).Blade(138f))
            .Key(102, Cast(0.46f, 0.68f).HandF(-0.06f, 1.00f).Blade(146f), Ease.OutExpo)
            .Key(110, Cast(0.46f, 0.68f).HandF(-0.06f, 1.00f).Blade(146f))
            .Key(126, P().Hip(-0.04f, -0.02f, 8f).Chest(8f).Head(-4f).LegN(104f, -104f, 10f).FootF(-0.12f, 0.13f).HandN(0.30f, 1.10f).HandF(-0.06f, 1.18f).Blade(136f), Ease.InOutQuad)
            .Key(141, P().Hip(-0.05f, -0.01f, 8f).Chest(8f).Head(-4f).LegN(108f, -104f, 10f).FootF(-0.12f, 0.13f).HandN(0.30f, 1.12f).HandF(-0.06f, 1.18f).Blade(136f))
            .Key(144, Sunk().Feet(0.42f, -0.34f).HandN(0.30f, 0.80f).HandF(-0.02f, 0.96f).Blade(142f), Ease.OutExpo)
            .Key(156, Sunk().Feet(0.42f, -0.34f).HandN(0.30f, 0.80f).HandF(-0.02f, 0.96f).Blade(142f))
            .Key(170, Tangled().Hip(-0.02f, -0.28f, -4f), Ease.InOutQuad)
            .Key(208, Tangled().Hip(-0.03f, -0.26f, -2f))
            .Key(228, Balance(), Ease.InOutQuad)
            .Armour(8, 46)
            .Chain(8, 0.46f, -90f, bow: 0.10f)
            .Chain(42, 0.86f, -90f, bow: 0.16f, spinDeg: -900f, e: Ease.Linear)
            .Chain(46, 1.50f, 0f, spinDeg: -1080f, e: Ease.OutExpo)
            .Chain(52, 1.50f, 0f, spinDeg: -1080f)
            .Chain(62, 0.60f, -110f, bow: 0.10f, spinDeg: -1080f, e: Ease.InOutQuad)
            .Chain(70, 0.52f, -156f, bow: 0.12f, spinDeg: -1080f)
            .Chain(74, 1.50f, -11f, bow: -0.05f, spinDeg: -1080f, e: Ease.OutExpo)
            .Chain(79, 1.50f, -11f, spinDeg: -1080f)
            .Chain(88, 0.50f, -90f, bow: 0.10f, spinDeg: -1080f, e: Ease.InOutQuad)
            .Chain(98, 0.56f, -90f, bow: 0.12f, spinDeg: -1260f, e: Ease.Linear)
            .Chain(102, 1.56f, -4f, spinDeg: -1440f, e: Ease.OutExpo)
            .Chain(107, 1.56f, -4f, spinDeg: -1440f)
            .Chain(124, 0.80f, -44f, bow: -0.10f, spinDeg: -1440f, e: Ease.InQuad)
            .Chain(154, 0.36f, -80f, spinDeg: -1440f)
            .Chain(228, 0.38f, -90f, spinDeg: -1440f)
            .Travel(55, 67, 0.50f).Travel(82, 94, 0.50f).Travel(208, 222, -0.10f)
            .Hit(46, 51, Blade, 5, HitLevel.High, Vector2.zero, stun: 64, hitstop: 8, shake: 0.22f, radius: HeadCast)
            .ChainWhip(0.20f).Vector(StrikeVector.Mid)
            .Hit(74, 79, Blade, 5, HitLevel.Low, Vector2.zero, stun: 57, hitstop: 8, shake: 0.22f, radius: 0.13f)
            .ChainWhip(0.30f).Vector(StrikeVector.Low)
            .Hit(102, 107, Blade, 5, HitLevel.Mid, Vector2.zero, stun: 52, hitstop: 8, shake: 0.24f, radius: 0.13f)
            .ChainWhip(0.30f).Vector(StrikeVector.Thrust)
            .HazardOnTarget(90, Seal)
            .Accent(12, ClosedWheelCue).Accent(30, ClosedHighCue).Accent(58, ClosedLowCue).Accent(86, ClosedMidCue)
            .Cue(90, ClosedMarkCue, sound: false).Accent(160, ClosedWrapCue)
            .Gust(46, new Vector2(11f, 0f), 0.20f).Gust(74, new Vector2(9f, -3f), 0.20f).Gust(102, new Vector2(11f, 0f), 0.20f).Gust(144, new Vector2(2f, 9f), 0.24f)
            .Fx(6, 6, FxKind.Glint).Fx(46, 46, FxKind.Dust).Fx(74, 74, FxKind.Dust).Fx(102, 102, FxKind.Dust).Fx(144, 144, FxKind.Dust).Sword();

        /// <summary>
        /// His seal on the floor. It opens where Kage stands and stays there for 54 frames of the move, 37 of them after the third cast, so one dash is enough even for a Kage who has just guarded it. It is the one blow of his
        /// that no guard stops, and the only one marked in red. It goes with the move: a catch, or a blow that stops him, takes it off the floor.
        /// </summary>
        static readonly HazardDef Seal = new()
        {
            id = ClosedStamp,
            telegraphFrames = 54, withMove = true, endsWithMove = true,
            strikeFrames = 6,
            size = new Vector2(1.7f, 0.7f),
            hit = new HitWindow
            {
                dmg = 8, level = HitLevel.Unblockable, kb = new Vector2(1.6f, 4.2f),
                stun = 28, hitstop = 10, shake = 0.45f, knockdown = true, heavy = true,
            },
            telegraphCue = ClosedSealCue, strikeCue = ClosedStampCue,
        };

        /// <summary>
        /// Paid in Full, only for a Kage a cast has caught: hauled in, the knee as he arrives, the elbow, and the sickle from above with both hands. The first two follow from
        /// the catch. The last does not: it is held up long enough for him to have his guard back.
        /// </summary>
        internal static MoveDef ExecutionString() => new MoveDef(Execution, "Paid in Full", 128)
            .Key(4, Cast(0.44f, 0.74f).HandF(-0.06f, 1.00f).Blade(146f), Ease.OutQuad)
            .Key(11, Coil().Hip(-0.14f, -0.27f, 10f).Chest(14f).Feet(0.42f, -0.39f).HandN(-0.12f, 1.00f).HandF(-0.08f, 1.06f).Blade(136f), Ease.InOutQuad)
            .Key(20, Coil().Hip(-0.15f, -0.28f, 10f).Chest(12f).Feet(0.42f, -0.39f).HandN(-0.22f, 0.94f).HandF(-0.08f, 1.06f).Blade(136f))
            .Key(25, P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(100f, -118f, 10f).FootF(-0.06f, 0.14f, -18f).HandN(0.26f, 0.94f, 10f).HandF(-0.04f, 1.18f).Blade(134f), Ease.OutQuad)
            .Key(28, P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(106f, -118f, 10f).FootF(-0.06f, 0.14f, -18f).HandN(0.24f, 0.92f, 10f).HandF(-0.04f, 1.18f).Blade(134f))
            .Key(38, Coil().HandN(-0.14f, 1.12f, 40f).HandF(0.00f, 1.20f).Blade(134f), Ease.InOutQuad)
            .Key(44, Drive().HandN(0.58f, 1.04f, 120f).HandF(-0.10f, 1.10f).Blade(140f), Ease.OutQuad)
            .Key(46, Drive().HandN(0.58f, 1.04f, 120f).HandF(-0.10f, 1.10f).Blade(140f))
            .Key(60, Tall().HandF(-0.06f, 1.78f).Blade(130f).HandN(0.06f, 1.68f), Ease.InOutQuad)
            .Key(74, Tall().Hip(-0.06f, -0.05f, 8f).HandF(-0.05f, 1.82f).Blade(126f).HandN(0.07f, 1.72f))
            .Key(78, Bowed().Hip(0.16f, -0.25f, -12f).HandF(0.62f, 1.04f).Blade(-7f).HandN(0.52f, 0.92f), Ease.InCubic)
            .Key(84, Bowed().Hip(0.15f, -0.36f, -13f).HandF(0.86f, 0.25f).Blade(-43f).HandN(0.44f, 0.54f), Ease.OutQuad)
            .Key(100, Bowed().Hip(0.14f, -0.36f, -13f).HandF(0.50f, 0.52f).Blade(-52f).HandN(0.42f, 0.52f))
            .Key(128, Balance(), Ease.InOutQuad)
            .Pull(3, 20, 16f)
            .Travel(16, 23, 0.26f).Travel(36, 43, 0.12f).Travel(62, 76, 0.24f).Travel(104, 120, -0.24f)
            .Hit(24, 28, Knee, 4, HitLevel.Mid, new Vector2(0.3f, 0f), stun: 40, hitstop: 7, shake: 0.18f, radius: 0.17f)
            .Vector(StrikeVector.Upward)
            .Hit(42, 46, LeftFist, 4, HitLevel.High, new Vector2(1.0f, 0f), stun: 34, hitstop: 7, shake: 0.18f, radius: 0.15f)
            .Vector(StrikeVector.Mid)
            .Hit(78, 84, Blade, 10, HitLevel.Overhead, new Vector2(2.4f, -2.8f), stun: 32, hitstop: 13, shake: 0.52f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead)
            .Accent(0, ExecutionCatchCue).Accent(8, ExecutionHaulCue).Accent(52, ExecutionRaiseCue).Accent(82, ExecutionSealCue)
            .Gust(78, new Vector2(5f, -12f), 0.22f)
            .Fx(23, 29, FxKind.TrailFootN).Fx(41, 47, FxKind.TrailFist).Fx(54, 54, FxKind.Glint).Fx(76, 85, FxKind.TrailBlade).Fx(82, 82, FxKind.Dust).Sword();

        /// <summary>
        /// He settles into "Balanced Accounts" (<see cref="PhaseDef.enterMove"/>): the coil shaken off his arm, the weight caught by its fall and swung once over his
        /// head, and both arms out like the beam of a scale until it hangs level. Nothing hurts him before that, and it hurts nobody.
        /// </summary>
        public static readonly MoveDef Entry = new MoveDef(Settle, "Balanced Accounts", 108)
            .Key(12, P().Hip(-0.04f, -0.18f, 2f).Chest(-10f).Head(14f).Feet(0.36f, -0.34f).HandN(0.26f, 1.02f).HandF(0.20f, 0.84f).Blade(-60f), Ease.InOutQuad)
            .Key(26, P().Hip(-0.02f, -0.12f, 3f).Chest(4f).Head(2f).Feet(0.38f, -0.36f).HandN(0.46f, 0.96f).HandF(0.02f, 0.84f).Blade(-80f), Ease.OutQuad)
            .Key(40, Wheel(-0.02f, 1.70f).HandF(-0.08f, 0.90f).Blade(-110f), Ease.InOutQuad)
            .Key(56, P().Hip(-0.02f, -0.08f, 4f).Chest(6f).Head(-8f).Feet(0.38f, -0.38f).HandN(0.44f, 1.24f).HandF(-0.42f, 1.24f).Blade(176f), Ease.InOutQuad)
            .Key(78, P().Hip(-0.02f, -0.07f, 4f).Chest(7f).Head(-10f).Feet(0.38f, -0.38f).HandN(0.44f, 1.28f).HandF(-0.42f, 1.28f).Blade(180f))
            .Key(92, Balance(), Ease.InOutQuad)
            .Key(108, Balance())
            .Invuln(0, 78).Armour(0, 108)
            .Accent(12, SettleDropCue).Accent(30, SettleWheelCue).Cue(56, SettleScaleCue, sound: false).Accent(72, SettleLevelCue).Cue(92, SettleReadyCue, sound: false)
            .Gust(30, new Vector2(3f, 6f), 0.30f).Fx(26, 26, FxKind.Dust).Fx(72, 72, FxKind.Glint).Fx(92, 92, FxKind.Dust).Sword();

        // ================================================================ his kit
        /// <summary>Registers everything he has beside his normal moves, and the strings his rung plays (<see cref="ActTwoSubBossLadder.Kasane"/>): each phase only among its own.</summary>
        public static void Register()
        {
            RegisterCues();
            var fang = JsTables.BossAbility(Fang);
            var step = JsTables.BossAbility(Step);

            // The Ledger
            var chain = LedgerChain();
            Accent(chain);
            RegisterMove(Catches(chain, CriticalReap()), 27, 5.5, 150, 350, 0.7);
            chain.hits[0].parriedStun = 44;
            var flick = WeightFlick();
            Accent(flick);
            RegisterMove(Catches(flick, QuickReap()), 16, 3, 140, 300, 0.45);
            RegisterMove(OverheadHook(), 20, 3.5, 0, 175, 0.4);
            var sweep = LedgerSweep();
            Accent(sweep);
            RegisterMove(sweep, 18, 4.0, 120, 290, 0.5);
            RegisterMove(LedgerFang(fang), 27, fang.Cd, fang.Range[0], fang.Range[1], fang.Chance);
            PushAway.Reg(Dun, Beats(FinalNotice(), 19), 1.4f);
            Art(ContraEntry(), 0, 6.5, 0f, 1.7f, 0.45f, Pressed).reactive = true;
            Inside(Signed(new MoveDef(Countersign, "Countersign", 73)), 16, 3.0);
            Inside(SignHere(), 16, 3.4);
            KasaneInside.Register();

            // Balanced Accounts
            var slam = AuditSlam();
            Accent(slam);
            RegisterMove(slam, 30, 5.8, 125, 300, 0.55);
            RegisterMove(LedgerStep(step), 25, step.Cd, step.Range[0], step.Range[1], step.Chance);
            Art(Garnishment(), 18, 5.5, 1.15f, 2.75f, 0.6f);
            Art(DoubleEntryString(), 17, 7.0, 0.7f, 2.3f, 0.6f).weight = 1.4f;
            Art(LateFeeCast(), 37, 8.0, 0f, 1.8f, 0.5f, (self, kage) => Pressed(self, kage) && !AIInputSource.WallBehind(self, kage)).reactive = true;
            Inside(CollateralBlows(), 17, 3.2);
            Inside(DeadWeightBlows(), 17, 3.6);
            PushAway.Reg(Foreclosure, Beats(ForeclosureShove(), 19), 1.4f);
            var closed = Beats(ClosedAccount(), 42);
            closed.onContact = Beats(ExecutionString(), 20);
            closed.contactRequiresHit = true;
            Reg(Closed, closed, 48, 1.3f, 3.2f, 1f, Closing).weight = 3f;

            var rung = ActTwoSubBossLadder.Kasane;
            rung.Chain(Chain, Fang, Hook);
            rung.Chain(Flick, Fang, Sweep, Hook);
            rung.Chain(Hook, Sweep, Flick, Fang);
            rung.Chain(Sweep, Hook, Flick, Fang);
            rung.Chain(Fang, Flick, Hook, Chain);
            rung.Chain(Contra, Flick, Hook);
            rung.Chain(Slam, Step, DoubleEntry, Garnish);
            rung.Chain(Step, DoubleEntry, Garnish, Slam);
            rung.Chain(Garnish, Slam, Step, DoubleEntry);
            rung.Chain(DoubleEntry, Step, Garnish);
            rung.Chain(LateFee, Garnish, Step, Slam);
            KasaneInside.Strings();
            rung.Chain(Closed);         // nothing follows it: the opening is the point
        }
    }
}
