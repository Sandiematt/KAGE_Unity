using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's skeleton, without a cut-out: his sprite set draws him (Tools/kage_combat/characters/corrupted_rem.py), as Takashi's does Takashi. Until it is built Young Rem's stands in for it
    /// (<see cref="SpriteRoster.SetId"/>). The colours are the ones his fight is read by: lavender-white steel can be parried, magenta stops for nothing.
    /// </summary>
    public sealed class CorruptedRemPartSet : IPartSet
    {
        public static readonly Color Steel = KMath.Hex("#F1DEFF"), Claw = KMath.Hex("#FF4FD8"), Violet = KMath.Hex("#C79BFF"), Ink = KMath.Hex("#1B102E");
        public string Id => CorruptedRem.Id;

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Skeleton("CORRUPTED REM");
            d.scarf = false;
            return d;
        }
    }
}
