using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// Every cue of Utsushi's move sheet (docs/act2-sprite-moves/utsushi.md) by its id. UtsushiAbilities.cs registers them all with this one call, and what each draws is decided here: by the
        /// id, and for the cues its moves share by the move it plays.
        /// </summary>
        public void UtsushiCue(string id, Fighter f, Vector2 at)
        {
            if (f == null || f.rig == null) return;
            var m = f.move;
            switch (id)
            {
                // ---- it goes and comes
                case UtsushiAbilities.BlinkMarkCue: UtsushiBlinkMark(f); return;
                case UtsushiAbilities.BlinkVanishCue: UtsushiBlinkVanish(f); return;
                case UtsushiAbilities.BlinkArriveCue:
                    // Reflected Cut opens with the same cue: there it is a blow that was caught
                    if (m != null && m.id == UtsushiAbilities.CounterAnswer) UtsushiReflect(f);
                    else UtsushiBlinkArrive(f, at);
                    return;
                case UtsushiAbilities.FangTellCue: UtsushiFangTell(f); return;

                // ---- the four moments of every blow
                case UtsushiAbilities.TellCue: UtsushiStrings(f); return;
                case UtsushiAbilities.HeavyTellCue:
                    // Mirror Crescent has its two masks already
                    if (m == null || !m.id.StartsWith(UtsushiAbilities.Crescent)) UtsushiHeavyTell(f);
                    // a move that opens with a heavy blow has no other tell
                    if (m != null && (m.isThrow || m.hits.Count > 0 && f.MoveTime < m.hits[0].from) && !UtsushiHasCue(m, UtsushiAbilities.TellCue)) UtsushiStrings(f);
                    return;
                case UtsushiAbilities.ReleaseCue: UtsushiLimb(f); return;
                case UtsushiAbilities.ContactCue: UtsushiBlow(f); return;
                case UtsushiAbilities.FadeCue: UtsushiFade(f); return;
                case UtsushiAbilities.GrabCue: UtsushiGrab(f); return;
                case UtsushiAbilities.WalkBackCue: UtsushiFootfall(f); return;

                // ---- the echoes that strike by themselves
                case UtsushiAbilities.EchoMarkCue: UtsushiEchoMark(f, at, 0); return;
                case UtsushiAbilities.EchoLowMarkCue: UtsushiEchoMark(f, at, 1); return;
                case UtsushiAbilities.EchoFallMarkCue: UtsushiEchoMark(f, at, 2); return;
                case UtsushiAbilities.EchoStrikeCue: UtsushiEchoStrike(f, at, 0); return;
                case UtsushiAbilities.EchoLowStrikeCue: UtsushiEchoStrike(f, at, 1); return;
                case UtsushiAbilities.EchoFallStrikeCue: UtsushiEchoStrike(f, at, 2); return;

                // ---- the counter. Its mask watches the window itself, so nothing is left to do as it shuts
                case UtsushiAbilities.CounterOpenCue: UtsushiCounterMask(f); return;
                case UtsushiAbilities.CounterShutCue: return;

                // ---- the play
                case UtsushiAbilities.MaskHangCue: UtsushiMaskHang(f); return;
                case UtsushiAbilities.MaskLightCue: UtsushiMaskLight(f); return;
                case UtsushiAbilities.MaskStepCue: UtsushiMaskStep(f); return;
                case UtsushiAbilities.MaskWornCue: UtsushiMaskWorn(f); return;
                case UtsushiAbilities.MasksBreakCue: UtsushiMasksBreak(f); return;
                case UtsushiAbilities.FaceCrackCue: UtsushiFaceCrack(f); return;
                case UtsushiAbilities.KneelCue: UtsushiKneel(f); return;

                // ---- the phase change
                case UtsushiAbilities.StringsCutCue: UtsushiStringsCut(f); return;
                case UtsushiAbilities.FaceTurnCue: UtsushiFaceTurn(f); return;
                case UtsushiAbilities.BodyTurnCue: UtsushiBodyTurn(f); return;

                default: UtsushiFangGlint(f); return;
            }
        }

        static bool UtsushiHasCue(MoveDef m, string cue)
        {
            foreach (var c in m.cues) if (c.cue == cue) return true;
            return false;
        }

        /// <summary>
        /// The tell of its arts, on their first frame: three small masks that count its cuts and the glints for Stolen Fang; the two masks of Mirror Crescent; the smile on the hand of Empty Palm; the
        /// stolen threads for a copy. Borrowed Counter crosses its strings before its mask opens.
        /// </summary>
        public void UtsushiFangTell(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            if (m.id == UtsushiAbilities.Copy || m.id.StartsWith(UtsushiAbilities.Taken)) UtsushiStolenThreads(f);
            else if (m.id.StartsWith(UtsushiAbilities.Crescent)) UtsushiCrescentMasks(f);
            else if (m.id == UtsushiAbilities.Palm) UtsushiPalmMask(f);
            else if (m.id == UtsushiAbilities.Counter) UtsushiPullIn(f, m, 7f);
            else
            {
                UtsushiFangGlint(f);
                UtsushiChorus(f);
            }
        }

        /// <summary>
        /// The weapon catches the light before a blow (<see cref="FxKind.Glint"/>): a four-point flash that rides the part that strikes next, and a second, smaller one after it. Pearl; red
        /// on both hands for a throw.
        /// </summary>
        public void UtsushiGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            bool red = UtsushiNoGuard(m);
            int k = UtsushiNextBlow(m, f.MoveTime);
            var point = k >= 0 ? m.hits[k].points[0] : HitPoint.FistF;
            const float life = 0.3f;
            UtsushiTrack(f, 0.1f, "UtsushiGlint", AddHDR(1.9f), Order + 66, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                for (int pass = 0; pass < 2; pass++)
                {
                    float q = (u * life - (pass == 0 ? 0f : UtsushiEchoDelay)) / 0.2f;
                    if (q <= 0f || q >= 1f) continue;
                    float s = (red ? 0.4f : 0.34f) * (pass == 0 ? 1f : 0.55f) * Mathf.Sin(Mathf.Pow(q, 0.6f) * Mathf.PI);
                    Color body = red ? UnguardableRed : UtsushiEchoDeep, core = red ? Color.Lerp(UnguardableRed, Color.white, 0.6f) : UtsushiPearl;
                    for (int hand = 0; hand < (red ? 2 : 1); hand++)
                    {
                        Vector2 at = red ? UtsushiSeen.Hand(f, hand == 1) : UtsushiSeen.Striking(f, point);
                        GlintShape(rib, at, s, 8f + 40f * q, body, body.WithA(0f));
                        GlintShape(rib, at, s * 0.5f, 8f + 40f * q, core, core.WithA(0f));
                    }
                }
                return true;
            });
        }
    }
}
