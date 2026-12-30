# ADR-0015: Sprite fighters drawn over the gameplay skeleton

- Status: Accepted (2026-12-22, SAN-168, SAN-169). Amended 2026-12-24 (SAN-198): Raikon is a sprite fighter too. Amended 2026-12-25 (SAN-214): so are Act II's four sub-bosses, the Hollow Ward and the Hollow Mimic ([below](#amendment-2026-12-25-act-iis-own-fighters)). Amended 2026-12-25 (SAN-261): Kage's armour, hair and helmets show on his sprites ([ADR-0016](0016-gear-on-the-sprite-kage.md)). Amended 2026-12-30: Akari is a sprite fighter too ([below](#amendment-2026-12-30-akari)).
- Related: ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008, ADR-0012, ADR-0016

## Context

Kage and Act I's foes were drawn by part sets: polygon and SVG parts riding the 20-bone gameplay skeleton. The owner approved a new Kage in the combat Prototype, drawn from sheets rendered from 3D, and wanted all of Act I except Raikon in that style. Since 2026-12-24 he wants Raikon in it as well.

A sheet has no bones. Hits, hurtboxes, pushing, parry contact, clashes, throws and the ragdoll all read the skeleton, and young Kage, young Rem and Act II's own characters keep their part sets. (Since 2026-12-25 only young Kage, young Rem and Akari do.)

## Decision

A **sprite set** replaces only the drawing. The fighter still builds its rig: the bones, and since 2026-12-29 not the parts on them, unless its part set has to draw it after all (`FighterRig.PartsDeferred`). The rig is hidden, is posed as before, and still decides every hit. A bridge reads the fighter's state and its move's clock, and picks the picture.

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
- Equipped armour and hairstyle keep their stats and perks but do not show on the sprites. (Until 2026-12-25. They do now: [below](#amendment-2026-12-25-kages-gear).)

- Kage's falls go the way the skeleton does, over backwards, and his drawn hips follow the body's arc (2026-12-24). A picture stands on its lowest part, so in the air it is placed by its hips instead.

- Standing still, the picture is bent in the shader at the screen's own rate (2026-12-29). Kage holds one drawing and breathes, and Raikon drifts through his with pictures made in between. The points of a drawing stay where the sheet has them, so what is seen may lie up to three pixels of the sheet from them ([README](../../Tools/kage_combat/README.md#standing-still)).

Rejected:

- **Hit shapes read from the sheets.** Every combat system and test reads the skeleton, and a character would hit differently depending on how it is drawn.
- **An overlay for a blade of another design.** His fist, his body and his scarf cover parts of the sword in most drawings, and the sheets have no depth to hide it by. One set at a time is in memory, so a set for each blade costs disk and not memory.
- **Removing the old part sets.** They carry the skeleton and still draw menus and portraits. Raikon keeps only the skeleton.

## Consequences

- Two things describe one blow, the pose and the picture, and they can disagree. Tests compare them for every move.
- A redesigned foe's moves are measured from its drawings, so its hit windows change. A foe may have its own move set instead of its weapon family's (ADR-0006). The shared families were first left as they were, because Kage's other weapons and Act II's characters use them. Amended 2026-12-23: Kage's weapons are those families, so the twin, spear, cleaver and tachi families are now measured from Kage's drawings too. Raikon, Tsugumi, Utsushi, the Hollow Ward and the Hollow Mimic take the new timing with them.
- Rage arts were built on the old rig. They are removed until they are redesigned (ADR-0004). Special + Down always throws a kunai. (Amended 2026-12-29: each of the eight weapons above common has a new one, on a button of its own: [weapon-styles.md](../weapon-styles.md#the-rage-arts).)
- A character's sheets take tens of megabytes of graphics memory, so they load per stage. Raikon's come in with the Gate Bridge.
- Raikon's part set builds only the gameplay skeleton (SAN-209). His HUD medal frames the eyes in Idle. The boss bar, campaign map and dialogue share his rendered card.

## Amendment, 2026-12-25: Act II's own fighters

SAN-214. Tsugumi, Sayo, Utsushi, Kasane, the Hollow Ward and the Hollow Mimic are drawn from sprite sets of their own. Beside Act I's drawings their cut-outs looked like another game, as Raikon's had.

**They get new fights as well, not only new drawings.** Raikon kept every frame of his and the art was fitted to them. These six had the ordinary moves of Kage's weapon families, with a few abilities on top. Drawn faithfully, they would have been Kage with another weapon. So the fight was written first, in a move sheet (`docs/act2-sprite-moves/<game id>.md`), and drawn after it.

| Who | What changed |
| --- | --- |
| Tsugumi, Sayo, Utsushi, Kasane | A set, a move set of their own, a second stance, an ultimate, a phase change that is a move, effects that hang on the drawing. Health, phase thresholds and the numbers of `ActTwoSubBossLadder` are as they were |
| Hollow Ward, Hollow Mimic | A set, a move set of their own, effects of their own. One stance, no phases, no ability |
| Hollow Shade, Hollow Flicker, Hollow Husk | They keep their Act I sets and moves. On Act II's roads alone they have new plans, effects and three more moves (ADR-0012) |
| Akari, young Kage, young Rem | Nothing. They keep their part sets |
| Act I, Raikon and Kage | Nothing |

Decided with it:

- **The two phases of a sub-boss share no attack clip.** Each stance has clips of its own for everything between the blows too (`Idle@sender`, `Idle@second`, `Idle@borrowed`, `Idle@balanced`), and an attack begins and ends in the stance of its phase. A clip shared between them would jump at one end in one of the two. Utsushi's ultimate is the exception: its three techniques are first-phase clips, and it is out of sight between any two of them.
- **A second stance may stand another way than Kage.** Everybody's hips, chest and head are held to his numbers (`stance.py`). Utsushi's second stance turns its back to the camera because the body is worn back to front, so its four stance clips have a line of their own in its character file. The plain ones are still held to Kage's.
- **Close-range attacks for the four sub-bosses.** On 2026-12-24 the owner wanted Act II left alone, and close-range attacks were made for Act I only. The brief of 2026-12-25 asks for at least two answers in each phase to a Kage who stands chest to chest, and replaces that order for these four. The rest of what Act I got that day (patience, pressing on, the turn on the road) still stopped at Act II until the owner's order of 2026-12-29, which brought it there too.
- **The weapon families are Kage's.** The six keep their family for the weapon, the grip and the weapon numbers, and no longer take a move or its timing from it. That ends what the note of 2026-12-23 below "Consequences" says of Tsugumi, Utsushi, the Ward and the Mimic. Akari still fights with the twin family.
- **The scene is the scene.** The owner's rule of 2026-12-25 for the effects of these fighters: nothing dresses, covers or darkens a stage while an attack is prepared, and what is large appears only as a blow lands ([act2-subbosses-vfx.md](../act2-subbosses-vfx.md#rules-they-share)).
- **A set that is not built, or that a stage did not read, falls back to the part set**, and the log says so once for each character. Only Raikon has nothing to fall back to.

Who stays on part sets, and why:

- **Akari**: the owner left her out of this work. Her fight is a design of its own with three phases, masks and painted war fans (`docs/akari-three-phase-design.md`), and everything she shares with the six stayed untouched for her sake: `ActTwoReader`, `FoeStyle` and the shared AI.
- **Young Kage and young Rem**: they meet in one bout, the spar between the acts, and no brief has asked for them.

What follows from it:

- The six keep their part sets under the drawing. They still carry the skeleton, stand in for a missing set, and draw the portrait on the campaign map's card. The HUD medal is the exception: for these six it shows the drawing (`SpriteRoster.IsActTwos`), while Act I's medals show the part sets as before.
- Whatever read the visible rig of the six reads the drawing now: the shared blade effects of Act II (`Vfx.SeenBlade`), the trail of a second blade (`SpriteBridge.OffWeapon`), the ash a Hollow turns to, and its shadow, which goes with it.
- The sets take 184 to 827 MB as BC7, and the heaviest stage of Act II 1418 MB with the largest set of Kage's (figures in the [README](../../Tools/kage_combat/README.md#a-foes-drawings)). The limit set for this work was 1526 MB for one stage.
- `played.json` and the `<game id>_reach.json` files can be written without the test runner, and so can the set assets ([README](../../Tools/kage_combat/README.md#a-foes-drawings)).
- The project's tests ran on this for the first time on 2026-12-29. `FoeMoveSetTests` holds every blow to its drawing and counts how often each move comes up. Nobody has played these fights yet, so what they feel like is not known. The commands are in [act2-character-design.md](../act2-character-design.md#what-was-tested).

Rejected:

- **Drawing the old moves.** It would have cost the same work and left four sub-bosses who fight like Kage's spare weapons.
- **One set of clips for both phases, played faster in the second.** That is what the phases were before: the same fight with other numbers.

## Amendment, 2026-12-30: Akari

The owner approved her design as a sprite and ordered a new fight for it. She was the last boss drawn as a cut-out. [Her move and effect sheet](../act2-sprite-moves/akari.md) is the contract.

- **A new kit, not her old one drawn.** She fights with ten iron rings and her hands and feet, in three phases, and Tenfold Judgment is a one-time move inside the third. (A first kit with her war fans was drawn that night and dropped the next morning.)
- **Her sheets are drawn in the paints of phase I**, and II and III are repainted by the game: the shader looks each colour up in a small table (`AkariPaint`, `Kage/Repaint`), fitted to the approved drawing of each phase. A repainted drawing is 1.8 of 255 off the rendered one in II and 4.5 in III, and a shift can turn her colour while it plays. III has drawings of its own all the same, because her wrists are bare there and she wears the mask.
- **A stance may be drawn over another** (`SpriteClips.Under`): what has no drawing in `demon` is taken from `crimson`. An attack has no stance: a move of II that III fights with too is a move of its own, with `.demon` after its name, on the same frames.
- **`WalkBack`** is a loop any set may have: what a fighter shows when it steps away from the other. A set without it plays `Walk` backward, as before.
- What is said above of Akari and part sets no longer holds. Her part set stays for its skeleton and stands in for a missing set, as with the other six.

## Amendment, 2026-12-25: Kage's gear

SAN-261. The armour, the hair and the helmet he has equipped show on his sprites. [ADR-0016](0016-gear-on-the-sprite-kage.md) has the decision and its reasons.

- His sheets are drawn again without hair, each drawing in its old place. A depth sheet and the pose of his joints lie beside them.
- The game puts his gear on the drawing on show and lays the drawing over it by depth. No set is added for an armour.
- What this ADR decided about the drawing stays: the skeleton decides every hit, a move's frames time its clip, and one set of his is in memory for the weapon he holds.
- Raiko no Tachi's set and the Vanguard Yari's keep their hair painted in and take no armour.
- The trophy armours have no gear, so they still don't show.
- The menus and portraits that show Kage draw him from his sprites as well: the Armory, the profile, the HUD medal and the dialogue box. His part set no longer draws any of them.
