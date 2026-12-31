# Foes on ledges

SAN-340. How a foe's mind deals with the levels of a climbing arena ([ADR-0018](adr/0018-ledges-and-climbing.md), [the Act III contract](act3-design.md)). The code is `AIInputSource.Ledges.cs`; its numbers are `LedgeTuning` and `Resources/Tuning/ledges.json`.

## The line in the character data

A new foe's ticket writes one line in his roster file and no AI:

```csharp
d.ledgeWay = LedgeWay.Climbs;
```

| Line | Kage is above him | Kage is below him |
| --- | --- | --- |
| `Climbs` | goes up by jump, leap or climb, whichever way is shortest | drops down beside him |
| `Leaps` | the same without climbs; where only a climb leads up, as `Knocks` | the same |
| `Knocks` (no line) | goes under him and strikes up, if a blow of his reaches so high; else waits to the side of him | the same |
| `Throws` | waits further off; will throw (SAN-339); until then as `Knocks` | the same |
| `Breaks` | will break the ledge (SAN-339); until then as `Knocks` | the same |

- `order_guard` climbs. The contract gives four more: `order_stalker` `Climbs`, `order_halberdier` `Knocks`, `order_powder` `Throws`, `order_breaker` `Breaks`. Those characters don't exist yet, so their tickets write the line. The contract is silent on the mirror, the lamp, the dancer and the twins.
- A rising blow needs no line. Every blow of a foe's move set, and every ability that is ready and is no reaction, is measured once: how far, how high, how low. The one that touches Kage where he stands is found by that.

## The rules

- **Nobody waits for ever.** When no foe has been able to get at Kage for `comesUpAfter` frames (6 s), those who stay below come up after all. Otherwise a wave of heavy foes would leave him a safe place on a high ledge. 0 turns it off.
- **Two go up, the others stay below**, as many as may strike at once.
- **Struck off a climb or his ledge** a foe rests below before he tries again, longer each time up to the third.
- **The end of a ledge is a wall** to a foe who fights on it: he doesn't step, slide or dash off it.
- **Height.** With Kage more than half a metre higher or lower, a blow that would not touch him is not thrown. Who sees Kage come down on his floor may meet him with a blow that will.
- **Places.** A foe who can't get at Kage from his floor (`AIInputSource.CutOff`) neither holds a place in the group fight nor waits for one.
- **The ways** come from `ArenaWays`, a list of steps read off the arena's ledges and climbs once. A ledge up to 2 m higher can be jumped to, a gap up to 1.25 m can be leapt.

## Without ledges

`Poll` tests `FightContext.Floors` for null and goes straight to the decision as it was. The rolls here are on a stream of their own, `ledges/<FighterId>`.

## Where SAN-339 plugs in

- `AIInputSource.ThrowsUp` and `BreaksDeck`: called on every free frame of a foe with that line while Kage is above and he stays below. Both return false today. Press what is to be done into the input and return true.
- `AIInputSource.WatchLevels`: `CutOff` has to be false while such a foe has something to throw or a ledge to break, or he is never given a turn.
- `ArenaWays` is read off the data once. A ledge that breaks has to take its steps with it.
