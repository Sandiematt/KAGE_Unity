# ADR-0013: Status effects, hazard and projectile hooks, and shades

- Status: Accepted (2026-12-05). Amended 2026-12-22 (SAN-172): breaking a bind spends the whole Rage bar and staggers the binder; no rage art follows. Amended 2026-12-30: Akari fights with rings and uses none of poison, traps, drifting hazards or shades. No other foe did, so they are out of the code. The bind stays, and so do the projectile hooks and the one-director rule. New, and opt-in like the rest: a projectile Kage may parry (`ProjectileDef.parryable`), a cage that only limits where he walks (`Fighter.Cage`), a line of rings that is one window with the fist (`HitWindow.line`), moves in true time (`MoveDef.TrueTime`), and a rule asked before any start of an ability (`AbilityDef.mayStart`).
- Affects: Akari's fight (docs/akari-fans-combat.md). Any later foe that poisons, binds, lays traps or leaves decoys.

## Context

Akari's revised kit needs several things the fight layers (ADR-0007) did not have:

- **Poison:** a timer that refreshes to the longer dose and stops at 1 HP.
- **A bind:** an unguardable, ground-only restraint. Full Rage can break it, and it has a finisher.
- **Traps:** hazards that wait for a fighter to step close, and that leave something behind when they end.
- **Mist:** a hazard that never hits but acts on whoever stands in it.
- **A drifting tornado.**
- **A returning blade:** a projectile that steers, turns harmless, and decides which targets it may hit.
- **Decoys and copies:** things Kage can strike that are not fighters.

Before this, every such behaviour would have been a one-off in the boss's file, written against private fighter state.

## Decision

**Status effects live on `Fighter`** (`Combat/Fighter.Status.cs`). They are off unless a move puts them on.

- `Poison(frames, perTick, by)` refreshes to max(left, new). It ticks every 15 frames and floors at max(1, `healthFloor`). A KO cures it. `PoisonTickCue` is the cue a tick plays.
- `TryBind(by, frames, ended)`:
  - Ground-only. It refuses a downed, launched, thrown, ulting or already-bound fighter.
  - It staggers the fighter for the hold. `HittableBy` is false while bound.
  - `BindTick` eats the input, holds the fighter still, and breaks on full Rage plus Special.
  - It ends as `BindEnd.Expired`, `Broken` or `Cancelled`. A fail-safe (binder KO, the fighter leaving hit-stun, a new round) is `Cancelled`, with no damage.
  - The binder's callback decides the finisher.
  - `StatusTick` runs at the top of `Tick`; `ResetStatus` runs on a new round.

**`HazardDef` gains optional fields.** The defaults keep every existing hazard unchanged.

| Field | Effect |
| --- | --- |
| `tickFrames` | Re-strikes every N frames |
| `drift`, `wallSlack` | Travels along `Hazard.Dir` and stops short of a wall |
| `triggerHalfWidth`, `waitFrames` | Waits for a fighter inside the half-width, else withers |
| `noHit`, `touch` | Never hits; called for each fighter inside |
| `onHit`, `onEnd` | `onEnd` fires only when it ends on its own, never on `Kill` |
| `strikeFollows` | The strike cue rides the hazard |

`Hazard` gains `Dir`, `Tag`, `Struck` and a quiet `Kill()`.

**`ProjectileDef` gains:**

| Field | Effect |
| --- | --- |
| `steer` | Called each tick before the move; may set `Velocity`, `Harmless` or `Kill()` |
| `canHit` | Decides per target whether it may hit |
| `onHit` | Called with the result |
| `ignoreBounds` | Never ends at the stage edge |

`Projectile` gains `SpawnAimed` (any velocity), `Velocity`, `Harmless`, `Tag` and a quiet `Kill()`. A parried or countered projectile is deflected and ends.

**Shades are `IHittable` props with their own hurt circles** (`AkariShade`). They are not fighters.

- Melee, projectile and hazard queries find them through the shared `Hurtbox` layer.
- A blow from the shade owner's team whiffs.
- A broken or dismissed shade turns its circles off at once. Its object is released in the owner's late tick, never while a hit is being resolved.

**A boss's fight-time bookkeeping is one `ILateTick` per boss** (`AkariDirector`):

- one-at-a-time limits and timers;
- cleanup when the boss falls, a phase opens (`PhaseDef.onEnter`) or the owning move is cut short.

Gameplay reactions stay out of event callbacks (ADR-0003). The callbacks only record state, and the director acts in the late tick.

**A style can turn off the shared AI's quick presses** (`FoeStyle.SharedPunish`, an addition to ADR-0012).

- The default is true, and the check comes before each roll, so every existing style rolls exactly as before.
- False turns off four presses:
  - the punish of an opening;
  - the punish out of blockstun;
  - the trade punch;
  - the button answer to a parry when `AfterParry` gives none.
- A foe whose every blow is an ability (Akari) then never presses its weapon family's buttons.

## Consequences

- No other fight changes: all of it is opt-in, and the existing defaults are untouched.
- Poison and the bind are deterministic, on fight frames with no `Random`. Akari's rolls use her own `boss/<id>/akari` stream. Her AI rolls use the style stream (ADR-0012).
- A shade is a snapshot of the rig, not a fighter. It cannot guard, be thrown, or use the shared AI. A future foe that needs real copies needs a fighter spawn path in `FightContext`.
- `Fighter.PoisonTickCue` is global: the last fight that registers it owns the tick's look.
