# Hollow Rem · Echo of a Brother

**Act IV, the Core · Fourth sub-boss · `core.echo4` · Recommended Power 1,230**

The player has already fought this duel as a child. Rem still opens with the family rising cut. He still drops his sword halfway through. This time, **the Core keeps swinging it.**

![Hollow Rem with Zankyō, rear view and empty-hand guard](reference/hollow-rem-zankyo.png)

[Transparent parts sheet](reference/hollow-rem-parts.png) · [23 named parts and suggested pivots](reference/hollow-rem-parts.json) · [Zankyō weapon detail](reference/zankyo.png)

[Front A-pose for modeling](reference/hollow-rem-front.png) · [Art prompts](reference/hollow-rem-prompts.md) · [Progression plan §3.4](power-scaling-and-progression-plan.md#34-the-core--the-echo-system-tier-legendary-peak--defeat-the-witness)

## Place in the story

The [progression plan](power-scaling-and-progression-plan.md) puts Hollow Rem between Hollow Takashi and The Witness. It gives him **470 base HP, 6% defence, 1.32× damage, 1.14× speed and two phases**. Use these as starting values before encounter scaling. The story bible (pp. 3–5, 7–8) gives Rem Kurokumo Yoroi, Shinsen and the faster family style. The following encounter, lines and timings are proposed for playtesting.

Kage meets a memory of his brother guarding the last door. The Core can replay the spar up to the moment the boys were interrupted. It has no memory of who won. Keep the living Rem's reunion for after The Witness. The Witness can copy Kage. This echo only repeats Rem's own movements.

* **Entrance.** Two wooden taps sound over the steel blade. Rem takes the stance from the training yard. **Rem** says “First one down loses.” **Kage** answers “We never finished that one.”
* **Half health.** Rem opens both hands. Zankyō falls and rings once. The silver edge dissolves first. The gold-capped spine vibrates for one more beat before fading. **Rem** says “Hands, then.” Kage keeps his equipped weapon and full moveset.
* **Defeat.** Rem catches himself on one palm. Kage offers his hand. Rem reaches up and vanishes before their fingers touch. **Kage** says “We'll finish it when you wake up.” Clear the stage as a win. Suppress the lethal finisher and the spar's interrupted result.

## Character and rig

* **Read at fight distance.** Rem stands about Kage's height, lean and slightly stooped. His white eyes stay level even when his shoulders sag. Give the sword point a small tremor on the exhale. His hands go steady the instant he commits.
* **Family resemblance.** Keep [Young Rem's](../Assets/Kage/Content/CoreUI/UI/Img/young_rem_hud_portrait.png) high ponytail and crescent headband. The violet ties are frayed. One old crescent painted across the coat's back becomes the cue for the replay. Keep his black face bare and his silhouette human.
* **Kurokumo Yoroi.** One plate on his right shoulder, slate sleeves, black gloves, divided coat tails, wrapped shins. Follow the A-pose for glove colour and shoulder placement. Weight the headband tails and coat panels separately so neither crosses the lead hand during the tell.
* **Zankyō.** Hollow Rem alone wields this split-spine sword. The living brother keeps Shinsen. The long silver edge cuts and the shorter gold-capped spine remembers the stroke. During Unfinished Spar the open gap appears again in the hollow arc. Closing it signals the delayed cut. Start with a 1.05 m blade and 0.32 m grip. Only the long tip sets reach. The encounter grants no weapon unlock.
* **Palette.** Ink `#100E16`, coat `#292332`, sleeve `#625772`, headband `#9256A5`, guard `#C39B56`, eye `#FFFDF5`. Reserve bright violet `#CB92FF` for the active memory cue. Shape and sound also carry the warning.

### Parts sheet

![Hollow Rem in 23 separate pieces](reference/hollow-rem-parts.png)

The sheet faces right. It has nine head, clothing and torso pieces, seven arm and hand pieces, six leg and foot pieces, and one complete sword. The grip, fist and open palm are interchangeable. Use the grip twice for the two-handed pose. Hide the sword after the drop. Size the pieces against the stance sheet before rigging, especially the enlarged sword.

The JSON records pixel bounds, an interior pixel and a proposed pivot per part. The two ribbon rectangles overlap. Select them by connected alpha using their individual seeds. The sheet is source art for rigging, with no Unity import or bone bindings applied.

## Fight sheet

Frame numbers below count advancing combat ticks at 60 Hz, starting at 1. Each listed hit lasts three ticks and connects once. Recovery starts after the final active tick. All hits can be guarded at the right height or parried. Damage values are starting points before multipliers. For the signature move, preserve the stated cue and recovery times after speed modifiers.

### I · Family Form

Two hands low, tip forward. Rem closes quickly and leaves a long opening on landing. Give the player the same answer they learned in [Young Rem's spar](../Assets/Kage/Scripts/Character/Roster/YoungRemStyle.cs).

| Move and clip | Tell and use | Hit frames / base damage | Recovery and answer |
| --- | --- | --- | --- |
| Wrist Check · `rem.wrist` | Close. Front wrist rolls inward, then a short return cut | 11, 21 · mid 5 + mid 6 | 16f. Parry the return |
| Hilt Strike · `rem.hilt` | Close. Rear elbow rises and the pommel comes forward | 13 · mid 8 | 19f. Backstep and strike |
| Cut the Grass · `rem.grass` | Against standing guard. Rear knee dips and tip skims the floor | 23 · low 10 | 22f. Guard low or jump |
| Family Form · `rem.family` | At 1.5–3 m. Dash, rising cut, airborne downward finish. A solid white arc follows the sword | 20, 42 · mid 8 + overhead 13 | 30f grounded. Stand guard through the finish, hit him as he lands |

Open with Family Form once in range. Repeat at most once per 180 ticks. Never cancel the landing into a defensive read. In close quarters alternate the two short answers and use the low against sustained high guard.

### II · Empty Hands

At or below 50% HP, queue a single sword drop on the next grounded, actionable tick. Respect hitstun and a lethal hit. Cancel queued sword strings. Play a 42-tick non-damaging transition, then switch to `Idle@bare`. Rem widens his stance and reaches forward with an open palm. No forced equipment change for Kage.

| Move and clip | Tell and use | Hit frames / base damage | Recovery and answer |
| --- | --- | --- | --- |
| Two Quick Hands · `rem.hands@bare` | Close. Shoulder twitch, jab and cross | 9, 17 · mid 4 + mid 6 | 15f. Guard twice, jab back |
| Heel Hook · `rem.sweep@bare` | Close. Palm touches the ground before the leg sweeps | 20 · low 9 | 22f. Jump or guard low |
| Compass Kick · `rem.compass@bare` | At mid range. Back turns and the heel rises over his shoulder | 26 · overhead 13 | 24f. Stand guard, punish the turn |
| Unfinished Spar · `rem.spar@bare` | At 1.5–3 m. Same dash and rise as Family Form, now a knee and a descending heel. The landing leaves a hollow arc | 20, 42, 72 · mid 7 + overhead 10 + echo mid 12 | 32f after the echo. Hold guard for the third beat, or leave the arc |

**The one new rule** — A hollow arc still owes one cut. A solid arc is finished.

1. At tick 42 of Unfinished Spar, record the heel's landing point and facing. Draw a hollow crescent from that point to 1.6 m in front of it. A wooden tap sounds. The mark stays on the floor even if Kage crosses behind Rem.
2. At tick 60 the outline closes from both ends. A second tap sounds. At ticks 72–74 a single silver cut fills the marked area. The damaging region starts at the floor and ends 1.2 m up. It never tracks, turns or extends beyond the cue. Use the recorded facing for the guard check.
3. Rem stays on one knee through tick 106. He cannot attack, turn, guard or dodge. A clean hit on Rem, a parry of the heel, a posture break, defeat or a reset cancels the pending cut and its cue. A regular block leaves it armed. A parry of the echo ends the hit immediately. Release the mark after the hit.
4. Teach this once at the first safe opportunity in phase II. Leave at least 240 ticks between starts. Keep one pending cut maximum. Ordinary kicks never leave a hollow arc.

**Retry tip** — “Watch his landing. If the crescent stays open, guard one more cut.”

## Unity handoff

* Proposed fighter id `hollow_rem`. Keep `young_rem` intact. Use a dedicated `FoeStyle` and moves patterned on [Soma's kit](../Assets/Kage/Scripts/Combat/Foes/SomaMoves.cs). Use the [spar](combat-flow.md) for pose references. Keep separate attacks for each stance, including two close answers in each. Run the replay from combat ticks and an explicit hit region. VFX only draw its state.
* Author one fighter set with default and `@bare` locomotion, defence, reactions and defeat, eight attacks above, plus the sword drop. Use a separate prop for the falling blade. Keep the crouched end of the heel clip for the replay. Avoid a second fighter, extra camera or a full duplicate animation set for the echo.
* Export 384 px cells with `Tools/kage_combat/optimize_sheets.py`, matching `Depth/` and `*_anims.json` rects, anchors and poses. Cap sheets at 4096. Use 30 fps for regular motion and reactions, 34 fps for attacks and dodges. Keep the fight and live ink smears at 60 FPS. Preserve bones and hitboxes when skipping hidden meshes.
* Put the set under `Assets/Kage/Content/Sprites/`, group `Boss_hollow_rem`. Use ASTC 6×6 and R8 on mobile/WebGL, BC7 and BC4 on desktop. Bake the manifest with `SpriteSheetImport.BuildRoster`, run `VerifyRoster`, `ContentGroups.Sync` and `ContentBuild.CheckReferences`. Load asynchronously. Measure both fighters together within the mobile/WebGL 256 MiB resident sprite budget.

### First playtest

- [ ] A player who remembers the spar can punish the first landing. Confirm at least one light punish with the slowest available weapon after blocking the replay.
- [ ] Standing guard stops all three hits of Unfinished Spar. A side switch leaves the cut at the original mark. Check both walls and both facings.
- [ ] Slow playback, hitstop and pause keep the warning and hit aligned. A parried heel, interrupted knee pose or retry leaves no stray hit.
- [ ] Crossing half health in the air or during a combo triggers the drop once when safe. A lethal blow still ends the fight.
- [ ] Victory advances to The Witness without a finisher, spar result, forced weapon loss or change to Young Rem.
