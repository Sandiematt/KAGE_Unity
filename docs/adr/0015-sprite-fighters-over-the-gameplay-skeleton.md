# ADR-0015: Sprite fighters drawn over the gameplay skeleton

- Status: Accepted (2026-12-22, SAN-168, SAN-169)
- Related: ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008

## Context

Kage and Act I's foes were drawn by part sets: polygon and SVG parts riding the 20-bone gameplay skeleton. The owner approved a new Kage in the combat Prototype, drawn from sheets rendered from 3D, and wants all of Act I except Raikon in that style.

A sheet has no bones. Hits, hurtboxes, pushing, parry contact, clashes, throws and the ragdoll all read the skeleton, and Raikon and Act II's own characters keep their part sets.

## Decision

A **sprite set** replaces only the drawing. The fighter still builds its rig. The rig is hidden, is posed as before, and still decides every hit. A bridge reads the fighter's state and its move's clock, and picks the picture.

- A sprite set is a runtime resource found by character id when the fighter is built. No scene lists them.
- A move's own frames time its clip: windup before the hit window, strike during it, recovery after. The picture never changes a move's timing.
- Where a drawn weapon ends short of its hit point, the picture may slide by at most 0.45 m during the strike. A larger gap is fixed in the move or the art.
- Kage is a sprite fighter only with a katana or bare hands. With any other weapon he is drawn by his part set, so his reach always matches the weapon on screen.
- Empty-handed, with the fists or a broken katana, he has a second set (SAN-189). It borrows the approved unarmed clips, sheets and all, and holds only what they lack. It takes over on the frame the sword breaks, and it is loaded before a stage only when that stage can leave him empty-handed.
- Equipped armour and hairstyle keep their stats and perks but do not show on the sprites.

Rejected:

- **Hit shapes read from the sheets.** Every combat system and test reads the skeleton, and a character would hit differently depending on how it is drawn.
- **Removing the old part sets.** They carry the skeleton and still draw menus, portraits and Kage's other weapons.

## Consequences

- Two things describe one blow, the pose and the picture, and they can disagree. Tests compare them for every move.
- A redesigned foe's moves are measured from its drawings, so its hit windows change. A foe may have its own move set instead of its weapon family's (ADR-0006). The shared families stay as they are, because Kage's other weapons and Act II's characters use them.
- Rage arts were built on the old rig. They are removed until they are redesigned (ADR-0004). Special + Down always throws a kunai.
- A character's sheets take tens of megabytes of graphics memory, so they load per stage.
