namespace Kage
{
    /// <summary>
    /// Akari, the Memory Blade (id "akari"), the Act II boss: the owner's painting cut into a rig (<see cref="AkariPartSet"/>) with her two
    /// Crimson Blossom war fans, one in each hand (<see cref="AkariFans"/>). Her numbers start from the JS row (10-data.js <c>akari</c>: health 600,
    /// defence 0.1, damage ×1.05, speed ×1.12, build 1.16, no grab), typed here because the SAN-154 export left her out of the generated tables;
    /// defence, damage, guard and brain are raised above Raikon's (2026-12-06), so the Act II boss is the harder fight.
    /// Her fight is docs/akari-fans-combat.md (the revised spec): fan normals and strings, twenty-three signatures, six style moves, four fan arts, three phases
    /// and the Thousand Petal Requiem at 15 % (<see cref="AkariFight"/>), pressed by her style (<see cref="AkariStyle"/>). Her moves still ride the twin
    /// family's two-handed rig; her painted fans draw them (<see cref="AkariMotion"/>).
    /// </summary>
    public static class Akari
    {
        public const string Id = "akari";
        public const float BodyScale = 1.40f;
        /// <summary>Added to the stage's AI level (<see cref="CharacterDef.aiSkill"/>): above Raikon's <see cref="RaikonAscendant.AiSkill"/>.</summary>
        public const float AiSkill = 0.35f;

        public static CharacterDef Def()
        {
            AkariFight.Register();
            var d = new CharacterDef
            {
                id = Id, partSet = Id, displayName = "Akari", title = "the Memory Blade",
                bodyScale = BodyScale,
                scaleContactRadii = true,
                armStrikes = true,              // her fans sit 1.2 m out: a Kage pressed against her is struck by the arm that carries the fan
                jsHealth = 600,
                healthMul = HealthTuning.MulOf(Id),     // Tuning/health.json, as every foe's (SAN-110): 4.16, half again Raikon's health
                // the Act II boss fights above Raikon (2026-12-06, owner: "make her harder than raikon"): more defence than his .16, more damage
                // than his ×1.1, a sharper brain than his +0.3, and a guard bar that breaks less easily than the spec's 100 / 1.45 (his phase
                // tempo is matched and passed in AkariFight's phase tables)
                defense = .2f,
                damageMul = 1.2f,
                speedMul = 1.12f,
                postureMax = 110f,
                aiSkill = AiSkill,
                groundSpeedMul = 1.25f,
                flags = CharacterFlags.NoGrab,
                family = WeaponFamilies.Twin,   // the twin family's two-handed strikes; its blades are not drawn on her: her fans are painted
                bladeLength = .46f,             // her hit lines reach the fans' glowing edges
                // the boss archetype, as Raikon's (2026-12-15): "heavy", the Ironclad's, guarded one blow in eight, never parried, and thought 1.3 times
                // as long. Her style still makes every attack; the profile only answers the blows the style passes on, so no grab or kunai of it runs.
                aiProfile = "boss",
                colors = new FighterColors(KMath.Hex("#FF66B2"), KMath.Hex("#FFB3D9"), KMath.Hex("#1D1A22")),
                bossId = Id,
                oneButtonGuard = 0.95f,
            };
            foreach (var id in AkariFight.AllAbilityIds) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            return d;
        }

        /// <summary>
        /// Her three phases and the Requiem (spec §2): I at full health, II at 66 % (Crimson Petal: the shift, then the dance signatures), III at 33 %
        /// (Demon of Petals: the shift, then the demon's), the Requiem once at 15 %. Pools are cumulative; Lotus Prison is enabled from II (the style's
        /// guard read throws it, and it is in her signature pool from then). Her fan arts join by phase: Skyward Bloom and Spring Gale in I, the Hazy
        /// Moon in II, the Peony Wheel in III (AkariFight.FanArts.cs). Tempo (speed, cooldown, damage) per phase; her wind-ups are never compressed
        /// (move rate 1). Each phase's opening clears what she left out and sets its palette.
        /// </summary>
        public static BossDef Boss()
        {
            AkariFight.Register();
            var js = BossDef.FromJs(Id);
            var b = new BossDef { id = Id, name = js?.name ?? "Akari", title = js?.title ?? "the Memory Blade", artCard = js?.artCard };
            var p1 = new System.Collections.Generic.List<string>(AkariFight.NormalIds);
            p1.AddRange(AkariFight.StyleIds);
            p1.AddRange(AkariFight.PhaseISignatures);
            p1.AddRange(AkariFight.FanArtsI);
            p1.Add(AkariFight.GaleCheckId);
            var p2 = new System.Collections.Generic.List<string>(p1);
            p2.AddRange(AkariFight.PhaseIISignatures);
            p2.Add(AkariFight.LotusBindId);
            p2.AddRange(AkariFight.FanArtsII);
            var p3 = new System.Collections.Generic.List<string>(p2);
            foreach (var id in AkariFight.PhaseIIISignatures) if (!p3.Contains(id)) p3.Add(id);
            p3.AddRange(AkariFight.FanArtsIII);

            b.phases.Add(new PhaseDef { name = AkariFight.PhaseNames[0], at = 1f, abilities = p1.ToArray(), onEnter = AkariFight.EnterPhase });
            b.phases.Add(new PhaseDef
            {
                name = AkariFight.PhaseNames[1], at = AkariFight.Phase2At, abilities = p2.ToArray(), enterMove = AkariFight.ShiftII, aggressive = true,
                onEnter = AkariFight.EnterPhase,
            });
            b.phases.Add(new PhaseDef
            {
                name = AkariFight.PhaseNames[2], at = AkariFight.Phase3At, abilities = p3.ToArray(), enterMove = AkariFight.ShiftIII, aggressive = true,
                onEnter = AkariFight.EnterPhase,
            });
            b.phases.Add(new PhaseDef
            {
                name = AkariFight.PhaseNames[3], at = AkariFight.RequiemAt, abilities = p3.ToArray(), enterMove = AkariFight.Requiem, aggressive = true,
                onEnter = AkariFight.EnterPhase,
            });
            for (int i = 0; i < b.phases.Count; i++)
            {
                var p = b.phases[i];
                p.speedMul = AkariFight.PhaseSpeed[i];
                p.cooldownMul = AkariFight.PhaseCooldown[i];
                p.damageMul = AkariFight.PhaseDamage[i];
                p.moveRateMul = 1f;
                // PhaseController turns this breeze into world space and ramps it on both fighters.
                // Keep a common gust seed so the longer trains catch the same breeze as the short skirt.
                p.wind = i switch
                {
                    0 => Wind.Blowing(new(-.45f, .05f), .55f, 53, .55f),
                    1 => Wind.Blowing(new(-1.35f, .14f), 1.1f, 53, .72f),
                    _ => Wind.Blowing(new(-2.35f, .26f), 1.65f, 53, .92f)
                };
                p.windRampFrames = 54;
            }
            b.Validate();
            return b;
        }
    }
}
