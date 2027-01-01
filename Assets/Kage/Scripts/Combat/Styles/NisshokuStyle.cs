using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nisshoku, the eclipse crescents (docs/weapon-moves/nisshoku.md). It wins by turning from moon to sun: each quick moon blow that lands stores a charge, two at the most, and each slow sun blow
    /// that lands spends one. That blow is half as strong again, throws the foe up whatever it does by itself, and the foe is sure to bounce once when it comes down, once in a combo. Two charges and a
    /// blow of both crescents are the Total Eclipse (Fighter.Nisshoku.cs). And the moon leaves his hand: a hold of Weapon sends it out (NisshokuMoves.Moon.cs).
    /// <para>
    /// Back + Weapon is a moon blow that carries him away, so it keeps the charge. A clean hit taken, a throw or a new round clears them (Fighter.Style.Hooks.cs). A sun blow without a
    /// charge is an ordinary one, and a guarded one spends nothing. Out of a blow of the moon that landed he may dash, out of one of the sun he may not.
    /// </para>
    /// </summary>
    public static class NisshokuStyle
    {
        /// <summary>What a spent charge makes of a blow's damage.</summary>
        public const float Spent = 1.5f;

        public static WeaponStyle Build()
        {
            var style = Rules();
            style.buildMoves = twin =>
            {
                var moves = new NisshokuMoves((TwinMoves)twin);
                style.cancels = Turns(moves);
                // the button still down after a tap would be up: not a hook or a wheel, but the moon goes out. Only when it is in his hand
                style.holds = new[]
                {
                    new HoldBlow { moveId = NisshokuMoves.HookId, at = 4, most = 7, into = moves.orbit, when = HasMoon },
                    new HoldBlow { moveId = NisshokuMoves.ShoulderId, at = 7, most = 5, into = moves.orbit, when = HasMoon },
                };
                return moves;
            };
            return style;
        }

        static bool HasMoon(Fighter f) => !f.MoonAway;

        static WeaponStyle Rules() => new()
        {
            weaponId = "nisshoku", name = "Wax and Wane", summary = "The quick moon stores charges, the slow sun spends them for a bouncing launch. Hold Weapon to send the moon out wheeling; Weapon again shuts the two on whatever is between.",
            bladeLength = NisshokuMoves.BladeLength,
            moveMul = 1.04f, dashMul = 1.06f, levelSpeed = 0.6f, committed = true,
            dashCancelOnHit = true, dashCancelMoves = NisshokuMoves.Moon,
            look = new WeaponLook("#f6a22c", "#f3f7ff", "#14122a"),       // the sun's gold, the moon's light, the night between them
            chargeMoves = NisshokuMoves.Moon,
            chargeMax = 2,
            chargeSpends = new[]
            {
                Throws(NisshokuMoves.UpperId, 0.7f, 7.4f),              // high enough for the eclipse to meet him on the way down
                Throws(NisshokuMoves.LaunchId, 0.6f, 8f),
                Throws(NisshokuMoves.ShoulderId, 1.6f, 6.4f),
                Throws(NisshokuMoves.FlareId, 0.6f, 7.2f),
                Throws(NisshokuMoves.PressId, 1.4f, 6.2f),
            },
        };

        /// <summary>The sun spends the charge: away and up, metres a second.</summary>
        static ChargeSpend Throws(string moveId, float away, float up) => new() { moveId = moveId, damage = Spent, launch = new Vector2(away, up), bounce = true };

        /// <summary>
        /// With two charges, Weapon after a moon is no longer the sun but both: the Crossing Eclipse, from the frame <paramref name="moves"/> let the next blow in. A held direction still goes its way.
        /// And in the air a swat that landed goes on into the Orbit Kick, and that into the dive.
        /// </summary>
        static StyleCancel[] Turns(NisshokuMoves moves)
        {
            static StyleCancel Full(MoveDef from, MoveDef into) => new() { moveId = from.id, button = Btn.S, from = from.cancelFrom, when = CancelWhen.FullCharge, into = into };
            return new[]
            {
                Full(moves.hook, moves.eclipse), Full(moves.ankle, moves.eclipse), Full(moves.tap, moves.eclipse), Full(moves.dip, moves.eclipse), Full(moves.au, moves.eclipse),
                new StyleCancel { moveId = moves.swat.id, button = Btn.K, from = moves.swat.hits[0].to + 1, into = moves.airKick },
                new StyleCancel { moveId = moves.airKick.id, button = Btn.S, from = moves.airKick.hits[0].to + 1, into = moves.dive },
            };
        }
    }
}
