using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// The seven clips of KageCombat that Kage's sets of weapons borrow, as they were drawn before his sheets went bald (Art/Sprites/KageLent). Raiko no Tachi's
    /// set and the yari's stay as they were made, hair and all, so they go on showing these, to the pixel, and wear no gear. Written with KageCombat's own set
    /// (SpriteSheetImport.BuildSome), found by <see cref="SpriteFighterSet"/>, loaded and let go with the set that needs it.
    /// </summary>
    public sealed class SpriteLent : ScriptableObject
    {
        /// <summary>Its name under Content/Sprites, and in its address.</summary>
        public const string Asset = "kage_lent";
        /// <summary>The manifest of the old sheets, and their slices.</summary>
        public TextAsset timing;
        public Sprite[] sprites;
    }
}
