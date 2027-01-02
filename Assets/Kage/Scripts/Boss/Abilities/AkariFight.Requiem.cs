using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's two shifts, and Tenfold Judgment: once in a fight, at 15 % (<see cref="PhaseDef.lastStand"/>). She rises out of reach, the court goes dark, and the ten rings come at him one after
    /// the other in a rhythm that quickens and then holds its breath. It is a chain of three moves (<see cref="MoveDef.then"/>), played in true sixtieths of a second whatever her rate. Until she
    /// lands nothing of Kage's but a rage art ends it (<see cref="Fighter.CastingRequiem"/>). Ten of ten turned aside break her guard, and a critical blow is his.
    /// </summary>
    public static partial class AkariFight
    {
        public static MoveDef ShiftOrbit, ShiftHannya, Requiem, TenfoldJudgment, RequiemSpent;

        /// <summary>The Requiem holds the fight from this frame of its first move, and lets go on this one of its last. Until the other she kneels, open to him.</summary>
        public const int RequiemHolds = 24, RequiemLands = 14, RequiemKneels = 64;
        const float HangHeight = 2.6f;

        /// <summary>The frame of the judgment the first ring strikes on, and how long after it each of the ten does.</summary>
        public const int FirstBeat = 40;
        public static readonly int[] Beats = { 0, 28, 54, 78, 90, 112, 123, 134, 154, 188 };
        public static readonly RingTone[] BeatTones =
        {
            RingTone.Gold, RingTone.Gold, RingTone.Gold, RingTone.Gold, RingTone.Gold, RingTone.Purple, RingTone.Purple, RingTone.Purple, RingTone.Pink, RingTone.Gold,
        };
        /// <summary>A ring of the ten is seen for this long before it strikes, and is on its way for the last of it.</summary>
        public const int BeatShown = 18, BeatFlies = 8;
        /// <summary>The Ivory ground for the tenth: the frame it opens, half its width, and how far from him it may lie.</summary>
        public const int JudgmentFloorAt = 150;
        public const float SafeHalf = 1.1f, SafeWithin = 2.6f;

        /// <summary>The frame of the judgment on which ring <paramref name="n"/> (0 to 9) strikes.</summary>
        public static int BeatFrame(int n) => FirstBeat + Beats[n];

        static void BeforeDrop(Fighter f)
        {
            if (f.PresentsCombat) f.CombatAudio?.Vacuum();
        }

        static void BuildShifts()
        {
            // she sinks and is thrown open, and four rings leave her wrists
            Pose gathered = Body(-0.02f, -0.30f, 0f, -18f, 14f, -0.34f, 0.34f).Hands(0.18f, 0.94f, 0.12f, 0.88f), open = Body(0.02f, -0.06f, 6f, 14f, -18f, -0.38f, 0.38f).Hands(0.52f, 1.44f, -0.46f, 1.40f);
            ShiftOrbit = Keep(1, new MoveDef(ShiftOrbitId, "The Crimson Orbit", 108)
                .Key(16, gathered, Ease.InOutQuad).Key(48, gathered.Clone())
                .Key(54, open, Ease.OutExpo).Key(84, open.Clone())
                .Key(108, Stance(), Ease.InOutQuad)
                .Invuln(0, 90).NoPush(0, 56)
                .Step(0, FaceHim).Step(54, PushHimAway)
                .Step(14, f => Piece(f, AkariRings.OrbitRise, f.Pos, f.TicksUntil(54) / 60f, follow: f.transform))
                .Step(47, BeforeDrop)
                .Step(54, f => Piece(f, AkariRings.OrbitWave, f.Pos, 0.6f, ShiftWave.size)));

            // the last rings leave her, a hand passes over her face, and the mask is there
            Pose knelt = Body(0f, -0.44f, 0f, -24f, 18f, -0.38f, 0.26f).Hands(0.30f, 0.60f, 0.12f, 1.24f), masked = Body(0f, -0.10f, 2f, 8f, -14f, -0.24f, 0.26f).Hands(0.16f, 1.44f, -0.10f, 0.84f),
                risen = Body(0.02f, -0.18f, -2f, -6f, 4f, -0.44f, 0.42f).Hands(0.44f, 1.30f, -0.40f, 0.98f);
            ShiftHannya = Keep(2, new MoveDef(ShiftHannyaId, "Hannya", 126)
                .Key(16, knelt, Ease.InOutQuad).Key(38, knelt.Clone())
                .Key(58, masked, Ease.InOutQuad).Key(70, masked.Clone())
                .Key(78, risen, Ease.OutExpo).Key(104, risen.Clone())
                .Key(126, Stance(), Ease.InOutQuad)
                .Invuln(0, 108).NoPush(0, 80)
                .Step(0, FaceHim).Step(78, PushHimAway)
                .Step(6, f => Piece(f, AkariRings.MaskDim, f.Pos, f.TicksUntil(78) / 60f, follow: f.transform))
                .Step(62, f => Piece(f, AkariRings.MaskOn, Head(f), f.TicksUntil(78) / 60f, follow: f.transform))
                .Step(70, BeforeDrop)
                .Step(78, f => Piece(f, AkariRings.MaskWave, f.Pos, 0.6f, ShiftWave.size)));
        }

        static void BuildRequiem()
        {
            Pose hang = Body(0f, 0f, 4f, 8f, -12f, -0.06f, 0.10f).LegF(66f, -104f, -20f).LegN(-4f, -14f, -40f).Hands(0.40f, 1.50f, -0.40f, 1.46f),
                beats = Body(0f, 0f, 0f, -4f, 4f, -0.06f, 0.10f).LegF(66f, -104f, -20f).LegN(-4f, -14f, -40f).Hands(0.52f, 1.08f, -0.36f, 1.40f),
                last = Body(0f, 0f, 8f, 16f, -14f, -0.06f, 0.10f).LegF(66f, -104f, -20f).LegN(-4f, -14f, -40f).Hands(0.30f, 1.80f, -0.10f, 1.80f),
                kneels = Body(0f, -0.46f, -2f, -20f, 18f, -0.36f, 0.28f).Hands(0.34f, 0.60f, 0.02f, 0.62f);

            RequiemSpent = new MoveDef(RequiemSpentId, "Tenfold Judgment", 130).TrueTime()
                .Key(RequiemLands, kneels, Ease.OutQuad).Key(RequiemKneels, kneels.Clone())
                .Key(98, Stance(), Ease.InOutQuad).Key(130, Stance())
                .Aloft((0, HangHeight), (RequiemLands, 0f))
                // out of reach on her way down, and again as she gets up behind her rings: what lies between is his
                .Invuln(0, RequiemLands - 1).InvulnAgain(RequiemKneels + 1, 130).NoPush(0, RequiemLands)
                .Step(0, f => AkariDirector.Of(f)?.EndRequiem())
                .Step(RequiemLands, ComesDown);

            TenfoldJudgment = new MoveDef(TenfoldJudgmentId, "Tenfold Judgment", 250).TrueTime()
                .Key(12, hang.Clone(), Ease.InOutQuad)
                .Invuln(0, 250).NoPush(0, 250)
                .Aloft((0, HangHeight), (250, HangHeight))
                .Step(0, OpenTheJudgment)
                .Step(JudgmentFloorAt, LayJudgmentFloor)
                .Step(BeatFrame(8) + 2, f => Piece(f, AkariRings.LastGather, Halo(f, 9), (BeatFrame(9) - BeatFrame(8) - 2) / 60f, Vector2.one, f.transform, TenthRing.hit))
                .ThenAgainst(RequiemSpent);
            // on each beat an arm falls, as a conductor's does
            for (int n = 0; n < Beats.Length; n++)
            {
                int beat = n, at = BeatFrame(n);
                TenfoldJudgment.Step(at - BeatShown, f => SendBeat(f, beat));
                bool held = n == Beats.Length - 1;
                TenfoldJudgment.Key(at - (held ? 14 : 6), (held ? last : hang).Clone(), Ease.OutQuad).Key(at, beats.Clone(), Ease.OutExpo);
            }
            TenfoldJudgment.Key(250, hang.Clone(), Ease.InOutQuad);

            // a dip, a spring, and she hangs over the court
            Requiem = Keep(2, new MoveDef(RequiemId, "Tenfold Judgment", 90).TrueTime()
                .Key(9, Sunk(-0.40f, -14f), Ease.OutQuad)
                .Key(24, hang, Ease.OutQuad).Key(90, hang.Clone())
                .Armour(0, RequiemHolds).Invuln(RequiemHolds, 90).NoPush(6, 90)
                .Aloft((9, 0f), (30, HangHeight), (90, HangHeight))
                .Step(0, RequiemBegin).Step(36, f => Foe(f)?.PushedByRequiem(f))
                .Step(8, f => Piece(f, AkariRings.JudgmentRise, f.Pos, 22f / 60f, follow: f.transform))
                .Step(29, BeforeDrop)
                .Step(36, f => Piece(f, AkariRings.JudgmentWave, f.Pos, 0.6f, ShiftWave.size))
                .ThenAgainst(TenfoldJudgment));
            Keep(2, TenfoldJudgment);
            Keep(2, RequiemSpent);
        }

        // ---------------------------------------------------------------------------------------------- the shifts
        static void FaceHim(Fighter f)
        {
            if (Foe(f) != null) f.SetFacing(Foe(f).Pos.x - f.Pos.x, true);
        }

        /// <summary>The wave of a shift: no damage, and he is carried off on it, guard or no guard.</summary>
        static void PushHimAway(Fighter f)
        {
            Lay(f, ShiftWave, f.Pos.x);
            GameFeel.Shake(0.3f);
        }

        // ---------------------------------------------------------------------------------------------- Tenfold Judgment
        static void RequiemBegin(Fighter f)
        {
            FaceHim(f);
            AkariDirector.Of(f)?.BeginRequiem();
            f.AbilityCooldownMul = RequiemCooldown;
            f.DamageMul = f.Character.damageMul * RequiemDamage;
        }

        static void OpenTheJudgment(Fighter f)
        {
            FaceHim(f);
            Piece(f, AkariRings.JudgmentHalo, f.Pos + Vector2.up * 1.4f, BeatFrame(9) / 60f, new Vector2(3.4f, 3.4f), f.transform);
        }

        /// <summary>Where ring <paramref name="n"/> of the ten stands in the arch over her, from the one on his side round to the other.</summary>
        static Vector2 Halo(Fighter f, int n)
        {
            float angle = Mathf.Lerp(12f, 168f, (n * 7 % 10) / 9f);        // never two neighbours one after the other
            Vector2 out_ = KMath.Dir(angle) * 1.7f;
            return f.Pos + new Vector2(out_.x * f.facing, 1.2f + out_.y);
        }

        /// <summary>
        /// Ring <paramref name="n"/> lights up in the arch and then comes. From before him or from above, never from behind: one that would stands over him instead.
        /// </summary>
        static void SendBeat(Fighter f, int n)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null || foe.state == FState.KO) return;
            Vector2 at = Halo(f, n);
            if ((at.x - foe.Pos.x) * foe.facing < 0.2f) at.x = foe.Pos.x + foe.facing * 0.5f;
            bool tenth = n == Beats.Length - 1;
            var ring = Launch(f, tenth ? TenthRing : BeatRings[n], at, BeatTones[n]);
            if (ring == null) return;
            var way = (Flight)ring.Tag;
            (way.course, way.beat, way.leaves, way.number) = (Course.Beat, d.Now + BeatShown, d.Now + BeatShown - (tenth ? BeatFlies + 4 : BeatFlies), n);
            ring.Harmless = true;
            d.Book(way.beat);
            Piece(f, AkariRings.BeatMark, at, BeatShown / 60f, Vector2.one * (2f * ring.Def.radius), ring.transform, ring.Def.hit, n);
        }

        /// <summary>A ring of the ten was turned aside. All ten, and the judgment is over.</summary>
        static void BeatParried(Fighter f, int n)
        {
            var d = AkariDirector.Of(f);
            if (d == null || !InRequiem(f)) return;
            d.BeatsParried++;
            if (d.BeatsParried < Beats.Length) return;
            d.Shattered = true;
            Piece(f, AkariRings.Shatter, f.Pos + Vector2.up * 1.4f, 0.9f, new Vector2(3.4f, 3.4f));
            GameFeel.Hitstop(14);
            GameFeel.Shake(0.6f);
            f.StartMove(RequiemSpent);
        }

        /// <summary>Down on one knee. With all ten turned aside her guard is gone, and the next blow of his is a critical.</summary>
        static void ComesDown(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d != null && d.Shattered)
            {
                d.Shattered = false;
                Piece(f, AkariRings.Land, f.Pos, 0.4f);
                f.AddPosture(f.PostureMax, Foe(f), TenfoldJudgmentId);
                f.FlushGuardBreak();
                d.OnHerKnee = true;
                return;
            }
            Piece(f, AkariRings.Spent, f.Pos, (RequiemKneels - RequiemLands) / 60f, follow: f.transform);
        }

        /// <summary>The Ivory ground: near him and not where he stands, and clear of the walls.</summary>
        static void LayJudgmentFloor(Fighter f) => LayIvory(f, SafeHalf, 1.4f, SafeWithin, BeatFrame(9) + 4);

        /// <summary>Whether <paramref name="f"/> is in the Requiem, from its first frame to her landing.</summary>
        public static bool InRequiem(Fighter f) => f != null && f.IsAttacking && (f.move == Requiem || f.move == TenfoldJudgment || f.move == RequiemSpent && f.moveFrame < RequiemLands);

        /// <summary>She kneels with her guard gone, until it is back or a blow of his has used the break.</summary>
        internal static bool KneelsBroken(Fighter f) => f != null && f.GuardBroken && AkariDirector.Peek(f) is { OnHerKnee: true };

        /// <summary>The share of <see cref="RequiemSpentId"/>'s drawings in which she is down on her knee.</summary>
        internal static readonly Vector2 KneelingPart = new(RequiemLands / 130f, (RequiemKneels - 2) / 130f);

        /// <summary>Whether the camera is the Requiem's: from the frame she springs until she kneels (<see cref="AkariDirector"/>).</summary>
        internal static bool OnHerStage(Fighter f) => f != null && f.IsAttacking && f.state != FState.KO &&
            (f.move == Requiem && f.moveFrame >= 6 || f.move == TenfoldJudgment || f.move == RequiemSpent && f.moveFrame < RequiemLands + 6);
    }
}
