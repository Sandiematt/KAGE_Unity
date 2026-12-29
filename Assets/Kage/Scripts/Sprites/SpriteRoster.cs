using System.Collections.Generic;
using System.Linq;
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

        /// <summary>
        /// Kage's set for each of his katanas. Kagetsu and Shizuka have a blade, a grip and a scabbard of their own design, so each has its sheets of
        /// every clip: the sword shows at his hip where it is not in his hand. The others are drawn as his plain one.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> KageKatanas = new Dictionary<string, string>
        {
            ["mumei"] = KageCharacter.Id, ["kagetsu"] = "kage_kagetsu", ["shizuka"] = "kage_shizuka", ["shinsen"] = KageCharacter.Id,
            ["mugen_no_ha"] = KageCharacter.Id,
        };

        /// <summary>
        /// Kage's set for each weapon that is not a katana. Each borrows the clips that show no weapon from his own set. One that is not built
        /// yet leaves him to his part set.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> KageWeapons = new Dictionary<string, string>
        {
            ["tsubame"] = "kage_tsubame", ["onikiri"] = "kage_onikiri", ["iwakudaki"] = "kage_iwakudaki", ["mizuchi"] = "kage_mizuchi",
            ["nichirin"] = "kage_nichirin", ["yamigama"] = "kage_yamigama", ["raiko_no_tachi"] = "kage_tachi",
            ["vanguard_yari"] = "kage_yari",        // Shiden's, which he can only be lent
        };

        /// <summary>
        /// The sets drawn with his hair on, spiked as it always was: Raiko no Tachi's and Shiden's yari's. Their sheets and assets stay as they are. Gear needs
        /// his bald drawings, so he wears none with these weapons, and the clips they borrow are the old drawings too (<see cref="SpriteLent"/>).
        /// </summary>
        public static readonly IReadOnlyCollection<string> WithHair = new HashSet<string> { "KageTachi", "KageYari" };

        /// <summary>The stance of the brothers' sets in which they have nothing in their hands ("Idle@bare").</summary>
        public const string EmptyHanded = "bare";

        internal static bool DrawnWithHair(SpriteFighterSet set) => WithHair.Contains(set.Library.id);

        /// <summary>His sets beside his plain katana's and his empty-handed one: a folder of sheets each.</summary>
        public static IEnumerable<string> KageSets => KageKatanas.Values.Concat(KageWeapons.Values).Where(id => id != KageCharacter.Id).Distinct();

        /// <summary>The set that draws Kage with a weapon whole in his hands. Null for a weapon no set shows: a foe's but for the yari, or young Kage's bokken.</summary>
        internal static string KageSet(string weaponId) =>
            weaponId == null ? null
            : KageKatanas.TryGetValue(weaponId, out string katana) ? katana
            : KageWeapons.TryGetValue(weaponId, out string id) ? id
            : WeaponFamilies.FamilyIdOf(weaponId) == WeaponFamilies.Fists ? KageBare : null;

        /// <summary>One of Kage's sets, which a change of weapon can ask for: his katana's, his empty-handed one or another weapon's.</summary>
        public static bool IsKages(string set)
        {
            if (set == KageCharacter.Id || set == KageBare) return true;
            foreach (string id in KageSets) if (id == set) return true;
            return false;
        }

        /// <summary>
        /// Whose set draws a character: his own as a rule. Null for Akari, who keeps her part set, set or no set. Young Kage and young Rem have theirs since 2026-12-29.
        /// </summary>
        internal static string SetId(string id) => id switch
        {
            HollowTutorial.Id => HollowShade.Id,
            Akari.Id => null,
            _ => id,
        };

        /// <summary>
        /// Act II's own sprite fighters. What reads their drawing and not the hidden rig asks this first, because Act I's fighters and Kage keep what they had:
        /// the picture in the HUD medal, the contact shadow and the ash of a body that dissolves, and the trail of the left hand's weapon.
        /// </summary>
        internal static bool IsActTwos(string id) => id is Tsugumi.Id or Sayo.Id or Utsushi.Id or Kasane.Id or HollowWard.Id or HollowMimic.Id;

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
                id = EmptyHands(f) ? KageBare : KageSet(f.WeaponId);
                if (id == null) return null;
            }
            // A stage has its sets ready, so a wave arrives, and a sword breaks, without reading any.
            var set = f.ctx?.StageSprites is StageSprites ready ? ready.Get(id) : Get(id);
            // rather read late than drawn with the weapon that stands in the foe
            if (set == null && f.WeaponLeftShown) set = Get(id);
            if (set == null) Missing(id, f);
            // the brothers have both halves of their spar in one set: once the bokken are down, the clips without one
            else if (f.HandsOnly) set = set.InStance(EmptyHanded);
            return set;
        }

        static readonly HashSet<string> Missed = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Missed.Clear();

        // Measured resident VRAM per set (MiB): BC7 colour (1 B/px) + BC4 depth (0.5 B/px, half-res), own sheets only.
        // Sets that borrow clips from KageCombat (kage) add BorrowedFromKageMiB when kage is not already resident.
        const long MiB = 1024L * 1024L;
        static readonly Dictionary<string, int> OwnSizeMiB = new()
        {
            [KageCharacter.Id] = 496, [KageBare] = 109,
            ["kage_kagetsu"] = 463, ["kage_shizuka"] = 484, ["kage_tsubame"] = 191, ["kage_onikiri"] = 206,
            ["kage_mizuchi"] = 356, ["kage_nichirin"] = 335, ["kage_yamigama"] = 392, ["kage_iwakudaki"] = 390,
            ["kage_tachi"] = 353, ["kage_yari"] = 386,
            ["hollow_shade"] = 149, ["hollow_flicker"] = 91, ["hollow_husk"] = 140,
            ["hollow_mimic"] = 185, ["hollow_ward"] = 311,
            ["order_footman"] = 88, ["order_runner"] = 76, ["order_chainthrower"] = 70,
            ["order_shieldbearer"] = 138, ["order_ironclad"] = 122,
            ["kuroe"] = 394, ["garan"] = 704, ["hisame"] = 321, ["shiden"] = 569, ["raikon"] = 999,
            ["tsugumi"] = 659, ["sayo"] = 632, ["utsushi"] = 579, ["kasane"] = 827,
            ["young_kage"] = 206, ["young_rem"] = 200,
        };

        static readonly Dictionary<string, int> BorrowedFromKageMiB = new()
        {
            [KageBare] = 201,
            ["kage_tsubame"] = 86, ["kage_onikiri"] = 86, ["kage_mizuchi"] = 86,
            ["kage_nichirin"] = 86, ["kage_yamigama"] = 86, ["kage_iwakudaki"] = 86,
        };

        /// <summary>Estimated VRAM bytes that loading <paramref name="setId"/> adds, given whether Kage's plain set is already resident.</summary>
        internal static long EstimatedBytes(string setId, bool kageResident = false)
        {
            if (string.IsNullOrEmpty(setId)) return 0;
            int own = OwnSizeMiB.TryGetValue(setId, out int mb) ? mb : 350;
            int extra = !kageResident && BorrowedFromKageMiB.TryGetValue(setId, out int bor) ? bor : 0;
            return (own + extra) * MiB;
        }

        /// <summary>A fighter whose set is not built is drawn by his part set, and the log says so once. Raikon's draws nothing.</summary>
        static void Missing(string id, Fighter f)
        {
            if (id == Raikon.Id)
                Debug.LogError($"Missing sprite set Resources/{Folder}{id}.asset. Raikon has no drawn parts and will fight unseen.", f);
            else if (SetId(id) != null && Missed.Add(id))
                Debug.LogWarning($"No sprite set for {f.CharacterId} (Resources/{Folder}{id}.asset is not built, or this stage did not read it): the old cut-out is shown.", f);
        }

        /// <summary>Kage with nothing in his hands: the fists, one of his weapons broken, or left in the foe he finished with it.</summary>
        internal static bool EmptyHands(Fighter f) =>
            f.CharacterId == KageCharacter.Id && (!f.HasBlade || ((f.SwordBroken || f.WeaponLeftShown) && KageSet(f.WeaponId) != null));

        /// <summary>Kage with one of his katanas, whole.</summary>
        internal static bool KatanaInHand(Fighter f) => f.CharacterId == KageCharacter.Id && !f.SwordBroken && f.WeaponId != null && KageKatanas.ContainsKey(f.WeaponId);

        /// <summary>Kage with any weapon he has a drawing for, whole.</summary>
        internal static bool WeaponInHand(Fighter f) => f.CharacterId == KageCharacter.Id && !EmptyHands(f) && KageSet(f.WeaponId) != null;
    }
}
