# Playing Act I: what is new and what to look at

For the owner, for the first playtest of the redrawn Act I (SAN-168). Pictures of everyone: [Screenshots/review/act1-sprites](../Screenshots/review/act1-sprites/README.md).

Nobody has played this version yet. It was checked with automatic fights and with pictures, not in Play mode. How hard it is and how it feels are for you to judge.

## Only you can check these

Automatic fights and pictures can't show them. Tick them off as you play.

- [ ] Do the blows feel fair and easy to read at full speed?
- [ ] Do hits have weight? The picture freezes for a moment on a hit, and slows down on the last one.
- [ ] Is the first wait before a stage short enough? The ink stroke covers it. It is longest for the first stage you open.
- [ ] Does the game stay smooth on road 4, with four foes at once?
- [ ] Pause in the middle of an attack, then go on. Retry a fight. Leave to the map and pick another stage. Does everyone still look right?
- [ ] After each of the four sub-bosses: does he sink onto his knee and talk?
- [ ] After a win: does Kage put his sword away and stand still? That is new.
- [ ] Can you follow Raikon's glowing tachi through the storm, even when he changes stance?

## Opening it

1. In Unity Hub open your normal project, `E:\PROJECTS\KAGE\kage_unity`. The new Act I is in `main` now.
2. Open it with Unity 6000.6.9f1.
3. Open the scene `Assets/Scenes/KageCampaign.unity` and press Play.
4. With dev mode on (the default) every stage is unlocked, so you can start anywhere. It is the same save as before, and it loads as before.

**Use a katana** (Mumei, Kagetsu, Shizuka, Shinsen or Mugen no Ha). With any other weapon Kage is still drawn the old way. That is intended for now.

## What changed for every fight

- **Kage** is the Prototype's Kage. His cuts leave ink strokes, and his hits and parries show ink. His damage, speed and move timing are the same as before.
- **The rage arts are gone.** Down + Special (S + I) always throws a kunai. A full Rage bar does nothing by itself; Rage still pays for the Special and the Iai Counter.
- **Every Act I foe** has a new look. The regular foes and sub-bosses also have new attacks. His blow should land where you see the weapon.
- **The four sub-bosses move as smoothly as Kage** in every animation, 45 drawings a second. On the "Prepare for battle" screen they stand and breathe.
- **The four sub-bosses have no special effects.** Dangerous ground shows a plain red mark, and their projectiles are plain discs. New effects come later.
- **Raikon's portraits** show his new design. The Armory still shows Kage in his gear. Armour and hairstyles still work, but don't show on the new Kage.
- **When Kage wins** he flicks his blade clean, slides it into the scabbard and stands still. It is an animation he already had. With empty hands he raises his fists once and lets them sink.
- **Act II's own fighters** have new drawings and new fights as well, all but Akari ([what changed](act2-character-design.md)). Act I's foes look new on Act II's roads too.

Two things you may notice on the roads. The **Shieldbearer** waits a lot: if you stand still, he can hold his shield up for ten seconds. He did that in the old game too, but he now attacks a waiting Kage less often. The **Chainthrower** likes his distance: walk at him and he steps back while he fights, sometimes as far as the wall. You should still be able to catch him.

Questions to keep in mind: does a hit ever feel unfair, because the weapon didn't touch you? Can you see each attack coming? Does any animation look stiff, or like the wrong action?

## Stage by stage

### Prologue: The Ruined Village
**Who:** the tutorial Hollow, then the Hollow Shade. They look the same; the first is slow and gentle.
**New:** it stands completely still before it cuts, with a glint just before the blow. Some blows have a second, late one.
**Look at:** are the guard, parry and dodge lessons still easy to learn?
**Weak spots:** its rising cut starts much like its still draw. Two of its low cuts share a picture. In high kicks the cape hides part of the blade.

### Road 1: The Outer Districts
**Who:** Footmen, Runners, one Shade.
**New:** the Footman has three cuts, a thrust, a boot and a guard. The Runner fights with two daggers in quick bursts and slips away.
**Look at:** the Runner's speed. Is he quick but still readable?
**Weak spots:** the Footman's plain cut is still his most common attack, though he now thrusts nearly as often. The Runner kicks only now and then, to push you off.

### Kuroe, the Ink Censor
**New:** she keeps you at the length of her brush. First half: single strokes with pauses. Second half: longer strings, and ink on the floor that bursts a moment later.
**Look at:** the wet ink on the floor. Is the plain red mark clear enough? Does she feel different from every sword fighter?
**Weak spots:** in her deepest lunges the robe looks a little like a box. Her big spin comes out rarely.
**Swapped:** Margin Stroke is a spear stab from another pack, because the planned slash wasn't a straight thrust.

### Road 2: Checkpoint Row
**Who:** Footmen, Runners, and the first Chainthrowers.
**New:** the Chainthrower throws a sickle on a chain, at chest height or low to catch your feet and drag you in. Close up he hooks and kicks.
**Look at:** can you judge how far the chain reaches? Walk straight at him: can you catch him, or does he spoil the fun by backing away?
**Weak spots:** he keeps stepping back to the length of his throw, though less than he first did. If you hit him in the middle of a throw, the sickle is back in his hand at once. The wheel he swings before a throw has only three to five drawings, so it may look jumpy.

### Garan, the Stormbroken
**New:** two fights in one. In the first half he uses only his hands and feet, and the cleaver stays on his back. At half health he takes it off his back, roars, and keeps it. From then on every attack is a cut, or a fist into the ground that knocks you off your feet. He leaps at you from a distance and lands behind the blade, and he spins twice with it, high and then low.
**Look at:** the weight of his blows: each one now hurts less than it did in the old game, so does he still feel heavy? And the hold where he lifts you over his head (first half only). Can you see the ground light up before it breaks, and jump it? Is there time to hit him after the leap and after the big slam? If you press only the sword button he starts to guard the next string and strikes back. Mix your attacks and he never does.
**Weak spots:** in that hold Kage is drawn in front of Garan's hands. The single wide swing, the double swing and the spin start alike, so you learn only after the first whether a second is coming. His back step shows his guard.
**Swapped:** the overhead, the low cut and the second blow of Hammer Drop use clips that weren't on your list. The stomp's leg lift was added by hand.

### Road 3: The Burned Registry
**Who:** Shieldbearers and Flickers join the others, up to four in a wave.
**New:** the Shieldbearer keeps his shield in front, pokes with the spear and bashes. Get behind him: a hit from there now stops his bash. The Flicker stands still, then cuts two or three times fast, then leaves an opening.
**Look at:** this road is harder than in the old game, mostly because of the Shieldbearer, who now hits lighter than he first did. Is it still too much?
**Weak spots:** a light hit from the front can bounce off the Shieldbearer while he staggers, though his shield is drawn down.

### Hisame, the Rain Courier
**New:** two iron fans that open and fold. The far fan comes high, the near one low or at the middle. She steps away once, then has to strike or stand still. In the second half she slides past you and attacks from behind.
**Look at:** can you catch her after a hop? Is she hard to pin down without being annoying? She is meant to be clearly harder than Garan. Is she too hard?
**Weak spots:** in a few fast drawings a fan or the hood covers her eye. In the high knee a little thigh shows over the jacket.
**Swapped:** nothing. Her jump over you and her smoke bomb had no planned clip, so those were chosen for her.

### Road 4: The Ruined Military Archive
**Who:** everyone, with two Ironclads and the Hollow Husk.
**New:** the Ironclad rams, kicks, swings and spins his hammer, and guards. The Husk punches, hooks, scoops low and smashes with both fists.
**Look at:** this is the hardest road. Do the Ironclad's heavy blows leave you enough time? Can you still see the black-clad soldiers clearly in this dark hall?
**Weak spots:** as the Ironclad gets up, the hammer crosses his face. His rising blow is one-handed. A standing guard stops all his ordinary blows. In most of the Husk's blows the fist is drawn fully out a few frames before it hurts, and with its arms up the shoulder plate looks like a round disc.

### Shiden, the Last Lieutenant
**New:** his look (laced plates, a horned helmet, a long cross-bladed spear) and all his moves.

- **All the time:** he stands where only the spear reaches. Run at him and he crouches behind the point. Stop, or you run onto it. Get past the point and the shaft hits you, or his boot throws you back out.
- **First half:** one attack at a time. He goes on only when a blow has landed. Sometimes he steps back to pull you in, then thrusts twice as far.
- **From a distance:** he sinks, leaps, and smashes the whole spear flat on the ground. In the second half he also vaults over his own spear and comes down thrusting. Close up he may sweep right round twice, first at your chest and then at your ankles.
- **Second half:** he no longer steps back. His attacks run together, go high and low, and don't stop at your guard. He also calls lightning. Hit him and he may raise the spear upright: that is his counter-guard. Hit it from the front and he strikes back hard. Wait until the spear comes down.

**Look at:**
- He should be the hardest of the four, and still fair.
- Can you see the crouch in time when you run at him?
- Can you see the upright spear in time in the second half?
- Do his long strings ever give you a turn?
- The leap: can you see him sink in time? Does running under him, or hitting him while the spear lies on the ground, feel like the right answer?
- Pressing only the sword button should no longer work.

**Weak spots:** three of his attacks use the same thrust picture. Only the ground they cover differs. When you stand close, his lightning wave appears behind you and flies off. It can't hurt you there. His back turns to you in the low sweep.
**Swapped:** his guard is an axe guard, because the planned one was a crouch and looked like his brace.

### Raikon, The Gate Bridge
**New:** Raikon and his lightning tachi are drawn from sprites at 45 drawings a second. His moves, timing and reach stay the same.
**Look at:** does the lightning follow his blade through a cut? Does his portrait match the fighter you meet on the bridge? Without a rage art he takes longer to beat if you used to save a full bar for him.

## Later, in Act II

Akari's Petal Rain could only be stopped with a rage art. Now nothing you press ends it: move, guard and dodge until it is over. Breaking her lotus hold still costs a full Rage bar.

## Kage with empty hands

No campaign fight can show this today, because nothing breaks his sword there. To see it, open `Assets/Scenes/KageArena.unity`, press Play, and use:

| Key | Does |
| --- | --- |
| F7 | breaks his sword, or gives it back |
| F8 | next weapon; keep pressing until the fists |
| F10 | the test road and back (Shift + F10: the next road; Ctrl + F10: the arena with ledges and a climb) |
| F5 | in the duel: the next foe |

F7 and F8 also work on these test roads, not in the campaign.

**Weak spots:** his kicks and the sweep are drawn a little further than they hit. Lying on his front, his scabbard sticks up. At the top of the grapple his hands are away from the man he carries.

## How hard it is

Six kinds of scripted player, from someone who presses one button to someone who guards well, fought every fight in this version and in the old game. The numbers below say **how many full health bars Kage loses before the fight is over**. Below 1, he usually wins. They show what is harder than what, not how often you will win: a person moves and learns, a script doesn't.

| | Old game | Now |
| --- | --- | --- |
| Kuroe | 0.2 | 0.5 |
| Garan | 1.3 | 0.8 |
| Hisame | 0.6 | 1.0 |
| Shiden | 0.3 | 1.0 |
| Raikon | 3.3 | 4.6 |
| Road 1 | 3.8 | 2.9 |
| Road 2 | 4.1 | 3.9 |
| Road 3 | 2.8 | 4.1 |
| Road 4 | 4.7 | 5.7 |

This is with the gear Kage has by then. A road counts every wave on it, so no script finishes one on a single health bar, in the old game or now.

- **Sub-bosses** now get harder in their order in the story. In the old game Garan was by far the hardest of the four and Shiden one of the easiest. Hisame and Shiden are close with the gear you have by then; with your starting gear Shiden is much the harder one.
- **Raikon's fight** is unchanged and still the hardest by far. He takes more out of you only because the rage art is gone, and only if you used to save a full bar for it.
- **Roads** get harder one after the other. Roads 2 and 3 are close. Part of the rise on roads 3 and 4 is the missing rage art, which did a quarter to a third of Kage's damage there.
- **Single foes, with your starting gear:** the Shieldbearer takes about twice as much health as in the old game. The Ironclad and the Husk take a little less, the Footman, the Runner, the Flicker and the Chainthrower clearly less.
- **One button:** pressing only the sword button still beats most road foes. Garan, Hisame and the Ironclad notice it and answer, but it can still beat them. Is that all right?

## Telling us what to swap

Say who, and what he was doing ("Garan, the hold", "Shieldbearer, bash"). An animation can be exchanged for another from the same packs. The picture sheets carry the name of every animation, if you want to be exact.
