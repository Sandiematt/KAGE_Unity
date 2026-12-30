"""One sakura petal of the first phase with its notch, half of it in a deeper rose, and a plum edge: everything the Hostess sheds is made of it."""
from rose import *


def build():
    s = Sheet(); petal(s, (0, 0), .92, 0, 0., edge=.042)
    return {'T_AkariSakura01': s.paint(128, 128, 122)}
