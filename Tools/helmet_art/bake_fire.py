"""Animate the fire in the painted enamel and metal channels of each legendary helmet."""
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

RESOURCES = Path(__file__).resolve().parents[2] / "Assets/Kage/Resources"
MENUS = Path(__file__).resolve().parents[2] / "Assets/Kage/Content/CoreUI"
# Same portrait-space rectangle for the Armory and the head-bone quad.
LEFT, TOP, WIDTH, HEIGHT = 64, 16, 384, 336
CELL = (256, 224)
TAU = 2 * np.pi

# Each surface has its own direction of travel. The contours exclude eyes, scarf,
# tassels and the dark face opening. Source-pixel masks keep the metal outline rigid.
SURFACES = {
    "cinder_fox": [
        # Near and far ear insets.
        ((-.47, -.88), [(214, 38), (307, 143), (319, 179), (275, 158), (223, 138)]),
        ((-.26, -.97), [(328, 62), (379, 158), (375, 183), (313, 143), (313, 115)]),
        # Four swept plate lips run outwards from the flower at the temple.
        ((-.98, -.18), [(239, 152), (249, 181), (225, 197), (165, 201), (146, 168)]),
        ((-.99, .12), [(233, 189), (229, 215), (213, 230), (137, 247), (125, 213), (180, 192)]),
        ((-.94, .34), [(233, 223), (227, 253), (194, 267), (132, 289), (128, 256), (175, 234)]),
        ((-.89, .46), [(233, 253), (228, 282), (163, 313), (158, 296), (178, 269)]),
        ((.88, .48), [(279, 160), (367, 182), (390, 204), (404, 267), (375, 234), (305, 209)]),
        ((0, -1), [(232, 202), (253, 183), (274, 203), (273, 222), (248, 233), (234, 224)]),
    ],
    "ash_dragon": [
        # Segmented horns, flame mane, lower scale fan and the fanged jaw.
        ((-.76, -.65), [(219, 29), (285, 66), (331, 85), (357, 151), (305, 148), (223, 94)]),
        ((-.84, -.54), [(186, 60), (240, 94), (307, 112), (324, 151), (268, 151), (187, 109)]),
        ((-.9, -.43), [(151, 88), (241, 107), (288, 145), (267, 163), (111, 151), (103, 112)]),
        ((-.98, -.16), [(92, 145), (245, 139), (296, 164), (273, 185), (113, 209), (88, 189)]),
        ((-.98, .20), [(88, 208), (234, 172), (258, 191), (225, 212), (145, 251), (84, 262)]),
        ((-.91, .42), [(120, 256), (217, 213), (228, 229), (207, 259), (112, 293)]),
        ((-.84, .54), [(112, 284), (220, 240), (224, 261), (194, 287), (111, 321)]),
        ((-.8, .6), [(136, 307), (215, 264), (224, 279), (205, 305), (136, 340)]),
        ((.85, .53), [(281, 147), (352, 139), (422, 180), (433, 243), (404, 246), (376, 218), (338, 212), (298, 204)]),
        ((0, -1), [(223, 210), (243, 197), (266, 218), (263, 246), (233, 253), (221, 241)]),
    ],
}


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


class HelmetSurface:
    def __init__(self, item):
        portrait = Image.open(MENUS / f"UI/Img/hair_{item}.png").convert("RGBA")
        crop = portrait.crop((LEFT, TOP, LEFT + WIDTH, TOP + HEIGHT))
        rgba = np.asarray(crop, dtype=np.float32) / 255
        r, g, b, alpha = rgba.transpose(2, 0, 1)
        self.y, self.x = np.indices((HEIGHT, WIDTH), dtype=np.float32)
        self.dx = np.zeros_like(r)
        self.dy = np.zeros_like(r)
        self.phase = np.zeros_like(r)
        coverage = np.zeros_like(r)
        for i, ((dx, dy), polygon) in enumerate(SURFACES[item]):
            zone = np.zeros_like(r)
            cv2.fillPoly(zone, [np.array(polygon, np.int32) - (LEFT, TOP)], 1)
            zone = cv2.GaussianBlur(zone, (0, 0), 1.6)
            self.dx += dx * zone
            self.dy += dy * zone
            self.phase += (i * .19) * zone
            coverage += zone
        divisor = np.maximum(coverage, .001)
        self.dx /= divisor
        self.dy /= divisor
        self.phase /= divisor
        # Fuel follows existing vermilion enamel and amber grooves. Black lacquer,
        # pale reflections and transparent space have no animated emission.
        self.fuel = smooth(.12, .53, r - b) * smooth(.17, .63, r)
        self.mask = alpha * smooth(.03, .65, coverage) * self.fuel
        self.heat = np.clip(.56 * r + .46 * g - .30 * b, 0, 1)

    def frame(self, cycle):
        x, y, dx, dy = self.x, self.y, self.dx, self.dy
        along = x * dx + y * dy
        across = -x * dy + y * dx
        # Periodic advection bends the painted tongues inside their own plate;
        # neighbouring plates reach peak heat at different times.
        phase = TAU * (along / 58 - cycle + self.phase)
        curl = np.sin(phase + 1.65 * np.sin(across / 10 + TAU * cycle))
        ripple = np.sin(2 * phase - across / 9)
        travel = 4.4 * np.sin(phase) + 2.4 * ripple
        bend = 3.1 * curl + 1.5 * np.sin(across / 6 - TAU * cycle)
        source_x = (x - travel * dx + bend * dy).astype(np.float32)
        source_y = (y - travel * dy - bend * dx).astype(np.float32)
        advected = cv2.remap(self.heat, source_x, source_y, cv2.INTER_LINEAR)
        heat = np.clip(.30 * self.heat + .70 * advected + .20 * curl + .06 * ripple, 0, 1)
        # Moving orange bodies, honey-gold edges and short near-white cores.
        stops = [0, .25, .50, .68, .86, 1]
        colors = [(115, 12, 17), (192, 28, 12), (250, 67, 6),
                  (255, 126, 13), (255, 205, 51), (255, 244, 149)]
        channels = [np.interp(heat, stops, component) for component in zip(*colors)]
        opacity = 255 * self.mask * (.34 + .64 * smooth(.17, .76, heat))
        cell = np.dstack((*channels, opacity)).astype(np.uint8)
        return Image.fromarray(cell).resize(CELL, Image.Resampling.LANCZOS)


def main():
    for item in SURFACES:
        surface = HelmetSurface(item)
        atlas = Image.new("RGBA", (8 * CELL[0], 4 * CELL[1]))
        for i in range(32):
            atlas.paste(surface.frame(i / 32), (i % 8 * CELL[0], i // 8 * CELL[1]))
        atlas.save(RESOURCES / f"Art/Fire_{item}.png")


if __name__ == "__main__":
    main()
