using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's second phase, the Crimson Orbit: four rings circle her, and from 2.6 to 5.2 m the air between them is hers. Whoever comes inside 2.1 m is answered at once, by one of the first four
    /// moves here. It teaches height, rings that come back, and how to come in.
    /// </summary>
    public static partial class AkariFight
    {
        public static MoveDef SakuraReversal, SakuraReversalAnswer, SakuraReversalDemon, SakuraReversalAnswerDemon, RingRepulse, BackflipVolley, SkyStepVault,
            GoldWhip, ReturningOrbit, ReturningOrbitDemon, CrimsonWave, CrimsonWaveDemon, PurpleSnare, ChainOfFive, RingLock, RingSaw;

        /// <summary>How far the chain of the whip and the one of five get, metres ahead of her feet.</summary>
        public const float WhipReach = 3.8f, ChainReach = 3.4f;
        /// <summary>The frames of the contest on which its rings reach him, and how many of the five he has to parry to break it.</summary>
        public static readonly int[] LockBeats = { 26, 40, 52, 63, 73 };
        public const int LockBrokenBy = 4, LockReel = 50;
        /// <summary>After this frame of it she is open.</summary>
        public const int LockOver = 76;

        static void BuildOrbit()
        {
            (SakuraReversal, SakuraReversalAnswer) = Reversal(1, "");
            (SakuraReversalDemon, SakuraReversalAnswerDemon) = Reversal(2, Demons);

            // out of my way: a heel, and a red ring with it
            RingRepulse = Keep(1, new MoveDef(RingRepulseId, "Ring Repulse", 44).TrueTime()          // no guard stops it: he has all sixteen frames to see it, whatever the phase
                .Key(6, OnFrontLeg(0.02f, -0.06f, 8f, 8f).LegN(96f, -112f, 8f), Ease.OutQuad).Key(12, OnFrontLeg(0.02f, -0.06f, 8f, 8f).LegN(98f, -116f, 8f))
                .Key(16, OnFrontLeg(0.18f, -0.02f, 16f, 12f).RearHeel(1.20f, 1.00f, 66f), Ease.OutExpo).Key(20, OnFrontLeg(0.22f, -0.02f, 18f, 12f).RearHeel(1.24f, 1.04f, 70f), Ease.OutQuad)
                .Key(27, OnFrontLeg(0.10f, -0.05f, 8f, 6f).LegN(60f, -90f, 4f), Ease.OutQuad)
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(9, 16, 0.18f).Travel(26, 38, -0.30f)
                .Armour(0, 16)
                .Blow(16, 20, RearBoot, HitLevel.Unblockable, 7, Weight.Throws, StrikeVector.Thrust, Shock(1.4f), 3.0f)
                .Bursts(16, new Vector2(1.24f, 1.04f), 1.4f));

            // backward over her own head and out of his reach, and three rings before he can follow
            BackflipVolley = Keep(1, new MoveDef(BackflipVolleyId, "Backflip Ring Volley", 66)
                .Key(5, Sunk(-0.30f, -6f), Ease.OutQuad)
                .Key(15, Tucked(45f), Ease.OutQuad).Key(25, Tucked(20f), Ease.InOutQuad)
                .Key(34, Sunk(-0.30f, -6f), Ease.OutQuad)
                .Key(38, Into(0.06f, -0.20f, -10f).RearFist(0.96f, 1.30f), Ease.OutExpo).Key(44, Into(0.08f, -0.20f, -8f).FrontFist(1.00f, 1.44f), Ease.OutExpo).Key(50, Into(0.08f, -0.20f, -12f).RearFist(0.98f, 1.24f), Ease.OutExpo)
                .Key(66, Stance(), Ease.InOutQuad)
                .Travel(5, 33, -2.80f).Aloft((5, 0f), (19, 0.95f), (34, 0f))       // four tenths of a second in the air: a flip that can be seen
                .Invuln(6, 34).NoPush(5, 34)
                .Step(5, f => Piece(f, AkariRings.Leap, f.Pos, 0.3f)).Step(34, f => Piece(f, AkariRings.Land, f.Pos, 0.3f)).Step(35, FaceHim)
                .Step(30, f => { if (f.PresentsCombat) f.CombatAudio?.PlayAt(f.Pos, "boss_akari_tell_gold", intensity: .82f); })
                .Step(38, f => ThrowGold(f, VolleyMid, new Vector2(0.96f, 1.30f)))
                .Step(44, f => ThrowGold(f, VolleyHigh, new Vector2(1.00f, 1.44f)))
                .Step(50, f => ThrowPink(f, VolleyPink, new Vector2(0.98f, 1.24f))));

            // two rings are the steps she runs up, his head is the third, and she is behind him
            SkyStepVault = Keep(1, new MoveDef(SkyStepVaultId, "Sky-Step Vault", 48)
                .Key(8, Sunk(-0.30f, -10f), Ease.OutQuad)
                .Key(14, Tucked(-10f), Ease.OutQuad).Key(20, OnRearLeg(0.04f, 0.02f, 20f, 8f).LegF(100f, -90f, 0f), Ease.OutQuad)
                .Key(24, OnRearLeg(0.08f, 0f, 10f, 4f).FrontHeel(0.90f, 0.86f, 40f), Ease.OutExpo).Key(30, OnRearLeg(0.08f, 0f, 6f, 0f).FrontHeel(0.95f, 0.70f, 30f))
                .Key(36, Tucked(-20f), Ease.InOutQuad).Key(42, Sunk(-0.28f, -8f), Ease.OutQuad)
                .Key(48, Stance(), Ease.InOutQuad)
                .Hang(10, 42).NoPush(8, 42).Invuln(12, 22)
                .Step(8, f => PlanVault(f)).Step(10, f => SkyStep(f, false)).Step(16, f => SkyStep(f, true)).Step(43, f => { Piece(f, AkariRings.Land, f.Pos, 0.3f); FaceHim(f); })
                .Blow(24, 30, FrontBoot, HitLevel.Overhead, 8, Weight.Cut, StrikeVector.HighOverhead, 0.18f));
            for (int k = 10; k <= 42; k++) SkyStepVault.Step(k, FlyVault);

            // the four that circle her lash out of her fist as one chain: level, and then slanting down
            GoldWhip = Keep(1, new MoveDef(GoldWhipId, "Gold Ring Whip", 50)
                .Key(9, Drawn(0.02f), Ease.OutQuad)
                .Key(16, Into(0.10f, -0.17f, -12f).FrontFist(1.10f, 1.34f), Ease.OutExpo).Key(20, Into(0.10f, -0.17f, -12f).FrontFist(1.08f, 1.34f))
                .Key(24, Drawn(0.04f), Ease.OutQuad)
                .Key(28, Into(0.14f, -0.17f, -18f).RearFist(1.14f, 1.42f), Ease.OutExpo).Key(35, Into(0.14f, -0.19f, -20f).RearFist(1.12f, 1.30f))
                .Key(50, Stance(), Ease.InOutQuad)
                .Travel(9, 16, 0.20f).Travel(22, 28, 0.15f)
                .Blow(16, 19, FrontRings, HitLevel.Mid, 6, Weight.Cut, StrikeVector.Mid).Lashes(1.10f, 1.34f, WhipReach, 4f, -2f)
                .Blow(28, 32, RearRings, HitLevel.High, 8, Weight.Heavy, StrikeVector.HighOverhead).Lashes(1.14f, 1.42f, WhipReach, 16f, -15f).Sword());

            ReturningOrbit = Keep(1, Boomerangs(ReturningOrbitId, false));
            ReturningOrbitDemon = Keep(2, Boomerangs(ReturningOrbitId + Demons, true));
            CrimsonWave = Keep(1, Waves(CrimsonWaveId));
            CrimsonWaveDemon = Keep(2, Waves(CrimsonWaveId + Demons));

            PurpleSnare = Keep(1, new MoveDef(PurpleSnareId, "Suspended Snare", 38)
                .Key(10, Drawn(0.02f), Ease.OutQuad)
                .Key(18, Into(0.06f, -0.14f, -8f).RearFist(1.04f, 1.44f), Ease.OutExpo).Key(24, Into(0.06f, -0.14f, -8f).RearFist(1.02f, 1.42f))
                .Key(38, Stance(), Ease.InOutQuad)
                .Step(6, f => Gather(f, RingTone.Purple, 18))
                .Step(18, PlantSnare));

            // five rings strung like beads follow her hands a breath late: once round at his face, once round at his shins, and down from above
            ChainOfFive = Keep(1, new MoveDef(ChainOfFiveId, "Chain of Five", 84)
                .Key(12, Body(-0.06f, -0.12f, 8f, 16f, -8f, -0.36f, 0.32f).Hands(0.10f, 1.50f, -0.24f, 1.30f), Ease.OutQuad)
                .Key(22, Into(0.10f, -0.16f, -12f).FrontFist(1.02f, 1.50f), Ease.OutExpo).Key(27, Into(0.10f, -0.16f, -12f).FrontFist(1.00f, 1.44f))
                .Key(33, Sunk(-0.34f, -14f), Ease.OutQuad)
                .Key(40, Into(0.10f, -0.36f, -20f).RearFist(0.95f, 0.50f), Ease.OutExpo).Key(45, Into(0.10f, -0.36f, -20f).RearFist(0.92f, 0.52f))
                .Key(54, Body(-0.04f, 0.0f, 8f, 14f, -10f, -0.34f, 0.34f).Hands(0.10f, 1.66f, -0.02f, 1.62f), Ease.OutQuad)
                .Key(62, Into(0.12f, -0.20f, -16f).RearFist(1.02f, 1.02f).FrontFist(1.05f, 1.04f), Ease.InCubic).Key(67, Into(0.14f, -0.24f, -20f).RearFist(1.02f, 0.98f).FrontFist(1.05f, 1.00f))
                .Key(84, Stance(), Ease.InOutQuad)
                .Travel(12, 22, 0.30f).Travel(30, 40, 0.25f).Travel(52, 62, 0.30f)
                .Blow(22, 26, FrontRings, HitLevel.High, 5, Weight.Cut, StrikeVector.Mid).Lashes(1.02f, 1.50f, ChainReach, 55f, -6f)
                .Blow(40, 44, RearRings, HitLevel.Low, 6, Weight.Cut, StrikeVector.Low).Lashes(0.95f, 0.50f, ChainReach, 6f, -8f)
                .Blow(62, 67, BothRings, HitLevel.Overhead, 10, Weight.Floors, StrikeVector.HighOverhead).Lashes(1.05f, 1.00f, ChainReach, 72f, -16f).Presses(0.8f).Sword());

            // A contest. Both palms out over a deep bow stance, five rings down one line, each a little sooner than the last. In true sixtieths: it is a rhythm to be learned
            Pose pushing = Body(0.12f, -0.34f, -4f, -12f, 8f, -0.44f, 0.46f).Hands(0.72f, 1.06f, 0.66f, 1.00f);
            RingLock = Keep(1, new MoveDef(RingLockId, "Ring Lock", 118).TrueTime()
                .Key(8, Drawn(0.16f), Ease.OutQuad)
                .Key(13, pushing, Ease.OutExpo).Key(LockOver, pushing.Clone())
                .Key(92, Sunk(-0.30f, -16f), Ease.OutQuad)
                .Key(118, Stance(), Ease.InOutQuad)
                .Armour(0, LockOver)
                .Step(2, f => Gather(f, RingTone.Gold, 12))
                .Step(12, PourTheLock));

            // five rings close edge to edge into a wheel, and it is bowled at his feet
            RingSaw = Keep(1, new MoveDef(RingSawId, "Ring Saw", 44)
                .Key(12, Sunk(-0.26f, -6f).Hands(-0.10f, 0.70f, -0.30f, 0.60f), Ease.OutQuad)
                .Key(20, Into(0.12f, -0.30f, -20f).RearFist(0.86f, 0.50f), Ease.OutExpo).Key(27, Into(0.12f, -0.30f, -20f).RearFist(0.90f, 0.62f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Step(6, f => Gather(f, RingTone.Pink, 20))
                .Step(20, BowlTheSaw));
        }

        /// <summary>
        /// The signature. Two Gold rings spin before her hands, and a blow from the front is caught between them. She has turned round him before he has his blade back, and what comes from
        /// behind is red.
        /// </summary>
        static (MoveDef hold, MoveDef answer) Reversal(int phase, string whose)
        {
            Pose spinning = Sunk(-0.30f, -6f).Hands(0.46f, 1.12f, 0.40f, 0.98f);
            var answer = Keep(phase, new MoveDef(SakuraReversalAnswerId + whose, "Sakura Reversal", 46)
                .Key(4, spinning.Clone(), Ease.OutQuad).Key(8, OnRearLeg(0f, -0.06f, 4f, 8f).LegF(70f, -100f, 6f), Ease.OutQuad)
                .Key(14, OnRearLeg(0.02f, -0.04f, 12f, 12f).LegF(96f, -112f, 8f), Ease.OutQuad)
                .Key(18, OnRearLeg(0.16f, 0f, 20f, 14f).FrontHeel(1.22f, 1.10f, 66f), Ease.OutExpo).Key(23, OnRearLeg(0.20f, 0f, 22f, 14f).FrontHeel(1.30f, 1.12f, 70f), Ease.OutQuad)
                .Key(30, OnRearLeg(0.06f, -0.06f, 8f, 6f).LegF(50f, -80f, 4f), Ease.OutQuad)
                .Key(46, Stance(), Ease.InOutQuad)
                .Invuln(0, 12).NoPush(0, 10)
                .Step(8, f => TurnRoundHim(f, 1.15f))
                .Step(18, f => Piece(f, AkariRings.ReversalKick, At(f, new Vector2(1.30f, 1.12f)), 0.4f))
                .Blow(18, 23, FrontBoot, HitLevel.Unblockable, 13, Weight.Throws, StrikeVector.Thrust, 0.18f, 4.0f));
            answer.Step(1, f => ChooseSide(f, 1.15f));
            for (int k = 2; k < 8; k++) answer.Step(k, f => GoRoundHim(f, 1.15f, 8));
            var hold = Keep(phase, new MoveDef(SakuraReversalId + whose, "Sakura Reversal", 60)
                .Key(6, spinning, Ease.OutQuad).Key(36, spinning.Clone())
                .Key(48, Sunk(-0.24f, -10f), Ease.OutQuad)
                .Key(60, Stance(), Ease.InOutQuad)
                .Step(4, f => Piece(f, AkariRings.ReversalHold, At(f, new Vector2(0.70f, 1.35f)), f.TicksUntil(36) / 60f, new Vector2(0.9f, 0.9f), f.transform)));
            hold.CatchesFromTheFront(6, 36, answer);
            return (hold, answer);
        }

        /// <summary>Pink rings, one after the other. Each goes past him, hangs, and comes back through him to her wrist, and she does not wait for them. The demon throws a third at his feet.</summary>
        static MoveDef Boomerangs(string id, bool three)
        {
            var m = new MoveDef(id, "Returning Orbit", 46)
                .Key(9, Drawn(), Ease.OutQuad)
                .Key(18, Into(0.10f, -0.15f, -14f).RearFist(1.06f, 1.24f), Ease.OutExpo).Key(22, Into(0.10f, -0.15f, -12f).RearFist(1.02f, 1.20f))
                .Key(28, Into(0.10f, -0.15f, -8f).FrontFist(1.06f, 1.44f), Ease.OutExpo).Key(32, Into(0.10f, -0.15f, -8f).FrontFist(1.02f, 1.42f));
            if (three) m.Key(36, Into(0.10f, -0.28f, -18f).RearFist(1.00f, 0.72f), Ease.OutExpo).Key(39, Into(0.10f, -0.28f, -18f).RearFist(0.98f, 0.72f));
            m.Key(46, Stance(), Ease.InOutQuad)
                .Step(8, f => Gather(f, RingTone.Pink, 18))
                .Step(18, f => ThrowPink(f, OrbitMid, new Vector2(1.06f, 1.24f)))
                .Step(28, f => ThrowPink(f, OrbitHigh, new Vector2(1.06f, 1.46f)));
            return three ? m.Step(36, f => ThrowPink(f, OrbitLow, new Vector2(1.00f, 0.60f))) : m;
        }

        /// <summary>One heel along the deck, and a red wave of rings goes on from it: jump it, or go through it.</summary>
        static MoveDef Waves(string id) => new MoveDef(id, "Crimson Sweep Wave", 50)
            .Key(12, OnRearLeg(-0.04f, -0.24f, 10f, 10f).LegF(-20f, -60f, 10f), Ease.OutQuad)
            .Key(22, OnRearLeg(0.04f, -0.32f, 14f, -8f).FrontHeel(1.10f, 0.20f, 10f), Ease.OutExpo).Key(29, OnRearLeg(0.04f, -0.32f, 14f, -8f).FrontHeel(1.16f, 0.16f, 8f))
            .Key(50, Stance(), Ease.InOutQuad)
            .Travel(12, 22, 0.20f)
            .Step(2, f => Gather(f, RingTone.Crimson, 22))
            .Step(22, SendTheWave);
    }
}
