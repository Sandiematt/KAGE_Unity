"""What Akari's parts share: her blossom and a few flat shapes. Needs Blender, as raikon_parts does. Millimetres.

A flat pattern is x across and z up, as raikon_parts.panel takes it: shapes are [(paint, polygon)], the last one on top.
"""
from math import cos, pi, radians, sin, tau

# One petal, as (share of the radius, radians off its middle): narrow at the heart, broad past the middle, and notched at its tip.
PETAL = [(.10,0),(.34,-.40),(.60,-.56),(.84,-.45),(1.0,-.19),(.87,0),(1.0,.19),(.84,.45),(.60,.56),(.34,.40)]


def polar(cx, cz, r, a):
    return cx+r*cos(a), cz+r*sin(a)


def disc(cx, cz, r, n=12):
    return [polar(cx,cz,r,tau*i/n) for i in range(n)]


def blossom(cx, cz, r, turn=90., petal='sakura', heart='sakuradeep', eye='gold', fine=True):
    """A cherry blossom of five petals as shapes for panel. turn: where its first petal points, degrees.
    fine=False leaves its heart a plain disc, for one so small that a star would be specks at 384 px a cell."""
    shapes = []
    for k in range(5):
        a = radians(turn+72*k)
        shapes.append((petal,[polar(cx,cz,r*q,a+d) for q,d in PETAL]))
    if fine:
        for k in range(5):
            a = radians(turn+72*k)
            shapes.append((heart,[polar(cx,cz,r*q,a+d) for q,d in ((.08,-.6),(.30,-.22),(.52,0),(.30,.22),(.08,.6))]))
    else:
        shapes.append((heart,disc(cx,cz,r*.30,10)))
    shapes.append((eye,disc(cx,cz,r*(.17 if fine else .16),10)))
    return shapes


def outline(cx, cz, r, turn=90.):
    """The outer line of the whole blossom, for a panel of its own: the petals meet a little way out from the heart."""
    points = []
    for k in range(5):
        a = radians(turn+72*k)
        points += [polar(cx,cz,r*q,a+d) for q,d in PETAL[1:]]
    return points
