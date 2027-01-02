# Takashi, the Master's Flow: the move sheet

The contract between his fight, his drawings and his effects. How he looks is settled in [act3-takashi-design.md](../act3-takashi-design.md). **The numbers below are written by `py Tools/kage_combat/characters/takashi_contract.py`** out of the table in that file, which also gives the sprites their timing (`takashi_timing.py`, `takashi_reach.json`) and says where the C# differs from it. To change a frame, change it there and in the C#, and run it.

## Who he is

Kage's father, a hero of the Silent War, who founded the school and made the Echo System. He tests his son before he kills him. Fast, heavy and never at rest: each phase has to feel like another fight.

| On the bar | `PhaseDef` | Health | Stance | Sword | Speed | How it feels |
| --- | --- | --- | --- | --- | --- | --- |
| Phase I | 0 The Silent War Hero | 100–80 % | plain | asleep at his hip | 1.10 | Bare hands. Blistering and close |
| (the same) | 1 The Master's Flow | 80–66 % | `drawn` | ring-guard sword | 1.14 | The same hands, and now each ends in steel |
| Phase II | 2 The Echo Susanoo | 66–33 % | `susanoo` | asleep. The giant holds the wave blade | 1.06 | Two tempos: him close up, and the giant late and huge |
| Phase III | 3 Infinite Silence | 33–0 % | `domain` | the same sword on fire | 1.18 | Cold and slow, then suddenly there |

Phase 1 is no phase of its own on the bar (`PhaseDef.sameBar`). He never goes back a phase but in a new round. He cannot be thrown.

## Rules every move keeps

- **Frames** are the move's own; **Tell** is in fight frames, 60 a second, with the phase's speed taken off. Moves marked *true* are played at speed 1 whatever the phase (`MoveDef.TrueTime`).
- **No first blow before fight frame 13**, no heavy one before 18, and nothing that a guard does not stop before 20. Every great blow of the Susanoo warns for 24 frames or more on the ground or in the air where it will be.
- **Three colours, never mixed.** Gold ring glint: a blow that can be guarded and parried. Crimson and gold glint: no guard stops it, a parry or a dodge does (`unguardable`), or it is a grab. The black core that draws light in: the eclipse beam alone.
- **Everything that strikes can be parried**, the Susanoo's fists and blade too. Only the grabs, the heaven-splitter's first slam and the eclipse beam can't: those are jumped, rolled through or left.
- After the last blow of any string he is open for 18 fight frames or more, after a great blow of the Susanoo for 30.
- What the Susanoo strikes with are `Hazard`s, `Projectile`s and `ExternalHit.Deliver`, all owned by Takashi. There is one `Fighter`.
- Lines of blows come from `TakashiLines.Blow` and `.Cut` with the numbers of the table, so that what strikes is where the drawing is.

## The moves

`FistN` is his left hand, the front one; `FistF` his right, which also holds the sword. *GS* is Great Sword Pack/great sword, *SS* Pro Sword and Shield Pack/sword and shield, *Axe* Pro Melee Axe Pack/standing, *Magic* Pro Magic Pack/Standing. Between them the moves and two states use all 29 takes of `Combat Library/Takashi`: `GetUp` is *Kip Up*, and `Walk@domain` is *Strut Walking*.

<!-- tables: written by takashi_contract.py -->

### Phase I-A, The Silent War Hero (100 to 80 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `takashi.flurry`<br>**War-Hero Flurry** | 56 | FistN 15–18 High 5<br>FistF 25–28 Mid 6 | 0.80, 1.42<br>0.80, 1.12 | 14 | +0.30, +0.25 | – | Takashi/Body Jab Cross |
| `takashi.collarbone`<br>**Iron Collarbone** | 52 | Elbow 17–20 High 8 | 0.58, 1.52 | 15 | +0.26 | – | Takashi/Illegal Elbow Punch |
| `takashi.ribBreaker`<br>**Rib Breaker** | 54 | Knee 17–21 Mid 7 | 0.58, 1.02 | 15 | +0.30 | – | Takashi/Illegal Knee |
| `takashi.clinch`<br>**Silent War Clinch** | 116 | Knee 21–24 Mid 4<br>Knee 42–45 Mid 5<br>FistF 72–77 High 9 | 0.58, 0.98<br>0.58, 0.98<br>0.62, 1.95 | 19 | +0.42, +0.16 | – | Takashi/Knee Jabs To Uppercut |
| `takashi.headbutt`<br>**Father's Verdict** | 66 | Head 24–28 Overhead 10 | 0.62, 1.50 | 22 | +0.36 | – | Takashi/Headbutt |
| `takashi.shoulder`<br>**Armoured Shoulder Check** | 60 | Shoulder 19–27 Mid 5 | 0.52, 1.28 | 17 | +1.15 | – | Takashi/Body Block, SS run (2) |
| `takashi.gateKicker`<br>**Gate-Kicker** | 58 | Foot 18–22 Mid 9 | 1.30, 1.42 | 16 | +0.36 | – | Takashi/Side Kick |
| `takashi.crescent`<br>**Crescent Whip** | 68 | Foot 22–27 Overhead 9 | 1.00, 1.85 | 20 | +0.24 | – | Takashi/Inside Crescent Kick |
| `takashi.whirlwind`<br>**Whirlwind Advance** | 88 | Foot 20–23 High 4<br>Foot 31–34 High 4<br>Foot 42–45 Mid 4<br>Foot 54–58 Mid 7 | 1.25, 1.25<br>1.25, 1.25<br>1.25, 1.25<br>1.25, 1.20 | 18 | +2.50 | **14** off the deck; **60** down again | Takashi/Hurricane Kick, Capoeira/chapa giratoria 2 |
| `takashi.snapKick`<br>**Snap Kick** | 48 | Foot 15–18 Mid 6 | 1.20, 0.95 | 14 | +0.18 | – | Takashi/Mma Kick |
| `takashi.reaping`<br>**Reaping Floor** | 62 | Foot 19–23 Low 7 | 0.80, 0.20 | 17 | +0.30 | – | Takashi/Leg Sweep |
| `takashi.grip`<br>**The Sovereign's Grip** | 132 | none of his own | – | – | +0.40 | **10** the red and gold glint, his open hand out; **22** his hand closes on a throat .72 m ahead and 1.45 m up, until 27; **52** Kage held over his head at arm's length; **92** down with him; **98** he strikes the deck | Takashi/Superhuman Choke Lift |
| `takashi.oldHeel`<br>**Old Master's Heel** | 66 | Foot 24–29 High 9 | 1.25, 1.58 | 22 | +0.40 | – | Capoeira/meia lua de compasso, Capoeira/martelo 2 |
| `takashi.flyingKnee`<br>**The Long Knee** | 74 | Knee 25–29 Mid 8<br>FistF 42–46 High 6 | 0.60, 1.20<br>0.82, 1.40 | 23 | +1.90, +0.25 | – | Unarmed/Flying Knee Punch Combo |
| `takashi.backFlip`<br>**Over and Under** | 88 | FistF 44–49 Mid 10 | 0.68, 1.90 | 40 | -1.10, +1.25 | **5** he goes over backwards; **26** he lands and is low | Unarmed/Back Flip To Uppercut |
| `takashi.openHand`<br>**The Open Hand** | 62 | none of his own | – | – | 0 | **5** both open hands up before him: a counter stance until 36 | SS block idle, Takashi/Body Block |
| `takashi.shoulderThrow`<br>**Whose Son** | 96 | none of his own | – | – | +0.25 | **8** his hands are on Kage .7 m ahead; **26** Kage over his shoulder; **36** he strikes the deck .8 m ahead | Bosses/Flying Shoulder Throw |

### Phase I-B, The Master's Flow (80 to 66 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `takashi.unsheathe`<br>**The Draw** | 96 | none of his own | – | – | 0 | **6** his hand on the grip; **30** the blade starts to leave the scabbard; **44** it is out: the ring of the shock; **60** it points at Kage | Takashi/Withdrawing Sword |
| `takashi.masterCut`<br>**Master's Cuts** | 90 | Blade 18–22 Mid 8<br>Blade 40–44 Mid 9 | 2.45, 1.25<br>2.50, 1.15 | 16 | +0.28, +0.34 | – | Takashi/Stable Sword Inward Slash, Takashi/Stable Sword Outward Slash |
| `takashi.iaiFlash`<br>**Flash-Draw** | 96 | Blade 32–37 Mid 12 | 2.45, 1.10 | 28 | +3.40 | **2** low, the sword home again, his hand on the grip; **20** the ring glints | Takashi/Withdrawing Sword, Magic Sprint Forward |
| `takashi.zanshin`<br>**Zanshin** | 92 | none of his own | – | – | 0 | **22** the back of the blade runs over the mouth of the scabbard; **40** the click; **46** the counter stance, hand on the grip, until 76 | Takashi/Sheathing Sword |
| `takashi.sheathCounter`<br>**What the Sheath Keeps** | 72 | Blade 14–19 Mid 12 | 2.45, 1.20 | 12 | +0.45 | – | Takashi/Withdrawing Sword, Pro Sword and Shield Pack/draw sword 2 |
| `takashi.eclipseCleave`<br>**Eclipse Cleave** | 108 | Blade 22–28 Mid 7<br>Blade 38–43 High 7<br>Blade 60–66 Overhead 13 | 2.35, 1.25<br>2.30, 1.55<br>2.35, 0.65 | 19 | +2.40 | – | Takashi/Great Sword High Spin Attack |
| `takashi.kickDraw`<br>**Gate, then Edge** | 102 | Foot 18–22 Mid 6<br>Blade 48–53 Mid 11 | 1.30, 1.42<br>2.45, 1.15 | 16 | +0.30, +0.60 | – | Takashi/Side Kick, Takashi/Withdrawing Sword |
| `takashi.elbowTurn`<br>**Bone, then Steel** | 98 | Elbow 17–20 High 5<br>Blade 42–48 Mid 11 | 0.58, 1.52<br>2.35, 1.20 | 15 | +0.24, +0.30 | – | Takashi/Illegal Elbow Punch, SS attack (2), Axe melee attack 360 high |
| `takashi.reapAndFall`<br>**Reap and Fall** | 108 | Foot 19–23 Low 6<br>Blade 56–62 Overhead 13 | 0.80, 0.20<br>2.35, 0.60 | 17 | +0.28, +0.40 | – | Takashi/Leg Sweep, GS slash |
| `takashi.whirlwindFall`<br>**Whirlwind, then the Fall** | 110 | Foot 20–23 High 4<br>Foot 32–35 High 4<br>Blade 60–66 Overhead 12 | 1.25, 1.25<br>1.25, 1.25<br>2.30, 0.70 | 18 | +2.50 | **14** off the deck; **54** down, and the blade comes with him | Takashi/Hurricane Kick, GS slash |
| `takashi.risingCut`<br>**Heaven Cut** | 72 | Blade 19–25 Mid 10 | 1.55, 2.55 | 17 | +0.14 | – | GS slash (2), SS slash (3) |
| `takashi.lowCut`<br>**Under the River** | 84 | Blade 23–31 Low 9 | 2.40, 0.28 | 20 | +1.50 | – | GS slide attack |
| `takashi.lungeThrust`<br>**The Long Lesson** | 96 | Blade 24–29 Mid 10<br>Blade 46–51 Mid 8 | 2.75, 1.20<br>2.45, 1.20 | 21 | +1.10, +0.20 | – | Agile/Thrust Slash |
| `takashi.pommel`<br>**The Ring** | 56 | Hilt 17–21 Mid 4 | 0.85, 1.35 | 15 | +0.30 | – | GS attack |
| `takashi.leapExecution`<br>**The Last Form** | 110 | Blade 42–48 Overhead 15 | 2.30, 0.60 | 37 | +2.60 | **16** off the deck, the sword over his head; **40** down | SS attack, Axe melee run jump attack |

### Phase II, The Echo Susanoo (66 to 33 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `takashi.awakening`<br>**Kagami-Susanoo** | 150 true | none of his own | – | – | 0 | **20** he folds together; **62** thrown open: the Susanoo bursts out round him; **100** the roar ends; **132** he stands in it | Takashi/Susanoo/Mutant Roaring |
| `takashi.sovereignPressure`<br>**Sovereign Pressure** | 88 | none of his own | – | – | 0 | **20** both fists come in; **34** flexed: the burst, until 42 | Takashi/Susanoo/Mutant Flexing Muscles |
| `takashi.tsunami`<br>**Tidal Tsunami Cleave** | 128 | none of his own | – | – | 0 | **6** he winds up and the great blade goes back; **28** the swell of light gathers on it: 26 frames of warning; **54** the sweep, until 62; **70** spent | Takashi/Susanoo/Heavy Weapon Swing |
| `takashi.titanGauntlet`<br>**Titan Gauntlet** | 112 | FistF 18–22 Mid 5 | 0.78, 1.20 | 17 | +0.30 | **40** the great fist strikes, 18 frames after his own | Takashi/Susanoo/Mutant Punch |
| `takashi.heavenSplitter`<br>**Heaven-Splitting Drop** | 152 | none of his own | – | – | +1.60 | **18** off the deck; **38** 3.0 m up, both arms over his head; **60** the great blade in the deck; **64** the two fissures run out | Takashi/Susanoo/Mutant Jump Attack |
| `takashi.eclipseBeam`<br>**Eclipse Core** | 140 | none of his own | – | – | 0 | **8** both arms open wide; **34** the black core draws the light in: 28 frames of warning; **62** his hands meet: the wave, until 76 | Takashi/Susanoo/Wide Arm Spell Casting |
| `takashi.titanGrasp`<br>**Titan Grasp** | 140 | none of his own | – | – | +0.30 | **12** the crimson and gold flash, his open hand out; **36** the great hand closes 2.4 m ahead, until 42; **70** Kage high in it; **100** flung down | Takashi/Superhuman Choke Lift |
| `takashi.colossalTrap`<br>**Close, then Colossal** | 108 | Elbow 17–20 High 6 | 0.58, 1.52 | 16 | +0.24 | **38** the great fist strikes, 18 frames after his elbow | Takashi/Illegal Elbow Punch |
| `takashi.titanSwipe`<br>**The Hands of the Dead** | 104 | none of his own | – | – | 0 | **32** the far hand rakes across; **58** the near one comes back; **66** spent | Bosses/Mutant Swiping |

### Phase III, Infinite Silence (33 to 0 %)

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `takashi.domainExpansion`<br>**Domain Expansion: Infinite Silence** | 150 true | none of his own | – | – | 0 | **0** the Susanoo falls in on him until 35; **36** the seal: both palms before his breast, head up, until 78; **79** he leaves the deck, .6 m up, and the sky breaks; **116** he sinks; **138** he stands, the burning sword in his hand | Takashi/Domain Expansion Cast/Praying, Takashi/Domain Expansion Cast/Floating |
| `takashi.solarCuts`<br>**Three Suns** | 96 | Blade 17–21 Mid 8<br>Blade 36–40 Mid 8<br>Blade 58–64 Overhead 12 | 2.45, 1.25<br>2.50, 1.15<br>2.35, 0.65 | 14 | +0.30, +0.34, +0.40 | – | Takashi/Stable Sword Inward Slash, Takashi/Stable Sword Outward Slash, GS slash |
| `takashi.infiniteCuts`<br>**Infinite Cuts** | 100 | none of his own | – | – | 0 | **24** he points at Kage and is still: the lines hang; **50** the first tears open; **56** the second; **62** the third; **66** his hand sinks | Takashi/Domain Expansion Cast/Pointing |
| `takashi.fracturedHorizon`<br>**Fractured Horizon** | 96 | none of his own | – | – | 0 | **18** his knee is up; **30** his foot strikes the mirror; **54** the deck breaks up under Kage, until 60 | Takashi/Domain Expansion Cast/Stomp |
| `takashi.flashStep`<br>**Between Two Breaths** | 88 | Blade 30–35 Mid 11 | 2.40, 1.15 | 25 | +4.20 | **12** low, and still; **20** he is gone until 28 | Magic Sprint Forward, Takashi/Withdrawing Sword |
| `takashi.solarCleave`<br>**The Sun Turns** | 104 | Blade 22–28 Mid 7<br>Blade 38–43 High 7<br>Blade 60–66 Overhead 14 | 2.35, 1.25<br>2.30, 1.55<br>2.35, 0.65 | 19 | +2.40 | – | Takashi/Great Sword High Spin Attack |
| `takashi.sunfall`<br>**Sunfall** | 116 | Blade 50–56 Overhead 15 | 2.20, 0.55 | 42 | +2.80 | **18** off the deck; **48** down | GS jump attack |
| `takashi.voidHeel`<br>**Nothing Under the Heel** | 92 | Elbow 18–22 High 6<br>Foot 42–47 High 9 | 0.58, 1.52<br>1.25, 1.58 | 15 | +0.24, +0.40 | – | Unarmed/Punch To Elbow Combo, Capoeira/meia lua de compasso |
| `takashi.kneelingSun`<br>**The Kneeling Sun** | 108 | none of his own | – | – | 0 | **22** the sword over his head, point down; **40** on one knee, the blade in the mirror: the burst, until 48; **70** still on his knee | GS casting, Magic 2H Magic Area Attack 01 |
| `takashi.palm`<br>**Stand Back** | 54 | Palm 17–21 Mid 4 | 0.88, 1.35 | 14 | +0.28 | – | Magic 1H Magic Attack 01 |
| `takashi.risingSun`<br>**Sunrise** | 72 | Blade 19–25 Mid 10 | 1.55, 2.55 | 16 | +0.14 | – | GS slash (2) |
| `takashi.lastClick`<br>**The Last Click** | 92 | none of his own | – | – | 0 | **20** the blade goes home; **42** the click: every hanging line tears open; **48** the counter stance until 74 | Takashi/Sheathing Sword |
| `takashi.swordRush`<br>**Sword Rush** | 168 true | none of his own | – | – | 0 | **18** the burning sword is up: the swords of the sky gather over the two of them, one after the other until 40; **48** it comes down and points at Kage: they come; **78** the first strikes, and one more every 6 or 7 frames; **158** the great one, the last | GS casting, GS slash |
| `takashi.verdict`<br>**Absolute Silence** | 112 true | none of his own | – | – | 0 | **24** he leaves the deck; **48** 2.2 m up, his cloak hanging as in water; **84** he points at Kage and holds it | Takashi/Domain Expansion Cast/Floating, Takashi/Domain Expansion Cast/Pointing |
| `takashi.verdictCuts`<br>**Five Judgments** | 112 true | none of his own | – | – | 0 | **42** the first; **60** the second; **75** the third; **88** the fourth; **100** the fifth | Takashi/Domain Expansion Cast/Pointing |
| `takashi.erasure`<br>**Memory Erasure** | 100 true | Blade 40–45 Mid | 2.50, 1.20 | 40 | +6.00 | **6** on the deck, low, the sword home; **20** the ring glints, crimson and gold; **30** he is gone until 38 | Takashi/Withdrawing Sword, Takashi/Stable Sword Outward Slash |
| `takashi.verdictBroken`<br>**The Silence Breaks** | 120 true | none of his own | – | – | 0 | **14** down on one knee, the sword in the mirror, until 92 | Magic Idle To Crouch, GS impact (3) |

### The rage art, Sovereign Eclipse

| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `takashi.rageCatch`<br>**Sovereign Eclipse, the catch** | 96 true | Shoulder 24–34 Mid | 0.60, 1.28 | 24 | +3.80 | **2** coiled, the ring of his guard blazing: 20 frames of warning; **54** spent: open until the end | Takashi/Body Block, Agile/Thrust Slash |
| `takashi.rageLaunch`<br>**Sovereign Eclipse, the war hero** | 86 true | none of his own | – | – | 0 | **4** a throat in his hand; **16** the elbow; **30** the first knee; **42** the second; **54** the uppercut; **66** the hurricane kick, 1.2 m up; **82** down | Takashi/Superhuman Choke Lift, Takashi/Illegal Elbow Punch, Takashi/Knee Jabs To Uppercut, Takashi/Hurricane Kick |

<!-- end of tables -->

## How he chooses

`TakashiStyle.cs`. Every blow is an ability; the buttons give the same moves by phase. What Kage has just done comes first, one roll for each thing he does:

| Kage | I-A | I-B | II | III |
| --- | --- | --- | --- | --- |
| jumps | Crescent Whip, Gate-Kicker | Heaven Cut | The Hands of the Dead | Sunrise, Between Two Breaths |
| misses | Silent War Clinch, Rib Breaker | Gate, then Edge; Bone, then Steel | Titan Gauntlet | Three Suns |
| presses one button over and over | The Open Hand, then over his shoulder; Father's Verdict | Zanshin with its counter; Bone, then Steel | Sovereign Pressure | The Last Click with its counter; The Kneeling Sun |
| stands behind his guard for half a second | The Sovereign's Grip, Father's Verdict, Reaping Floor | Flash-Draw, Under the River | Titan Grasp, Sovereign Pressure, Heaven-Splitting Drop | Fractured Horizon, The Kneeling Sun |
| guards low | Crescent Whip | The Last Form, Eclipse Cleave | Heaven-Splitting Drop | Sunfall, The Sun Turns |
| lands three in a row | Over and Under, out of it backwards (I-A) | | | |

After that he takes by weight what is ready and in reach. What has not been seen yet in the fight weighs four times as much, the last one again a third, and nothing comes three times running. A Kage who lies there is only met by what is not out before he stands. Between two blows he rests 13, 11, 16 and 10 frames (9 and 7 in phase I until 2027-01-02: it left no gap to answer in, for Kage or for his own guard). In phases II and III he walks and never runs. In III more than every second blow is followed by **the calm walk**: 42 to 64 frames in which nothing of his begins and he only comes nearer.

What he goes straight into from what is in `TakashiAbilities.Flow.cs` (`RegisterStrings`), phase III's in `.Domain.cs`. Inside the Susanoo his bare hands lead into the giant's blows, the first one in the list that is ready.

**He parries.** The owner, 2027-01-02: "parry much more often, armed and unarmed", so that nobody mashes through him. A blow of Kage's is met in one of two ways, and both grow with every blow that comes again:

| | I-A | I-B | II | III | Where |
| --- | --- | --- | --- | --- | --- |
| He sees it coming and answers | 62 % | 68 % | 32 % | 46 % | `TakashiStyle.ParryRoll`, never above `ParryCap` |
| It is too fast to be seen, and his hands meet it anyway | 62 % | 66 % | 34 % | 46 % | `boss.json`, `AIInputSource.Deflect.cs` |
| Frames before he may meet another | 26 | 22 | 70 | 48 | `boss.json` |
| Most in a row | 3 | 3 | 2 | 2 | `boss.json` |

The second line is new for a boss: a jab takes 5 to 9 frames and he looks for 10 before he answers, so quick hands got past him every time. A heavy blow is met less, at .8 of it. Each one he meets costs Kage posture. Grabs, the charged blow and a parry of his own blows are still the ways through.

**Sword Rush** (`takashi.swordRush`, `TakashiAbilities.SwordRush.cs`) is the rain of swords, and an ability like the others: nothing falls out of this sky by itself (the owner, 2027-01-02). He begins it from 2.4 to 7.5 m, also over a Kage who lies there, and it comes again after 7 seconds at the soonest.

- **The sky answers** (18). The burning sword goes up, every sword in the sky turns its point down and brightens, and eleven join a row over the two of them, one every 2 frames, each a note higher. The camera opens for the row (`CameraRig.Contain`).
- **They come** (48). He points. Five swords are meant for Kage, 13 frames apart from 78 on, which is enough for a fresh parry each. Between them five more fall 1.35 to 2.3 m beside him, into the ways out. The great one comes last (158).
- **What is seen of each:** a ring on the mirror as wide as it strikes, for 34 frames (the great one 46), and a hair of light down to it. One meant for Kage goes where he walks. For the last 16 (20) it is fixed and white: a step or a dash is out of it.
- **What it does:** Mid 5, and his feet stay on the ground; the great one Mid 11, and he goes down. All can be guarded. A parry breaks one and costs Takashi 5 % of his posture, the great one 14 %. Whoever has been struck is let go by the small ones for 26 frames; the great one always counts.
- **The way through:** he has armour only until he has pointed. Struck out of it after that, every sword that is not fixed yet goes out in the air. It ends with the verdict, with a rage art, and when Kage is thrown.

What the click of the scabbard opens are **echoes**: up to three of his last cuts within 200 frames, each where the blade went, 14 frames after the click and 6 apart, Mid 4.

## Where what is

| Part | Files |
| --- | --- |
| The whole, phase I's fight, how he chooses | `TakashiAbilities.cs`, `.Martial.cs`, `.Flow.cs`, `TakashiMoves.cs`, `TakashiStyle.cs`, `TakashiCues.cs`, `Roster/Takashi.cs`, `takashi_contract.py` |
| The Susanoo | `TakashiAbilities.Susanoo.cs`, `TakashiCues.Susanoo.cs`, `VFX/SubBoss/TakashiSusanoo.cs`, `TakashiSusanooView*.cs`, `Vfx.TakashiSusanoo*.cs`, `Vfx.TitanFire.cs`, `Kage/KageTitan.shader`, `CameraRig.Contain` |
| Phase III, Sword Rush, the verdict, the rage art | `TakashiAbilities.Domain.cs`, `.SwordRush.cs`, `Vfx.TakashiSwordRush.cs`, `.Verdict.cs`, `.RageArt.cs`, `TakashiCues.Domain.cs`, `RageArts/TakashiRageArt.cs`, `Vfx.TakashiPhases*.cs` |
| The domain as a place, the screen, the look of his blows | `Stage/ArtScenes/TakashiDomain*.cs`, `UI/Hud.Takashi*.cs`, `Vfx.Takashi.cs`, `Vfx.TakashiFlow.cs` |
| His fire, and the Susanoo's ([the game's fire](../flame-system.md)) | `VFX/Flames/Flames.cs`, `Vfx.TakashiFire.cs`, `Vfx.TitanFire.cs` |
| Drawings | `characters/takashi*.py` and `takashi_pack.py`. Three clips are cut from others: `takashi.erasure`, `takashi.colossalTrap` and the grip that missed (`SpriteSplices.ActThree.cs`) |
| Sounds | `Tools/sfx/foley/takashi_one.py`, `takashi_susanoo.py`, `takashi_domain.py` |
| Pictures | `TakashiPhasesReview`, `TakashiSusanooReview` and `TakashiStageReview`, through `Tools/kage_unity.py`, into `Screenshots/review/act3-takashi` |

## Cues

Every move has `.windup` on frame 1, `.release` two or three frames before its edge, `.contact`, `.contact2`, ... on the first live frame of each blow and `.fade` after the last, all after its own id (`GonryuCues.Beats`). `TakashiCues` names what else there is; each part keeps its own in a partial file. Whoever makes the fight registers a cue silent, whoever makes the effect registers the same name again with what it shows.

## Effects

Hard-edged flat shapes, ink and gold. No bloom that muddies, no second camera, no `RenderTexture`, pooled particles, 60 fps on a phone.

| Phase | Style | Colours |
| --- | --- | --- |
| I-A | Concussive air and dry sumi ink: cones of pressure out of the fist, double rings of bone and gold on a heavy hit, fat dry-brush dots, dust in plumes. Armour: a gold-rimmed sheen of ink over shoulders and hat, and a clang | bone `#FFF8EC`, charcoal `#1A1419`, antique gold `#DFAC4F` |
| I-B | Imperial sumi and crimson ribbon: ink crescents with a gold edge and a hairline of crimson after them. The hollow gold ring glints at his hip before a draw. The click of the scabbard opens hairlines where the last cut went, 14 frames later | obsidian `#120D12`, gold edge `#E8B854`, crimson `#A61D2F`, hamon `#F4F6F8` |
| II | Molten armour, breaking tsunamis, the black eclipse: a sculpted wave of ivory and gold with a burgundy belly behind every swing of the wave blade, pillars of amber out of cracked deck, 5 to 7 frames of hit-stop even on a guard. A parry cracks its plates white-gold and shards fly | burnt amber `#6E2C0A`, molten gold `#FFD84A`, foam `#FFF7E4`, void `#08060A`, lacing `#C92434` |
| III | Cosmic void, solar flames, negative cuts: ribbons of fire along the sword, hairlines of gold that hang 16 to 22 frames and then tear into black and gold gashes, 2 or 3 frames of the picture turned inside out on the heaviest blows, rings on the mirror underfoot | void `#050408`, sun `#FFB82E` to `#FFF6CC`, fire `#FF6E1A`, white, black |

**His fire is live** since 2027-01-02. It was drawn into every sprite of phase III and into the Susanoo's atlas, one stiff shape that was carried about; now no drawing has a flame on it. **In phase III only his sword burns**, and the way it has just cut, in the game's own fire: nothing on his body, nothing under him, nothing on the swords of the sky (the owner, the same day). The black sun keeps the fire it always had, drawn by `TakashiDomainScene.Eclipse`. The Susanoo's stands behind its plates and behind both fighters.

**The giant is read first.** While it stands the camera goes out until all of it is in the picture, beside Kage and him: over 1.15 seconds as it gathers, home again in 1.5 as it falls in. A blow that reaches further or raises the blade widens that for as long as it lasts, read half a second ahead (`TitanWatch.Reaches`), and with his back to the end of the stage the picture goes past it. In a blow everything but the limb that strikes is darker, and that limb burns from the first frame of the warning. The lacquer before him is drawn at .26.

## Size

100 clips, **160.4 MiB in ASTC 6x6**, no sheet longer than 4088. A phone's budget is 256. His stage has no ledges and lets only the nine weapons of Act III in, so beside him Kage takes 82 at the most: Tenkai 51, his bare hands 13, and about 18 of what those borrow. The Susanoo's atlas takes 2.

## Not known yet

Nobody has played him. His damage was set beside Soma's and Akari's against a machine's player who never parries on purpose. Open are whether the verdict is fair, whether his parries and Sword Rush are as hard as they should be, how the sounds come across, and the frame rate of the domain on a phone.
