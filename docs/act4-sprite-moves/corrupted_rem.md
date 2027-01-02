# Corrupted Rem: the move sheet

The contract between his fight, his drawings and his effects. Who he is and how he looks is in [act4-design.md](../act4-design.md), what the owner asked for in [act4-spec.md](../act4-spec.md), section 5. **The tables below are written by `py Tools/kage_combat/characters/corrupted_rem_contract.py`** out of the table in that file, which also gives the sprites their timing (`corrupted_rem_timing.py`, `corrupted_rem_reach.json`) and says where the C# differs from it. To change a frame, change it there and in the C#, and run it.

## Phases

| | Health | Stance | `PhaseDef` | How it feels |
| --- | --- | --- | --- | --- |
| I, Half-Corrupted | 100–66 % | plain | 0 | The spar from their childhood, grown up, with something else on his left hand |
| II, Borrowed Scars | 66–33 % | `siphon` | 1 | Each boss again for one blow, and time that stutters |
| III, Full Hollow Singularity | 33–0 % | `hollow` | 2 | He hangs over the deck and never stops. Once, at 15 %: Chorus of Hollows |

720 health before its multiplier, defence .12, speed 1.18, sword 1.05 m from fist to point, the claw as far as 1.85 m. His guard bar is 110, 130 and 150 by phase. He cannot be thrown from phase II on. Meant to last 3 to 3.5 minutes.

## Rules every move keeps

- Frames are fight frames. All phases play at speed 1.
- **Lavender-white** (`#F1DEFF`) can be stopped: guarded and parried, whatever strikes. **Magenta** (`#FF4FD8`) can't, by a guard or by a parry: it is jumped, rolled through or left. The colour belongs to the blow and not to what it is made with. Every blow of the claw is magenta, and so are the edge of Memory Rewind's overhead, the bolt of Violet Skyfall and the heel of Hollow Reversal. All his other steel and his other kicks are lavender-white.
- **Hollow Reversal:** nothing stops the heel. The magenta is there on the frame the rings shut, 22 frames before the heel: 8 in which the fight stands still, and 14. Kage reels for 5 and is free from frame 7. A roll or a back step begun by frame 12 goes through it, and so does a dash away from him by frame 13. The heel goes at his head: a jump on the spot does not clear it.
- After the last blow of a string he is open for as long as the table's clip goes on.
- **Blink Cancel:** 6 frames stuck fast with a chime, then behind Kage. A parry turns him by itself, and costs Rem much guard.
- **Memory Rewind:** only when Kage got out of the overhead. At most once in 14 s, in phase III 12 s.
- **Memory Shards:** all three parried costs him 35 guard.
- **Phantom Predation:** all three parried and he falls out of the air, open for 60 frames.
- **Corruption Shell** (phase III): if Kage neither hurts nor parries him for 3.5 s, his guard bar empties itself by 8 a second.
- **Below half** of his health: Siphon Chain, two scars in a row and 38 frames open after them.
- **Chorus of Hollows:** once, at 15 %. The clash parried breaks the mask, and he kneels for 90 frames.

## The moves

`Blade` is Zankyō's long point, `Claw` his left hand with the live claw on it. *GS* is Great Sword Pack/great sword, *SS* Pro Sword and Shield Pack/sword and shield, *Axe* Pro Melee Axe Pack/standing, *Magic* Pro Magic Pack/Standing.

## How he chooses

`CorruptedRemStyle`, in the order it is asked. Every blow of his is an ability; the shared AI keeps his guard and his parry. The numbers are for phases I, II and III.

| What Kage does | How sure he is | What he has for it, the likeliest first |
| --- | --- | --- |
| Jumps | 56, 64, 74 % | I: Family Wheel, Swallow Rush. II: Hollow Echo Cut, Memory Shards, Violet Thunder Step. III: Rift Rend, Phantom Predation |
| Misses a blow | 58, 68, 78 % | I: Swallow Rush, Hollow Snare, Hilt Check, Crescent Vault. II: Violet Thunder Step, Violet Skyfall, Hollow Echo Cut, Hilt Check. III: Zero-Point Flurry, Rift Rend, Phantom Predation |
| One button, three times or more | 36, 42, 46 %, rolled for each press | I: Brother's Counter, Hilt Check, Crescent Vault. II: Hollow Reversal, Blink Cancel, Hilt Check. III: Phantom Predation, Corruption Crush, Hilt Check |
| Holds his guard for 26 frames | these 3.5 times as likely, all others half | I: Split Discipline, Hollow Snare, Family Wheel. II: Memory Rewind, Violet Skyfall, Hollow Echo Cut, Blink Cancel. III: Corruption Crush, Zero-Point Flurry |
| Holds it low | the same | I: Crescent Vault, Split Discipline, Hollow Snare. II: Memory Rewind, Violet Skyfall. III: Phantom Predation, Corruption Crush |
| Crowds him | the shove every boss has | I: Claw Riposte. II: Static Burst. III: Void Implosion. Beside it Hilt Check, in all three |
| Lies on the deck | – | nothing but Memory Shards and Corrupted Frames, which he sees coming while he gets up |
| Strikes | parries 50, 54, 38 %, and 10 more for each time the same blow came, to 76, 78, 66 at the most | Blows too quick to be seen: 50, 54, 40 % (`boss.json`, `deflects`). In the first two phases Takashi has .62 and .66 |
| None of it | – | anything of the phase that is ready and in reach and that Kage would not cut into, by weight |

- What has not been seen in this phase is four times as likely. What he has just done is a third as likely, and nothing comes three times running.
- After a blow that no string follows he rests 20, 17 and 13 frames. That is Kage's turn, on top of the end of the clip.
- Strings (`boss.json`, `strings`): 62, 74 and 86 % to go on, after 10, 8 and 5 frames. Met nobody, a quarter of that.
- A parry of his is answered after 13 frames, so that the answer can be guarded.
- **Brother's Counter** and **Hollow Reversal** have only what comes at them from the front with a blade or a limb. Neither goes into a string.
- **Siphon Chain** comes at most once in 9 s. Within 2.3 m it is Hollow Echo Cut and Blink Cancel, further off Memory Shards and Violet Skyfall.

<!-- tables: written by corrupted_rem_contract.py -->

### Phase I, Half-Corrupted (100 to 66 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.p1.swallowRush`<br>**Swallow Rush** | 80 | Blade 14–17 Mid 7<br>Blade 28–31 Mid 7<br>Blade 50–53 High 9 | 1.80, 1.20<br>1.80, 1.10<br>1.85, 1.45 | +0.40, +0.40, +0.55 | **38** held back: the third comes late | SS slash (2), Agile/Thrust Slash |
| `rem.p1.splitDiscipline`<br>**Split Discipline** | 88 | Blade 12–15 Mid 6<br>Blade 26–29 High 6<br>Claw 52–56 Low 11 | 1.80, 1.25<br>1.80, 1.50<br>1.75, 0.20 | +0.30, +0.25, +0.30 | **34** his left hand goes back: 18 frames of warning | SS slash, Axe melee attack backhand, Bosses/Mutant Swiping |
| `rem.p1.crescentVault`<br>**Crescent Vault** | 56 | Blade 24–28 Overhead 12 | 1.60, 0.70 | +2.60 | **8** off the deck; **10** over Kage, nothing touches him, until 18; **22** down behind him | Capoeira/au, Bosses/Flip Kick(1), Axe melee run jump attack |
| `rem.p1.hollowSnare`<br>**Hollow Snare** | 66 | none of his own | – | 0 | **8** the magenta glint, his left hand low and back; **26** the claw closes 2.4 m ahead along the deck, until 30; **36** nothing in it: open until the end | Magic 1H Magic Attack 01 |
| `rem.p1.snareThrow`<br>**What the Claw Holds** | 56 | none of his own | – | 0 | **2** the claw has Kage and drags him in; **20** Kage goes over him; **32** he strikes the deck 1.2 m behind him | Magic 2H Magic Attack 02 |
| `rem.p1.armadaSweep`<br>**Family Wheel** | 64 | Foot 14–18 Low 6<br>Blade 34–39 Mid 10 | 1.05, 0.20<br>1.55, 1.90 | +0.30, +0.35 | – | Capoeira/meia lua de compasso, GS slash (4) |
| `rem.p1.hiltCheck`<br>**Hilt Check** | 46 | Hilt 11–14 Mid 4<br>Knee 24–27 Mid 6 | 0.80, 1.25<br>0.60, 1.10 | +0.25, +0.30 | – | GS attack, Unarmed/Flying Knee Punch Combo |
| `rem.p1.clawRiposte`<br>**Claw Riposte** | 44 | Claw 14–18 Mid 4 | 1.30, 1.15 | +0.15 | **4** armoured until 13 | Bosses/Mutant Swiping |
| `rem.p1.brothersCounter`<br>**Brother's Counter** | 54 | none of his own | – | 0 | **4** the family Kasumi guard, the blade level at his eyes: a counter stance until 24 | GS blocking |
| `rem.p1.counterStab`<br>**First One Down** | 40 | Blade 10–13 Mid 11 | 1.95, 1.20 | +0.45 | – | Agile/Stabbing |

### Phase II, Borrowed Scars (66 to 33 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.t2.siphon`<br>**Borrowed Scars** | 76 | none of his own | – | 0 | **8** folded over his left hand; **28** the first wisp goes into him, then one every 10 frames; **62** thrown open; **72** he stands, three wisps round him | Akari Magic 2H Magic Area Attack 02 |
| `rem.p2.violetSkyfall`<br>**Raikon's Scar: Violet Skyfall** | 100 | Blade 18–22 Mid 10 | 2.05, 1.20 | +2.20 | **30** the sword goes up over his head: the mark under Kage, 34 frames of warning; **64** it comes down and the bolt falls, until 70 | Agile/Thrust Slash, GS casting |
| `rem.p2.thunderStep`<br>**Raikon's Scar: Violet Thunder Step** | 66 | Foot 16–19 Mid 7<br>Blade 34–39 Mid 11 | 1.00, 1.15<br>1.95, 1.15 | +1.80, +0.60 | – | Unarmed/Punch To Elbow Combo, GS kick (2), Axe melee attack horizontal |
| `rem.p2.memoryShards`<br>**Akari's Scar: Memory Shards** | 76 | none of his own | – | 0 | **10** three shards round him, his left hand before him; **26** the first leaves his hand; **38** the second; **48** the third | Akari Magic 1H Magic Attack 02, Akari Magic 1H Magic Attack 03, Akari Magic 2H Magic Attack 01 |
| `rem.p2.sakuraGlitch`<br>**Akari's Scar: Hollow Reversal** | 50 | none of his own | – | 0 | **4** two rings turn before him: a counter stance until 20 | Akari Magic 2H Magic Attack 03 |
| `rem.p2.reversalHeel`<br>**Hollow Reversal, the heel** | 48 | Foot 14–18 High 12 | 0.95, 1.45 | 0 | **0** the magenta ring, before the fight stands still for the catch: no guard and no parry stops the heel; **1** the rings have the blow, he goes over Kage backwards; **7** Kage is free again; **9** down behind him; **14** the heel: rolled through or left | Akari/Backflip, Akari/Hurricane Kick |
| `rem.p2.hollowEchoCut`<br>**Takashi's Scar: Hollow Echo Cut** | 80 | Blade 16–20 High 9<br>Foot 46–50 Low 8 | 1.90, 1.50<br>1.05, 0.20 | +0.45, +0.30 | **4** the blade runs out of his left fist: he has no scabbard; **20** the cut hangs in the air; **36** the back of the blade home in his left fist: the click; **46** the hanging cut tears open | Takashi/Withdrawing Sword, Takashi/Stable Sword Inward Slash, Takashi/Sheathing Sword, Takashi/Leg Sweep |
| `rem.p2.blinkCancel`<br>**Blink Cancel** | 68 | Blade 14–17 Mid 8<br>Blade 37–41 Mid 10 | 1.85, 1.20<br>1.85, 1.25 | +0.35 | **18** stuck fast in static until 24: the chime; **24** gone until 27, then behind Kage | Takashi/Stable Sword Outward Slash, SS slash (3) |
| `rem.p2.memoryRewind`<br>**Memory Rewind** | 66 | Blade 26–31 Overhead 14 | 1.80, 0.70 | +0.50 | **10** the sword over his head, magenta along its edge: no guard stops this one | GS casting |
| `rem.p2.rewound`<br>**Memory Rewind, once more** | 74 | Blade 34–38 Low 10 | 1.75, 0.25 | 0 | **0** the same blow backwards, until 18: a splice of the clip before; **20** low | GS slash (5) |
| `rem.p2.corruptedFrames`<br>**Corrupted Frames** | 86 | Blade 32–35 Mid 9<br>Blade 50–53 Mid 9 | 1.80, 1.20<br>1.80, 1.20 | +3.20, +3.20 | **8** the first pose-ghost is pinned across the arena; **16** the second: both lines are seen; **20** coiled | Takashi/Great Sword High Spin Attack |
| `rem.p2.glitchPush`<br>**Static Burst** | 40 | Palm 13–17 Mid 4 | 0.85, 1.25 | +0.12 | **3** armoured until 12 | Magic 2H Magic Area Attack 01, Takashi/Illegal Elbow Punch |

### Phase III, Full Hollow Singularity (33 to 0 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.t3.hollow`<br>**Full Hollow Singularity** | 90 | none of his own | – | 0 | **14** the three wisps break; **36** both hands to his face: the mask closes; **58** the roar, until 80; **84** he hangs over the deck | GS power up, Takashi/Susanoo/Mutant Roaring |
| `rem.p3.riftRend`<br>**Rift Rend** | 52 | Blade 20–25 High 11 | 1.90, 1.40 | +0.40 | **24** the crescent leaves along the deck, 9.5 m/s | GS slash (2), Takashi/Domain Expansion Cast/Floating |
| `rem.p3.phantomPredation`<br>**Phantom Predation** | 106 | Blade 18–21 Mid 8<br>Foot 36–39 Mid 8<br>Blade 60–65 Overhead 12 | 1.80, 1.20<br>1.20, 1.30<br>1.60, 0.60 | 0 | **9** gone until 12, then at his left; **27** gone until 30, then at his right; **46** gone until 49, then over him | GS jump attack, Akari/Flying Kick, Takashi/Susanoo/Mutant Jump Attack |
| `rem.p3.zeroPointFlurry`<br>**Zero-Point Flurry** | 126 | Blade 14–17 Mid 5<br>Foot 28–31 High 6<br>Blade 44–47 Low 6<br>Blade 62–65 Mid 8<br>Claw 82–87 Mid 13 | 1.80, 1.20<br>1.00, 1.50<br>1.80, 0.30<br>1.85, 1.20<br>1.60, 1.15 | +0.35, +0.55, +0.30, +0.40 | **50** gone until 53, then behind Kage; **68** his left hand goes back: 14 frames of warning | Axe melee combo attack ver. 2, Capoeira/chapa giratoria 2, Bosses/Mutant Swiping |
| `rem.p3.corruptionCrush`<br>**Corruption Crush** | 74 | Claw 36–40 Overhead 15 | 0.90, 0.35 | +1.80 | **10** off the deck; **28** 2.4 m up, his left hand over his head; **36** the hand in the deck: the rift opens, 2.2 m wide, for 3 s | Takashi/Domain Expansion Cast/Floating, GS casting, SS casting, Takashi/Domain Expansion Cast/Stomp |
| `rem.p3.hollowRewind`<br>**Singularity Rewind** | 66 | Blade 30–34 Mid 11 | 2.05, 1.20 | +2.20 | **0** the blow before, backwards, until 16: a splice | Agile/Thrust Slash |
| `rem.p3.voidShove`<br>**Void Implosion** | 38 | Knee 12–16 Mid 4 | 0.65, 1.05 | +0.15 | **3** armoured until 11 | Magic 2H Magic Area Attack 02, Takashi/Illegal Knee |
| `rem.p3.chorus`<br>**Chorus of Hollows** | 176 | Blade 140–144 High 9 | 1.90, 1.50 | +0.45 | **4** the arena goes dark; **20** Raikon's: the sword up, the mark under Kage; **54** the bolt, until 60; **72** Akari's: three shards round him; **84** the first leaves; **96** the second; **106** the third; **124** Takashi's: the blade home in his left fist, and still; **170** the hanging cut tears open | GS casting, Akari Magic 1H Magic Attack 02, Takashi/Withdrawing Sword, Takashi/Domain Expansion Cast/Pointing |
| `rem.p3.clash`<br>**Chorus of Hollows, his own** | 64 | Blade 36–41 Overhead 14 | 1.70, 0.60 | +2.60 | **14** off the deck, both hands on the sword; **34** down | GS jump attack |

### States

| Clip | Takes |
| --- | --- |
| `Idle` | GS idle |
| `Idle@siphon` | SS idle (4) |
| `Idle@hollow` | Takashi/Domain Expansion Cast/Floating |
| `Walk` | SS walk |
| `Walk@hollow` | Takashi/Domain Expansion Cast/Strut Walking |
| `Run` | SS run |
| `Run@siphon` | Magic Sprint Forward |
| `Crouch` | SS crouch idle |
| `Jump` | Action Adventure Pack/jumping up |
| `Roll` | Agile/Stand To Roll |
| `BackStep` | Akari/Backflip, Agile/Standing Dodge Backward |
| `Block` | GS blocking (3) |
| `Parry` | GS impact |
| `HitRecoil` | GS impact (3) |
| `Death` | Magic React Death Backward |
| `Launched` | Magic React Death Backward |
| `GetUp` | Takashi/Kip Up, Pro Melee Axe Pack/crouch to standing idle |
| `KnockOutLoser` | Magic React Death Backward |
| `Impaled` | SS death (2) |
| `Kneel` | SS death (2) |

<!-- end of tables -->
