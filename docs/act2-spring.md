# The spring the City remembers

Every house in the City of Echoes comes from somebody's memory. Ask three people when the cherry trees on their street bloomed and they'll give you three different dates. Ask them about the day the flowers fell and nobody can tell you. The light changes as Kage crosses the city. The trees stay in full bloom.

## The Repeating Street · Tsugumi's last delivery

Three doors carry the same tea house sign. The first time Tsugumi delivered a memory here, she found a woman waiting with two cups. The next day she found the same woman on the next block, pouring the same tea. By her ten-thousandth delivery, Tsugumi could tell the houses apart by the sound of their shutters.

At the courier station, every glass vial hangs on a cord above the road. Tsugumi keeps the middle cord empty. Once a day she takes down a vial, hoping to hear the name the woman called when she poured the second cup.

## Lantern Row · Sayo's half beat

The lantern mender remembers a young operative who practised in the yard behind his shop. She could cut a wick between the two swings of a lantern. He kept the clipped ends in a jar.

The City rebuilt Sayo from her teacher's memory of a lesson. Her teacher had slowed the drill down so the recruits could see it. Now the lanterns in the yard swing together and Sayo finishes each stroke half a beat late. The fresh cut across every target is her daily attempt to catch up.

## The Two-Ended Bridge · Utsushi's crossing

A woman once crossed Hashi Bridge to Hoshimura. The recorder in the roadside shrine caught her looking back. A Hollow found that instant in the archive and learned to wear her face.

The village hung a white mask at the entrance and a dark one at the exit so travellers could tell which way they were going. Utsushi has spent every evening between them, rehearsing the woman's last glance. The shrine remembers her face perfectly. Nobody spoke her name during the crossing.

## The Unfinished Ward · Kasane's missing entry

Kasane used to file each memory under the address of the person who lived it. One spring he opened two accounts for the same room, each with a different family inside. He left half the house unwritten while he checked the books.

His echo still works the last record hall. Each red seal on the hanging registers means a household can go home. At dusk a drawer lights up and Kasane finds the other family's claim again. The right side of the house on Ward Nine remains a dotted line.

## Akari · The moonlit bank

In the [final court](../Screenshots/act2-spring/act2.boss.png), one old cherry stands between the paving and the water. The city lights shine through the forks in its trunk. Petals catch on the bank and scatter across the street.

The pale pink moon lights drifting rose clouds, the water and the paving. A breeze crosses the crown from left to right. `SakuraFall` simulates nine damped springs along the branches. The cherry shader bends the upper limbs and turns each flower around its centre, keeping the roots still. The same wind carries 34 loose petals behind the fighters from the opening frame. The brighter [Petal Rain](../Screenshots/act2-spring/akari-court.mp4) belongs to Akari's Requiem and runs independently.

## Scene review

Run the explicit Unity EditMode fixture `Kage.Tests.SpringBackdropReview` with graphics enabled. The [overview](../Screenshots/act2-spring/overview.png) pairs each road on the left with its court on the right, in campaign order. The scenes use the game's layered mesh artwork. Flowers stay attached to their branches. The stories above are environmental lore and add no dialogue or progression requirements.

Run the explicit PlayMode fixture `Kage.Tests.AkariCourtReview` with graphics enabled to capture the finale. It writes 300 frames at 30 fps to `Logs/akari-court` and triggers the Requiem after six seconds for comparison.
