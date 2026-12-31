# Nagi, the Stilled Bell: the move sheet

The fight and its drawings (SAN-345). Where this page and the code differ, the code is right: `NagiMoves`, `NagiAbilities` (three files), `NagiInside`, `NagiRings`, `NagiHush`, `NagiStyle`, and `AIInputSource.Nagi`. What the owner may tune is in `Resources/Tuning/nagi.json`.

Pictures: `Screenshots/review/act3-sprites/nagi-design.png` (at the scale of the game, with the line-up) and `nagi-close.png` (both stances, large). They are of the first stage: the rings, the hush and the ripples in them are sketches, laid over the drawings. In the game `NagiRingView` and `NagiHushView` draw them.

## Who Nagi is

A blind bell monk of the Fortress, very still. When the Fortress took its vow of silence the tongue was torn out of the bell. Nagi went on carrying it, and strikes it by hand. *Nagi* 凪 is the calm when the wind drops.

Texts about Nagi use the name, never "he" or "she". In this page "he" is always Kage.

| | The Toll | The Hush |
| --- | --- | --- |
| Clip | `Idle` | `Idle@hush` |
| Stance | Upright, feet together under the robe, nothing moves. The left fist holds the bell out on a hand's breadth of cord. The right palm waits beside the bronze. | One knee nearly on the deck, head forward. The left palm feels the air. The bell hangs behind the right hip on a long sling, wrapped in black cloth. |
| Dress | Hood of plaited straw, saffron robe, sleeves to the deck, a soot-green surplice over the shoulder | The hood has fallen on the back, an ivory cowl with two tails. The right shoulder is bare, the robe tucked to the knee. The surplice is wound round the bell. The torn-out tongue hangs at the belt. |
| Outline | A bell: narrow at the top, wide at the hem, no gap in it | A long low triangle with an open hand in front and a weight behind |
| How Nagi fights | Waits at 2.4 to 4.5 m and lets the rings come to him. Each height has its answer. | Goes to where the last noise was |
| Beaten by | Reading how high the bell hangs, and giving the ring back | Quiet feet |

- **Size:** body scale 1.30. A metre of the street is 37.9 mm in the files. The bell is 0.57 m from loop to mouth.
- **Health and defence:** 480 and 10 %, damage 1.35, "ranged" (`JsTables.ActThree.cs`).
- **Rung on `ActThreeSubBossLadder`:** a step over Moro. Skill 0.45, move rate 1.06 and 1.18, damage 1.62 and 1.80, health multiplier 3.05. The base damage is lower than Moro's 1.55 because rings hit more often than blows.

**No attack belongs to both phases.** Phase 2 clips have `stance='hush'`.

## The rings

The bell has no tongue: it sounds only when a palm strikes it. **Where the bell hangs is where the ring goes.** That can be seen at least 24 frames before the stroke, and it is the only thing he has to read.

| Ring | The bell hangs | Shape | Hits between | Speed | Answer |
| --- | --- | --- | --- | --- | --- |
| Low | at the shins, Nagi bends down to it | flat on the deck, ripples ahead of it | 0 and 0.32 m | 5.2 m/s | **Jump** |
| Mid | at the breast | upright | 0.80 and 1.55 m | 6.2 m/s | **Parry: it goes back.** Or roll through it |
| High | at the brow, both arms up | tilted like a brow | 1.48 and 1.95 m | 5.6 m/s | **Duck** (crouched his head is at 1.40) |

- They are ordinary projectiles (`ProjectileDef`, `parryable`), one hit each, damage before the rung 6. They start 0.8 m ahead of Nagi. Whoever stands nearer than that is not hit by a ring, but the close answers are there for him.
- All three can be guarded and parried. Only a parried one goes back, from any height: at 8 m/s along the height it came on, and it is Kage's then. It does 6 to Nagi and takes a sixth of the posture.
- **The return can be returned.** From 3 m on, Nagi may answer a returned ring with *The Answer* (`nagi.answer`), once per ring: 40 %, and only in phase 1. It comes back at 8 m/s. If he parries it again it always lands, for a third of the posture.
- **Not Akari's.** Hers are iron: solid, closed, gold on black, with spikes, and they hover and circle. These are thin open lines in the green of the bell with two fading echoes behind, and they only ever fly straight.
- After a low ring nothing arrives for 40 frames, wherever he stands: his jump lasts about 35. After a mid or a high one it is 24.

## How Nagi listens

Only in The Hush. In The Toll Nagi always knows where he is.

**The hush** is 6.0 m of the 15.2 m of the arena, laid where the vow was taken. If Nagi stands near a wall it is moved in from it. It lies for 12 seconds, lifts for 6, and is then laid again round Nagi with `nagi.listen`. As it is laid his noise is at least 45: he has to go quiet first. It moves nobody and hurts nobody. In it:

- **Nothing is heard:** no steps, no steel, no bell, and the music sinks to a hum. That is done in the mix (`KageAudio.Hush`), and it has to be asked for again every frame, so it can't outlast the fight, a retry or a pause. Tells are only seen, and a ring makes no sound until it arrives.
- **Nagi can lose him.** Outside it Nagi hears him everywhere. That is the bargain: outside he hears the bell and is always found, inside he has silence and can vanish.

**The noise he makes** is one number from 0 to 100.

| What he does | Noise |
| --- | --- |
| Stand, crouch, walk, guard | 0 |
| Run | +1.2 a frame |
| Dash, back step, roll | +35 |
| Land from a jump | +20 |
| A light blow, hit or not | +18 |
| A heavy blow or an art | +30 |
| His blow lands on Nagi | +12 more |
| He guards a blow | +10 |
| He parries | 0: a clean parry is quiet |
| 20 frames without noise, and from then on | −1 a frame |

- **Over 60: found.** Nagi turns to him and attacks where he is.
- **Under 25: lost,** and for at least 45 frames. Nagi attacks *the place of the last noise*. It is marked on the deck.
- **Between the two** Nagi keeps what was the case before, but turns toward him slowly.
- **Inside the hush a held walk stays a walk.** Everywhere else he breaks into a run by himself after 25 frames. In here he runs only on a dash or a double tap (`Fighter.walksSoftly`, off for everybody else). The first time he stands in it a paper slip says so, once per save: "Walk softly. Nagi hears a run."
- One dash out of silence (35) does not give him away, nor does one light blow that lands (30). Both together do (65). One quick thing at a time is always allowed.

**What he gets for it:** a blow on Nagi while he is lost does 1.3 times its posture, and the first one breaks off whatever Nagi is doing. Then he has made himself heard.

**Everything heard has a partner that is seen,** so that the fight can be won without sound:

| Heard | Seen |
| --- | --- |
| How loud he is | Ripples on the deck at his feet, with a dark edge: one small grey ring under 25, two over it, three wide red ones over 60 |
| "Found" | `nagi.found`, 16 frames: the head snaps round and the open palm points at him |
| "Lost" | `nagi.lost`, 24 frames: the head goes on turning, the palm sinks, the tails of the cowl hang still |
| Where the last noise was | A small green mark on the deck, that shrinks as it is forgotten |
| The palm on the bronze | A white flash in the palm, and dust off the bell |
| Which ring comes | How high the bell hangs, and the shape of the ring |
| The hush | A drawn line upright at each edge, on which the ripples of the outside stop. Within it the waves on the deck lie level. One second before it lifts the edge flickers. |

## How to read the numbers

- **Frames** are the move's, 60 a second at speed 1. The first number of the blow is the tell. The phases play at 1.06 and 1.18. No tell is shorter than 18 in the fight.
- **Lands** is metres ahead of the middle of the feet and metres over the deck. Kage standing: top of the head 1.64, chest 1.19, hips 0.81. Crouched, his head is at 1.40.
- On the sling only the bell strikes, from about 1.4 m on. The cord does nothing.
- Damage is before the rung. *Magic* is Pro Magic Pack/Standing, *Axe* is Pro Melee Axe Pack/standing, *GS* is Great Sword Pack/great sword. Most moves are posed by hand, exposure by exposure, over the take that is named. `render.py` plays a take that a clip gives as a list only between keys up to 40 frames apart; over a longer range it blends the two end poses, and what lies between is by hand alone.

## Phase 1: The Toll

| Move | Frames | Blows: frames, level, damage | Lands (ahead, up) | Takes |
| --- | --- | --- | --- | --- |
| `nagi.tollLow`<br>Low Toll | 78 | 30 ring Low 6 | ring from 0.52, 0.29 | Magic 1H Magic Attack 02 f1-64 |
| `nagi.toll`<br>Toll | 76 | 30 ring Mid 6 | ring from 0.78, 1.00 | Magic 1H Magic Attack 01 f1-68 |
| `nagi.tollHigh`<br>High Toll | 76 | 30 ring High 6 | ring from 0.61, 1.35 | Magic 1H cast spell 01 f1-60 |
| `nagi.twoTolls`<br>Two Tolls | 122 | 30 ring Low 5<br>74 ring High 5 | as the single ones | Magic 2H Magic Attack 04 f1-76 |
| `nagi.weight`<br>The Weight | 72 | 24–29 Mid 7 | 2.40, 1.28 | Axe melee attack backhand f9-67 |
| `nagi.threshold`<br>Threshold | 74 | 26–31 Low 6 | 2.55, 0.27 | Axe melee attack 360 low f7-52 |
| `nagi.nightfall`<br>Nightfall | 92 | 34–39 Overhead 9<br>40 ring Low 3, 1.6 m to both sides | 1.5, down to 0 | GS casting f1-130 |
| `nagi.swallow`<br>Swallows | 60 | 20–26 Mid 6 | 1.2, 2.8 | Magic 2H Magic Attack 01 f7-61 |
| `nagi.eveningBell`<br>**Evening Bell**, signature | 190 | 44–52 High 9<br>92 ring High 5<br>120 ring Mid 5<br>148 ring Low 5 | 2.84, 1.59<br>rings from 0.8 | Axe melee attack 360 high f9-74 |
| `nagi.coldRim`<br>Cold Rim, *close* | 78 | 20–24 Mid 3<br>44–48 Mid 6 | 1.3, 1.3<br>1.4, 1.3 | `closeup.py` over Magic 2H Cast Spell 01 f1-60 |
| `nagi.byTheEar`<br>By the Ear, *close* | 70 | 22–26 High 6 | 1.3, 1.6 | `closeup.py` over Axe melee combo attack ver. 3 f8-60 |
| `nagi.makeRoom`<br>Make Room, *shove* | 64 | 20–26 Mid 5, pushes him 2.6 m | 0.9, 1.2 | Magic 2H Magic Attack 02 f4-80 |
| `nagi.answer`<br>The Answer | 48 | 20 ring, only to a returned one | ring from 0.8, at its height | GS pack spell cast f1-32 |

| Move | How he sees it coming | What it does | What he can do besides guard |
| --- | --- | --- | --- |
| Low Toll | Nagi bends down and holds the bell at the shins. The palm goes back. | A ring along the deck. | **Jump it**, and come in over it. Nagi is bent for 40 frames. |
| Toll | The bell stays at the breast. The whole back turns away with the palm. | A ring at the chest. | **Parry it: it goes back.** Or roll through. |
| High Toll | The bell goes up before the brow, and the sleeves fall open from both arms. | A ring over a crouching man's head. | **Duck**, and walk in underneath. |
| Two Tolls | Low Toll, but the bell doesn't come to rest: it climbs from the shins to the brow. | A low ring, 44 frames later a high one. | **Jump, then duck.** Or run in after the jump: the second ring is born behind his back. |
| The Weight | The cord slips a metre through the fist and the bell sinks to the deck behind the hem. | The bell swung up and across on its cord. | **Step in:** nearer than 1.4 m there is only cord. A parry drops the bell on the deck, open for 40 frames. |
| Threshold | The bell scrapes in a half circle behind Nagi. Sparks on the stone. | Round the feet, a hand over the deck. | **Jump.** |
| Nightfall | Both arms lift the bell as high as they reach and hold it for 10 frames. | It comes down with its mouth on the deck, and a small ring runs out from under it. | **Roll past it.** The bell stands on the stone and Nagi with both hands on it, open for 50 frames. |
| Swallows | Only at a Kage in the air. The mouth of the bell turns up. | A blow of the bell straight upward. | Come down behind Nagi. |
| **Evening Bell** | Feet together, and the cord runs out in loops. The robe begins to stand out by itself. | One turn with the bell at the full length of the cord. It comes home to the brow and is struck, sinks to the breast and is struck, sinks to the shins and is struck. | **Duck the bell**, or be inside 1.4 m. Then **duck, parry, jump**, always in this order, 28 frames apart. The parried one goes back between the other two. Nagi stands open for 42 frames after the last. |
| Cold Rim | He is against Nagi. The rim is set on his breastbone, gently, and the palm draws back. | The rim, then the palm on the bell, through him. | **Step back after the first**: 20 frames between them. Or parry the palm. |
| By the Ear | The bell comes up beside his head. | One stroke, next to his ear. For half a second the picture hums. | **Duck.** Nagi's arms are both over him. |
| Make Room | Nagi leans far back and both sleeves gather. | Both palms, and he slides out to the distance of the rings. | **Jump back** as Nagi leans, or parry: it turns Nagi round. |
| The Answer | The ring he sent back is on its way, and the palm is lifted already. | It is sent to him once more, faster. | **Parry it again.** Now it lands. |

All three rings of the Evening Bell fly at 6 m/s, so they arrive as far apart as they left. The jump comes last, so that nothing meets him in the air. The turn passes 0.05 m over the head of a man who ducks.

## Phase change: Taking the Vow

`nagi.vow`, 120 frames, from half health. Begins in `Idle`, ends in `Idle@hush`. Takes: Magic 2H Magic Area Attack 01 f1-90. Nagi can't be hurt from 1 to 84.

1. **1–30:** Nagi lifts the bell in both hands as for the loudest stroke of all. The hood slides back.
2. **31–45:** It is not struck. It goes down, mouth on the stone.
3. **46:** both palms on the bronze, and **the hush runs out**: a ring along the deck, Low 5, 3 m to both sides. **Answer: jump it.** The tell is 45 frames. Where it stops, the edge stands up.
4. **47–84:** the surplice comes off the shoulder and is wound round the bell. The sound of the world goes out: first the wind, then the music.
5. **85–120:** the sling runs out behind, and the open palm comes up. Whoever has gone quiet by now begins the phase lost.

## Phase 2: The Hush

| Move | Frames | Blows: frames, level, damage | Lands (ahead, up) | Travel | Takes |
| --- | --- | --- | --- | --- | --- |
| `nagi.deadCalm`<br>**Dead Calm**, signature | 118 | 46–54 Mid 11 | 3.00, 0.96 | +0.9 | Magic Idle 04 f104-174 |
| `nagi.plummet`<br>Plummet | 84 | 30–35 Overhead 9 | 2.63, 0.19 | +0.1 | Axe melee attack downward f9-60 |
| `nagi.undertow`<br>Undertow | 80 | 26–33 Low 7 | 1.6, 0.2 | +2.2 | GS slide attack f2-46 |
| `nagi.slackWater`<br>Slack Water | 106 | 24–28 Mid 4<br>54–59 Mid 7 | 1.6, 1.3<br>2.73, 1.14 | +0.1 | Axe melee combo attack ver. 3 f12-70 |
| `nagi.longBreath`<br>Long Breath | 132 | 22–26 High 4<br>46–50 Mid 4<br>86–91 Overhead 8 | 2.21, 1.60<br>2.34, 1.15<br>2.42, 0.20 | +1.7 | GS high spin attack f1-55 |
| `nagi.whereYouStood`<br>Where You Stood | 76 | 32–37 Mid 7 | 1.1, 1.3 | up to +3.2 | GS run (2) f1-19; GS pack spell cast f5-29 |
| `nagi.unheardLow`<br>Unheard, low | 72 | 28 ring Low 7 | ring from 0.7, 0.2 | 0 | Magic 2H Magic Attack 05 f10-46 |
| `nagi.unheard`<br>Unheard | 72 | 28 ring Mid 7 | ring from 0.9, 1.2 | 0 | Magic 2H Magic Attack 05 f38-93 |
| `nagi.updraught`<br>Updraught | 62 | 22–28 Mid 6 | 1.6, 2.2 | +0.1 | Magic 1H Magic Attack 03 f12-50 |
| `nagi.tongue`<br>The Tongue, *close* | 74 | 22–25 Mid 5<br>42–46 High 7 | 0.7, 1.2<br>0.5, 1.7 | 0 | `closeup.py` over Axe melee combo attack ver. 3 f12-66 |
| `nagi.lowTide`<br>Low Tide, *close* | 72 | 22–26 Low 5<br>43–47 Mid 7 | 1.0, 0.1<br>1.0, 1.5 | +0.2 | `closeup.py`; Axe melee attack kick ver. 2 f1-43 |
| `nagi.beStill`<br>Be Still, *shove* | 66 | 22–28 Mid 4, pushes him 2.6 m | 1.0, 1.3 | +0.2 | Magic 2H Magic Attack 04 f10-92 |
| `nagi.listen`<br>Listening | 70 | no blow; lays the hush again | – | 0 | Magic Idle To Crouch, Crouch Idle, Crouch To Standing Idle |

| Move | How he sees it coming | What it does | What he can do besides guard |
| --- | --- | --- | --- |
| **Dead Calm** | Everything of Nagi's stops, the tails too. The bound bell goes once up and over behind the back without a sound. The mark of the last noise turns white. | The bell along the whole sling at that mark, the longest and hardest blow of the fight. | **Make a noise, then leave it quietly.** Or roll under it. If it strikes nobody the sling lies stretched: 52 frames open. |
| Plummet | The bell rises over the hood and hangs there for 8 frames. | It drops on the mark. | **Step off the mark.** The bell is in the deck for 34 frames. |
| Undertow | Nagi sinks onto the front knee and the free hand touches the deck. | A slide on the knee, the bell sweeping ahead at the ankles. | **Jump**: Nagi slides through under him and shows the back. |
| Slack Water | The bell circles once close to the hip. | Two level circles: a short one, then the whole sling. | **Come in after the first.** Inside 1.4 m the second is only cord. Whoever retreats runs into it. |
| Long Breath | The palm closes, the only time in this phase. | High, chest, **a stop of 36 frames** with the bell overhead, then down. | **Duck the first, parry the second**, and use the stop: one hit there ends it. |
| Where You Stood | The palm turns toward the mark, and the weight goes on the front foot. | A run to the mark, and the open palm into whoever stands there. | **Not to be there.** Nagi runs past him and listens: free from behind for 38 frames. |
| Unheard, low | Nagi kneels and lays the bound bell on the deck. The palm goes back. | A flat ring, without a sound until it arrives. | **Jump.** |
| Unheard | Nagi draws the bound bell up against the breast with both arms. | An upright ring, as silent. | **Parry it.** It goes back, and it rings aloud: Nagi is deaf for two seconds, and he counts as lost. |
| Updraught | Only at a Kage in the air. The sling goes down behind the heel. | The bell straight up on its cord. | Air dash to the side. |
| The Tongue | The left hand goes to the belt. Black iron shows between the fingers. | The torn-out tongue into the ribs, then up under the jaw. | **Parry the first**, there is no second then. Or duck the second: 17 frames between them. |
| Low Tide | The front heel draws a line on the deck. | His foot swept away, then the shoulder behind a folded arm. | **Hop** the heel and strike down. |
| Be Still | Both palms go to Nagi's own breast. | Then to his. He slides away, and the noise of it (+20) is his. | **Step past it**, or parry. |
| Listening | One ear and one palm on the deck. | Nothing. If the hush is lifted it is laid again from here, at frame 24. | **Strike.** It is an open door for 70 frames, and any blow opens it: but for that he has to get there quietly. Over 60 on the way there, Nagi is up again in 12 (`nagi.listen.up`). |

## The ultimate: The One Note

Once, below a quarter of the health. Six clips, because its rings come in any order; the bare bell hangs at the breast between them. No blow stops it before the note has left, not even a heavy one.

| Clip | Frames | What happens |
| --- | --- | --- |
| `nagi.oneNote` | 60 | The cloth falls off the bell. Nagi takes the iron tongue from the belt and hangs it back in. The hush spreads over the whole arena. |
| `nagi.oneNote.low`, `.mid`, `.high` | 50 each | Three rings, one at each height, soundless, 7 each, at 6 m/s. The palm meets the bell at frame 28. The order is drawn from the fight's own stream (`nagi/note`), and the bell hangs at the height of each for 24 frames before. Before each one Nagi turns to where he was last heard. |
| `nagi.oneNote.note` | 125 | Nagi lifts the bell over everything and leans back under it. **At 45: the note.** The first sound for three and a half seconds. One ring as high as three men, 14, at 7 m/s. It can't be jumped or ducked. Then 60 frames of stillness, open. |
| `nagi.silenced` | 130 | Only if he parries the note. |

- **What he can do:** parry it (the usual 8 frames), or roll through it at the last moment. A guard holds it, but costs him most of his posture. Or be inside 0.8 m when it leaves.
- **If he parries it** it goes back, and it is the only blow that Nagi hears coming. Nagi doesn't answer it. Nagi kneels, the bell uncovered, and there is no more hush in this fight for 20 seconds.

## Strings

- **The Toll:** one thing at a time, with a pause between. Threshold → Toll if he jumped it. Two Tolls only from 3 m on. The Weight after a Toll that he rolled through. Make Room when he stays inside 1.2 m for a second and a half. Evening Bell at most every 10 s. Never the same height three times running.
- **The Hush, found:** Slack Water → Undertow if he retreats. Long Breath. Undertow → The Tongue at close range. Unheard after either of them from 3 m on.
- **The Hush, lost:** only Dead Calm, Plummet, Where You Stood, Unheard and Listening, all at the mark. At most three of them, then Listening. Dead Calm at most every 12 s.
- **Pressed at close range:** the two close answers in turn, never the same one twice, then the shove.

## States

`Idle`, `Walk`, `Run`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `KnockOutLoser` and `Impaled`, each in both stances, and one `Kneel`. Nagi has no jump, no roll and no throw. In The Toll the walk moves nothing but the hem; in The Hush each foot is set down before it is trusted.

## The figure

- **Files:** `characters/nagi.py` (proportions, paints, stances), `nagi_parts.py` (models and cloth; its first lines explain the clip fields), `nagi_cloth.py` (draws the cloth), `nagi_arts.py` (the tolls, the signatures, the vow), `nagi_attacks.py`, `nagi_note.py` (the ultimate, found and lost), `nagi_states.py`. `nagi_timing.py` and `nagi_reach.json` hold what the game does with the moves, measured from the compiled code outside Unity. After a change of frames or poses write them again (`SpriteTimingExport` knows Nagi too). Pictures: `python nagi_proof.py render <folder> [clips]`, then `sheets <folder>`.
- **One outline, two bells.** In The Toll the hood with its tuft and the wide hem repeat the bell in the hand. In The Hush the bell is what the outline has lost.
- **Saffron `#E09A1A`** is the robe alone. Its second colour is soot with green in it. The bronze and its verdigris are found on nobody else in the act, and the rings have the same green.
- **The waves on the hem** become level lines higher up: the calm.
- **Dignity.** The eyes are two closed white lines, without bandage or scar. No sign of a real faith is on the robe or the bell: a flower of eight petals, bosses, straw, patched cloth. Nagi never gropes: the open palm is held as others hold a blade.

## Rendering and packing

```
KAGE_OUT=<renders> KAGE_SAMPLES=8  blender -b --factory-startup -P Tools/kage_combat/render.py -- --character Nagi
KAGE_OUT=<renders> KAGE_DEST=<stage> KAGE_SHEET=12288  py Tools/kage_combat/pack.py --character Nagi --export
py Tools/kage_combat/nagi_sheets.py <stage> <sheets>
```

All three folders lie outside Assets. Copy the last one to `Assets/Kage/Art/Sprites/Roster/Nagi`. A full render is 2,760 pictures. The set has 61 clips and 2,553 pictures at half scale: **189.6 MiB in BC7, 84.5 MiB in ASTC 6×6.** Every clip with a strike keeps all its drawings, the others are thinned as usual.

- Every blow is drawn within 0.4 m of its hit point, most within 0.2 m.
- `nagi.eveningBell` has one strike in the clip table, the turn. The game spreads the strikes of a clip over the hit windows of its move, and the three rings have no window: named as strikes, their palm strokes would all play inside the turn.
- The packer still lists the bell and the hem a little below the soles in The Hush, and the eyes hidden in the falls. Both are meant.
