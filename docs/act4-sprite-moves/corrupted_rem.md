# Corrupted Rem: the move sheet

The contract between his fight, his drawings and his effects (the owner, 2027-01-02, evening: the sword and everything he did with it are scrapped). Who he is and how he looks is in [act4-design.md](../act4-design.md). **The tables below are written by `py Tools/kage_combat/characters/corrupted_rem_contract.py`** out of the table in that file, which also gives the sprites their timing and says where the C# differs from it. To change a frame, change it there and in the C#, and run it.

**What the player should feel:** hunted. Predatory speed, the movement of something that is not quite a man, dead silence just before the worst of it, and then a slow walk in which nothing happens. And never cheated: each assault has a sign of its own and an answer.

## Phases

| | Health | Stance | `PhaseDef` | Body (clip field `phase`) | How it feels |
| --- | --- | --- | --- | --- | --- |
| I, The Hollow Predator | 100–65 % | plain | 0 | 1 | Bare hands, close, and a claw that reaches further than it should |
| II, Arise | 65–30 % | `arise` | 1 | 2 | The same, longer. What he calls crawls out of the deck, and can be struck back at him |
| III, Hollow Eclipse | 30–0 % | `eclipse` | 2 | 3 | The last phases of Raikon, Akari and Takashi, one shut by another. Once, at 15 %: Tenfold Eclipse |

720 health before its multiplier, defence .12. He has no sword: `WeaponFamilies.Fists`, `bladeLength` 0. Phase II plays his moves at 1.08, the others at 1. From phase II on he cannot be thrown. `showWholeKit` is on in all three. Meant to last 3 to 3.5 minutes.

## Signs and colours

| Colour | Hex | What it says | Nothing else may have it |
| --- | --- | --- | --- |
| Pale lavender-white | `#F1DEFF` | A star with four points, 10 frames before the blow: **guard it, parry it**. Also on a goblin that is about to leap | yes, as a warning. As the heart of a slash that can be parried it may stand |
| Magenta | `#FF4FD8` | Torn rim, no white in it, 20 frames and more before the blow: **nothing stops it**. Jump, roll, leave | yes |
| Ivory | `#FAF6F3` | A calm ring on the deck: **nothing strikes here** | yes |
| Orchid `#D8B4FE`, amethyst `#A855F7`, necrotic violet `#6D28D9`, indigo `#2E0F4F`, abyss `#08040C` | | Everything else of his. Flat shapes with black ink round them | |

They are `CorruptedRemPartSet.Pale`, `.Doom`, `.Safe`, `.Orchid`, `.Amethyst`, `.Necrotic`, `.Indigo`, `.Abyss`. Effects borrowed from the three bosses are drawn inside `using var voice = Vfx.As(true);`, which turns them violet (Vfx.HollowOverride.cs); a mark of something nothing stops inside `Vfx.As(Vfx.Voices.Warning)`.

## Rules every move keeps

- Frames are fight frames, at speed 1.
- `RemLines` writes a blow: **`Blow`** his body, **`Rend`** the claw of light, both pale; **`Doom`** what nothing stops. Each sets its own sign and the cue of the blow, so colour and blow cannot disagree.
- **No unfair overlap.** Two things of his that strike independently are never nearer than `RemMind.Apart` = 12 frames. Whatever strikes by itself books its frame (`RemMind.Books`), asks for the first free one if it can wait (`FirstFree`), and he begins no move that would break it (`Fair`). Within one move the table has the frames, 14 and more apart.
- After the last blow of a string he is open for as long as the table's clip goes on.
- What he lays on the deck or hangs in the air is a `Hazard`, what flies a `Projectile`, and both are gone when a phase, a round or the fight ends (`RemAbilities.Clear`).
- **The grabs** (`chokeSlam`, `takedown`) are magenta, and go through `isThrow`, so Kage can break them as he breaks any throw. Nobody in the air, in a roll or behind him is caught, and then he lies open to the end of the clip.
- **Dead silence:** `CombatAudio.Vacuum()` before `phantomStep` comes up, before the word in `ariseEntry`, before the domain opens, in `voidThreads` between the last line and the snap.
- **Shock flash:** on a heavy blow that lands, and as all three threads open, two frames of inverted or drained colour. `GameFeel.reduceFlash` turns it into a soft one. No camera and no render texture is made for it.

## Phase II: what crawls out of the deck

The heart of the phase, and the best part of the fight for the player. `RemMind` keeps the goblins (RemAbilities.Goblins.cs), at most **four** alive, from a pool made once: no allocation on a spawn.

| Stage | Frames | What is seen | What Kage can do |
| --- | --- | --- | --- |
| Pool | 18 | The deck bubbles violet, no wider than .9 m | Move on |
| Rises | 14 | It drags itself out by its hands, two violet eyes | Cut it: it is cut in half at once |
| Crawls | until it is 1.9 m off, and until a frame is free | Low, on all fours, 3.4 m/s, in jerks | Cut it |
| Sign | 16 | It crouches, still, with the pale star on it | Cut it, or wait for it |
| Leaps | 20 at the most | At his chest, 8.5 m/s | **Parry: it is thrown back into Rem.** Guard it, roll, jump over it low |
| Bites | | 4 damage and 16 frames, once; then it clings for 20 frames and is gone | |

- **Parried**, it flies back at Rem at 15 m/s and follows him: 14 damage before his multipliers (real health, about one good blow of Kage's), **22 % of his guard**, it stops whatever he is casting (not the entry, not Tenfold Eclipse), and bursts. A ring and a clang on the parry, hit-stop 9.
- **Cut** (any blow of Kage's that touches it while it is not in the pool), it falls in two halves: hit-stop 5, ink, 4 % of Kage's rage, and 3 % of his guard bar given back.
- **Arise: Pack** calls two, or three under half of Rem's health, ahead of Kage and behind him. **Swarm Surge** calls four, 14 frames apart. He calls none while three are alive.
- **Arise: Snare** is no goblin but two hands out of a magenta pool under Kage's feet, 26 frames after it opens. They hold him for 34 frames if he is on the deck there, 3 damage. Jump, roll, walk off it, or cut them as they come.
- **Out of the Shadow** needs a live goblin within 4 m of Kage: Rem is gone from where he was and bursts out of that one's back. It is spent. The one he takes flickers pale from the moment he sinks.
- Goblins never leap within 12 frames of one another or of a blow of Rem's. They fade when he is knocked down, and all of them when the phase ends.

## Phase III: whose it was

| Rem's | It was | Where the original is | What changes |
| --- | --- | --- | --- |
| `voidBlinkFlurry` | Raikon's Blink Flurry | RaikonAscendant.cs | Three claws; the line he blinked along goes off 18 frames after each blow |
| `eclipseVerdict` | Heavens' Verdict | RaikonAscendant.cs | Three rifts that follow Kage for 22 frames and then stand; he dives between the second bolt and the third |
| `voidSpearCage` | Tempest Cage | RaikonAscendant.Expansion.cs | Four spears, 5 m, until frame 124. There pale, back magenta |
| `abyssalGuillotine` | Zenith Guillotine | RaikonAscendant.Expansion.cs | Magenta; two waves along the deck, jumped |
| `hollowMirage` | Mirage Severance, Afterimage Feint | RaikonAscendant.Expansion.cs, RaikonAscendant.cs | The false one has no eyes and no halo. Also his way out of a flurry |
| `eclipsePrison` | Hannya's Prison | AkariFight.Demon.cs | Pulses on 48, 84 and 120, pale. **Two parried break it and he reels** (60 frames) |
| `voidNodeBlitz` | Ring-Node Blitz | AkariFight.Demon.cs | Three passes; the rings snap shut on 34, 62 and 94, pale |
| `voidCyclone` | Orbiting Cyclone | AkariFight.Orbit.cs | Four heels, and two rings that go out and come back after the last, pale |
| `hollowUpper` | Demon Backflip Upper | AkariFight.Demon.cs | Magenta. His other way out |
| `eclipseCollapse` | Heart of Ten, Falling Star | AkariFight.Orbit.cs, .Rings.cs | Ivory ring, 1.1 m to each side, within 2.6 m of Kage, from frame 32. Everything else at 108 |
| `voidThreads` | Infinite Cuts, The Last Click | TakashiAbilities.Domain.cs | Three lines, then 24 frames of nothing, then all three: magenta, a step out of them |
| `shatteredAbyss` | Fractured Horizon | TakashiAbilities.Domain.cs | Spires under Kage three times, magenta, each where he stood 16 frames before |
| `voidRain` | Sword Rush | TakashiAbilities.SwordRush.cs | Eleven: five at him and parried, five in his ways out, one great one |
| `fivefoldVerdict` | The Five Judgments | TakashiAbilities.Verdict.cs | Five, pale, faster and faster; all five parried bring him down and open |
| `shadowTitanClaw` | the Susanoo | TakashiAbilities.Susanoo.cs | Two arms of ink, live and not drawn: a slam (pale, parried) and a sweep along the deck (magenta, jumped) |
| `tenfoldEclipse` | Tenfold Judgment | AkariFight.Requiem.cs, AkariDirector.cs | Once, at 15 %. Her beats: 0, 28, 54, 78, 90, 112, 123, 134, 154, 188 from frame 40. **All ten parried: the mask breaks, his guard with it, 120 frames on his knees and a critical blow for Kage** |

No line of the three originals changes. What can be called is called; what belongs to their fighters alone is written again for him.

**The domain** is `Stage/ArtScenes/AbyssalEclipse*.cs`, after `TakashiDomain*.cs` and with the same way in (`Open`, `Close`, `IsOpen`, `Flare`, `Crack`, `Ripple`): a black and violet mirror under them, one great black eclipse ringed with amethyst fire, monoliths of ink, and eyes far off that open and shut. It opens on frame 74 of `eclipseDomain` and closes when he falls. Rem has to stay readable before it: the sky behind the fighters is no darker than `#3A1D5C` in the band they fight in.

## How he chooses

`CorruptedRemStyle`, in the order it is asked. Every blow of his is an ability; the shared AI keeps his guard and his parry. The numbers are for phases I, II and III.

| What Kage does | How sure he is | What he has for it, the likeliest first |
| --- | --- | --- |
| Jumps | 56, 64, 74 % | I: Flip Crush, Whip Chain. II: Three Small Fires, Void Leap. III: Eclipse Verdict, Void-Node Blitz |
| Misses a blow | 62, 70, 80 % | I: Claw Rend, Flying Knee, Jaw Execution. II: The Long Arm, Claw Rend, Out of the Shadow. III: Blink Flurry, Twin Impale |
| One button, three times or more | 42, 48, 52 %, rolled for each press | I: Backflip Upper, Phantom Step. II: Phantom Step, Backflip Upper. III: Hollow Mirage, Hollow Upper |
| Holds his guard for 24 frames | these 3.5 times as likely, all others half | I: Throat Grasp, Spider Sweep. II: Snare, Throat Grasp. III: Void Threads, Guillotine, Shattered Abyss |
| Crowds him | the shove every boss has | I: Skull-Crack. II and III: Void Pressure |
| Strikes | parries 48, 50, 38 %, and 10 more for each time the same blow came | |
| None of it | – | anything of the phase that is ready, in reach and fair, by weight |

- What has not been seen in this phase is four times as likely. Nothing comes three times running.
- After a blow that no string follows he rests 18, 16 and 13 frames: Kage's turn, on top of the end of the clip.
- **The stalk:** after a string, 46, 36 and 28 % of the time and at most once in 5 to 7 seconds, he only walks, 25 to 45 frames, embers off his claw. Then for 26 frames he wants nothing but what comes from far off. His `Walk` is that walk.
- Strings are in RemAbilities.Strings.cs.

## Drawings

One clip for each move, one for each state, and each again for every phase that has it, on that phase's body: `rem.clawRend`, `rem.clawRend@arise`, `Idle@eclipse`. Written by `corrupted_rem_lines.py`, one line for each moment that counts; proofs by `py Tools/kage_combat/corrupted_rem_strip.py FOLDER Clip ...`.

- The takes named in the table are to be used, and the weight, the speed and the twist in them kept. Nothing stiff, no two moves with the same silhouette, nobody who holds an invisible sword.
- **Uncanny:** his head arrives after his body or before it, he looks out of a crouch from below, a hand stays where it was a moment too long, he stops dead where a man would sway.
- The blow lands where the table says. The claw of light covers up to .95 m beyond his drawn hand, everything else has to be there.
- Live and in no drawing: the claw of light, embers, wisps, halo, the arms of ink, afterimages, every flash.
- 384 px cells, 30 drawings a second and 34 in a blow, no sheet over 4096. All of him at most 130 MiB in ASTC 6x6, so that the stage stays under 256.

## The moves

*Magic* is Pro Magic Pack/Standing. `Claw` is the claw of light, every other word the limb that lands.

<!-- tables: written by corrupted_rem_contract.py -->

### Phase I, The Hollow Predator (100 to 65 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.clawRend`<br>**Void Claw Rend** | 56 | Claw 13–16 Mid 7<br>Claw 28–32 Mid 8 | 1.55, 1.25<br>1.75, 1.05 | +0.35, +0.40 | – | Bosses/Mutant Swiping |
| `rem.quadFlurry`<br>**Predator Quad Flurry** | 88 | Fist 10–12 Mid 4<br>Fist 19–21 Mid 4<br>Fist 28–30 High 4<br>Claw 50–54 Mid 10 | 0.90, 1.35<br>0.90, 1.20<br>0.95, 1.50<br>1.80, 1.20 | +0.25, +0.15, +0.15, +0.45 | **38** dead still, the claw drawn back: the fourth comes late | Unarmed/Quad Punch, Bosses/Mutant Swiping |
| `rem.elbowRush`<br>**Bone-Break Elbow Rush** | 78 | Elbow 12–15 Mid 6<br>Elbow 25–28 High 6<br>Fist 44–48 High 11 | 0.72, 1.30<br>0.72, 1.50<br>0.80, 1.65 | +0.65, +0.35, +0.35 | – | Takashi/Illegal Elbow Punch, Unarmed/Elbow Uppercut Combo |
| `rem.kneeExecution`<br>**Knee and Jaw Execution** | 82 | Fist 9–12 Mid 5<br>Knee 24–27 Mid 7<br>Fist 46–50 High 11 | 0.85, 1.15<br>0.62, 1.05<br>0.78, 1.70 | +0.25, +0.30, +0.20 | **36** sunk under his guard, before the uppercut | Takashi/Body Jab Cross, Takashi/Illegal Knee, Takashi/Knee Jabs To Uppercut |
| `rem.chokeSlam`<br>**Throat Grasp** | 66 | none of his own | – | +1.10 | **6** the magenta tear, his left hand open and low behind him; **26** the hand closes on a throat 0.9 m ahead, until 31; **38** nothing in it: open until the end | Takashi/Superhuman Choke Lift |
| `rem.chokeHold`<br>**What the Hand Holds** | 100 | none of his own | – | 0 | **2** he has Kage by the throat; **14** at arm's length, off the deck, and looked at; **30** the fissures run through Kage; **46** again; **58** over his head; **66** the deck, 0.9 m ahead of him | Takashi/Superhuman Choke Lift |
| `rem.takedown`<br>**Pounce** | 70 | none of his own | – | +2.30<br>up 0 on 14, 0.35 on 20, 0 on 26 | **4** on all fours, the magenta tear; **14** off the deck like a beast, flat; **22** his arms close, until 30; **40** down on his hands, nothing under them: open until the end | Bosses/Double Leg Takedown - Attacker |
| `rem.takedownSlam`<br>**Carried Off** | 76 | none of his own | – | 0 | **2** he has him round the legs; **18** Kage is over his shoulder; **36** the deck, 1.0 m ahead of him; **50** he crouches over him, his head on one side | Bosses/Double Leg Takedown - Attacker, Bosses/Flying Shoulder Throw |
| `rem.flyingKnee`<br>**Predatory Flying Knee** | 74 | Knee 20–25 Mid 9<br>Fist 42–45 High 7 | 0.70, 1.25<br>0.90, 1.45 | +2.50, +0.35<br>up 0 on 9, 0.4 on 16, 0 on 26 | **9** off the deck | Unarmed/Flying Knee Punch Combo |
| `rem.spiderSweep`<br>**Spider Sweep** | 76 | Foot 16–20 Low 7<br>Foot 42–47 High 10 | 1.15, 0.15<br>1.05, 1.55 | +0.45, +0.35 | **8** down on one hand, his head turned up at Kage; **32** over his hands, upside down | Capoeira/rasteira 1, Capoeira/meia lua de compasso |
| `rem.mmaChain`<br>**Crescent Whip Chain** | 112 | Shin 12–14 Low 4<br>Foot 25–27 Mid 5<br>Foot 39–42 High 6<br>Foot 55–58 Mid 6<br>Foot 78–83 High 10 | 0.95, 0.40<br>1.00, 1.00<br>1.00, 1.60<br>1.10, 1.15<br>1.05, 1.50 | +0.30, +0.25, +0.25, +0.35, +0.40 | **66** he stands on one leg, still: the last comes late | Bosses/Mma Kick(1), Bosses/Mma Kick(2), Takashi/Inside Crescent Kick, Takashi/Side Kick, Unarmed/Roundhouse Kick, Bosses/Mma Kick(3) |
| `rem.backflipUpper`<br>**Uncanny Backflip Upper** | 86 | Claw 48–52 High 12 | 1.25, 1.75 | -1.40, +2.00<br>up 0 on 4, 0.8 on 12, 0 on 20 | **2** under the blow and backwards: nothing touches him until 22; **24** down on all fours; **36** coiled | Capoeira/esquiva 2, Capoeira/macaco side, Unarmed/Back Flip To Uppercut |
| `rem.flipCrush`<br>**Feral Flip Crush** | 70 | Foot 32–37 Overhead 13 | 0.95, 0.55 | +1.80<br>up 0 on 12, 1.15 on 23, 0 on 32 | **12** off the deck; **22** head down over it, his heel coming round | Bosses/Flip Kick, Capoeira/martelo 3, Unarmed/Drop Kick |
| `rem.headbutt`<br>**Skull-Crack** | 46 | Head 11–14 High 5 | 0.55, 1.50 | +0.30 | **3** armoured until 10 | Takashi/Headbutt, Takashi/Body Block |
| `rem.phantomStep`<br>**Stalking Phantom Step** | 76 | Claw 44–48 Mid 10 | 1.55, 1.20 | 0 | **6** he tips over sideways as if cut off a string; **10** through Kage, close over the deck: nothing touches him until 26; **28** behind him, crouched, still; **34** his head comes up first | Agile/Stand To Roll, Capoeira/au to role, Agile/Dodging, Unarmed/Hook Punch |

### Phase II, Arise (65 to 30 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.ariseEntry`<br>**Arise** | 124 | none of his own | – | 0 | **10** hunched over his left hand; **26** the claw goes into the deck; **34** dead silence, until 52; **54** the word: a wave runs out along the deck; **66** the first pool tears open, then one every 10 frames; **92** the roar, until 108; **114** he stands, three wisps round him | Takashi/Stomp, Takashi/Susanoo/Wide Arm Spell Casting, Takashi/Susanoo/Mutant Roaring |
| `rem.ariseWave`<br>**Arise: Pack** | 78 | none of his own | – | 0 | **10** his left hand sinks, palm up; **24** the word, his hand comes up as if it lifted them; **28** a pool ahead of him; **38** one behind Kage; **48** below half his health a third; **60** he points at Kage | Magic 2H Cast Spell 01, Takashi/Pointing |
| `rem.ariseAmbush`<br>**Arise: Snare** | 64 | none of his own | – | 0 | **8** one foot up; **20** it comes down: the magenta pool under Kage's feet; **46** the hands come out of it, until 54 | Takashi/Stomp, Magic 1H cast spell 01 |
| `rem.ariseStampede`<br>**Arise: Swarm Surge** | 96 | none of his own | – | 0 | **14** both arms wide; **30** he throws them forward: the first of four; **44** the second; **58** the third; **72** the fourth | Magic 2H Magic Area Attack 01, Magic 2H Magic Attack 05 |
| `rem.goblinBlink`<br>**Out of the Shadow** | 78 | Claw 40–45 Mid 11 | 1.75, 1.15 | 0 | **6** he sinks into his own shadow; **14** gone until 26; **26** out of a live goblin's back, beside Kage, still folded; **32** unfolded, the claw behind him | Magic 1H Magic Attack 02, Bosses/Mutant Swiping |
| `rem.wispVolley`<br>**Three Small Fires** | 84 | none of his own | – | 0 | **10** his hand up, the three wisps stand still; **26** the first goes; **40** the second; **54** the third | Magic 1H Magic Attack 01, Magic 1H Magic Attack 03, Magic 2H Magic Attack 01 |
| `rem.wispMaw`<br>**Three Become One** | 86 | none of his own | – | 0 | **12** the three run together between his hands; **46** he lets it go along the deck: magenta, jumped; **58** his hands stay out | Magic 2H Magic Attack 02, Magic 2H Magic Attack 04 |
| `rem.mutantPunch`<br>**The Long Arm** | 70 | Claw 30–35 Mid 14 | 1.95, 1.20 | +0.60 | **16** the arm far behind him, longer than it was | Takashi/Susanoo/Mutant Punch |
| `rem.shadowLeap`<br>**Void Leap** | 88 | Claw 42–47 Overhead 14 | 1.05, 0.45 | +2.40<br>up 0 on 14, 2.2 on 30, 0 on 42 | **14** off the deck; **30** high, both hands over his head; **42** the deck: spikes run out to both sides of him from 46 | Takashi/Susanoo/Mutant Jump Attack |
| `rem.voidRoar`<br>**Void Pressure** | 60 | Palm 22–28 Mid 5 **magenta** | 1.30, 1.15 | 0 | **4** armoured until 21, the magenta tear; **14** folded over himself; **22** thrown open | Takashi/Susanoo/Mutant Flexing Muscles, Takashi/Susanoo/Mutant Roaring |
| `rem.twinImpale`<br>**Twin Claw Impale** | 90 | Claw 13–15 Mid 5<br>Claw 23–25 Mid 5<br>Claw 33–35 High 5<br>Claw 56–60 Mid 11 | 1.35, 1.25<br>1.40, 1.05<br>1.40, 1.45<br>1.85, 1.20 | +0.35, +0.20, +0.20, +0.45 | **42** both hands behind him, still | Akari/Double Dagger Stab, Bosses/Mutant Swiping |

Again, from the phases before: `rem.clawRend`, `rem.quadFlurry`, `rem.elbowRush`, `rem.chokeSlam`, `rem.chokeHold`, `rem.flyingKnee`, `rem.spiderSweep`, `rem.mmaChain`, `rem.backflipUpper`, `rem.phantomStep`.

### Phase III, Hollow Eclipse (30 to 0 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- |
| `rem.eclipseDomain`<br>**Domain Expansion: Abyssal Eclipse** | 150 | none of his own | – | 0 | **10** palms together; **40** off the deck; **62** dead silence: the world goes dark, until 74; **74** the domain is there; **96** the roar, until 116; **132** he hangs over the mirror | Takashi/Praying, Takashi/Floating, Takashi/Susanoo/Mutant Roaring |
| `rem.voidBlinkFlurry`<br>**Void Blink Flurry** | 124 | Claw 20–23 Low 7<br>Claw 52–55 Mid 8<br>Claw 88–93 Overhead 12 | 1.70, 0.30<br>1.75, 1.25<br>1.15, 0.50 | 0<br>up 2.3 on 73, 2.3 on 79, 0 on 88 | **6** gone until 9; **38** gone until 41, then behind Kage; **70** gone until 73, then over him | Agile/Dodging, Bosses/Mutant Swiping, Takashi/Susanoo/Mutant Jump Attack |
| `rem.eclipseVerdict`<br>**Eclipse Verdict** | 132 | Foot 88–92 Mid 10 | 1.00, 1.10 | +2.20<br>up 0 on 74, 1.5 on 80, 0 on 89 | **12** the first rift over Kage; **24** the second; **36** the third; **50** a bolt, then one every 24 frames; **74** out of his stance, between the second bolt and the third | Magic 2H Cast Spell 01, Akari/Flying Kick, Unarmed/Drop Kick |
| `rem.voidSpearCage`<br>**Void Spear Cage** | 136 | Claw 58–62 Mid 9<br>Claw 92–96 Mid 12 **magenta** | 1.70, 1.20<br>1.70, 1.20 | 0 | **18** his foot comes down: four spears round Kage; **46** gone until 50, then across the cage; **80** gone until 84, then back across it | Takashi/Stomp, Bosses/Mutant Swiping |
| `rem.abyssalGuillotine`<br>**Abyssal Guillotine** | 124 | Claw 78–83 Overhead 15 **magenta** | 1.00, 0.40 | 0<br>up 0 on 12, 5 on 18, 5 on 70, 0 on 78 | **12** straight up; **18** gone until 70: only the storm eye overhead; **58** the mark under Kage stands still; **83** two waves run out along the deck | Akari/Jump, Takashi/Susanoo/Mutant Jump Attack |
| `rem.hollowMirage`<br>**Hollow Mirage** | 100 | Claw 70–74 Mid 12 | 1.75, 1.20 | 0 | **12** there are two of him; **30** the one without eyes goes for Kage and breaks; **48** gone until 52, then behind Kage | Agile/Dodging, Bosses/Mutant Swiping |
| `rem.eclipsePrison`<br>**Eclipse Prison** | 172 | Fist 66–69 Mid 6<br>Foot 102–105 High 7<br>Foot 140–145 Overhead 13 | 0.95, 1.30<br>1.00, 1.50<br>0.95, 0.60 | +0.60, +0.50, +0.90<br>up 0 on 124, 0.9 on 132, 0 on 140 | **22** four rings stand round Kage; **48** the first pulse, then one every 36 frames | Magic 2H Magic Attack 01, Unarmed/Quad Punch, Bosses/Mma Kick(1), Bosses/Flip Kick |
| `rem.voidNodeBlitz`<br>**Void-Node Blitz** | 126 | Knee 18–22 Mid 7<br>Claw 46–50 Mid 7<br>Foot 76–81 High 10 | 0.70, 1.20<br>1.55, 1.20<br>1.00, 1.50 | 0<br>up 0 on 64, 1 on 70, 0 on 78 | **8** through Kage, and a ring stays where he was; **36** back through him, and a second; **64** over him, and a third | Unarmed/Flying Knee Punch Combo, Akari/Run Forward, Bosses/Flip Kick(1) |
| `rem.voidCyclone`<br>**Void Cyclone** | 110 | Foot 20–23 Mid 5<br>Foot 32–35 Mid 5<br>Foot 44–47 Mid 5<br>Foot 58–63 High 10 | 1.00, 1.20<br>1.00, 1.20<br>1.00, 1.20<br>1.05, 1.50 | +3.40 | **72** two rings leave him, and come back | Akari/Hurricane Kick, Takashi/Hurricane Kick |
| `rem.hollowUpper`<br>**Hollow Upper** | 80 | Claw 46–51 High 13 **magenta** | 1.35, 1.70 | -1.60, +2.10<br>up 0 on 4, 0.9 on 12, 0 on 20 | **2** over backwards: nothing touches him until 24; **26** the magenta tear | Unarmed/Back Flip To Uppercut |
| `rem.eclipseCollapse`<br>**Eclipse Collapse** | 156 | none of his own | – | 0<br>up 0 on 16, 1.2 on 36, 1.2 on 112, 0 on 130 | **16** he rises; **24** everything runs into his breast, until 104; **32** the ivory ring opens; **108** the whole arena but the ring | Magic 2H Magic Attack 03, Takashi/Floating |
| `rem.voidThreads`<br>**Void Threads** | 112 | none of his own | – | 0 | **10** his long hand points; **20** the first line hangs, then one every 8 frames; **60** his hand snaps shut: all three open | Takashi/Pointing, Magic 1H cast spell 01 |
| `rem.shatteredAbyss`<br>**Shattered Abyss** | 104 | none of his own | – | 0 | **20** his foot comes down: veins run out in the mirror; **48** spires under Kage, then twice more, one every 18 frames | Takashi/Stomp |
| `rem.voidRain`<br>**Void Rain** | 168 | none of his own | – | 0 | **18** both hands up: eleven spears in the sky; **48** he points: they come; **78** the first strikes, one every 13 frames; **158** the great one | Magic 2H Cast Spell 01, Takashi/Pointing |
| `rem.fivefoldVerdict`<br>**Fivefold Verdict** | 176 | none of his own | – | 0<br>up 0 on 14, 2.2 on 36, 2.2 on 128, 0 on 140 | **14** off the mirror, 2.2 m up by 36; **48** he points; **64** the first rend, then on 82, 97, 110 and 122; **140** down again, open until the end | Takashi/Floating, Takashi/Pointing |
| `rem.shadowTitanClaw`<br>**The Arms Behind Him** | 110 | Claw 28–32 Mid 8 | 1.60, 1.20 | +0.40 | **40** two great arms of ink stand behind him; **62** the first comes down 2.4 m ahead of him; **84** the second sweeps along the deck | Takashi/Susanoo/Mutant Punch, Takashi/Susanoo/Wide Arm Spell Casting |
| `rem.tenfoldEclipse`<br>**Tenfold Eclipse** | 90 | none of his own | – | 0<br>up 0 on 9, 2.6 on 30, 2.6 on 90 | **9** he sinks; **24** out of reach, 2.6 m up by 30; **36** the sky shuts | Takashi/Floating |
| `rem.tenfoldBeats`<br>**Tenfold Eclipse, the ten** | 250 | none of his own | – | 0<br>up 2.6 on 0, 2.6 on 250 | **40** the first: one arm falls on each, the left one and the right one in turn. Then on 68, 94, 118, 130, 152, 163, 174, 194 and 228 | Takashi/Floating, Magic 1H Magic Attack 02, Takashi/Pointing |
| `rem.tenfoldSpent`<br>**Tenfold Eclipse, over** | 110 | none of his own | – | 0<br>up 2.6 on 0, 0 on 14 | **14** down on the mirror, one knee, until 60; **98** he hangs again | Action/hard landing |
| `rem.tenfoldBroken`<br>**The Mask Breaks** | 170 | none of his own | – | 0<br>up 2.6 on 0, 2.6 on 16, 0 on 30 | **2** his head is thrown back, the mask splits; **16** he falls out of the air; **30** on his knees, his face bare, until 150 | Action/hard landing, Magic React Large From Front |

Again, from the phases before: `rem.clawRend`, `rem.twinImpale`, `rem.voidRoar`.

### States

| Clip | Takes |
| --- | --- |
| `Idle` | Magic Idle 03, Capoeira/ginga sideways 1, Takashi/Floating |
| `Walk` | Takashi/Strut Walking, Action/crouched sneaking right |
| `Run` | Action/running, Magic Sprint Forward |
| `Crouch` | Pro Magic Pack/Crouch Idle |
| `Jump` | Magic Jump |
| `Roll` | Agile/Stand To Roll |
| `BackStep` | Agile/Standing Dodge Backward, Agile/Dodging Back |
| `Block` | Takashi/Body Block |
| `Parry` | Capoeira/esquiva 1, Magic Block React Large |
| `HitRecoil` | Magic React Large From Front |
| `Death` | Magic React Death Backward |
| `Launched` | Magic React Death Backward |
| `GetUp` | Takashi/Kip Up, Akari/Kip Up |
| `KnockOutLoser` (only on the last body) | Magic React Death Backward |
| `Impaled` (only on the last body) | Magic React Death Forward |
| `Kneel` (only on the last body) | Action/hard landing |

<!-- end of tables -->
