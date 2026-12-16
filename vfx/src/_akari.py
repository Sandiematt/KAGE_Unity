"""Solid lacquer bands for the side-on Unity camera. The leading edge stays sharp as the tail catches it."""
from vfxkit.primitives import slash_arc


def lacquer(name, color, radius, width, **options):
    band = slash_arc(name, color, radius, width, **options)
    for field in ('texture', 'alpha_texture', 'cutoff', 'alpha_scroll'):
        band.pop(field, None)
    band['ring'].update(center_ratio=.8, angle_fade=[42, 14],
                        outer_color=[255, 210, 235, 255],
                        inner_color=[123, 0, 45, 0])
    return band
