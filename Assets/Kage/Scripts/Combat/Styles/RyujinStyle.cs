using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-moves/ryujin.md): it wins by catching a landing. Fork Intercept (<see cref="RyujinMoves.Fork"/>) that meets a foe on his way down
    /// (<see cref="Fighter.IsFalling"/>: out of a launch, a jump or off a ledge) holds him between the horns, and Weapon then opens <see cref="RyujinMoves.Claim"/>. On a foe who
    /// stands or still rises the same blow only pushes, and no thrust ever catches. The two sweeps throw a foe up, and once one has landed any Weapon press is the fork: pressed at once it
    /// comes while he rises, and only a press that waits for him catches.
    /// <para>It is slow and long. A foe inside the fork is hit by its shaft at most, for less.</para>
    /// </summary>
    public static class RyujinStyle
    {
        /// <summary>Metres from the guard point to the middle point of the fork, and from the left fist in the stance back to the right one on the butt. With the 0.08 between them: 1.40.</summary>
        public const float Reach = 0.81f, Butt = 0.51f;

        /// <summary>The frames from which a sweep that landed can be cut short into the fork, and a catch into the thrust.</summary>
        public const int AfterProngs = 19, AfterSweep = 17, AfterCatch = 15;

        public static WeaponStyle Build() => new()
        {
            weaponId = "ryujin", name = "Dragon Fork", summary = "Longest reach: catch a falling foe between the horns to link a grounded thrust; keep foes off the shaft.",
            bladeLength = Reach,
            moveMul = 0.94f,
            innerZone = 0.45f, innerDamage = 0.7f,                      // the shaft, not the horns
            parryPush = 1.5f,                                           // a parry puts the foe back out where the fork is
            look = new WeaponLook("#9a3df0", "#fff0c4", "#2a1044"),     // the violet of the horns, their ivory heart, the dark of the braid
            catchMoves = new[] { RyujinMoves.ForkId },
            catchKb = new Vector2(0.1f, 1.6f),                         // not knocked off: the horns hold him (RyujinMoves.Fighter.cs)
            cancels = new[]
            {
                After(RyujinMoves.ProngsId, AfterProngs), After(RyujinMoves.SweepId, AfterSweep),
                new StyleCancel { moveId = RyujinMoves.ForkId, button = Btn.S, from = AfterCatch, when = CancelWhen.CaughtFalling, into = RyujinMoves.Claim },
            },
            buildMoves = spear => new RyujinMoves((SpearMoves)spear),
        };

        static StyleCancel After(string sweep, int from) => new() { moveId = sweep, button = Btn.S, from = from, when = CancelWhen.Landed, into = RyujinMoves.Fork };
    }
}
