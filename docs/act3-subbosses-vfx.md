# Act III sub-boss effects and sound

## The wardens of the Fortress · SAN-352

**Gonryu carries the gate.** Weight and iron. The stroke is a short, broad, dull wedge right behind the iron shoe, along the last of its real path: dark iron, one lip of brass on the heavy side, frayed where it tapers back, gone in eight frames. A level blow leaves a flat one, a falling blow a steep one that ends at the deck. Before a blow a short glint of brass runs along the bar to its shoe. Where the bar meets the deck three or four planks lift at the edges over dark gaps, and dust runs low along the floor. Nothing of his spikes up. On a body the iron leaves a dent of brass and a few chips. Toll Bar stands between plain brackets of ink, one on the deck and one at the height of a head: shut above, open below. The Gate Falls is told by a flat shadow of the gate on the deck, faint at first and dark at the blow, and the deck splits along its bars. When the boards fall their gold studs fly and bounce, and in the second phase each stroke knocks more loose from where the boards landed.

**Moro carries the current.** His light lies on the cable he has, and nowhere else: a bright bead with a short tail runs from the fist to the copper on every lash. A hit is one crack with an ink edge and one white heart, two or three short forks going the way of the blow. The deck warns from its first frame with two dark teeth at its ends and a thin dark seam between them with white-green flecks in it. Live, a jagged line a hand high crawls the whole length, and the teeth stay through the dying stutter. In Short Circuit a thin thread sags and trembles between the coppers, then snaps tight into one thick bolt. Grounded, he flashes pale inside his own outline for a few frames. Then the lantern is dark and thin smoke goes up from it. Nothing of his ever comes from the sky. `#7fe6bf` and `#e2fff3` are inside, `#0E4A3C` and ink outside.

Both use alpha ink against the pale sky, laid by `WardenInk` in `Vfx.Wardens.cs`. The move clock holds a tell in hit-stop and drops it on interruption. The hazard owns the floor, even after the move ends. The fight supplies confirmed hits and guards. A contact cue marks the first live frame, so the sound of a hit is never promised by a swing.

`Resources/Kage/MoroCables.json` says where the cables lie in each of his drawings. **Run `py Tools/kage_combat/moro_cables.py` again whenever his sheets are drawn or packed anew**, or the light will leave the cable. On the pictures it cannot place within 45 mm (100 of them, coming out of his stance or back into it) nothing is drawn on the cable. His flash is `#C6FFEC` and not white, because this sky turns a near-white flash red.

[Move frames for Gonryu](act3-sprite-moves/gonryu.md) · [Moro](act3-sprite-moves/moro.md) · [Drawings and cues](../Assets/Kage/Scripts/VFX/SubBoss/) · [Foley recipes](../Tools/sfx/foley/bake.py)

<details>
<summary>Gonryu · picture and sound by move</summary>

| Move | What shows and sounds |
| --- | --- |
| Keep Off | A brass point thrusts out with a low rush and a wooden check. |
| Toll Bar | A bracket on the deck under the end of the bar and one at head height, for as long as the road is shut. The mast rings, the bolt drops, iron drags free. |
| Closing Time | The ring flashes and knocks once. Dust and bootfalls follow the shoulder. |
| Barred | A clamp on the upright snaps shut, then scrapes free. |
| Timber | Iron strains as the bar tips, then sweeps out with a rush. |
| Mind the Step | A second light on the deck, a scrape and chips at ankle height. |
| Mind Your Head | A shoulder-high arc passes with a rush and a checked knock. |
| No Way Over | The shoe sweeps up with a low rush and sparks at the end. |
| Who Goes There | The leaf knocks and the cap flashes on the second beat. |
| Doorstep | The boot lifts grit before the short end checks against iron. |
| Bolted Twice | Two close flashes, a wooden check and a heavier bolt. |
| Shut Out | A knock under the bar and sparks as both arms drive out. |
| The Watch Is Called | Two stud flashes and rings count the advances. |
| The Broken Gate | The fittings strain, straps snap and gold jumps from both fallen leaves. |
| Off the Hinges | A broad turn leaves one short iron edge and a low rush. |
| And Back Again | The edge comes back high with a rush and a check. |
| Battering Ram | The boot scrapes, dust kicks back and the iron runs point first. |
| Split Post | A glint along the raised bar, a steep wedge down to the deck, planks lifted. A bolt in the floor and a long scrape free. |
| Under the Floor | Light on the stones, grinding iron and low flying grit. |
| Torn Out | The tip scrapes back, then throws sparks as it comes up. |
| No Gate Left | A ringing high mark and a knocking middle mark precede the two turns. |
| Open Hand | The bare hand flashes with a blunt knock. |
| Both Leaves | Boot first, then a bolt as the arms close and studs fly. |
| The Yoke | Two checks at shoulder height, short end and long end. |
| Get Out | The palm throws sparks with a close knock and a scuff. |
| Down It Comes | One boot kicks off and the boards jump and crack on landing. |
| The Gate Falls | High ring, low knock. The shadow of the gate darkens on the deck under a long strain. Then the bolt, the deck split along the bars, and drag. |

Toll Bar and Timber share their opening sound with the mark and the fall. Toll Bar and Split Post end on the lock. Down It Comes releases on the take-off. The gate shadow and the floor mark share a single strain.

</details>

<details>
<summary>Moro · picture and sound by move</summary>

| Move | What shows and sounds |
| --- | --- |
| Lay the Line | A low lash snaps across the humming seam. The line leaps up between the teeth as the stretch goes live. |
| Long Span | A scrape behind, a rising whine at the crest and a copper clack on the deck. |
| Tap | The fork lights at rib height and the cable snaps out. |
| Slack Wire | A high bead follows the fork with a whip and a dry snap. |
| Trip Wire | The whip skims the boards and spits upward with a snap. |
| Take Up the Slack | A low cast snaps. On a catch, a bead runs back from the feet with a reel scrape. |
| Dead Weight | The fist lights, the piston drives down and the current breaks at the hand. |
| Call It In | The bead climbs after the fork with a whip and a snap. |
| Pipe Elbow | A piston stroke and two dry bursts follow the joint. |
| Porcelain | A ceramic click and a low flash, then a short at the small fist. |
| Open Valve | The pipe winds up, vents forward in two curves and clicks shut. |
| Stand Clear | The lit palm punches out with a piston and a snap. |
| He Unwinds | Copper bites, the reel turns, the coil breaks loose and the deck spits on both sides. The lantern clicks on. |
| Short Circuit | Two forks fall. A thin thread sags and hums between them, snaps tight into one thick bolt, then the relay trips. |
| Crossover | Two strokes cross, each with a travelling bead, over one whip crack. |
| High Line, Low Line | A bright click above and a drag below call the two lashes. |
| Two Circuits | Copper clacks together. Two separate spans hum and light wherever there is room. |
| Over the Hump | Only the raised fork whips over, its bead dropping to the deck. |
| Backlash | The relay cuts out and the lamp goes dark before a piston thrust. |
| Both Ways | The coppers click apart and two bright heads run away from each other. |
| Overhead Line | Both forks whip upward with a shared snap. |
| Reel In | A copper clack, a tightening whine and a bead running home before the shoulder. |
| Between My Hands | A close knee flash and a copper clack as both hands meet. |
| Kick the Breaker | A porcelain click and a short flash at the clog. |
| Surge | The lamp clicks off, then current discharges on both sides. |
| Everything On | White lamp, high click, low drag, a rising double arch and a discharge into the marked deck. |
| Grounded, both stances | One short pale flash inside his outline and a collapsing buzz. Smoke goes up from the dark lamp until the relight cue. |

The haul releases on the reel cue. Open Valve and Short Circuit use their named opening and closing sounds on the corresponding contact and end frames. Surge uses the discharge on contact. Concurrent forks share one attack sound.

</details>

## The three who live by restraint · SAN-353

**Shizune writes.** A cut is one stroke of ink off the way the blade went: whole behind the point, seven hairs that run dry at the end it began with, ivory on the cutting side. A cut at the height of a head is ruled straight at that height. Before a blow a drop gathers under whatever will strike. What she thinks of him is small and on paper. Vermilion (`#DE4A1C`, not the red of the unguardable) is the ink a teacher corrects with, so it is on her marks, on the bracket of The Correction and on no blow but its answer.

**Nagi rings.** The shape says which ring it is: a plate with waves ahead of it on the deck, a hoop on end at the breast, a brow that is open below. The air before the bell takes that shape, small, from the first frame of the toll. Echoes follow a ring that sounds. One struck in the hush is the same shape in still grey without any, and one turned back is white with its echoes gone over to the other side. Akari's rings are iron, shut and spiked. The One Note alone has a filled rim, with studs between two lines of gold, as high as three men. In the hush the colour goes a little out of the street inside a drawn edge; waves come up to that edge from outside and stop, and within it the water lies level.

**Soma leaves almost nothing.** With the foot comes a breath and dust under the sandal. While the edge is live there is only the sword. The hair of light is there, whole, on the frame the blow is over, and goes out from the end it began with. On a hit a straw falls in two. Shizuka's lines are straight whatever way she cut, and Sayo's cut opens with night in it: his is the bow the point really went, thin, between two lines of ink. In Two Breaths a breath goes out for each cut, and the short sword has a shorter line. **What is drawn never lies.** `soma.nothing` has no picture and no sound, and neither has the hand that goes to the grip before a true cut.

Every shape has an ink edge or a dark body, for the pale sky. What rides a move goes by its clock and ends with it. Everything heard has a partner that is seen.

[Move frames for Shizune](act3-sprite-moves/shizune.md) · [Nagi](act3-sprite-moves/nagi.md) · [Soma](act3-sprite-moves/soma.md) · Drawings: `Vfx.Shizune*.cs`, `Vfx.Nagi*.cs`, `NagiHushView.cs`, `Vfx.Soma*.cs`. `Brush` in `Vfx.ShizuneBrush.cs` lays the line that all three draw along.

<details>
<summary>Shizune · picture and sound by move</summary>

| Move | What shows and sounds |
| --- | --- |
| Every blow of the blade | A spark and a drop at the point, a quiet dip. A stroke of ink with a swish. A dash of ink, ivory and drops where it lands. Two drops shaken off. |
| Measure, Once More | The stroke lies along the under side of the shaft. The second drop hangs low before the shins. |
| Ruled Line | One straight stroke at the height of his head. |
| Straighten the Hem | The drop drags a short line on the deck, then a stroke at the ankles and grit. |
| Falling Leaf | A ginkgo leaf falls to the place where the blade will be, and is there as it is. A long stroke, cracked boards, a scrape as it comes free. |
| Turn the Page | A written page goes over before her with a rustle, then the cut. |
| **The Whole Circle** | A small round at head height closes as her time runs out, over thin steel. Then one round of ink as wide as she reaches, behind both and before both, with a long rush. |
| **The Correction** | A bracket of ink with a red line before her for as long as it stands, and a wooden shut. Its hairs come apart as she opens. |
| its answer | A splash of red where he struck, then the only stroke of hers with vermilion in it. |
| **Noted** | The haft knocks, and a ringed tick on a slip of paper is set beside his head. |
| Eyes Up, Skyward, Underline, Over the Class | Their strokes. Sand at the leap and at the landing. |
| Footnote, Sleeve, Your Distance, Margin, Dog-Ear, Dismissed | A small light and a drop on the sandal, elbow, hand or haft that strikes; a short blot and a wooden knock. |
| The Bow | The ground of the ring lies marked while a drop hangs at the foot of the haft. A knock, a crown of ink along the deck. She bows, and only cloth is heard. The ivory cord falls away. A spark on the point. |
| **The Unbroken Line**, Running Hand, Cross Out | In the hold a comma hangs over her and runs out with the time, over two dry taps. |
| Opening Question | A long stroke along the shaft. |
| Two Leaves | The leaf that is coming hangs at his head, or lies at his feet, with a rustle each. |
| **Full Stop** | The full stop itself, drawn on the deck round the place and closed as she lands. Ink thrown up along it. |
| **The Last Examination** | Three papers behind her shoulder. The one that is asked comes forward at the height of its blow: a red spot for the man, a stroke of ink over it, under it, or down onto it. A ring and a clear note for a right answer, a cross and two dull knocks for a wrong one. |
| Not One I Taught You | The flower a teacher draws round full marks. |

</details>

<details>
<summary>Nagi · picture and sound by move</summary>

| Move | What shows and sounds |
| --- | --- |
| Low Toll, Toll, High Toll, Two Tolls | The small shape of the ring, sleeves. White in the palm, two bows and green flakes off the bell, and the toll. |
| The rings | As above. One that meets somebody breaks into its bows with a ring; one that has flown its way does so without a sound. |
| **Evening Bell** | The cord runs out in loops. The bell leaves the line of its mouth and two that beat after it. Then each shape in its turn: brow, hoop, plate. |
| The Weight, Threshold, Swallows, Nightfall | Two lips of light close on the bell; on the stone it scrapes. The heavy line, a round struck off him, bronze. Nightfall cracks the deck. |
| Cold Rim, By the Ear, Make Room | Rim, then palm and toll. For half a second the air hums on both sides of his head. A palm lit, and cloth. |
| The Answer | The palm is struck white as the ring that came back turns once more. |
| Taking the Vow | Bows of air draw in to the bell, and no stroke comes. It stands on the stone. Two plates run out, a deep swell that is swallowed. The cloth goes round, the sling runs out. |
| The hush | The ground, the edge, the level water. In its last second the edge comes apart into dashes. |
| His noise | One still round, two that go out, or three heavy ones with strokes leaping from them. |
| The last noise | A small bell over a round. It shrinks as it is forgotten, and is white with a line to the deck when Dead Calm is on its way there. |
| Found, Lost, Deaf | Three strokes leap from the palm. Three drops go out. A broken round shakes about the hood for as long as Nagi hears nothing. |
| **Dead Calm**, Long Breath's stop | Over Nagi's head a wave lies down until it is a level line. The bound bell leaves a dull band of cloth with a seam, and a thud. |
| Plummet, Undertow, Slack Water, Updraught | The same band. Cracks where it stands on the stone. |
| Where You Stood | Strokes run from the open palm to the place. |
| Unheard, both | The shape in grey, a muffled palm, a round that falls in on itself. The ring is silent until it arrives. |
| The Tongue, Low Tide, Be Still | Iron lit in the fingers and iron on bone; sand and cloth; cloth. |
| Listening | Rounds run inward to the ear on the deck. |
| **The One Note** | The cloth falls, the iron is hung in. Three shapes unheard. Bows gather to the bell overhead. Then the note, the lowest and longest sound of the fight, and the deck jumps. |
| Silenced | The rounds fall in on Nagi and break. |

</details>

<details>
<summary>Soma · picture and sound by move</summary>

| Move | What shows and sounds |
| --- | --- |
| Every cut of One Cut | Nothing at the hand. At the foot a breath, dust, a straw, and both are heard. A thin draw. The hair after it, with a high ring one has to listen for. A click and a small light as the guard is home. |
| Reed, Low Water | The hair is level, at the height it cut. |
| Falling Sleeve, Plumb Line, The Step Not Taken, Bird Over the Stair, And Opened | The hair is the whole bow. |
| Threshold | It lies along the blade. |
| **The Held Breath** | One dry tick, and dust and straw hang still in the air round him. As the foot goes out they fall. |
| **Nothing** | Nothing. |
| Eyes Shut | A shut lid over his head for as long as he listens. A light in his eyes as they open. |
| Turned Away, One Step Down, Make Room, No Room | A small light on what will strike. Dull chips and a knock. |
| Every pair of Two Breaths | A breath, the first hair; a smaller breath, the second hair. |
| Two Shores, Reed and Root | The short line lies low under the long one. |
| **The Swallow Turns** | A light runs up the edge from the guard to the point as it turns over. |
| Crossed, Uncrossed | Two short hairs crossed where the blades lie on each other, for as long as they do. |
| Short Answer, Both Doors, Under the Eaves | The pommel knocks; the hair of the short sword; the bow over his head. |
| The Empty Scabbard | A light at the hand. Notches run along the deck over exactly the stretch it will go. Sand and one hair behind it, wood on stone. The cord snaps tight. A light on each point. |
| **The Last Stair** | Three wisps are drawn in to his mouth, then the foot. The hair is as long as his run. A glance shows which cut comes: up, short, or long. One smaller breath, and the last hair. |
| Nothing Left | One long breath out, and straw under a knee. |

</details>

Silent on purpose: the contact cues of Soma's edge (the hair answers for it a moment later), his windups in One Cut and in The Last Stair, a ring of Nagi's that has flown its way, the hush as it is laid (the vow, or the ear going to the deck, speaks for it), and every cue that lies on or beside the frame of another that has the word.
