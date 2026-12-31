# ADR-0018: Ledges and climbing

- Status: Accepted (2026-12-31, SAN-315)
- Related: ADR-0002 (fight loop), ADR-0010 (roads), ADR-0011 (stage table), ADR-0015 (sprite fighters), [physics](../physics.md)

## Context

The checkpoint arenas of Act III are fought on several levels: Kage climbs in marked places, moves about and fights on each level, as in Brawlhalla. Until now every fight had one flat floor, and much of the code read a height of 0 as "the floor".

**The hard condition:** on a stage without ledges every fight plays frame for frame as before, with the same rolls.

## Decision

**A fighter asks one question, "which floor is under me?", and everything that used 0 now uses the answer.** `Fighter.Floor` is that height: the top of the ledge he stands on or is over, else 0. `Fighter.FloorLedge` is the ledge itself, or null.

### The data

A road's encounter has a `RoadArena` (`Rules/RoadArena.cs`), empty by default: `RoadLedge` (id, from, to, top) and `RoadClimb` (x, foot, the ledge it leads onto, the name of its look), in JS pixels like the rest of the stage table. `StretchData` reads it in metres (`StretchArena`) and refuses a ledge under one metre long, one that is not above the floor, and a climb that leads to no ledge or does not reach it. The ledges stand on the road all the time, not only while their gate is shut.

### Which floor is under him

- `ArenaFloors` (`FightContext.Floors`) holds the ledges, their colliders and the climbs. `StretchSession` makes it. It is **null** on a road without ledges and in every fight that is not a road.
- A ledge is a box collider on the Ground layer, 0.3 m thick, that touches nobody by itself. **Each fighter decides for each ledge, once a frame before anything else, whether it holds him** (`Fighter.FloorTick`) and sets `Physics2D.IgnoreCollision` by it. It holds him while his feet are over it (up to 14 cm past its end) and at its top or higher. So he jumps up through it, stands on it and falls past its end. We chose this over Unity's `PlatformEffector2D`, which decides by the contact's angle: the state machine would not know its answer, and finishers and vaults need exceptions.
- A move with a path of its own (a finisher's flight, the hammer's vault and piledriver, a vault over a foe) comes down on the deck it left. The ledges above that deck let it by.

### Moving between the floors

| Way | How |
|---|---|
| Up through | jump. A single jump rises 1.18 m, with the second 2.04 m |
| Off the edge | walk, run or slide past it: he falls, with his second jump and his air dash still to use |
| Drop through | hold Down and press jump; or Down twice, for the gamepad, whose jump is up on the stick |
| Take hold of a climb | Up beside it: on the ground without a side held, or in the air. Space is always a jump and never takes hold |
| On it | Up and Down. At the top he swings himself onto the ledge (18 frames). Down at its foot steps off |
| Let go | Space, or the dash button. With a side held he leaps that way, or dashes. W and ↑ climb, so they do not let go |

`FState.Climb` is new, at the end of the enum. In it he cannot attack or guard, and nobody pushes him. He is not on the ground, so any blow launches him off it as it does anybody in the air. Only who `CanClimb` takes hold: Kage. A foe does when its mind sets `Fighter.climbs` (SAN-340).

### Every system that took the floor for 0

| System | Now |
|---|---|
| Grounding, landing | measured from `Floor` |
| Falls and get-ups | the fall's pose, the lie and the bounce are measured from `Floor`. Who slides off an edge on his back falls on and lies where he comes down |
| Launches | as before: he falls to whatever is below, a ledge or the floor |
| Ragdoll | the parts of a fall stand on what holds the fighter. A knocked-out body is held by the ledge it was struck down on, or has come down on whole, until its hips are past the end. Then the ledge lets go of all of it, so nobody hangs over an edge by an arm |
| Sprites | the deck line, the landing, the topple and the jump's pictures count from `Floor`. A body that slides off a ledge is drawn as it lies, all the way down |
| Shadows, dust, blood, cracks | on `Floor`, and `FighterRig.groundY` is `Floor`, which scarves, cloth, chains and most weapon effects already read |
| Projectiles | a falling one is stopped by a ledge only from above. A ground wave ends at the end of its ledge. A level shot flies on, over or under |
| Hazards | laid on the floor under the caster, or under the target if laid on it. One that follows him changes floors with him |
| Tremors (the hammer) | shake only those on the same floor. `Fighter.Style.cs` still has one that does not: see Open |
| Throws | only a foe on the same floor. Carried past an edge, he falls |
| Finishers, executions | only on the same floor, and Kage and the foe are kept between its ends. Should the two come down on different floors before it starts, it ends: a plain knock-out, or in a chain the victim is let go. The next of a chain must be on the same floor |
| Weapons left standing | stand in the foe's floor |
| Counter teleport, story kneel | on the attacker's floor; on Kage's |
| Rage arts | **only from the stage's floor, with the foe on it too.** Their stage pictures are drawn for it. The bar stays full until then |
| Whom he faces | a foe on another floor counts 1.5 times the height between them further away |
| Pushing | no change: who is 1.1 m above another already passes over him |
| Blows | no change. They hit what they touch, through a ledge too: an uppercut from below reaches who stands low above |
| Camera | from 0.8 m under the lowest floor in play to over the highest head, no wider than a group fight |
| AI distance | sideways only in the shared AI. What a foe does about levels lies before it, in `AIInputSource.Ledges.cs` ([foes on ledges](../foes-on-ledges.md), SAN-340) |

**Left flat, on purpose:** the bosses' arenas have no ledges. Akari's rings, Raikon's anchors and storm, Sayo's lines, the spar's dropped swords and the loadout's room still draw and strike at 0 or at the caster's feet.

## How the hard condition is kept

1. `FightContext.Floors` is null on a flat stage. Nothing but `StretchSession` sets it, and only for a road with a ledge in its data. No campaign stage has one today.
2. `FloorTick` and `LedgeStep` are called only when it is not null. So there is no collider, no `IgnoreCollision`, no new state and no changed input on a flat stage.
3. `Floor` is then the constant `0f`, and `StandMin` and `StandMax` are the stage's own limits. `y - 0f` and `0f + y` are exact in floating point, so every formula gives the same bits as before.
4. `SameFloor` is then always true, and its callers use it only as one more condition.
5. Nothing here draws a random number, on any stage.
6. `FState.Climb` can only be entered from `LedgeStep`.

New code that needs the floor keeps to this: read `Floor`, and put anything more behind `ctx.Floors != null`.

## For those who build on it

- **SAN-317, the clips:** a set's `Climb` (one turn of both hands per `stride`, or per 1.1 m without one; it runs backwards on the way down), `ClimbTop` (played over the 18 frames, while his feet go up first and then over) and `DropThrough` are used as soon as the set has them. Until then the jump's gathered pictures stand in.
- **A new body** is stopped by every ledge from every side. Call `ArenaFloors.LetThrough` when it is made, then `Hold` for the ledge it rests on. The things to throw (SAN-339) have no body: they ask `FloorUnder`, and in flight they are projectiles.
- **A ledge can be out** (`ArenaFloors.Break`, `Ledge.Out`, SAN-339). Then `Under` is false for it, so it holds nobody, no query finds it and no step leads to it. Its collider stays, for `IgnoreCollision` is lost with a disabled one. Ask `Under` and not `Left` and `Right`.
- **SAN-340, the foes' minds:** `ArenaFloors.LedgeUnder`, `FloorUnder`, `LedgesOf`, `ClimbsOf`, `ClimbTo`, `ClimbAt`; `Fighter.Floor`, `FloorLedge`, `SameFloor`, `CanClimb`, `ClimbInReach`, `Climbing`, and `climbs` to let a foe climb. A foe lets go with a jump press while not holding Up.
- **SAN-341, the look:** `StretchRoad.DrawArena` draws plain beams and chains, to be replaced. `RoadClimb.Look` names what to draw.

## Open

- Nobody has seen foes on ledges or things thrown in play yet: how long a ledge is worth something, how two foes share a small one, and the numbers of `ledges.json` and `things.json` are still to be tried. (That foes swung at the air under Kage was closed by SAN-340.)
- A carried thing falls out of his hands at a climb's foot only if he is struck: with one in his hands he can't take hold.
- He cannot climb down from the ledge itself: he drops through and takes hold in the air.
