using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's four-beat advancing fan combination (fan5). Its damage is the authored (JS) number on every window like every move of hers
    /// (<see cref="AkariFight.Dmg"/>; the twin family's multiplier does not count), a gem glint opens it, and the closing overhead leaves her
    /// 19 frames to punish (2026-12-21: it was raw family-scaled damage, uncued, with an 11-frame recovery and a thinner closing circle).
    /// </summary>
    public static class AkariAbilities
    {
        public const string PetalWaltzId = "akari.petalWaltz";

        public static MoveDef PetalWaltzMove { get; private set; }

        static readonly HitPoint[] Fans = { HitPoint.Blade, HitPoint.BladeN };

        static Pose T() => new Pose().Dual();

        static readonly HitPoint[] Lead = { HitPoint.BladeN };
        static readonly HitPoint[] Rear = { HitPoint.Blade };

        /// <summary>Registers her abilities in the <see cref="AbilityCatalog"/>. Idempotent.</summary>
        public static void Register()
        {
            PetalWaltzMove ??= PetalWaltz();
            AbilityCatalog.Register(new AbilityDef
            {
                id = PetalWaltzId, move = PetalWaltzMove, cooldownFrames = 60 * 5,
                range = new Vector2(0.35f, 1.6f), chance = 0.3f,
            });
        }

        /// <summary>The frames of the Petal Waltz: the closing overhead's window ends on 51, so 19 frames of recovery follow it.</summary>
        public const int PetalWaltzFrames = 70;

        static MoveDef PetalWaltz()
        {
            var m = new MoveDef(PetalWaltzId, "Petal Waltz", PetalWaltzFrames)
                .Key(9, T().Hip(-.06f, -.14f, 5f).Chest(4f).Feet(.28f, -.31f)
                    .HandN(.19f, 1.32f).BladeN(106f).HandF(-.06f, 1.05f).Blade(145f), Ease.OutQuad)
                .Key(17, T().Hip(.08f, -.11f, -4f).Chest(-8f).Feet(.38f, -.24f)
                    .HandN(.67f, 1.11f).BladeN(4f).HandF(-.12f, 1.27f).Blade(118f), Ease.OutExpo)
                .Key(23, T().Hip(-.02f, -.16f, 3f).Chest(4f).Feet(.31f, -.28f)
                    .HandN(.30f, 1.28f).BladeN(76f).HandF(.12f, 1.19f).Blade(106f), Ease.InOutQuad)
                .Key(27, T().Hip(.08f, -.16f, -5f).Chest(-9f).Feet(.39f, -.24f)
                    .HandN(-.10f, 1.18f).BladeN(138f).HandF(.68f, .97f).Blade(-14f), Ease.OutExpo)
                .Key(33, T().Hip(-.02f, -.24f, 2f).Chest(-6f).Feet(.34f, -.31f)
                    .HandN(.39f, .69f).BladeN(-42f).HandF(.18f, 1.1f).Blade(80f), Ease.InOutQuad)
                .Key(36, T().Hip(.06f, -.17f, -4f).Chest(-9f).Feet(.36f, -.25f)
                    .HandN(.67f, .97f).BladeN(4f).HandF(.13f, 1.19f).Blade(84f), Ease.OutQuad)
                .Key(41, T().Hip(.06f, -.05f, -3f).Chest(-4f).Feet(.32f, -.22f)
                    .HandN(.52f, 1.48f).BladeN(68f).HandF(.12f, 1.07f).Blade(30f), Ease.OutQuad)
                // the close: both fans brought down together through Kage on a step in
                .Key(45, T().Hip(0f, -0.14f, 6f).Chest(8f).Head(-4f).Feet(0.26f, -0.26f)
                    .HandN(0.2f, 1.46f).BladeN(110f).HandF(0.12f, 1.42f).Blade(126f), Ease.OutQuad)
                .Key(49, T().Hip(0.12f, -0.2f, -6f).Chest(-13f).Head(7f).Feet(0.42f, -0.24f)
                    .HandN(0.64f, 0.78f).BladeN(-44f).HandF(0.58f, 0.86f).Blade(-28f), Ease.OutExpo)
                .Key(53, T().Hip(0.12f, -0.2f, -6f).Chest(-13f).Head(7f).Feet(0.42f, -0.24f)
                    .HandN(0.62f, 0.76f).BladeN(-50f).HandF(0.56f, 0.84f).Blade(-34f))
                .Key(PetalWaltzFrames, AkariFight.LowGuard(), Ease.InOutQuad)
                .Move(13, 18, 2.1f).Move(24, 29, 1.8f).Move(34, 39, 1.4f).Move(45, 49, 1.8f)
                .Hit(16, 20, Lead, AkariFight.Dmg(4), HitLevel.Mid, new Vector2(0.4f, 0f), stun: 16, hitstop: 3, shake: 0.04f, radius: 0.15f)
                .Hit(26, 30, Rear, AkariFight.Dmg(4), HitLevel.Mid, new Vector2(0.4f, 0f), stun: 16, hitstop: 3, shake: 0.05f, radius: 0.15f)
                .Hit(36, 40, Lead, AkariFight.Dmg(4), HitLevel.Mid, new Vector2(0.5f, 0.2f), stun: 16, hitstop: 3, shake: 0.06f, radius: 0.15f)
                .Hit(47, 51, Fans, AkariFight.Dmg(9), HitLevel.Overhead, new Vector2(2.2f, 0.6f), stun: 24, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true,
                    radius: 0.15f)
                .Cue(2, AkariFight.GemCue).Cue(16, AkariFight.CutCue, sound: false).Cue(26, AkariFight.CutCue, sound: false)
                .Cue(36, AkariFight.CutCue, sound: false).Cue(47, AkariFight.FallCutCue)
                .Fx(14, 21, FxKind.TrailBladeN).Fx(24, 31, FxKind.TrailBlade).Fx(34, 41, FxKind.TrailBladeN)
                .Fx(46, 52, FxKind.TrailBlade).Fx(46, 52, FxKind.TrailBladeN).Fx(50, 50, FxKind.Dust)
                .Sword();
            foreach (var w in m.hits) w.fixedDamage = true;
            return m;
        }
    }
}
