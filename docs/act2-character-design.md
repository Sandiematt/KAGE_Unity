# Act II character presentation

The December 2026 visual pass uses Act I's smooth contours, readable silhouettes and overlapping garments as its quality reference. Act II keeps its own memory-courier, intelligence-operative and ledger-warden identities. The request concerned blocky character construction, not blocking or parrying in combat.

| Character | Visual direction | Body scale relative to Kage |
| --- | --- | --- |
| Tsugumi | Pale travelling coat, sweeping back and front hems, violet sash, dark bob, lacquer hat and two memory vials | 1.26 |
| Sayo | Tapered indigo coat, long split tails, sculpted cowl, silver trim and a clear veil silhouette | 1.29 |
| Kasane | Broad ivory mantle, aubergine robe, curved shoulder cover and a single flowing ledger stole | 1.36 |
| Akari | Existing painted Crimson Blossom war-fan design, stronger far-side readability and the largest silhouette | 1.40 |

The three sub-boss part sets use the project's native Unity mesh drawing and soft-cloth system. Costume contours, folds and trim share their garment meshes. Their original skeleton pivots, weapon attachments and animation inputs remain intact. Akari retains the source painting, fan construction and animation work already present in the workspace.

Body scale is set on the character definition, following Act I's implementation. The fighter root scales its posed bones and weapons. Both sub-boss ladders and Akari also scale their world-space hurt circles and melee contact radii. Kasane's sickle contact starts at its pommel ring for close cuts after Ledger Step. The loose chain and weight keep their drawn world-space width.

The boss bar uses Cinzel for the name and 18-unit Barlow for the phase and title. Akari's encounter also uses the phased boss bar. The regular fighter panel, used by non-boss foes, pairs a 21-unit Cinzel name with a 17-unit Barlow title. Both layouts measure their supporting text at its displayed spacing.

Utsushi exists in the imported content tables but has no character part set or playable stage in the current Unity roster. This pass covers the three implemented Act II sub-bosses and Akari.

## Review

Run the explicit `Kage.Tests.ActTwoCharacterReviewRender` EditMode fixture by its fully qualified name. It writes to `Screenshots/act2-redesign`, or `KAGE_REVIEW_DIR` when supplied.

- `act1-reference.png` and `act2-lineup.png` show the live rigs at the same camera scale, with Kage at the left.
- `act2-attacks.png` samples each fighter on its first active strike frame. Sayo uses Overhead, Kasane uses Overhead Hook and Akari uses Petal Waltz.
- `kasane-hud.png` and `akari-hud.png` show both encounters' phased boss bars at 1920 × 1080.
