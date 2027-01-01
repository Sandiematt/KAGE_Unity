# Yamaneko, wildcat claws

Three claws side by side for a glove, one stroke for a boot, along the way the drawing really went. Each claw is violet-black at the rim (`#160A22`), violet in the body (`#9A3CF0`) and hot along one thin line (`#F4E8FF`), so it reads on Act III's pale yellow sky and in the dark. `YamanekoFx` says when, `YamanekoFx.Drawing` paints.

**Nothing here has frame numbers of its own.** A stroke belongs to the hit window he is in: it begins three frames before the window opens, swells to the contact, stands while the blow is live (and through the hit-stop), and is gone four frames after. Which hand draws it is read from the window's hit points. Between two pictures it swings round his shoulders and not straight across, it is 1.55 m long at most, and it ends where it comes within 0.3 m of his eyes, so no blow hides his face. A blow that is `heavy` draws 1.22 times as wide, one that launches or knocks down 1.4 times. Change the move table and the picture follows.

| Cue | Picture |
| --- | --- |
| Any claw blow | Three claws on the way of the glove's points (`Weapon` right, `OffWeapon` left), widest at the points |
| Both gloves | Six claws; a blow that knocks down adds one spark where they cross |
| Any kick | One broad stroke behind the boot |
| Fast moves (`FxKind.AfterImage`) and a dash | Two violet after-images, five frames apart at most, gone in eight. A dash scrapes the deck with three claws |
| **The rave** | The eyes on both gauntlets are alight for as long as he has a strike left in the air, and shrink with each. They flare as they open |
| Hit, claws | One set of three cuts through the middle of the foe (not where the points first touched him), 0.9 for a quick blow, 1.12 for a heavy one. A launcher or an ender: four long ones, or two sets crossed for both gloves |
| Hit, boot | One wedge the way it went and a short bar across it |
| Gut Hooks | Three lines that close on the hand that pulls (trait `pull`) |
| Wall Hurl | A flat ring on the wall and five cracks out of it (trait `wall`) |
| The leap | A scuff on the deck (trait `leap`) |
| Guard, guarded, parry | The edge along both bracers; a deflection with three claws curling back; an X of claws with a slit of light |

`GameFeel.reduceFlash` halves the hot lines and the light of the after-images. Everything detached ends within eight real frames. Sounds are as they were; new moves take the light or the heavy claw sound of their weight.
