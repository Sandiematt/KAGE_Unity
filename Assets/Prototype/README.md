# Prototype

Open [Prototype.unity](Prototype.unity) directly and press Play. Both fighters idle until the first movement or combat command. A landscape Game view close to 2:1 matches the supplied recording.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Run | A / D or left / right | Full stick or D-pad |
| Walk | Hold left Ctrl while moving | Partial stick |
| Jump | W or up | South |
| Sword cut | J | West |
| Guard | K | Left shoulder |
| Dodge roll | Space or left Shift | East |
| Restart | R | Start |
| Toggle input reminder | F1 | |

Hold attack to chain a descending cut, reverse cut and two-handed rising cut. Attack after jumping to spin in the air. Hold guard for reduced damage or raise it within four 30 fps frames of contact to parry. Without a direction, a dodge rolls away from Kozaru. His landing mark tracks Kage briefly, then locks. Escape the red circle before he returns.

## Animation and rendering

The recording and the supplied drawing of Kage were the only visual references. All artwork is drawn in code. The scene has one camera with a Prototype component and a local material. It creates an unsaved dynamic mesh for the arena, characters, effects and HUD. The only texture sampled is Unity's built-in font for the labels. No existing game assets, input actions, scene loaders or changes to build settings are required.

- [Duel.cs](Runtime/Duel.cs) runs the encounter at 120 Hz. It queues input, advances attack windows, handles collision, guard and stagger, and controls Kozaru's rush, staff strike and vault.
- [Poses.cs](Runtime/Poses.cs) contains the hand-keyed poses. Coordinates are in source pixels. Timings count frames at 30 fps, with four simulation steps per frame.
- [Skeleton.cs](Runtime/Skeleton.cs) solves articulated arms and legs, foot contacts, weapon grips, twists and planted staff positions. Six independently constrained chains drive hair, fabric and coat movement. The rig is code-driven. It has no Animator clips to edit.
- [Figure.cs](Runtime/Figure.cs) and [Portraits.cs](Runtime/Portraits.cs) draw the layered clothing, equipment, faces, limbs and HUD portraits from lines, polygons and variable-width strokes. Limb space follows a pair of solved joints.
- [Effects.cs](Runtime/Effects.cs) interpolates successive weapon samples to build short ribbons. The simulation tests the swept weapon against the opposing body and raised guard. The active pose and trail history pause together on impact.
- [Grove.cs](Runtime/Grove.cs) draws the forest, snow, ropes and distant swordsmen. [Stage.cs](Runtime/Stage.cs) composes the parallax layers, camera, snow, fighters and HUD.

## Motion study

The supplied clip has 1,021 frames at 30 fps. The table uses zero-based frame numbers. Attack spacing, recovery and defense adapt to player input. The guard, parry, walking and defeat poses involve additional interpretation. The hero keeps the dark silhouette, red scarf, white eye, long hair, split coat and katana of the supplied illustration.

| Recording frames | Movement cue | Prototype |
| --- | --- | --- |
| 529–559 | Low finish, high reverse arc, arm rises at 545–546 and contact holds at 547–551 | Alternate grip paths, torso twist, landing compression and hit stop |
| 576–600 | Weight on rear leg, then rising reach and recovery | Two-handed finisher with a deeper coil and a warm trailing edge |
| 609–641 | Compact tumble through the shoulder rush | Directional roll with a tucked middle and a forward catch step |
| 686–713 | Extended lead step and high trailing heel | Distance-driven gait with an airborne interval at speed |
| 739–800 | Low coil, raised grip, pole plant, inversion and folded-leg hover | Local vault frame 0 begins the coil, 31 locks the tip, 38 starts the turn and 60 reaches hover |
| 816–835 | Elliptical red trail and turning torso | Projected spinning blade, with separate front and back passes |
| 901–923 | Circular re-entry, ground contact at 911 and a burst that separates into embers | Re-entry at local frame 162, landing at 172 and a vulnerable recovery |

Run the Edit Mode assembly **InkDuel.Tests** in Unity's Test Runner. Tests cover movement, contacts, attack chains, defense, victory, defeat, foot planting, blade history, the staff anchor and hit stop.
