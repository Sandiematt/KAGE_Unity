# Akari, the Memory Blade: three-phase redesign (script, fight, VFX)

Status: the three phases, the shifts and the palette were built on 2026-12-30, in the form of [the move and effect sheet](act2-sprite-moves/akari.md), which wins where the two differ. The script below is still a proposal. It replaces the four-step structure in `docs/akari-fans-combat.md` (I, II, III, Requiem as its own phase) with three
phases. The Requiem stays, as phase III's one-time finale. Every existing ability keeps a home; none is cut. The VFX follows the
costume-matched language: petals, fans, silk ribbons, sumi ink and gold trim, with no neon magenta.

## The story beat

Raikon sent Kage to the City of Echoes because "Akari knows what your brother was really planning". Akari was Takashi's best intelligence
operative in the Silent War, codename **Hannya**. She trained Sayo. Today she runs the Tachibana Tea House, a safehouse disguised as a teahouse.
Ten years ago Rem came to her bleeding and made her promise one thing: *keep Kage out of the Core.* She is not Kage's enemy. She fights him to
keep a promise, and each phase strips away one of her covers: the hostess, the operative, the demon she was in the war.

| Phase | Her cover | What the fight teaches | Emotional beat |
| --- | --- | --- | --- |
| I, The Silent Assassin (100–66%) | The hostess | Reading fan tells, guarding poison | She tests him and toys with him |
| II, The Crimson Petal (66–33%) | The operative | Controlling space: hazards, counters, guard reads | She starts to take him seriously |
| III, The Demon of Petals (33–0%) | Hannya, her war mask | Telling the real Akari from copies; the Requiem test | She gives everything to keep her promise |

## Script

New scenes for `Resources/Story/story_script.json`, matching Raikon's pattern (`before`, one scene per phase shift, `after`). Each line is
short enough to voice. New lines need ElevenLabs takes, and any rewording changes the clip id (see the voice pipeline).

**act2.boss.before**, at the Tachibana Tea House, at night

- akari: The tea's gone cold. You took your time, Lord Kage.
- kage: You know who I am.
- akari: I poured your first cup when you were six. You spilled it on your brother.
- kage: Raikon said you know what Rem was planning.
- akari: Raikon talks too much for a man who guards a door.
- kage: Then you talk. Where is he?
- akari: I made him a promise. I keep my promises, even the ones that hurt.
- akari: Turn around, Kage. Drink your tea somewhere far from here.
- kage: Not without my brother.
- akari: *(her rings chime one after the other as she takes her stance)* Then let's see if you're worth what he gave up for you.

**act2.boss.phase1**, the shift into II

- akari: Ah... you still guard high on the left. Rem used to scold you for it.
- kage: Stop talking about him like he's a memory!
- akari: Everything in this city is a memory. I'm only the one who refuses to forget.
- akari: The hostess is done pouring. Now you meet the operative.

**act2.boss.phase2**, the shift into III; the mask rises behind her

- kage: That mask...
- akari: The war called me Hannya. I buried her under ten years of tea and silence.
- akari: Rem made me swear to keep you out of the Core. If I have to become her again to keep that oath, I will.
- kage: Then become her. I'm still going through you.

**Requiem bark** (at 15%, one line, no scene): akari: *Close your eyes, Kage. Let the petals do the forgetting.*

**act2.boss.after**, finisher (her fate stays `killed`, as in the JS data)

- akari: Hah... he said you'd never stop. Stubborn, like your father.
- kage: Tell me what he was planning. Please.
- akari: Rem didn't go into the Core to take its power. He went in to tear the Echo System apart from inside.
- akari: Every memory Takashi shaved off this city is still in there. Rem wanted to give them back.
- kage: Then why erase mine?
- akari: Because the Core feeds on what you love. He couldn't let it find you.
- akari: *(presses a single ring into his hand)* He's still inside. I could only keep half my promise... go and keep the other half.
- kage: I will. Rest, Akari.

These story facts are proposals for the owner to confirm: Hannya, the tea house safehouse, Rem's promise, and the Core feeding on memories.

## The fight

Health and damage stay as they are; any retune is the owner's call (ADR-0010). Shift moves still push Kage away without damage.

| | I, Silent Assassin | II, Crimson Petal | III, Demon of Petals |
| --- | --- | --- | --- |
| Opens at | 1.00 | 0.66 | 0.33 (the Requiem fires once at 0.15) |
| Speed / cooldown / damage | 1 / 1 / 1 | 1.12 / 0.88 / 1.10 | 1.25 / 0.75 / 1.20 |
| Press / rest | 2.6–3.4 s / 1.6–2.1 s | 2.8–3.6 s / 1.2–1.6 s | 3.0–3.8 s / 0.9–1.2 s |
| Chance of a signature on a press | 50% | 65% | 80% |
| Phase rule | Close range only. She duels him. | Holds space: at most one hazard set out at a time | Deception: copies and blinks, with the real Akari marked |

### Phase I: The Silent Assassin (the hostess)

She stays grounded and close, and every threat is a fan the player can see.

- **Kit:** the normals and strings (Petal Waltz, the probe, the advancing crosscut), Twin Blossom, Smoke Step, Blink (one hop), Poison Petals
  (one volley), Returning Bloom (harmless on the way home), Tessen Thrust (an overhead), Swallow Vault, Shadow Flip, Blossom Arc.
- **Signature lesson:** Tessen Thrust. The folded fan is a stab with a long, readable tell; the burst afterwards punishes mashing.
- **Reads:** the evade and the parry only. No counter stance and no mix-ups yet, so the player learns her timing.

### Phase II: The Crimson Petal (the operative)

She stops dueling and starts setting traps. A held guard and corner camping now get punished.

- **Kit added:** Petal Storm (two columns), Withered Bloom, Crimson Gale, Whirling Lotus (no feint), Iron Blossom (counter stance),
  Lotus Prison (as a guard read only), Petal Burst (8 petals), False Opening, Kunai Fan, Aerial Dive.
- **Returning Bloom** now cuts on its way home. Mix-ups switch on (Ashibari, overhead, or the cross).
- **Hazard budget:** one storm *or* one seal set at a time. The gale may still spring it. This keeps the screen readable.
- **Signature lesson:** Crimson Gale plus her field: wind springs her traps, so the player learns to clear seals before she casts it.

### Phase III: The Demon of Petals (Hannya)

She is no longer holding back. The question becomes "which one is real?"

- **Kit added:** Mirror of Petals (two copies), Phantom Dash, Petal Cross, Thousand Cuts, **Petal Tornado**. The tornado moves here from II,
  so the demon owns the biggest set piece.
- **Upgrades:** Whirling Lotus feints 40% of the time; Tessen Thrust becomes unguardable after the red-pink tell; Petal Storm turns its
  centre column into a spike; Petal Burst gets 10 petals and the lotus seal; Returning Bloom ends in the blink cut.
- **The real Akari:** only she has her gold back rim and her lit eyes. Copies are flat plum ink with no gold.
- **Requiem (at 15%, once):** Thousand Petal Requiem as it is today: three blink cuts, each splitting off a breakable copy; aerial rain; three
  spike columns with an ivory safe strip; then the 1.4 s punish window where her aura dims. It is phase III's climax, not a fourth
  diamond on the boss bar.

The boss bar shows three diamonds with marks at 0.66 and 0.33. The Requiem gets a small petal tick at 0.15, so the player can see it coming.

## VFX

One rule runs through all three phases: **her painted art reads first.** Every effect is built from her costume (petals, fan ribs and
leaves, silk obi ribbons, seigaiha waves, sumi ink, gold trim) as flat shapes with hard edges. Additive glow is only for impact cores
(≤0.15 s). Her eyes are always the brightest point on her.

### Palette (sample the exact values from `AkariArt.cs`)

| Role | I | II | III / Requiem |
| --- | --- | --- | --- |
| Ink (main mass) | plum `#3A1530` | wine `#2E0F22` | near-black plum `#1A0D14` |
| Body (fills) | sakura `#F4A7C0` | crimson `#C8233F` | blood crimson `#8E1530` |
| Edge (trim, rims) | gold `#D4AF6A` | gold `#D4AF6A` | bright gold `#E8C77E` |
| Highlight (impact core only) | `#FFE9F0` | `#FFD9E2` | `#FFF1D6` |

Kept as they are: poison jade `#46D69B`, unguardable red-pink `#FF2D55`, Requiem safe ivory `#FFF4E2`. Removed: the magenta family
(`#ff66b2`, `#ff3d9a`, `#ff1493`). Gold stays at or below 10% of the VFX area.

### Her aura, by phase

| | I | II | III | Requiem |
| --- | --- | --- | --- | --- |
| Base | Ink outline + gold rim on her back edge (offset 0.06), 4 petals drifting from her sleeves | Same, plus 2 silk ribbons trailing her movement | Same, ribbons in crimson; 8 petals | Same |
| Signature | none | A half-open **folding fan** behind her hips (plum leaf, gold ribs, seigaiha band), ≤1.2× hip width. Snaps open on wind-up and folds on recovery | The lacquer **Hannya mask** (plum face, gold lines, crimson lips, small horns), ≤0.5× her height, ≥0.25× her height above and behind her head, alpha 0.4 at idle. Its eyes open on heavy wind-ups | **Lily halo** of flat petals with gold edges above the mask; **seigaiha wave** ellipse on the floor (radius ≤0.55× her height); the street goes dark |
| Always-on layers | 2 | 3 | 4 | 5 |

Removed: the glow sheath copies, the 108 flame tongues, the floor tendrils, the ring in front of her body, the sigil disc, and the horned cat-demon.

### Attacks, by family

| Family | I | II | III |
| --- | --- | --- | --- |
| Fan cuts (normals, strings) | Ink crescent along the fan rim, gold edge, 2–3 petal shards | Plus a silk ribbon tail | Crescent barbed with fan ribs; a heavy hit drops a gold fan-leaf mark that falls |
| Wind-up tell | Gold glint at the fan pivot + 3 petals spiralling into it (0.2 s) | Plus the hip fan snapping open | Plus the mask's eyes opening |
| Projectiles (darts, Returning Bloom, Petal Burst) | Hard petal blades, jade core for poison | Blade petals with gold edges and curved trails | Same, with a crimson ink trail |
| Ground hazards (storms, seals, mist) | — | Dashed floor marks exactly the hazard's width; columns as rising seigaiha bands; seals as flat lotus glyphs | Spike columns as ink brush strokes with gold tips |
| Blinks and copies | Paper-thin vertical slit, petals fall out | Same | Copies are flat plum ink with no gold; the real Akari keeps her gold rim |
| Set pieces | — | Petal Storm: petal wall + ribbons | Petal Tornado: a funnel of petals and ribbons around an ink core; Requiem as above |

### Phase shifts (≤1.4 s, under every floor mark)

- **Into II:** a ribbon spiral rises off her, the folding fan snaps open behind her hips, and a wave of petals pushes outward.
- **Into III:** the street goes dark, a gold brushstroke draws the Hannya mask behind her line by line, and the mask's eyes open on her last line.
- **Requiem:** petals rise off the floor, the lily halo unfolds, the seigaiha floor wave spreads out, then the ivory safe strip appears.

### Budgets

- Idle aura bounds: ≤1.35× her width, ≤1.15× her height. Nothing over her face, hands, fans or obi except during release (≤0.25 s).
- Nothing ambient more than 0.3 units into the space toward Kage.
- Petals: ≤8 at idle, ≤40 in a burst, from a pool. Every hit cue stays under 60 particles (as today).

## Pass criteria

- **Three phases:** the boss bar shows three diamonds; `BossPhaseChanged` fires twice; the Requiem fires once at 0.15 inside III.
- **Kit:** every existing ability plays in its phase (AkariKitUsageTests and the whole-kit coverage stay green).
- **Script:** the five scenes play at the right moments; the Requiem bark plays once.
- **VFX, P2 and P3 at idle, before vs after:** magenta neon pixels reduced by ≥90%; aura bounding-box area ≥45% smaller; her outline borders
  the background for ≥80% of its length; her eyes are the brightest point within 0.3 units of her.
- **Copies:** in a Mirror of Petals frame, a reviewer picks out the real Akari in under a second (gold rim and eyes).

## Implementation prompt

```
Implement docs/akari-three-phase-design.md.
1. Phases (AkariFight.cs, BossDef, Akari.cs): collapse to three phases at 1.00/0.66/0.33. Fold the Requiem
   into III as a one-time trigger at 0.15 HP. Move Petal Tornado from II to III. Apply the tempo, press/rest
   and signature-chance table. Enforce II's hazard budget in AkariDirector. Boss bar: three diamonds plus a
   petal tick at 0.15.
2. Script: add act2.boss.before / phase1 / phase2 / after and the Requiem bark to story_script.json, wired
   like Raikon's scenes. Queue the new lines for the ElevenLabs voice pipeline; don't reword existing lines.
3. VFX: rebuild AkariAura.cs and restyle Vfx.Akari / Vfx.AkariFans / Vfx.AkariInk / Vfx.AkariDemon to the
   palette, aura table, attack families and shift set pieces. Keep the public APIs, cue ids, hit windows,
   AkariRide/AkariOwned lifetimes, DreadOrder and the floor warnings.
4. Update docs/akari-fans-combat.md and GLOSSARY.md to the three-phase structure.
5. Verify: render every phase × {idle, wind-up, release, shift} and the Requiem with AkariConceptReviewRender;
   save before/after/compare sheets in Screenshots/act2-redesign/ and report every pass criterion as
   before → after. Run `unity recompile` before tests and never recompile during Play mode. Other sessions
   have uncommitted work in the Akari files: edit in place, don't stash.
```
