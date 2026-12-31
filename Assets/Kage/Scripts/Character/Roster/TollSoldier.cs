using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Order officer at the Act III fortress toll (SAN-316): stops Kage on the prelude road and takes his first-phase weapons.
    /// A speaker, not a fighter (<see cref="CharacterFlags.NonFighter"/>): no hurt circles, never targeted, and a fight refuses to
    /// spawn him. Drawn from the Fortress Guard's part set with a light-yellow officer's sash and one mark of rank
    /// (<see cref="TollSoldierPartSet"/>), with standing and talking poses in <see cref="PreludePoses"/>.
    /// </summary>
    public static class TollSoldier
    {
        public const string Id = "toll_soldier";

        /// <summary>Act III light-yellow accent for his officer's sash and rank mark.</summary>
        public static readonly Color RankYellow = KMath.Hex("#E8C766");

        public static CharacterDef Def()
        {
            return new CharacterDef
            {
                id = Id,
                displayName = "Toll Officer",
                title = "Order of Silence",
                partSet = Id,
                flags = CharacterFlags.NonFighter,
                colors = new FighterColors(RankYellow, Color.white, OrderPalette.Lacquer),
                hurt = new List<HurtDef>(),
                aiProfile = "none",
            };
        }
    }
}
