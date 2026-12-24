# ADR-0015: Sprite fighters drawn over the gameplay skeleton

- Status: Accepted (2026-12-22, SAN-168, SAN-169). Amended 2026-12-24 (SAN-198): Raikon is a sprite fighter too.
- Related: ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008

## Context

Kage and Act I's foes were drawn by part sets: polygon and SVG parts riding the 20-bone gameplay skeleton. The owner approved a new Kage in the combat Prototype, drawn from sheets rendered from 3D, and wanted all of Act I except Raikon in that style. Since 2026-12-24 he wants Raikon in it as well.

A sheet has no bones. Hits, hurtboxes, pushing, parry contact, clashes, throws and the ragdoll all read the skeleton, and young Kage, young Rem and Act II's own characters keep their part sets.

## Decision

A **sprite set** replaces only the drawing. The fighter still builds its rig. The rig is hidden, is posed as before, and still decides every hit. A bridge reads the fighter's state and its move's clock, and picks the picture.

- A sprite set is a runtime resource found by character id when the fighter is built. No scene lists them.
- A move's own frames time its clip: windup before the hit window, strike during it, recovery after. The picture never changes a move's timing.
- Where a drawn weapon ends short of its hit point, the picture may slide by at most 0.45 m during the strike. A larger gap is fixed in the move or the art.
- Kage has a sprite set for each kind of weapon (SAN-197): one for his plain katanas, one each for Kagetsu and Shizuka, whose blade and scabbard are of their own design (2026-12-24), and one for each other weapon he can equip. No drawing shows a weapon he does not hold, so his reach always matches the weapon on screen. A weapon with no set, such as a foe's, leaves him to his part set. A stage loads only the set of the weapon he has equipped, and a weapon's set borrows the clips that show no weapon from his katana's.
- Empty-handed, with the fists or a broken weapon, he has a second set (SAN-189). It borrows the approved unarmed clips, sheets and all, and holds only what they lack. It takes over on the frame the weapon breaks, and it is loaded before a stage only when that stage can leave him empty-handed.
- A sub-boss is drawn 45 times a second as the game plays him (2026-12-23), and so are Kage and every foe of the roads (2026-12-24; the roads' blows were stepped before). A move stretches its clip, so his drawings are spread by the time each exposure is on show and not evenly (`SpriteClip.starts`).
- A boss phase may put him in another stance (`PhaseDef.stance`): the same set shows its stance clips in place of the plain ones. Garan draws his cleaver so.
- Raikon is drawn from a set of his own (2026-12-24, SAN-198, the owner's decision). He was the last fighter of Act I drawn as a jointed cut-out, and the finale looked like another game. Only the drawing changes: his health, moves, frames, hit windows, reach, phases and AI stay, so a blow drawn too far from its hit point is fixed in the art, never in the move. His last two phases use the stance `storm`, from the first frame of Ascension.
- An upgrade of a move in a later phase (an id that ends in `.storm`) shows the plain move's clip unless it has one of its own.
- The clips draw the sword in his hand, in the scabbard or gone. Nothing of the hidden rig is shown or hidden for it. A move that takes him out of sight hides his drawing and his shadow, and whatever ends the move brings them back.
- Equipped armour and hairstyle keep their stats and perks but do not show on the sprites.

- Kage's falls go the way the skeleton does, over backwards, and his drawn hips follow the body's arc (2026-12-24). A picture stands on its lowest part, so in the air it is placed by its hips instead.

Rejected:

- **Hit shapes read from the sheets.** Every combat system and test reads the skeleton, and a character would hit differently depending on how it is drawn.
- **An overlay for a blade of another design.** His fist, his body and his scarf cover parts of the sword in most drawings, and the sheets have no depth to hide it by. One set at a time is in memory, so a set for each blade costs disk and not memory.
- **Removing the old part sets.** They carry the skeleton and still draw menus and portraits. Raikon keeps only the skeleton.

## Consequences

- Two things describe one blow, the pose and the picture, and they can disagree. Tests compare them for every move.
- A redesigned foe's moves are measured from its drawings, so its hit windows change. A foe may have its own move set instead of its weapon family's (ADR-0006). The shared families were first left as they were, because Kage's other weapons and Act II's characters use them. Amended 2026-12-23: Kage's weapons are those families, so the twin, spear, cleaver and tachi families are now measured from Kage's drawings too. Raikon, Tsugumi, Utsushi, the Hollow Ward and the Hollow Mimic take the new timing with them.
- Rage arts were built on the old rig. They are removed until they are redesigned (ADR-0004). Special + Down always throws a kunai.
- A character's sheets take tens of megabytes of graphics memory, so they load per stage. Raikon's come in with the Gate Bridge.
- Raikon's part set builds only the gameplay skeleton (SAN-209). His HUD medal frames the eyes in Idle. The boss bar, campaign map and dialogue share his rendered card.
