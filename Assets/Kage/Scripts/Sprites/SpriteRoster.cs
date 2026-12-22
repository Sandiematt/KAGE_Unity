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

        /// <summary>The weapons Kage is drawn with: his katanas. His part set draws him with any other, and bare-handed (SAN-174).</summary>
        static readonly HashSet<string> KageKatanas = new() { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };

        /// <summary>
        /// The closest clip for each of Kage's moves that has none yet. A clip whose manifest names the move goes first, so a new drawing
        /// replaces its line here by itself. His dodge straight back needs no line: <see cref="SpriteBridge"/> holds the guard for everyone.
        /// </summary>
        static readonly Dictionary<string, string> KageStandIns = new()
        {
            ["uppercut"] = "PalmStrike2", ["airPunch"] = "PalmStrike2", ["groundPound"] = "PalmStrike2",
            ["sweep"] = "DropKick",
            ["throw"] = "ShadowPalmBurst", ["throwWhiff"] = "ShadowPalmBurst",
            ["kunai"] = "PalmStrike1",
            ["kagetsu.iaiCounter"] = "LightCut1", ["shizuka.iaiCounter"] = "LightCut1",
            ["shizuka.nukitsuke"] = "LightCut1", ["shizuka.kiriage"] = "LightCut3", ["shizuka.tsuki"] = "Thrust",
            ["shizuka.noto"] = "SpinSlashHigh",
        };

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
            if (f.CharacterId == KageCharacter.Id && !KatanaInHand(f)) return null;
            // A stage has its sets ready, so a wave arrives without reading any.
            return f.ctx?.StageSprites is StageSprites ready ? ready.Get(f.CharacterId) : Get(f.CharacterId);
        }

        /// <summary>Kage with one of his katanas, whole.</summary>
        internal static bool KatanaInHand(Fighter f) => f.CharacterId == KageCharacter.Id && !f.SwordBroken && KageKatanas.Contains(f.WeaponId);

        /// <summary>The id of the clip that stands in for a move no clip of the character's set names, or null.</summary>
        public static string StandIn(string characterId, string moveId) =>
            characterId == KageCharacter.Id && KageStandIns.TryGetValue(moveId, out var clip) ? clip : null;
    }
}
