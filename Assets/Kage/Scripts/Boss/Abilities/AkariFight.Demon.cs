using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's third phase, Hannya, the Demon Unbound: bare wrists, a mask, and all over him, while the ten that stand behind her strike by themselves. It teaches two rhythms at once. Seven
    /// moves of her own, and five of the phases before drawn as the demon.
    /// </summary>
    public static partial class AkariFight
    {
        public static MoveDef HannyasPrison, PrisonFlurry, RingNodeBlitz, OrbitCyclone, DemonUpper, IndependentCross, FallingStar, HeartOfTen;

        /// <summary>The cage: how wide it is, how long it stands, and how many of its blows he has to parry to shatter it.</summary>
        public const float CageWidth = 2.6f;
        public const int CageFrames = 180, CageBrokenBy = 2, CageReel = 40;
        /// <summary>
        /// When a ring of the cage strikes inward, counted from the frame it shuts. The first waits for her three quick blows, and the flurry leaves a gap for each: nothing of hers comes within
        /// ten frames of one.
        /// </summary>
        public const int FirstPulse = 47, PulseEvery = 32;

        /// <summary>How wide the falling star bursts, and how high it reaches: a jump clears it.</summary>
        public static readonly Vector2 StarBurst = new(3.0f, 0.75f);
        const float StarHeight = 2.4f;

        /// <summary>Half the Ivory floor of the heart, and how near and how far from him it opens.</summary>
        public const float HeartSafeHalf = 0.9f, HeartSafeNear = 1.6f, HeartSafeFar = 2.4f;

        static void BuildDemon()
        {
            // ---- the cage, and the fight inside it
            PrisonFlurry = Keep(2, new MoveDef(PrisonFlurryId, "Hannya's Prison", 130)
                .Key(9, Drawn(), Ease.OutQuad)
                .Key(14, Into(0.08f, -0.16f, -10f).FrontFist(1.05f, 1.40f), Ease.OutExpo).Key(17, Into(0.08f, -0.16f, -10f).FrontFist(1.02f, 1.40f))
                .Key(24, Into(0.10f, -0.16f, -14f).RearFist(1.08f, 1.38f), Ease.OutExpo).Key(27, Into(0.10f, -0.16f, -14f).RearFist(1.05f, 1.38f))
                .Key(35, Into(0.10f, -0.15f, -10f).FrontFist(1.08f, 1.44f), Ease.OutExpo).Key(40, Into(0.10f, -0.15f, -10f).FrontFist(1.04f, 1.42f))
                .Key(52, Drawn(0.05f), Ease.InOutQuad)
                .Key(63, Into(0.14f, -0.18f, -18f).RearFist(1.16f, 1.34f), Ease.OutExpo).Key(67, Into(0.14f, -0.18f, -18f).RearFist(1.12f, 1.34f))
                .Key(74, OnFrontLeg(0.14f, 0.0f, 26f, 14f).RearHeel(1.10f, 1.54f, 78f), Ease.OutExpo).Key(78, OnFrontLeg(0.16f, 0.0f, 28f, 14f).RearHeel(1.16f, 1.62f, 82f), Ease.OutQuad)
                .Key(88, Sunk(-0.26f, -8f), Ease.OutQuad)
                .Key(97, OnRearLeg(0.08f, 0.02f, 34f, 14f).FrontHeel(0.86f, 2.16f, 100f), Ease.OutQuad)
                .Key(104, OnRearLeg(0.14f, 0.0f, 22f, 6f).FrontHeel(1.10f, 1.70f, 74f), Ease.InCubic).Key(109, OnRearLeg(0.18f, -0.06f, 10f, -4f).FrontHeel(1.20f, 1.00f, 40f), Ease.InCubic)
                .Key(130, Stance(), Ease.InOutQuad)
                .Closes(2, 12).Closes(18, 22).Closes(28, 33).Closes(54, 61).Closes(68, 72).Closes(90, 100)
                .Blow(14, 16, FrontRings, HitLevel.Mid, 3, Weight.Light, StrikeVector.Thrust)
                .Blow(24, 26, RearRings, HitLevel.Mid, 3, Weight.Light, StrikeVector.Thrust)
                .Blow(35, 37, FrontRings, HitLevel.High, 4, Weight.Light, StrikeVector.Mid)
                .Blow(63, 66, RearRings, HitLevel.Mid, 5, Weight.Cut, StrikeVector.Thrust)
                .Blow(74, 78, RearBoot, HitLevel.High, 7, Weight.Cut, StrikeVector.Mid, 0.15f)
                .Blow(104, 109, FrontBoot, HitLevel.Overhead, 11, Weight.Floors, StrikeVector.HighOverhead, 0.16f)
                .Presses(0.7f).Reels(2, 6).Reels(4, 8));
            HannyasPrison = Keep(2, new MoveDef(HannyasPrisonId, "Hannya's Prison", 26)
                .Key(9, Drawn(0.06f), Ease.OutQuad)
                .Key(16, Body(0.08f, -0.22f, -4f, -10f, 6f, -0.36f, 0.42f).Hands(0.68f, 1.18f, 0.62f, 1.10f), Ease.OutExpo).Key(20, Body(0.08f, -0.22f, -4f, -10f, 6f, -0.36f, 0.42f).Hands(0.66f, 1.16f, 0.60f, 1.08f))
                .Key(26, Stance(), Ease.InOutQuad)
                .Step(1, f => Piece(f, AkariRings.PrisonCast, Foe(f) != null ? Foe(f).Pos : At(f, new Vector2(1.5f, 0f)), f.TicksUntil(16) / 60f, new Vector2(CageWidth, 2.4f), Foe(f) != null ? Foe(f).transform : null))
                .Step(16, ShutHimIn)
                .ThenAgainst(PrisonFlurry));

            // three times through him. Where each pass began a ring is left behind, and it strikes when she is gone
            RingNodeBlitz = Keep(2, new MoveDef(RingNodeBlitzId, "Ring-Node Blitz", 96)
                .Key(12, Sunk(-0.26f, -16f), Ease.OutQuad)
                .Key(18, Into(0.12f, -0.20f, -18f).FrontFist(1.05f, 1.30f), Ease.OutExpo).Key(24, Into(0.12f, -0.20f, -18f).FrontFist(1.05f, 1.30f))
                .Key(38, Sunk(-0.26f, -16f), Ease.InOutQuad)
                .Key(44, Into(0.12f, -0.20f, -18f).RearFist(1.05f, 1.25f), Ease.OutExpo).Key(50, Into(0.12f, -0.20f, -18f).RearFist(1.05f, 1.25f))
                .Key(63, Sunk(-0.26f, -12f), Ease.InOutQuad)
                .Key(70, OnRearLeg(0.12f, 0.0f, 22f, 12f).FrontHeel(1.14f, 1.36f, 74f), Ease.OutExpo).Key(76, OnRearLeg(0.14f, 0.0f, 24f, 12f).FrontHeel(1.20f, 1.45f, 78f), Ease.OutQuad)
                .Key(84, Sunk(-0.26f, -10f), Ease.OutQuad)
                .Key(96, Stance(), Ease.InOutQuad)
                .Pass(14, 18, 24, 26).Pass(40, 44, 50, 52).Pass(66, 70, 76, 78).NoPush(14, 78)
                .Blow(18, 24, FrontRings, HitLevel.Mid, 5, Weight.Cut, StrikeVector.Thrust, 0.16f)
                .Blow(44, 50, RearRings, HitLevel.Mid, 5, Weight.Cut, StrikeVector.Thrust, 0.16f)
                .Blow(70, 76, FrontBoot, HitLevel.High, 8, Weight.Heavy, StrikeVector.Mid, 0.18f).Reels(0, 8).Reels(1, 8).Reels(2, 9));

            // off the deck and round, and two rings go round her that leave when the heel is through
            OrbitCyclone = Keep(2, new MoveDef(OrbitCycloneId, "Orbiting Cyclone", 68)
                .Key(10, Sunk(-0.30f, -10f), Ease.OutQuad)
                .Key(18, OnRearLeg(0.10f, 0.02f, 18f, 12f).FrontHeel(1.36f, 1.12f, 70f), Ease.OutExpo).Key(22, OnRearLeg(0.10f, 0.02f, 18f, 12f).FrontHeel(1.30f, 1.10f, 70f))
                .Key(26, OnRearLeg(0.02f, 0.02f, 10f, 20f).LegF(60f, -80f, 10f), Ease.InOutQuad)
                .Key(30, OnRearLeg(0.10f, 0.02f, 18f, 12f).FrontHeel(1.36f, 1.12f, 70f), Ease.OutExpo).Key(34, OnRearLeg(0.10f, 0.02f, 18f, 12f).FrontHeel(1.30f, 1.10f, 70f))
                .Key(38, OnRearLeg(0.02f, 0.02f, 10f, 20f).LegF(60f, -80f, 10f), Ease.InOutQuad)
                .Key(42, OnRearLeg(0.14f, 0.02f, 26f, 14f).FrontHeel(1.32f, 1.36f, 78f), Ease.OutExpo).Key(47, OnRearLeg(0.14f, 0.02f, 28f, 14f).FrontHeel(1.36f, 1.48f, 80f), Ease.OutQuad)
                .Key(55, Sunk(-0.28f, -8f), Ease.OutQuad)
                .Key(68, Stance(), Ease.InOutQuad)
                .Travel(12, 46, 2.20f).Aloft((11, 0f), (17, 0.20f), (47, 0.20f), (54, 0f))       // she is drawn off the deck already: higher, and the last one goes over his face
                .Step(8, f => CircleHer(f, 24, 0f)).Step(8, f => CircleHer(f, 36, 180f)).Step(54, f => Piece(f, AkariRings.Land, f.Pos, 0.3f))
                .Blow(18, 21, FrontBoot, HitLevel.Mid, 4, Weight.Light, StrikeVector.Mid, 0.15f)
                .Blow(30, 33, FrontBoot, HitLevel.Mid, 4, Weight.Light, StrikeVector.Mid, 0.15f)
                .Blow(42, 47, FrontBoot, HitLevel.High, 8, Weight.Heavy, StrikeVector.Mid, 0.16f));

            // backward out of his blow, and up under his chin with a red ring round the fist
            DemonUpper = Keep(2, new MoveDef(DemonUpperId, "Demon Backflip Upper", 52).TrueTime()          // no guard stops it: he has all sixteen frames to see it, however fast the demon is
                .Key(5, Tucked(40f), Ease.OutQuad).Key(10, Sunk(-0.34f, -12f), Ease.OutQuad)
                .Key(16, Into(0.10f, -0.16f, -8f).RearFist(0.80f, 1.20f), Ease.OutExpo).Key(21, Into(0.06f, 0.02f, 6f).RearFist(0.90f, 1.70f), Ease.OutQuad)
                .Key(30, Into(0.04f, 0.0f, 6f).Hands(0.10f, 1.02f, 0.30f, 1.60f), Ease.OutQuad)
                .Key(52, Stance(), Ease.InOutQuad)
                .Travel(1, 9, -0.60f).Travel(10, 16, 0.90f)
                .Invuln(0, 11)
                .Blow(16, 21, RearRings, HitLevel.Unblockable, 10, Weight.Launches, StrikeVector.Upward, Shock(1.2f))
                .Bursts(18, new Vector2(0.90f, 1.60f), 1.2f));

            // a ring on either side of him, and she is there before they are
            IndependentCross = Keep(2, new MoveDef(IndependentCrossId, "Independent Ring Cross", 60)
                .Key(8, Drawn(0.04f), Ease.OutQuad)
                .Key(18, Into(0.12f, -0.18f, -16f).FrontFist(0.80f, 1.36f), Ease.OutExpo).Key(21, Into(0.12f, -0.18f, -16f).FrontFist(0.80f, 1.34f))
                .Key(25, Drawn(0.04f), Ease.OutQuad)
                .Key(30, Into(0.16f, -0.18f, -18f).RearFist(1.12f, 1.32f), Ease.OutExpo).Key(37, Into(0.16f, -0.18f, -18f).RearFist(1.10f, 1.32f))
                .Key(60, Stance(), Ease.InOutQuad)
                .Travel(8, 18, 0.90f).Travel(24, 30, 0.25f)
                .Step(2, f => Gather(f, RingTone.Purple, 10)).Step(10, PlantTheCross)
                .Blow(18, 21, FrontRings, HitLevel.Mid, 5, Weight.Light, StrikeVector.Mid)
                .Blow(30, 34, RearRings, HitLevel.Mid, 7, Weight.Heavy, StrikeVector.Thrust).Reels(1, 8));

            // The rings throw her up and over him. The mark goes with him until 40, and there she comes down, palm first
            FallingStar = Keep(2, new MoveDef(FallingStarId, "Falling Star", 92)
                .Key(12, Sunk(-0.36f, -12f), Ease.OutQuad)
                .Key(22, Tucked(-6f), Ease.OutQuad).Key(44, Tucked(6f))
                .Key(50, Body(0.04f, -0.10f, -40f, -20f, 10f, -0.10f, 0.10f).LegF(-30f, -30f, -20f).LegN(-10f, -60f, -20f).RearFist(0.40f, 0.30f), Ease.InCubic)
                .Key(54, Body(0.02f, -0.46f, -10f, -30f, 16f, -0.36f, 0.34f).RearFist(0.50f, 0.16f), Ease.OutQuad).Key(74, Body(0.02f, -0.46f, -10f, -28f, 16f, -0.36f, 0.34f).RearFist(0.50f, 0.16f))
                .Key(92, Stance(), Ease.InOutQuad)
                .Hang(14, 54).NoPush(14, 56)
                .Step(14, f => Piece(f, AkariRings.StarRise, f.Pos, f.TicksUntil(30) / 60f))
                .Step(24, MarkTheStar)
                .Step(46, f => Piece(f, AkariRings.StarFall, f.Pos, f.TicksUntil(54) / 60f, StarBurst, f.transform))
                .Step(55, f => { Piece(f, AkariRings.Land, f.Pos, 0.4f); FaceHim(f); }));
            for (int k = 14; k <= 54; k++) FallingStar.Step(k, FlyTheStar);

            // All ten between her palms, a core turning one way in a shell turning the other. On 60 it opens, and only the Ivory floor is spared
            Pose holding = Body(0f, -0.24f, 0f, -6f, 8f, -0.40f, 0.40f).Hands(0.34f, 1.22f, 0.28f, 0.92f);
            HeartOfTen = Keep(2, new MoveDef(HeartOfTenId, "Heart of Ten", 140)
                .Key(12, holding, Ease.OutQuad).Key(54, holding.Clone())
                .Key(60, Body(0.14f, -0.26f, -4f, -14f, 8f, -0.44f, 0.50f).Hands(0.74f, 1.16f, 0.68f, 1.06f), Ease.OutExpo).Key(76, Body(0.14f, -0.26f, -4f, -14f, 8f, -0.44f, 0.50f).Hands(0.72f, 1.14f, 0.66f, 1.04f))
                .Key(92, Sunk(-0.34f, -20f), Ease.OutQuad).Key(122, Sunk(-0.34f, -20f))
                .Key(140, Stance(), Ease.InOutQuad)
                .Armour(0, 62)
                .Step(4, f => Piece(f, AkariRings.HeartGather, At(f, new Vector2(0.62f, 1.45f)), f.TicksUntil(60) / 60f, new Vector2(0.9f, 0.9f), f.transform))
                .Step(14, OpenTheHeartsFloor)
                .Step(60, OpenTheHeart));
        }

        /// <summary>
        /// She turns to him and goes as far as she needs to be a step from him. In the cage he can be anywhere, and he may have rolled past her.
        /// </summary>
        static MoveDef Closes(this MoveDef m, int from, int to)
        {
            const float StepAway = 0.98f, Fastest = 9f;
            for (int k = from; k <= to; k++)
                m.Step(k, f =>
                {
                    var foe = Foe(f);
                    if (foe == null || f.rb == null) return;
                    if (f.moveFrame <= from + 1) FaceHim(f);
                    float gap = (foe.Pos.x - f.Pos.x) * f.facing - StepAway;
                    f.rb.linearVelocity = new Vector2(f.facing * Mathf.Clamp(gap / Time.fixedDeltaTime, -1.5f, Fastest), f.rb.linearVelocity.y);
                });
            return m.Move(to + 1, to + 1, 0f);
        }

        /// <summary>How far each pass of the blitz carries her.</summary>
        const float PassLength = 3.4f;

        /// <summary>
        /// One pass: she turns to him, leaves a ring where she stands, is through him while she strikes, and stops. Most of the way is in the blow, so that it finds a Kage who stands close to
        /// her as well as one three metres off.
        /// </summary>
        static MoveDef Pass(this MoveDef m, int from, int strike, int until, int stop)
        {
            const float Leaves = 0.55f, Lands = 0.45f;
            return m.Step(from - 4, FaceForPass).Step(from, LeaveNode)
                .Step(from, f => Piece(f, AkariRings.BlitzPass, f.Pos + Vector2.up * 1.2f, f.TicksUntil(stop) / 60f, new Vector2(PassLength, 1.4f), f.transform))
                .Travel(from, strike - 1, Leaves).Travel(strike, until, PassLength - Leaves - Lands).Travel(until + 1, stop, Lands);
        }

        /// <summary>
        /// To him; or where he stands at a wall and the last pass ended on top of him, out into the room, and back at him with the next one: there is no way through him there.
        /// </summary>
        static void FaceForPass(Fighter f)
        {
            FaceHim(f);
            var foe = Foe(f);
            float room = f.facing > 0f ? f.StageRight - f.Pos.x : f.Pos.x - f.StageLeft;
            if (foe != null && Mathf.Abs(foe.Pos.x - f.Pos.x) < 0.7f && room < PassLength * 0.5f) f.SetFacing(-f.facing, true);
        }
    }
}
