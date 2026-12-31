using System;
using System.Collections.Generic;
using System.Linq;
using Kage.Rules;

namespace Kage
{
    /// <summary>The galleries in Armory navigation order.</summary>
    public enum ArmoryTab
    {
        Weapons,
        Hairstyles,
        Armor,
        Helmets,
    }

    /// <summary>What the main button of the detail panel does.</summary>
    public enum ArmoryAction
    {
        None,
        Buy,
        Upgrade,
    }

    /// <summary>What the big preview on the screen shows.</summary>
    public enum ArmoryPreview
    {
        /// <summary>Weapon illustration alone (retired; the Weapons tab now shows the live sprite Kage holding the blade with the illustration behind him).</summary>
        Illustration,
        /// <summary>A live sprite Kage wearing the selection (all Armory tabs; the Weapons tab also displays <see cref="ArmoryView.PreviewKey"/> behind him).</summary>
        LiveKage,
    }

    /// <summary>One item in the row of tiles (or cards) at the bottom of the screen.</summary>
    public sealed class ArmoryTile
    {
        public string Id, Name, TierId;
        /// <summary>The drawn item the tile shows: the weapon, hairstyle portrait or armor.</summary>
        public TileArt Art;
        public bool Owned, Equipped, Locked, Selected;
        public int Level;
        /// <summary>What it costs (the shop price in coins and in gems); 0 for what the item is not paid in.</summary>
        public int Coins, Gems;
        /// <summary>The tier label shown on a locked tile instead of a price ("Boss weapon", "Trophy").</summary>
        public string LockLabel;
    }

    /// <summary>One bar of the stat list: the value now, what the next level adds, and both as a share of the bar.</summary>
    public sealed class ArmoryStat
    {
        public string Label, Value, Preview;
        /// <summary>The filled part and the preview part of the bar, 0 to 100.</summary>
        public double Pct, PreviewPct;
    }

    /// <summary>The gold box (perks) or the red box (locked) under the stats.</summary>
    public sealed class ArmoryBox
    {
        public string Title, Text;
        public bool Warn;
    }

    /// <summary>A button of the detail panel. For Buy and Upgrade, <see cref="Coins"/> and <see cref="Gems"/> are the price.</summary>
    public sealed class ArmoryButton
    {
        public string Label;
        public ArmoryAction Action;
        public int Coins, Gems;
        public bool Enabled;
    }

    /// <summary>
    /// What the Armory shows for a save, a tab and a selection (JS renderArmory), as plain data: the tiles, the selected item's
    /// tier, level, stats with the next-level preview, perks, the lock hint and what the Buy / Upgrade and Equip
    /// buttons say and whether they work. Every number comes from the rules (<see cref="GameRules"/>); the screen only draws this.
    /// </summary>
    public sealed class ArmoryView
    {
        public ArmoryTab Tab;
        public WeaponPhase Phase;
        public bool PhaseClosed, PhaseRestricted;
        public GearKind Kind;
        public ArmoryTile[] Tiles;
        public string SelectedId;
        public string TierId, TierLine, Name, Lore, Desc;
        public ArmoryPreview Preview;
        /// <summary>The image under Content/CoreUI/UI/Img of the weapon illustration (Weapons tab only, else null).</summary>
        public string PreviewKey;
        /// <summary>The big watermark kanji at the top left (the weapon's name in kanji, 髪 for hair, 鎧 for armour).</summary>
        public string Kanji;
        public bool Owned, Equipped, Locked;
        /// <summary>The owned level, 0 when not owned.</summary>
        public int Level, MaxLevel;
        public string LevelText;
        public ArmoryStat[] Stats;
        public ArmoryBox[] Boxes;
        public ArmoryButton Primary, Equip;

        public static GearKind KindOf(ArmoryTab tab)
        {
            return tab == ArmoryTab.Weapons ? GearKind.Weapons : tab == ArmoryTab.Armor ? GearKind.Armors : GearKind.Hairstyles;
        }

        static int Round(double x) { return (int)Math.Floor(x + 0.5); }

        static int Cost(GearItem it) { return it.Price + it.Gems * 100; }

        /// <summary>The rank of an item's tier (starter lowest, legendary highest): the first key of every weapon and armour list.</summary>
        public static int TierRank(GearItem it)
        {
            var tier = JsTables.Tier(string.IsNullOrEmpty(it.Tier) ? "common" : it.Tier);
            return tier != null ? tier.Rank : 0;
        }

        /// <summary>
        /// Weapons in the order every weapon list shows them (the Armory and the pre-fight weapon row): the starter first, then from
        /// the lowest tier to the highest, so the legendary weapons come last; inside a tier by price (a gem counts as 100 coins).
        /// </summary>
        public static IEnumerable<GearItem> OrderWeapons(IEnumerable<GearItem> items)
        {
            return items
                .OrderBy(i => i.Id == GameRules.StarterWeaponId ? 0 : 1)
                .ThenBy(TierRank)
                .ThenBy(Cost)
                .ThenBy(i => i.Id, StringComparer.Ordinal);
        }

        /// <summary>
        /// The ids of a tab in the order the Armory lists them: the shop from the cheapest tier to the dearest and, inside a tier,
        /// by price (a gem counts as 100 coins), then the reward gear. Only <see cref="ArmoryClass.Implemented"/> gear is listed
        /// (<see cref="ArmoryListing"/>); enemy-only gear and bare hands are left out. There is one armour list: an Act I reward
        /// armour (Ikazuchi-do, Shiden Yoroi) is in it after the shop armours once the save owns it, and not before.
        /// </summary>
        static int ArmorSortIndex(string id)
        {
            int idx = Array.IndexOf(GameRules.ArmorOrder, id);
            return idx >= 0 ? idx : GameRules.ArmorOrder.Length;
        }

        public static string[] Items(ArmoryTab tab, SaveData save, WeaponPhase phase = WeaponPhase.First)
        {
            var kind = KindOf(tab);
            if (kind == GearKind.Hairstyles)
                return Hairstyles.Ids.Where(id => (Hairstyles.HelmetTier(id) != null) == (tab == ArmoryTab.Helmets)).ToArray();
            var items = ArmoryListing.Candidates(kind).Where(i => !i.Enemy && ArmoryListing.Listed(kind, i.Id));
            if (kind == GearKind.Armors)
            {
                return items
                    .Where(i => !i.Exclusive || GameRules.Owns(save, kind, i.Id))
                    .OrderBy(i => JsTables.Tier(string.IsNullOrEmpty(i.Tier) ? "common" : i.Tier).Rank)
                    .ThenBy(i => ArmorSortIndex(i.Id))
                    .ThenBy(Cost)
                    .Select(i => i.Id)
                    .ToArray();
            }
            return OrderWeapons(items.Where(i => GameRules.PhaseOf(i.Id) == phase)).Select(i => i.Id).ToArray();
        }

        /// <summary>The save of the preview Kage: the equipped gear with the selection swapped in. The real save is not touched.</summary>
        public static SaveData PreviewSave(SaveData save, ArmoryTab tab, string id)
        {
            var e = save.equipped;
            var preview = new SaveData
            {
                level = save.level,
                owned = save.owned,
                equipped = new Equipped { weapon = GameRules.HeldWeapon(save), hairstyle = e.hairstyle, armor = e.armor },
            };
            switch (tab)
            {
                case ArmoryTab.Weapons: preview.equipped.weapon = id; break;
                case ArmoryTab.Hairstyles:
                case ArmoryTab.Helmets:
                    preview.equipped.hairstyle = id;
                    break;
                default:
                    // The armor cards frame the garment by itself.
                    preview.equipped.armor = id;
                    preview.equipped.weapon = "fists";
                    break;
            }
            return preview;
        }

        public static ArmoryView Build(SaveData save, ArmoryTab tab, string selectedId = null, WeaponPhase phase = WeaponPhase.First, string stageId = null)
        {
            var kind = KindOf(tab);
            var ids = Items(tab, save, phase);
            if (kind == GearKind.Weapons && !GameRules.IsPhaseOpen(save, phase))
                return new ArmoryView
                {
                    Tab = tab, Kind = kind, Phase = phase, PhaseClosed = true,
                    Tiles = ids.Select(tid => new ArmoryTile { Id = tid, Locked = true }).ToArray(),
                    Stats = Array.Empty<ArmoryStat>(), Boxes = Array.Empty<ArmoryBox>(),
                };
            string worn = kind == GearKind.Weapons ? GameRules.EquippedWeapon(save, phase)
                : kind == GearKind.Hairstyles ? save.equipped.hairstyle : save.equipped.armor;
            string id = selectedId;
            if (id == null || !ids.Contains(id)) id = worn;
            if (!ids.Contains(id) && ids.Length > 0) id = ids[0];

            if (kind == GearKind.Hairstyles)
            {
                bool his = GameRules.Owns(save, kind, id);
                return new ArmoryView
                {
                    Tab = tab, Kind = kind, SelectedId = id, Name = Hairstyles.Name(id),
                    TierId = Hairstyles.HelmetTier(id), TierLine = Hairstyles.Theme(id),
                    Preview = ArmoryPreview.LiveKage, Owned = his, Equipped = id == worn,
                    Primary = his ? null : PrimaryButton(save, kind, GameRules.Item(kind, id), 0, 1),
                    Stats = Array.Empty<ArmoryStat>(), Boxes = Array.Empty<ArmoryBox>(),
                    Tiles = ids.Select(style => new ArmoryTile
                    {
                        Id = style, Name = Hairstyles.Name(style), Selected = style == id, Equipped = style == worn,
                        Owned = GameRules.Owns(save, kind, style), Coins = Hairstyles.Price(style), Art = GearArt.For(kind, style), TierId = Hairstyles.HelmetTier(style),
                    }).ToArray(),
                };
            }

            var item = GameRules.Item(kind, id);
            int owned;
            GameRules.OwnedOf(save, kind).TryGetValue(id, out owned);
            if (owned < 0) owned = 0;
            int lv1 = Math.Max(1, owned);
            int max = GameRules.MaxLevel(kind, id);
            bool equipped = worn == id;
            bool canUp = owned > 0 && owned < max;
            int next = Math.Min(max, lv1 + 1);

            var v = new ArmoryView
            {
                Tab = tab,
                Kind = kind,
                Phase = phase,
                PhaseRestricted = kind == GearKind.Weapons && !GameRules.StageAllows(stageId, phase),
                SelectedId = id,
                TierId = GameRules.ItemTier(kind, id, lv1),
                Name = item.Name,
                Owned = owned > 0,
                Equipped = equipped,
                Level = owned,
                MaxLevel = max,
                LevelText = owned > 0 ? owned + " / " + max : "Not owned",
                Locked = GameRules.IsLocked(save, kind, id),
                Kanji = ArmoryText.Kanji(tab, id),
                Preview = ArmoryPreview.LiveKage,
                PreviewKey = tab == ArmoryTab.Weapons ? GearArt.PreviewKey(id) : null,
            };
            string tierLabel = GameRules.TierLabel(kind, id, lv1);
            if (kind == GearKind.Weapons)
            {
                v.TierLine = tierLabel + (string.IsNullOrEmpty(item.Weapon.Cls) ? "" : " · " + item.Weapon.Cls);
                v.Lore = item.Weapon.Lore;
                v.Desc = ArmoryText.Desc(item.Weapon);
            }
            else
            {
                v.TierLine = tierLabel;
                v.Lore = item.Gear.Lore;
            }

            var stats = new List<ArmoryStat>();
            var boxes = new List<ArmoryBox>();
            if (kind == GearKind.Weapons)
            {
                var s = GameRules.WeaponStats(id, lv1);
                var n = GameRules.WeaponStats(id, next);
                stats.Add(WeaponStat("Damage", s.Damage, canUp ? n.Damage - s.Damage : 0));
                stats.Add(WeaponStat("Speed", s.Speed, canUp ? n.Speed - s.Speed : 0));
                stats.Add(WeaponStat("Reach", s.Reach, canUp ? n.Reach - s.Reach : 0));
            }
            else
            {
                int dNow = Round(GameRules.GearDef(kind, id, lv1) * 100), dNext = Round(GameRules.GearDef(kind, id, next) * 100);
                int hNow = GameRules.GearHp(kind, id, lv1), hNext = GameRules.GearHp(kind, id, next);
                var perks = item.Gear.Perks ?? new Dictionary<string, double>();
                double speedPerk;
                perks.TryGetValue("speed", out speedPerk);
                int mobility = Round(100 + speedPerk * 100 * 3);
                int dUp = canUp ? dNext - dNow : 0, hUp = canUp && hNext > hNow ? hNext - hNow : 0;
                stats.Add(new ArmoryStat { Label = "Defense", Value = dNow + "%", Pct = Clamp(dNow * 3.5), Preview = Plus(dUp), PreviewPct = PreviewShare(dNow * 3.5, (dNext - dNow) * 3.5, dUp) });
                stats.Add(new ArmoryStat { Label = "Health", Value = "+" + hNow, Pct = Clamp(hNow), Preview = Plus(hUp), PreviewPct = PreviewShare(hNow, hNext - hNow, hUp) });
                stats.Add(new ArmoryStat { Label = "Mobility", Value = mobility.ToString(), Pct = Clamp(mobility - 30), Preview = "", PreviewPct = 0 });
                string perkText = ArmoryText.Perks(perks);
                if (perkText.Length > 0) boxes.Add(new ArmoryBox { Title = "PERKS", Text = perkText });
            }
            if (v.Locked) boxes.Add(new ArmoryBox { Title = "LOCKED", Text = GameRules.LockHint(kind, id), Warn = true });
            // the Armor tab always has a box under its stats
            if (tab == ArmoryTab.Armor && boxes.Count == 0) boxes.Add(new ArmoryBox { Title = "PERKS", Text = "None: the plain coat he left home in" });
            v.Stats = stats.ToArray();
            v.Boxes = boxes.ToArray();

            v.Primary = PrimaryButton(save, kind, item, owned, max);
            // A loadout can choose the other phase's remembered weapon without changing either slot.
            bool canSwitch = equipped && kind == GearKind.Weapons && (stageId != null || phase == WeaponPhase.First)
                && GameRules.HeldWeapon(save, stageId) != id;
            if (v.PhaseRestricted) v.Equip = new ArmoryButton { Label = "Unavailable" };
            else if (canSwitch) v.Equip = new ArmoryButton { Label = "Use", Enabled = true };
            else if (equipped) v.Equip = new ArmoryButton { Label = "Equipped" };
            else v.Equip = new ArmoryButton { Label = "Equip", Enabled = GameRules.CanEquip(save, kind, id) };

            v.Tiles = ids.Select(tid =>
            {
                var it = GameRules.Item(kind, tid);
                int lvl;
                GameRules.OwnedOf(save, kind).TryGetValue(tid, out lvl);
                return new ArmoryTile
                {
                    Id = tid,
                    Name = it.Name,
                    TierId = GameRules.ItemTier(kind, tid, Math.Max(1, lvl)),
                    Level = lvl,
                    Owned = lvl > 0,
                    Equipped = worn == tid,
                    Locked = it.Exclusive && lvl <= 0,
                    Art = GearArt.For(kind, tid),
                    Selected = tid == id,
                    Coins = it.Price,
                    Gems = it.Gems,
                    LockLabel = it.Exclusive ? GameRules.TierLabel(kind, tid, 1) : null,
                };
            }).ToArray();
            return v;
        }

        static ArmoryButton PrimaryButton(SaveData save, GearKind kind, GearItem item, int owned, int max)
        {
            if (owned <= 0)
            {
                if (item.Exclusive) return new ArmoryButton { Label = "Locked", Enabled = false };
                return new ArmoryButton
                {
                    Label = "Buy",
                    Action = ArmoryAction.Buy,
                    Coins = item.Price,
                    Gems = item.Gems,
                    Enabled = GameRules.CanBuyItem(save, item),
                };
            }
            if (owned >= max) return new ArmoryButton { Label = "Mastered", Enabled = false };
            int cost = GameRules.UpgradeCost(kind, item.Id, owned);
            return new ArmoryButton { Label = "Upgrade", Action = ArmoryAction.Upgrade, Coins = cost, Enabled = save.coins >= cost };
        }

        static ArmoryStat WeaponStat(string label, int now, int up)
        {
            return new ArmoryStat { Label = label, Value = now.ToString(), Pct = Clamp(now / 1.8), Preview = Plus(up), PreviewPct = PreviewShare(now / 1.8, up / 1.8, up) };
        }

        static string Plus(int n) { return n != 0 ? "+" + n : ""; }

        static double Clamp(double pct) { return Math.Max(0, Math.Min(100, pct)); }

        // the preview part sits after the filled part and stops at the end of the bar (JS: clamp(upPct, 0, 100 - pct))
        static double PreviewShare(double pct, double upPct, int up)
        {
            if (up == 0) return 0;
            return Math.Max(0, Math.Min(100 - Clamp(pct), upPct));
        }
    }

    /// <summary>The Armory's words that are not in the generated tables: perk wording and kanji (JS UIManager).</summary>
    public static class ArmoryText
    {
        static readonly Dictionary<string, string> WeaponKanji = new Dictionary<string, string>
        {
            { "mumei", "無銘" }, { "kagetsu", "影月" }, { "tsubame", "燕" }, { "shizuka", "静" }, { "onikiri", "鬼斬" }, { "mizuchi", "蛟" }, { "nichirin", "槍" },
            { "yamigama", "闇鎌" }, { "iwakudaki", "岩砕き" }, { "shinsen", "神閃" },
            { "kannuki", "閂" }, { "hibari", "雲雀" }, { "tetsugan", "鉄眼" }, { "yamaneko", "山猫" }, { "shiranui", "不知火" }, { "kurokiba", "黒牙" },
            { "nisshoku", "日蝕" }, { "ryujin", "龍神" }, { "tenkai", "天開" },
        };

        public static string Kanji(ArmoryTab tab, string id)
        {
            if (tab == ArmoryTab.Hairstyles) return "髪";
            if (tab == ArmoryTab.Armor) return "鎧";
            string k;
            return WeaponKanji.TryGetValue(id ?? "", out k) ? k : "武器";
        }

        /// <summary>The kanji after a weapon's name, or null when it has none.</summary>
        public static string NameKanji(string weaponId)
        {
            string k;
            return WeaponKanji.TryGetValue(weaponId ?? "", out k) ? k : null;
        }

        /// <summary>A weapon's description without the JS table's closing "Rage art: ..." words: Kage has no rage arts (SAN-172).</summary>
        public static string Desc(JsWeapon weapon)
        {
            string text = weapon.Desc;
            int art = text == null ? -1 : text.IndexOf(" Rage art:", StringComparison.Ordinal);
            return art < 0 ? text : text.Substring(0, art);
        }

        static int Pct(double v) { return (int)Math.Floor(v * 100 + 0.5); }

        /// <summary>The perks in JS wording, joined with " · " (empty when there are none).</summary>
        public static string Perks(Dictionary<string, double> perks)
        {
            var parts = new List<string>();
            foreach (var kv in perks)
            {
                double v = kv.Value;
                switch (kv.Key)
                {
                    case "blockRage": parts.Add("blocking builds double rage"); break;
                    case "speed": parts.Add((v > 0 ? "+" : "") + Pct(v) + "% speed"); break;
                    case "rage": parts.Add("+" + Pct(v) + "% rage gain"); break;
                    case "stunRes": parts.Add(Pct(v) + "% stun resist"); break;
                    case "dash": parts.Add("+" + Pct(v) + "% dash"); break;
                    case "ammo": parts.Add("+" + v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " kunai"); break;
                    case "kunai": parts.Add("+" + Pct(v) + "% kunai damage"); break;
                    case "dmg": parts.Add("+" + Pct(v) + "% damage"); break;
                }
            }
            return string.Join(" · ", parts);
        }
    }
}
