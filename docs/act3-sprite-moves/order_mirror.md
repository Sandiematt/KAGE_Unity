# Mirror Guard · Bronze Shield

The first mini-boss of Act III (SAN-360), met alone on `act3.stretch1`, the first road, by a player who may own no weapon yet. He sends back what is thrown at him.

The keeper of the Outer Gate wears a rounded iron bowl with a swept neck skirt and a short flared riding coat. A single yellow stud at the temple. Black face, white eyes. The bronze hand mirror has a heavy dark lip and a pale polished face. The short sword hangs clear of the rim.

## Drill

Count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `mirror.pair` Both Ways | 76 | 20–25, 44–49 | 5, 11 | mid 5, mid 6 | The edge lifts over the shoulder, falls, then rises from the hip. Guard twice or interrupt the return. |
| `mirror.bash` Bronze Knock | 44 | 16–21 | 4 | mid 7, and shoves | The elbow draws back and the disc turns edge on. Step out or guard. |
| `mirror.low` Under Glass | 56 | 24–29 | 6 | low 7 | The hips sink behind the rim. Jump or block low. |
| `mirror.dash` Last Light | 64 | 28–33 | 7 | mid 9 | An ink-edged glint crosses the glass before the rush. Roll through or block and punish the stop. |
| `mirror.spin` Full Circle | 72 | 32–37 | 8 | mid 10 | His back turns and the blade disappears. Hit him early or wait out the one wide return. |
| `mirror.inside` Knock Twice | 64 | 16–21, 40–45 | 4, 10 | mid 4, mid 6 | Two quick rim checks. Block both and take the opening. |

Use the Pro Sword and Shield Pack throughout the drill. Splice the falling slash into slash (3), take attack (4) for the rim and slash (5) for the crouched cut. Blend the block into the dash and take the turn from slash (4). Both boots stop for each contact. Splice Knock Twice from Bronze Knock.

He climbs to follow Kage. The mirror can return an incoming kunai or loose object at the front while he carries it up. A heavy blow, a throw or a hit from behind leaves him open. He can be beaten with empty hands.

## The mirror

`OrderMirror.Intercept`, asked by `Projectile` before it looks for a body.

- It sends back **Kage's kunai** and **every thing of the arena** (`ArenaThings.SendBack`), when they come at him from the front, within 0.32 m of the middle of the disc, while he stands, walks, runs or holds his guard, and in the first 19 frames of Last Light, when he has it up.
- It does not while he cuts, recovers, reels or has his guard broken, and never what comes from behind (standing he always turns to Kage, so his back is open only in a blow). That is the answer to him for who likes to throw: throw when he has committed his sword.
- What comes back is his. Kage can guard it, dodge it or strike it back.
- Fists, blades and throws have nothing to do with it. A heavy blow and a blow from behind go through his guard. A heavy blow he has been shown over and over does not: from the second stage of the answer to one button on he takes it with both arms behind the rim (`AIInputSource.SpamStage`).

## Measured

On the finished sheets, against his skeleton in the game's own code. Reach leaves out the radius of the hit.

| Blow | Live | Reach (m) | Drawn (m) | Worst gap (m) | Height (m) | Drawings/s |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Both Ways, first | 20–25 | 1.44 | 1.48 | 0.09 | 1.32 | 48.2 |
| Both Ways, second | 44–49 | 1.47 | 1.49 | 0.06 | 1.28 | 48.2 |
| Bronze Knock | 16–21 | 0.87 | 0.93 | 0.07 | 1.15 | 47.7 |
| Under Glass | 24–29 | 1.44 | 1.45 | 0.01 | 0.38 | 47.1 |
| Last Light | 28–33 | 1.50 | 1.56 | 0.08 | 1.09 | 46.9 |
| Full Circle | 32–37 | 1.50 | 1.54 | 0.06 | 1.20 | 46.7 |
| Knock Twice | 16–21, 40–45 | 0.87 | 0.93 | 0.07 | 1.15 | 50.6 |

19 clips, 565 drawings, 21 MB in BC7 and 10 MB in ASTC. `WeaponTrickCheck` plays the knives against him (`-weapon mirror`).
