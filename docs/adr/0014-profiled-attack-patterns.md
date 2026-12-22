# ADR-0014: Profiled attack patterns

- Status: Implemented (2026-12-13)
- Related: ADR-0002, ADR-0004, ADR-0006, ADR-0008, ADR-0012

## Context

The shared profile picked a single press by distance and improvised links only on a hit. A guarded opener ended the string. Act I road foes without a style could not use a family's mixups. Giving every road foe a style would duplicate the same strings and couple a character's reads to its equipment.

## Decision

Keep the profile's decision clock, aggression, restraint, defence, ability and style priorities. At a shared attack decision, use the equipped move set's pattern book. Iwakudaki is a cleaver in the registry but has its own buttons: give a profiled hammer foe the hammer move set, not the player's style perks. No book, disabled patterns and the legacy profile keep the old table. An empty eligible set in an existing book is a spacing opportunity, not permission to bypass cooldowns.

The family owns the inputs, or the foe with a move set of his own (amended 2026-12-22, SAN-175: `FoeMoves.Book`). The tuning file owns range, level limits, weights, cooldowns, delays and state thresholds. A fighter owns its book, current step, target, timing and cooldowns. Pick in stable book order on the seeded `pattern/<FighterId>` stream. Adding a pattern draw cannot consume a defence, style or crit roll. Cooldowns and waits advance on simulation frames, not wall time or hitstop.

Steps press ordinary frame input relative to current facing. A link waits for a real cancel; a fresh directional press waits for recovery, so a chain cannot steal a throw or low. A hit is a clean hit, a block is contact without a hit, and a whiff is no contact after the last active window. Do not infer a whiff from an empty startup frame or the gap in a multi-hit move. The later press must also respect the scaled minimum reaction time. A changed target, interruption, defensive answer or lost engagement drops the remaining steps. No pending pattern may supply a stale input to a style or boss string.

Use the same corner read as styles and the same pose-based range check as defence. Wake-up timing follows the actual rise, including a quick kip-up, rather than guessing how long the opponent stays down. Where there is no slow standing overhead, a visible jump supplies the wind-up. A throw signals with the existing glint and sound.

## Consequences

This is not a new fighter state or a new hit resolver. The target may move, block, parry, interrupt or escape. Replays with patterns enabled can differ for profiled foes. Disable `attackPatterns` in `ai.json` before constructing the fight for the previous input policy and move selection. The Ronin bypasses the layer regardless of that switch.
