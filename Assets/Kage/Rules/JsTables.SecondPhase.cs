namespace Kage.Rules
{
    // The nine weapons of the second phase (docs/act3-design.md): Unity's own rows, like UnityWeapons. No row has a Base: each is measured against
    // itself, as every shop weapon with forms of its own is, so its blows deal at level 1 what its moves say. The bars compare it with the nine of the first phase.
    // Tiers and prices are GameRules.WeaponTiers and WeaponPrices, the family is in WeaponFamilies, and the words are provisional.
    public static partial class JsTables
    {
        /// <summary>The weapons the merchant sells, in his order (<see cref="GameRules.SecondPhaseWeapons"/>).</summary>
        public static readonly JsWeapon[] SecondPhaseRows =
        {
            new JsWeapon
            {
                Id = "kannuki", Name = "Kannuki", Cls = "Tonfa", Tab = "blades", Stance = "twin",
                Desc = "Two short batons that fold along the forearms. Block at the last moment, then kick through the first hit.",
                Lore = "Cut from the bolt of a gate that held until somebody opened it from inside.",
                Len = 50, Hands = "dual", Stats = new int[] { 48, 86, 34 },
            },
            new JsWeapon
            {
                Id = "hibari", Name = "Hibari", Cls = "Jitte", Tab = "blades", Stance = "katana",
                Desc = "A forked iron rod held in one hand. Catch a high cut in the fork and pass to the other side.",
                Lore = "A constable of Hoshimura carried it for thirty years and never drew blood with it.",
                Len = 50, Hands = "1", Stats = new int[] { 46, 76, 42 },
            },
            new JsWeapon
            {
                Id = "tetsugan", Name = "Tetsugan", Cls = "Kanabo", Tab = "heavy", Stance = "cleaver",
                Desc = "A studded basalt club. Stop between the first swings to brace, and shove back whoever runs into it.",
                Lore = "The stone came up from a well that had been dry since the war.",
                Len = 120, Hands = "2", Stats = new int[] { 86, 34, 56 },
            },
            new JsWeapon
            {
                Id = "yamaneko", Name = "Yamaneko", Cls = "Claws", Tab = "blades", Stance = "twin",
                Desc = "Three claws on each forearm. Rake a foe into the air and strike it once more before you land.",
                Lore = "Woodcutters wore them to climb. The marks on the inside of the wall are not from climbing.",
                Len = 24, Hands = "dual", Stats = new int[] { 46, 94, 30 },
            },
            new JsWeapon
            {
                Id = "shiranui", Name = "Shiranui", Cls = "Twinblade staff", Tab = "polearms", Stance = "spear",
                Desc = "A blade at each end of the shaft. Land the front cut and the other end follows faster.",
                Lore = "Fishermen know the lights that stand on the water before a storm. None of them rows toward one.",
                Len = 160, Hands = "2", Stats = new int[] { 56, 70, 78 },
            },
            new JsWeapon
            {
                Id = "kurokiba", Name = "Kurokiba", Cls = "Axe", Tab = "heavy", Stance = "cleaver",
                Desc = "A bearded axe. Its inner edge hooks a foe that backs away and pulls it a step closer.",
                Lore = "The boar it is named for broke two of the smith's ribs, and he kept the tusk.",
                Len = 110, Hands = "2", Stats = new int[] { 88, 30, 58 },
            },
            new JsWeapon
            {
                Id = "nisshoku", Name = "Nisshoku", Cls = "Crescents", Tab = "blades", Stance = "twin",
                Desc = "A silver crescent and a golden one. Store a charge with the moon and spend it with the sun.",
                Lore = "Cast in the four minutes a noon went dark. Only one of the two has ever been warm.",
                Len = 40, Hands = "dual", Stats = new int[] { 62, 88, 36 },
            },
            new JsWeapon
            {
                Id = "ryujin", Name = "Ryūjin", Cls = "Trident", Tab = "polearms", Stance = "spear",
                Desc = "A long three-pronged spear. Catch a falling foe between the horns, then thrust.",
                Lore = "It hung over the harbour shrine until the sea came in to take it back.",
                Len = 200, Hands = "2", Stats = new int[] { 66, 58, 98 },
            },
            new JsWeapon
            {
                Id = "tenkai", Name = "Tenkai", Cls = "Greatblade", Tab = "heavy", Stance = "cleaver",
                Desc = "A split greatblade. Its overhead leaves a rift: cut the same spot again, or step into it.",
                Lore = "Two edges and a gap between them. The smith never said which of the three he had forged.",
                Len = 150, Hands = "2", Stats = new int[] { 96, 24, 90 },
            },
        };
    }
}
