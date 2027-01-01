namespace Kage.Rules
{
    // The nine weapons of the second phase (docs/act3-design.md): Unity's own rows, like UnityWeapons. No row has a Base: each is measured against
    // itself, as every shop weapon with forms of its own is, so its blows deal at level 1 what its moves say. The bars compare it with the nine of the first phase.
    // Tiers and prices are GameRules.WeaponTiers and WeaponPrices, and the family is in WeaponFamilies.
    public static partial class JsTables
    {
        /// <summary>The weapons the merchant sells, in his order (<see cref="GameRules.SecondPhaseWeapons"/>).</summary>
        public static readonly JsWeapon[] SecondPhaseRows =
        {
            new JsWeapon
            {
                Id = "kannuki", Name = "Kannuki", Cls = "Tonfa", Tab = "blades", Stance = "twin",
                Desc = "Iron batons for close work. Guard a blow or land all three of the string, then Kick or Special breaks the gate open.",
                Lore = "Cut from the Outer Gate's iron bolt by a Fortress smith. Its keeper dropped the pair retreating up the barbican.",
                Len = 50, Hands = "dual", Stats = new int[] { 52, 88, 38 },
            },
            new JsWeapon
            {
                Id = "hibari", Name = "Hibari", Cls = "Jitte", Tab = "blades", Stance = "katana",
                Desc = "A forked jitte for quick hands. Back + Weapon catches any blow but a low one or a grab, and the next thrust comes from his other side.",
                Lore = "A bailiff of the Hall of Records used it to disarm oath-breakers. He laid it on the ledger the night he deserted.",
                Len = 50, Hands = "1", Stats = new int[] { 50, 74, 46 },
            },
            new JsWeapon
            {
                Id = "tetsugan", Name = "Tetsugan", Cls = "Kanabo", Tab = "heavy", Stance = "cleaver",
                Desc = "Studded basalt, slow and not to be stopped. Hold a blow back to make it heavier. Back + Weapon braces: let go to shove, go forward to ram.",
                Lore = "Hewn from black basalt beneath the Fortress walls. The mason who banded it fell defending the Pump House door.",
                Len = 120, Hands = "2", Stats = new int[] { 84, 34, 60 },
            },
            new JsWeapon
            {
                Id = "yamaneko", Name = "Yamaneko", Cls = "Claws", Tab = "blades", Stance = "twin",
                Desc = "Forearm claws made to chase a launch. A clean rising rake earns an extra air strike before you land.",
                Lore = "Worn by a scout who stalked the Silent Belfry's rafters. Only the clawed bracers turned up in the yard below.",
                Len = 24, Hands = "dual", Stats = new int[] { 48, 96, 28 },
            },
            new JsWeapon
            {
                Id = "shiranui", Name = "Shiranui", Cls = "Twinblade staff", Tab = "polearms", Stance = "spear",
                Desc = "Twin blades that never stop turning. A blow that lands goes on from the other end. Tap or hold and it turns faster and wider.",
                Lore = "Tempered in the green oil-fires of the Conduit Galleries. The warder who spun it vanished between lantern posts.",
                Len = 160, Hands = "2", Stats = new int[] { 58, 68, 80 },
            },
            new JsWeapon
            {
                Id = "kurokiba", Name = "Kurokiba", Cls = "Axe", Tab = "heavy", Stance = "cleaver",
                Desc = "Heavy bearded steel. The hook bites and drags a foe in, and Weapon then is an execution. One too heavy to drag pulls you in instead.",
                Lore = "Beaten around a wild tusk in the Lord's Barracks forge. The breaker who claimed it lost his grip on the Last Stair.",
                Len = 110, Hands = "2", Stats = new int[] { 90, 28, 56 },
            },
            new JsWeapon
            {
                Id = "nisshoku", Name = "Nisshoku", Cls = "Crescents", Tab = "blades", Stance = "twin",
                Desc = "Quick moon, heavy sun. Moon hits charge the sun's. Hold Weapon to send the moon out wheeling, then press it again to shut both on a foe.",
                Lore = "Cast at a mountain shrine beyond the border during a noon eclipse. The twin smiths took a half each and parted ways.",
                Len = 40, Hands = "dual", Stats = new int[] { 62, 82, 32 },
            },
            new JsWeapon
            {
                Id = "ryujin", Name = "Ryūjin", Cls = "Trident", Tab = "polearms", Stance = "spear",
                Desc = "Dragon-horned trident of unmatched reach. Hold Forward + Weapon to throw it through a foe. Weapon calls it back, Forward + Weapon takes you there.",
                Lore = "Kept in a coastal shrine beyond the inland sea until a storm took the roof. A diver dragged the fork from the surf.",
                Len = 200, Hands = "2", Stats = new int[] { 66, 58, 98 },
            },
            new JsWeapon
            {
                Id = "tenkai", Name = "Tenkai", Cls = "Twin Swords", Tab = "heavy", Stance = "cleaver",
                Desc = "Weapon swings the black sword, Punch the white one. Great blows tear rifts: step through one, shut both blades on it, or hold Weapon to cut all.",
                Lore = "One bar of steel, split at the forge past the northern passes. Kuro drank the smoke, Shiro the snow. Neither cuts alone.",
                Len = 125, Hands = "dual", Stats = new int[] { 96, 48, 88 },
            },
        };
    }
}
