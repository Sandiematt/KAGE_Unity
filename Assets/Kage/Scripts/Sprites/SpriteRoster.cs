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

        // Only the permanent part sets are excluded. New sprite sets need no registration.
        internal static string SetId(string id) => id switch
        {
            HollowTutorial.Id => HollowShade.Id,
            Raikon.Id or YoungKage.Id or YoungRem.Id or Akari.Id or Tsugumi.Id or Sayo.Id or
                Utsushi.Id or Kasane.Id or HollowWard.Id or HollowMimic.Id => null,
            _ => id,
        };

        // Keep the weapon decision in For. Only its synchronous lookup reads this fight's prepared sets.
        static StageSprites _reading;

        internal static SpriteFighterSet ForStage(Fighter f)
        {
            var previous = _reading;
            _reading = f.ctx.StageSprites;
            try { return For(f); }
            finally { _reading = previous; }
        }

        /// <summary>The set of a character, or null when he is drawn by his part set.</summary>
        public static SpriteFighterSet Get(string characterId)
        {
            if (_reading != null) return _reading.Get(characterId);
            string id = SetId(characterId);
            return string.IsNullOrEmpty(id) ? null : Resources.Load<SpriteFighterSet>(Folder + id);
        }

        /// <summary>
        /// The set that draws a fighter as he is armed now. <see cref="Fighter.RefreshSprites"/> asks again each time he takes up a weapon,
        /// so a rule about the weapon in his hands (Kage's: katana or bare hands only) belongs here.
        /// </summary>
        public static SpriteFighterSet For(Fighter f) => Get(f.CharacterId);
    }
}
