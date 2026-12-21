using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's signatures (spec §5), style moves (§7), phase shifts and the Thousand Petal Requiem (§6). The wind-up W of each signature is the frame
    /// its first blow, throw or vanish happens on; cooldown, band and roll are the spec's table. A move that changes with her phase (one, two or three
    /// blinks; one or two volleys; two or three storm columns; eight or ten petals; the exit glints max(a, b × factor)) is built once per phase and
    /// picked with <see cref="MoveDef.variantFor"/>.
    /// </summary>
    public static partial class AkariFight
    {
        public static MoveDef TwinFang, ShadowFlip, BlossomArc, ReturningBloom, ReturningBloomDemon, KunaiFan, AerialDive, AerialDiveLand, PoisonTrap;
        public static MoveDef PetalCross, PhantomDash, ThousandCuts, PetalTornado, MirrorClones, LotusBind;
        public static MoveDef Ashibari, SkyPetals, RisingBloom, UtsusemiRetreat, ShiftII, ShiftIII, Requiem;
        /// <summary>Per phase tier (I, II, III): the moves that change with her phase.</summary>
        public static readonly MoveDef[] SmokeStep = new MoveDef[3], Blink = new MoveDef[3], PoisonKunai = new MoveDef[3], FalseOpening = new MoveDef[3];
        public static readonly MoveDef[] PetalStorm = new MoveDef[3], PetalBurst = new MoveDef[3], Utsusemi = new MoveDef[3], UtsusemiEvade = new MoveDef[3];
        public static readonly MoveDef[] Kawarimi = new MoveDef[3];
        public static readonly MoveDef[] FoldingSky = new MoveDef[4];
        public static MoveDef SilkReversal;
        public static MoveDef DemonReel, DemonReelFinal, NightParade, NightParadeFinal;

        /// <summary>Every move of her fight, for the tests and the style's move list.</summary>
        public static readonly List<MoveDef> AllMoves = new();

        /// <summary>The ids of every move of her fight (with the Petal Waltz).</summary>
        public static IEnumerable<string> AllMoveIds
        {
            get
            {
                var seen = new HashSet<string>();
                foreach (var m in AllMoves) if (seen.Add(m.id)) yield return m.id;
                if (seen.Add(Fan5Id)) yield return Fan5Id;
            }
        }

        static MoveDef Keep(MoveDef m)
        {
            // pose keys in frame order (a looped move adds its loop keys after its end key); a stable sort keeps equal frames as written
            if (m.keys.Count > 1) { var sorted = System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(m.keys, k => k.frame)); m.keys.Clear(); m.keys.AddRange(sorted); }
            if (!AllMoves.Contains(m)) AllMoves.Add(m);
            return m;
        }

        /// <summary>One of her ability moves by phase tier (the variants share the ability's id).</summary>
        static MoveDef ByTier(MoveDef[] tiers, Fighter f) => tiers[Tier(f)];

        /// <summary>The blows in a row she takes before she is gone (Raikon's Afterimage Feint waits for four).</summary>
        public const int KawarimiAfterHits = 3;
        /// <summary>The share of its reach the phase III blade flies before it turns.</summary>
        const float BloomDemonReach = 0.8f;

        // ---------------------------------------------------------------------------------------------- registration
        static void RegisterSignatures()
        {
            // phase I: precision and misdirection
            Reg(TwinFangId, TwinFang, 3.2f, 0, 300, 0.7f);
            Reg(SilkReversalId, SilkReversal, 5f, 0, 184, .85f);
            Reg(FoldingSkyId, FoldingSky[0], 9f, 85, 920).move.variantFor = f => FoldingSky[PhaseOf(f)];
            Reg(SmokeStepId, SmokeStep[0], 5.5f, 120, 700, 0.55f).move.variantFor = f => ByTier(SmokeStep, f);
            Reg(BlinkId, Blink[0], 4.2f, 80, 800, 0.55f).move.variantFor = f => ByTier(Blink, f);
            Reg(PoisonKunaiId, PoisonKunai[0], 4.2f, 220, 900, 0.6f).move.variantFor = f => ByTier(PoisonKunai, f);
            Reg(ShadowFlipId, ShadowFlip, 4.5f, 0, 170, 0.55f);
            Reg(BlossomArcId, BlossomArc, 3.4f, 0, 260, 0.7f);
            // the spec's 280 px: a Kage who chases her never saw it (2026-12-06)
            Reg(ReturningBloomId, ReturningBloom, 4.6f, 220, 980, 0.6f).move.variantFor = f => Tier(f) >= 2 ? ReturningBloomDemon : ReturningBloom;
            // phase II: dance of petals
            Reg(FalseOpeningId, FalseOpening[1], 9f, 100, 520, 0.6f).move.variantFor = f => ByTier(FalseOpening, f);
            Reg(PetalStormId, PetalStorm[1], 6f, 0, 900, 0.65f).move.variantFor = f => ByTier(PetalStorm, f);
            Reg(KunaiFanId, KunaiFan, 6f, 150, 750, 0.55f);
            Reg(AerialDiveId, AerialDive, 5.5f, 180, 700, 0.55f);
            Reg(PoisonTrapId, PoisonTrap, 9f, 100, 800, 0.5f);
            Reg(PetalBurstId, PetalBurst[1], 15f, 0, 1400, 0.6f).move.variantFor = f => ByTier(PetalBurst, f);
            // phase III: demon of petals
            Reg(DemonReelId, DemonReel, 6f, 0, 208).move.variantFor = f => PhaseOf(f) == 3 ? DemonReelFinal : DemonReel;
            Reg(NightParadeId, NightParade, 8f, 100, 800).move.variantFor = f => PhaseOf(f) == 3 ? NightParadeFinal : NightParade;
            // the dash and the second blow reach about 440 px: the spec's 520 px top of the band whiffed (2026-12-21)
            Reg(PetalCrossId, PetalCross, 7f, 120, 420, 0.7f);
            Reg(PhantomDashId, PhantomDash, 5f, 100, 700, 0.7f);
            Reg(ThousandCutsId, ThousandCuts, 5.5f, 0, 220, 0.65f);
            Reg(PetalTornadoId, PetalTornado, 8f, 125, 1200, 0.6f);
            Reg(MirrorClonesId, MirrorClones, 14f, 150, 800, 0.6f);
            Reg(LotusBindId, LotusBind, 11f, 120, 880, 0.6f);      // the spec's 200 px near edge let a Kage who chases her never see it (2026-12-06)
            // style moves
            Reg(UtsusemiId, Utsusemi[0], 2.4f, 0, 380).move.variantFor = f => ByTier(Utsusemi, f);
            var slip = Reg(UtsusemiEvadeId, UtsusemiEvade[0], 2.4f, 0, 380);
            slip.move.variantFor = f => ByTier(UtsusemiEvade, f);
            slip.escapeAfterHits = 1;
            slip.escapeIf = AkariStyle.CanSlipPressure;
            // the substitution is also her way out of a long string: the third blow in a row lands and leaves him the husk (Fighter.Ascendant.cs)
            var kawarimi = Reg(KawarimiId, Kawarimi[0], 6.5f, 0, 400);
            kawarimi.move.variantFor = f => ByTier(Kawarimi, f);
            kawarimi.escapeAfterHits = KawarimiAfterHits;
            Reg(AshibariId, Ashibari, 4.8f, 0, 190);
            Reg(SkyPetalsId, SkyPetals, 2.6f, 140, 460);
            Reg(RisingBloomId, RisingBloom, 2.2f, 0, 215);
        }

        /// <summary>The cooldown, band and roll of one of her abilities (the style's pick reads them).</summary>
        public static AbilityDef Ability(string id) => AbilityCatalog.Get(id);

        // ---------------------------------------------------------------------------------------------- building
        static void BuildSignatures()
        {
            foreach (var m in new[] { Fan1, Fan2, Fan3, Fan4, FanAir, FanCounter, Fan1Fwd, Fan2DiagDown, Fan4DiagUp, Fan3Up, Tell, TellShort }) Keep(m);
            // the Petal Waltz (fan5) is built by AkariAbilities; kept here so the well-formed and cue checks see it like every move of hers
            Keep(AkariAbilities.PetalWaltzMove);
            BuildPhaseI();
            BuildPhaseII();
            BuildPhaseIII();
            BuildFanPatterns();
            BuildStyle();
            BuildFanArts();
            BuildShifts();
            BuildRequiem();
            BuildPetalRain();
        }

        static void BuildFanPatterns()
        {
            // Give ground, skim in at shin height, hang the other fan high before the overhead.
            SilkReversal = Keep(new MoveDef(SilkReversalId, "Silk Reversal", 68)
                .Key(10, Coil(.07f), Ease.OutQuad)
                .Key(17, Crouch().Fans2(.22f, .58f, 122f, -.06f, 1.2f, 148f))
                .Key(22, Lunge(1.2f).Fans2(.69f, .44f, -22f, .04f, 1.36f, 133f), Ease.OutExpo)
                .Key(28, LowGuard())
                .Key(37, Body(-.04f, -.04f, 7f, 10f, -6f, .32f, -.26f).Fans2(.34f, .84f, -24f, .16f, 1.65f, 115f), Ease.OutQuad)
                .Key(43, Lunge(1.2f).Fans2(.25f, .87f, 32f, .72f, .85f, -36f), Ease.OutExpo)
                .Key(50, Crouch(-.1f).Fans2(.25f, .99f, 80f, .56f, .54f, -65f))
                .Key(68, Ready(), Ease.InOutQuad)
                .Move(2, 10, -3.5f).Move(15, 23, 6.6f).Move(38, 44, 3.3f)
                .Hit(19, 24, Near, Dmg(5), HitLevel.Low, new Vector2(.65f, 0f), stun: 12, hitstop: 4, shake: .06f, radius: HeavyR)
                .Hit(40, 45, Far, Dmg(11), HitLevel.Overhead, new Vector2(2.5f, -.5f), stun: 24, hitstop: 7, shake: .19f, heavy: true, radius: HeavyR)
                .Cue(5, GemNearCue).Cue(19, ArcLowCue).Cue(30, GemCue).Cue(40, FallCutCue)
                .Fx(19, 26, FxKind.TrailBladeN).Fx(40, 48, FxKind.TrailBlade)
                .Sword().Fixed());

            // Pairs are (lane relative to Kage, extra warning frames). The first mark locks the whole formation.
            FoldingSky[0] = SkyCast("Silk Moon", (-1, 0), (0, 12), (1, 24));
            FoldingSky[1] = SkyCast("Rose Spindle", (-1, 0), (1, 0), (0, 18));
            FoldingSky[2] = SkyCast("Oni Fangs", (0, 0), (-1, 10), (1, 18), (-2, 26), (2, 34));
            FoldingSky[3] = SkyCast("Eclipse Lily", (-2, 0), (2, 0), (-1, 11), (1, 11), (0, 22));
        }

        static MoveDef SkyCast(string name, params (int lane, int delay)[] pattern)
        {
            const int cast = 14;
            int first = cast + SkyCut.telegraphFrames;
            int last = first + pattern[pattern.Length - 1].delay;
            var m = new MoveDef(FoldingSkyId, name, last + 24)
                .Key(cast, CrossedHigh(Coil()), Ease.OutQuad)
                .Key(cast + 6, Spread(Ready(), .36f), Ease.OutExpo)
                .Key(first - 3, Crossed(Coil(.08f)), Ease.InOutQuad)
                .Key(first + 2, Spread(Lunge(), -.24f), Ease.OutExpo)
                .Key(last - 4, CrossedHigh(Ready()), Ease.InOutQuad)
                .Key(last + 2, Spread(Crouch(-.16f)), Ease.OutExpo)
                .Key(last + 10, Spent()).Key(last + 24, Ready(), Ease.InOutQuad)
                .Cue(2, GemCue).Cue(cast, ConductCue).Cue(first, WindCutCue).Cue(last, CrossCutCue)
                .Step(cast, f =>
                {
                    if (Foe(f) == null) return;
                    float origin = Foe(f).Pos.x;
                    foreach (var (lane, delay) in pattern)
                    {
                        float x = origin + lane * f.facing * 1.95f;
                        // Never pile off-stage hits on the nearest wall.
                        if (x < f.StageLeft || x > f.StageRight) continue;
                        var h = Lay(f, SkyCut, x, telegraph: SkyCut.telegraphFrames + delay);
                        AkariDirector.Of(f).SkyCuts.Add(h);
                    }
                }).Sword();
            return Keep(m);
        }

        // ============================================================================================== PHASE I
        static void BuildPhaseI()
        {
            // TWIN BLOSSOM: two fan gems flash separately, then advancing lead and rear cuts (.17 s windows, a 520 px/s step-in each); the second
            // crescent is thicker. W .42, 7 then 12.
            int w = F(0.42), win = F(0.17) - 1;
            TwinFang = Keep(new MoveDef(TwinFangId, "Twin Blossom", w + 52)
                .Key(10, Coil(0.02f).Fans2(0.14f, 1.06f, 150f, -0.06f, 1.2f, 158f), Ease.OutQuad)
                .Key(w - 1, Coil(0.08f).Fans2(0.1f, 0.98f, 156f, -0.14f, 1.16f, 166f), Ease.InOutQuad)
                .Key(w + 3, Lunge(1.1f).Fans2(0.1f, 1.0f, 150f, 0.72f, 1.06f, -6f), Ease.OutExpo)
                .Key(w + 10, Lunge(1.1f).Fans2(0.06f, 1.12f, 150f, 0.6f, 0.96f, -26f))
                .Key(w + 18, Lunge(1.2f).Fans2(0.7f, 0.98f, -8f, 0.3f, 1.0f, 40f), Ease.OutExpo)
                .Key(w + 26, Lunge(1.2f).Fans2(0.58f, 0.84f, -36f, 0.28f, 1.0f, 44f))
                .Key(w + 52, Ready(), Ease.InOutQuad)
                .Move(w - 2, w + win - 2, M(520)).Move(w + 13, w + 13 + win, M(520))
                .Hit(w, w + win, Far, Dmg(7), HitLevel.Mid, new Vector2(1.0f, 0f), stun: 20, hitstop: 5, shake: 0.08f, radius: LightR)
                .Hit(w + 15, w + 15 + win, Near, Dmg(12), HitLevel.Mid, new Vector2(2.6f, 0.6f), stun: 26, hitstop: 8, shake: 0.2f, heavy: true, radius: HeavyR)
                .Cue(2, GemCue).Cue(14, GemNearCue, sound: false)
                .Cue(w, CutCue).Cue(w + 15, CutHeavyCue)
                .Fx(w, w + win + 1, FxKind.TrailBlade).Fx(w + 15, w + 16 + win, FxKind.TrailBladeN)
                .Sword().Fixed());

            // SMOKE STEP: crouched, fans folded into a translucent petal veil; gone .2 s, out 150 px from Kage (behind him on a .55 roll), then an
            // open-fan slash after the exit glint max(.18, .26 × factor). W .36, 10.
            for (int t = 0; t < 3; t++) SmokeStep[t] = Keep(SmokeStepMove(t));

            // BLINK: a ground petal imprint at each destination before she goes, a thin silhouette smear where she was; one blink in I, two in II,
            // three in III, .24 s apart, .12 s invulnerable each, then fan1. W .32.
            for (int t = 0; t < 3; t++) Blink[t] = Keep(BlinkChain(t));

            // POISON PETALS: the fans flick three green-edged petal darts from the open rim, vertical spread -150/0/+150; a second volley .3 s later
            // in II and III; 1.6 s poison. W .36, 5 each.
            for (int t = 0; t < 3; t++) PoisonKunai[t] = Keep(PoisonPetals(t));

            // SHADOW FLIP: a backward leap (300 px/s back for .55 s), .3 s invulnerable from take-off, paired petal darts at W + .24 (±.08 rad),
            // 1.2 s poison. W .30, 4 each. The spec asks for a real backflip; fighters stay upright in this game (docs/combat-flow.md: no pose
            // leans the hips past 45 degrees), so it is a laid-back arch and a tuck, the flip read from the ribbon loops of its cue.
            w = F(0.30);
            int flip = F(0.55);
            ShadowFlip = Keep(new MoveDef(ShadowFlipId, "Shadow Flip", w + flip + 18)
                .Key(w - 2, Crouch(0.04f).Fans2(0.2f, 0.84f, 100f, 0.1f, 0.86f, 120f), Ease.OutQuad)
                .Key(w + 8, Body(-0.1f, 0.08f, 38f, 30f, -16f, 0.1f, -0.2f, 0.4f).Fans2(0.06f, 1.5f, 110f, -0.3f, 1.34f, 150f), Ease.OutQuad)
                .Key(w + 16, Body(-0.06f, 0.04f, 8f, 4f, -6f, 0.16f, -0.06f, 0.5f).Fans2(0.56f, 1.2f, -10f, 0.5f, 1.0f, -22f), Ease.OutExpo)
                .Key(w + 30, Tuck().Fans2(0.4f, 1.04f, 10f, 0.36f, 1.0f, -4f), Ease.InOutQuad)
                .Key(w + flip + 18, Ready(), Ease.InOutQuad)
                .Move(w, w, -M(300), 5.2f, setY: true).Move(w + 1, w + flip, -M(300))
                .Invuln(w, w + F(0.30))
                .Step(w + F(0.24), f => FlipDarts(f))
                .Cue(w, FlipCue)
                .Sword());

            // BLOSSOM ARC: a wide leading fan sweep with a 360 px/s step-in, then the opposite fan's rising return .2 s later (.14 s windows; 250 px
            // first reach, .8 × on the return, the wind visible beyond the rim). Layered low then high crescents. W .44, 12 then 8.
            w = F(0.44);
            int ret = w + F(0.2), aw = F(0.14) - 1;
            BlossomArc = Keep(new MoveDef(BlossomArcId, "Blossom Arc", ret + aw + 26)
                .Key(w - 1, Coil(0.1f).Fans2(0.12f, 0.96f, 150f, -0.2f, 0.9f, 176f), Ease.InOutQuad)
                .Key(w + 4, Lunge(1.3f).Fans2(0.12f, 1.0f, 150f, 0.76f, 0.96f, -14f), Ease.OutExpo)
                .Key(w + aw, Lunge(1.3f).Fans2(0.14f, 0.8f, 110f, 0.66f, 0.88f, -40f))
                // the near fan comes round low and forward for the return, so its rising cut passes up through him inside its window
                .Key(ret, Lunge(1.3f).Fans2(0.5f, 0.72f, -30f, 0.62f, 0.86f, -44f), Ease.InOutQuad)
                .Key(ret + 4, Body(0.08f, -0.04f, -6f, 4f, -6f, 0.36f, -0.22f).Fans2(0.6f, 1.5f, 70f, 0.3f, 0.9f, -30f), Ease.OutExpo)
                .Key(ret + aw, Body(0.08f, -0.04f, -6f, 4f, -6f, 0.36f, -0.22f).Fans2(0.5f, 1.58f, 96f, 0.3f, 0.9f, -30f))
                .Key(ret + aw + 26, Ready(), Ease.InOutQuad)
                .Move(w - 3, w + aw, M(360))
                .Extend(w - 1, 0f).Extend(w + 2, M(250) - 1.15f, Ease.OutExpo).Extend(w + aw, M(250) - 1.15f)
                .Extend(ret, 0.8f * (M(250) - 1.15f)).Extend(ret + aw + 2, 0f)
                .Hit(w, w + aw, Far, Dmg(12), HitLevel.Low, new Vector2(1.6f, 0f), stun: 22, hitstop: 7, shake: 0.14f, heavy: true, radius: HeavyR)
                .Hit(ret, ret + aw, Near, Dmg(8), HitLevel.Mid, new Vector2(1.0f, 4.2f), stun: 22, hitstop: 6, shake: 0.12f, launch: true, radius: HeavyR)
                .Cue(4, GemCue).Cue(w, ArcLowCue).Cue(ret, ArcHighCue)
                .Fx(w, w + aw + 2, FxKind.TrailBlade).Fx(ret, ret + aw + 2, FxKind.TrailBladeN)
                .Sword().Fixed());

            // RETURNING BLOOM: both fans sweep outward and launch one detached fan-shaped wind blade (not the fan): out at 1700 px/s to 900 px, back at
            // 1500, harmless on the way back; she stays open through the recall flourish. W .50, 11.
            w = F(0.50);
            int back = w + Mathf.CeilToInt(M(900) / M(1700) * 60f) + Mathf.CeilToInt(M(900) / M(1500) * 60f);
            ReturningBloom = Keep(new MoveDef(ReturningBloomId, "Returning Bloom", back + 22)
                .Key(w - 2, Crossed(Coil(0.06f)), Ease.InOutQuad)
                .Key(w + 4, Spread(Body(0.04f, -0.1f, -4f, -6f, 4f, 0.34f, -0.28f), 0.04f), Ease.OutExpo)
                .Key(w + 14, Spread(Body(0.02f, -0.1f, -2f, -4f, 3f, 0.32f, -0.28f), 0.1f))
                .Key(back - 6, Spread(Body(0f, -0.12f, 0f, 0f, 0f, 0.3f, -0.28f), -0.08f), Ease.InOutQuad)
                .Key(back + 2, Body(-0.04f, -0.16f, 6f, 10f, -4f, 0.28f, -0.3f).Fans2(0.24f, 1.24f, 120f, 0.5f, 1.3f, 60f), Ease.OutQuad)
                .Key(back + 22, Ready(), Ease.InOutQuad)
                .Step(w, f => LaunchBloom(f))
                .Cue(6, GemCue).Cue(w, BloomCastCue)
                .Fx(w - 2, w + 8, FxKind.TrailBlade).Fx(w - 2, w + 8, FxKind.TrailBladeN)
                .Sword());

            // Phase III: the blade turns at four fifths of its reach and she is gone with it, to the petal imprint laid behind Kage twelve frames
            // before; the exit glint, then one cut (7) while the blade comes home to her new place. One move, so the director keeps the blade alive.
            int turn = w + Mathf.CeilToInt(BloomDemonReach * M(900) / M(1700) * 60f), cut = turn + Glint(2, 0.2f, 0.26f);
            ReturningBloomDemon = Keep(new MoveDef(ReturningBloomId, "Returning Bloom", cut + 32)
                .Key(w - 2, Crossed(Coil(0.06f)), Ease.InOutQuad)
                .Key(w + 4, Spread(Body(0.04f, -0.1f, -4f, -6f, 4f, 0.34f, -0.28f), 0.04f), Ease.OutExpo)
                .Key(turn - 2, Crouch(0.04f).Fans2(0.2f, 0.84f, 100f, 0.1f, 0.86f, 120f), Ease.InOutQuad)
                .Key(cut - 1, Coil(0.04f), Ease.InOutQuad)
                .Key(cut + 3, Lunge(1.1f).Fans2(0.22f, 0.96f, 40f, 0.72f, 1.04f, -10f), Ease.OutExpo)
                .Key(cut + 8, Lunge(1.1f).Fans2(0.22f, 0.94f, 36f, 0.6f, 0.96f, -30f))
                .Key(cut + 32, Ready(), Ease.InOutQuad)
                .Move(cut - 2, cut + 3, 2.2f)
                .Step(w, f => LaunchBloom(f))
                .Step(turn - 12, f => MarkBlink(f, 0, true)).Step(turn, f => BlinkHop(f, 0))
                .Invuln(turn, turn + 6).NoPush(turn, turn + 2)
                .Hit(cut, cut + 4, Far, Dmg(7), HitLevel.Mid, new Vector2(1.4f, 0.2f), stun: 20, hitstop: 5, shake: 0.1f, radius: HeavyR)
                .Cue(6, GemCue).Cue(w, BloomCastCue).Cue(turn + 1, GlintCue).Cue(cut, CutCue)
                .Fx(w - 2, w + 8, FxKind.TrailBlade).Fx(w - 2, w + 8, FxKind.TrailBladeN).Fx(cut, cut + 6, FxKind.TrailBlade)
                .Sword().Fixed());
        }

        static MoveDef SmokeStepMove(int tier)
        {
            int w = F(0.36), gone = F(0.2), emerge = w + gone, g = Glint(tier, 0.18f, 0.26f), cut = emerge + g;
            return new MoveDef(SmokeStepId, "Smoke Step", cut + 28)
                .Key(10, Crouch(0.02f).Fans2(0.16f, 0.86f, 110f, 0.1f, 0.82f, 70f), Ease.OutQuad)
                .Key(w, Crouch(0.08f).Fans2(0.14f, 0.8f, 116f, 0.08f, 0.78f, 66f))
                .Key(emerge, Crouch(0f).Fans2(0.2f, 0.9f, 100f, -0.06f, 0.96f, 160f), Ease.OutQuad)
                .Key(cut - 1, Coil(0.04f), Ease.InOutQuad)
                .Key(cut + 3, Lunge(1.2f).Fans2(0.22f, 0.96f, 40f, 0.72f, 1.04f, -10f), Ease.OutExpo)
                .Key(cut + 8, Lunge(1.2f).Fans2(0.22f, 0.94f, 36f, 0.6f, 0.96f, -30f))
                .Key(cut + 28, Ready(), Ease.InOutQuad)
                .Cue(4, VeilCue)
                .Step(w, f => VanishHere(f))
                .Vanish(w, emerge - 1).Invuln(w - 4, emerge + 2).NoPush(w, emerge)
                .Step(emerge, f => SmokeExit(f, g))
                .Hit(cut, cut + 5, Far, Dmg(10), HitLevel.Mid, new Vector2(2.0f, 0.4f), stun: 24, hitstop: 7, shake: 0.14f, heavy: true, radius: HeavyR)
                .Cue(cut, CutHeavyCue)
                .Fx(cut, cut + 7, FxKind.TrailBlade)
                .Sword().Fixed();
        }

        /// <summary>Blink by tier: the wind-up (it marks the first destination), one hop per blink (each marks the next), and the closing fan1.</summary>
        static MoveDef BlinkChain(int tier)
        {
            int w = F(0.32), gap = F(0.24), inv = F(0.12);
            int n = tier + 1;
            // 18 frames of recovery after the cut (it had 12: after one to three invulnerable warps nothing was left to punish; 2026-12-21)
            var cut = Keep(new MoveDef(BlinkId + ".cut", "Blink Cut", 24)
                .Key(3, Coil(0.02f).Fans2(0.34f, 1.0f, 24f, -0.04f, 1.12f, 150f), Ease.OutQuad)
                .Key(6, Lunge(0.9f).Fans2(0.22f, 0.98f, 44f, 0.68f, 1.06f, -6f), Ease.OutExpo)
                .Key(9, Lunge(0.9f).Fans2(0.22f, 0.98f, 40f, 0.54f, 0.98f, -24f))
                .Key(14, Lunge(0.6f).Fans2(0.22f, 0.98f, 36f, 0.5f, 0.96f, -28f))
                .Key(24, Ready(), Ease.InOutQuad)
                .Move(2, 6, 1.4f)
                .Hit(3, 6, Far, Dmg(5), HitLevel.Mid, new Vector2(1.0f, 0f), stun: 18, hitstop: 5, shake: 0.08f, radius: LightR)
                .Cue(3, CutCue, sound: false).Fx(3, 9, FxKind.TrailBlade)
                .Sword().Fixed());
            MoveDef next = cut;
            for (int k = n - 1; k >= 0; k--)
            {
                int hop = k;
                bool last = k == n - 1;
                var h = Keep(new MoveDef(BlinkId + ".hop", "Blink", gap)
                    .Key(3, Crouch(0.02f).Fans2(0.26f, 0.9f, 60f, 0.1f, 0.96f, 140f), Ease.OutQuad)
                    .Key(gap, Coil(0.02f), Ease.InOutQuad)
                    .Step(0, f => BlinkHop(f, hop))
                    .Invuln(0, inv - 1).NoPush(0, 2)
                    .Sword());
                if (!last) h.Step(Mathf.Max(1, gap - 10), f => MarkBlink(f, hop + 1, BlinkSide(hop + 1)));
                h.Then(next);
                next = h;
            }
            return new MoveDef(BlinkId, "Blink", w)
                .Key(w - 2, Crouch(0.04f).Fans2(0.2f, 0.84f, 100f, 0.1f, 0.86f, 120f), Ease.OutQuad)
                .Step(Mathf.Max(1, w - 10), f => MarkBlink(f, 0, BlinkSide(0)))
                .Cue(2, GemCue)
                .Then(next)
                .Sword();
        }

        /// <summary>Blink k lands on the far side of Kage (k even) or back on her own side (k odd).</summary>
        static bool BlinkSide(int k) => k % 2 == 0;

        static MoveDef PoisonPetals(int tier)
        {
            int w = F(0.36), second = w + F(0.3);
            bool two = tier >= 1;
            int end = (two ? second : w) + 26;
            var m = new MoveDef(PoisonKunaiId, "Poison Petals", end)
                .Key(w - 2, Coil(0.04f).Fans2(0.2f, 1.04f, 60f, -0.1f, 1.16f, 160f), Ease.InOutQuad)
                .Key(w + 3, Lunge(0.6f).Fans2(0.2f, 1.0f, 56f, 0.62f, 1.14f, 12f), Ease.OutExpo)
                .Key(w + 10, Lunge(0.5f).Fans2(0.24f, 1.0f, 50f, 0.5f, 1.04f, 0f))
                .Cue(6, GemCue).Step(w, f => PetalVolley(f, false))
                .Fx(w - 1, w + 5, FxKind.TrailBlade)
                .Sword();
            if (two)
                m.Key(second - 2, Coil(0.02f).Fans2(0.1f, 1.1f, 140f, 0.4f, 1.0f, 20f), Ease.InOutQuad)
                 .Key(second + 3, Lunge(0.6f).Fans2(0.66f, 1.1f, 10f, 0.3f, 1.0f, 40f), Ease.OutExpo)
                 .Step(second, f => PetalVolley(f, true))
                 .Fx(second - 1, second + 5, FxKind.TrailBladeN);
            return m.Key(end, Ready(), Ease.InOutQuad);
        }

        // ============================================================================================== PHASE II
        static void BuildPhaseII()
        {
            // FALSE OPENING: she drops one fan and leaves a pale petal husk (1 HP, up to 1.8 s); gone and untouchable, she comes back 120 px behind Kage
            // when it is struck or times out, and opens the fan in a diagonal knockdown after the exit glint max(.2, .32 × factor). W .40, 15.
            for (int t = 0; t < 3; t++) FalseOpening[t] = Keep(FalseOpeningMove(t));

            // PETAL STORM: both fans conduct two (II) or three (III) vertical petal columns; closing 120 px floor rings warn .75 s, strike 1.4 s every
            // .25 s, 300 px high; III leaves green mist. W .55, 3 a tick.
            for (int t = 0; t < 3; t++) PetalStorm[t] = Keep(PetalStormMove(t));

            // PETAL RAIN: a .32 s leap, a controlled .34 s hang, five petal darts .12 s into the hang across .9 rad (a downward fan); 1.2 s poison.
            // W .40, 4 each.
            int w = F(0.40), leap = F(0.32), hang = F(0.34);
            int hangAt = w + leap, rain = hangAt + F(0.12);
            KunaiFan = Keep(new MoveDef(KunaiFanId, "Petal Rain", hangAt + hang + 26)
                .Key(w - 2, Crouch(0.1f).Fans2(0.2f, 0.8f, 100f, 0.1f, 0.82f, 120f), Ease.InOutQuad)
                .Key(w + 8, Tuck().Fans2(0.2f, 1.3f, 110f, -0.1f, 1.36f, 150f), Ease.OutQuad)
                .Key(hangAt, Spread(Tuck(), 0.12f), Ease.OutQuad)
                .Key(rain + 4, Body(0f, -0.02f, 8f, 14f, 8f, 0.2f, -0.14f, 0.36f).Fans2(0.5f, 0.84f, -40f, 0.46f, 0.8f, -56f), Ease.OutExpo)
                .Key(hangAt + hang, Tuck().Fans2(0.4f, 0.9f, -20f, 0.36f, 0.86f, -30f))
                .Key(hangAt + hang + 26, Ready(), Ease.InOutQuad)
                .Move(w, w, 0.8f, 7.4f, setY: true).Move(w + 1, hangAt, 0.8f)
                .Hang(hangAt, hangAt + hang)
                .Step(rain, f => PetalRain(f))
                .Cue(6, GemCue).Cue(w, LeapCue)
                .Sword());

            // FALLING PETAL: a .44 s leap, a .38 s hang with Kage's x locked as it starts, then the folded fans dive under a controlled fall; the landing
            // opens both fans outward: a pink shock ring 150 px each side, 220 px high, knockdown; dust and petals. W .42, 16.
            w = F(0.42);
            int lift = F(0.44), hold = F(0.38), dive = w + lift + hold;
            AerialDiveLand = Keep(new MoveDef(AerialDiveId + ".land", "Falling Petal", 34)
                .Key(3, Body(0f, -0.36f, 0f, -16f, 12f, 0.42f, -0.4f).Fans2(0.74f, 0.66f, -16f, -0.62f, 0.68f, 196f), Ease.OutExpo)
                .Key(12, Body(0f, -0.3f, 0f, -12f, 10f, 0.4f, -0.38f).Fans2(0.7f, 0.7f, -10f, -0.58f, 0.72f, 190f))
                .Key(34, Ready(), Ease.InOutQuad)
                .Step(0, f => DiveLanding(f))
                .Sword());
            var diveMove = new MoveDef(AerialDiveId, "Falling Petal", dive + 60)
                .Key(w - 2, Crouch(0.12f).Fans2(0.2f, 0.8f, 100f, 0.1f, 0.82f, 120f), Ease.InOutQuad)
                .Key(w + 10, Tuck().Fans2(0.1f, 1.4f, 100f, 0.0f, 1.44f, 80f), Ease.OutQuad)
                .Key(dive, Tuck().Fans2(0.06f, 1.5f, 92f, 0.02f, 1.54f, 88f))
                .Key(dive + 6, Body(0.04f, 0.02f, -14f, -26f, 16f, 0.16f, -0.1f, 0.32f).Fans2(0.24f, 0.66f, -86f, 0.2f, 0.7f, -94f), Ease.OutExpo)
                .Key(dive + 60, Body(0.04f, 0.02f, -14f, -26f, 16f, 0.16f, -0.1f, 0.32f).Fans2(0.24f, 0.66f, -86f, 0.2f, 0.7f, -94f))
                .Move(w, w, 0.6f, 8.4f, setY: true).Move(w + 1, w + lift, 0.6f)
                .Hang(w + lift, dive - 1)
                .Step(w + lift, f => LockDive(f))
                .Cue(6, GemCue).Cue(w, LeapCue).Cue(dive, DiveCue)
                .Then(AerialDiveLand)
                .Sword();
            for (int k = dive; k < dive + 60; k++) diveMove.Step(k, f => DiveStep(f));
            AerialDive = Keep(diveMove);

            // WITHERED BLOOM: three dark flower seals flicked 110 px apart (±20 jitter); armed after .5 s, they last 7 s and go off when Kage steps within
            // 44 px: a rising guardable thorn hit 160 px high, 2.4 s poison and a mist pool. One set at a time. W .40, 4.
            w = F(0.40);
            PoisonTrap = Keep(new MoveDef(PoisonTrapId, "Withered Bloom", w + 30)
                .Key(w - 2, Coil(0.06f).Fans2(0.12f, 1.0f, 140f, -0.12f, 1.1f, 168f), Ease.InOutQuad)
                .Key(w + 4, Body(0.06f, -0.22f, -8f, -24f, 14f, 0.36f, -0.3f).Fans2(0.66f, 0.7f, -30f, 0.6f, 0.66f, -42f), Ease.OutExpo)
                .Key(w + 30, Ready(), Ease.InOutQuad)
                .Step(w, f => LayTraps(f))
                .Cue(6, GemCue).Cue(w, TrapCastCue)
                .Fx(w - 1, w + 5, FxKind.TrailBlade).Fx(w - 1, w + 5, FxKind.TrailBladeN)
                .Sword());

            // PETAL BURST: an armoured cross-fan bloom releases eight (II) or ten (III) blade petals on independent sweeping passes; the fans conduct the volley and
            // the recall; the home burst is a layered floral ring. III adds the lotus bind and its convergence. W .60.
            for (int t = 0; t < 3; t++) PetalBurst[t] = Keep(PetalBurstMove(t));
        }

        static MoveDef FalseOpeningMove(int tier)
        {
            int w = F(0.40), life = F(1.8), g = Glint(tier, 0.2f, 0.32f);
            var exit = Keep(new MoveDef(FalseOpeningId + ".exit", "False Opening", g + 34)
                .Key(2, Crouch(0f).Fans2(0.18f, 0.9f, 100f, 0.12f, 1.5f, 120f), Ease.OutQuad)
                .Key(g - 1, Body(-0.02f, -0.06f, 6f, 8f, -6f, 0.28f, -0.28f).Fans2(0.2f, 1.0f, 60f, 0.2f, 1.56f, 118f), Ease.InOutQuad)
                .Key(g + 4, Lunge(1.1f).Fans2(0.2f, 0.96f, 50f, 0.66f, 0.6f, -56f), Ease.OutExpo)
                .Key(g + 9, Lunge(1.1f).Fans2(0.2f, 0.96f, 46f, 0.56f, 0.5f, -70f))
                .Key(g + 34, Ready(), Ease.InOutQuad)
                .Step(0, f => FalseOpeningReturn(f))
                .Invuln(0, 2)
                .Hit(g, g + 5, Far, Dmg(15), HitLevel.Overhead, new Vector2(2.2f, -0.6f), stun: 28, hitstop: 9, shake: 0.22f, knockdown: true, heavy: true,
                    radius: HeavyR)
                .Cue(0, GlintCue).Cue(g, CutHeavyCue)
                .Fx(g, g + 7, FxKind.TrailBlade)
                .Sword().Fixed());
            var m = new MoveDef(FalseOpeningId, "False Opening", w + life)
                // the opening: her guard falls, one fan dropped low, her weight back (an invitation)
                .Key(12, Body(-0.04f, -0.06f, 8f, 14f, -8f, 0.24f, -0.26f).Fans2(0.34f, 0.5f, -96f, 0.2f, 1.0f, 40f), Ease.InOutQuad)
                .Key(w, Body(-0.04f, -0.06f, 8f, 16f, -10f, 0.24f, -0.26f).Fans2(0.34f, 0.46f, -100f, 0.18f, 1.02f, 44f))
                .Step(w, f => SpawnDecoy(f, life))
                .Vanish(w + 1, w + life).Invuln(w, w + life).NoPush(w, w + life)
                .Then(exit)
                .Sword();
            // the hold: every frame asks whether the husk was struck; if so she returns at once
            for (int k = w + 2; k < w + life; k++) m.Step(k, f => { if (DecoyBroken(f)) f.StartMove(exit); });
            return m;
        }

        static MoveDef PetalStormMove(int tier)
        {
            int w = F(0.55);
            int count = tier >= 2 ? 3 : 2;
            bool mist = tier >= 2;
            return new MoveDef(PetalStormId, "Petal Storm", w + 40)
                .Key(14, Body(0f, -0.1f, 0f, 4f, -6f, 0.28f, -0.28f).Fans2(0.4f, 1.5f, 100f, -0.3f, 1.44f, 120f), Ease.InOutQuad)
                .Key(w - 2, Body(0f, -0.14f, 0f, 8f, -10f, 0.28f, -0.3f).Fans2(0.26f, 1.66f, 94f, -0.2f, 1.62f, 86f), Ease.InOutQuad)
                .Key(w + 6, Spread(Body(0.02f, -0.2f, -4f, -10f, 8f, 0.34f, -0.32f), -0.16f), Ease.OutExpo)
                .Key(w + 40, Ready(), Ease.InOutQuad)
                .Step(w, f => LayStorms(f, count, mist))
                .Cue(6, GemCue).Cue(16, ConductCue)
                .Sword();
        }

        static MoveDef PetalBurstMove(int tier)
        {
            int w = F(0.60), bloom = F(0.8), gap = F(0.12), lap = F(2.2), recallAfter = F(2.7), home = F(0.35);
            int n = tier >= 2 ? 10 : 8;
            bool lotus = tier >= 2;
            int first = w + bloom, lastLaunch = first + gap * (n - 1), recall = lastLaunch + recallAfter, burst = recall + home + 1;
            int opening = burst + F(0.3), end = burst + F(1.1);
            var m = new MoveDef(PetalBurstId, "Petal Burst", end)
                .Key(w - 4, Crossed(Coil(0.06f)), Ease.InOutQuad)
                .Key(w + 8, Spread(Body(0f, -0.1f, 0f, -6f, 4f, 0.3f, -0.28f), 0.2f), Ease.OutExpo)
                .Key(first, Spread(Body(0f, -0.1f, 0f, -4f, 2f, 0.3f, -0.28f), 0.06f), Ease.InOutQuad)
                // conducting the scattered blades
                .Key(first + lap / 3, Body(0f, -0.1f, 0f, -2f, 0f, 0.3f, -0.28f).Fans2(0.5f, 1.5f, 120f, -0.4f, 1.0f, 200f), Ease.InOutQuad)
                .Key(first + 2 * lap / 3, Body(0f, -0.1f, 0f, -2f, 0f, 0.3f, -0.28f).Fans2(0.6f, 0.9f, -20f, -0.5f, 1.4f, 140f), Ease.InOutQuad)
                .Key(recall, Spread(Body(0f, -0.12f, 0f, 0f, 0f, 0.3f, -0.28f), 0.12f), Ease.InOutQuad)
                .Key(burst, Crossed(Body(-0.02f, -0.2f, 6f, 10f, -4f, 0.3f, -0.3f)), Ease.OutQuad)
                .Key(burst + 6, Spread(Body(0f, -0.22f, 0f, -6f, 4f, 0.36f, -0.34f), 0.1f), Ease.OutExpo)
                .Key(opening, Spent(), Ease.InOutQuad)
                .Key(end, Ready(), Ease.InOutQuad)
                .Armour(0, burst)
                .Step(w, f => BeginBurst(f, first, gap, recall, home))
                .Step(burst, f => BurstHome(f))
                .Step(opening, f => Opening(f))
                .Cue(4, GemCue).Cue(w, BurstBloomCue)
                .Sword();
            for (int i = 0; i < n; i++)
            {
                int k = i;
                m.Step(first + gap * i, f => LaunchPetal(f, k));
            }
            if (lotus)
            {
                int seal = first + F(0.7 + (n - 1) * 0.12 * 0.5);
                int holdFrames = recall - seal + F(1.2);
                int form = recall - F(0.9);
                m.Step(seal, f => LaunchSeal(f, holdFrames, true)).Cue(seal - 6, SealTellCue);
                m.Step(form, f => FormLotus(f, F(0.95)));
            }
            return m;
        }

        // ============================================================================================== PHASE III
        static void BuildPhaseIII()
        {
            DemonReel = Keep(Reel(false));
            DemonReelFinal = Keep(Reel(true));
            NightParade = Keep(Parade(false));
            NightParadeFinal = Keep(Parade(true));

            // PETAL CROSS: both fans crossed at the chest build an X of two thin light lines; a real 1100 px/s dash for .2 s (190 px reach); the second
            // blow .1 s later knocks down; gb 90 each. The X-shaped slash shows only at the commit. W .72, 9.6 + 14.4.
            int w = F(0.72), dash = F(0.2), second = w + F(0.1);
            PetalCross = Keep(new MoveDef(PetalCrossId, "Petal Cross", w + dash + 40)
                .Key(10, Crossed(Body(-0.04f, -0.16f, 6f, 10f, -4f, 0.28f, -0.3f)), Ease.OutQuad)
                .Key(w - 1, Crossed(Body(-0.06f, -0.22f, 8f, 14f, -6f, 0.28f, -0.32f)))
                .Key(w + 3, Lunge(1.4f).Fans2(0.66f, 0.82f, -36f, 0.7f, 1.3f, 36f), Ease.OutExpo)
                .Key(second + 3, Lunge(1.4f).Fans2(0.7f, 1.3f, 40f, 0.66f, 0.8f, -40f), Ease.OutExpo)
                .Key(w + dash + 10, Lunge(1.2f).Fans2(0.6f, 1.2f, 30f, 0.6f, 0.76f, -50f))
                .Key(w + dash + 40, Ready(), Ease.InOutQuad)
                .Move(w, w + dash, M(1100))
                .NoPush(w, w + dash)
                .Hit(w, w + 4, Fans, Dmg(9.6), HitLevel.Mid, new Vector2(1.2f, 0f), stun: 22, hitstop: 6, shake: 0.14f, radius: HeavyR, postureMul: 2.2f)
                .Hit(second, second + 5, Fans, Dmg(14.4), HitLevel.Mid, new Vector2(3.0f, 1.2f), stun: 30, hitstop: 10, shake: 0.26f, knockdown: true, heavy: true,
                    radius: HeavyR, postureMul: 2.2f)
                .Cue(8, CrossTellCue).Cue(w, CrossSlashCue)
                .Fx(w, w + dash + 4, FxKind.TrailBlade).Fx(w, w + dash + 4, FxKind.TrailBladeN)
                .Sword().Fixed());

            // PHANTOM DASH: three marked warp dashes 170 px past Kage: a .22 s warning, then the dash, a .28 s beat; the path is 210 px high; alternating
            // fan trails and fading black-magenta silhouettes. W .32, 7 a dash.
            w = F(0.32);
            int warn = F(0.22), beat = F(0.28), cycle = warn + beat;
            int end = w + 2 * cycle + warn + 30;
            var pd = new MoveDef(PhantomDashId, "Phantom Dash", end)
                .Key(w - 2, Crouch(0.06f).Fans2(0.22f, 0.86f, 90f, 0.1f, 0.9f, 150f), Ease.InOutQuad)
                .Key(end, Ready(), Ease.InOutQuad)
                .Cue(4, GemCue)
                .Sword();
            for (int k = 0; k < 3; k++)
            {
                int di = k, mark = w + k * cycle, go = mark + warn;
                bool farFan = k % 2 == 0;
                pd.Step(mark, f => MarkDash(f, di))
                  .Step(go, f => PhantomStrike(f, di))
                  .Key(go + 3, farFan ? Lunge(1.3f).Fans2(0.2f, 0.98f, 40f, 0.72f, 1.04f, -10f) : Lunge(1.3f).Fans2(0.72f, 1.0f, -10f, 0.2f, 1.0f, 50f), Ease.OutExpo)
                  .Key(go + warn + beat - 2, Crouch(0.04f).Fans2(0.22f, 0.86f, 90f, 0.1f, 0.9f, 150f), Ease.InOutQuad);
            }
            PhantomDash = Keep(pd);

            // THOUSAND CUTS: six alternating fan rim cuts .09 s apart while advancing, then a heavy dual sweep at W + .66. W .40, 3 × 6 then 12.
            w = F(0.40);
            int step = F(0.09), fin = w + F(0.66);
            var tc = new MoveDef(ThousandCutsId, "Thousand Cuts", fin + 34)
                .Key(w - 2, Coil(0.04f), Ease.InOutQuad)
                .Move(w, w + 6 * step, 1.6f)
                .Cue(4, GemCue)
                .Sword();
            for (int k = 0; k < 6; k++)
            {
                int a = w + k * step;
                bool farFan = k % 2 == 0;
                tc.Key(a + 2, farFan ? Lunge(0.9f).Fans2(0.24f, 1.04f, 90f, 0.68f, 1.0f + 0.04f * k, -8f - 6f * k)
                                     : Lunge(0.9f).Fans2(0.68f, 1.06f - 0.04f * k, 4f + 6f * k, 0.22f, 1.04f, 120f), Ease.OutExpo)
                  .Hit(a, a + 2, farFan ? Far : Near, Dmg(3), HitLevel.Mid, new Vector2(0.5f, 0f), stun: 16, hitstop: 2, shake: 0.04f, radius: LightR)
                  .Cue(a, CutCue, sound: k == 0)
                  .Fx(a, a + 4, farFan ? FxKind.TrailBlade : FxKind.TrailBladeN);
            }
            tc.Key(fin - 2, Crossed(Coil(0.06f)), Ease.InOutQuad)
              .Key(fin + 4, Spread(Lunge(1.2f), -0.2f), Ease.OutExpo)
              .Key(fin + 10, Spread(Lunge(1.1f), -0.24f))
              .Key(fin + 34, Ready(), Ease.InOutQuad)
              .Hit(fin, fin + 6, Fans, Dmg(12), HitLevel.Mid, new Vector2(2.8f, 1.0f), stun: 28, hitstop: 9, shake: 0.22f, knockdown: true, heavy: true, radius: HeavyR)
              .Cue(fin, SweepHeavyCue)
              .Fx(fin, fin + 8, FxKind.TrailBlade).Fx(fin, fin + 8, FxKind.TrailBladeN);
            ThousandCuts = Keep(tc.Fixed());

            // PETAL TORNADO: she gathers the fans low, crosses them and raises the lead fan, then releases a vortex that
            // travels at 260 px/s for up to 3.2 s; .22 s ticks, ±80 px, 440 px high. One at a time. W .60, 3 a tick.
            w = F(0.60);
            PetalTornado = Keep(new MoveDef(PetalTornadoId, "Petal Tornado", w + 30)
                .Key(8, LowGuard(), Ease.OutQuad)
                .Key(18, Crossed(Crouch(-.18f)), Ease.InOutQuad)
                .Key(28, HighGuard(), Ease.InOutQuad)
                .Key(w, Body(0.06f, -0.2f, -8f, -16f, 10f, 0.36f, -0.3f).Fans2(0.7f, 1.1f, 10f, 0.66f, 0.9f, -10f), Ease.OutExpo)
                .Key(w + 30, Ready(), Ease.InOutQuad)
                .Step(w, f => ReleaseTornado(f))
                .Cue(4, GemCue).Cue(w - F(0.4), TornadoSpinCue)
                .Fx(8, w, FxKind.TrailBlade).Fx(8, w, FxKind.TrailBladeN)
                .Sword());

            // MIRROR OF PETALS: the fans cross and split into two full-opacity copies (1 HP, 7 s, 0.6 × her damage) at -190 and +230 px from Kage
            // (his facing; wall fallback); she moves to within ±320 px of him. No cast hit. W .50.
            w = F(0.50);
            MirrorClones = Keep(new MoveDef(MirrorClonesId, "Mirror of Petals", w + 30)
                .Key(w - 4, Crossed(Coil(0.04f)), Ease.InOutQuad)
                .Key(w + 6, Spread(Body(0f, -0.1f, 0f, -4f, 2f, 0.3f, -0.28f), 0.1f), Ease.OutExpo)
                .Key(w + 30, Ready(), Ease.InOutQuad)
                .Step(w, f => SpawnClones(f))
                .Invuln(w - 2, w + 6)
                .Cue(4, GemCue).Cue(w, CloneSplitCue)
                .Sword());

            // LOTUS PRISON: the fans crossed overhead and a red glint; a visible petal seal at 1800 px/s, 900 px reach, unguardable but jumpable. On
            // contact (ground only) the petals restrain Kage 2.4 s, then converge for 36, knockdown. Full Rage breaks it. W .60, 4 + 36.
            w = F(0.60);
            LotusBind = Keep(new MoveDef(LotusBindId, "Lotus Prison", w + 34)
                .Key(w - 6, CrossedHigh(Body(-0.02f, -0.06f, 4f, 10f, -10f, 0.26f, -0.26f)), Ease.InOutQuad)
                .Key(w + 4, Lunge(0.8f).Fans2(0.6f, 1.2f, 10f, 0.58f, 1.0f, -12f), Ease.OutExpo)
                .Key(w + 34, Ready(), Ease.InOutQuad)
                .Step(w, f => LaunchSeal(f, BindFrames, false))
                .Cue(w - F(0.3), SealTellCue)
                .Sword());
        }

        // A high feint, an advancing backhand and a low scissor. In Requiem she steals another beat
        // under the guard before the overhead. Even a clean low hit leaves time to stand and guard.
        static MoveDef Reel(bool requiem)
        {
            int end = requiem ? 63 : 50;
            var m = new MoveDef(DemonReelId, "Demon Reel", end + 32)
                .Key(9, CrossedHigh(Coil()), Ease.OutQuad)
                .Key(16, Coil(.04f), Ease.InOutQuad)
                .Key(21, Lunge().Fans2(.21f, 1.22f, 105f, .71f, 1.02f, -12f), Ease.OutExpo)
                .Key(26, LowGuard())
                .Key(32, Crouch(-.1f).Fans2(.7f, .43f, -18f, .21f, 1.12f, 128f), Ease.OutExpo)
                .Move(14, 22, 3.8f).Move(27, 33, 2.1f)
                .Hit(18, 22, Far, Dmg(4), HitLevel.Mid, new Vector2(.52f, 0), stun: 11, hitstop: 3, shake: .07f, radius: HeavyR)
                .Hit(29, 33, Near, Dmg(5), HitLevel.Low, new Vector2(.54f, 0), stun: 11, hitstop: 3, shake: .08f, radius: HeavyR)
                .Cue(3, GemCue).Cue(18, CutCue).Cue(29, ArcLowCue)
                .Fx(18, 24, FxKind.TrailBlade).Fx(29, 35, FxKind.TrailBladeN);
            if (requiem)
                m.Key(38, Coil(.1f)).Key(43, Lunge().Fans2(.22f, .82f, 48f, .68f, .93f, 18f), Ease.OutExpo)
                 .Move(38, 43, 2.4f)
                 .Hit(40, 44, Far, Dmg(4), HitLevel.Mid, new Vector2(.55f, 0), stun: 10, hitstop: 3, shake: .08f, radius: HeavyR)
                 .Cue(40, RiseCue).Fx(40, 46, FxKind.TrailBlade);

            return m.Key(end - 5, CrossedHigh(Ready()), Ease.InOutQuad)
                .Key(end + 3, Lunge(1.22f).Fans2(.66f, .92f, -42f, .7f, 1.02f, -37f), Ease.OutExpo)
                .Key(end + 10, Crouch(-.08f).Fans2(.56f, .51f, -64f, .44f, .58f, -120f))
                .Key(end + 32, Ready(), Ease.InOutQuad).Move(end - 3, end + 4, 3.2f)
                .Hit(end, end + 5, Fans, Dmg(11), HitLevel.Overhead, new Vector2(2.8f, -.8f),
                     stun: 24, hitstop: 8, shake: .22f, heavy: true, knockdown: true, radius: HeavyR)
                .Cue(end - 12, GemNearCue).Cue(end, FallCutCue)
                .Fx(end, end + 8, FxKind.TrailBlade).Fx(end, end + 8, FxKind.TrailBladeN)
                .Sword().Fixed();
        }

        // A marked pass behind, a rapid double cut, then a marked return. Requiem adds a third
        // change of sides. Each hop commits to the old mark even if Kage moves away.
        static MoveDef Parade(bool requiem)
        {
            int finish = requiem ? 89 : 62;
            var m = new MoveDef(NightParadeId, "Night Parade", finish + 30)
                .Key(10, Crossed(Coil()), Ease.OutQuad)
                .Key(22, Crouch(.05f).Fans2(.2f, .86f, 94f, .08f, .88f, 142f))
                .Key(29, Lunge().Fans2(.28f, 1.18f, 88f, .69f, 1.04f, -9f), Ease.OutExpo)
                .Key(38, Lunge().Fans2(.68f, 1.08f, 16f, .18f, .81f, 76f), Ease.OutExpo)
                .Step(5, f => MarkBlink(f, 0, true)).Step(23, f => BlinkHop(f, 0))
                .Step(41, f => MarkCrossover(f, 1)).Step(59, f => BlinkHop(f, 1))
                .Move(24, 29, 2.7f).Move(33, 38, 2.2f)
                .Hit(26, 30, Far, Dmg(4), HitLevel.Mid, new Vector2(.42f, 0), stun: 12, hitstop: 3, shake: .06f, radius: HeavyR)
                .Hit(35, 39, Near, Dmg(4), HitLevel.Mid, new Vector2(.74f, 0), stun: 12, hitstop: 3, shake: .08f, radius: HeavyR)
                .Cue(3, GemCue).Cue(26, CutCue).Cue(35, RiseCue)
                .Fx(26, 31, FxKind.TrailBlade).Fx(35, 41, FxKind.TrailBladeN);
            if (requiem)
                m.Key(56, HighGuard()).Key(65, Lunge().Fans2(.69f, .61f, -38f, .1f, 1.18f, 140f), Ease.OutExpo)
                 .Move(60, 65, 3f)
                 .Hit(62, 66, Near, Dmg(5), HitLevel.Low, new Vector2(.85f, 0f), stun: 12, hitstop: 4, shake: .1f, radius: HeavyR)
                 .Cue(62, ArcLowCue).Fx(62, 68, FxKind.TrailBladeN)
                 .Step(68, f => MarkCrossover(f, 2)).Step(86, f => BlinkHop(f, 2));

            return m.Key(finish - 6, Crossed(Coil(.07f)), Ease.InOutQuad)
                .Key(finish + 3, Lunge(1.3f).Fans2(.69f, 1.36f, 36f, .67f, .81f, -34f), Ease.OutExpo)
                .Key(finish + 10, Spread(Lunge(), .16f)).Key(finish + 30, Ready(), Ease.InOutQuad)
                .Move(finish - 2, finish + 5, 3.6f)
                .Hit(finish, finish + 5, Fans, Dmg(10), HitLevel.Mid, new Vector2(2.5f, 1.7f),
                     stun: 24, hitstop: 8, shake: .21f, heavy: true, knockdown: true, radius: HeavyR)
                .Cue(finish, CrossCutCue).Fx(finish, finish + 8, FxKind.TrailBlade).Fx(finish, finish + 8, FxKind.TrailBladeN)
                .Sword().Fixed();
        }

        // ============================================================================================== STYLE MOVES
        static void BuildStyle()
        {
            // UTSUSEMI: a low crouch, fans folded close; a .16 s invulnerable pass behind Kage to 95 px past him, then one opening slash after the glint
            // max(.16, .22 × factor). Tell .30, or .02 as an evade. A wall behind him: she retreats without the cut. 8.
            UtsusemiRetreat = Keep(new MoveDef(UtsusemiId + ".retreat", "Utsusemi", 22)
                .Key(4, Crouch(0.02f).Fans2(0.16f, 0.86f, 110f, 0.1f, 0.82f, 70f), Ease.OutQuad)
                .Key(22, Ready(), Ease.InOutQuad)
                .Move(0, 12, -3.2f)
                .Sword());
            for (int t = 0; t < 3; t++)
            {
                Utsusemi[t] = Keep(UtsusemiMove(UtsusemiId, t, F(0.30)));
                UtsusemiEvade[t] = Keep(UtsusemiMove(UtsusemiEvadeId, t, 1));
                Kawarimi[t] = Keep(KawarimiMove(t));
            }

            // ASHIBARI: one fan folds as she lowers into a .15 s grounded-only unguardable leg sweep; the other opens in a rising cut .2 s later to 330 px
            // high. A low thin floor streak, then upward petals. Tell .34, 4 then 9.
            int w = F(0.34), sweep = F(0.15) - 1, rise = w + F(0.2);
            Ashibari = Keep(new MoveDef(AshibariId, "Ashibari", rise + 30)
                .Key(w - 2, Crouch(0.04f).Fans2(0.2f, 0.84f, 100f, 0.1f, 0.86f, 120f), Ease.InOutQuad)
                .Key(w + 3, Body(0.08f, -0.52f, -6f, -30f, 16f, 0.56f, -0.36f, 0.13f).Fans2(0.66f, 0.2f, -6f, 0.0f, 0.9f, 110f), Ease.OutExpo)
                .Key(w + sweep, Body(0.08f, -0.5f, -6f, -30f, 16f, 0.56f, -0.36f, 0.13f).Fans2(0.6f, 0.22f, -14f, 0.0f, 0.9f, 110f))
                // the far fan drops low and forward for the rise, so the rising cut passes up through him (it is under way inside its window)
                .Key(rise, Body(0.08f, -0.36f, -6f, -20f, 12f, 0.5f, -0.32f).Fans2(0.36f, 0.4f, -20f, 0.42f, 0.62f, -32f), Ease.InOutQuad)
                .Key(rise + 3, Body(0.06f, -0.02f, -4f, 6f, -8f, 0.34f, -0.22f).Fans2(0.3f, 0.9f, -20f, 0.46f, 1.6f, 92f), Ease.OutExpo)
                .Key(rise + 8, Body(0.06f, -0.02f, -4f, 6f, -8f, 0.34f, -0.22f).Fans2(0.3f, 0.9f, -20f, 0.4f, 1.66f, 104f))
                .Key(rise + 30, Ready(), Ease.InOutQuad)
                .Move(w - 2, w + 3, 2.2f)
                .Hit(w, w + sweep, Near, Dmg(4), HitLevel.Low, new Vector2(0.4f, 0.6f), stun: 22, hitstop: 4, shake: 0.06f, radius: HeavyR)
                .Unguardable()
                .Hit(rise, rise + 5, Far, Dmg(9), HitLevel.Mid, new Vector2(0.8f, 5.0f), stun: 24, hitstop: 6, shake: 0.12f, launch: true, radius: HeavyR)
                .Cue(4, GemCue).Cue(w, SweepLowCue).Cue(rise, RiseCue)
                .Fx(w, w + sweep + 2, FxKind.TrailBladeN).Fx(rise, rise + 7, FxKind.TrailBlade)
                .Sword().Fixed());

            // SKY PETALS: a skip back and two upward petal darts at Kage's projected air position, ±.07 rad, 1 s poison. Tell .16, 4 each; the gem
            // glints as the skip starts (it had no cue: the darts came out of nothing; 2026-12-21).
            w = F(0.16);
            SkyPetals = Keep(new MoveDef(SkyPetalsId, "Sky Petals", w + 30)
                .Cue(1, GemCue)
                .Key(w - 1, Coil(0.04f).Fans2(0.1f, 0.9f, 140f, 0.2f, 0.9f, 60f), Ease.OutQuad)
                .Key(w + 4, Body(-0.04f, -0.06f, 6f, 16f, -14f, 0.2f, -0.3f).Fans2(0.5f, 1.4f, 60f, 0.54f, 1.46f, 68f), Ease.OutExpo)
                .Key(w + 30, Ready(), Ease.InOutQuad)
                .Move(0, w + 6, -2.2f)
                .Step(w, f => SkyDarts(f))
                .Fx(w - 1, w + 4, FxKind.TrailBlade).Fx(w - 1, w + 4, FxKind.TrailBladeN)
                .Sword());

            // RISING BLOOM: a grounded knee dip, then the rising dual-fan scoop (fan3_up's two windows); startup at most .10 s. 5.5 a window.
            RisingBloom = Keep(Scoop(RisingBloomId, "Rising Bloom", F(0.10)));
            // the spec's anti-air critical: either scoop crits a Kage in the air, no roll (HitWindow.criticalAirborne was never set: 2026-12-21)
            foreach (var hw in RisingBloom.hits) hw.criticalAirborne = true;
        }

        static MoveDef UtsusemiMove(string id, int tier, int tell)
        {
            // The phase I evade skims past the follow-up launcher. She still shows the full
            // exit glint, then loses protection before the cut and through its recovery.
            int pass = F(0.16), g = Glint(tier, 0.16f, 0.22f), cut = tell + pass + g;
            int slipEnd = tell + pass + (id == UtsusemiEvadeId && tier == 0 ? 7 : 0);
            var m = new MoveDef(id, "Utsusemi", cut + 26)
                .Key(Mathf.Max(1, tell), Crouch(0.06f).Fans2(0.16f, 0.86f, 110f, 0.1f, 0.82f, 70f), Ease.OutQuad)
                .Key(tell + pass, Crouch(0.02f).Fans2(0.2f, 0.9f, 100f, -0.06f, 0.96f, 160f))
                .Key(cut - 1, Coil(0.02f), Ease.InOutQuad)
                .Key(cut + 3, Lunge(1f).Fans2(0.22f, 0.96f, 40f, 0.7f, 1.04f, -8f), Ease.OutExpo)
                .Key(cut + 8, Lunge(1f).Fans2(0.22f, 0.94f, 36f, 0.58f, 0.96f, -28f))
                .Key(cut + 26, Ready(), Ease.InOutQuad)
                .Step(tell, f => UtsusemiPass(f, pass))
                .Invuln(tell, slipEnd).NoPush(tell, tell + pass)
                .Hit(cut, cut + 4, Far, Dmg(8), HitLevel.Mid, new Vector2(1.6f, 0.2f), stun: 22, hitstop: 6, shake: 0.1f, radius: LightR)
                .Cue(tell + pass, GlintCue).Cue(cut, CutCue)
                .Fx(cut, cut + 6, FxKind.TrailBlade)
                .Sword().Fixed();
            for (int k = tell + 1; k < tell + pass; k++) m.Step(k, f => UtsusemiGlide(f));
            m.Step(tell + pass, f => UtsusemiArrive(f));
            return m;
        }

        static MoveDef KawarimiMove(int tier)
        {
            int gone = F(0.30), g = Glint(tier, 0.16f, 0.26f), cut = gone + g;
            return new MoveDef(KawarimiId, "Kawarimi", cut + 30)
                .Key(gone, Crouch(0f).Fans2(0.18f, 0.9f, 100f, 0.12f, 1.5f, 120f))
                .Key(cut - 1, Body(-0.02f, -0.06f, 6f, 8f, -6f, 0.28f, -0.28f).Fans2(0.2f, 1.0f, 60f, 0.2f, 1.56f, 118f), Ease.InOutQuad)
                .Key(cut + 4, Lunge(1.1f).Fans2(0.2f, 0.96f, 50f, 0.66f, 0.6f, -56f), Ease.OutExpo)
                .Key(cut + 9, Lunge(1.1f).Fans2(0.2f, 0.96f, 46f, 0.56f, 0.5f, -70f))
                .Key(cut + 30, Ready(), Ease.InOutQuad)
                .Step(0, f => KawarimiHusk(f))
                .Vanish(0, gone - 1).Invuln(0, gone + 2).NoPush(0, gone)
                .Step(gone, f => KawarimiReturn(f))
                .Hit(cut, cut + 5, Far, Dmg(11), HitLevel.Overhead, new Vector2(2.0f, -0.6f), stun: 26, hitstop: 8, shake: 0.18f, knockdown: true, heavy: true,
                    radius: HeavyR)
                .Cue(gone, GlintCue).Cue(cut, CutHeavyCue)
                .Fx(cut, cut + 7, FxKind.TrailBlade)
                .Sword().Fixed();
        }

        // ============================================================================================== PHASE SHIFTS
        /// <summary>A phase shift's frames (1.1 s), its invulnerability (1.2 s) and the push (700 px/s within 300 px, .3 s hit-stun).</summary>
        public static readonly int ShiftFrames = F(1.1), ShiftInvuln = F(1.2);

        static void BuildShifts()
        {
            // II: a vertical sakura pillar, then two expanding fan-shaped waves
            ShiftII = Keep(new MoveDef(ShiftIIId, "The Crimson Petal", ShiftFrames)
                .Key(8, Crossed(Coil(0.04f)), Ease.OutQuad)
                .Key(34, Spread(Body(0f, -0.06f, 0f, -4f, -6f, 0.28f, -0.28f), 0.3f), Ease.InOutQuad)
                .Key(44, Spread(Body(0.02f, -0.2f, -4f, -10f, 8f, 0.34f, -0.32f), -0.1f), Ease.OutExpo)
                .Key(ShiftFrames, Ready(), Ease.InOutQuad)
                .Invuln(0, ShiftInvuln).NoPush(0, ShiftFrames)
                .Step(0, f => ShiftBegin(f))
                .Step(40, f => ShiftPushNow(f))
                .Cue(2, ShiftPillarCue)
                .Sword());
            // III: a dark spider-lily halo and a 1.6 s spiral vortex with crimson blade tips
            ShiftIII = Keep(new MoveDef(ShiftIIIId, "The Demon of Petals", ShiftFrames)
                .Key(6, CrossedHigh(Body(0f, -0.04f, 0f, 6f, -12f, 0.26f, -0.26f)), Ease.OutQuad)
                .Key(42, Spread(Body(0f, -0.1f, 0f, -2f, -4f, 0.3f, -0.28f), 0.36f), Ease.InOutQuad)
                .Key(48, Spread(Body(0.02f, -0.22f, -4f, -10f, 8f, 0.34f, -0.32f), -0.12f), Ease.OutExpo)
                .Key(ShiftFrames, Ready(), Ease.InOutQuad)
                .Invuln(0, ShiftInvuln).NoPush(0, ShiftFrames)
                .Step(0, f => ShiftBegin(f))
                .Step(44, f => ShiftPushNow(f))
                .Cue(2, ShiftHaloCue)
                .Sword());
        }

        // ============================================================================================== THE REQUIEM
        /// <summary>The Requiem's beats in frames: the tell W, the three blink cuts' beats, the leap, the storm field and the end of the storms.</summary>
        public static readonly int RequiemTell = F(0.80), RequiemBeat = F(0.5), RequiemLeap = F(0.80) + F(1.6);
        public static readonly int RequiemStorms = F(0.80) + F(1.6) + F(1.05);
        // Blood Sun gathers for 18 frames before the first active storm column.
        public static int RequiemSun => RequiemStorms + RequiemStorm.telegraphFrames - 18;
        public static readonly int RequiemStormsEnd = F(0.80) + F(1.6) + F(1.05) + F(0.85) + F(1.6);
        public static readonly int BloodSunEnd = RequiemStormsEnd + F(1.4);
        public static MoveDef BloodSunRitual;

        static void BuildRequiem()
        {
            int w = RequiemTell, leap = RequiemLeap, hang = leap + F(0.4), rain = leap + F(0.5), storms = RequiemStorms, done = RequiemStormsEnd;
            var m = new MoveDef(RequiemId, "Blood Sun", BloodSunEnd)
                // 1. the tell: the arena dims, the name, the fans crossed in the ritual pose, the spider-lily mandala behind her
                .Key(10, CrossedHigh(Body(0f, -0.06f, 0f, 6f, -12f, 0.26f, -0.26f)), Ease.OutQuad)
                .Key(w - 4, Crossed(Coil(0.06f)), Ease.InOutQuad)
                .Armour(0, done).Invuln(0, w)
                .Step(0, f => RequiemBegin(f))
                .Cue(0, RequiemTellCue)
                .Sword();
            // 2. Each half-second beat has a mark, a light cut and a heavy return with the opposite fan.
            for (int k = 0; k < 3; k++)
            {
                int beat = k, start = w + k * RequiemBeat, cut = start + F(0.3);
                bool farFan = k % 2 == 0;
                m.Step(start, f => MarkBlink(f, beat, beat != 1))
                 .Step(cut - 2, f => BlinkHop(f, beat))
                 .Step(cut, RequiemMirror)
                 .Key(cut - 2, Crouch(0.04f).Fans2(0.22f, 0.86f, 90f, 0.1f, 0.9f, 150f), Ease.OutQuad)
                 .Key(cut + 3, farFan ? Lunge(1.2f).Fans2(0.2f, 0.98f, 40f, 0.72f, 1.02f, -10f) : Lunge(1.2f).Fans2(0.72f, 1.0f, -12f, 0.2f, 1.0f, 50f), Ease.OutExpo)
                 .Key(cut + 9, farFan ? Lunge().Fans2(.71f, 1.12f, 22f, .19f, .78f, 65f) : Lunge().Fans2(.19f, .78f, 65f, .71f, 1.12f, 22f), Ease.OutExpo)
                 .Key(start + RequiemBeat - 1, Coil(0.04f), Ease.InOutQuad)
                 .Hit(cut, cut + 4, farFan ? Far : Near, Dmg(4), HitLevel.Mid, new Vector2(.48f, 0f), stun: 11, hitstop: 3, shake: .06f, radius: HeavyR)
                 .Hit(cut + 7, cut + 10, farFan ? Near : Far, Dmg(5), HitLevel.Mid, new Vector2(1.6f, .2f), stun: 18, hitstop: 5, shake: .14f, heavy: true, radius: HeavyR)
                 .Cue(cut, CutCue).Cue(cut + 7, CutHeavyCue)
                 .Fx(cut, cut + 5, farFan ? FxKind.TrailBlade : FxKind.TrailBladeN)
                 .Fx(cut + 7, cut + 11, farFan ? FxKind.TrailBladeN : FxKind.TrailBlade);
            }
            // 3. the aerial rain: a leap, a hang .4 s in (timed out explicitly), eight darts at .5 s, .16 rad apart, 1.4 s poison; a real landing
            m.Key(leap - 2, Crouch(0.12f).Fans2(0.2f, 0.8f, 100f, 0.1f, 0.82f, 120f), Ease.InOutQuad)
             .Key(hang, Spread(Tuck(), 0.14f), Ease.OutQuad)
             .Key(rain + 4, Body(0f, -0.02f, 8f, 14f, 8f, 0.2f, -0.14f, 0.36f).Fans2(0.5f, 0.84f, -40f, 0.46f, 0.8f, -56f), Ease.OutExpo)
             .Key(hang + F(0.4), Tuck().Fans2(0.4f, 0.9f, -20f, 0.36f, 0.86f, -30f))
             .Move(leap, leap, 0f, 7.6f, setY: true)
             .Hang(hang, hang + F(0.4))
             .Step(rain, f => RequiemRain(f))
             .Cue(leap, LeapCue);
            // 4. the storm field with its pale safe opening; she conducts it from the floor
            int ignition = storms + RequiemStorm.telegraphFrames;
            m.Key(storms + 10, Spread(Body(0f, -0.16f, 0f, 6f, -10f, 0.3f, -0.3f), 0.3f), Ease.InOutQuad)
             .Key(RequiemSun, CrossedHigh(Coil(.08f)), Ease.InOutQuad)
             .Key(ignition, Spread(Ready(), .42f), Ease.InExpo)
             .Key(done - 6, Spread(Body(0f, -0.2f, 0f, 8f, -12f, 0.3f, -0.32f), 0.36f), Ease.InOutQuad)
             .Step(storms, RequiemField)
             .Step(RequiemSun, f => Play(BloodSunCue, new Vector2(f.Pos.x, Ground(f) + 2.94f), f));
            // 5. the recovery: armour gone, the OPENING, fans lowered, knees flexed, shoulders dropped for 1.4 s
            m.Key(done + 8, Spent(), Ease.OutQuad)
             .Key(BloodSunEnd - 8, Spent(), Ease.InOutQuad)
             .Key(BloodSunEnd, Ready(), Ease.InOutQuad)
             .Step(done, f => Opening(f))
             .Step(BloodSunEnd - 1, f => RequiemDone(f));
            BloodSunRitual = Keep(m.Fixed());
        }
    }
}
