# Act IV: Hollow Point

The contract for Act IV's tickets: names, ids, files and order. What it is made from is the owner's specification, [act4-spec.md](act4-spec.md) (2027-01-02). Where the two differ, this page wins and says why. A ticket that needs another id or name changes it here first. The label `account:...` on a ticket in Linear says which account works on it.

## The owner's orders

- **Rem looks exactly as in the owner's pictures**, and he fights as in the specification.
- **No EditMode and no PlayMode tests**, and no simulated fights in their place. The specification's gates that name tests are replaced: the code compiles (`py Tools/kage_compile.py`), the roads pass (`py Tools/kage_roads.py`), his moves pass (`py Tools/kage_combat/characters/corrupted_rem_contract.py`), the sets and the content references are verified, and somebody looks at review pictures. No new test files.
- **The Witness stays empty**: a name on the map with `ComingSoon = true`. No fight, no moves, no sprites, no effects, no scenes.
- **One plain purple background for the whole act** (the owner, 2027-01-02: "a plain purple scene, that's enough"): a purple sky, at most a soft gradient, and the floor. No landmarks, no props, no tint per boss. Light enough that near-black Rem and the dark violet echoes stand out.
- The performance rules of `AGENTS.md` hold for everything here.

## The map

Chapter `act4`, "Act IV", "Hollow Point", "The road to the Witness", after `act3`. Then chapter `witness` with the one stage `act5.witness`. The weapons of the second phase are held in both (`GameRules.PhaseAt`).

| # | Stage id | Kind | Name | Power | Foes |
| --- | --- | --- | --- | --- | --- |
| 1 | `act4.stretch1` | stretch | The Fractured Threshold | 1,010 | numbers, 3 fights, 8 waves: Shade, Husk |
| 2 | `act4.stretch2` | stretch | The Thunder Scar | 1,035 | climbing, 3 fights, 9 waves: Flicker, Ward, Hollow Stalker |
| 3 | `act4.sub1` | sub-boss | **Hollow Raikon**, Echo of the Lightning Ascendant | 1,065 | `hollow_raikon` |
| 4 | `act4.stretch3` | stretch | The Shattered Courtyard | 1,090 | numbers, 3 fights, 9 waves: Mimic, Ward, Shade |
| 5 | `act4.stretch4` | stretch | The Ringed Abyss | 1,115 | climbing, 3 or 4 fights, 9 waves: Flicker, Mimic, Hollow Dancer |
| 6 | `act4.sub2` | sub-boss | **Hollow Akari**, Echo of the Memory Blade | 1,145 | `hollow_akari` |
| 7 | `act4.stretch5` | stretch | The Fading Archive | 1,170 | numbers, 4 fights, 10 waves: Ward, Husk, Hollow Halberdier |
| 8 | `act4.stretch6` | stretch | The Silent Fracture | 1,195 | climbing, 4 fights, 10 waves: Mimic, Husk, Hollow Mute |
| 9 | `act4.sub3` | sub-boss | **Hollow Takashi**, Echo of the Master's Flow | 1,225 | `hollow_takashi` |
| 10 | `act4.stretch7` | stretch | The Memory Vein | 1,245 | numbers, 4 fights, 10 waves: all five Hollows, Hollow Breaker |
| 11 | `act4.stretch8` | stretch | Hollow Point Approach | 1,265 | climbing, 4 fights, 10 waves: everybody |
| 12 | `act4.boss` | boss | **Corrupted Rem**, Echo of a Brother | 1,300 | `corrupted_rem` |
| | `act5.witness` | boss | **The Witness**, Architect of Echoes | – | `witness`, coming soon |

Kanji: Hollow Raikon 雷, Hollow Akari 霧, Hollow Takashi 父, Corrupted Rem 弟, the Witness 鏡.

On a road at most 4 foes are up and 2 attack (`EngagementManager`). A cleared gate gives a quarter of his health back, the last one nothing.

**The mini-bosses of Act III in Hollow colours** have ids of their own: `hollow_stalker`, `hollow_dancer`, `hollow_halberdier`, `hollow_mute`, `hollow_breaker`. Each is the `order_...` fighter with his drawings, moves and ways on ledges, repainted.

## The three echoes

`hollow_raikon`, `hollow_akari` and `hollow_takashi` are Raikon, Akari and Takashi as they are: the same sprite sets, moves, phases and directors, in violet, with more health, damage and guard. No atlas and no move is copied.

- **How:** much of the code asks for a fighter by his id (`CharacterId == Raikon.Id`). A `CharacterDef` therefore says whom it repeats (`echoOf`), `Fighter.CharacterId` goes on answering with that one, and what is shown or counted (name, health, stage, portrait, map) uses the def's own id. So no line of the three fights changes.
- **Repainting:** `SpriteHollow.shader` lays the sprite's brightness on the ramp of `EchoPalette` and leaves the ink lines and the white flash alone. `Vfx.HollowOverride.cs` does the same to the effects of a fighter who is an echo.
- **For whoever makes an effect:** `using var voice = Vfx.As(fighter)` round the code that makes it, and everything it asks `MeshKit`, `AddHDR`, the particles or `GameFeel.Flash` for comes out violet for an echo and as written for anybody else. A mark of a blow that no guard stops asks `Vfx.Danger(colour)` for its crimson and `Vfx.Within(colour, stops)` for the gold in it, or `Vfx.Warning()` for the whole of a mark that nothing stops. What stops a blow is read from the blow itself: `Vfx.StopsOf(window)`, or `Vfx.WhatStops(fighter)` for the next one of his move. A ghost of a sprite is drawn with `SpriteFighterView.HollowMaterial`.
- **Two warnings, the same in the whole act** (2027-01-02):
  - **Magenta `#FF4FD8` round a clear lavender-white heart `#F1DEFF`:** no guard stops it, a parry or a dodge does. It is the crimson and gold of the bosses, and only Hollow Raikon and Hollow Takashi have such blows.
  - **Magenta all through, with no white in it:** neither guard nor parry stops it. Everything magenta of Corrupted Rem's is this. So is whatever a hazard does, and whatever is thrown that can't be parried.
  - Where a cut that can be parried and something thrown that can't come on the same beat (Raikon's Gale Sever), the sign is the worse of the two.
  - The five mini-bosses have no blow that gets past a guard, and so no magenta.
- **What must stay readable** in Akari's rings: gold that can be parried becomes pale lavender-white `#F1DEFF`, crimson that nothing stops becomes magenta `#FF4FD8`, the safe floor stays ivory `#FFF8F0`, a late beat is violet `#9A4DFF`. None of her magenta rings can be parried. The tenth of the last ten is pale in a magenta wreath, as the original is gold in a crimson one: that one can be guarded and parried.

`EchoPalette` is this act's. `HollowPalette` is older, the clothes of Act II's Hollows, and stays as it is.

## Corrupted Rem

Kage's brother, or what the Core made of its memory of him. Three phases on one body: family steel and a claw; what the three bosses left in him; then all of it at once. [His move sheet](act4-sprite-moves/corrupted_rem.md) has every frame, and `corrupted_rem_contract.py` is where the numbers live.

**How he looks** is settled by the owner's pictures, all in `docs/reference`:

| Picture | What it settles |
| --- | --- |
| `hollow-rem-front.png` | His proportions and every garment |
| `hollow-rem.png` | The side view that the game shows, the back with the crescent, both stances |
| `hollow-rem-parts.png`, `hollow-rem-parts.json` | Each part by itself, and his sword |
| `zankyo.png` | The sword, Zankyō, close up |
| `Tools/kage_combat/assets/corrupted_rem/Rem_rigged.fbx` | The owner's 3D model: 24,957 vertices, 1.80 m, Y up in the file, weighted to 25 Mixamo bones, its 4096 px paint inside. It is the same man as `hollow-rem-front.png`, without a sword |

- **The sword is Zankyō** (confirmed by the owner, 2027-01-02), as on the parts sheet: a long silver edge, a shorter black spine with a gold cap, an open slot between them, a crescent guard, a violet ribbon. `hollow-rem.png` is older and shows a plain katana. He has no scabbard.
- **He is built as Takashi was** (the owner, 2027-01-02, after he had refused a first version made of the 3D model's own surface): every garment and weapon a part of its own, modelled by hand and traced from the pictures, in few large shapes with flat, hard-edged tones and an ink contour. The 3D model is for proportions and for how things go round the back. He approved this look on 2027-01-02.
- **Young Rem is another fighter** (`young_rem`, the spar after Act I) and keeps his own drawings (the owner, 2027-01-02). Nothing of `corrupted_rem` is shown there, and nothing of his is changed for Act IV.
- **His body is drawn the same in all three phases**, because the pictures show one body. The claw, the three wisps, the static and the mask of phase III are live effects on his left hand, round him and on his face, and in no drawing. So they can grow, glitch and break, and the pictures stay true.
- **His face** is the black one of the pictures with two white eyes. The mask of phase III is a mask of violet light over it. When it breaks at the end, the face of the pictures is under it.
- He is about Kage's height (body scale 1.00).

**His colours of warning:** steel that can be parried glints lavender-white `#F1DEFF`, the claw that nothing stops tears magenta `#FF4FD8`. Never the other way round.

## Balance

SAN-394, 2027-01-02. **On paper only: nobody has played it and nothing was simulated.** The sums are in `output/act4/`, which git leaves out (`balance_gear.py`, `best_armour.py`, `boss_blows.py`, `balance_roads.py`).

**Who is meant.** Every stage won once with a B, all coins in Kannuki, and the best armour he was given (Shiden's). He reaches Takashi at level 11 with 148 health and x1.65 damage, and Rem at level 14 with 153 and x1.89. His weapon is at its highest level from Hollow Akari on.

| Boss | Health | A player who knows his weapon | The machine's pace | A typical blow | Heaviest he can guard | Heaviest he cannot |
| --- | --- | --- | --- | --- | --- | --- |
| Takashi, Act III | 1,231 | 2:34 | 2:50 | 9 to 12 % | 21 % | 24 % |
| Hollow Raikon | 1,159 | 2:19 | 2:33 | 6 to 7 % | 11 % | 14 % |
| Hollow Akari | 1,164 | 2:18 | 2:32 | 5 to 7 % | 11 % | 13 % |
| Hollow Takashi | 1,319 | 2:26 | 2:40 | 10 to 13 % | 23 % | 26 % |
| Corrupted Rem | 1,769 | 3:09 | 3:28 | 11 % | 20 % | 21 % |

- **Time** is health over what defence lets through, over his damage, over a pace. Earlier fights of the machine gave 4.1 (Takashi), 4.8 (Raikon) and 6.5 (Soma) damage a second at x1, 5.1 on average. **5.6 for a player who knows his weapon is a guess**, a tenth more. With the weapon only at level 5 it takes about a sixth longer.
- **Blows** are one clean hit in per cent of his bar, by phase, without the strings Raikon shares with the long sword. In the starter's armour they cost about one and a half times as much. Takashi's verdict, which kills, is not in the table.
- **Raikon and Akari strike lightly but often.** With equal gear the machine lost 5.8 bars a minute to Akari and 4.7 to Takashi.
- **Rem** lets a player who guards badly stand 9 or 10 clean hits, Takashi in Act III 9 to 11. What cannot be guarded costs half as much again as his usual blow.

**The roads.** Strain is the bars of health a road costs the machine's weak player over the bars he has there, 1.00 being Act II's last road. Act III's were walked (0.96 to 1.54). These are reckoned from those walks, kind of foe by kind of foe; the sum finds Act III's own roads again to within a tenth.

| Road | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Strain before | 0.88 | 0.90 | 0.66 | 0.72 | 1.42 | 1.53 | 1.23 | 1.45 |
| Strain now | 1.54 | 1.56 | 1.59 | 1.59 | 1.66 | 1.72 | 1.77 | 1.82 |
| Every blow of an old Hollow costs | x1.77 | x2.20 | x2.26 | x2.80 | x1.57 | x1.75 | x1.77 | x1.95 |
| In company, on top, for everybody | x1.10 | x1.10 | x1.15 | x1.20 | x1.10 | x1.10 | x1.15 | x1.15 |
| Heaviest blow, of his bar | 14 % | 13 % | 14 % | 16 % | 12 % | 14 % | 15 % | 16 % |

- **The five Hollows of Act II** hit as they did there, and their health is shared with Act II, so this act's damage has to make up for it. It counts for every blow of theirs on that road, whoever stands beside them (`always` in `engagement.json`). Company adds a tenth to a fifth (`damage`), as in Act III.
- **Act III's mini-bosses** don't get it: with it the Dancer's heel would take 22 % and the Breaker's leap 19 %. They cost a fifth more than in Act III everywhere (`FoeDamage`), and the Dancer, road 4's only one, has more health (2.70) so that road 4 holds the line.
- **The last wave of road 3 is not its hardest on paper** (2.4 bars, the sixth wave 3.0), because the Mimic is a mild foe. A Ward in place of one of its two Mimics would mend it. It was so before, too.

**Coins, XP and jade** stay: the rule for Act IV gives 265 coins a road, 580 an echo and 900 for Rem with a B (Act III: 215 and 470). He has about 3,200 left before Rem, enough for a second rare weapon and some of its levels. A legendary one still needs savings.

**What only the owner's playing can settle**

- How fast a good player really is. If Hollow Raikon takes him under 2:00 or over 2:45, all four healths move by the same share.
- Whether an old Hollow's blow feels too dear on road 4, and whether anybody notices that a Ward hits softer on road 5 than on road 3, and a Mimic softer on road 6 than on road 4, where the mini-bosses do the work. If the first, one more foe in road 4's waves is better than more damage.
- Akari's rings: how long they keep a player off her. The sum knows nothing of it.
- Rem's late guard, which fills again when he is left alone, and the Chorus: how much time they add.
- Whether the echoes' longer guard bars (a fifth more) are felt as harder or only as longer.

## Files and who owns them

Everybody works in one checkout, on `main`. A file has one owner at a time. In a file that several need, make a small exact edit, read it again just before, and never write it anew.

| Part | Files |
| --- | --- |
| Map, roads, look, words | `Rules/StageTable.ActFour*.cs`, `GameRules.*`, `JsTables.ActFour.cs`, `engagement.json`, `Stage/Backdrops/HollowPointBackdrop.cs`, `UI/Screens/CampaignScreen.cs`, `UI/Flow/CampaignView.cs`, `UI/HudPortrait.cs`, `GLOSSARY.md` |
| Echoes | `Shaders` and repainting, `VFX/Vfx.HollowOverride.cs`, `Character/Roster/HollowEchoes.cs`, `CharacterDef.echoOf`, the sprite roster's rows for them |
| Rem's body and states | `characters/corrupted_rem.py`, `corrupted_rem_parts.py` and its parts, `corrupted_rem_states.py`, `corrupted_rem_proof.py`, packing and import |
| Rem's attacks, drawn | `characters/corrupted_rem_family.py`, `corrupted_rem_siphon.py`, `corrupted_rem_hollow.py`, `Sprites/SpriteSplices.ActFour.cs` |
| Rem's fight, I and II | `Character/Roster/CorruptedRem.cs`, `PartSets/CorruptedRemPartSet.cs`, `Combat/Foes/CorruptedRemMoves.cs`, `Combat/CorruptedRemStyle.cs`, `Boss/Abilities/RemAbilities.cs`, `.Family.cs`, `.Siphon.cs`, `.Rewind.cs`, `RemCues.cs` |
| Rem's fight, III, and its effects | `RemAbilities.Hollow.cs`, `.Finale.cs`, `RemCues.Hollow.cs`, `VFX/Boss/Vfx.RemHollow.cs`, `Vfx.RemFinale.cs` |
| Rem's effects, I and II | `VFX/Boss/Vfx.RemStrikes.cs`, `Vfx.RemSiphon.cs`, `Vfx.RemGlitch.cs`, `Vfx.RemRewind.cs` |

**Cues** are the seam between fight and effects, as with Takashi: whoever makes the fight registers a cue silent (`RemCues.Silent`), whoever makes the effect registers the same name again with what it shows.

## Where this departs from the specification

- No tests, by the owner's order (above).
- `HollowPalette` in the specification is `EchoPalette` here. The name was taken.
- The specification draws a claw and a mask on him, and its own placeholder says to follow the pictures. The pictures have neither, so both are live effects (confirmed by the owner, 2027-01-02).
- The specification tints each boss arena after its first home. The owner wants one plain purple scene instead.
- `hollowSnare`, `sakuraGlitch` and `brothersCounter` are two clips each, before and after the catch. `memoryRewind` is the blow and `rewound` its second run. `siphonChain` has no clip: it is two others in a row.
