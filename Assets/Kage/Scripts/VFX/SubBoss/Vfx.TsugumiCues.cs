using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// Every named moment of Tsugumi's moves (docs/act2-sprite-moves/tsugumi.md), drawn. <see cref="TsugumiAbilities"/> registers each of its cue ids to this one method. An id it does not
        /// know draws nothing. The cut of a knife and the smear of a limb need no cue (<see cref="TsugumiKnifeTrail"/>), nor does what lands or is guarded (<see cref="TsugumiLook"/>).
        /// </summary>
        public void TsugumiCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            var m = f != null ? f.move : null;
            // the frames of the move that other beats are timed to
            float blow = m != null && m.hits.Count > 0 ? m.hits[0].from : 0f, now = f != null ? f.MoveTime : 0f;
            switch (cue)
            {
                // ------------------------------------------------------------ any blow
                case TsugumiAbilities.SlitTellCue:
                case TsugumiAbilities.SweepTellCue:
                case TsugumiAbilities.ColdCallTellCue:
                case TsugumiAbilities.ReturnedTellCue:
                case TsugumiAbilities.TalonTellCue:
                case TsugumiAbilities.SkimTellCue:
                case TsugumiAbilities.ExpressTellCue:
                case TsugumiAbilities.KneeTellCue: TsugumiTell(f); break;
                case TsugumiAbilities.SlitCutCue:
                case TsugumiAbilities.TalonCutCue:
                case TsugumiAbilities.ExpressStabCue: TsugumiCut(f, 0.75f); break;
                case TsugumiAbilities.SweepCutCue:
                case TsugumiAbilities.ColdCallBlowCue:
                case TsugumiAbilities.StepCutCue:
                case TsugumiAbilities.DashCutCue:
                case TsugumiAbilities.SkimCutCue:
                case TsugumiAbilities.FlightPassCue:
                case TsugumiAbilities.FlightCutCue:
                case TsugumiAbilities.KneeHitCue: TsugumiCut(f); break;
                case TsugumiAbilities.FadeCue: TsugumiFade(f); break;

                // ------------------------------------------------------------ Delivery
                case TsugumiAbilities.FanTellCue: TsugumiFanGlint(f); break;
                case TsugumiAbilities.FanCastCue: TsugumiKunaiTrail(p, a); TsugumiSealFlare(p, a.dir.x); break;
                case TsugumiAbilities.StepTellCue:
                    TsugumiKnifeGlint(f, p, false);
                    TsugumiStepSmoke(f, p);
                    TsugumiGlassPane(f);
                    TsugumiDashCopies(f, blow - 3f, blow + 12f, 1.9f);
                    break;
                case TsugumiAbilities.StepArriveCue: TsugumiStepSmoke(f, p); break;
                case TsugumiAbilities.DashTellCue: TsugumiKnifeGlint(f, p, false); TsugumiDashCopies(f, now, blow + 6f); break;
                case TsugumiAbilities.RiseTellCue: TsugumiTell(f, 0.32f); TsugumiGatherFor(f, blow); break;
                case TsugumiAbilities.RiseCutCue: TsugumiCut(f, 1.3f); break;
                case TsugumiAbilities.BackstepTellCue: TsugumiFanGlint(f); TsugumiStepSmoke(f, p); break;
                case TsugumiAbilities.BackstepLandCue: TsugumiStepSmoke(f, p); break;
                case TsugumiAbilities.SealTellCue: TsugumiSealRaise(f); if (m != null && m.airborne) TsugumiAirDrop(f, false); break;
                case TsugumiAbilities.SealStampCue: TsugumiSealStamp(f); break;
                case TsugumiAbilities.ReturnedHeelCue: TsugumiCut(f, 1.4f); TsugumiReturned(f); break;
                case TsugumiAbilities.VialOfferCue: TsugumiVialOffer(f); break;
                case TsugumiAbilities.VialLiveCue: TsugumiLive(f); break;
                case TsugumiAbilities.VialShatterCue: TsugumiVialShatter(f); break;

                // ------------------------------------------------------------ Return to Sender
                case TsugumiAbilities.LungeTellCue: TsugumiKnifeGlint(f, p, true); TsugumiReturnToSender(f); break;
                case TsugumiAbilities.LungeCutCue: TsugumiCut(f); break;
                case TsugumiAbilities.ScissorTellCue: TsugumiTell(f, 0.32f); break;
                case TsugumiAbilities.ScissorCutCue: TsugumiScissor(f); break;
                case TsugumiAbilities.KneeLeapCue: TsugumiLeap(f); break;
                case TsugumiAbilities.StoopTellCue: TsugumiTell(f); if (m != null && m.airborne) TsugumiAirDrop(f, true); break;
                case TsugumiAbilities.StoopWingsCue: TsugumiHover(f, blow, 4.9f); break;
                case TsugumiAbilities.StoopFallCue: TsugumiFall(f, blow + 4f); break;
                case TsugumiAbilities.StoopLandCue: TsugumiLand(f, 1f, 0.1f); break;
                case TsugumiAbilities.WingFoldCue: if (m != null) TsugumiShell(f, m.counterFrom >= 0 ? m.counterTo + 1f : blow); break;
                case TsugumiAbilities.WingBurstCue: TsugumiWingBurst(f); break;
                case TsugumiAbilities.HuskShatterCue: TsugumiHusk(f); break;
                case TsugumiAbilities.PostTellCue: TsugumiFanGlint(f); break;
                case TsugumiAbilities.PostHangCue: TsugumiHangingKnife(p, a); break;
                case TsugumiAbilities.PostHomeCue: TsugumiKunaiTrail(p, a); GlassStar("TsugumiPostHome", p, a.dir, 0.5f, 6, 10f / 60f, 60f, Order + 58, false); break;
                case TsugumiAbilities.PostCatchCue: TsugumiCatch(p, a.dir.x); break;
                case TsugumiAbilities.FlightTellCue: TsugumiTell(f); TsugumiOverflight(f); break;
                case TsugumiAbilities.FlightLandCue: TsugumiStepSmoke(f, p); break;

                // ------------------------------------------------------------ the change
                case TsugumiAbilities.UnsealCrackCue: TsugumiUnsealLight(f, 52f); break;
                case TsugumiAbilities.UnsealShedCue: TsugumiUnsealSeal(f, 52f); break;
                case TsugumiAbilities.UnsealWingsCue: TsugumiUnsealWings(f); break;
                case TsugumiAbilities.UnsealGripCue: TsugumiUnsealGrip(f); break;

                // ------------------------------------------------------------ Dead Letters
                case TsugumiAbilities.LettersTellCue: TsugumiLettersTell(f, 20f); break;
                case TsugumiAbilities.LettersWingsCue: TsugumiLettersWings(f, 56f); break;
                case TsugumiAbilities.LettersGoneCue: TsugumiLettersGone(f); break;
                case TsugumiAbilities.DiveMarkCue: TsugumiDiveMark(p, a); break;
                case TsugumiAbilities.DiveLockCue: TsugumiDiveLock(p, a); break;
                case TsugumiAbilities.DiveShowCue: TsugumiDiveShow(f, blow); break;
                case TsugumiAbilities.DiveFallCue: TsugumiFall(f, blow + 5f); break;
                case TsugumiAbilities.DiveLandCue: TsugumiLand(f, 1.25f, 0.18f); TsugumiDiveGone(f); break;
                case TsugumiAbilities.RecallTellCue: TsugumiRecall(f, 146f); break;
                case TsugumiAbilities.RecallCallCue: TsugumiCall(f); break;
                case TsugumiAbilities.RecallSpentCue: TsugumiSpent(f); break;
            }
        }
    }
}
