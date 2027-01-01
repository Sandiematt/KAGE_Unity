# Playing Act III: what is new and what to try

For the owner, for the first playtest of Act III (*The Fortress of Silence*).

Nobody has played this version in Play mode yet. It was checked only with still pictures and automatic checks. How it feels in your hands, how fair the fights are, and whether the new tricks are fun are for you to judge.

## Only you can check these

Automatic checks cannot tell us these things. Tick them off as you play.

- [ ] Walk the prelude (*The Disarming*): does the soldier take your weapons cleanly, do the two guards feel fair with bare hands, and does the merchant's shop open right after?
- [ ] Buy a new weapon, go to the Act III map, then open an Act I or Act II stage: are your old weapons still there and still equipped?
- [ ] **Known weak spot — bare hands vs Mirror Guard:** skip buying a weapon at the merchant and enter Road 1 (*The Outer Gate*) with empty hands. Is the first **Mirror Guard** fair to beat without a weapon?
- [ ] Try the special trick of each of the nine new weapons. Do the timings feel good, or too tight?
- [ ] In the test arena (**Ctrl + F10**), climb chains and studded walls, drop through ledges, and pick up and throw all four things. Do the one-time help slips show at the right moment and stay out of your way?
- [ ] **Known weak spot — pressing only one button:** fight **Gonryu**, **Shizune** and **Nagi** using only one attack button (or one repeated combo). Does it stop working, or can one button still beat them?
- [ ] Fight **Nagi** in Phase 2 (*The Hush*): can you follow the fight by eye alone when the sound fades out? Pause and retry inside the silent zone — does the sound come back cleanly afterwards?
- [ ] Do all three sub-bosses feel harder one after the other, and do their two phases feel like two different fights?

## Opening it

1. Open the project in Unity (`Assets/Scenes/KageCampaign.unity`) and press Play.
2. With dev mode on (the default), every playable stage is unlocked and you have plenty of coins, so you can jump straight to **The Disarming** (after Akari) and try any weapon or sub-boss.
3. To test the real coin budget and locks (buying your first Act III weapon after Act II, or entering Road 1 with bare hands), turn dev mode off in Settings or use a normal save.
4. To try **climbing arenas and throwables** right now, open `Assets/Scenes/KageArena.unity`, press Play, and press **Ctrl + F10** (more on this in Step 3 below).

## Controls

These match the **Controls** screen inside the Pause menu (**Esc** or **P**, gamepad **Start**).

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | **A / D** or **← / →** | Left stick or D-pad |
| Jump | **Space**, **W** or **↑** | Stick ↑ or D-pad ↑ |
| Crouch | **S** or **↓** | Stick ↓ or D-pad ↓ |
| Climb (chain or wall of studs) | **W / ↑** and **S / ↓** (**Space** jumps off instead of grabbing) | Stick ↑ / ↓ or D-pad ↑ / ↓ |
| Drop through a ledge | Hold **S** or **↓**, then press **Space** | Tap **↓** twice |
| Punch / Pick up a thing beside you | **J** or **Z** (stays a punch if a foe is right in front of you) | **X** |
| Kick | **K** or **X** | **A** |
| Weapon | **L** or **C** | **Y** |
| Throw (while carrying a thing) | **J**, **K** or **L** (**↑** / **↓** aims; **Guard** puts it down) | **X**, **A** or **Y** (**↑** / **↓** aims; **RB** / **RT** puts it down) |
| Guard / Parry | **O** or **B** (low guard: **↓ + Guard**) | **RB** or **RT** |
| Dash / Dodge | **Shift** | **LB** or **LT** |
| Special / Kunai | **U** or **V** (Kunai: **↓ + U** or **↓ + V**) | **B** (Kunai: **↓ + B**) |
| Rage Art | **I**, with a full Rage bar | **R3** |
| Switch Armory tabs and weapon phases | **Q** and **E** | Shoulder buttons |
| Skip a talk scene | **Tab** or **Backspace** | **View** |

## What is still coming

These parts are still being made. Do not look for them in this build yet:

- Weapon finishers for the nine new weapons: knock-outs use Kage's mixed unarmed finishers.
- A painted title card, music and story scenes of his own for **Takashi** (Stage 14). His fight is there.

---

## Step 1: The prelude — *The Disarming* ("Empty Hands")

Start the short road right after Akari.

1. **The toll soldier:** walk right. An Order soldier stops Kage and takes all of his old weapons for this walk. (Your save keeps them — they still work in Acts I and II.) Try skipping the talk once with **Tab** too: Kage should still lose his weapon.
2. **The walk:** fight two **Fortress Guards** with bare hands, one after the other. They are softer here than on Act III's roads (60% health and slower to attack).
3. **The merchant:** walk on to the stall under the yellow awning. Talking to the merchant (or skipping the talk) clears the road and opens **The Merchant's Catalogue**. There is no coin reward, but if you have less than 1,200 coins he fills your purse up to 1,200, once, so that you can always buy a rare weapon.
4. **Check leaving empty-handed:** if you have enough coins to buy a weapon and press Back, he should ask once before letting you leave empty-handed.
5. **The Act III map:** leaving goes straight to the new light-yellow map with its sun and 14 stages. Open the Armory from the title or a loadout: you should now see a **First Phase** / **Second Phase** switch above the weapon details. In Act III only Second Phase weapons (or bare hands) can be equipped, and in every act before it only First Phase ones.

---

## Step 2: Buying and trying the nine new weapons

Every new weapon has its own sprite set, moves and way to win. You can buy them at the merchant's stall or in the Armory's **Second Phase** tab, or cycle through all of them in `KageArena.unity` with **F8**.

Try each weapon's main trick by hand:

| Weapon | Tier | Price | What to press and look for |
| --- | --- | --- | --- |
| **Kannuki** (Tonfa) | Rare | 1,200 | Guard any blow, or land the whole **Weapon, Weapon, Weapon** (**L, L, L**): bolts slide home on both bars. Within a second and a third press **Kick** (**K**) or **Special** (**U**) for the big **Opened Gate** kick, which goes through a guard. Mix **J**, **K** and **L** after any blow that lands. **Back + Weapon** (**← + L**) catches any blow from the front and answers. |
| **Hibari** (Jitte) | Rare | 1,500 | Press **Back + Weapon** (**← + L**) as a foe swings, lunges or kicks: the fork catches it and hurts him at once, and a gold eye opens in the fork. Then **Weapon** (**L**), **Forward + Weapon** or **Special**: Kage slips under his arm and thrusts from the other side. Check that low cuts and grabs still beat the catch, and that **Back + Weapon** also comes out of any blow that landed. |
| **Tetsugan** (Kanabo) | Rare | 1,800 | Slow, and nothing stops him. **Weapon** (**L**) pressed, then held: he waits with the stone drawn back, and it lands half as hard again. Hold **Back + Weapon** (**← + L**) to stand behind the stone. Let go to shove, press **Forward** to ram, or **Weapon** again to bring it down. Then the **Special** (**U**), a somersault with the stone. |
| **Yamaneko** (Claws) | Epic | 2,600 | Hit cleanly with **Up + Weapon** (**↑ + L** — golden cat's eyes light on the gloves), then keep pressing **Weapon** (**L, L, L**): he leaps after the foe for two rakes and slams him down. **Kick** instead of the last one hurls him at the wall. |
| **Shiranui** (Twinblade staff) | Epic | 3,000 | Tap **Weapon** (**L**) four times, or just hold it: front blade, rear blade, front blade and a whole turn. It gets faster and the flames on both ends grow as long as you keep going. **Back + Weapon** jumps out of reach; **Weapon** again takes you straight back in. |
| **Kurokiba** (Axe) | Epic | 3,400 | Press **Forward + Weapon** (**→ + L**) at two steps' distance. The head chops and bites, then the inner beard drags the foe in, whether he stands or backs away. Press **Weapon** (**L**) while he comes: the Execution, the slowest and hardest blow of this axe. Against a heavy foe (like Gonryu), Kage hauls himself in instead, and nothing stops him on the way. |
| **Nisshoku** (Crescents) | Legendary | 6,000 | The moon is quick, the sun is slow. **Punch × 3** (**J, J, J**): over, under and round him, and light lies round both crescents. **Weapon** (**L**) then shuts both on him. Now hold **Weapon** (**L**) at two steps' distance: the moon goes out and wheels where it met him. Fight on with the sun (**→ + L**, **J**), then press **Weapon** or the **Special** (**U**): both crescents shut on whatever is between. |
| **Ryūjin** (Trident) | Legendary | 7,000 | **Weapon × 4** (**L**), one press a blow: the third throws the foe up, the fourth catches them in the air and runs them through by itself. Then hold **Forward + Weapon** (**→ + L**): the trident flies through the foe and stands there with lightning round it, and Kage has his fists. **Weapon** (**L**) calls it back through the foe and into the fork; **Forward + Weapon** (**→ + L**) or the **Special** (**U**) puts Kage where it stands. |
| **Tenkai** (Twin Swords) | Legendary | 8,500 | Two swords: **Weapon** (**L**) is the black **Kuro**, **Punch** (**J**) the white **Shiro**, and every order of three ends differently. Hit or get blocked with **Weapon × 3** (**L, L, L**) and the air stays torn for five seconds. Then **Forward + Weapon** (**→ + L**) goes through the tear, **Back + Weapon** (**← + L**) shuts both swords on it from where he stands, and **Weapon held** (**L**) cuts through every tear there is. Two may stand at once: the **Special** (**U**), or **Punch × 3** with the last one held, tears the other. |

**Look at:**
- Do the six Rare and Epic weapons' visual effects and sounds read clearly over the pale yellow sky?
- Does each weapon feel clearly different from the others?
- Do the slow five (Tetsugan, Kurokiba, Tenkai, Ryūjin, and the sun of Nisshoku) feel heavy enough, or only slow? Is there time to land them against the roads and bosses of this act, which were tuned before?
- Are any trick timings too strict (especially Kannuki's window for the Opened Gate, whether Shiranui's flow is seen on the staff in time, and whether Ryūjin's spark on the fork is seen before a foe has landed)?

---

## Step 3: Climbing ledges and throwing things

Every Act III road now has climbing arenas: one on each of Roads 1 to 4, two on each of Roads 5 to 8, all twelve different. Road 1's second fight teaches it: the low ledge with a jar, the chain and the crate all lie before the place where the fight starts, so you can try them in peace first.

To practise without a road, use the test arena:

1. Open `Assets/Scenes/KageArena.unity` and press Play.
2. Press **Ctrl + F10**. This opens *Sample Arena* (one of each throwable, two ledges and a chain). Press **Ctrl + F10** again to cycle through all four layouts: *Sample Arena*, *Stone Steps*, *The Hoist* and *High Crossing*. Press **R** to restart the current one.

Try these in order:

- **Ledges:** jump up onto a low ledge, fight a guard on it, and walk off the end.
- **Drop through:** stand on a ledge, hold **S** (or **↓**) and press **Space** (on gamepad, tap **↓** twice). Kage should drop straight through.
- **Climb:** stand at a chain or studded wall and press **W** or **↑** (not Space). Climb up onto the high ledge. Try letting go mid-climb with **Space** or **Shift** (hold left or right to leap that way).
- **Pick up and throw:** stand next to a lying object and press **Punch** (**J** / **X**). Walk and jump while holding it. Press **J**, **K** or **L** to throw it (hold **Up** or **Down** to aim; **Down** throws through the ledge under your feet). Press **Guard** (**O** / **RB**) to set it down.
- **Try all four things:**
  - **Crate:** heavy; knocks foes down on hit and stays whole when dropped on a floor.
  - **Lantern:** breaks and leaves burning fire on the floor for nearly two seconds.
  - **Jar:** fast; takes a big chunk out of a guarding foe's posture.
  - **Powder keg:** its fuse lights when thrown and explodes shortly after, hurting everyone nearby (including Kage!). Hit a burning keg with your weapon to knock it away, or parry a thrown thing to send it back.
- **Help slips:** watch for the one-time paper slips (*Climb*, *Drop through*, *Pick up*, *Throw*) and the small key hint above lying things. They should hide while a foe is attacking.

---

## Step 4: Act III's roads and their mini-bosses

Each of the eight roads is about one mini-boss. He comes alone in the first wave, then in company, and later roads bring the earlier ones back. Every wave has at least one; the rest are **Fortress Guards**, the regular soldiers with a short sabre and yellow clasp (every second one waits behind his guard instead of rushing in).

| Road | New here | Also there | Climbing arenas |
| --- | --- | --- | --- |
| 1 *The Outer Gate* | **Mirror Guard** | | Fight 2: low ledge and one chain |
| 2 *The Barbican Stairs* | **Eaves Stalker** | Mirror Guard | Fight 3: stone steps and a high perch |
| 3 *The Hall of Records* | **Order Halberdier** | Mirror Guard, Stalker | Fight 2: one long gallery with a gap |
| 4 *The Conduit Galleries* | **Lamp Caster** | Halberdier, Mirror Guard, Stalker | Fight 2: two long pipes, one over the other |
| 5 *The Pump House* | **Powder Bearer** | Mirror Guard, Stalker, Halberdier, Lamp Caster | Fight 2: two towers and a cradle. Fight 4: a high walk with kegs |
| 6 *The Silent Belfry* | **Vow Dancer** | Stalker, Lamp Caster, Mirror Guard, Powder Bearer | Fight 2: three beams. Fight 4: three landings |
| 7 *The Lord's Barracks* | **Hall Breaker** | Mirror Guard, Halberdier, Dancer, Powder Bearer | Fight 2: bunks. Fight 3: three planks and a loft |
| 8 *The Last Stair* | **Mute Twins** | all of them | Fight 2: two high landings. Fight 4: the folding stair |

- **Mirror Guard:** carries a round bronze mirror shield. While his mirror is up in front, he throws your kunai and thrown objects right back at you. Throw while he swings, or beat him with melee blows, heavy hits, grabs or hits from behind.
  - **Known weak spot to try:** fight Road 1 with **bare hands** (do not buy a weapon at the merchant). The first wave is one Mirror Guard, the second one Mirror Guard and one guard. Tell us if that is fair, and if the rest of the road is too long without a weapon.
- **Eaves Stalker:** claws, and always looking for height. A dark shadow runs along the floor under you before it drops. Knock it off the chain while it climbs.
- **Order Halberdier:** very long reach, no armour against light hits. Slip inside his point and stay close. In arenas his rising cut hooks up through ledges from below.
- **Lamp Caster:** throws fire from far off, onto ledges too. The lamp flares first. Change level, and go for the Caster before the guards.
- **Powder Bearer:** lobs and rolls lit kegs. Strike one back, pick it up, or hit the load on his back until it catches fire, then get away from him.
- **Vow Dancer:** barefoot, kicks only, always swaying. Watch the hand that goes to the floor: it tells which kick is coming. The slow heel over the back leaves the Dancer wide open.
- **Hall Breaker:** huge axe, bare chest, no constant armour except during his heavy chop, leap and battle cry. Every miss leaves him wide open. In arenas he chops ledges out from under Kage for five seconds.
- **Mute Twins:** always a pair, no voice. Watch the yellow tie on each sleeve: it pulls straight before they cut. They vault over Kage to surround him and strike from both sides at once (**Scissors**). When one falls, the other fights faster.

**Look at:** is a wave too long or too short (it should take about a minute)? Do the roads get harder evenly, from the first (about as hard as Act II's last road) to the eighth (about one and a half times that)? A quarter of your full health comes back each time a gate opens, except the last one of a road (the bar fills, a gold number like "+65" stands over its end, and you hear the gate): do you notice it, and is it enough for 22 to 30 foes, or too much? In the arenas, can you always get up and down, and does anybody ever stand where nobody can reach him?

---

## Step 5: The five sub-bosses

Every Act III sub-boss wears yellow and has two phases that share no attacks.

For each of the five, **try pressing only one attack button** for a stretch, then play normally. Tell us if one button still wins.

### Stage 3 — Gonryu, the Gate Warden
Heavy, cannot be thrown, carries the long bar of the outer gate.

- **Phase 1 (*The Shut Gate*):** holds the road behind his iron boards.
  - **Toll Bar:** the bar stands straight up like a mast, then slams down across the road and stays at head height. **Duck and go in under it** to hit his ribs.
  - **Barred:** he plants the bar upright in front of him. Do not tap it with light hits — a light hit tips the bar over onto you (**Timber**). Use a heavy blow, go behind him, or wait.
- **Phase 2 (*The Broken Gate*, from half health):** he bursts off his iron boards (they stay lying on the floor) and swings the bar freely in one hand. Faster and wider, with long openings after big swings like **No Gate Left** (high turn, then mid turn — duck the first).
- **Ultimate (*The Gate Falls*, below 36% health):** a high turn, a low turn, then a two-handed overhead slam with a marked shock on the floor. Duck, jump, and get behind him: the bar sticks in the floor for a long opening.

**Look at:** do his blows feel heavy and clear to read? Does he shut down one-button play?

### Stage 5 — Shizune, the First Disciple
Takashi's first pupil, fighting with a long naginata.

- **Phase 1 (*The Lesson*):** waits at range, one clean blow at a time.
  - **She learns repeated combos:** if you repeat the same two-hit combo, she taps her staff on the floor (**Noted**). After that, when you start that combo again, she shuts the door with **The Correction** and counters. Vary your attacks — or start the known opener from out of reach to bait her and punish.
  - **The Whole Circle:** her widest head-height sweep — duck or step inside the haft.
- **Phase 2 (*The Examination*, from half health):** she bows and sends a low ring along the floor (**jump it**), unties her coat, and starts leading with long strings.
  - **The broken beat:** in her big strings (**The Unbroken Line**, **Running Hand**, **Cross Out**), she freezes in one pose in the middle. Hit her during that freeze to break the string.
- **Ultimate (*The Last Examination*, below 25% health):** she asks three held-blade questions. Look at where the blade waits:
  - flat at her ear → **duck**
  - on the floor behind her heel → **jump**
  - straight up over her head → **roll through**
  - (Parrying ends it right away; a plain guard holds the blow but does not count as a right answer.) Answer all three cleanly and she drops to one knee.

**Look at:** do you notice her floor tap when you repeat a string? Can you read the freeze in Phase 2 and the three poses of her ultimate?

### Stage 8 — Moro, the Conduit Warden
Keeper of the pipes, bowed under a hank of cable, with one great arm. Heavy, cannot be thrown.

- **Phase 1 (*Live Line*):** strikes from 2 to 3 m with one cable, and takes the floor away in pieces.
  - **Lay the Line:** the cable lies down on the deck. Where it lay, a stretch of floor goes live for three seconds. Jump over it.
  - **Ground him:** stay on the far side of the live stretch. When Moro lays the whole cable or his fist across it, the current goes back into him: he hangs there with his lantern out for two seconds and takes more damage.
  - **Long Span:** the cable stands up behind him, his whole back bends. Go in under his arm.
- **Phase 2 (*Short Circuit*, from half health):** throws off the hank and uses both cables at once, before and behind him.
  - **Short Circuit:** two copper ends bite into the deck, then the current jumps between them. Don't stand between them.
  - **High Line, Low Line:** duck, then jump.
- **Ultimate (*Everything On*, below 34% health):** one cable high (**duck**), one low (**jump**), then both over him in one arch: **come in to his feet**. It grounds him.

**Look at:** can you tell a live stretch from a harmless mark? Do you find out that you can lead him over his own current?

### Stage 10 — Nagi, the Stilled Bell
A blind bell monk carrying a bronze bell without a tongue.

- **Phase 1 (*The Toll*):** waits at range and sends rings from the bell. **Watch how high the bell hangs:**
  - at the shins → **jump** the low ring
  - at the chest → **parry it to send it back** (or roll through)
  - at the brow → **duck** the high ring
  - Nagi can sometimes knock a returned ring back one more time in Phase 1 — parry it again to make it land.
  - **Evening Bell:** one wide sweep (duck or stay close), then high, mid and low rings in that order.
- **Phase 2 (*The Hush*, from half health):** Nagi sets the bell on the stone (jump the floor ring!) and wraps it in cloth. A silent zone opens on the floor.
  - Inside the silent zone, sound fades away and Kage walks softly instead of breaking into a run on his own.
  - Watch the ripples under Kage's feet: running, dashing, jumping and swinging make noise; standing, walking and parrying are quiet. Stay quiet and Nagi loses track of Kage and attacks the green mark of the last sound instead. Hitting Nagi while lost breaks Nagi's attack and deals extra posture damage.
  - **Dead Calm:** Nagi stops still, swings the bound bell up behind, then drives it along the whole sling toward the last noise. Make a sound, then step away quietly.
- **Ultimate (*The One Note*, below 25% health):** silence covers the whole arena, three silent rings fly in random order (watch the bell's height), then one huge ring fills the whole height — it cannot be jumped or ducked. **Parry it** to send Nagi to one knee and clear the silence for 20 seconds.

**Look at:** can you read Phase 2 cleanly with sound low or off? Does the quiet-feet rule feel clear and fun?

### Stage 13 — Soma, the Silent Blademaster
Takashi's last student: a long sword on the back, a short one tied shut in the belt. Never speaks.

- **Phase 1 (*One Cut*):** stands still, makes one cut, and puts the sword away again.
  - **Watch the feet, not the hand.** If the front foot slides out, the cut comes. If the feet stay together, it is a feint (**Nothing**): walk in and strike.
  - Each cut has one answer: blade level behind the neck → **duck**; Soma sinks low → **jump**; blade straight up → **go in under it**; point forward → **roll through**.
  - **Eyes Shut:** if you hack away at Soma, the head sinks and the eyes go dark. Stop. The next blow you strike is turned aside and answered.
- **Phase 2 (*Two Breaths*, from half health):** throws the scabbard along the floor (**jump it**), then fights with both swords, always two cuts. The second goes where the answer to the first would take you.
  - **Reed and Root:** duck, then jump. **Through and Back:** roll twice. **Door and Wall:** go in under the first and stay there. **Two Shores** (one high, one low): step in close, or parry.
- **Ultimate (*The Last Stair*, once, below 25% health):** a cut right through where you stand, then a look back at where you are, then a second cut there. Dodge both, and Soma kneels for two and a half seconds.

**Look at:** do you notice the feet? Is the feint fair? Does one-button play lose here?

### Stage 14 — Takashi, the Master's Flow
Kage's father, and the end of Act III. Four fights in one; the boss bar shows three phases.

- **Phase I, bare hands (100 to 80 %):** the sword stays at his hip. Fists, elbows, knees and kicks, very close and very fast.
  - **The Open Hand:** both palms up and nothing else. Stop striking, or you go over his shoulder.
  - **The Sovereign's Grip:** a crimson and gold glint, then a hand at your throat. No guard helps. Step back, jump, or strike first.
- **Phase I, the sword (80 to 66 %):** he draws, and every kick or elbow now ends in steel.
  - **Flash-Draw** (crimson and gold at his hip) goes through a guard: parry it, or don't be there.
  - **Zanshin:** he puts the sword away. On the click his last cuts open in the air, and then he waits for you to strike. Don't.
- **Phase II, the Susanoo (66 to 33 %):** a giant stands round him and strikes late and huge. Every blow of the giant is marked on the ground first.
  - Gold marks can be parried. Three parried great blows make the giant stagger.
  - **The leap** ignores a guard: roll out of it, then jump the cracks. **The beam:** roll through it or jump it. **The great hand:** roll or jump.
- **Phase III, his domain (33 % to the end):** the whole background breaks and is gone. He walks, and then he is suddenly there.
  - **Infinite Cuts:** lines of gold hang across you before they tear. Dash out, guard or parry; walking is too slow.
  - **Fractured Horizon:** the stomp. Jump when the cracks are under you.
- **The verdict (at 16 %, and again if you stay passive for 25 s and the thin ring round the eclipse fills):** the world goes black and white. Five cuts come, always in the same rhythm, then one last draw across the whole screen. **If the last one lands, you are dead, whatever your health.** Parry it or dodge it at the last moment and he is on one knee for more than a second.
- **His Rage Art (once at most):** a blazing ring and 父・日蝕 on the screen, then he dashes. Jump over it, dodge it or parry it.

**Look at:** is each of the four parts a different fight? Can you read the giant's blows in time? Is the rhythm of the verdict learnable after two or three deaths? Is the last draw fair? How do the sounds come across? Does it hold 60 fps on a phone in the domain?

---

## What nobody has checked yet

- How every one of the nine new weapons feels in real play (speed, reach, and whether the special tricks come out easily).
- Whether pressing only one attack button still beats any of the five sub-bosses (a computer player that does only that now takes more than it deals).
- Whether the first Mirror Guard on Road 1 is fair with bare hands.
- Playing the prelude and buying your first Act III weapon with dev mode off (coins, locks, and going back to earlier acts).
- Climbing, dropping through ledges, picking up and throwing things, and the one-time help slips in Play mode.
- Nagi's sound fade when pausing, retrying or leaving a fight.
- Live sprite alignment, hit feel and frame rate with the new weapons and sub-bosses.

## Telling us what to change

Say who or which weapon, and what happened ("Gonryu, Toll Bar hit me while crouching", "Kannuki, kick window feels too short", "Mirror Guard felt unfair with bare hands"). Numbers, timings and animations can all be tuned from your notes.
