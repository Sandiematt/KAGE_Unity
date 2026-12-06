# Act II character presentation

All four Act II sub-bosses have black faces with white eyes. The head outline carries the anatomy, with a little charcoal shading on the cheeks and chin. Garments carry the court colours. Sleeves and trousers overlap in the same cloth colour at each joint so the limbs read continuously as they bend.

| Character | Visual direction | Body scale relative to Kage |
| --- | --- | --- |
| Tsugumi | A long hooked nose and round eye beneath a vial-hung travelling hat. The ivory mantle curves over the shoulder like a folded wing. | 1.26 |
| Sayo | An upturned nose, high cheek, narrow chin and rising almond eye beneath a silver forelock. A short riding coat opens over the forward leg. | 1.29 |
| Utsushi | Full cheeks and crescent eyes on the smiling front face, with a lean second profile looking backward. A bell sleeve and rounded theatre train echo the front face. | 1.32 |
| Kasane | Heavy brow, low eye slit, blunt nose and a projecting underbite. Domed shoulder armour and a sweeping mantle frame the pale ledger stole. | 1.36 |
| Akari | Existing painted Crimson Blossom war-fan design, stronger far-side readability and the largest silhouette | 1.40 |

The sub-boss part sets use the project's native Unity mesh drawing and soft-cloth system. Costume contours, folds and trim share their garment meshes.

Body scale is set on the character definition, following Act I's implementation. The fighter root scales its posed bones and weapons. Both sub-boss ladders and Akari also scale their world-space hurt circles and melee contact radii. Kasane's sickle contact starts at its pommel ring for close cuts after Ledger Step. The loose chain and weight keep their drawn world-space width.

The boss bar uses Cinzel for the name and 18-unit Barlow for the phase and title. Akari's encounter also uses the phased boss bar. The regular fighter panel, used by non-boss foes, pairs a 21-unit Cinzel name with a 17-unit Barlow title. Both layouts measure their supporting text at its displayed spacing.

Utsushi fights with the Echo Crescents in the third sub-boss encounter, after The Two-Ended Bridge. Akari is the act boss and appears beside the playable sub-bosses for scale.

## Review

Run the explicit `Kage.Tests.ActTwoCharacterReviewRender` EditMode fixture by its fully qualified name. It writes to `Screenshots/act2-redesign`, or `KAGE_REVIEW_DIR` when supplied.

- `act1-reference.png` and `act2-lineup.png` show the live rigs at the same camera scale, with Kage at the left.
- `act2-sub-boss-faces.png` and `act2-sub-bosses.png` show portraits and full figures in ladder order, from Tsugumi through Sayo and Utsushi to Kasane.
- `act2-attacks.png` samples each fighter on its first active strike frame. Sayo uses Overhead, Kasane uses Overhead Hook and Akari uses Petal Waltz.
- `kasane-hud.png` and `akari-hud.png` show both encounters' phased boss bars at 1920 × 1080.
