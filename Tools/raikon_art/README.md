# Raikon’s gloves

[Gauntlet.png](Gauntlet.png) is the transparent design generated with the built-in image generator using [Raikon.png](original/Raikon.png) as the reference. [Gauntlet.svg](Gauntlet.svg) is the editable flat-colour tracing.

The rig cutter reads the same 44 polygons from `regions.Gauntlet.underpaint` in [rig.json](rig.json). Its empty `poly` keeps the old fingers, the apron and the red grip out of the new glove. The original `FistF` and `HandN` masks are still needed to separate the other pieces. When editing the SVG, copy its polygon points and corresponding palette tones into the underpaint in draw order.

The wrist at (348, 625) and grip at (346, 663) are in the original SVG coordinate system. The far hand mirrors the glove across that axis and maps it from HandF to Sword. The near hand maps to the HandN pivot and fist point in KageModel reference pixels.

With the heavy tachi equipped, [RaikonArms](../../Assets/Kage/Scripts/Character/PartSets/RaikonArms.cs) positions the six arm meshes after the combat pose is applied. The far hand stays on the sword pivot. The near hand grips toward the pommel, to the right of the lead hand during a left-facing horizontal cut. This reverses with facing. On a reverse strike that takes the pommel out of reach, the near hand releases into guard. During Static Palm the sword draws behind the punching arm and the returning fist passes below the lead hand to regain its grip. The arm mounts preserve the glove size and leave the combat bones unchanged.

Rebuild from the project root with `python Tools/svg_art/svg_rig.py Tools/raikon_art/rig.json`. Run `RaikonSvgTests` in Unity Edit Mode to check the cut, grip, sorting and joint coverage.

## Gameplay review

Open [the frame viewer](../../Screenshots/review/raikon-gameplay/review.html) alongside its MP4. The chapter selector jumps to each attack. Use the arrow keys or the frame buttons while paused. The video frame index starts at zero. The move frame can repeat during hit-stop or advance by more than one at the boss's phase speed.

Run the explicit PlayMode test `Kage.Tests.RaikonGameplayTests.Capture` with graphics enabled to record a new pass in `Logs/raikon-gameplay`. It stages the attacks using the normal combat clock on the Gate Bridge with a scripted Kage, and saves a JPEG for each rendered frame, the move log, and the per-part camera transforms. The gallery uses the gameplay camera without menus, HUD or audio. The optional miss runs start farther away so contact follow-ups and early landings do not hide the recovery.

The [frame audit](../../Screenshots/review/raikon-gameplay/frame-audit.csv) checks the projected outlines of the rigid parts before combat effects and the opponent are drawn over them. Glove intersection and glove-on-steel use convex hulls. The forearm columns estimate the fraction of one shape covered by another in projection, independent of draw order. Crossing a sleeve during a turn is normal. The hilt stays visible during Sheathe Cross, leaves with the thrown weapon during Arc Anchor, and vanishes with the fighter during Zenith Guillotine.

## Image prompt

Use case: stylized-concept
Asset type: single isolated replacement hand for the reference samurai's articulated 2D SVG rig.
Draw ONLY a complete closed sword-gripping gauntlet, in side view, wrist at top center, fist directly below. Match the reference character's near glove with its angular black lacquer hand plate, thin crimson bevel and pointed chevron, graphite highlights, dark articulated fingers and red rim light. Show a narrow red cuff across the top, a dark wrist, a visible thumb curling in from the left, four curled knuckles across the bottom, clear ink separations. Pose as if gripping a horizontal handle hidden inside the fist. Omit weapon and handle completely, no hole, no arm, no other body parts. Compact strong silhouette. Orthographic 2D game art, bold clean flat cel-shaded vector-like shapes, very limited colors, no gradients, no shadow. Centered, isolated on transparent background with padding. No text.
