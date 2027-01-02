using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's skeleton, without a cut-out: his sprite set draws him (Tools/kage_combat/characters/corrupted_rem.py), as Takashi's does Takashi. Until it is built Young Rem's stands in for it
    /// (<see cref="SpriteRoster.SetId"/>). The colours are the ones his fight is read by: pale lavender-white can be guarded and parried, magenta stops for nothing, ivory is where nothing strikes. The rest is his: orchid, amethyst, necrotic violet, indigo, and the black of the abyss.
    /// </summary>
    public sealed class CorruptedRemPartSet : IPartSet
    {
        public static readonly Color Pale = KMath.Hex("#F1DEFF"), Doom = KMath.Hex("#FF4FD8"), Safe = KMath.Hex("#FAF6F3"), Orchid = KMath.Hex("#D8B4FE"), Amethyst = KMath.Hex("#A855F7"), Necrotic = KMath.Hex("#6D28D9"),
            Indigo = KMath.Hex("#2E0F4F"), Abyss = KMath.Hex("#08040C");
        public string Id => CorruptedRem.Id;

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Skeleton("CORRUPTED REM");
            d.scarf = false;
            return d;
        }
    }
}
