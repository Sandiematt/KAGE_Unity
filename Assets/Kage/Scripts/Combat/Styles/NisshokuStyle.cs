using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nisshoku, the eclipse crescents (docs/weapon-moves/nisshoku.md). It wins by alternating sun and moon: a moon blow that lands stores one charge, and the next sun blow that lands
    /// spends it. That blow is a quarter stronger, throws the foe up whatever it does by itself, and the foe is sure to bounce once when it comes down, once in a combo.
    /// <para>
    /// Back + Weapon is a moon blow that carries him away, so it keeps the charge. A clean hit taken, a throw or a new round clears it (Fighter.Style.Hooks.cs). A sun blow without a
    /// charge is an ordinary one, and a guarded one spends nothing.
    /// </para>
    /// </summary>
    public static class NisshokuStyle
    {
        /// <summary>What a spent charge makes of a blow's damage.</summary>
        public const float Spent = 1.25f;

        public static WeaponStyle Build() => new()
        {
            weaponId = "nisshoku", name = "Wax and Wane", summary = "Alternate the pair: a moon hit stores a charge for a bouncing sun launch, or disengage to keep it.",
            bladeLength = NisshokuMoves.BladeLength,
            look = new WeaponLook("#f6a22c", "#f3f7ff", "#14122a"),       // the sun's gold, the moon's light, the night between them
            chargeMoves = NisshokuMoves.Moon,
            chargeMax = 1,
            chargeSpends = new[]
            {
                Throws(NisshokuMoves.UpperId, 0.7f, 6.6f),              // high enough for the eclipse to meet him on the way down
                Throws(NisshokuMoves.LaunchId, 0.6f, 7.4f),
                Throws(NisshokuMoves.ShoulderId, 2.0f, 5.6f),
                Throws(NisshokuMoves.FlareId, 0.8f, 5.6f),
                Throws(NisshokuMoves.PressId, 1.8f, 5.2f),
            },
            buildMoves = twin => new NisshokuMoves((TwinMoves)twin),
        };

        /// <summary>The sun spends the charge: away and up, metres a second.</summary>
        static ChargeSpend Throws(string moveId, float away, float up) => new() { moveId = moveId, damage = Spent, launch = new Vector2(away, up), bounce = true };
    }
}
