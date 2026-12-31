using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>Where the picture of a gear item comes from.</summary>
    public enum ArtSource
    {
        /// <summary>The weapon render of the Wonder design file (JS <c>WEAPON_ART</c>, src/img/ui_w_*.webp): the seven shop weapons, and Unity's Mumei (drawn for Unity in the same flat style).</summary>
        WeaponRender,
        /// <summary>The weapon the JS draws itself on a canvas (<c>drawWeaponIcon</c>): every other weapon.</summary>
        WeaponIcon,
        /// <summary>An ink emblem drawn from the hairstyle’s rig geometry.</summary>
        HairstylePortrait,
        /// <summary>The armour the JS draws into its card and results chip: Kage wearing it.</summary>
        ArmorIcon,
    }

    /// <summary>The picture a tile, chip or card shows for an item: where it comes from and the image's name under Content/CoreUI/UI/Img.</summary>
    public sealed class TileArt
    {
        public ArtSource Source;
        public string Key;

        public Texture2D Texture { get { return Ui.Tex(Key); } }

        /// <summary>Renders and icons can land separately. Only ask for textures when drawing the screen.</summary>
        public string WeaponPicture(string id)
        {
            if (Texture != null) return Key;
            string icon = "icon_w_" + id;
            return Source == ArtSource.WeaponRender && Ui.Tex(icon) != null ? icon : null;
        }
    }

    /// <summary>
    /// Which drawn picture shows each item of the Armory (SAN-67 rework): the weapon, hairstyle portrait or armor, the way the JS draws it.
    /// The seven shop weapons have the design file's renders; every other weapon and every armour is the JS canvas drawing, exported
    /// to PNG by <c>Tools/js_ui_capture/export_art.mjs</c>. The Weapons tab's big preview is the JS illustration of the blade (<see cref="PreviewKey"/>).
    /// </summary>
    public static class GearArt
    {
        // JS WEAPON_ART: the weapons that have a render
        static readonly HashSet<string> Renders = new HashSet<string> { "mumei", "kagetsu", "tsubame", "shizuka", "onikiri", "mizuchi", "nichirin", "yamigama", "iwakudaki" };

        public static bool HasRender(string weaponId) => Renders.Contains(weaponId) || GameRules.PhaseOf(weaponId) == WeaponPhase.Second;

        /// <summary>Ink only, using the family's outline until the weapon has art of its own.</summary>
        public static void Silhouette(Transform parent, string id, float x, float y, float w, float h)
        {
            string key = "icon_w_" + id;
            if (Ui.Tex(key) == null) key = "icon_w_" + WeaponFamilies.ReferenceWeapon(WeaponFamilies.FamilyIdOf(id));
            Ui.Glow(parent, x + w / 2, y + h / 2, w * .56f, Ui.A(Ui.Bone, .28f), 1.2f);
            if (Ui.Tex(key) != null) Ui.Pic(parent, key, x, y, w, h, Color.black);
            else Ui.Shape(parent, x, y, w, h, Ui.Poly(w, h, 6,85, 24,66, 19,53, 25,50, 30,60, 94,5,
                85,25, 35,70, 40,80, 34,84, 29,75, 11,94), Color.black, null, null, false);
        }

        public static TileArt For(GearKind kind, string id)
        {
            switch (kind)
            {
                case GearKind.Weapons:
                    return HasRender(id)
                        ? new TileArt { Source = ArtSource.WeaponRender, Key = "ui_w_" + id }
                        : new TileArt { Source = ArtSource.WeaponIcon, Key = "icon_w_" + id };
                case GearKind.Hairstyles:
                    return new TileArt { Source = ArtSource.HairstylePortrait, Key = "hair_" + id };
                default:
                    return new TileArt { Source = ArtSource.ArmorIcon, Key = "icon_a_" + id };
            }
        }

        /// <summary>The weapon illustration for the Armory preview (1800 x 900 horizontal, pivot at 350/1200 across, rendered from the real weapon models).</summary>
        public static string PreviewKey(string weaponId) { return "big_w_" + weaponId; }
    }
}
