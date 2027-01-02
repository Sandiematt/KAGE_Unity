# Chained executions

With another foe about, one that Kage beats dies by a fast kill of the weapon in his hands. An attack button about the lethal blow takes him straight to the next in reach, one kill flowing into the other, in the manner of the kill streaks of Assassin's Creed: Brotherhood. Asked for by the owner on 2026-12-30. No weapon and no sprite sheet was added.

## For whom

The mini-bosses (`FinisherTier.MiniBoss`): the Ironclad, the Shieldbearer, the Chainthrower, the Shade, the Flicker, the Husk, the Mimic and the Ward. Since 2026-12-31 the Order's **footmen and runners** too, first or next (`ordinaryFoes`, `ChainExecutions.Takes`). The first request left them out, and then Checkpoint Row had no chain at all. They are no mini-bosses for it: alone one falls at once, and `Finishers.TierOf` still says `None`. Never a sub-boss, a boss, the tutorial's Hollow or a brother in the spar.

- **A mini-boss alone** gets the mixed finisher of hand and foot it always had, two to three seconds with a breath of slow motion. For a day it was an execution too, and in play that looked like an ordinary blow: "the finisher does not trigger at all" (the owner, 2026-12-31). `openAlone: true` has him execute a lone one as well.
- **An execution opens** when another of them lives within `chainAcquireRange` of either of the two (`ChainExecutions.Opens`), on its feet or not.
- **The first of a chain** has to be nearly beaten, as for any finisher (`Finishers.LowHealth`, 3 %): the next attack within 3.2 m becomes the kill, or a blow that takes its last health starts one.
- **The next one** has to stand on the deck within `chainAcquireRange` (5.5 m) with no more health than `chainHealthThreshold`, or with its guard broken. The threshold is **1**, the full streak: one kill opens the rest, whatever health they have (confirmed by the owner, 2026-12-31). At `.3` they have to be worn down first; at `.03` only those a finisher would take anyway.

`enabled: false` in the tuning file leaves only the mixed finishers.

**Two beaten by one cut.** Kage can hold one of them. The other keeps a sliver of health, reels for 45 frames and is his next (`Fighter.WaitsForTheChain`); it used to drop beside the kill, a mini-boss without its finisher.

## The kills

Three or four for each weapon family, 40 to 48 frames, cut together from the weapon's own blows (`SpriteSplices.Finishers.cs`) and described in `Finishers.Chain.cs`. The draw is on the fight's stream `finisher/<FighterId>` and never gives the same one twice running.

| Family | Kills |
| --- | --- |
| Katana (Mumei, Kagetsu, Shizuka) | Passing Moon (through the victim), Still Heart, Crossed Rain, Reed Cutter |
| Twin blades | Swallow's Wake (through it), Falling Scissors, Two Hearts |
| Spear (Mizuchi, both yari) | River Stake, Run Through, Crescent Fall |
| Chain sickle | Reeled Moon (hauled in by the weight), Hook and Harvest, Turning Sickle |
| Cleaver and hammer | Sky and Earth, Halving Stroke, Oni Rising |
| Heavy tachi | Moonfall, Thunder Needle, Thunder Pass (through it) |
| Empty hands, a broken weapon | Knee Gate, Heel Gate, Turning Gate (Broken Reed and Iron Cross, which ended on the fists, are out since 2027-01-02) |

The golden Yari and Iwakudaki have cuts of their own under the same names. A set that lacks a source leaves that kill out; with none left he uses his hands, and then the mixed finishers.

## One kill, frame by frame

The marks are on `FinisherDef`. Blows come from the drawing's strikes; the rest is counted from them by `ChainExecutionTuning`. An example, Still Heart as the first of a chain:

| Frames | What happens |
| --- | --- |
| 0 to 10 | **Warp.** He is carried to `syncGap` from the victim, eased in and out, by velocity. The gap is measured from the drawing's reach. A victim further off gets more frames, so that he never exceeds `maxWarpSpeed` (34 m/s); only the pictures of the warp slow down for it. He can be struck, and may guard or dodge out. |
| 12 | The first blow. From the end of the warp to the kill nothing touches him. If he could not get the distance (a wall at his back) the victim is eased to where the blow lands. |
| 14 to 36 | **The window.** `P`, `K` or `S` asks for the next link, with the stick as it is on the press. The last press counts. |
| 24 | **The lethal frame.** The knock-out, with 6 frames of hit-stop, one more for each link, 8 at most. |
| 29 | **The transition.** With a press and somebody that way, the next kill starts here and the recovery is skipped. A kill that goes through the victim waits two frames longer. |
| 25 to 44 | The recovery, for who does not press. Guard, a dash or a dodge leaves it at once. |

Each link plays 5 % faster than the one before, 15 % at most and never under 36 frames.

**Who is next** (`ChainExecutions.Acquire`): the stick left or right takes the nearest on that side. With the stick at rest, or toward an empty side, it is the nearest ahead, else the nearest behind: a player holds it toward the one he is killing while the other stands at his back. Four corners mark it while the window is open.

**On the floor** nobody can be next. A wide cut puts two mini-bosses down at once, and the second lay through the whole window (52 frames), so in play the chain hardly ever came. While Kage is in a chain a fallen foe that could be next is up after 16 (`fallenRiseSooner`).

**Breaking off.** Guard, dash, Shadow Slide and Back Step take over on the frame they are pressed. Before the lethal frame the victim is let go with the health it had, reeling for 18 frames; after it, it is dead. In the blow itself they work only while something is about to hit him (`Fighter.Threatened`). A blow that lands on him breaks the chain the same way.

**The others** (`EngagementManager.WaitsForTheKill`): while a chain runs one foe at a time may strike at him, 50 frames apart, and none begins in the last 6 frames before a kill. The one he holds gives up its place.

**A kill that leads on** drops the victim where it stood, without the slow motion and the dark frame of a knock-out. The last of a chain is thrown and gets all of it.

## Events

`ChainStarted` (Index 1), `ChainLinked` (Index the link, from 2) and `ChainEnded` (Index the links, Name `Complete`, `Cancelled` or `Broken`), beside the `KnockedOut` of each kill.

## Files

| File | What is in it |
| --- | --- |
| `Resources/Tuning/chain_execution.json`, `Combat/ChainExecutionTuning.cs` | Every number |
| `Combat/ChainExecutions.cs` | Who can be next, and which kill it is |
| `Combat/Finishers.Chain.cs` | The kills, their marks and their pace |
| `Combat/Fighter.ChainExecution.cs` | The warp, the window, the way out, and what is seen and heard |
| `VFX/Vfx.ChainLock.cs` | The mark on the next victim |
| `Tests/EditMode/ChainExecutionTests.cs` | The rules, headless and frame by frame |
| `Tests/EditMode/ChainGalleryRender.cs` | Pictures and frame lists |

To look at them: `py Tools/kage_unity.py chain -executeMethod Kage.Tests.ChainGallery.CommandLine -weapon mumei,tsubame -out Logs/chain`. `-each` plays every kill of a weapon on a sheet of its own, and `-scenes` writes what comes of each way out, each direction, the walls and live foes. `-road act1.stretch3,act2.stretch2` plays whole roads with ordinary blows and lists how every foe ended: look at that one first when somebody says it does not come.
