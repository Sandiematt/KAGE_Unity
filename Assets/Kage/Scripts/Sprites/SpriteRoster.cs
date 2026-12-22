using System.Collections.Generic;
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

        /// <summary>
        /// Kage's set with empty hands, for the fists and a broken katana (SAN-189). It borrows his unarmed clips from his own set, sheets
        /// and all.
        /// </summary>
        public const string KageBare = "kage_bare";

        /// <summary>The weapons Kage is drawn holding: his katanas. His part set draws him with any other blade, whole or broken (SAN-174).</summary>
        static readonly HashSet<string> KageKatanas = new() { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };

        /// <summary>Whose set draws a character: his own as a rule. Null for the characters who keep their part sets, set or no set.</summary>
        internal static string SetId(string id) => id switch
        {
            HollowTutorial.Id => HollowShade.Id,
            Raikon.Id or YoungKage.Id or YoungRem.Id or Akari.Id or Tsugumi.Id or Sayo.Id or
                Utsushi.Id or Kasane.Id or HollowWard.Id or HollowMimic.Id => null,
            _ => id,
        };

        /// <summary>The set of a character, or null when he is drawn by his part set.</summary>
        public static SpriteFighterSet Get(string characterId) =>
            SetId(characterId) is { Length: > 0 } id ? Resources.Load<SpriteFighterSet>(Folder + id) : null;

        /// <summary>
        /// The set that draws a fighter as he is armed now. <see cref="Fighter.RefreshSprites"/> asks again each time he takes up a weapon,
        /// and when it breaks or is whole again, so a rule about the weapon in his hands belongs here.
        /// </summary>
        public static SpriteFighterSet For(Fighter f)
        {
            string id = f.CharacterId;
            if (id == KageCharacter.Id)
            {
                if (EmptyHands(f)) id = KageBare;
                else if (!KatanaInHand(f)) return null;
            }
            // A stage has its sets ready, so a wave arrives, and a sword breaks, without reading any.
            return f.ctx?.StageSprites is StageSprites ready ? ready.Get(id) : Get(id);
        }

        /// <summary>Kage with nothing in his hands: the fists, or one of his katanas broken.</summary>
        internal static bool EmptyHands(Fighter f) =>
            f.CharacterId == KageCharacter.Id && (!f.HasBlade || (f.SwordBroken && KageKatanas.Contains(f.WeaponId)));

        /// <summary>Kage with one of his katanas, whole.</summary>
        internal static bool KatanaInHand(Fighter f) => f.CharacterId == KageCharacter.Id && !f.SwordBroken && KageKatanas.Contains(f.WeaponId);
    }
}
