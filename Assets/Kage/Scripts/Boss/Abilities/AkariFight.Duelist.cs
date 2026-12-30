using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's first phase, the Iron-Ring Duelist: fast hands from 1.0 to 2.2 m, no wind-up from the hip, and the rings of her forearms in every blow. It teaches her rhythm, and that red
    /// means move. Ten moves and what a blow into her crossed forearms sets off.
    /// </summary>
    public static partial class AkariFight
    {
        public static MoveDef IronSnap, QuadFlurry, ElbowSky, FlyingKnee, FlyingKneeDemon, AnkleSweep, AnkleSweepDemon, AxeHeel, CrimsonPalm, WeaveSnap, TrappingHands, IronBridge, IronBridgeAnswer;

        static void BuildDuelist()
        {
            IronSnap = Keep(0, new MoveDef(IronSnapId, "Iron Snap", 32)
                .Key(7, Drawn(), Ease.OutQuad)
                .Key(12, Into(0.10f, -0.15f, -14f).RearFist(1.22f, 1.36f), Ease.OutExpo).Key(16, Into(0.10f, -0.15f, -14f).RearFist(1.20f, 1.36f))
                .Key(32, Stance(), Ease.InOutQuad)
                .Travel(5, 12, 0.25f)
                .Blow(12, 14, RearRings, HitLevel.Mid, 5, Weight.Light, StrikeVector.Thrust).Sword());

            QuadFlurry = Keep(0, new MoveDef(QuadFlurryId, "Quad Ring Flurry", 66)
                .Key(8, Drawn(), Ease.OutQuad)
                .Key(13, Into(0.06f, -0.15f, -8f).FrontFist(1.05f, 1.40f), Ease.OutExpo).Key(16, Into(0.06f, -0.15f, -8f).FrontFist(1.02f, 1.40f))
                .Key(23, Into(0.10f, -0.16f, -14f).RearFist(1.08f, 1.38f), Ease.OutExpo).Key(26, Into(0.10f, -0.16f, -14f).RearFist(1.05f, 1.38f))
                .Key(34, Into(0.10f, -0.15f, -10f).FrontFist(1.08f, 1.44f), Ease.OutExpo).Key(38, Into(0.10f, -0.15f, -10f).FrontFist(1.06f, 1.44f))
                .Key(42, Drawn(0.03f), Ease.OutQuad)
                .Key(47, Into(0.14f, -0.18f, -18f).RearFist(1.16f, 1.34f), Ease.OutExpo).Key(53, Into(0.14f, -0.18f, -18f).RearFist(1.14f, 1.34f))
                .Key(66, Stance(), Ease.InOutQuad)
                .Travel(8, 13, 0.22f).Travel(18, 23, 0.18f).Travel(29, 34, 0.15f).Travel(41, 47, 0.25f)
                .Blow(13, 15, FrontRings, HitLevel.Mid, 4, Weight.Light, StrikeVector.Thrust)
                .Blow(23, 25, RearRings, HitLevel.Mid, 4, Weight.Light, StrikeVector.Thrust)
                .Blow(34, 36, FrontRings, HitLevel.High, 5, Weight.Cut, StrikeVector.Mid).Snaps(1.08f, 1.44f)
                .Blow(47, 50, RearRings, HitLevel.Mid, 8, Weight.Heavy, StrikeVector.Thrust).Snaps(1.16f, 1.34f)
                .Presses(0.8f).Sword());

            ElbowSky = Keep(0, new MoveDef(ElbowSkyId, "Elbow to the Sky", 48)
                .Key(8, Drawn(), Ease.OutQuad)
                .Key(13, Into(0.12f, -0.18f, -16f).FrontFist(0.80f, 1.38f), Ease.OutExpo).Key(16, Into(0.12f, -0.18f, -16f).FrontFist(0.80f, 1.36f))
                .Key(21, Sunk(-0.30f, -14f), Ease.OutQuad)
                .Key(25, Into(0.10f, -0.10f, -4f).RearFist(0.84f, 1.22f), Ease.OutExpo).Key(29, Into(0.08f, 0.02f, 6f).RearFist(0.92f, 1.62f), Ease.OutQuad)
                .Key(48, Stance(), Ease.InOutQuad)
                .Travel(5, 13, 0.35f).Travel(19, 25, 0.20f)
                .Blow(13, 15, FrontRings, HitLevel.Mid, 5, Weight.Light, StrikeVector.Mid)
                .Blow(25, 29, RearRings, HitLevel.High, 9, Weight.Launches, StrikeVector.Upward, 0.16f).Sword());

            FlyingKnee = Keep(0, Knees(FlyingKneeId));
            FlyingKneeDemon = Keep(2, Knees(FlyingKneeId + Demons));

            AnkleSweep = Keep(0, Sweeps(AnkleSweepId));
            AnkleSweepDemon = Keep(2, Sweeps(AnkleSweepId + Demons));

            // the boot is over his head from 14, and comes down on it
            AxeHeel = Keep(0, new MoveDef(AxeHeelId, "Axe Heel", 48)
                .Key(8, OnRearLeg(-0.02f, -0.08f, 4f, 4f).LegF(70f, -90f, 0f), Ease.OutQuad)
                .Key(14, OnRearLeg(0.10f, 0.02f, 34f, 14f).FrontHeel(0.86f, 2.20f, 100f), Ease.OutQuad).Key(19, OnRearLeg(0.10f, 0.02f, 34f, 14f).FrontHeel(0.90f, 2.20f, 100f))
                .Key(22, OnRearLeg(0.14f, 0.00f, 26f, 8f).FrontHeel(1.18f, 1.72f, 74f), Ease.InCubic).Key(26, OnRearLeg(0.18f, -0.06f, 12f, -4f).FrontHeel(1.30f, 1.10f, 40f), Ease.InCubic)
                .Key(33, Body(0.10f, -0.20f, -4f, -10f, 8f, -0.26f, 0.44f).Hands(0.30f, 0.96f, -0.10f, 0.80f), Ease.OutQuad)
                .Key(48, Stance(), Ease.InOutQuad)
                .Travel(8, 18, 0.30f)
                .Blow(22, 26, FrontBoot, HitLevel.Overhead, 10, Weight.Floors, StrikeVector.HighOverhead, 0.14f));

            // the open hand, drawn back for all to see. The first thing of hers that no guard stops
            CrimsonPalm = Keep(0, new MoveDef(CrimsonPalmId, "Crimson Palm Blast", 54)
                .Key(9, Drawn(0.06f), Ease.OutQuad).Key(20, Drawn(0.10f))
                .Key(25, Into(0.16f, -0.20f, -18f).RearFist(1.16f, 1.24f), Ease.OutExpo).Key(34, Into(0.16f, -0.20f, -18f).RearFist(1.14f, 1.24f))
                .Key(54, Stance(), Ease.InOutQuad)
                .Travel(16, 25, 0.25f)
                .Blow(25, 30, RearRings, HitLevel.Unblockable, 11, Weight.Throws, StrikeVector.Thrust, Shock(1.3f), 2.4f)
                .Bursts(25, new Vector2(1.16f, 1.24f), 1.3f).Sword());

            // she slips under his blow and is inside it
            WeaveSnap = Keep(0, new MoveDef(WeaveSnapId, "Weave and Snap", 42)
                .Key(4, Body(-0.10f, -0.32f, -6f, -24f, 18f, -0.36f, 0.26f).Hands(0.24f, 0.98f, 0.04f, 0.92f), Ease.OutQuad).Key(9, Body(-0.04f, -0.34f, -10f, -28f, 20f, -0.32f, 0.28f).Hands(0.16f, 0.92f, 0.04f, 0.88f))
                .Key(14, Into(0.14f, -0.16f, -14f).FrontFist(1.06f, 1.38f), Ease.OutExpo).Key(20, Into(0.14f, -0.16f, -14f).FrontFist(1.02f, 1.36f))
                .Key(42, Stance(), Ease.InOutQuad)
                .Travel(2, 8, -0.20f).Travel(9, 14, 0.50f)
                .Invuln(3, 10)
                .Blow(14, 17, FrontRings, HitLevel.Mid, 8, Weight.Heavy, StrikeVector.Mid, 0.15f).Sword());

            // a ringed forearm knocks his guard aside, the other elbow comes in over it, and both palms push
            TrappingHands = Keep(0, new MoveDef(TrappingHandsId, "Trapping Hands", 58)
                .Key(6, Drawn(), Ease.OutQuad)
                .Key(11, Into(0.08f, -0.16f, -10f).RearFist(1.00f, 1.36f), Ease.OutExpo).Key(15, Into(0.08f, -0.16f, -10f).RearFist(0.86f, 1.22f), Ease.OutQuad)
                .Key(21, Into(0.14f, -0.16f, -16f).FrontFist(0.80f, 1.36f), Ease.OutExpo).Key(24, Into(0.14f, -0.16f, -16f).FrontFist(0.80f, 1.34f))
                .Key(28, Drawn(0.06f).Hands(0.16f, 0.98f, 0.10f, 0.94f), Ease.OutQuad)
                .Key(33, Into(0.18f, -0.18f, -16f).RearFist(1.10f, 1.18f).FrontFist(1.12f, 1.22f), Ease.OutExpo).Key(40, Into(0.18f, -0.18f, -16f).RearFist(1.10f, 1.18f).FrontFist(1.12f, 1.22f))
                .Key(58, Stance(), Ease.InOutQuad)
                .Travel(4, 11, 0.30f).Travel(27, 33, 0.25f)
                .Blow(11, 13, RearRings, HitLevel.Mid, 3, Weight.Light, StrikeVector.Mid)
                .Blow(21, 23, FrontRings, HitLevel.Mid, 4, Weight.Light, StrikeVector.Mid)
                .Blow(33, 37, BothRings, HitLevel.Mid, 8, Weight.Throws, StrikeVector.Thrust, 0.15f, 1.4f).Sword());
            for (int k = 14; k <= 19; k++) TrappingHands.Step(k, f => DrawIn(f, 0.25f / 6f));

            // both forearms crossed before her. A blow from the front is stopped on the rings
            Pose crossed = Sunk(-0.18f, -4f).Hands(0.30f, 1.16f, 0.26f, 1.08f);
            IronBridgeAnswer = Keep(0, new MoveDef(IronBridgeAnswerId, "Iron Bridge", 44)
                .Key(3, crossed.Clone(), Ease.OutQuad).Key(9, Drawn(0.04f), Ease.OutQuad)
                .Key(14, Into(0.10f, -0.17f, -14f).FrontFist(0.80f, 1.36f), Ease.OutExpo).Key(17, Into(0.10f, -0.17f, -14f).FrontFist(0.80f, 1.34f))
                .Key(21, Drawn(0.04f), Ease.OutQuad)
                .Key(26, Into(0.16f, -0.18f, -18f).RearFist(1.18f, 1.32f), Ease.OutExpo).Key(32, Into(0.16f, -0.18f, -18f).RearFist(1.16f, 1.32f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(6, 14, 0.48f).Travel(20, 26, 0.20f)            // his blade turned aside carries him back a quarter of a metre: she goes after him
                .Blow(14, 16, FrontRings, HitLevel.Mid, 5, Weight.Light, StrikeVector.Mid)
                .Blow(26, 29, RearRings, HitLevel.Mid, 8, Weight.Heavy, StrikeVector.Thrust).Snaps(1.18f, 1.32f).Sword());
            IronBridge = Keep(0, new MoveDef(IronBridgeId, "Iron Bridge", 50)
                .Key(5, crossed, Ease.OutQuad).Key(28, crossed.Clone())
                .Key(38, Drawn(0.08f), Ease.OutQuad)
                .Key(50, Stance(), Ease.InOutQuad)
                .Step(5, f => Piece(f, AkariRings.BridgeHold, At(f, new Vector2(0.55f, 1.35f)), f.TicksUntil(28) / 60f, follow: f.transform)));
            IronBridge.CatchesFromTheFront(6, 28, IronBridgeAnswer);
        }

        /// <summary>The knee, off the deck, and the straight behind it. In the first phase and the third.</summary>
        static MoveDef Knees(string id) => new MoveDef(id, "Flying Knee Blitz", 52)
            .Key(5, Sunk(-0.28f, -14f), Ease.OutQuad)
            .Key(12, Tucked(-4f), Ease.OutQuad)
            .Key(15, Tucked(4f).RearKnee(0.70f, 1.06f), Ease.OutExpo).Key(19, Tucked(4f).RearKnee(0.78f, 1.10f))
            .Key(23, Drawn(0.08f), Ease.OutQuad)
            .Key(27, Into(0.16f, -0.18f, -18f).RearFist(1.20f, 1.30f), Ease.OutExpo).Key(34, Into(0.16f, -0.18f, -18f).RearFist(1.18f, 1.30f))
            .Key(52, Stance(), Ease.InOutQuad)
            .Travel(5, 18, 1.70f)
            .Aloft((5, 0f), (10, 0.35f), (18, 0.35f), (22, 0f))
            .Step(5, f => Piece(f, AkariRings.Leap, f.Pos, 0.3f))
            .Step(22, f => Piece(f, AkariRings.Land, f.Pos, 0.3f))
            .Blow(15, 19, Knee, HitLevel.Mid, 7, Weight.Cut, StrikeVector.Thrust, 0.16f)
            .Blow(27, 30, RearRings, HitLevel.Mid, 8, Weight.Heavy, StrikeVector.Thrust).Snaps(1.20f, 1.30f).Sword();

        /// <summary>The front heel along the deck, under a standing guard. In the first phase and the third.</summary>
        static MoveDef Sweeps(string id) => new MoveDef(id, "Ankle Sweep", 40)
            .Key(9, OnRearLeg(-0.04f, -0.26f, 8f, -10f).LegF(20f, -60f, 10f), Ease.OutQuad)
            .Key(16, OnRearLeg(0.02f, -0.36f, 16f, -14f).FrontHeel(1.16f, 0.12f, 10f), Ease.OutExpo).Key(20, OnRearLeg(0.02f, -0.36f, 16f, -14f).FrontHeel(1.24f, 0.12f, 8f), Ease.OutQuad)
            .Key(40, Stance(), Ease.InOutQuad)
            .Travel(7, 16, 0.30f)
            .Blow(16, 20, FrontBoot, HitLevel.Low, 6, Weight.Trips, StrikeVector.Low);

        // ---------------------------------------------------------------------------------------------- what more than one of them does
        /// <summary>A shock ring opens round the blow, <paramref name="width"/> metres across.</summary>
        static MoveDef Bursts(this MoveDef m, int frame, Vector2 at, float width) =>
            m.Step(frame, f => Ring(f, RingCue.Burst, RingTone.Crimson, At(f, at), 0.4f, new Vector2(width, width), m.hits[0]));

        /// <summary>From one frame to another a blow from the front is caught, and sets off this.</summary>
        static void CatchesFromTheFront(this MoveDef m, int from, int to, MoveDef answer)
        {
            (m.counterFrom, m.counterTo, m.counterAnswer, m.counterFrontOnly) = (from, to, answer, true);
        }

        /// <summary>
        /// The frames his blade is held on her rings. The world stops for them, and when it goes on he has as many again before he is free: her answer is never out earlier than that, so he can
        /// guard it, or go from it if it is red.
        /// </summary>
        public const int HeldFrames = 10;

        /// <summary>As an answer of hers begins, on the frame she has caught his blow (<see cref="AkariDirector"/>).</summary>
        internal static void HoldHisBlade(Fighter f, MoveDef answer)
        {
            string cue = answer == IronBridgeAnswer ? AkariRings.BridgeLock : answer == SakuraReversalAnswer || answer == SakuraReversalAnswerDemon ? AkariRings.ReversalLock : null;
            if (cue == null) return;
            Piece(f, cue, At(f, new Vector2(0.60f, 1.40f)), HeldFrames / 60f, follow: f.transform);
            GameFeel.Hitstop(HeldFrames);
            Foe(f)?.ReelNoLongerThan(HeldFrames);
        }

        /// <summary>A forearm that has touched him draws him in, guard or no guard. A parry keeps him where he is.</summary>
        static void DrawIn(Fighter f, float step)
        {
            var foe = Foe(f);
            if (foe == null || foe.rb == null || !f.MoveConnected || !foe.Grounded || foe.IsDown) return;
            float dx = f.Pos.x - foe.Pos.x;
            if (Mathf.Abs(dx) <= Fighter.PushWidth + step) return;
            foe.rb.position = new Vector2(Mathf.Clamp(foe.rb.position.x + Mathf.Sign(dx) * step, foe.StageLeft, foe.StageRight), foe.rb.position.y);
        }
    }
}
