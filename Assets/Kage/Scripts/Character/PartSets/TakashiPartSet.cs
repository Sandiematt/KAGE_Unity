using UnityEngine;

namespace Kage
{
    /// <summary>Takashi's skeleton, without a cut-out: his sprite set draws him (Tools/kage_combat/characters/takashi.py), as Raikon's does Raikon. The colours are those of his painting.</summary>
    public sealed class TakashiPartSet : IPartSet
    {
        public static readonly Color Gold = KMath.Hex("#DFAC4F"), Bone = KMath.Hex("#FFF8EC"), Ink = KMath.Hex("#1A1419"), Crimson = KMath.Hex("#A61D2F"), Edge = KMath.Hex("#E8B854"), Hamon = KMath.Hex("#F4F6F8");
        public string Id => Takashi.Id;

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Skeleton("TAKASHI");
            d.scarf = false;
            return d;
        }
    }
}
