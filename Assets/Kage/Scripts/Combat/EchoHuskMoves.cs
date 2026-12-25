using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Hollow Husk's two moves for Act II's roads (docs/act2-sprite-moves/hollow_husk.md). Both are abilities that only <see cref="EchoHuskStyle"/>
    /// starts (<see cref="AbilityDef.when"/> never holds), so the shared AI, which is all the Husk has on Act I's roads, passes over them without a roll.
    /// <list type="table">
    /// <item><term>Grave Clutch</term><description>Fists up before its cowl, it walks in, takes hold of Kage's head and drives him into the deck. No guard
    /// stops it. Drawn by the clip of Dead Weight.</description></item>
    /// <item><term>Grave Tremor</term><description>The overhead smash a little quicker, and the deck breaks ahead of it: three shocks, one after the other,
    /// each further out. Low. Drawn by the clip of Hollow Slam.</description></item>
    /// </list>
    /// Both are timed to the drawings their clips have: no exposure stays on show for longer than its drawings last at 45 a second, so nothing is drawn for them.
    /// </summary>
    public static class EchoHuskMoves
    {
        public const string ClutchId = "huskClutch", TremorId = "huskTremor";
        /// <summary>The move ids the two clips have to name.</summary>
        public const string Clutch = "husk.clutch", ClutchWhiff = "husk.clutchWhiff", Tremor = "husk.tremor", Shock = "husk.tremor.shock";

        /// <summary>The frame of the Clutch that takes hold, at the latest, and the one that lets go.</summary>
        public const int ClutchTakes = 28, ClutchDrops = 38;
        /// <summary>The frame of the Tremor on which its fists meet the deck, and the metres ahead of its feet and the frames after that of each shock.</summary>
        public const int TremorLands = 24;
        public static readonly (float ahead, int after)[] Shocks = { (1.5f, 12), (2.24f, 18), (2.98f, 24) };

        // its effects (Vfx.EchoHusk.cs)
        public const string ClutchTellCue = "VFX_Kage_EchoHuskClutchTell", ClutchDropCue = "VFX_Kage_EchoHuskClutchDrop",
            TremorTellCue = "VFX_Kage_EchoHuskTremorTell", FaultCue = "VFX_Kage_EchoHuskFault", MarkCue = "VFX_Kage_EchoHuskMark",
            ShockCue = "VFX_Kage_EchoHuskShock";

        /// <summary>Gives the Husk both, after its slam. The one line of its Roster file.</summary>
        public static void AddTo(CharacterDef husk)
        {
            Register();
            husk.abilities.Add(ClutchId);
            husk.abilities.Add(TremorId);
        }

        static Pose P() => new Pose();
        static Pose Guard() => FistGuard(Stance());

        static void Register()
        {
            AbilityCatalog.Register(new AbilityDef
            {
                id = ClutchId, move = MakeClutch(), cooldownFrames = 200, range = new Vector2(0f, 1.45f), when = (_, _) => false,
            });
            AbilityCatalog.Register(new AbilityDef
            {
                id = TremorId, move = MakeTremor(AbilityCatalog.Get(HollowHusk.SlamId).move), cooldownFrames = 300, range = new Vector2(0f, 3.4f), when = (_, _) => false,
            });
        }

        /// <summary>A throw has no hit window, so its clip runs evenly: four frames an exposure, and the fists are out from the 24th to the 34th.</summary>
        static MoveDef MakeClutch()
        {
            const int total = 48;
            var whiff = Reach(new MoveDef(ClutchWhiff, "Grave Clutch", total));
            var m = Reach(new MoveDef(Clutch, "Grave Clutch", total))
                .Cue(3, ClutchTellCue).Cue(ClutchDrops, ClutchDropCue, sound: false)
                .Fx(ClutchDrops, ClutchDrops, FxKind.Dust);
            m.isThrow = true;
            m.grabFrame = 22;
            m.grabTo = ClutchTakes;
            m.releaseFrame = ClutchDrops;
            m.whiff = whiff;
            m.grabRange = 1.08f;
            m.throwDmg = 12;
            // his head is between its fists: a hand's breadth off the deck at the top, and down again in front of it
            m.carryFrom = 0.94f;
            m.carryTo = 0.98f;
            m.carryHeight = 0.20f;
            m.throwKb = new Vector2(1.5f, -3f);
            return m;
        }

        // Dead Weight's own poses (HollowHuskMoves.barge) at the frames this one shows its drawings.
        static MoveDef Reach(MoveDef m) => m
            .Key(9, P().Hip(-0.06f, -0.16f, 4f).Chest(6f).Head(-3f).Feet(0.28f, -0.32f).HandN(0.14f, 1.34f, 60f).HandF(0.08f, 1.36f, 60f), Ease.OutQuad)
            .Key(20, P().Hip(0.08f, -0.18f, -8f).Chest(-22f).Head(12f).Feet(0.40f, -0.30f).HandN(0.44f, 1.26f, 40f).HandF(0.34f, 1.24f, 40f), Ease.InOutQuad)
            .Key(25, P().Hip(0.38f, -0.22f, -16f).Chest(-34f).Head(18f).Feet(0.60f, -0.22f).HandN(0.98f, 1.18f, 10f).HandF(0.82f, 1.12f, 10f))
            .Key(33, P().Hip(0.38f, -0.22f, -16f).Chest(-34f).Head(18f).Feet(0.60f, -0.22f).HandN(0.98f, 1.16f, 10f).HandF(0.82f, 1.10f, 10f))
            .Key(38, P().Hip(0.24f, -0.30f, -14f).Chest(-40f).Head(18f).Feet(0.50f, -0.28f).HandN(0.62f, 0.56f, -30f).HandF(0.52f, 0.54f, -30f), Ease.InQuad)
            .Key(m.total, Guard(), Ease.InOutQuad)
            .Travel(16, 28, 0.55f).Travel(29, 34, 0.12f)
            .Armour(6, ClutchTakes);

        /// <summary>
        /// The slam, its wind-up four frames shorter. The shocks are laid as the fists land and burst one behind the other. Each stands on the deck where the
        /// crack has already run, and is over in three frames: a jump clears it, a low guard stops it, and nothing breaks behind its fists. It throws Kage
        /// up over the next one, so only one of the three ever strikes him. Parry the fists, or break the move, and those still to come never do.
        /// </summary>
        static MoveDef MakeTremor(MoveDef slam)
        {
            var m = new MoveDef(Tremor, "Grave Tremor", 56);
            // the slam's keys are at 8, 18, 24, 28, 37, 48 and 60
            int[] at = { 7, 15, 20, TremorLands, 33, 44, 56 };
            for (int i = 0; i < at.Length; i++) m.Key(at[i], slam.keys[i].pose, slam.keys[i].ease);
            m.Hit(TremorLands, 29, new[] { HitPoint.Fist, HitPoint.FistF }, 8, HitLevel.Overhead, new Vector2(1.9f, -2.2f), stun: 24, hitstop: 8, shake: 0.30f,
                    knockdown: true, heavy: true, radius: 0.16f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead)
                .Armour(7, 29)
                .Cue(6, TremorTellCue).Cue(TremorLands, FaultCue)
                .Fx(TremorLands, 29, FxKind.TrailFist);
            foreach (var (ahead, after) in Shocks)
                m.extraHazards.Add((TremorLands, new HazardDef
                {
                    id = Shock, telegraphFrames = after, strikeFrames = 3, endsWithMove = true, size = new Vector2(0.74f, 0.34f),
                    hit = new HitWindow { dmg = 6, level = HitLevel.Low, kb = new Vector2(0.5f, 5.2f), stun = 22, hitstop = 6, shake = 0.16f, knockdown = true, heavy = true, postureMul = 1.2f },
                    telegraphCue = MarkCue, strikeCue = ShockCue,
                }, ahead, false));
            return m;
        }
    }
}
