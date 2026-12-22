"""Locomotion, defence and reactions."""
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
# 'death (2)': to the knees, then face down. 97 lies flattest. Later frames lift off the deck.
DEATH = [13, 29, 45, 53, 69, 85, 93, 95, 97]
ROLL = [3, 15, 23, 29, 34, 38, 43, 54, 63]

CLIPS = {
    # Source 55..75 turns the chest over the blade. Skip it: the poses either side match.
    'Idle': dict(source=SHIELD+'idle', frames=[1,13,26,39,50,79,90,101], blade=[40,41,42,43,43,42,41,40],
                 loop=True, fps=12, cancel=0, blend=[4],
                 stand=dict(front=11.5, back=15, reach=.985), bend=dict(LeftForeArm=60)),
    # Source 1..22 is one cycle. Exposures half a cycle apart mirror each other.
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], blade=[25,21,19,23,25,21,19,23],
                loop=True, cancel=0),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], blade=[24,25,26,27,27,26,25,24],
                   loop=True, fps=12, cancel=0),
    # Physics gives the height, so the tuck stays on the deck line here.
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], blade=[35,42,50,45,38,32,38], cancel=1),
    'Roll': dict(source='Stand To Roll', frames=ROLL, head='free',
                 ground=['natural' if 21<=f<=42 else 'foot' for f in ROLL], cancel=7, settle=True),
    # The sword hand stays low and back. Above 33 degrees the chest hides the blade, so it
    # crosses flat and ends past the raised left forearm.
    'Guard': dict(source=SHIELD+'block idle', frames=[1,8,15,22,29,36], blade=[27,28,29,29,28,27],
                  loop=True, fps=12, cancel=0, stand=dict(front=14, back=16, reach=.95)),
    # One exposure snaps past the guard line to deflect, then settles across the chest.
    'Parry': dict(source=SHIELD+'block', frames=[1,15,16,18,11,6], blade=[40,62,32,28,30,36], cancel=3,
                  stand=dict(front=14, back=16, reach=.95)),
    # 'impact (3)' staggers from the idle stance. The shield impact barely recoils.
    'Hit': dict(source=SHIELD+'impact (3)', frames=[9,11,13,16,19,26], blade=[18,24,30,36,40,40], cancel=4, settle=True),
    # The blade trails, drops to the knees and comes to rest along the deck.
    'Death': dict(source=SHIELD+'death (2)', frames=DEATH, blade=[35,25,6,-6,-13,-12,-2,1,3],
                  ground=['foot' if f<49 else 'body' for f in DEATH]),
}
