using System;
using System.Linq;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The Armory's state and actions, with no Unity types: which tab and item are selected, and Buy, Upgrade and Equip through
    /// the rules (<see cref="GameRules.BuyItem"/>, <see cref="GameRules.UpgradeItem"/>, <see cref="GameRules.EquipItem"/>). A
    /// successful action is saved at once and announced; a refused one changes nothing. <see cref="View"/> is what the screen draws.
    /// </summary>
    public sealed class ArmoryController
    {
        readonly SaveData save;
        readonly Action<SaveData> persist;
        readonly Action changed;
        readonly Action<string, string> toast;
        readonly string stageId;
        string selected;

        /// <param name="stageId">The stage whose loadout the Armory was opened from; null from anywhere else.</param>
        public ArmoryController(SaveData save, Action<SaveData> persist, Action changed, Action<string, string> toast = null, string stageId = null)
        {
            this.stageId = stageId;
            Phase = GameRules.StageAllows(stageId, WeaponPhase.First)
                ? GameRules.PhaseOf(GameRules.HeldWeapon(save, stageId)) : WeaponPhase.Second;
            this.toast = toast ?? ((a, b) => { });
            this.save = save;
            this.persist = persist ?? (_ => { });
            this.changed = changed ?? (() => { });
        }

        public ArmoryTab Tab { get; private set; }
        public WeaponPhase Phase { get; private set; }
        public string CatalogueTitle { get; private set; }

        bool HasMerchantWeapon => GameRules.EquippedWeapon(save, WeaponPhase.Second) != null;

        public bool CanBuyFirstWeapon => !HasMerchantWeapon && GameRules.SecondPhaseWeapons.Any(
            id => GameRules.CanBuyItem(save, GameRules.Item(GearKind.Weapons, id)));

        public string MerchantLine => HasMerchantWeapon ? "How does it sit in your hand? I can temper it for you."
            : CanBuyFirstWeapon ? "Try the weight of a few. You've enough coin for a good weapon."
            : "A little short on coin? Take a look. I'll be here when you come back.";

        internal void LimitToPhase(WeaponPhase phase, string title)
        {
            Phase = phase;
            CatalogueTitle = string.IsNullOrEmpty(title) ? "Weapons" : title;
        }

        /// <summary>The phase it opens on, with the other one a step away.</summary>
        internal void OpenOn(WeaponPhase phase) { Phase = phase; }

        public SaveData Save { get { return save; } }

        public ArmoryView View { get { return ArmoryView.Build(save, Tab, selected, Phase, stageId); } }

        /// <summary>The worn item or the list's first when no selection was made. A closed phase has no selection.</summary>
        public string SelectedId { get { return View.SelectedId; } }

        void Raise() { changed(); }

        /// <summary>Opens a tab. The selection goes back to the item worn in it.</summary>
        public void SelectTab(ArmoryTab tab)
        {
            if (CatalogueTitle != null) return;
            Tab = tab;
            selected = null;
            Raise();
        }

        public void SelectPhase(WeaponPhase phase)
        {
            if (CatalogueTitle != null || Tab != ArmoryTab.Weapons || phase == Phase) return;
            Phase = phase;
            selected = null;
            Raise();
        }

        /// <summary>Q / E and the shoulder buttons visit the two weapon phases in order, then the other tabs.</summary>
        public void StepTab(int dir)
        {
            if (CatalogueTitle != null) return;
            if (Tab == ArmoryTab.Weapons && dir > 0 && Phase == WeaponPhase.First)
            {
                SelectPhase(WeaponPhase.Second);
                return;
            }
            if (Tab == ArmoryTab.Weapons && dir < 0 && Phase == WeaponPhase.Second)
            {
                SelectPhase(WeaponPhase.First);
                return;
            }
            int t = Math.Max(0, Math.Min((int)ArmoryTab.Helmets, (int)Tab + dir));
            if (t == (int)ArmoryTab.Weapons && Tab != ArmoryTab.Weapons) Phase = WeaponPhase.Second;
            if ((ArmoryTab)t != Tab) SelectTab((ArmoryTab)t);
        }

        /// <summary>
        /// Selects an item of the open tab: what the player does by clicking its tile or pressing confirm on it. Focus and hover never
        /// call this, so pointing at a tile changes nothing. Anything the tab doesn't list is ignored.
        /// </summary>
        public void Select(string id)
        {
            var v = View;
            if (v.PhaseClosed || id == null || v.Tiles.All(t => t.Id != id)) return;
            if (v.Kind == GearKind.Weapons && id == v.SelectedId) return;
            selected = id;
            // his hair, and a helmet he owns, go on at once. One he does not own is only tried on
            if (v.Kind == GearKind.Hairstyles && save.equipped.hairstyle != id && GameRules.Owns(save, GearKind.Hairstyles, id))
            {
                GameRules.EquipItem(save, GearKind.Hairstyles, id);
                persist(save);
            }
            Raise();
        }

        public bool Buy()
        {
            var v = View;
            if (v.PhaseClosed || !GameRules.BuyItem(save, v.Kind, v.SelectedId)) return false;
            if (Tab == ArmoryTab.Helmets) GameRules.EquipItem(save, GearKind.Hairstyles, v.SelectedId);      // he had it on already
            Persist(v.SelectedId);
            toast("Acquired", v.Name);
            return true;
        }

        public bool Upgrade()
        {
            var v = View;
            if (v.PhaseClosed || !GameRules.UpgradeItem(save, v.Kind, v.SelectedId)) return false;
            Persist(v.SelectedId);
            int lvl;
            GameRules.OwnedOf(save, v.Kind).TryGetValue(v.SelectedId, out lvl);
            toast("Level " + lvl, v.Name + " tempered");
            return true;
        }

        public bool Equip()
        {
            var v = View;
            if (v.PhaseClosed || v.PhaseRestricted || !GameRules.EquipItem(save, v.Kind, v.SelectedId, stageId)) return false;
            Persist(v.SelectedId);
            return true;
        }

        void Persist(string id)
        {
            // keep the selection on the item just acted on, whatever the row's order does
            selected = id;
            persist(save);
            Raise();
        }
    }
}
