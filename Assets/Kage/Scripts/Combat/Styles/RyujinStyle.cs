using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-moves/ryujin.md): a storm lancer. Two metres of iron that he hauls up, holds and sends; all of the shaft strikes at full damage, and the points, the outer
    /// <see cref="WeaponStyle.tipZone"/> of it, do <see cref="WeaponStyle.tipDamage"/> times as much, with lightning. Fork Intercept (<see cref="RyujinMoves.fork"/>) draws in and catches any foe off the
    /// ground (<see cref="WeaponStyle.catchAnyAir"/>) and goes on into the impale by itself (RyujinMoves.Fighter.cs). And he throws it: Forward or Back + Weapon held (RyujinMoves.Trident.cs).
    /// </summary>
    public static class RyujinStyle
    {
        /// <summary>Metres from the guard point to the middle point of the fork, and from the left fist in the stance back to the right one on the butt. With the 0.08 between them: 1.40.</summary>
        public const float Reach = 0.81f, Butt = 0.51f;

        public static WeaponStyle Build()
        {
            var style = Rules();
            style.buildMoves = spear =>
            {
                var moves = new RyujinMoves((SpearMoves)spear);
                // both begin with the trident drawn back: with the button still down it is not a thrust or a blow of the butt but the throw
                style.holds = new[]
                {
                    new HoldBlow { moveId = moves.impale.id, at = 8, most = 5, into = moves.harpoon, when = CanThrow },
                    new HoldBlow { moveId = RyujinMoves.ButtId, at = 7, most = 5, into = moves.harpoon, when = CanThrow },
                };
                return moves;
            };
            return style;
        }

        static bool CanThrow(Fighter f) => !f.TridentAway;

        static WeaponStyle Rules() => new()
        {
            weaponId = "ryujin", name = "Dragon Fork",
            summary = "Slow sweeps that own the space, and points that strike hardest. Hold Forward and Weapon to throw it: then Weapon calls it back through them, and Forward and Weapon puts you there.",
            bladeLength = Reach,
            moveMul = 0.92f, levelSpeed = 0.3f, committed = true,
            tipZone = 1f - RyujinMoves.Horns, tipDamage = 1.3f,
            parryPush = 1.5f,                                           // a parry puts the foe back out where the fork is
            look = new WeaponLook("#9a3df0", "#fff0c4", "#2a1044"),     // the violet of the horns, their ivory heart, the dark of the braid
            catchMoves = new[] { RyujinMoves.ForkId },
            catchAnyAir = true,
            catchKb = new Vector2(0.1f, 1.6f),                         // not knocked off: the horns hold him
        };
    }
}
