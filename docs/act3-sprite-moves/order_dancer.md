# Vow Dancer · Silent Step

A mini-boss of Act III (SAN-362), met on `act3.stretch5` and `act3.stretch7`. A barefoot fighter of the belfry who laid down every weapon with the vow, and the only foe of the roads who fights with the legs alone.

Black hair drawn back under a band of bone linen into one long braid, tied in three places, with an empty bell for a weight. A black vest, long loose sleeves of bone linen tied at the wrist, trousers as wide as two bells caught up over the ankles, bare feet, and three open bells without clappers at each ankle. The one yellow mark is the tie at the root of the braid. Black face, white eyes. No blade and no armour.

## Reading it

The stance never stands still. The weight goes back over the rear foot and comes forward again, once in two seconds, and the arms change over with it. Every blow comes out of that sway, so the sway itself says nothing. **What tells the kick is the hand that goes to the boards.** An ink ring closes round it, and it knocks, at a pitch of its own for each kick.

| Where the hand goes | What comes | Answer |
| --- | --- | --- |
| One hand down behind a small, turned body | the near foot at the head | duck, or guard |
| Both hands down in front, the near leg stretched out behind | the sweep | jump, or guard low |
| The back turned, a long bridge down onto the far hand, slow, the lowest knock | the heel over the back | guard or parry it, then strike: there is time for anything |
| Hands over one after the other, out of two running steps | the cartwheel over to Kage's other side, and a kick from there | hit the body on its way over, or turn and duck |
| Leaning back under Kage's own blow, one hand behind | the heel that answers it | stop striking high: a low blow catches it |
| No hand at all, the knee comes up | one of the two quick ones | guard; both are short |

## Drill

Count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Exposure | Level and damage | What it is |
| --- | ---: | --- | --- | --- | --- |
| `dancer.snap` First Step | 46 | 15–19 | 5 | mid 4 | The quick answer to somebody close. The toes, straight ahead. |
| `dancer.push` Send Back | 62 | 20–25 | 6 | mid 4, shoves | The way out when crowded, or held down with one button (`PushAway`). Light blows don't stop it before it lands. It is never an opener. |
| `dancer.high` Bell Height | 74 | 28–33 | 6 | high 9 | A hammer kick off one hand. Passes over a crouch. |
| `dancer.sweep` Low Rope | 66 | 25–30 | 7 | low 6 | Along the boards with everything behind it. |
| `dancer.heel` Stilled Clapper | 110 | 36–41 | 8 | mid 12, floors | The heavy one. See below. |
| `dancer.cross` Over the Rope | 128 | 80–85 | 20 | high 8 | Over Kage on both hands from 20 to 48. Nothing protects the body on the way. It needs 1.1 m of floor behind Kage: at a wall it is Bell Height. |
| `dancer.slip` Under the Bell | 78 | 26–31 | 6 | mid 6 | The dodge. Out of reach from 3 to 19. |
| `dancer.inside` First Step, Low Rope | 88 | 16–20, 47–52 | 5, 17 | mid 3, low 4 | The close-range string: stand up for the first, crouch for the second. |

### The heel leaves it open

Stilled Clapper is all or nothing. Guarded, missed or landed, the dancer is down on one hand from 50 to 84 and stands again at 110: 69 frames after the last live one, and the bells knock on the boards as it goes down. Parried, it reels for at least 58 frames before anything else is counted (`HitWindow.parriedStun`).

### Close up

The act's sub-bosses were beaten with one button because their long tells were cut off. The dancer has three answers that are not long:

- **First Step** lands on frame 15, the shortest tell the rules allow, and the close-range string begins with it.
- **Under the Bell** is a reaction. When Kage is in a high or level blow that will land within the time the dodge lasts, and it has been seen for nine frames, one time in two the dancer goes under it. After three blows in a row it comes out of the reel by itself. It rests five seconds, and a low blow is never dodged.
- **Send Back** is the shared way out of the mini-bosses.

It climbs after Kage (`LedgeWay.Climbs`).

## Takes

All kicks are takes of `Combat Library/Capoeira`, spliced and re-aimed.

| Clip | Takes |
| --- | --- |
| Idle | capoeira, frames 50 to 63: the weight over the rear foot and back |
| First Step, Send Back | pontera; bencao |
| Bell Height | martelo do chau sem mao, the hand brought down to the deck |
| Low Rope | chapaeu de couro, the first half |
| Stilled Clapper | meia lua de compasso |
| Over the Rope | ginga sideways to au, then chapa giratoria 2 |
| Under the Bell | capoeira (3), the lean back and the kick out of it |
| BackStep | macaco side, over both hands |
| Crouch | esquiva 4 |
| Climb, over the edge, drop through | Kage's (`kage_climb.py`), ending in the ginga |
| Walk, Run, Jump, Roll, falls, guard | the shared ones, with the arms of the ginga |

`plants` in the clips holds the ball of the standing foot on one spot of the boards while the hips go over it (`order_dancer_parts.py`). So no move has `Travel`. Only the cartwheel is carried: `OrderDancerMoves.GoesOver` moves the body .913 m with the two steps and the rest of the way while the hands bear it. Upside down, on frame 40, the game turns the fighter round and the drawing turns by half a turn between the same two pictures. The far foot comes down 1.1 m short of where the fighter ends, and the hips follow over it, so the path of the game has to stay the one the drawing was made for.

## Measured

On the finished sheets, against the skeleton's own sums at every live frame, with the game's choice of the drawing on show. Metres ahead of the feet; reach leaves out the radius of the hit.

| Blow | Live | Reach | Drawn | Widest gap | Height | Drawings a second |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| First Step | 15–19 | 1.24 | 1.31 | 0.24 | 0.92–1.16 | 48 |
| Send Back | 20–25 | 1.29 | 1.39 | 0.26 | 1.15–1.21 | 47 |
| Bell Height | 28–33 | 0.96 | 1.10 | 0.21 | 1.13–1.26 | 47 |
| Low Rope | 25–30 | 1.31 | 1.37 | 0.07 | 0.07–0.07 | 47 |
| Stilled Clapper | 36–41 | 1.03 | 1.13 | 0.14 | 0.94–1.20 | 46 |
| Over the Rope | 80–85 | 1.13 | 1.21 | 0.26 | 1.21–1.30 | 46 |
| Under the Bell | 26–31 | 0.99 | 0.96 | 0.28 | 0.95–1.10 | 46 |
| the string | 16–20 | 1.24 | 1.31 | 0.24 | 0.92–1.16 | 56 |
| the string | 47–52 | 1.31 | 1.37 | 0.07 | 0.07–0.07 | 56 |

In every kick the ball of the far foot stays within 2 mm of an 80 mm drawing (4 cm in the game). The sweep takes one step back with it and one forward again, lifted. The cartwheel walks in and out.

24 clips, 822 pictures at half size: 24.9 MB as BC7, 11.1 MB as ASTC. Pictures: `Screenshots/review/act3-sprites/OrderDancer.png` and `OrderDancer-lineup.png`.
