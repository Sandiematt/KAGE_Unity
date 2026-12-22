using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Order Runner (id "order_runner", JS ENEMIES entry): a fast Order courier with a pair of shadow daggers. JS stats come
    /// from the generated tables (150 health, defence 0.03, damage 0.85, speed 1.12, the agile AI profile, build scale 0.97). He
    /// keeps the twin family's shadow daggers and full move rate. His own cuts follow the OrderRunner sprite set.
    /// </summary>
    public static class OrderRunner
    {
        public const string Id = "order_runner";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = "twin";
            d.moveSet = family => new OrderRunnerMoves(family);
            return d;
        }
    }
}
