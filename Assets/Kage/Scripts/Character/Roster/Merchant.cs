using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The travelling weapon merchant at the end of the Act III prelude road (SAN-316): sells Kage second-phase weapons after the
    /// Order takes his first-phase blades. A speaker, not a fighter (<see cref="CharacterFlags.NonFighter"/>): no hurt circles,
    /// never targeted, and a fight refuses to spawn him. His look is <see cref="MerchantPartSet"/>, his poses <see cref="PreludePoses"/>,
    /// and his roadside stall <see cref="MerchantStall"/>.
    /// </summary>
    public static class Merchant
    {
        public const string Id = "merchant";

        public static CharacterDef Def()
        {
            return new CharacterDef
            {
                id = Id,
                displayName = "Merchant",
                title = "Travelling Peddler",
                partSet = Id,
                flags = CharacterFlags.NonFighter,
                colors = new FighterColors(MerchantPalette.Scarf, MerchantPalette.ScarfLight, MerchantPalette.CoatDeep),
                hurt = new List<HurtDef>(),
                aiProfile = "none",
            };
        }
    }
}
