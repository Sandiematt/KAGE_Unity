using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which moment of Kasane's fight plays what (docs/act2-sprite-moves/kasane.md lists every cue with its frame). <see cref="KasaneAbilities"/> registers its cue ids to
    /// <see cref="KasaneCue"/>, and an id with nothing to show draws nothing. The blows themselves need no cue: the cut that follows the iron is <see cref="KasaneBladeTrail"/>, the strike
    /// <see cref="KasaneLook.Strike"/>, what lands or is stopped <see cref="KasaneLook.Hit"/> and <see cref="KasaneLook.Block"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Every named moment of Kasane's moves, drawn.</summary>
        public void KasaneCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            // the floor's own warnings and blows: they know their place themselves
            switch (cue)
            {
                case KasaneAbilities.SlamMarkCue: KasaneSlamMark(p, a); return;
                case KasaneAbilities.SlamShockCue: KasaneIronHit(p, Vector2.right, true); return;       // the crater comes out of the mark itself (KasaneSlamMark)
                case KasaneAbilities.ClosedSealCue: KasaneSealMark(p, a); return;
                case KasaneAbilities.ClosedStampCue: KasaneSealSlam(f, p, a.size.x); return;
            }
            if (f == null || f.rig == null || f.move == null) return;
            switch (cue)
            {
                case KasaneAbilities.FangCue: KasaneLedgerFang(f); return;
                case KasaneAbilities.FangLowCue: KasaneSickleTell(f, KasaneNext(f), f.MoveTime, "KasaneFangGlint"); return;
                case KasaneAbilities.HookCue: KasaneSickleCuts(f); return;
                case KasaneAbilities.StepLeaveCue: KasaneStepSmoke(f, p); KasaneLedgerPage(f, false); KasaneSickleCuts(f); return;
                case KasaneAbilities.StepReturnCue: KasaneStepSmoke(f, p); KasaneLedgerPage(f, true); return;

                case KasaneAbilities.ChainWrapCue:
                case KasaneAbilities.FlickWrapCue:
                case KasaneAbilities.SweepWrapCue: KasaneWrap(f, 1f); return;
                case KasaneAbilities.ClosedWrapCue: KasaneWrap(f, 1.7f); KasanePush(f, 0.7f); return;

                case KasaneAbilities.ContraOpenCue: KasaneContra(f); return;
                case KasaneAbilities.ContraShutCue: KasanePush(f, 0.5f); return;                 // the mon itself drops shut (KasaneContra)
                case KasaneAbilities.ContraAnswerCue: KasaneTurnedAside(f); KasaneElbowTell(f); return;

                case KasaneAbilities.GarnishHaulCue: KasaneHaulIn(f, 15f); KasanePush(f, 0.8f); return;
                case KasaneAbilities.EntryHighCue: KasaneEntry(f, 0, 0.013f); return;
                case KasaneAbilities.EntryLowCue: KasaneEntry(f, 1, 0.013f); return;
                case KasaneAbilities.EntryTotalCue: KasaneEntry(f, 2, 0.013f); return;
                case KasaneAbilities.LateLeaveCue: KasaneInkSmoke(f, KasaneAnchors.Feet(f), 1f); Ghost(f.rig, KasaneWeightGlow, 0.24f); return;
                case KasaneAbilities.LateLandCue: KasaneDent(KasaneAnchors.Feet(f), -f.facing, 0.55f, f); return;
                case KasaneAbilities.DeadLiftCue: KasaneLimbTell(f, KasaneNext(f), f.MoveTime); return;

                case KasaneAbilities.SettleDropCue: KasaneUncoil(f); return;
                case KasaneAbilities.SettleWheelCue: KasaneBand(f, KasaneAnchors.Part.Weight, f.MoveTime, f.MoveTime + 26f, 0.24f); return;
                case KasaneAbilities.SettleScaleCue: KasaneVault(f, true); KasaneBalanceBeam(f); return;
                case KasaneAbilities.SettleLevelCue: KasaneLevelled(f); return;
                case KasaneAbilities.SettleReadyCue: KasaneSettled(f); return;

                case KasaneAbilities.ClosedWheelCue: KasaneWheel(f, f.MoveTime, f.move.hits[0].from, 3, 1.3f); return;
                case KasaneAbilities.ClosedHighCue: KasaneEntry(f, 0, 0.018f); return;
                case KasaneAbilities.ClosedLowCue: KasaneEntry(f, 1, 0.018f); KasaneWheel(f, f.MoveTime, f.move.hits[1].from, 0, 1f); return;
                case KasaneAbilities.ClosedMidCue: KasaneEntry(f, 2, 0.018f); KasaneWheel(f, f.MoveTime, f.move.hits[2].from, 0, 1f); return;
                case KasaneAbilities.ClosedMarkCue: KasaneOrder(f); return;

                case KasaneAbilities.ExecutionCatchCue: KasaneCatch(f, p); return;
                case KasaneAbilities.ExecutionHaulCue: KasanePush(f, 0.9f); return;
                case KasaneAbilities.ExecutionRaiseCue: KasaneCalledIn(f); return;
                case KasaneAbilities.ExecutionSealCue: KasaneSettledFor(f); return;
            }
            string id = f.move.id;
            if (cue.EndsWith(KasaneAbilities.Windup)) KasaneWindup(f, id);
            else if (cue.EndsWith(KasaneAbilities.Release)) KasaneRelease(f);
            else if (cue.EndsWith(KasaneAbilities.Fade)) KasaneSpent(f);
            else if (cue.Contains(KasaneAbilities.Contact) && id != KasaneAbilities.Closed && id != KasaneAbilities.DeadWeight && id != KasaneAbilities.TrippedUp) KasaneAfter(f);
        }

        // ---------------------------------------------------------------- the beats every move has

        /// <summary>The first frame of a move: what will strike first begins to gather. The moves with a cue of their own for it are left to that.</summary>
        void KasaneWindup(Fighter f, string id)
        {
            switch (id)
            {
                case KasaneAbilities.Hook or KasaneAbilities.Fang or KasaneAbilities.Execution: return;
                case KasaneAbilities.Closed: BrokenRing(KasaneAnchors.Feet(f), 1.7f, KasaneWeightGlow, 0.36f); return;
                case KasaneAbilities.Step: KasaneInkSmoke(f, KasaneAnchors.Feet(f), 0.9f); return;      // he sinks into it
                case KasaneAbilities.Countersign or KasaneAbilities.WoundFist: KasaneElbowTell(f); return;
                case KasaneAbilities.LateFee: KasaneWheel(f, 24f, f.move.hits[0].from, 0, 1f); return;
                case KasaneAbilities.Contra:
                    KasaneRide("KasaneContraGather", MeshKit.Alpha, Order + 47, f, f.MoveTime, 10f, (rib, t) =>
                        KasanePullArt(rib, (KasaneAnchors.ChainFist(f) + KasaneAnchors.SickleFist(f)) * 0.5f, t / 10f, 0.6f, KasaneCoinRim));
                    return;
            }
            KasaneGather(f, KasaneNext(f), f.MoveTime);
        }

        void KasaneGather(Fighter f, HitWindow w, float from)
        {
            if (w == null || w.from - from < 5f) return;
            if (w.chainWhip) KasaneWheel(f, Mathf.Max(from, f.move.chainArc.Count > 0 ? f.move.chainArc[0].frame : 0f), w.from, 0, w.heavy || w.level == HitLevel.Low ? 0.9f : 0.6f);
            else if (KasaneBlade(w)) KasaneSickleTell(f, w, from);
            else KasaneLimbTell(f, w, from);
        }

        /// <summary>A blow has opened and there is another to come in this move: that one begins to gather.</summary>
        void KasaneAfter(Fighter f)
        {
            HitWindow now = KasaneNext(f), next = null;
            if (now == null) return;
            foreach (var w in f.move.hits) if (w.from > now.to && (next == null || w.from < next.from)) next = w;
            if (next != null) KasaneGather(f, next, now.to + 2f);
        }

        /// <summary>A fist, a boot, a knee or his horns drawn back for a heavy blow: gold ticks run in to it. A light one gets none.</summary>
        void KasaneLimbTell(Fighter f, HitWindow w, float from)
        {
            if (w == null || !w.heavy) return;
            KasaneRide("KasaneLimbGather", MeshKit.Alpha, Order + 47, f, from, w.from - 2f, (rib, t) =>
                KasanePullArt(rib, KasanePart(f, w), (t - from) / Mathf.Max(1f, w.from - 2f - from), 0.46f, KasaneCoinRim));
        }

        /// <summary>Countersign, and the answer to a caught blow: his left elbow, which comes first, catches the light while it is drawn back.</summary>
        void KasaneElbowTell(Fighter f)
        {
            var w = KasaneNext(f);
            if (w != null) KasaneGlint(f, w, f.MoveTime + 2f, w.from - 2f, 0.36f, "KasaneTell", SpritePoint.ElbowL);
        }

        /// <summary>He lets go. Only what has his weight behind it kicks up the deck.</summary>
        void KasaneRelease(Fighter f)
        {
            var w = KasaneNext(f);
            if (w != null && (w.heavy || w.knockdown || f.move.id is KasaneAbilities.Chain or KasaneAbilities.Closed)) KasanePush(f, 0.8f);
        }

        /// <summary>The blow is spent: gold filings drop off the hook, or a last spark off the weight.</summary>
        void KasaneSpent(Fighter f)
        {
            var hits = f.move.hits;
            if (hits.Count == 0 || !KasaneBlade(hits[hits.Count - 1])) return;
            Vector2 at = KasanePart(f, hits[hits.Count - 1]);
            for (int i = 0; i < 3; i++)
                Chip(at + Random.insideUnitCircle * 0.05f, new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.7f)), i == 0 ? KasaneCoinRim : KasaneWeightGlow, Random.Range(0.025f, 0.045f), Random.Range(0.3f, 0.45f));
        }

        // ---------------------------------------------------------------- moments with a cue of their own

        /// <summary>
        /// The sickle's own tell for the cut that comes next: pink ticks run in to its point while it is held, and it catches the light. The Overhead Hook, and Ledger Step's cut.
        /// </summary>
        public void KasaneSickleCuts(Fighter f)
        {
            var w = KasaneNext(f);
            if (w != null && KasaneBlade(w)) KasaneSickleTell(f, w, Mathf.Max(f.MoveTime, w.from - 26f));
        }

        /// <summary>
        /// Ledger Fang: the sickle glints by his ear before the first cut, as his tip says (the second glint, behind his knee, has the cue <see cref="KasaneAbilities.FangLowCue"/>), and each cut
        /// is underlined.
        /// </summary>
        public void KasaneLedgerFang(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || m.hits.Count == 0) return;
            KasaneGlint(f, m.hits[0], m.hits[0].from - 12f, m.hits[0].from - 3f, 0.34f, "KasaneFangGlint");
            KasaneLedgerRules(f);
        }

        /// <summary>Garnishment's haul: the pull runs along the chain he is drawn with, from the weight to his fist, whoever is on the hook.</summary>
        void KasaneHaulIn(Fighter f, float frames)
        {
            float from = f.MoveTime;
            KasaneRide("KasaneHaul", MeshKit.Alpha, Order + 50, f, from, from + frames, (rib, t) =>
            {
                if (KasaneAnchors.Weight(f, out var fist, out var weight)) KasaneTicksArt(rib, weight, fist, Mathf.Repeat((t - from) / 7f, 1f), 3, 0.115f, KasaneCoinRim);
            });
        }

        /// <summary>The third cast is still to come and he has already opened the seal: his left fist burns red for as long as it takes to look at the floor.</summary>
        void KasaneOrder(Fighter f)
        {
            float from = f.MoveTime;
            KasaneRide("KasaneOrder", MeshKit.Alpha, Order + 63, f, from, from + 10f, (rib, t) => KasaneGlintArt(rib, KasaneAnchors.ChainFist(f), 0.3f * Mathf.Sin((t - from) / 10f * Mathf.PI), 45f, UnguardableRed, false));
        }
    }
}
