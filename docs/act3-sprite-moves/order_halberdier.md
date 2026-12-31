# Order Halberdier · Archive Pike

A tall, narrow soldier under one iron fin, raked back from the brow like the end tile of a gate's ridge. A long back plate slopes away from the spine, above two separate black skirt panels. One yellow pin in the helmet, a bone rim, a black face and white eyes. His halberd has a long spike, a broad hanging edge and a short hook on the opposite side.

## Drill

Frames count from zero at 60 Hz. Damage precedes the road multiplier. Each strike starts on the exposure shown and runs through the next.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `halberd.thrust` Long Measure | 52 | 20–25 | 5 | mid 10 | Point drops level and both fists pull back. Slip under the point and stay inside. |
| `halberd.sweep` Clear the Road | 60 | 24–30 | 6 | mid 11 | The head swings out of sight behind his shoulder. Block the wide return or jump it. |
| `halberd.chop` Split the Stone | 68 | 28–34 | 7 | overhead 15 | Both arms rise. Roll through, then punish while the edge is down. |
| `halberd.rise` Hook the Step | 56 | 20–27 | 5 | mid 12 | Blade dips beside his boot. He stays on the lower floor and hooks upward through a ledge. Move away from the lip. |
| `halberd.butt` Ferrule | 40 | 16–21 | 4 | mid 7, and shoves | The spike turns away. Block the iron shoe of the shaft and take the next turn. |
| `halberd.inside` Double Knock | 64 | 16–21, 40–45 | 4, 10 | mid 5, mid 8 | Two short checks. The first gives room to guard the second. |

## Movement

Use Polearm’s `Bayonet Stab` f12–56 for the point and a shortened, reversed grip for Ferrule. Take the sweep, overhead and lift from Pro Melee Axe Pack’s `standing melee attack horizontal`, `downward` and `backhand`. Blend into the low backhand from the downward stroke. Keep both boots planted and carry force through the trunk and the long lever. Cut Double Knock from two pieces of Ferrule.

He gives ground when crowded. Only the outer part of the halberd cuts. He has neither armour against interruption nor a quick cancel out of a miss.

## Contact in the packed set

Measurements use the 384 px sprites, the bind pivots of `KageModel.Skeleton` and an offline reproduction of `Pose.Limb2`. Reach is measured from the root before the defender’s radius. Gap is reach minus the farthest drawn contact at the two live exposure starts. A negative gap leaves the boots in place because the sprite needs no push forward. The error column compares both axes on every live frame. These figures still need a check in Unity.

| Blow | Reach (m) | Drawn (m) | Gap (m) | Largest error (m) | Drawings/s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Long Measure | 2.862 | 2.911 | −0.050 | 0.074 | 47.31 |
| Clear the Road | 2.724 | 2.749 | −0.025 | 0.061 | 46.00 |
| Split the Stone | 2.739 | 2.775 | −0.035 | 0.120 | 45.88 |
| Hook the Step | 1.819 | 1.855 | −0.037 | 0.109 | 45.00 |
| Ferrule | 0.910 | 0.933 | −0.023 | 0.051 | 48.00 |
| Double Knock, both hits | 0.910 | 0.933 | −0.023 | 0.051 | 47.81 |

Hook the Step reaches 3.330 m above his feet before its 0.14 m radius. The ledge AI uses `LedgeWay.Knocks` and can find the rising cut through up and sword. The Halberdier counts as an elite for finishers and group positions while remaining open to interruption.

## Repacking

Render with `--character OrderHalberdier` and `KAGE_SAMPLES=8`. Stage outside Assets using `KAGE_DEST` and run `pack.py --character OrderHalberdier --exposures --export`. Use the [Fortress Guard half-scale pass](order_guard.md#repacking) with `order_halberdier_anims.json` as the source. Preserve every attack drawing. Copy the 19 PNGs and manifest to `Assets/Kage/Art/Sprites/Roster/OrderHalberdier`.

Double Knock takes exposures 0–7 and 2–9 from Ferrule, for 51 drawings in 64 frames. It needs no additional sheet. The 527 packed images use 50.80 MiB in BC7 or 22.64 MiB in ASTC 6×6.
