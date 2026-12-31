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
| `Throws` | fetches a thing that lies about, or takes his own, and throws it up at him from further off; with neither as `Knocks` | the same |
| `Breaks` | goes under his ledge and strikes it out, if a blow of his reaches it; else as `Knocks` | the same |
| `Hunts` | as `Climbs` | goes down on his head: sits over him, throws or falls, and is back in his reach within three seconds. It goes up over a Kage on its own floor too (`AIInputSource.Hunts.cs`, SAN-350) |

- `order_guard` climbs and `order_stalker` hunts. The contract gives more: `order_halberdier` `Knocks`, `order_powder` `Throws`, `order_breaker` `Breaks`. The Powder Bearer throws with a move of his own (`CharacterDef.ownThrow`, SAN-351): he fetches nothing, lobs a keg up to where Kage stands, and waits while two of his kind's kegs burn already. The Lamp Caster (`order_lamp`, SAN-361) has the same line and no thing at all: he casts fire up to where Kage stands (`CastsUp`), on roads without things too. The contract is silent on the mirror, the dancer and the twins.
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

## Throwing up and breaking ledges

Both are in `AIInputSource.Things.cs` ([things to throw](things-to-throw.md)).

- `ThrowsUp` works out the arc that comes down where Kage stands. `HasToThrow` and `CanBreak` keep `CutOff` false, so such a foe is given turns.
- A broken ledge is out for `deckOut` frames (5 s). `ArenaWays` leaves its steps out until it is back.
