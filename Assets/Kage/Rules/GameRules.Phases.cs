using System;

namespace Kage.Rules
{
    /// <summary>
    /// The two phases of Kage's weapons (docs/act3-design.md). A soldier takes the first before Act III, and a merchant sells the second.
    /// The values are what the save holds (<see cref="Equipped.phase"/>).
    /// </summary>
    public enum WeaponPhase
    {
        First = 1,
        Second = 2,
    }

    // Which weapon Kage holds where. Everything that asks what is in his hands asks HeldWeapon, never the save's slots.
    public static partial class GameRules
    {
        /// <summary>The road on which the soldier takes his weapons. Clearing it opens the second phase.</summary>
        public const string PreludeStageId = "interlude2.road";

        /// <summary>The weapon id of empty hands. Nobody owns or equips it.</summary>
        public const string BareHands = "fists";

        /// <summary>The weapons of the second phase, in the merchant's order.</summary>
        public static readonly string[] SecondPhaseWeapons =
        {
            "kannuki", "hibari", "tetsugan", "yamaneko", "shiranui", "kurokiba", "nisshoku", "ryujin", "tenkai",
        };

        /// <summary>The phase of a weapon. Every weapon that is not one of <see cref="SecondPhaseWeapons"/> is of the first.</summary>
        public static WeaponPhase PhaseOf(string weaponId)
        {
            return Array.IndexOf(SecondPhaseWeapons, weaponId) >= 0 ? WeaponPhase.Second : WeaponPhase.First;
        }

        /// <summary>The one phase whose weapons a stage takes: the second from Act III on, the first everywhere before it.</summary>
        public static WeaponPhase PhaseAt(string stageId)
        {
            return stageId.StartsWith("act3.", StringComparison.Ordinal) || stageId.StartsWith("act4.", StringComparison.Ordinal)
                || stageId.StartsWith("act5.", StringComparison.Ordinal) ? WeaponPhase.Second : WeaponPhase.First;
        }

        /// <summary>Whether weapons of a phase can be held in a stage. Only the menus (null) take both.</summary>
        public static bool StageAllows(string stageId, WeaponPhase phase)
        {
            return stageId == null || phase == PhaseAt(stageId);
        }

        /// <summary>The merchant sells the second phase once the prelude is cleared. Dev mode opens it at once.</summary>
        public static bool IsPhaseOpen(SaveData save, WeaponPhase phase)
        {
            return phase == WeaponPhase.First || save.devMode || IsStageComplete(save, PreludeStageId);
        }

        /// <summary>
        /// The weapon a phase remembers. For the second it is null while he owns none of them, and the merchant's first one he owns when none was
        /// chosen yet (dev mode's grants).
        /// </summary>
        public static string EquippedWeapon(SaveData save, WeaponPhase phase)
        {
            var e = save.equipped;
            if (phase == WeaponPhase.First) return e?.weapon ?? StarterWeaponId;
            if (IsOwnedSecond(save, e?.weapon2)) return e.weapon2;
            return Array.Find(SecondPhaseWeapons, id => IsOwnedSecond(save, id));
        }

        /// <summary>
        /// The weapon in Kage's hands in a stage, and the only answer to that question: the loadout, the fight, the sheets that are read for it and
        /// every retry ask here. From Act III on it is the second phase's, or <see cref="BareHands"/> while he owns none, and in the earlier acts the
        /// first's. In the menus (null) it is the weapon of the phase he last chose from.
        /// </summary>
        public static string HeldWeapon(SaveData save, string stageId = null)
        {
            if (stageId != null)
                return PhaseAt(stageId) == WeaponPhase.First ? EquippedWeapon(save, WeaponPhase.First) : EquippedWeapon(save, WeaponPhase.Second) ?? BareHands;
            string second = save.equipped?.phase == (int)WeaponPhase.Second ? EquippedWeapon(save, WeaponPhase.Second) : null;
            return second ?? EquippedWeapon(save, WeaponPhase.First);
        }

        /// <summary>
        /// Puts an owned weapon in its phase's slot; the other phase keeps its own. He holds it in the acts of its phase, and in the menus until he
        /// chooses from the other.
        /// </summary>
        static void EquipWeaponInPhase(SaveData save, string id)
        {
            var phase = PhaseOf(id);
            if (phase == WeaponPhase.First) save.equipped.weapon = id;
            else save.equipped.weapon2 = id;
            save.equipped.phase = (int)phase;
        }

        /// <summary>A loaded save's weapon slots: each holds an owned weapon of its own phase, the starter (first) or null (second) otherwise.</summary>
        static void RepairWeaponSlots(SaveData s)
        {
            var e = s.equipped;
            if (PhaseOf(e.weapon) != WeaponPhase.First || !Owns(s, GearKind.Weapons, e.weapon ?? "")) e.weapon = StarterWeaponId;
            if (!IsOwnedSecond(s, e.weapon2)) e.weapon2 = null;
            if (e.phase != (int)WeaponPhase.Second || e.weapon2 == null) e.phase = (int)WeaponPhase.First;
        }

        static bool IsOwnedSecond(SaveData save, string id)
        {
            return id != null && PhaseOf(id) == WeaponPhase.Second && save.owned != null && Owns(save, GearKind.Weapons, id);
        }
    }
}
