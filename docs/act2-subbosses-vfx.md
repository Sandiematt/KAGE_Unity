# Act II sub-bosses: a restrained VFX pass

Akari is Act II's visual ceiling. Her layered fan blooms, dense petal bursts and arena-scale effects stay hers for the finale. Tsugumi, Sayo and Kasane each get **one motif** that reads at gameplay distance. They use no petals, no Akari palette, no Effekseer gusts or fractures, and no arena rings.

Code: `Assets/Kage/Scripts/VFX/SubBoss/Vfx.ActTwoKit.cs` (shared), `Vfx.Tsugumi.cs`, `Vfx.Sayo.cs`, `Vfx.Kasane.cs`. The cues are registered in each `*Abilities.cs`. The motif effects follow the fighter's **move clock** (`Fighter.MoveTime`), so they hold through hit-stop, follow a sped-up phase, and stop when the move is cut short.

None of the three sub-bosses' moves opens a trail window (`FxKind.TrailBlade`), so their combat looks have no blade trail. Sayo's arc and Kasane's weight streak are drawn by their motifs.

## Tsugumi: Courier's Fan

| Element | When | What |
|---|---|---|
| Hand glint | From the tell (f9) to each release | A small rose-gold four-point glint rides the throwing hand. It builds from the tell into the first release, then over the last 8 frames before the second and third, and goes out on each release frame. Its height is the throw's height. |
| Kunai trail | While each kunai flies | A 0.42 m tapered rose-gold streak with a pale core behind the grip. The three kunai leave 1.8 m and 3.1 m apart, so the trails never meet. |
| Low marker | The low kunai only | A faint rose-gold line on the floor under its trail. |
| Other tells | Step, Dash Cut, Rising Knife, Return to Sender | The same glint, once, on the knife. |

The release frames come from the move (`projectileFrame`, `extraThrows`). The fan's contact cue draws nothing. A kunai's hit already reaches `TsugumiLook`, so a contact cue would have played the hit twice, and played it on a guarded kunai too.

## Sayo: Slow Hand

| Element | When | What |
|---|---|---|
| Held line | Slow Hand f4 to beat−4 | A thin indigo line along the kodachi with a pale core, held through the windup. |
| One arc | beat−4 to beat+2 | The blade's outer edge traces one crescent of at most 110°. It fades over 0.12 s and outlasts an overhead that takes over on contact. Each recorded step swings round the guard. |
| Overhead warning | Overhead f1 to beat−4 | A red glint and a soft red glow on the raised hands. Unguardable red, from the three-colour rule. |

Her other cuts draw nothing beyond a thin indigo contact nick.

## Kasane: Ledger Chain

| Element | When | What |
|---|---|---|
| Weight accent | Cast windup (cue f1) to the chain's return | A white-hot point on the weight with a warm glow and a streak along its path. It is capped at 0.6 m (0.45 m for the flick). This is the brightest thing in his fight. |
| Full cast | Windup | The turn overhead traces a faint circle round the hand. The circle closes 3 frames before the release, then the point pulses. |
| Quick flick | Windup | No circle. A small point and a short pulse. |
| Ledger stamp | Reap f0 (a confirmed catch) | One small (0.24 m) crimson square seal pressed on the caught fighter's chest. It is gone by the reap's frame cut−6. This is the only crimson in his kit. |
| Sickle | Reap f3 to the cut | A thin line held on the sickle's blade, then one short arc over the reap. The line excludes the chain extension. |

The weight's accent ends when the catch starts the reap, so attention moves to the stamp and then the sickle.

## Shared rules

- **Contacts.** A small glint in the motif colour, a short nick, and 2–6 sparks. The shared `Star` burns white, so `MotifGlint` keeps the colour.
- **Presence.** Nothing in phase 1. In phase 2, an occasional faint mote or hairline.
- **Phase 2 entry.** One ring under 1 m and a glint.
- **Brightness.** Bodies stay near or below 1.0 under bloom (threshold 0.92) so the hue survives. Only the cores go hot.
- **Budget.** At most 8 effects and 24 particles alive at once. No petal system is ever made. Every effect has ended within a second of its move.

## Verification

- `ActTwoSubBossVfxTests` plays each motif on its real move in a headless fight through `ActTwoMotifRun`. It checks the glint heights in order (high, mid, low), one trail per kunai, and the floor marker on the low kunai only. It checks the held line, the arc, and the warning on the hands, and that the warning goes out before the cut. It checks the full cast's circle against the flick's point, one stamp on the caught fighter that is gone before the cut, the accent stopping at the catch, and the sickle line staying off the chain. It also checks the budget, no petals, and that nothing hangs.
- `ActTwoMotifReviewRender` (explicit) writes close and gameplay-distance sheets (orthographic size 2.6, half 1080p) to `Temp/act2-motifs`. The sheets have no bloom, so anything over 1 shows as flat white. The author has looked at them; no independent review has been done.
