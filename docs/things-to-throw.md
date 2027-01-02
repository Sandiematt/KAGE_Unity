# Things to throw

SAN-339. What lies about in a climbing arena, for Kage and for foes who throw ([the Act III contract](act3-design.md), [ledges](adr/0018-ledges-and-climbing.md), [foes on ledges](foes-on-ledges.md)). The numbers are `ThingTuning` and `Resources/Tuning/things.json`.

## The buttons

| | |
| --- | --- |
| Pick up | Punch beside one, on the ground, also out of a run. With a foe right before him (.8 m) it stays a punch |
| Throw | any of the three attack buttons. With Up held it goes up, with Up and a side on a slant, with Down it goes down, and through the ledge he stands on |
| Put down | Guard |

**It is quick** (the owner, 2027-01-02: "like Brawlhalla"). A thing is in his hands 2 frames after the press. A throw leaves them 3 frames after its press, and one that is pressed while he still takes the thing up is kept and goes off at once: two presses, and it flies. A foe takes his time over both as before (`foePickUp`, `foeThrow`), so that he can be seen doing it.

With one in his hands he walks, runs and jumps. He doesn't dash or climb. A blow makes him drop it, and so does everything else that is not standing, walking, jumping or throwing: a knock-out, a finisher, a rage art, a gate, the end of the road.

`Fighter.ThingInReach` is what Punch would pick up now, or null. The prompt reads that. `Fighter.Thing` is what he has in his hands.

## The first four

| | Crate | Lantern | Jar | Keg |
| --- | --- | --- | --- | --- |
| Damage | 13 | 5, then 2 for each burn | 6 | 4, then 14 for the burst |
| Posture a guard loses | 23 | 8 | 29 | 6, then 32 |
| Speed forward, m/s | 7.5 | 8.5 | 12 | 7 |
| Floor or ledge | lies there whole | breaks and burns 1.5 m for 1.8 s | breaks | lies there, fuse burning |
| Wall | breaks | breaks and burns below | breaks | falls down before it |
| Struck body | knocks down, breaks | breaks and burns | breaks | falls down before him |
| Guard | holds, thing breaks | holds, and burns before him | holds, half a common guard gone | holds, keg falls before him |
| Parry | sent back | sent back | sent back | sent back |

- Damage counts by speed: from 0.7 of it for a slow one to 1.25 for a fast one. The posture is for a common bar of 60 at full speed.
- The keg's fuse burns from the throw, 1.8 s. The burst reaches 1.7 m and spares nobody: Kage, the thrower and his own side. It lights other kegs and breaks the other things.
- Kage's blade sends back a thing in flight, and strikes away a keg that lies there burning. A foe sends one back by a parry alone. `ArenaThings.SendBack` is there for the Mirror Guard.

## Bombs and flamethrowers

The gadgets of the checkpoints' arenas since 2027-01-02, `ArenaThings.Gadgets.cs`. All twelve arenas of Act III have one or both.

| | Bomb | Flamethrower |
| --- | --- | --- |
| What it is | An iron ball with a clock in it | A dragon's head of bronze |
| How it starts | It ticks from the moment it is taken up, struck or caught in fire or a burst: 168 frames, 2.8 s | Thrown, from where it comes to lie: 16 frames of sputtering, then 110 of fire the way it flew |
| What it does | 17 to everybody within 2.05 m, and it throws them | 3 every 16 frames along 3.4 m of floor, and pushes them out of it |
| Thrown at somebody | 5, and it bounces off twice | 5, and it falls down before him |
| How it is told | A ring that runs out, the seconds over it, a tick that comes faster and faster, and for its last second how far it will reach on the floor | The line of the stream on the floor, orange, then white |

- **Nothing stops the clock.** Throwing a bomb, striking it out of the air, parrying it and picking it up again only change who it is next to. Whoever holds it when the time is up is in it.
- A bomb's burst and a stream light kegs, lanterns and other bombs.
- **Spouts** are dragon's heads that stand in the arena and breathe by turns (`RoadSpout`): 48 frames of warning, 96 of fire. They spare nobody, so a foe can be driven into one. A stream can be jumped and guarded.

```csharp
Spouts = new[] { new RoadSpout { X = 1600, Way = -1, Every = 6, First = 3 } },
```

Everything burns in [the game's fire](flame-system.md). Pictures: `py Tools/kage_unity.py gadgets -executeMethod Kage.Tests.ArenaGadgetReview.Render -quit`, into `Screenshots/review/arena-gadgets`.

## The data

In a road encounter's `RoadArena`:

```csharp
Things = new[]
{
    new RoadThing { X = 460, Kind = "crate|keg", On = "step" },
    new RoadThing { X = 1040, Kind = "jar", Again = 15 },
},
MostThings = 4,
```

Each is a place. `Kind` with a bar draws one of them each time, on the stream `things`. `On` is a ledge's id, or nothing for the road. The next one comes `Again` seconds after the last was taken or broken, only while the encounter is on and fewer than `MostThings` whole ones are in the arena. With none left it is 3 s at most.

## Foes

A foe with `d.ledgeWay = LedgeWay.Throws` fetches a thing from his own floor when Kage is above him. With `d.ownThing = "keg"` he has his own when none lies near. When Kage comes down to him he throws it at him like Kage does, forwards. `LedgeWay.Breaks` strikes the ledge out from under Kage.

### The Powder Bearers (SAN-351)

`ArenaThings.Powder.cs`. A road whose waves have a Powder Bearer has an `ArenaThings` even when nothing lies about on it, because he brings his kegs. They are kegs like any other: Kage picks one up, strikes it back, or lets it burst among the foes.

- **Three ways to be rid of one**, each a move and an ability: a high arc that comes down where Kage stands, ledge or road (`powder.lob`); along the floor, low, 5.4 m/s and slowing down (`powder.roll`, drawn by `ArenaPropState.Rolling`); set down before his feet, and a hop back (`powder.leave`). Struck before it leaves his hands he drops it, burning if it was lit.
- **Two at once.** `ArenaThings.MayLight` lets nobody begin with a keg while two burn (`MostAlight`). It counts every burning keg, every rack on fire, and every bearer who has begun with a keg that he has not lit yet. A burst sets no third one alight on such a road. Only Kage can: a keg he picks up and throws himself is lit whatever burns.
- **The rack.** A blow from behind, a burst, any blow while he is bent double in `powder.ram` or lies on his back is one on the rack (`Fighter.MeetsRack`). At a quarter of his full health it catches, `RackFuse` 96 frames later it goes up: 2.4 m, 18 damage to everybody in it, and he is dead. With two alight already it waits for one to be out. A finisher holds the fuse, his death puts it out.
- With nothing else to do he walks away from a keg that lies there burning. Other foes don't.

### The Lamp Casters (SAN-361)

`ArenaThings.Fire.cs`. Their fire (`LampFires`) lights what lies in it: a keg's match, 45 frames to the burst, and a lantern, which breaks and burns on. Where Powder Bearers are, no more kegs catch than may burn at once. A crate and a jar don't mind. The keeper himself throws nothing of the arena's.

## The clips (SAN-317)

`PickUp`, `CarryIdle`, `CarryWalk`, `CarryJump`, `ThrowObject`, `ThrowUp` and `ThrowDown` are shown as soon as a set, or the one beside it, has them.

- The frame that counts is in `things.json`: for Kage `lifts` 2 of 9, and `leaves`, `leavesUp` and `leavesDown` 3 of 15; for a foe `foeLifts` 12 of 36 and `foeLeaves` 16 of 28, the shares of [the clips' notes](act3-sprite-moves/kage_climb_throw.md). The clip is fitted to it by its own drawings: the first with a `load` for the pick-up, the first without one for a throw (`Things.Exposure`). So a clip may be drawn at any pace.
- Before his hands close on it he steps to 0.67 m from it, which the pick-up is drawn for.
- The picture stands on `SpriteBridge.Carried`. Without a `load` it is before his chest, at `Things.Held`.
- Where a throw begins for the fight is fixed (`Things.FromChest`, `FromOverhead`, `FromBelow`), by the points in `kage_climb.py`, so a fight without pictures is the same fight.
- Without the clips he picks up in his crouch and throws as he throws a foe.
