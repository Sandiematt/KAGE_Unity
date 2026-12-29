using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Kuroe's abilities (SAN-103 + Bōjutsu calligraphy ink &amp; Raikon's training, ADR-0008):
    /// <list type="bullet">
    /// <item><b>Censure</b> (<c>censure</c>, slot 1): the JS counter stance ("a brief, weaker Redline Counter whose punish can be blocked"),
    /// answered by an Ichimonji cut.</item>
    /// <item><b>Ichimonji · Nidan</b> (<c>kuroe.sumiNidan</c>): Bōjutsu <i>kesa-uchi</i> downward brush cut into a <i>gyaku-kesa</i> rising
    /// ink slash. In Phase 2 ("Redacted"), the second cut leaves a delayed floor line (Raikon's Kesa-Giri lesson).</item>
    /// <item><b>Sumi Barai</b> (<c>kuroe.sumiBarai</c>): Bōjutsu low ankle sweep that chains on contact into
    /// a <i>Shōmen-uchi</i> overhead brush smash (echoing Raikon's Low Sweep → Rising Cut).</item>
    /// <item><b>Bokuseki Wave</b> (<c>kuroe.bokuseki</c>): a horizontal Bleach/Court-Squad calligraphy cut that launches an ink wave.</item>
    /// <item><b>Thunder Redaction</b> (<c>kuroe.thunderRedaction</c>, Phase 2): taught by Raikon — Kuroe lifts the ink brush skyward to lay a
    /// tracking Censor Seal under Kage that locks and then strikes.</item>
    /// <item>Quill Reversal checks close approaches. Margin Stroke reaches farther with a single level thrust.</item>
    /// <item>Redacted adds Crossed Seal's bolt and wave, and Ink Undertow's two inward floor strikes.</item>
    /// </list>
    /// Every blow and cast is timed and measured from its drawing (SAN-183, docs/foe-move-sets.md): the ink leaves the brush on the frame the
    /// picture lets it go. Her cues only sound; her hazards and projectile show plain shapes (SAN-173).
    /// </summary>
    public static class KuroeAbilities
    {
        public const string CensureId = "censure";
        public const string SumiNidanId = "kuroe.sumiNidan";
        public const string SumiBaraiId = "kuroe.sumiBarai";
        public const string BokusekiWaveId = "kuroe.bokuseki";
        public const string ThunderRedactionId = "kuroe.thunderRedaction";
        public const string InkWaveProjectileId = "kuroe.inkWave";

        public const string QuillReversalId = "kuroe.quillReversal", CrossedSealId = "kuroe.crossedSeal";
        static MoveDef QuillReversalMove, CrossedSealMove;
        public const string MarginStrokeId = "kuroe.marginStroke", InkUndertowId = "kuroe.inkUndertow";
        static MoveDef MarginStrokeMove, InkUndertowMove;
        /// <summary>Her shove (<see cref="PushAway"/>): the staff upright in both hands, into a Kage who has come inside the brush.</summary>
        public const string HaftShoveId = "kuroe.haftShove";
        static MoveDef HaftShoveMove;

        public static readonly string[] ExtraIds = { SumiNidanId, SumiBaraiId, BokusekiWaveId, ThunderRedactionId, QuillReversalId, CrossedSealId, MarginStrokeId, InkUndertowId, HaftShoveId,
            CloseQuarters.StampSeal, CloseQuarters.ShortStrokes, CloseQuarters.HookAndShove, CloseQuarters.StrikeOut, CloseQuarters.FinalNotice, CloseQuarters.TurnedPage, CloseQuarters.RedLine };

        // ---- effect cues (ADR-0007) ----
        public const string SealGlintCue = "VFX_Kage_KuroeSealGlint";
        public const string InkArcDownCue = "VFX_Kage_KuroeInkArcDown";
        public const string InkArcUpCue = "VFX_Kage_KuroeInkArcUp";
        public const string InkPunishCue = "VFX_Kage_KuroeInkPunish";
        public const string InkSweepCue = "VFX_Kage_KuroeInkSweep";
        public const string InkSlamCue = "VFX_Kage_KuroeInkSlam";
        public const string InkSoakCue = "VFX_Kage_KuroeInkSoak";
        public const string InkWaveFlightCue = "VFX_Kage_KuroeInkWave";
        public const string InkWaveHitCue = "VFX_Kage_KuroeInkBurst";
        public const string InkLineMarkCue = "VFX_Kage_KuroeInkLineMark";
        public const string InkLineStrikeCue = "VFX_Kage_KuroeInkLineStrike";
        public const string RedactionMarkCue = "VFX_Kage_KuroeRedactionMark";
        public const string RedactionBoltCue = "VFX_Kage_KuroeRedactionBolt";

        public static readonly string[] CueIds =
        {
            SealGlintCue, InkArcDownCue, InkArcUpCue, InkPunishCue, InkSweepCue, InkSlamCue, InkSoakCue,
            InkWaveFlightCue, InkWaveHitCue, InkLineMarkCue, InkLineStrikeCue, RedactionMarkCue, RedactionBoltCue,
        };

        const int CounterAnswerDamage = 12;
        // Her clip has two drawings before the staff stands, six of her holding it and two after, and shows each for as long. So the raise and the
        // drop are a third of the JS stance each.
        const int RaiseFrames = 14;
        const int DropFrames = 14;

        public static MoveDef SumiNidanMove, SumiNidanStormMove, SumiBaraiMove, ShomenDropMove, BokusekiMove, ThunderRedactionMove;
        public static HazardDef InkSparkLine, RedactionSeal;
        public static ProjectileDef InkWave;

        static int PhaseOf(Fighter f) => f?.Phases != null ? f.Phases.Index : 0;

        /// <summary>Registers Kuroe's abilities in the <see cref="AbilityCatalog"/>. Idempotent.</summary>
        public static void Register()
        {
            RegisterCues();
            BuildMoves();

            AbilityCatalog.Register(Def(CensureId, Censure(JsTables.BossAbility(CensureId))));
            // Passed over, these leave her to a step back or her guard, and against a Kage who strikes she took too much of both (2026-12-29)
            var nidan = Reg(SumiNidanId, SumiNidanMove, 5.5f, 0.85f, 2.35f, 0.6f);
            nidan.move.variantFor = f => PhaseOf(f) >= 1 ? SumiNidanStormMove : null;
            Reg(SumiBaraiId, SumiBaraiMove, 6.5f, 0.7f, 2.05f, 0.55f);
            Reg(BokusekiWaveId, BokusekiMove, 6.5f, 2.25f, 6.6f, 0.5f);
            // The casts only "Redacted" has come up more often than the strokes she had before
            Reg(ThunderRedactionId, ThunderRedactionMove, 8.0f, 1.7f, 7.8f, 0.5f).weight = 1.6f;
            Reg(QuillReversalId, QuillReversalMove, 5.8f, 0.45f, 1.65f, 0.6f);
            Reg(CrossedSealId, CrossedSealMove, 8.6f, 1.9f, 5.2f, 0.42f).weight = 1.6f;
            Reg(MarginStrokeId, MarginStrokeMove, 6.0f, 1.2f, 2.35f, 0.55f);
            Reg(InkUndertowId, InkUndertowMove, 9.0f, 1.6f, 4.8f, 0.42f).weight = 1.6f;
            PushAway.Reg(HaftShoveId, HaftShoveMove, 1.2f);
            CloseQuarters.RegisterKuroe();
            Patterns();
        }

        /// <summary>
        /// Kuroe's strings (sub-boss I, <see cref="SubBossTier.Kuroe"/>: the rarest chains and the longest beat between links, so every link is
        /// a readable tell). The ink sweep drives Kage back into the wave's range; the wave is followed in with the two-cut or, in Phase 2, sealed
        /// where he stands; the Nidan's rising cut opens him for the Redaction.
        /// </summary>
        static void Patterns()
        {
            var t = SubBossTier.Kuroe;
            t.Chain(SumiBaraiId, BokusekiWaveId, SumiNidanId);
            t.Chain(BokusekiWaveId, ThunderRedactionId, SumiNidanId);
            t.Chain(SumiNidanId, QuillReversalId, CloseQuarters.HookAndShove, ThunderRedactionId, SumiBaraiId);
            t.Chain(QuillReversalId, CloseQuarters.HookAndShove, MarginStrokeId, BokusekiWaveId, SumiNidanId);
            t.Chain(MarginStrokeId, CloseQuarters.HookAndShove, BokusekiWaveId, SumiBaraiId);
            t.Chain(InkUndertowId, CrossedSealId, QuillReversalId);
            t.Chain(ThunderRedactionId, CrossedSealId, BokusekiWaveId);
            t.Chain(CrossedSealId, QuillReversalId, SumiBaraiId);
        }

        static Pose P() => new Pose();
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        static Pose GuardBody() => P().Hip(-0.05f, -0.12f, -2f).Chest(4f).Head(-6f).Feet(0.22f, -0.3f);
        static Pose Lunge(float hx = 0.12f, float hy = -0.14f) => P().Hip(hx, hy, -12f).Chest(-22f).Head(12f).Feet(0.42f, -0.28f);

        static void BuildMoves()
        {
            if (SumiNidanMove != null) return;

            InkSparkLine = new HazardDef
            {
                id = "kuroe.sumiNidan.inkLine",
                telegraphFrames = 22,
                strikeFrames = 5,
                size = new Vector2(2.2f, 0.55f),
                hit = new HitWindow { dmg = Dmg(5), level = HitLevel.Mid, kb = new Vector2(1.6f, 2.8f), stun = 22, hitstop = 6, shake = 0.18f },
                telegraphCue = InkLineMarkCue,
                strikeCue = InkLineStrikeCue,
            };

            RedactionSeal = new HazardDef
            {
                id = "kuroe.thunderRedaction.seal",
                telegraphFrames = 34,
                followFrames = 12,
                strikeFrames = 4,
                size = new Vector2(1.15f, 3.8f),
                hit = new HitWindow { dmg = Dmg(8), level = HitLevel.Mid, kb = new Vector2(2.0f, 3.6f), stun = 24, hitstop = 9, shake = 0.32f, knockdown = true, heavy = true },
                telegraphCue = RedactionMarkCue,
                strikeCue = RedactionBoltCue,
            };

            InkWave = new ProjectileDef
            {
                id = InkWaveProjectileId,
                speed = 6.2f,
                radius = 0.28f,
                lifeFrames = 78,
                maxHits = 1,
                hit = new HitWindow { dmg = Dmg(6), level = HitLevel.Mid, kb = new Vector2(2.4f, 0.6f), stun = 20, hitstop = 6, shake = 0.18f },
                flightCue = InkWaveFlightCue,
                hitCue = InkWaveHitCue,
                endCue = InkWaveHitCue,
                bodyMesh = ProjectileDef.PlainBody(0.28f, KuroePalette.InkDeep, KuroePalette.Gold),
            };

            SumiNidanMove = BuildSumiNidan(false);
            SumiNidanStormMove = BuildSumiNidan(true);

            // Coiled at the hip with a glint, far longer than the Long Line of her normal moves, then the same deep thrust.
            MarginStrokeMove = new MoveDef(MarginStrokeId, "Margin Stroke", 58)
                .Key(8, Hold(GuardBody().Chest(8f), -0.24f, 0.94f, 3f), Ease.OutQuad)
                .Key(20, Hold(GuardBody().Chest(8f), -0.28f, 0.94f, 3f))
                .Key(23, KuroeMoves.Lunge(0.64f, 0.95f, 3f), Ease.OutExpo)
                .Key(28, KuroeMoves.Lunge(0.66f, 0.94f, 2f))
                .Key(36, KuroeMoves.Lunge(0.62f, 0.94f, 2f))
                .Key(58, Stance(), Ease.InOutQuad)
                .Travel(18, 23, 0.56f).Travel(36, 50, -0.46f)
                .Hit(22, 26, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Mid, new Vector2(3.2f, 0.4f),
                    stun: 20, hitstop: 7, radius: 0.10f)
                .Vector(StrikeVector.Thrust)
                .Cue(6, InkSoakCue).Cue(13, SealGlintCue).Cue(23, InkPunishCue)
                .Fx(21, 27, FxKind.TrailBlade).Impulse(23, new Vector2(2.6f, 0f)).Sword();

            // The staff stands before her for a beat, then both hands and her step put it into his chest. The brush never touches him.
            HaftShoveMove = PushAway.Blow(new MoveDef(HaftShoveId, "Haft Shove", 44)
                .Key(5, Hold(GuardBody(), 0.24f, 1.02f, 84f), Ease.OutQuad)
                .Key(9, Hold(GuardBody().Chest(8f), 0.10f, 1.02f, 102f), Ease.OutQuad)
                .Key(14, Hold(GuardBody().Chest(9f), 0.08f, 1.04f, 103f))
                .Key(16, Hold(P().Hip(0.12f, -0.18f, -10f).Chest(-20f).Head(11f).Feet(0.46f, -0.32f), 0.66f, 0.98f, 83f), Ease.OutExpo)
                .Key(20, Hold(P().Hip(0.13f, -0.19f, -10f).Chest(-21f).Head(11f).Feet(0.46f, -0.32f), 0.70f, 0.94f, 81f))
                .Key(26, Hold(P().Hip(0.10f, -0.17f, -8f).Chest(-16f).Head(9f).Feet(0.44f, -0.32f), 0.58f, 0.94f, 76f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(11, 17, 0.24f).Travel(27, 40, -0.42f)
                .Cue(4, SealGlintCue).Cue(16, InkSweepCue)
                .Impulse(16, new Vector2(2.2f, 0.4f)), 16, 19, new[] { HitPoint.Hilt, HitPoint.Fist }, 4).Sword();

            // Draw the outer line first, then rake the ink back toward her feet. Neither mark tracks.
            InkUndertowMove = new MoveDef(InkUndertowId, "Ink Undertow", 86)
                .Key(8, Hold(GuardBody(), 0.1f, 1.74f, 108f), Ease.OutQuad)
                .Key(13, Hold(Lunge(0.12f, -0.34f), 0.52f, 0.62f, -14f), Ease.InCubic)
                .Key(30, Hold(Lunge(0.12f, -0.34f), 0.50f, 0.62f, -14f))
                .Key(37, Hold(GuardBody(), -0.02f, 1.18f, -32f), Ease.OutExpo)
                .Key(53, Hold(GuardBody(), 0.18f, 1.10f, 24f), Ease.InOutQuad)
                .Key(86, Stance(), Ease.InOutQuad)
                .Travel(3, 12, 0.30f).Travel(28, 37, -0.28f)
                .Hazard(14, InkSparkLine, 3.9f).HazardAlso(37, InkSparkLine, 1.7f)
                .Cue(5, InkSoakCue).Cue(14, InkArcDownCue).Cue(37, InkSweepCue)
                .Fx(11, 16, FxKind.TrailBlade).Fx(31, 38, FxKind.TrailBlade)
                .Impulse(37, new Vector2(-2f, 0.6f)).Sword();

            // A thrust checks the approach, the staff wheels over her head, and a low stroke takes the legs of whoever stood up to it.
            QuillReversalMove = new MoveDef(QuillReversalId, "Quill Reversal", 60)
                .Key(7, Hold(GuardBody(), -0.18f, 0.96f, 4f), Ease.OutQuad)
                .Key(14, Hold(GuardBody(), -0.20f, 0.96f, 4f))
                .Key(17, KuroeMoves.Lunge(0.46f, 0.98f, 4f), Ease.OutExpo)
                .Key(21, KuroeMoves.Lunge(0.46f, 0.98f, 4f))
                .Key(27, Hold(GuardBody(), 0.04f, 1.60f, 104f), Ease.InOutQuad)
                .Key(31, Hold(GuardBody().Hip(-0.02f, -0.24f, 4f), -0.10f, 1.40f, 160f))
                .Key(34, Hold(P().Hip(0.10f, -0.36f, -8f).Chest(-32f).Head(18f).Feet(0.42f, -0.32f), 0.58f, 0.62f, -18f), Ease.OutExpo)
                .Key(42, Hold(P().Hip(0.08f, -0.34f, -8f).Chest(-28f).Head(16f).Feet(0.40f, -0.32f), 0.40f, 0.70f, -18f))
                .Key(60, Stance(), Ease.InOutQuad)
                .Travel(12, 17, 0.47f).Travel(42, 54, -0.30f)
                .Hit(16, 19, new[] { HitPoint.Blade }, Dmg(4), HitLevel.Mid, new Vector2(0.8f, 0f), radius: 0.10f)
                .Vector(StrikeVector.Thrust)
                .Hit(33, 37, new[] { HitPoint.Blade }, Dmg(5), HitLevel.Low, new Vector2(2.1f, 0.3f), radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Cue(7, SealGlintCue).Cue(17, InkArcUpCue).Cue(25, InkSoakCue).Cue(34, InkSweepCue)
                .Fx(15, 20, FxKind.TrailBlade).Fx(32, 38, FxKind.TrailBlade).Impulse(34, new Vector2(-1.6f, -0.6f)).Sword();

            // Like Thunder Redaction, the seal follows for 12 frames before locking. The wave covers the escape route.
            CrossedSealMove = new MoveDef(CrossedSealId, "Crossed Seal", 82)
                .Key(10, Hold(GuardBody(), 0.18f, 1.70f, 85f))
                .Key(18, Hold(Lunge(0.12f, -0.34f), 0.42f, 0.66f, -18f), Ease.InCubic)
                .Key(26, Hold(Lunge(0.12f, -0.34f), 0.42f, 0.66f, -18f))
                .Key(40, Hold(GuardBody(), -0.18f, 1.40f, 142f), Ease.InOutQuad)
                .Key(48, KuroeMoves.Lunge(0.30f, 1.10f, 10f), Ease.OutExpo)
                .Key(58, KuroeMoves.Lunge(0.30f, 1.10f, 8f))
                .Key(82, Stance(), Ease.InOutQuad)
                .HazardOnTarget(18, RedactionSeal)
                .Throw(49, InkWave, new Vector2(1.7f, 1.25f))
                .Cue(7, SealGlintCue).Cue(40, InkSoakCue).Cue(49, InkArcUpCue)
                .Fx(47, 53, FxKind.TrailBlade).Impulse(49, new Vector2(2.2f, 0.4f)).Sword();

            // Sumi Barai → Shōmen Drop: Bōjutsu low brush sweep that chains on contact into an overhead calligraphy smash
            ShomenDropMove = new MoveDef("kuroe.shomenDrop", "Shōmen Ink Smash", 46)
                .Key(8, KuroeMoves.Raised(), Ease.OutQuad)
                .Key(14, KuroeMoves.Raised())
                .Key(17, KuroeMoves.Smashed(), Ease.InCubic)
                .Key(18, KuroeMoves.Smashed())
                .Key(20, KuroeMoves.Pressed(), Ease.InCubic)
                .Key(28, KuroeMoves.Pressed())
                .Key(46, Stance(), Ease.InOutQuad)
                .Travel(8, 17, 0.43f).Travel(28, 40, -0.40f)
                .Hit(16, 20, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Overhead, new Vector2(2.8f, 2.2f), stun: 24, hitstop: 8, shake: 0.28f, knockdown: true, heavy: true, radius: 0.12f)
                .Vector(StrikeVector.HighOverhead)
                .Cue(4, SealGlintCue).Cue(17, InkSlamCue)
                .Fx(15, 21, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust)
                .Impulse(17, new Vector2(2.4f, -2.0f))
                .Sword();

            // A turn on the leading foot, then the brush goes round at the ankles
            SumiBaraiMove = new MoveDef(SumiBaraiId, "Sumi Barai", 50)
                .Key(8, Hold(P().Hip(-0.04f, -0.20f, 6f).Chest(-6f).Head(6f).Feet(0.28f, -0.32f), -0.16f, 1.16f, -166f), Ease.OutQuad)
                .Key(18, Hold(P().Hip(-0.04f, -0.24f, 6f).Chest(-10f).Head(8f).Feet(0.28f, -0.32f), -0.18f, 1.10f, -166f))
                .Key(21, Hold(P().Hip(0.10f, -0.38f, -8f).Chest(-34f).Head(19f).Feet(0.42f, -0.32f), 0.53f, 0.69f, -17f), Ease.OutExpo)
                .Key(27, Hold(P().Hip(0.10f, -0.38f, -8f).Chest(-32f).Head(18f).Feet(0.42f, -0.32f), 0.44f, 0.72f, -16f))
                .Key(50, Stance(), Ease.InOutQuad)
                .Travel(6, 19, 0.27f).Travel(30, 44, -0.30f)
                .Hit(20, 24, new[] { HitPoint.Blade }, Dmg(5), HitLevel.Low, new Vector2(1.1f, 0f), stun: 22, hitstop: 6, shake: 0.16f, radius: 0.13f)
                .Vector(StrikeVector.Low)
                .Cue(8, SealGlintCue).Cue(21, InkSweepCue)
                .Fx(19, 25, FxKind.TrailBlade)
                .Impulse(21, new Vector2(2.0f, -0.6f))
                .Sword();
            SumiBaraiMove.onContact = ShomenDropMove;

            // Bokuseki Wave: one full turn with the staff level, and the ink leaves the brush as it comes round
            BokusekiMove = new MoveDef(BokusekiWaveId, "Bokuseki Wave", 64)
                .Key(8, Hold(P().Hip(-0.06f, -0.16f, 8f).Chest(8f).Head(-4f).Feet(0.30f, -0.34f), -0.26f, 1.06f, 178f), Ease.OutQuad)
                .Key(22, Hold(P().Hip(-0.06f, -0.17f, 8f).Chest(8f).Head(-4f).Feet(0.30f, -0.34f), -0.28f, 1.06f, 180f))
                .Key(25, Hold(Lunge(), 0.30f, 1.02f, 4f), Ease.OutExpo)
                .Key(30, Hold(Lunge(), 0.32f, 1.0f, 0f))
                .Key(42, Hold(GuardBody(), -0.10f, 1.04f, 100f), Ease.OutQuad)
                .Key(64, Stance(), Ease.InOutQuad)
                .Travel(6, 24, 0.30f).Travel(36, 58, -0.36f)
                .Hit(24, 28, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Mid, new Vector2(2.6f, 0.8f), stun: 22, hitstop: 7, shake: 0.22f, radius: 0.12f)
                .Vector(StrikeVector.Mid)
                .Throw(26, InkWave, new Vector2(1.9f, 1.2f))
                .Cue(6, InkSoakCue).Cue(12, InkSoakCue, sound: false).Cue(17, SealGlintCue).Cue(26, InkArcDownCue)
                .Fx(22, 29, FxKind.TrailBlade)
                .Impulse(26, new Vector2(2.6f, 0.5f))
                .Sword();

            // Thunder Redaction (Phase 2): the seal opens under Kage once the brush is up, and Raikon's lightning comes down into it with the brush
            ThunderRedactionMove = new MoveDef(ThunderRedactionId, "Thunder Redaction", 78)
                .Key(10, Hold(P().Hip(-0.02f, -0.04f, 4f).Chest(12f).Head(-14f).Feet(0.26f, -0.3f), 0.02f, 1.78f, 96f), Ease.OutQuad)
                .Key(40, Hold(P().Hip(-0.02f, -0.04f, 6f).Chest(14f).Head(-16f).Feet(0.26f, -0.3f), 0.0f, 1.80f, 94f))
                .Key(45, Hold(Lunge(0.1f, -0.36f), 0.30f, 0.62f, -16f), Ease.InCubic)
                .Key(58, Hold(Lunge(0.1f, -0.36f), 0.30f, 0.62f, -17f))
                .Key(78, Stance(), Ease.InOutQuad)
                .HazardOnTarget(17, RedactionSeal)
                .Cue(4, InkSoakCue).Cue(12, InkSoakCue, sound: false).Cue(32, SealGlintCue).Cue(45, InkSlamCue, sound: false)
                .Impulse(45, new Vector2(2.2f, -2.4f))
                .Sword();
        }

        static MoveDef BuildSumiNidan(bool storm)
        {
            var m = new MoveDef(storm ? "kuroe.sumiNidan.storm" : SumiNidanId, "Ichimonji · Nidan", 62)
                .Key(8, Hold(P().Hip(-0.04f, -0.1f, 6f).Chest(10f).Head(-6f).Feet(0.24f, -0.3f), -0.12f, 1.50f, 132f), Ease.OutQuad)
                .Key(17, Hold(P().Hip(-0.06f, -0.12f, 8f).Chest(12f).Head(-6f).Feet(0.24f, -0.3f), -0.14f, 1.54f, 136f))
                .Key(20, Hold(Lunge(), 0.28f, 0.98f, 2f), Ease.OutExpo)
                .Key(21, Hold(Lunge(), 0.28f, 0.98f, 2f))
                .Key(23, Hold(Lunge(), 0.10f, 0.82f, -24f), Ease.InCubic)
                .Key(28, Hold(Lunge(0.06f), -0.24f, 0.96f, -150f), Ease.OutQuad)
                .Key(33, Hold(Lunge(0.06f), -0.26f, 0.96f, -154f))
                .Key(36, Hold(Lunge(0.14f, -0.12f), 0.05f, 1.04f, 11f), Ease.OutExpo)
                .Key(37, Hold(Lunge(0.14f, -0.12f), 0.05f, 1.04f, 11f))
                .Key(39, Hold(Lunge(0.10f, -0.08f), 0.10f, 1.22f, 62f), Ease.InCubic)
                .Key(46, Hold(Lunge(0.10f, -0.08f), 0.08f, 1.26f, 72f))
                .Key(62, Stance(), Ease.InOutQuad)
                .Travel(6, 19, 0.45f).Travel(28, 35, 0.16f)
                .Hit(19, 23, new[] { HitPoint.Blade }, Dmg(5), HitLevel.Mid, new Vector2(1.4f, 0.3f), stun: 22, hitstop: 6, shake: 0.18f, radius: 0.12f)
                .Vector(StrikeVector.Mid)
                .Hit(35, 39, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Mid, new Vector2(3.0f, 1.4f), stun: 24, hitstop: 8, shake: 0.25f, heavy: true, radius: 0.13f)
                .Vector(StrikeVector.Upward)
                .Cue(7, SealGlintCue).Cue(20, InkArcDownCue).Cue(35, InkArcUpCue)
                .Fx(18, 24, FxKind.TrailBlade).Fx(33, 39, FxKind.TrailBlade)
                .Impulse(20, new Vector2(2.0f, -1.2f)).Impulse(35, new Vector2(1.8f, 2.0f))
                .Sword();
            // the brush throws it off as it comes up, and it bursts a moment later
            if (storm) m.HazardAlso(36, InkSparkLine, 1.9f);
            return m;
        }

        /// <summary>The stance: the brush-staff comes up crosswise, holds for the JS stance, then drops.</summary>
        static MoveDef Censure(JsBossAbility js)
        {
            int hold = Frames(js.Stance);
            int counterTo = RaiseFrames + hold - 1;
            int total = counterTo + 1 + DropFrames;
            var m = new MoveDef("kuroe.censure", "Censure", total)
                .Key(RaiseFrames, Hold(GuardBody(), 0.3f, 1.36f, 118f), Ease.OutQuad)
                .Key(counterTo, Hold(GuardBody().Hip(-0.05f, -0.13f, -2f), 0.3f, 1.35f, 120f))
                .Key(total, Stance(), Ease.InOutQuad)
                .Cue(RaiseFrames, SealGlintCue)
                .Fx(RaiseFrames, RaiseFrames, FxKind.Glint).Sword();
            m.counterFrom = RaiseFrames;
            m.counterTo = counterTo;
            m.counterFrontOnly = true;
            m.counterAnswer = Punish(js);
            return m;
        }

        /// <summary>Frames from the caught blow to her answer. The JS gives 8 (0.14 s), a player needs 10 (boss.json's reactionFloor) at the speed of her second phase.</summary>
        const int AnswerFrames = 11;

        /// <summary>The punish: a beat, then a level Ichimonji cut as she steps in, a knockdown; blockable when the JS says so.</summary>
        static MoveDef Punish(JsBossAbility js)
        {
            int strikes = Mathf.Max(AnswerFrames, Frames(js.Punish)), to = strikes + 4, total = strikes + 35;
            var level = js.Unb == true ? HitLevel.Unblockable : HitLevel.Mid;
            int dmg = Mathf.RoundToInt(CounterAnswerDamage * (float)js.Dmg);
            return new MoveDef("kuroe.censurePunish", "Censure", total)
                .Key(strikes - 5, KuroeMoves.Drawn(), Ease.OutQuad)
                .Key(strikes - 2, KuroeMoves.Drawn())
                .Key(strikes + 1, KuroeMoves.Cut(), Ease.OutExpo)
                .Key(strikes + 2, KuroeMoves.Cut())
                .Key(to, KuroeMoves.CutThrough(), Ease.InCubic)
                .Key(to + 8, KuroeMoves.CutThrough())
                .Key(total, Stance(), Ease.InOutQuad)
                .Travel(strikes - 5, strikes, 0.45f)
                .Hit(strikes, to, new[] { HitPoint.Blade }, dmg, level, new Vector2(2.6f, 3.4f), stun: 26, hitstop: 9, shake: 0.3f,
                    knockdown: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Cue(strikes, InkPunishCue)
                .Fx(strikes - 1, to, FxKind.TrailBlade).Fx(strikes - 4, strikes + 2, FxKind.AfterImage).Fx(strikes - 4, strikes - 4, FxKind.Dust)
                .Impulse(strikes, new Vector2(3.0f, -1.5f))
                .Sword();
        }

        // ---------------------------------------------------------------------------------------------- cues
        // Sound only (SAN-173): the floor line and the seal are hazards and show the plain telegraph and strike.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.RegisterSound(SealGlintCue, "boss_kuroe_tell_seal");
            EffectCues.RegisterSound(InkArcDownCue, "boss_kuroe_brush_down");
            EffectCues.RegisterSound(InkArcUpCue, "boss_kuroe_brush_up");
            EffectCues.RegisterSound(InkPunishCue, "boss_kuroe_ink_cut");
            EffectCues.RegisterSound(InkSweepCue, "boss_kuroe_brush_down");
            EffectCues.RegisterSound(InkSlamCue, "boss_kuroe_ink_slam");
            EffectCues.RegisterSound(InkSoakCue, "boss_kuroe_charge_ink");
            EffectCues.RegisterSound(InkWaveFlightCue, "boss_kuroe_ink_wave");
            EffectCues.RegisterSound(InkWaveHitCue, "boss_kuroe_ink_splat");
            EffectCues.Register(InkLineMarkCue, "boss_kuroe_tell_seal", Hazard.PlayTelegraph);
            EffectCues.Register(InkLineStrikeCue, "boss_kuroe_ink_cut", Hazard.PlayStrike);
            EffectCues.Register(RedactionMarkCue, "boss_kuroe_tell_seal", Hazard.PlayTelegraph);
            EffectCues.Register(RedactionBoltCue, "boss_kuroe_redaction_bolt", Hazard.PlayStrike);
        }
    }
}
