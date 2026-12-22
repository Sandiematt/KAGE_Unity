using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which fighters are drawn from sprites (ADR-0015). A set saved as Resources/Sprites/(character id) is all it takes: no scene or
    /// character data names it. Nothing here holds a set, so its sheets can be unloaded once no fighter shows them.
    /// </summary>
    public static class SpriteRoster
    {
        public const string Folder = "Sprites/";

        /// <summary>The set of a character, or null when he is drawn by his part set.</summary>
        public static SpriteFighterSet Get(string characterId) =>
            string.IsNullOrEmpty(characterId) ? null : Resources.Load<SpriteFighterSet>(Folder + characterId);

        /// <summary>
        /// The set that draws a fighter as he is armed now. <see cref="Fighter.RefreshSprites"/> asks again each time he takes up a weapon,
        /// so a rule about the weapon in his hands (Kage's: katana or bare hands only) belongs here.
        /// </summary>
        public static SpriteFighterSet For(Fighter f) => Get(f.CharacterId);
    }
}
