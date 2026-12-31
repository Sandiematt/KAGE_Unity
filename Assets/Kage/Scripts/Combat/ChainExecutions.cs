using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The rules of Kage's chained executions (docs/chain-executions.md): a mini-boss he finishes dies by one fast kill of the weapon in his hands, and an
    /// attack button about the lethal blow takes him straight to the next foe in reach, one kill flowing into the other. Mini-bosses
    /// (<see cref="FinisherTier.MiniBoss"/>) and the Order's rank and file (<see cref="Takes"/>): never a sub-boss, a boss or a brother in the spar. Who can be next and which kill it is are decided
    /// here; what happens on each frame is Fighter.ChainExecution.cs, the kills are Finishers.Chain.cs, and the numbers <see cref="ChainExecutionTuning"/>.
    /// </summary>
    public static class ChainExecutions
    {
        static ChainExecutionTuning T => Tuning.Get<ChainExecutionTuning>();

        public static bool Enabled => T.enabled;

        /// <summary>
        /// Who dies in a chain: a mini-boss, and since 2026-12-31 the rank and file of the Order too (<see cref="ChainExecutionTuning.ordinaryFoes"/>), without whom Checkpoint Row had no
        /// chain at all. They are no mini-bosses for it: they get no finisher alone, and no place of a mini-boss in a fight. The tutorial's Hollow falls as the lesson has it.
        /// </summary>
        public static bool Takes(Fighter foe) => foe != null && !foe.isPlayer &&
            (Finishers.TierOf(foe) == FinisherTier.MiniBoss || (T.ordinaryFoes && foe.CharacterId is OrderFootman.Id or OrderRunner.Id or OrderGuard.Id));

        /// <summary>
        /// The weapon family he kills with now: that of the weapon whole in his hands, else his fists. A second-phase weapon has no kill of its own yet, and its
        /// family's would show another weapon: his fists too.
        /// </summary>
        public static string FamilyOf(Fighter kage) =>
            kage == null || kage.SwordBroken || kage.WeaponLeft || kage.HandsOnly || kage.Family == null ||
            GameRules.PhaseOf(kage.WeaponId) == WeaponPhase.Second ? WeaponFamilies.Fists : kage.Family.id;

        /// <summary>
        /// The kill for <paramref name="foe"/> as link <paramref name="link"/> of a chain, from 1: one of his weapon's that his set draws, never the last one
        /// again while there is another, on the fight's own random stream. With none drawn, one of his bare hands'. Null for who dies in no chain (<see cref="Takes"/>), and where
        /// neither is drawn (then the mixed finishers take it).
        /// </summary>
        public static FinisherDef For(Fighter kage, Fighter foe, int link)
        {
            if (!Enabled || kage == null || foe == null || foe.yields || !Takes(foe)) return null;
            var ids = Drawn(kage, FamilyOf(kage));
            if (ids.Count == 0) ids = Drawn(kage, WeaponFamilies.Fists);
            if (ids.Count == 0) return null;
            if (ids.Count > 1) ids.Remove(kage.LastChainFinisher);
            int pick = kage.ctx?.Random.Stream("finisher/" + kage.FighterId).Range(0, ids.Count) ?? 0;
            return Finishers.Execution(ids[pick], kage, foe, link);
        }

        /// <summary>
        /// The kill of <paramref name="foe"/> begins a chain: there is another it could go on to (<see cref="Follows"/>), or the tuning has him kill a lone mini-boss so as well. Otherwise
        /// the mixed finishers take a mini-boss, and a footman falls.
        /// </summary>
        public static bool Opens(Fighter kage, Fighter foe)
        {
            if (!Enabled || kage == null || foe == null) return false;
            return (T.openAlone && Finishers.TierOf(foe) == FinisherTier.MiniBoss) || Another(kage, foe);
        }

        /// <summary>There is somebody left to go on to when <paramref name="foe"/> is dead (<see cref="Follows"/>).</summary>
        public static bool Another(Fighter kage, Fighter foe)
        {
            if (kage != null) foreach (var other in kage.Targets) if (other != foe && Follows(kage, foe, other)) return true;
            return false;
        }

        /// <summary>
        /// <paramref name="other"/> may be the next after <paramref name="foe"/>: a living one of those a chain takes, in reach of either of the two, with little enough health. Whether it is on its feet is asked when
        /// it comes to it (<see cref="Eligible"/>): who lies on the floor as the first is killed may stand half a second later.
        /// </summary>
        /// <param name="beaten">Its last health has just been taken, by the blow that opened the chain.</param>
        public static bool Follows(Fighter kage, Fighter foe, Fighter other, bool beaten = false)
        {
            if (!Takes(other) || other.yields || (other.health <= 0f && !beaten) || other.state is FState.KO or FState.Intro || !kage.SameFloor(other)) return false;
            float x = other.Pos.x, far = Mathf.Abs(x - kage.Pos.x);
            if (foe != null) far = Mathf.Min(far, Mathf.Abs(x - foe.Pos.x));
            if (far > T.chainAcquireRange) return false;
            return other.health <= other.maxHealth * T.chainHealthThreshold || (T.chainGuardBroken && other.GuardBroken);
        }

        static List<string> Drawn(Fighter kage, string family)
        {
            var ids = new List<string>();
            foreach (string id in Finishers.TakedownsOf(family)) if (Finishers.Drawn(kage, id)) ids.Add(id);
            return ids;
        }

        /// <summary>
        /// True for a foe that can be the next of a chain now (<see cref="Takes"/>): on its feet on the deck, its own master, in reach, and with no more health than
        /// <see cref="ChainExecutionTuning.chainHealthThreshold"/>, or its guard broken.
        /// </summary>
        public static bool Eligible(Fighter kage, Fighter foe)
        {
            if (kage == null || foe == null || foe == kage || !Takes(foe)) return false;
            if (foe.yields || foe.Pinned || foe.Vanished || foe.IsBound || !foe.Grounded || foe.health <= 0f || foe.maxHealth <= 0f) return false;
            if (foe.state is FState.KO or FState.Down or FState.Thrown or FState.Launched or FState.Ultimate or FState.Intro or FState.Victory) return false;
            if (Mathf.Abs(foe.Pos.x - kage.Pos.x) > T.chainAcquireRange || !kage.SameFloor(foe)) return false;
            return foe.health <= foe.maxHealth * T.chainHealthThreshold || (T.chainGuardBroken && foe.GuardBroken);
        }

        /// <summary>
        /// The next victim for a stick held <paramref name="dx"/> (-1 left, 1 right): the nearest on that side. With the stick at rest, or toward a side where nobody
        /// is (a player holds it toward the one he is killing, and the other stands behind him), the nearest ahead of him, else the nearest behind. Never
        /// <paramref name="but"/>, whom he is killing.
        /// </summary>
        public static Fighter Acquire(Fighter kage, int dx, Fighter but)
        {
            Fighter best = null;
            bool bestAhead = false;
            float nearest = float.MaxValue;
            foreach (var foe in kage.Targets)
            {
                if (foe == but || !Eligible(kage, foe)) continue;
                float off = foe.Pos.x - kage.Pos.x, far = Mathf.Abs(off);
                bool ahead = off * kage.facing >= 0f;
                if (dx != 0)
                {
                    if (Mathf.Sign(off) != Mathf.Sign(dx)) continue;
                    ahead = true;
                }
                if (best != null && (ahead == bestAhead ? far >= nearest : bestAhead)) continue;
                (best, bestAhead, nearest) = (foe, ahead, far);
            }
            return best == null && dx != 0 ? Acquire(kage, 0, but) : best;
        }
    }
}
