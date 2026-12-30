namespace Kage
{
    /// <summary>
    /// Akari, the Memory Blade (id "akari"), the Act II boss, with five iron rings on each forearm. Her numbers start from the JS row (10-data.js <c>akari</c>: health 600, defence 0.1,
    /// damage ×1.05, speed ×1.12, build 1.16, no grab), typed here because the SAN-154 export left her out of the generated tables; defence, damage, guard and brain are raised above
    /// Raikon's (2026-12-06), so the Act II boss is the harder fight. She fights as a sprite fighter (docs/act2-sprite-moves/akari.md): three phases of moves of her own and Tenfold Judgment
    /// at 15 % (<see cref="AkariFight"/>), pressed by her style (<see cref="AkariStyle"/>). The twin family gives her the two hands of the hidden rig and the footwork, and no
    /// blow: her buttons are her own too (<see cref="AkariMoves"/>).
    /// </summary>
    public static class Akari
    {
        public const string Id = "akari";
        public const float BodyScale = 1.40f;
        /// <summary>Added to the stage's AI level (<see cref="CharacterDef.aiSkill"/>): above Raikon's <see cref="RaikonAscendant.AiSkill"/>.</summary>
        public const float AiSkill = 0.35f;
        /// <summary>Further off than this she runs in instead of walking, in the phases that want him close (<see cref="AkariFight.EnterPhase"/>). The Crimson Orbit has him where she wants him.</summary>
        public const float RunsInBeyond = 2.4f;

        public static CharacterDef Def()
        {
            AkariFight.Register();
            var d = new CharacterDef
            {
                id = Id, partSet = Id, displayName = "Akari", title = "the Memory Blade",
                bodyScale = BodyScale,
                scaleContactRadii = true,
                jsHealth = 600,
                healthMul = HealthTuning.MulOf(Id),     // Tuning/health.json, as every foe's (SAN-110)
                // the Act II boss fights above Raikon (2026-12-06, owner: "make her harder than raikon"): more defence than his .16, more damage than his ×1.1, a sharper brain than his
                // +0.3, and a guard bar that breaks less easily than the spec's 100 / 1.45 (his phase tempo is matched and passed in AkariFight's phase tables)
                defense = .2f,
                // 1.2 until 2026-12-30: the blows of the rings are lighter than the fans' were, and she emptied Kage's bar no faster than Raikon (AkariDifficultyTests)
                damageMul = 1.4f,
                speedMul = 1.12f,
                postureMax = 110f,
                aiSkill = AiSkill,
                groundSpeedMul = 1.25f,
                runInBeyond = RunsInBeyond,
                flags = CharacterFlags.NoGrab,
                family = WeaponFamilies.Twin,
                moveSet = AkariMoves.Build,
                // the boss archetype, as Raikon's (2026-12-15). Her style makes every attack; the profile only answers the blows the style passes on, so no grab or kunai of it runs.
                aiProfile = "boss",
                colors = new FighterColors(KMath.Hex("#FF66B2"), KMath.Hex("#FFB3D9"), KMath.Hex("#1D1A22")),
                bossId = Id,
                oneButtonGuard = 0.95f,
            };
            foreach (var id in AkariFight.AllAbilityIds) d.abilities.Add(id);
            return d;
        }

        /// <summary>
        /// Her three phases: the Iron-Ring Duelist at full health, the Crimson Orbit at 80 %, Hannya at 40 %, each shift a move that shows it. Tenfold Judgment comes once, at 15 %, and is no
        /// phase. A phase's opening calls her rings back. The rate of her moves goes up with the phases, their windups with it.
        /// </summary>
        public static BossDef Boss()
        {
            AkariFight.Register();
            var js = BossDef.FromJs(Id);
            var b = new BossDef { id = Id, name = js?.name ?? "Akari", title = js?.title ?? "the Memory Blade", artCard = js?.artCard };
            float[] at = { 1f, AkariFight.OrbitAt, AkariFight.HannyaAt };
            MoveDef[] shifts = { null, AkariFight.ShiftOrbit, AkariFight.ShiftHannya };
            for (int i = 0; i < at.Length; i++)
                b.phases.Add(new PhaseDef
                {
                    name = AkariFight.PhaseNames[i], at = at[i], abilities = AkariFight.PhaseAbilities(i), stance = AkariFight.PhaseStances[i], enterMove = shifts[i], aggressive = i > 0,
                    speedMul = AkariFight.PhaseSpeed[i], cooldownMul = AkariFight.PhaseCooldown[i], damageMul = AkariFight.PhaseDamage[i], moveRateMul = AkariFight.PhaseRate[i],
                    onEnter = AkariFight.EnterPhase, windRampFrames = 54,
                    // one seed, so that a new phase's breeze is the last one's grown stronger
                    wind = i switch
                    {
                        0 => Wind.Blowing(new(-.45f, .05f), .55f, 53, .55f),
                        1 => Wind.Blowing(new(-1.35f, .14f), 1.1f, 53, .72f),
                        _ => Wind.Blowing(new(-2.35f, .26f), 1.65f, 53, .92f),
                    },
                });
            b.phases[2].lastStand = AkariFight.Requiem;
            b.phases[2].lastStandAt = AkariFight.RequiemAt;
            b.Validate();
            return b;
        }
    }
}
