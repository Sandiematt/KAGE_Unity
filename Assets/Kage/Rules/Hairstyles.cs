using System;
using System.Collections.Generic;
using System.Linq;

namespace Kage.Rules
{
    public static class Hairstyles
    {
        public const string Default = "spike";
        // Hair and helmets share one head slot in the save.
        static readonly (string id, string name, string tier, string theme, HelmetBenefits bonuses)[] Catalog =
        {
            (Default, "Spike", null, null, default),
            ("messy_layers", "Messy Layers", null, null, default),
            ("topknot", "Topknot (Samurai)", null, null, default),
            ("long_flowing", "Long Flowing", null, null, default),
            ("undercut", "Undercut", null, null, default),
            ("rain_bell", "Rain Bell", "common", "Pilgrim", new HelmetBenefits(hp: 1)),
            ("reed_warden", "Reed Warden", "common", "Marsh scout", new HelmetBenefits(speed: 1)),
            ("eclipse_guard", "Eclipse Guard", "rare", "Annular moon", new HelmetBenefits(hp: 5, damage: 3)),
            ("tidefin", "Tidefin", "rare", "Koi tide", new HelmetBenefits(speed: 4, rage: 4)),
            ("frost_heron", "Frost Heron", "rare", "Winter marsh", new HelmetBenefits(damage: 4, speed: 3)),
            ("rain_drum", "Rain Drum", "rare", "Storm drum", new HelmetBenefits(hp: 5, rage: 8)),
            ("crow_wing", "Crow Wing", "epic", "Raven", new HelmetBenefits(damage: 8, speed: 5)),
            ("iris_fold", "Iris Fold", "epic", "Folded iris", new HelmetBenefits(hp: 10, damage: 7)),
            ("night_moth", "Night Moth", "epic", "Twilight wings", new HelmetBenefits(speed: 7, rage: 12)),
            ("shrine_stag", "Shrine Stag", "trophy", "Sacred grove", new HelmetBenefits(hp: 16, rage: 12)),
            ("sun_fan", "Sun Fan", "trophy", "Gilded dawn", new HelmetBenefits(damage: 12, rage: 15)),
            ("torii_warden", "Torii Warden", "trophy", "Shrine gate", new HelmetBenefits(hp: 20, damage: 6)),
            ("cinder_fox", "Cinder Fox", "legendary", "Foxfire", new HelmetBenefits(hp: 15, speed: 10, regen: 2, decay: 1.5f)),
            ("ash_dragon", "Ash Dragon", "legendary", "Volcanic ember", new HelmetBenefits(hp: 20, damage: 16, regen: 1, decay: 2)),
        };

        /// <summary>
        /// What a helmet costs, coins, by its tier (the owner, 2026-12-29: "add prices for helmets, depends on the category of helmet"). A tier under the armour of the same
        /// rank, for a helmet has no levels. Hair is free.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, int> HelmetPrices = new Dictionary<string, int>
        {
            { "common", 250 }, { "rare", 700 }, { "epic", 1400 }, { "trophy", 2200 }, { "legendary", 3200 },
        };

        public static readonly IReadOnlyList<string> Ids = Array.AsReadOnly(Catalog.Select(s => s.id).ToArray());
        static readonly Dictionary<string, (string name, string tier, string theme, HelmetBenefits bonuses)> Styles =
            Catalog.ToDictionary(s => s.id, s => (s.name, s.tier, s.theme, s.bonuses));

        public static string Name(string id) => id != null && Styles.TryGetValue(id, out var s) ? s.name : null;
        public static string HelmetTier(string id) => id != null && Styles.TryGetValue(id, out var s) ? s.tier : null;
        /// <summary>Its price in coins; 0 for a hairstyle.</summary>
        public static int Price(string id) => HelmetTier(id) is string tier && HelmetPrices.TryGetValue(tier, out int p) ? p : 0;
        public static string Theme(string id) => id != null && Styles.TryGetValue(id, out var s) ? s.theme : null;
        public static HelmetBenefits Benefits(string id) => id != null && Styles.TryGetValue(id, out var s) ? s.bonuses : default;
        public static string Resolve(string id) => Name(id) == null ? Default : id;
    }
}
