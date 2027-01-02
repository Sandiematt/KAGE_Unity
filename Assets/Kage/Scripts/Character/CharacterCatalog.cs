using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// Every character entry and part set (ADR-0005), one line each. A new character adds its roster file,
    /// its part-set file and one line to each list below.
    /// </summary>
    public static class CharacterCatalog
    {
        static Dictionary<string, CharacterDef> _defs;
        static Dictionary<string, IPartSet> _partSets;

        /// <summary>
        /// A fresh save holding Kagetsu, the katana family's reference weapon (ADR-0006). A new player starts with the plain Mumei
        /// (<see cref="Rules.GameRules.StarterWeaponId"/>), but the catalog's Kage is the reference fighter every fight test, the baseline
        /// replay and the dev arena measure against, so he keeps the weapon the numbers are x1 for.
        /// </summary>
        static Rules.SaveData ReferenceSave()
        {
            var s = Rules.GameRules.DefaultSave(false);
            s.owned.weapons["kagetsu"] = 1;
            s.equipped.weapon = "kagetsu";
            return s;
        }

        static void Register()
        {
            // Shared cues are also needed by headless catalog validation before scene load.
            Hazard.RegisterCues();
            RaikonAbilities.RegisterCues();
            RaikonAscendant.RegisterCues();
            // ---- characters ----
            Add(KageCharacter.Def(ReferenceSave()));     // the reference Kage: Kagetsu, the katana family's x1 weapon (tests, the dev arena's default)
            Add(Ronin.Def());              // dev only: today's recolour
            Add(TestHeavy.Def());          // dev only: the mass-3 dummy (SAN-68)
            Add(OrderFootman.Def());
            Add(OrderGuard.Def());
            Add(OrderHalberdier.Def());
            Add(OrderMute.Def());
            Add(OrderMirror.Def());
            Add(OrderStalker.Def());
            Add(OrderPowder.Def());
            Add(OrderDancer.Def());
            Add(OrderLamp.Def());
            Add(OrderBreaker.Def());
            Add(OrderRunner.Def());
            Add(OrderShieldbearer.Def());
            Add(OrderIronclad.Def());
            Add(HollowHusk.Def());
            Add(OrderChainthrower.Def());
            Add(HollowShade.Def());
            Add(HollowFlicker.Def());
            Add(HollowTutorial.Def());
            Add(HollowWard.Def());         // the Act II road Hollows (SAN-159)
            Add(HollowMimic.Def());
            Add(Raikon.Def());            // the Act I boss (sprites: SAN-198; fight: SAN-107)
            Add(Kuroe.Def());              // the first Act I sub-boss (SAN-103)
            Add(Garan.Def());              // the second Act I sub-boss (SAN-104)
            Add(Hisame.Def());             // the third Act I sub-boss (SAN-105)
            Add(Shiden.Def());             // the fourth Act I sub-boss (SAN-106)
            Add(Tsugumi.Def());            // the first Act II sub-boss (SAN-163)
            Add(Sayo.Def());
            Add(Utsushi.Def());
            Add(Kasane.Def());
            Add(Akari.Def());
            Add(Gonryu.Def());             // the first Act III sub-boss (SAN-342)
            Add(Shizune.Def());            // the second (SAN-343)
            Add(Moro.Def());               // the third (SAN-344)
            Add(Nagi.Def());               // the fourth (SAN-345)
            Add(Soma.Def());               // the fifth (SAN-346)
            Add(Takashi.Def());            // the boss of Act III
            Add(CorruptedRem.Def());       // the boss of Act IV
            foreach (string id in HollowEchoes.Ids) Add(HollowEchoes.Def(id, _defs[HollowEchoes.Original(id)]));       // Act IV: the three bosses and five mini-bosses in Hollow violet
            Add(FootmanBoss.Def());        // dev only: the two-phase test boss (SAN-102)
            Add(YoungKage.Def());          // the Interlude spar's player: fixed, ignores the loadout (SAN-158)
            Add(YoungRem.Def());           // the Interlude spar's foe (SAN-158)
            Add(TollSoldier.Def());        // the Act III prelude Order officer (SAN-316, NonFighter)
            Add(Merchant.Def());           // the Act III prelude weapon merchant (SAN-316, NonFighter)

            // ---- part sets ----
            Add(new KagePartSet());
            Add(new RoninPartSet());
            Add(new OrderFootmanPartSet());
            Add(new OrderGuardPartSet());
            Add(new OrderHalberdierPartSet());
            Add(new OrderMutePartSet());
            Add(new OrderMirrorPartSet());
            Add(new OrderStalkerPartSet());
            Add(new OrderPowderPartSet());
            Add(new OrderDancerPartSet());
            Add(new OrderLampPartSet());
            Add(new OrderBreakerPartSet());
            Add(new OrderRunnerPartSet());
            Add(new OrderShieldbearerPartSet());
            Add(new OrderIroncladPartSet());
            Add(new HollowHuskPartSet());
            Add(new OrderChainthrowerPartSet());
            Add(new HollowShadePartSet());
            Add(new HollowFlickerPartSet());
            Add(new HollowTutorialPartSet());
            Add(new HollowWardPartSet());
            Add(new HollowMimicPartSet());
            Add(new RaikonPartSet());
            Add(new KuroePartSet());
            Add(new GaranPartSet());
            Add(new HisamePartSet());
            Add(new ShidenPartSet());
            Add(new TsugumiPartSet());
            Add(new SayoPartSet());
            Add(new UtsushiPartSet());
            Add(new KasanePartSet());
            Add(new AkariPartSet());
            Add(new GonryuPartSet());
            Add(new ShizunePartSet());
            Add(new MoroPartSet());
            Add(new NagiPartSet());
            Add(new SomaPartSet());
            Add(new TakashiPartSet());
            Add(new CorruptedRemPartSet());
            Add(new YoungPartSet(YoungKage.Id, YoungPartSet.KageTones));   // SAN-158
            Add(new YoungPartSet(YoungRem.Id, YoungPartSet.RemTones));     // SAN-158
            Add(new SurvivorPartSet());    // a speaker's look: no character entry here, he never fights (SAN-136)
            Add(new TollSoldierPartSet());
            Add(new MerchantPartSet());
            foreach (var p in CheckpointNpc.PartSets()) Add(p);
        }

        static void Add(CharacterDef d) => _defs[d.id] = d;
        static void Add(IPartSet p) => _partSets[p.Id] = p;

        static void Ensure()
        {
            if (_defs != null) return;
            _defs = new Dictionary<string, CharacterDef>();
            _partSets = new Dictionary<string, IPartSet>();
            Register();
        }

        /// <summary>A copy of the entry with this id (change it freely), or null.</summary>
        public static CharacterDef Get(string id)
        {
            Ensure();
            return id != null && _defs.TryGetValue(id, out var d) ? d.Clone() : null;
        }

        /// <summary>The part set with this id, or null.</summary>
        public static IPartSet PartSet(string id)
        {
            Ensure();
            return id != null && _partSets.TryGetValue(id, out var p) ? p : null;
        }

        /// <summary>Every registered character id.</summary>
        public static IEnumerable<string> Ids
        {
            get { Ensure(); return _defs.Keys; }
        }
    }
}
