# Akari's Memory Blade outfit

[Compare the three phases](../../Screenshots/act2-redesign/akari-memory-blade.png) · [Combat guard](../../Screenshots/act2-redesign/akari-memory-guard.png) · [Wind and motion](../../Screenshots/act2-redesign/akari-memory-motion.mp4)

The fight uses the 2D sprite bones and weights from `Akari.psb`. [MemoryBlade.svg](original/MemoryBlade.svg) supplies ten pieces mounted on the painted head, waist and upper arm. The older `original/Akari.svg` and `rig.json` belong to the web rig used by comparison tests.

| Phase | Outfit | Pink aura |
| --- | --- | --- |
| I | Small horns and the short painted skirt | Rising petals and one star |
| II | Curved horns, a hair lock, train, crimson sash, sleeve bow and tassel | Blossoms on a thin ring |
| III | A second long lock and brocade panel, with torn silk replacing the sash | A taller star and curling flames |

Requiem keeps the third outfit and adds its ritual effects. `AkariPsbMotion.DressForPhase` switches the layers. `AkariAura` follows the painted eye and reads the same wind and swing gusts as the cloth.

## Editing the outfit

1. Keep each piece inside its region in [memory.json](memory.json). A `pin` maps a point on the SVG sheet to the sprite rig's bind pose. When moving a cloth or hair pin, update its matching sheet coordinates in `AkariPartSet.Ties` so the seam stays fixed.
2. From the project root, rebuild the resource with Python, NumPy and OpenCV.

   ```sh
   python Tools/svg_art/svg_rig.py Tools/akari_art/memory.json
   ```

3. Keep `Assets/Kage/Resources/Art/SvgRig/AkariMemory.txt` with the source changes. Run the Unity Edit Mode fixtures `AkariPsbRigTests` and `AkariConceptTests` to check the source hash, joints, wind, ground contact, phase changes and aura.

The phase wind is set in `Character/Roster/Akari.cs`. The heavier train and brocade use smaller wind responses in `AkariPartSet.BuildPsb`. Adjust these locally to preserve Raikon's motion.
