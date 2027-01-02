using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The echoes of Act IV (docs/act4-design.md): the three bosses behind Kage, and five mini-bosses of the Fortress, as the Core remembers them. Each is the fighter he repeats
    /// (<see cref="CharacterDef.echoOf"/>) with his moves, phases, drawings and ways on ledges, in Hollow violet (<see cref="EchoPalette"/>), and stands over him in health
    /// (Tuning/health.json), damage and guard. Nothing of a fight is written here.
    /// <para>Two ids, then. <see cref="Fighter.CharacterId"/>, <see cref="CharacterDef.Plays"/> and <see cref="Original"/> are the one he repeats: for how somebody fights, what draws him and what he
    /// sounds like. <see cref="Fighter.OwnId"/> and <see cref="CharacterDef.id"/> are his own: for what is written about him or counted, name, health, stage, portrait and what he says.</para>
    /// </summary>
    public static class HollowEchoes
    {
        public const string RaikonId = "hollow_raikon", AkariId = "hollow_akari", TakashiId = "hollow_takashi";
        public const string StalkerId = "hollow_stalker", DancerId = "hollow_dancer", HalberdierId = "hollow_halberdier", MuteId = "hollow_mute", BreakerId = "hollow_breaker";

        static readonly Dictionary<string, string> Originals = new()
        {
            [RaikonId] = Raikon.Id, [AkariId] = Akari.Id, [TakashiId] = Takashi.Id,
            [StalkerId] = OrderStalker.Id, [DancerId] = OrderDancer.Id, [HalberdierId] = OrderHalberdier.Id, [MuteId] = OrderMute.Id, [BreakerId] = OrderBreaker.Id,
        };

        /// <summary>The bosses' guard bars against the originals'. A mini-boss's guard, his damage, and what he shrugs off on top of the original's.</summary>
        const float BossGuard = 1.2f, FoeGuard = 1.25f, FoeDamage = 1.2f, FoeDefence = .03f;

        /// <summary>Every echo's id, the three bosses first.</summary>
        public static IEnumerable<string> Ids => Originals.Keys;

        /// <summary>The fighter an echo repeats; anybody else's id as it is.</summary>
        public static string Original(string id) => id != null && Originals.TryGetValue(id, out string of) ? of : id;

        public static bool Is(string id) => id != null && Originals.ContainsKey(id);

        /// <summary>
        /// The echo with this id, out of a copy of the one he repeats as the catalog has it. A second <c>Def()</c> of the original would register his abilities anew, and his phases would
        /// then hold other moves than the catalog.
        /// </summary>
        public static CharacterDef Def(string id, CharacterDef original)
        {
            var js = JsTables.Enemy(id);
            var d = original.Clone();
            (d.id, d.echoOf, d.displayName, d.title) = (id, original.id, js.Name, js.Title);
            (d.jsHealth, d.healthMul) = (js.Hp, HealthTuning.MulOf(id));
            d.colors = new FighterColors(EchoPalette.Light, EchoPalette.Rim, EchoPalette.Dark);
            if (original.bossId != null)
            {
                d.bossId = id;
                (d.damageMul, d.defense) = ((float)js.Dmg, Mathf.Max((float)js.Def, original.defense));
                d.postureMax *= BossGuard;
            }
            else
            {
                d.damageMul *= FoeDamage;
                d.defense += FoeDefence;
                d.postureMax *= FoeGuard;
            }
            return d;
        }

        /// <summary>His boss data: the phases of the one he repeats, under his own name.</summary>
        public static BossDef Boss(string id, BossDef original)
        {
            var js = JsTables.Enemy(id);
            return new BossDef { id = id, characterId = original.characterId ?? original.id, name = js.Name, title = js.Title, phases = original.phases };
        }
    }
}
