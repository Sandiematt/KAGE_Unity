using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which fighters are drawn from sprites (ADR-0015). A set saved as Content/Sprites/(character id) is all it takes: no scene or
    /// character data names it. Nothing here holds a set, so its sheets can be unloaded once no fighter shows them.
    /// </summary>
    public static class SpriteRoster
    {
        /// <summary>What the address of every set begins with (<see cref="AddressableSprites"/>).</summary>
        public const string Folder = "Sprites/";

        /// <summary>
        /// Kage's set with empty hands, for the fists and a broken katana (SAN-189). It borrows his unarmed clips from his own set, sheets
        /// and all.
        /// </summary>
        public const string KageBare = "kage_bare";
        /// <summary>His clips for climbing, carrying and throwing, with every weapon put away (SAN-317). No set of its own: it lies beside whichever draws him (<see cref="Beside"/>).</summary>
        public const string KageClimb = "kage_climb";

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
        /// Kage's set for each weapon that is not one of his katanas. Each borrows the clips that show no weapon from his own set. One of the first phase that is
        /// not built leaves him to his part set, one of the second to a stand-in (<see cref="KageStandIns"/>).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> KageWeapons = new Dictionary<string, string>
        {
            ["tsubame"] = "kage_tsubame", ["onikiri"] = "kage_onikiri", ["iwakudaki"] = "kage_iwakudaki", ["mizuchi"] = "kage_mizuchi",
            ["nichirin"] = "kage_nichirin", ["yamigama"] = "kage_yamigama", ["raiko_no_tachi"] = "kage_tachi",
            ["vanguard_yari"] = "kage_yari",        // Shiden's, which he can only be lent
            // the second phase (docs/act3-design.md)
            ["kannuki"] = "kage_kannuki", ["hibari"] = "kage_hibari", ["tetsugan"] = "kage_tetsugan", ["yamaneko"] = "kage_yamaneko",
            ["shiranui"] = "kage_shiranui", ["kurokiba"] = "kage_kurokiba", ["nisshoku"] = "kage_nisshoku", ["ryujin"] = "kage_ryujin",
            ["tenkai"] = "kage_tenkai",
        };

        /// <summary>
        /// Who draws Kage with a second-phase weapon until its own set is built: the set of its family's nearest weapon of the first phase. Nothing is to be
        /// changed here when a set is finished. It takes over by existing (<see cref="Built"/>).
        /// </summary>
        static readonly Dictionary<string, string> KageStandIns = new()
        {
            [WeaponFamilies.Twin] = "kage_tsubame", [WeaponFamilies.Katana] = KageCharacter.Id, [WeaponFamilies.Cleaver] = "kage_onikiri",
            [WeaponFamilies.Spear] = "kage_mizuchi", [WeaponFamilies.Tachi] = "kage_tachi",
        };

        /// <summary>The weapons of <see cref="KageWeapons"/> that have to have a drawing of their own: a second-phase one from the day its set is built.</summary>
        public static IEnumerable<string> WeaponsWithASet =>
            KageWeapons.Where(w => GameRules.PhaseOf(w.Key) == WeaponPhase.First || Built(w.Value)).Select(w => w.Key);

        /// <summary>The stand-in for a weapon's set, or null: it has its own, or it is of the first phase.</summary>
        static string StandIn(string weaponId, string own) =>
            GameRules.PhaseOf(weaponId) == WeaponPhase.Second && !Built(own) && KageStandIns.TryGetValue(WeaponFamilies.FamilyIdOf(weaponId) ?? "", out string other) ? other : null;

        static readonly Dictionary<string, bool> BuiltSets = new();

        /// <summary>
        /// There is a set of this id. Where the list of sets can't be waited for and has not come yet, the answer is yes: the set is then asked for by name, and
        /// asked again once the list is in.
        /// </summary>
        internal static bool Built(string set)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return System.IO.File.Exists(AddressableSprites.Folder + set + ".asset");
#endif
            if (BuiltSets.TryGetValue(set, out bool built)) return built;
            if (!AddressableSprites.CatalogRead(wait: true)) return true;
            return BuiltSets[set] = AddressableSprites.Exists(AddressableSprites.Address(set));
        }

        /// <summary>
        /// The sets drawn with his hair on, spiked as it always was: Raiko no Tachi's and Shiden's yari's. Gear needs
        /// his bald drawings, so he wears none with these weapons, and the clips they borrow are the old drawings too (<see cref="SpriteLent"/>).
        /// </summary>
        public static readonly IReadOnlyCollection<string> WithHair = new HashSet<string> { "KageTachi", "KageYari" };

        /// <summary>The stance of the brothers' sets in which they have nothing in their hands ("Idle@bare").</summary>
        public const string EmptyHanded = "bare";
        /// <summary>Kage's Nisshoku while the moon wheels out there: the clips with the sun alone.</summary>
        public const string SunAlone = "sun";

        internal static bool DrawnWithHair(SpriteFighterSet set) => WithHair.Contains(set.Library.id);

        /// <summary>His sets beside his plain katana's and his empty-handed one: a folder of sheets each.</summary>
        public static IEnumerable<string> KageSets => KageKatanas.Values.Concat(KageWeapons.Values).Where(id => id != KageCharacter.Id).Distinct();

        /// <summary>
        /// The set that draws Kage with a weapon whole in his hands: for one of the second phase whose set is not built, its stand-in. Null for a weapon no set
        /// shows: a foe's but for the yari, or young Kage's bokken.
        /// </summary>
        public static string KageSet(string weaponId) =>
            weaponId == null ? null
            : KageKatanas.TryGetValue(weaponId, out string katana) ? katana
            : KageWeapons.TryGetValue(weaponId, out string id) ? StandIn(weaponId, id) ?? id
            : WeaponFamilies.FamilyIdOf(weaponId) == WeaponFamilies.Fists ? KageBare : null;

        /// <summary>One of Kage's sets, which a change of weapon can ask for: his katana's, his empty-handed one or another weapon's.</summary>
        public static bool IsKages(string set)
        {
            if (set == KageCharacter.Id || set == KageBare || set == KageClimb) return true;
            foreach (string id in KageSets) if (id == set) return true;
            return false;
        }

        /// <summary>
        /// Whose set draws a character: his own as a rule. Young Kage and young Rem have theirs since 2026-12-29, and Akari since 2026-12-30.
        /// </summary>
        internal static string SetId(string id) => id switch
        {
            HollowTutorial.Id => HollowShade.Id,
            CorruptedRem.Id when !Built(CorruptedRem.Id) => YoungRem.Id,        // the boy he was, until his own drawings are there
            _ => HollowEchoes.Original(id),         // an echo has no set of its own
        };

        /// <summary>
        /// Act II's own sprite fighters, and Act III's sub-bosses who are made as they are. What reads their drawing and not the hidden rig asks this first, because Act I's fighters and Kage keep what they had:
        /// the picture in the HUD medal, the contact shadow and the ash of a body that dissolves, and the trail of the left hand's weapon.
        /// </summary>
        internal static bool IsActTwos(string id) => id is Akari.Id or Tsugumi.Id or Sayo.Id or Utsushi.Id or Kasane.Id or HollowWard.Id or HollowMimic.Id or Gonryu.Id or Shizune.Id or Moro.Id or Nagi.Id or Soma.Id or Takashi.Id or CorruptedRem.Id;

        /// <summary>
        /// The set of a character, or null when he is drawn by his part set, for a caller without a <see cref="StageSprites"/>. Where the game can't wait for a file
        /// it is null too until the set has come in.
        /// </summary>
        public static SpriteFighterSet Get(string characterId) =>
            SetId(characterId) is { Length: > 0 } id ? AddressableSprites.Get(id) : null;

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
                if (f.WeaponId != null && KageWeapons.TryGetValue(f.WeaponId, out string own) && id != own && id != KageBare && Missed.Add(own))
                    Debug.Log($"{own} is not built: {id} stands in for it.", f);
            }
            // A stage has its sets ready, so a wave arrives, and a sword breaks, without reading any.
            var set = f.ctx?.StageSprites is StageSprites ready ? ready.Get(id) : Get(id);
            // rather read late than drawn with the weapon that stands in the foe
            if (set == null && f.WeaponLeftShown) set = Get(id);
            if (set == null) Missing(id, f);
            // the brothers have both halves of their spar in one set: once the bokken are down, the clips without one
            else if (f.HandsOnly) set = set.InStance(EmptyHanded);
            else if (f.MoonGoneShown) set = set.InStance(SunAlone);
            return set;
        }

        /// <summary>
        /// The set whose clips Kage borrows, whatever he is armed with: <see cref="KageClimb"/>, on a road that has it ready (<see cref="StageSprites.Needed"/>). Null elsewhere
        /// and for everybody else.
        /// </summary>
        internal static SpriteFighterSet Beside(Fighter f) => f.CharacterId == KageCharacter.Id ? f.ctx?.StageSprites?.Peek(KageClimb) : null;

        static readonly HashSet<string> Missed = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Missed.Clear();
            BuiltSets.Clear();
        }

        // Rounded up per set, no mipmaps. Desktop uses BC7/BC4, Android and WebGL use
        // ASTC 6x6 (16 bytes per block) and R8. Hair-on sets include their old KageLent clips.
        const long MiB = 1024L * 1024L;
        static readonly Dictionary<string, (int desktop, int mobile)> OwnSizeMiB = new()
        {
            [KageBare] = (21, 13),
            [KageClimb] = (56, 35),
            [KageCharacter.Id] = (99, 62),
            ["kage_iwakudaki"] = (83, 52),
            ["kage_kagetsu"] = (93, 57),
            ["kage_mizuchi"] = (71, 44),
            ["kage_nichirin"] = (67, 42),
            ["kage_onikiri"] = (41, 26),
            ["kage_shizuka"] = (97, 60),
            ["kage_tachi"] = (70, 32),
            ["kage_tsubame"] = (39, 24),
            ["kage_yamigama"] = (80, 50),
            ["kage_yari"] = (77, 34),
            ["akari"] = (198, 89),
            ["corrupted_rem"] = (170, 76),
            ["garan"] = (141, 63),
            ["gonryu"] = (178, 80),
            ["hisame"] = (64, 29),
            ["hollow_flicker"] = (18, 9),
            ["hollow_husk"] = (27, 12),
            ["hollow_mimic"] = (37, 17),
            ["hollow_shade"] = (31, 14),
            ["hollow_ward"] = (61, 28),
            ["kasane"] = (162, 73),
            ["kuroe"] = (79, 36),
            ["moro"] = (241, 107),
            ["nagi"] = (190, 85),
            ["order_breaker"] = (58, 26),
            ["order_chainthrower"] = (14, 7),
            ["order_footman"] = (18, 8),
            ["order_guard"] = (15, 7),
            ["order_halberdier"] = (51, 23),
            ["order_lamp"] = (50, 22),
            ["order_mirror"] = (21, 10),
            ["order_mute"] = (16, 8),
            ["order_ironclad"] = (23, 11),
            ["order_runner"] = (15, 7),
            ["order_shieldbearer"] = (27, 12),
            ["order_dancer"] = (25, 11),
            ["order_powder"] = (34, 16),
            ["order_stalker"] = (23, 11),
            ["raikon"] = (240, 107),
            ["sayo"] = (126, 56),
            ["shiden"] = (114, 51),
            ["shizune"] = (197, 88),
            ["soma"] = (188, 84),
            ["takashi"] = (355, 158),
            ["tsugumi"] = (131, 59),
            ["utsushi"] = (116, 52),
            ["young_kage"] = (42, 19),
            ["young_rem"] = (41, 19),
        };

        // A weapon of his that nobody has measured yet: as much as his largest, and the usual loan.
        static readonly (int desktop, int mobile) NewWeaponMiB = (99, 62), NewWeaponLoanMiB = (18, 11);

        static readonly Dictionary<string, (int desktop, int mobile)> BorrowedFromKageMiB = new()
        {
            [KageBare] = (42, 26),
            ["kage_iwakudaki"] = (18, 11),
            ["kage_mizuchi"] = (18, 11),
            ["kage_nichirin"] = (18, 11),
            ["kage_onikiri"] = (18, 11),
            ["kage_tsubame"] = (18, 11),
            ["kage_yamigama"] = (18, 11),
        };

        /// <summary>Additional texture bytes before the cache can inspect actual resident formats.</summary>
        internal static long EstimatedBytes(string setId, bool kageResident = false)
        {
            if (string.IsNullOrEmpty(setId)) return 0;
            if (!OwnSizeMiB.TryGetValue(setId, out var own))
            {
                if (!IsKages(setId)) return 350 * MiB;
                own = NewWeaponMiB;
            }
            var extra = kageResident ? default : BorrowedFromKageMiB.TryGetValue(setId, out var loan) ? loan : OwnSizeMiB.ContainsKey(setId) ? default : NewWeaponLoanMiB;
            return (PlatformQuality.Constrained ? own.mobile + extra.mobile : own.desktop + extra.desktop) * MiB;
        }

        /// <summary>A fighter whose set is not built is drawn by his part set, and the log says so once. Raikon's draws nothing.</summary>
        static void Missing(string id, Fighter f)
        {
            if (id == Raikon.Id)
                Debug.LogError($"Missing sprite set {AddressableSprites.Folder}{id}.asset. Raikon has no drawn parts and will fight unseen.", f);
            else if (SetId(id) != null && Missed.Add(id))
                Debug.LogWarning($"No sprite set for {f.CharacterId} ({AddressableSprites.Folder}{id}.asset is not built, or this stage did not read it): the old cut-out is shown.", f);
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
