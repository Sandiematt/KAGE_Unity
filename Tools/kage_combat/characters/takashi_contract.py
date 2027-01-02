"""What every move of Takashi's is, once, for everybody who works on him: the drawings (takashi_*.py), the fight (TakashiMoves.cs, TakashiAbilities*.cs) and the effects go by it.

  py Tools/kage_combat/characters/takashi_contract.py          writes takashi_reach.json and the tables of docs/act3-sprite-moves/takashi.md, and checks the C# against this table

A frame is the move's own, 60 a second at speed 1. His phases play them at SPEED. An exposure of a clip table is two of them (30 a second).

  M(name, total, hits, step, beats, takes, kind)
    hits   (from, to, level, damage, point, reach, height): reach is metres ahead of where his feet are on that frame, height metres over the deck, both as the game measures (body scale in them)
    step   what the game carries him, (from, to, metres). The drawing stays where it is: it does not travel by itself
    beats  frames that must be seen in the drawing though no blow of his own lands on them. A move without hits is spread evenly over its clip, so exposure n is frame 2n
    takes  the Combat Library takes it has to be made of. Those under Takashi/ are the owner's list: each of the 29 is used at least once
"""
import json
import re
import sys
from pathlib import Path

SPEED = dict(one=1.10, flow=1.14, susanoo=1.06, domain=1.18)        # PhaseDef.moveRateMul of each
STANCE = dict(one=None, flow='drawn', susanoo='susanoo', domain='domain')
T, S, D = 'Takashi/', 'Takashi/Susanoo/', 'Takashi/Domain Expansion Cast/'
GS, SS, AXE, MAGIC = 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield ', 'Pro Melee Axe Pack/standing ', 'Pro Magic Pack/Standing '


def M(name, total, hits=(), step=(), beats=None, takes=(), true=False):
    return dict(name=name, total=total, hits=list(hits), step=list(step), beats=beats or {}, takes=list(takes), true=true)


MOVES = dict(
    # ================================================================ Phase I-A, The Silent War Hero: bare hands, the sword asleep at his hip
    one={
        'takashi.flurry': M('War-Hero Flurry',56,[(15,18,'High',5,'FistN',.80,1.42),(25,28,'Mid',6,'FistF',.80,1.12)],[(8,16,.30),(20,26,.25)],takes=[T+'Body Jab Cross']),
        'takashi.collarbone': M('Iron Collarbone',52,[(17,20,'High',8,'Elbow',.58,1.52)],[(9,17,.26)],takes=[T+'Illegal Elbow Punch']),
        'takashi.ribBreaker': M('Rib Breaker',54,[(17,21,'Mid',7,'Knee',.58,1.02)],[(8,17,.30)],takes=[T+'Illegal Knee']),
        'takashi.clinch': M('Silent War Clinch',116,[(21,24,'Mid',4,'Knee',.58,.98),(42,45,'Mid',5,'Knee',.58,.98),(72,77,'High',9,'FistF',.62,1.95)],[(8,20,.42),(60,71,.16)],takes=[T+'Knee Jabs To Uppercut']),
        'takashi.headbutt': M("Father's Verdict",66,[(24,28,'Overhead',10,'Head',.62,1.50)],[(12,24,.36)],takes=[T+'Headbutt']),
        'takashi.shoulder': M('Armoured Shoulder Check',60,[(19,27,'Mid',5,'Shoulder',.52,1.28)],[(10,27,1.15)],takes=[T+'Body Block',SS+'run (2)']),
        'takashi.gateKicker': M('Gate-Kicker',58,[(18,22,'Mid',9,'Foot',1.30,1.42)],[(9,18,.36)],takes=[T+'Side Kick']),
        'takashi.crescent': M('Crescent Whip',68,[(22,27,'Overhead',9,'Foot',1.00,1.85)],[(10,22,.24)],takes=[T+'Inside Crescent Kick']),
        'takashi.whirlwind': M('Whirlwind Advance',88,[(20,23,'High',4,'Foot',1.25,1.25),(31,34,'High',4,'Foot',1.25,1.25),(42,45,'Mid',4,'Foot',1.25,1.25),(54,58,'Mid',7,'Foot',1.25,1.20)],[(14,58,2.50)],
                               beats={14:'off the deck',60:'down again'},takes=[T+'Hurricane Kick','Capoeira/chapa giratoria 2']),
        'takashi.snapKick': M('Snap Kick',48,[(15,18,'Mid',6,'Foot',1.20,.95)],[(7,15,.18)],takes=[T+'Mma Kick']),
        'takashi.reaping': M('Reaping Floor',62,[(19,23,'Low',7,'Foot',.80,.20)],[(9,19,.30)],takes=[T+'Leg Sweep']),
        'takashi.grip': M("The Sovereign's Grip",132,step=[(12,24,.40)],beats={10:'the red and gold glint, his open hand out',22:'his hand closes on a throat .72 m ahead and 1.45 m up, until 27',52:'Kage held over his head at arm\'s length',92:'down with him',98:'he strikes the deck'},
                          takes=[T+'Superhuman Choke Lift']),
        'takashi.oldHeel': M("Old Master's Heel",66,[(24,29,'High',9,'Foot',1.25,1.58)],[(8,24,.40)],takes=['Capoeira/meia lua de compasso','Capoeira/martelo 2']),
        'takashi.flyingKnee': M('The Long Knee',74,[(25,29,'Mid',8,'Knee',.60,1.20),(42,46,'High',6,'FistF',.82,1.40)],[(10,29,1.90),(36,43,.25)],takes=['Unarmed/Flying Knee Punch Combo']),
        'takashi.backFlip': M('Over and Under',88,[(44,49,'Mid',10,'FistF',.68,1.90)],[(5,26,-1.10),(32,44,1.25)],beats={5:'he goes over backwards',26:'he lands and is low'},takes=['Unarmed/Back Flip To Uppercut']),
        'takashi.openHand': M('The Open Hand',62,beats={5:'both open hands up before him: a counter stance until 36'},takes=[SS+'block idle',T+'Body Block']),
        'takashi.shoulderThrow': M('Whose Son',96,step=[(3,9,.25)],beats={8:'his hands are on Kage .7 m ahead',26:'Kage over his shoulder',36:'he strikes the deck .8 m ahead'},takes=['Bosses/Flying Shoulder Throw']),
    },
    # ================================================================ Phase I-B, The Master's Flow: the ring-guard sword and the same hands
    flow={
        'takashi.unsheathe': M('The Draw',96,beats={6:'his hand on the grip',30:'the blade starts to leave the scabbard',44:'it is out: the ring of the shock',60:'it points at Kage'},takes=[T+'Withdrawing Sword']),
        'takashi.masterCut': M("Master's Cuts",90,[(18,22,'Mid',8,'Blade',2.45,1.25),(40,44,'Mid',9,'Blade',2.50,1.15)],[(8,18,.28),(30,40,.34)],takes=[T+'Stable Sword Inward Slash',T+'Stable Sword Outward Slash']),
        'takashi.iaiFlash': M('Flash-Draw',96,[(32,37,'Mid',12,'Blade',2.45,1.10)],[(24,35,3.40)],beats={2:'low, the sword home again, his hand on the grip',20:'the ring glints'},takes=[T+'Withdrawing Sword',MAGIC+'Sprint Forward']),
        'takashi.zanshin': M('Zanshin',92,beats={22:'the back of the blade runs over the mouth of the scabbard',40:'the click',46:'the counter stance, hand on the grip, until 76'},takes=[T+'Sheathing Sword']),
        'takashi.sheathCounter': M('What the Sheath Keeps',72,[(14,19,'Mid',12,'Blade',2.45,1.20)],[(6,14,.45)],takes=[T+'Withdrawing Sword','Pro Sword and Shield Pack/draw sword 2']),
        'takashi.eclipseCleave': M('Eclipse Cleave',108,[(22,28,'Mid',7,'Blade',2.35,1.25),(38,43,'High',7,'Blade',2.30,1.55),(60,66,'Overhead',13,'Blade',2.35,.65)],[(10,60,2.40)],takes=[T+'Great Sword High Spin Attack']),
        'takashi.kickDraw': M('Gate, then Edge',102,[(18,22,'Mid',6,'Foot',1.30,1.42),(48,53,'Mid',11,'Blade',2.45,1.15)],[(9,18,.30),(36,48,.60)],takes=[T+'Side Kick',T+'Withdrawing Sword']),
        'takashi.elbowTurn': M('Bone, then Steel',98,[(17,20,'High',5,'Elbow',.58,1.52),(42,48,'Mid',11,'Blade',2.35,1.20)],[(9,17,.24),(28,42,.30)],takes=[T+'Illegal Elbow Punch',SS+'attack (2)',AXE+'melee attack 360 high']),
        'takashi.reapAndFall': M('Reap and Fall',108,[(19,23,'Low',6,'Foot',.80,.20),(56,62,'Overhead',13,'Blade',2.35,.60)],[(9,19,.28),(40,56,.40)],takes=[T+'Leg Sweep',GS+'slash']),
        'takashi.whirlwindFall': M('Whirlwind, then the Fall',110,[(20,23,'High',4,'Foot',1.25,1.25),(32,35,'High',4,'Foot',1.25,1.25),(60,66,'Overhead',12,'Blade',2.30,.70)],[(14,56,2.50)],beats={14:'off the deck',54:'down, and the blade comes with him'},
                                   takes=[T+'Hurricane Kick',GS+'slash']),
        'takashi.risingCut': M('Heaven Cut',72,[(19,25,'Mid',10,'Blade',1.55,2.55)],[(8,18,.14)],takes=[GS+'slash (2)',SS+'slash (3)']),
        'takashi.lowCut': M('Under the River',84,[(23,31,'Low',9,'Blade',2.40,.28)],[(12,31,1.50)],takes=[GS+'slide attack']),
        'takashi.lungeThrust': M('The Long Lesson',96,[(24,29,'Mid',10,'Blade',2.75,1.20),(46,51,'Mid',8,'Blade',2.45,1.20)],[(14,26,1.10),(38,46,.20)],takes=['Agile/Thrust Slash']),
        'takashi.pommel': M('The Ring',56,[(17,21,'Mid',4,'Hilt',.85,1.35)],[(8,17,.30)],takes=[GS+'attack']),
        'takashi.leapExecution': M('The Last Form',110,[(42,48,'Overhead',15,'Blade',2.30,.60)],[(16,42,2.60)],beats={16:'off the deck, the sword over his head',40:'down'},takes=[SS+'attack',AXE+'melee run jump attack']),
    },
    # ================================================================ Phase II, The Echo Susanoo: he stands inside it. His own sword is asleep again, so he also has the bare hands of phase I-A.
    # The great blows are the Susanoo's (TakashiSusanoo.cs, hazards): beats say when they fall.
    susanoo={
        'takashi.awakening': M('Kagami-Susanoo',150,beats={20:'he folds together',62:'thrown open: the Susanoo bursts out round him',100:'the roar ends',132:'he stands in it'},takes=[S+'Mutant Roaring'],true=True),
        'takashi.sovereignPressure': M('Sovereign Pressure',88,beats={20:'both fists come in',34:'flexed: the burst, until 42'},takes=[S+'Mutant Flexing Muscles']),
        'takashi.tsunami': M('Tidal Tsunami Cleave',128,beats={6:'he winds up and the great blade goes back',28:'the swell of light gathers on it: 26 frames of warning',54:'the sweep, until 62',70:'spent'},takes=[S+'Heavy Weapon Swing']),
        'takashi.titanGauntlet': M('Titan Gauntlet',112,[(18,22,'Mid',5,'FistF',.78,1.20)],[(8,18,.30)],beats={40:'the great fist strikes, 18 frames after his own'},takes=[S+'Mutant Punch']),
        'takashi.heavenSplitter': M('Heaven-Splitting Drop',152,step=[(18,56,1.60)],beats={18:'off the deck',38:'3.0 m up, both arms over his head',60:'the great blade in the deck',64:'the two fissures run out'},takes=[S+'Mutant Jump Attack']),
        'takashi.eclipseBeam': M('Eclipse Core',140,beats={8:'both arms open wide',34:'the black core draws the light in: 28 frames of warning',62:'his hands meet: the wave, until 76'},takes=[S+'Wide Arm Spell Casting']),
        'takashi.titanGrasp': M('Titan Grasp',140,step=[(14,34,.30)],beats={12:'the crimson and gold flash, his open hand out',36:'the great hand closes 2.4 m ahead, until 42',70:'Kage high in it',100:'flung down'},takes=[T+'Superhuman Choke Lift']),
        'takashi.colossalTrap': M('Close, then Colossal',108,[(17,20,'High',6,'Elbow',.58,1.52)],[(9,17,.24)],beats={38:'the great fist strikes, 18 frames after his elbow'},takes=[T+'Illegal Elbow Punch']),
        'takashi.titanSwipe': M('The Hands of the Dead',104,beats={32:'the far hand rakes across',58:'the near one comes back',66:'spent'},takes=['Bosses/Mutant Swiping']),
    },
    # ================================================================ Phase III, Infinite Silence: his own body, the plates of light, the sword on fire
    domain={
        'takashi.domainExpansion': M('Domain Expansion: Infinite Silence',150,beats={0:'the Susanoo falls in on him until 35',36:'the seal: both palms before his breast, head up, until 78',79:'he leaves the deck, .6 m up, and the sky breaks',116:'he sinks',138:'he stands, the burning sword in his hand'},
                                     takes=[D+'Praying',D+'Floating'],true=True),
        'takashi.solarCuts': M('Three Suns',96,[(17,21,'Mid',8,'Blade',2.45,1.25),(36,40,'Mid',8,'Blade',2.50,1.15),(58,64,'Overhead',12,'Blade',2.35,.65)],[(7,17,.30),(27,36,.34),(46,58,.40)],takes=[T+'Stable Sword Inward Slash',T+'Stable Sword Outward Slash',GS+'slash']),
        'takashi.infiniteCuts': M('Infinite Cuts',100,beats={24:'he points at Kage and is still: the lines hang',50:'the first tears open',56:'the second',62:'the third',66:'his hand sinks'},takes=[D+'Pointing']),
        'takashi.fracturedHorizon': M('Fractured Horizon',96,beats={18:'his knee is up',30:'his foot strikes the mirror',54:'the deck breaks up under Kage, until 60'},takes=[D+'Stomp']),
        'takashi.flashStep': M('Between Two Breaths',88,[(30,35,'Mid',11,'Blade',2.40,1.15)],[(20,34,4.20)],beats={12:'low, and still',20:'he is gone until 28'},takes=[MAGIC+'Sprint Forward',T+'Withdrawing Sword']),
        'takashi.solarCleave': M('The Sun Turns',104,[(22,28,'Mid',7,'Blade',2.35,1.25),(38,43,'High',7,'Blade',2.30,1.55),(60,66,'Overhead',14,'Blade',2.35,.65)],[(10,60,2.40)],takes=[T+'Great Sword High Spin Attack']),
        'takashi.sunfall': M('Sunfall',116,[(50,56,'Overhead',15,'Blade',2.20,.55)],[(18,50,2.80)],beats={18:'off the deck',48:'down'},takes=[GS+'jump attack']),
        'takashi.voidHeel': M('Nothing Under the Heel',92,[(18,22,'High',6,'Elbow',.58,1.52),(42,47,'High',9,'Foot',1.25,1.58)],[(9,18,.24),(28,42,.40)],takes=['Unarmed/Punch To Elbow Combo','Capoeira/meia lua de compasso']),
        'takashi.kneelingSun': M('The Kneeling Sun',108,beats={22:'the sword over his head, point down',40:'on one knee, the blade in the mirror: the burst, until 48',70:'still on his knee'},takes=[GS+'casting',MAGIC+'2H Magic Area Attack 01']),
        'takashi.palm': M('Stand Back',54,[(17,21,'Mid',4,'Palm',.88,1.35)],[(8,17,.28)],takes=[MAGIC+'1H Magic Attack 01']),
        'takashi.risingSun': M('Sunrise',72,[(19,25,'Mid',10,'Blade',1.55,2.55)],[(8,18,.14)],takes=[GS+'slash (2)']),
        'takashi.lastClick': M('The Last Click',92,beats={20:'the blade goes home',42:'the click: every hanging line tears open',48:'the counter stance until 74'},takes=[T+'Sheathing Sword']),
        'takashi.swordRush': M('Sword Rush',168,beats={18:'the burning sword is up: the swords of the sky gather over the two of them, one after the other until 40',48:'it comes down and points at Kage: they come',78:'the first strikes, and one more every 6 or 7 frames',158:'the great one, the last'},
                               takes=[GS+'casting',GS+'slash'],true=True),
        # ---- the verdict, once at 16 % and again for a full Silence Ring
        'takashi.verdict': M('Absolute Silence',112,beats={24:'he leaves the deck',48:'2.2 m up, his cloak hanging as in water',84:'he points at Kage and holds it'},takes=[D+'Floating',D+'Pointing'],true=True),
        'takashi.verdictCuts': M('Five Judgments',112,beats={42:'the first',60:'the second',75:'the third',88:'the fourth',100:'the fifth'},takes=[D+'Pointing'],true=True),
        'takashi.erasure': M('Memory Erasure',100,[(40,45,'Mid',0,'Blade',2.50,1.20)],[(34,42,6.00)],beats={6:'on the deck, low, the sword home',20:'the ring glints, crimson and gold',30:'he is gone until 38'},takes=[T+'Withdrawing Sword',T+'Stable Sword Outward Slash'],true=True),
        'takashi.verdictBroken': M('The Silence Breaks',120,beats={14:'down on one knee, the sword in the mirror, until 92'},takes=[MAGIC+'Idle To Crouch',GS+'impact (3)'],true=True),
    },
    # ================================================================ The rage art. Each of the two is drawn twice: in the stance "drawn", and @domain.
    rage={
        'takashi.rageCatch': M('Sovereign Eclipse, the catch',96,[(24,34,'Mid',0,'Shoulder',.60,1.28)],[(22,34,3.80)],beats={2:'coiled, the ring of his guard blazing: 20 frames of warning',54:'spent: open until the end'},takes=[T+'Body Block','Agile/Thrust Slash'],true=True),
        'takashi.rageLaunch': M('Sovereign Eclipse, the war hero',86,beats={4:'a throat in his hand',16:'the elbow',30:'the first knee',42:'the second',54:'the uppercut',66:'the hurricane kick, 1.2 m up',82:'down'},
                                takes=[T+'Superhuman Choke Lift',T+'Illegal Elbow Punch',T+'Knee Jabs To Uppercut',T+'Hurricane Kick'],true=True),
    })
# Clips of a state that the owner's list names.
STATES = {'GetUp': [T+'Kip Up'], 'Walk@domain': [D+'Strut Walking']}


def timing():
    """The same as an entry of played.json: the moves with their live frames, and how fast they are played."""
    speeds, moves = {}, {'GetUp':[30,[]],'backflip':[34,[]]}
    for phase,table in MOVES.items():
        for key,m in table.items():
            moves[key] = [m['total'],[[h[0],h[1]] for h in m['hits']]]
            speed = 1. if m['true'] else SPEED.get(phase,1.)
            if phase=='one' and key not in ('takashi.openHand','takashi.shoulderThrow','takashi.backFlip'):
                speed = SPEED['susanoo']        # played in phase II as well, and slower there
            speeds[key] = speed
    return dict(speed=1.0, walk=.0300, run=.1120, speeds=speeds, moves=moves)


def reach():
    """What takashi_reach.json holds: where each blow lands, from his feet on its middle frame."""
    return dict(character='takashi',bodyScale=1.24,moves={key:dict(total=m['total'],hits=[dict([('from',h[0]),('to',h[1])],points=[h[4]],point=h[4],frame=(h[0]+h[1])//2,reach=h[5],height=h[6]) for h in m['hits']])
                for table in MOVES.values() for key,m in table.items() if m['hits']})


def tables():
    """The tables of the move sheet, in Markdown."""
    titles = dict(one='Phase I-A, The Silent War Hero (100 to 80 %)',flow="Phase I-B, The Master's Flow (80 to 66 %)",susanoo='Phase II, The Echo Susanoo (66 to 33 %)',domain='Phase III, Infinite Silence (33 to 0 %)',rage='The rage art, Sovereign Eclipse')
    short = lambda take: take.replace('Great Sword Pack/great sword','GS').replace('Pro Sword and Shield Pack/sword and shield','SS').replace('Pro Melee Axe Pack/standing','Axe').replace('Pro Magic Pack/Standing','Magic')
    out = []
    for phase,table in MOVES.items():
        out += [f'### {titles[phase]}','','| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Tell | Step | Beats | Takes |','| --- | --- | --- | --- | --- | --- | --- | --- |']
        for key,m in table.items():
            speed = 1. if m['true'] else SPEED.get(phase,1.)
            hits = '<br>'.join(f'{h[4]} {h[0]}–{h[1]} {h[2]}'+(f' {h[3]}' if h[3] else '') for h in m['hits']) or 'none of his own'
            lands = '<br>'.join(f'{h[5]:.2f}, {h[6]:.2f}' for h in m['hits']) or '–'
            tell = f"{m['hits'][0][0]/speed:.0f}" if m['hits'] else '–'
            step = ', '.join(f'{s[2]:+.2f}' for s in m['step']) or '0'
            beats = '; '.join(f'**{f}** {text}' for f,text in m['beats'].items()) or '–'
            out.append(f"| `{key}`<br>**{m['name']}** | {m['total']}{' true' if m['true'] else ''} | {hits} | {lands} | {tell} | {step} | {beats} | {', '.join(short(t) for t in m['takes'])} |")
        out.append('')
    return '\n'.join(out)


def check(root):
    """Every move of this table that the C# has: the same frames, the same live windows."""
    text = '\n'.join(p.read_text(encoding='utf-8') for p in [*root.glob('Assets/Kage/Scripts/Boss/Abilities/Takashi*.cs'),root/'Assets/Kage/Scripts/Combat/Foes/TakashiMoves.cs'] if p.exists())
    names = {value:name for name,value in re.findall(r'(\w+) = "(takashi\.\w+)"',text)}
    wrong = 0
    for phase,table in MOVES.items():
        for key,m in table.items():
            at = names.get(key)
            body = at and re.search(r'new MoveDef\((?:TakashiAbilities\.)?'+at+r',\s*"[^"]*",\s*(\d+)\)(.*?);\s*\n',text,re.S)
            if not body:
                print(f'  {key}: not in the C# yet'); continue
            hits = [[int(a),int(b)] for a,b in re.findall(r'\.(?:Hit|Blow|Cut)\((\d+),\s*(\d+)',body[2])]
            if int(body[1])!=m['total'] or hits!=[[h[0],h[1]] for h in m['hits']]:
                wrong += 1
                print(f"  {key}: the C# has {body[1]} {hits}, this table {m['total']} {[[h[0],h[1]] for h in m['hits']]}")
                continue
            # where a blow lands, by TakashiLines.Blow and .Cut: from, to, level, damage, reach, height
            lands = re.findall(r'\.(?:Blow|Cut)\((\d+),\s*\d+,\s*HitLevel\.\w+,\s*\w+,\s*([\d.]+)f?,\s*([\d.]+)f?',body[2])
            for at, far, high in lands:
                h = next(h for h in m['hits'] if h[0]==int(at))
                if abs(float(far)-h[5])>.001 or abs(float(high)-h[6])>.001:
                    wrong += 1
                    print(f'  {key}: the blow on {at} lands at {far}, {high} in the C#, and at {h[5]}, {h[6]} in this table')
    print(f'{wrong} moves differ from the C#')


if __name__=='__main__':
    here = Path(__file__).resolve()
    root = here.parents[3]
    (here.parents[1]/'takashi_reach.json').write_text(json.dumps(reach(),indent=1)+'\n',encoding='utf-8',newline='\n')
    sheet = root/'docs/act3-sprite-moves/takashi.md'
    if sheet.exists():
        text = sheet.read_text(encoding='utf-8')
        a, b = '<!-- tables: written by takashi_contract.py -->', '<!-- end of tables -->'
        if a in text:
            sheet.write_text(text.split(a)[0]+a+'\n\n'+tables()+'\n'+b+text.split(b)[1],encoding='utf-8',newline='\n')
    library = Path('D:/GAME DEV/Combat Library')
    used = {t for table in MOVES.values() for m in table.values() for t in m['takes']}|{t for takes in STATES.values() for t in takes}
    lost = [t for t in sorted(used) if not (library/(t+'.fbx')).exists()]
    asked = {p.relative_to(library).as_posix()[:-4] for p in (library/'Takashi').rglob('*.fbx')}
    print('takes that are not there:',lost or 'none')
    print(f'{len(asked)} takes of his own, not used:',sorted(asked-used) or 'none')
    print(sum(len(t) for t in MOVES.values()),'moves')
    check(root)
