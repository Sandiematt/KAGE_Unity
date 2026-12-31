"""The One Note, Nagi's ultimate, in five clips because its three silent rings come in any order: each of them begins and ends with the bare bell at the breast (HELD). Then what follows if the note is
sent back, and the two turns of the head by which a player without sound sees whether Nagi has him (nagi.found, nagi.lost). The words of the tables are in nagi_attacks.py."""
from characters.nagi import AXE, GREAT, LONG, MAGIC, SHORT
from characters.nagi_attacks import CROUCH, LOW, RINGS, moments

AREA, SEND = MAGIC+'2H Magic Area Attack 02', MAGIC+'2H Magic Attack 03'
BARE = dict(holds='left', left='fist', right='open', bound=0, iron='bell')
HELD = dict(a=(-64,-8,-10,26), spine=-3, neck=2, chest=32, hips=43, f=13, b=12, r=.97, cord=SHORT, loose=1, swing=-90, round=0, near=0, wind=.12)


def ring(low):
    """One silent ring out of HELD and back into it: 50 frames in nine drawings, the palm on the bronze at the sixth."""
    frames = [1,4,7,11,13,18,21,30,38]
    return moments(frames,{1:{**HELD,'src':(RINGS,102)}, 38:{**HELD,'src':(RINGS,102)}, **low}, kind='palm', strikes=[5], cancel=7, stance='hush', enter=False, settle=False, **BARE)


CLIPS = {
    # The cloth falls off the bell. The iron comes out of the belt and goes back where it was torn from.
    'nagi.oneNote': moments([1,5,10,15,21,26,31,36,41,47,53,60,68], {
        1: dict(LOW,src=(AREA,1),set=0,set_at=26,bound=1,holds='right',left='open',right='fist',iron='belt'),
        10: dict(a=(-70,-50,-30,-20), src=(AREA,14), chest=26, spine=20, cord=16, loose=.5, set=.6, set_at=26, bound=1, f=27, b=30, r=.91),
        15: dict(a=(-50,-44,-46,-40), src=(AREA,22), chest=24, spine=24, cord=SHORT, set=1, set_at=26, bound=1, f=25, b=31, r=.925, holds='left', left='open', right='open', wind=.4),
        21: dict(a=(-100,-60,-110,-40), src=(AREA,30), chest=30, spine=18, set=1, set_at=26, bound=0, f=25, b=31, r=.925, wind=.6),
        26: dict(a=(-96,-50,-60,20), src=(AREA,34), chest=40, spine=14, set=1, set_at=26, bound=0, iron='hand', left='fist', wind=.3),
        31: dict(a=(-70,-40,-40,-30), src=(AREA,38), chest=36, spine=20, set=1, set_at=26, bound=0, f=25, b=31, r=.925),
        36: dict(a=(-52,-44,-50,-46), src=(AREA,42), chest=30, spine=24, set=1, set_at=26, bound=0, iron='bell', left='open'),
        47: dict(a=(-56,-20,-30,0), src=(AREA,51), chest=32, spine=8, set=.5, set_at=26, bound=0, left='fist', f=22, b=19, r=.93),
        68: dict(HELD,src=(RINGS,102),set=0,set_at=26,bound=0)}, kind='burst', strikes=[7], cancel=11, stance='hush', settle=False),
    'nagi.oneNote.low': ring({
        7: dict(a=(-110,0,-26,-26), src=(RINGS,15), chest=40, spine=18, f=22, b=20, r=.915, loose=.3),
        11: dict(a=(-134,24,-26,-40), src=(RINGS,16), chest=46, spine=22, f=25, b=22, r=.90, loose=0),
        13: dict(a=(-136,26,-26,-41), src=(RINGS,16), chest=47, spine=22, f=25, b=22, r=.90, loose=0),
        18: dict(a=(-76,-50,-26,-44), src=(RINGS,18), chest=16, spine=33, f=29, b=25, r=.875, loose=0, swing=-80, near=1, wind=.4),
        21: dict(a=(-74,-48,-26,-44), src=(RINGS,18), chest=15, spine=34, f=29, b=25, r=.875, loose=0, swing=-78, near=1, wind=.4),
        30: dict(near=.3, loose=.6, swing=-88, spine=12)}),
    'nagi.oneNote.mid': ring({
        7: dict(a=(-116,14,-12,20), src=(RINGS,56), chest=46, spine=-4, loose=.3),
        11: dict(a=(-140,36,-6,18), src=(RINGS,56), chest=57, spine=-6, loose=0, f=13, b=14, r=.965),
        13: dict(a=(-142,38,-6,18), src=(RINGS,56), chest=58, spine=-6, loose=0, f=13, b=14, r=.965),
        18: dict(a=(-50,-4,0,8), src=(RINGS,60), chest=8, spine=8, loose=0, swing=-68, near=1, f=19, b=16, r=.94, wind=.5),
        21: dict(a=(-48,-3,0,8), src=(RINGS,60), chest=6, spine=9, loose=0, swing=-64, near=1, f=19, b=16, r=.94, wind=.5),
        30: dict(near=.3, loose=.6, swing=-86)}),
    'nagi.oneNote.high': ring({
        7: dict(a=(-94,26,16,44), src=(RINGS,47), chest=30, spine=-8, loose=.3),
        11: dict(a=(-112,56,34,52), src=(RINGS,50), chest=24, spine=-12, loose=0, f=11, b=10, r=.98),
        13: dict(a=(-114,58,35,53), src=(RINGS,50), chest=24, spine=-12, loose=0, f=11, b=10, r=.98),
        18: dict(a=(-44,34,38,50), src=(RINGS,56), chest=14, spine=-3, loose=0, swing=-72, near=1, f=17, b=14, r=.955, wind=.4),
        21: dict(a=(-42,34,38,50), src=(RINGS,56), chest=14, spine=-2, loose=0, swing=-68, near=1, f=17, b=14, r=.955, wind=.4),
        30: dict(near=.3, loose=.6, swing=-86)}),
    # The bell over everything, and everything into the bell. After it Nagi does not move.
    'nagi.oneNote.note': moments([1,6,12,17,23,34,37,46,55,64,73,82,101,112], {
        1: dict(HELD,src=(SEND,1),bound=0,tuck=1,left='fist',right='open',holds='left',iron='bell'),
        12: dict(a=(56,60,60,64), src=(SEND,12), chest=30, hips=42, spine=-12, neck=4, loose=0, swing=24, f=13, b=13, r=.968, wind=.4),
        17: dict(a=(96,98,92,96), src=(SEND,18), chest=28, hips=42, spine=-18, neck=10, loose=0, swing=70, f=14, b=15, r=.96, wind=.7),
        23: dict(a=(102,104,98,102), src=(SEND,23), chest=28, hips=42, spine=-20, neck=11, loose=0, swing=80, f=14, b=16, r=.955, wind=.5),
        34: dict(a=(-8,-4,-6,2), src=(SEND,34), chest=20, hips=38, spine=20, neck=-6, loose=0, swing=-8, near=.5, f=30, b=31, r=.92, wind=1.),
        37: dict(a=(-10,-6,-8,0), src=(SEND,37), chest=20, hips=38, spine=22, neck=-6, loose=0, swing=-12, near=.5, f=30, b=31, r=.92, wind=1.),
        55: dict(a=(-20,-14,-12,4), src=(SEND,46), chest=22, spine=20, neck=0, loose=.4, swing=-60, near=.5, f=30, b=31, r=.92, wind=.3),
        82: dict(a=(-30,-20,-16,4), src=(SEND,90), chest=24, spine=20, neck=8, loose=1, swing=-90, near=.5, f=30, b=31, r=.92, wind=.1, bound=0, left='fist',right='open',holds='left',iron='bell'),
        101: dict(a=(-120,-120,-30,-10), src=(SEND,101), cord=18, bound=1, left='open',right='fist',holds='right',iron='belt',near=.2,wind=.2),
        112: dict(LOW,src=(SEND,107),bound=1)}, kind='burst', strikes=[5], cancel=11, stance='hush', enter=False),
    # The note has come home.
    'nagi.silenced': moments([1,4,8,13,18,24,30,36,42,48,54,62,72,82], {
        1: dict(a=(20,60,30,70), src=(GREAT+'impact (3)',4), chest=20, hips=36, spine=-14, neck=14, f=16, b=24, r=.93, cord=SHORT, loose=.5, swing=-40, round=0, near=0, wind=-.9, bound=0, set=0, set_at=36, holds='left', left='fist', right='open', iron='bell'),
        8: dict(a=(-30,-10,-20,0), src=(GREAT+'impact (3)',10), chest=24, spine=20, neck=10, f=24, b=26, r=.88, loose=1, swing=-90, wind=-.3, set=.2, set_at=36, bound=0),
        18: dict(a=(-46,-52,-46,-46), src=(CROUCH,28), chest=26, hips=40, spine=36, neck=16, f=24, b=33, r=.945, set=1, set_at=36, wind=.1, bound=0),
        54: dict(a=(-50,-54,-50,-48), src=(CROUCH,31), chest=26, hips=40, spine=40, neck=20, f=24, b=33, r=.945, set=1, set_at=36, wind=.1, bound=0, left='fist', right='open', holds='left', iron='bell'),
        62: dict(a=(-80,-70,-46,-36), src=(CROUCH,26), chest=26, spine=30, set=1, set_at=30, bound=1, f=30, b=26, r=.86, left='open', right='fist', holds='right', iron='belt', cord=SHORT, wind=.2),
        72: dict(a=(-130,-140,-24,-6), src=(CROUCH,18), spine=18, set=.3, set_at=20, bound=1, cord=20),
        82: dict(LOW,src=(CROUCH,17),set=0,set_at=20,bound=1)}, kind='burst', strikes=[1], cancel=11, stance='hush', enter=False),
    # Heard. The head snaps round to him and the open palm points.
    'nagi.found': moments([1,3,5,8,14], {
        1: dict(LOW,src=(AXE+'idle',1),head_yaw=62),
        3: dict(a=(-156,-170,0,4), src=(AXE+'idle',3), head_yaw=0, spine=9, neck=4, chest=40, wind=.7),
        5: dict(a=(-156,-170,3,3), src=(AXE+'idle',5), head_yaw=0, spine=8, neck=4, chest=42, wind=.5),
        14: dict(LOW,src=(AXE+'idle',14),head_yaw=2)}, kind='palm', strikes=[1], cancel=3, stance='hush', enter=False, holds='right', left='open', right='fist'),
    # Lost. The head goes on turning and the palm sinks.
    'nagi.lost': moments([1,5,9,13,17,22,28], {
        1: dict(LOW,src=(AXE+'idle',1),head_yaw=2),
        9: dict(a=(-158,-172,-34,-16), src=(AXE+'idle',9), head_yaw=44, spine=16, neck=12, chest=22, wind=.05),
        17: dict(a=(-158,-172,-40,-22), src=(AXE+'idle',17), head_yaw=66, spine=17, neck=13, chest=20, wind=.05),
        28: dict(LOW,src=(AXE+'idle',28),head_yaw=2)}, kind='palm', strikes=[3], cancel=4, stance='hush', holds='right', left='open', right='fist'),
}
