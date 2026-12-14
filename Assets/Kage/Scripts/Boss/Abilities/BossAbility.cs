using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>Shared conversions and slot registration. Authored ranges are metres, JS ranges are pixels.</summary>
    internal static class BossAbility
    {
        public static int Frames(double seconds) => Mathf.RoundToInt((float)(seconds * 60.0));
        public static float Metres(double px) => (float)JsUnits.PxToMetres(px);
        public static Vector2 Range(double near, double far) => new(Metres(near), Metres(far));
        public static int Dmg(double js) => Mathf.Max(1, Mathf.RoundToInt((float)js * GaranAbilities.UnityPerJsDamage));

        public static AbilityDef Def(string id, MoveDef move, bool roleWindupBaked = false)
        {
            var js = JsTables.BossAbility(id);
            move.roleWindupBaked = roleWindupBaked;
            return new AbilityDef
            {
                id = id, move = move, cooldownFrames = Frames(js.Cd),
                range = Range(js.Range[0], js.Range[1]), chance = (float)js.Chance,
            };
        }

        public static AbilityDef Reg(string id, MoveDef move, double cd, float near, float far, float chance,
            System.Func<Fighter, Fighter, bool> when = null)
        {
            var slot = new AbilityDef { id = id, move = move, cooldownFrames = Frames(cd),
                range = new Vector2(near, far), chance = chance, when = when };
            AbilityCatalog.Register(slot);
            return slot;
        }
    }
}
