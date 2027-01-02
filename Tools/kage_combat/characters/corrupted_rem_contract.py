"""What every move of Corrupted Rem is, once, for everybody who works on him: the drawings (corrupted_rem_*.py), the fight (CorruptedRemMoves.cs, RemAbilities*.cs) and the effects go by it.

  py Tools/kage_combat/characters/corrupted_rem_contract.py    writes corrupted_rem_reach.json and the tables of docs/act4-sprite-moves/corrupted_rem.md, and checks the C# against this table

A frame is a fight frame, 60 a second: his phases play every move at speed 1 (PhaseDef.moveRateMul = 1). An exposure of a clip table is two of them (30 a second).

  M(name, total, hits, step, beats, takes)
    hits   (from, to, level, damage, point, reach, height): reach is metres ahead of where his feet are on that frame, height metres over the deck, both as the game measures
           Steel (Blade, Hilt, Foot, Knee, Palm): can be guarded and parried. Claw: neither, it is jumped, rolled through or left. The claw itself is drawn live by the game on
           his left hand (rem.clawTear): in the drawing that hand is a hand, and points where the blow lands
    step   what the game carries him, (from, to, metres). The drawing stays where it is: it does not travel by itself
    beats  frames that must be seen in the drawing though no blow of his own lands on them. A move without hits is spread evenly over its clip, so exposure n is frame 2n
    takes  the Combat Library takes it has to be made of. A clip table writes those under Akari/ as 'akari:<file>'
"""
import json
import re
from pathlib import Path

STANCE = dict(family=None, siphon='siphon', hollow='hollow')
T, D, S = 'Takashi/', 'Takashi/Domain Expansion Cast/', 'Takashi/Susanoo/'
GS, SS, AXE, MAGIC = 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield ', 'Pro Melee Axe Pack/standing ', 'Pro Magic Pack/Standing '
SPELL = 'Akari/Magic Spell Pack/Standing '


def M(name, total, hits=(), step=(), beats=None, takes=()):
    return dict(name=name, total=total, hits=list(hits), step=list(step), beats=beats or {}, takes=list(takes))


MOVES = dict(
    # ================================================================ Phase I, Half-Corrupted (100 to 66 %): family steel against the claw
    family={
        'rem.p1.swallowRush': M('Swallow Rush',80,[(14,17,'Mid',7,'Blade',1.80,1.20),(28,31,'Mid',7,'Blade',1.80,1.10),(50,53,'High',9,'Blade',1.85,1.45)],[(6,14,.40),(20,28,.40),(38,50,.55)],
                                beats={38:'held back: the third comes late'},takes=[SS+'slash (2)','Agile/Thrust Slash']),
        'rem.p1.splitDiscipline': M('Split Discipline',88,[(12,15,'Mid',6,'Blade',1.80,1.25),(26,29,'High',6,'Blade',1.80,1.50),(52,56,'Low',11,'Claw',1.75,.20)],[(5,12,.30),(18,26,.25),(40,52,.30)],
                                    beats={34:'his left hand goes back: 18 frames of warning'},takes=[SS+'slash',AXE+'melee attack backhand','Bosses/Mutant Swiping']),
        'rem.p1.crescentVault': M('Crescent Vault',56,[(24,28,'Overhead',12,'Blade',1.60,.70)],[(8,22,2.60)],beats={8:'off the deck',10:'over Kage, nothing touches him, until 18',22:'down behind him'},
                                  takes=['Capoeira/au','Bosses/Flip Kick(1)',AXE+'melee run jump attack']),
        'rem.p1.hollowSnare': M('Hollow Snare',66,beats={8:'the magenta glint, his left hand low and back',26:'the claw closes 2.4 m ahead along the deck, until 30',36:'nothing in it: open until the end'},takes=[MAGIC+'1H Magic Attack 01']),
        'rem.p1.snareThrow': M('What the Claw Holds',56,beats={2:'the claw has Kage and drags him in',20:'Kage goes over him',32:'he strikes the deck 1.2 m behind him'},takes=[MAGIC+'2H Magic Attack 02']),
        'rem.p1.armadaSweep': M('Family Wheel',64,[(14,18,'Low',6,'Foot',1.05,.20),(34,39,'Mid',10,'Blade',1.55,1.90)],[(6,14,.30),(24,34,.35)],takes=['Capoeira/meia lua de compasso',GS+'slash (4)']),
        'rem.p1.hiltCheck': M('Hilt Check',46,[(11,14,'Mid',4,'Hilt',.80,1.25),(24,27,'Mid',6,'Knee',.60,1.10)],[(4,11,.25),(17,24,.30)],takes=[GS+'attack','Unarmed/Flying Knee Punch Combo']),
        'rem.p1.clawRiposte': M('Claw Riposte',44,[(14,18,'Mid',4,'Claw',1.30,1.15)],[(6,14,.15)],beats={4:'armoured until 13'},takes=['Bosses/Mutant Swiping']),
        'rem.p1.brothersCounter': M("Brother's Counter",54,beats={4:'the family Kasumi guard, the blade level at his eyes: a counter stance until 24'},takes=[GS+'blocking']),
        'rem.p1.counterStab': M('First One Down',40,[(10,13,'Mid',11,'Blade',1.95,1.20)],[(4,10,.45)],takes=['Agile/Stabbing']),
    },
    # ================================================================ Phase II, Borrowed Scars (66 to 33 %): three wisps round him, and what each of the three bosses left in him
    siphon={
        'rem.t2.siphon': M('Borrowed Scars',76,beats={8:'folded over his left hand',28:'the first wisp goes into him, then one every 10 frames',62:'thrown open',72:'he stands, three wisps round him'},takes=[SPELL+'2H Magic Area Attack 02']),
        'rem.p2.violetSkyfall': M("Raikon's Scar: Violet Skyfall",100,[(18,22,'Mid',10,'Blade',2.05,1.20)],[(10,18,2.20)],beats={30:'the sword goes up over his head: the mark under Kage, 34 frames of warning',64:'it comes down and the bolt falls, until 70'},
                                  takes=['Agile/Thrust Slash',GS+'casting']),
        'rem.p2.thunderStep': M("Raikon's Scar: Violet Thunder Step",66,[(16,19,'Mid',7,'Foot',1.00,1.15),(34,39,'Mid',11,'Blade',1.95,1.15)],[(6,16,1.80),(24,34,.60)],
                                takes=['Unarmed/Punch To Elbow Combo',GS+'kick (2)',AXE+'melee attack horizontal']),
        'rem.p2.memoryShards': M("Akari's Scar: Memory Shards",76,beats={10:'three shards round him, his left hand before him',26:'the first leaves his hand',38:'the second',48:'the third'},
                                 takes=[SPELL+'1H Magic Attack 02',SPELL+'1H Magic Attack 03',SPELL+'2H Magic Attack 01']),
        'rem.p2.sakuraGlitch': M("Akari's Scar: Hollow Reversal",50,beats={4:'two rings turn before him: a counter stance until 20'},takes=[SPELL+'2H Magic Attack 03']),
        'rem.p2.reversalHeel': M('Hollow Reversal, the heel',48,[(14,18,'High',12,'Foot',.95,1.45)],beats={0:'the magenta ring, before the fight stands still for the catch: no guard and no parry stops the heel',1:'the rings have the blow, he goes over Kage backwards',7:'Kage is free again',9:'down behind him',14:'the heel: rolled through or left'},takes=['Akari/Backflip','Akari/Hurricane Kick']),
        'rem.p2.hollowEchoCut': M("Takashi's Scar: Hollow Echo Cut",80,[(16,20,'High',9,'Blade',1.90,1.50),(46,50,'Low',8,'Foot',1.05,.20)],[(8,16,.45),(38,46,.30)],
                                  beats={4:'the blade runs out of his left fist: he has no scabbard',20:'the cut hangs in the air',36:'the back of the blade home in his left fist: the click',46:'the hanging cut tears open'},
                                  takes=[T+'Withdrawing Sword',T+'Stable Sword Inward Slash',T+'Sheathing Sword',T+'Leg Sweep']),
        'rem.p2.blinkCancel': M('Blink Cancel',68,[(14,17,'Mid',8,'Blade',1.85,1.20),(37,41,'Mid',10,'Blade',1.85,1.25)],[(6,14,.35)],beats={18:'stuck fast in static until 24: the chime',24:'gone until 27, then behind Kage'},
                                takes=[T+'Stable Sword Outward Slash',SS+'slash (3)']),
        'rem.p2.memoryRewind': M('Memory Rewind',66,[(26,31,'Overhead',14,'Blade',1.80,.70)],[(14,26,.50)],beats={10:'the sword over his head, magenta along its edge: no guard stops this one'},takes=[GS+'casting']),
        'rem.p2.rewound': M('Memory Rewind, once more',74,[(34,38,'Low',10,'Blade',1.75,.25)],beats={0:'the same blow backwards, until 18: a splice of the clip before',20:'low'},takes=[GS+'slash (5)']),
        'rem.p2.corruptedFrames': M('Corrupted Frames',86,[(32,35,'Mid',9,'Blade',1.80,1.20),(50,53,'Mid',9,'Blade',1.80,1.20)],[(29,34,3.20),(47,52,3.20)],
                                    beats={8:'the first pose-ghost is pinned across the arena',16:'the second: both lines are seen',20:'coiled'},takes=[T+'Great Sword High Spin Attack']),
        'rem.p2.glitchPush': M('Static Burst',40,[(13,17,'Mid',4,'Palm',.85,1.25)],[(6,13,.12)],beats={3:'armoured until 12'},takes=[MAGIC+'2H Magic Area Attack 01',T+'Illegal Elbow Punch']),
    },
    # ================================================================ Phase III, Full Hollow Singularity (33 to 0 %): he hangs a hand over the deck, the mask of light over his face
    hollow={
        'rem.t3.hollow': M('Full Hollow Singularity',90,beats={14:'the three wisps break',36:'both hands to his face: the mask closes',58:'the roar, until 80',84:'he hangs over the deck'},takes=[GS+'power up',S+'Mutant Roaring']),
        'rem.p3.riftRend': M('Rift Rend',52,[(20,25,'High',11,'Blade',1.90,1.40)],[(10,20,.40)],beats={24:'the crescent leaves along the deck, 9.5 m/s'},takes=[GS+'slash (2)',D+'Floating']),
        'rem.p3.phantomPredation': M('Phantom Predation',106,[(18,21,'Mid',8,'Blade',1.80,1.20),(36,39,'Mid',8,'Foot',1.20,1.30),(60,65,'Overhead',12,'Blade',1.60,.60)],
                                     beats={9:'gone until 12, then at his left',27:'gone until 30, then at his right',46:'gone until 49, then over him'},takes=[GS+'jump attack','Akari/Flying Kick',S+'Mutant Jump Attack']),
        'rem.p3.zeroPointFlurry': M('Zero-Point Flurry',126,[(14,17,'Mid',5,'Blade',1.80,1.20),(28,31,'High',6,'Foot',1.00,1.50),(44,47,'Low',6,'Blade',1.80,.30),(62,65,'Mid',8,'Blade',1.85,1.20),(82,87,'Mid',13,'Claw',1.60,1.15)],
                                    [(6,14,.35),(20,28,.55),(36,44,.30),(72,82,.40)],beats={50:'gone until 53, then behind Kage',68:'his left hand goes back: 14 frames of warning'},
                                    takes=[AXE+'melee combo attack ver. 2','Capoeira/chapa giratoria 2','Bosses/Mutant Swiping']),
        'rem.p3.corruptionCrush': M('Corruption Crush',74,[(36,40,'Overhead',15,'Claw',.90,.35)],[(10,34,1.80)],beats={10:'off the deck',28:'2.4 m up, his left hand over his head',36:'the hand in the deck: the rift opens, 2.2 m wide, for 3 s'},
                                    takes=[D+'Floating',GS+'casting',SS+'casting',D+'Stomp']),
        'rem.p3.hollowRewind': M('Singularity Rewind',66,[(30,34,'Mid',11,'Blade',2.05,1.20)],[(22,30,2.20)],beats={0:'the blow before, backwards, until 16: a splice'},takes=['Agile/Thrust Slash']),
        'rem.p3.voidShove': M('Void Implosion',38,[(12,16,'Mid',4,'Knee',.65,1.05)],[(5,12,.15)],beats={3:'armoured until 11'},takes=[MAGIC+'2H Magic Area Attack 02',T+'Illegal Knee']),
        # ---- once, at 15 %: Chorus of Hollows. The clash parried is Kneel for 90 frames, his mask broken
        'rem.p3.chorus': M('Chorus of Hollows',176,[(140,144,'High',9,'Blade',1.90,1.50)],[(130,140,.45)],
                           beats={4:'the arena goes dark',20:"Raikon's: the sword up, the mark under Kage",54:'the bolt, until 60',72:"Akari's: three shards round him",84:'the first leaves',96:'the second',106:'the third',
                                  124:"Takashi's: the blade home in his left fist, and still",170:'the hanging cut tears open'},
                           takes=[GS+'casting',SPELL+'1H Magic Attack 02',T+'Withdrawing Sword',D+'Pointing']),
        'rem.p3.clash': M('Chorus of Hollows, his own',64,[(36,41,'Overhead',14,'Blade',1.70,.60)],[(14,36,2.60)],beats={14:'off the deck, both hands on the sword',34:'down'},takes=[GS+'jump attack']),
    })
# The states (docs/act4-spec.md, 5.1), and the takes they come from. His body is drawn the same in every phase: what is left out falls back to the plain clip.
STATES = {
    'Idle': [GS+'idle'], 'Idle@siphon': [SS+'idle (4)'], 'Idle@hollow': [D+'Floating'],
    'Walk': [SS+'walk'], 'Walk@hollow': [D+'Strut Walking'], 'Run': [SS+'run'], 'Run@siphon': [MAGIC+'Sprint Forward'],
    'Crouch': [SS+'crouch idle'], 'Jump': ['Action Adventure Pack/jumping up'], 'Roll': ['Agile/Stand To Roll'], 'BackStep': ['Akari/Backflip','Agile/Standing Dodge Backward'],
    'Block': [GS+'blocking (3)'], 'Parry': [GS+'impact'], 'HitRecoil': [GS+'impact (3)'], 'Death': [MAGIC+'React Death Backward'], 'Launched': [MAGIC+'React Death Backward'],
    'GetUp': [T+'Kip Up','Pro Melee Axe Pack/crouch to standing idle'], 'KnockOutLoser': [MAGIC+'React Death Backward'], 'Impaled': [SS+'death (2)'], 'Kneel': [SS+'death (2)']}


def timing():
    """The same as an entry of played.json: the moves with their live frames, and how fast they are played."""
    moves = {'GetUp':[30,[]],'backflip':[34,[]]}
    moves.update({key:[m['total'],[[h[0],h[1]] for h in m['hits']]] for table in MOVES.values() for key,m in table.items()})
    return dict(speed=1.0, walk=.0300, run=.1120, speeds={key:1. for table in MOVES.values() for key in table}, moves=moves)


def reach():
    """What corrupted_rem_reach.json holds: where each blow lands, from his feet on its middle frame."""
    return dict(character='corrupted_rem',bodyScale=1.0,moves={key:dict(total=m['total'],hits=[dict([('from',h[0]),('to',h[1])],points=[h[4]],point=h[4],frame=(h[0]+h[1])//2,reach=h[5],height=h[6]) for h in m['hits']])
                for table in MOVES.values() for key,m in table.items() if m['hits']})


def tables():
    """The tables of the move sheet, in Markdown."""
    titles = dict(family='Phase I, Half-Corrupted (100 to 66 %)',siphon='Phase II, Borrowed Scars (66 to 33 %)',hollow='Phase III, Full Hollow Singularity (33 to 0 %)')
    short = lambda t: t.replace('Great Sword Pack/great sword','GS').replace('Pro Sword and Shield Pack/sword and shield','SS').replace('Pro Melee Axe Pack/standing','Axe').replace('Pro Magic Pack/Standing','Magic').replace('Akari/Magic Spell Pack/Standing','Akari Magic')
    out = []
    for phase,table in MOVES.items():
        out += [f'### {titles[phase]}','','| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |','| --- | --- | --- | --- | --- | --- | --- |']
        for key,m in table.items():
            hits = '<br>'.join(f'{h[4]} {h[0]}–{h[1]} {h[2]} {h[3]}' for h in m['hits']) or 'none of his own'
            lands = '<br>'.join(f'{h[5]:.2f}, {h[6]:.2f}' for h in m['hits']) or '–'
            step = ', '.join(f'{s[2]:+.2f}' for s in m['step']) or '0'
            beats = '; '.join(f'**{f}** {text}' for f,text in m['beats'].items()) or '–'
            out.append(f"| `{key}`<br>**{m['name']}** | {m['total']} | {hits} | {lands} | {step} | {beats} | {', '.join(short(t) for t in m['takes'])} |")
        out.append('')
    out += ['### States','','| Clip | Takes |','| --- | --- |',*(f"| `{k}` | {', '.join(short(t) for t in v)} |" for k,v in STATES.items()),'']
    return '\n'.join(out)


def check(root):
    """Every move of this table that the C# has: the same frames, the same live windows, the same places."""
    text = '\n'.join(p.read_text(encoding='utf-8') for p in [*root.glob('Assets/Kage/Scripts/Boss/Abilities/Rem*.cs'),root/'Assets/Kage/Scripts/Combat/Foes/CorruptedRemMoves.cs'] if p.exists())
    names = {value:name for name,value in re.findall(r'(\w+) = "(rem\.\w+\.\w+)"',text)}
    wrong = 0
    for table in MOVES.values():
        for key,m in table.items():
            at = names.get(key)
            body = at and re.search(r'new MoveDef\((?:RemAbilities\.)?'+at+r',\s*"[^"]*",\s*(\d+)\)(.*?);\s*\n',text,re.S)
            if not body:
                print(f'  {key}: not in the C# yet'); continue
            hits = [[int(a),int(b)] for a,b in re.findall(r'\.(?:Hit|Blow|Cut|Claw)\((\d+),\s*(\d+)',body[2])]
            if int(body[1])!=m['total'] or hits!=[[h[0],h[1]] for h in m['hits']]:
                wrong += 1
                print(f"  {key}: the C# has {body[1]} {hits}, this table {m['total']} {[[h[0],h[1]] for h in m['hits']]}")
                continue
            for begin, far, high in re.findall(r'\.(?:Blow|Cut|Claw)\((\d+),\s*\d+,\s*HitLevel\.\w+,\s*\w+,\s*([\d.]+)f?,\s*([\d.]+)f?',body[2]):
                h = next(h for h in m['hits'] if h[0]==int(begin))
                if abs(float(far)-h[5])>.001 or abs(float(high)-h[6])>.001:
                    wrong += 1
                    print(f'  {key}: the blow on {begin} lands at {far}, {high} in the C#, and at {h[5]}, {h[6]} in this table')
    print(f'{wrong} moves differ from the C#')


if __name__=='__main__':
    here = Path(__file__).resolve()
    root = here.parents[3]
    (here.parents[1]/'corrupted_rem_reach.json').write_text(json.dumps(reach(),indent=1)+'\n',encoding='utf-8',newline='\n')
    sheet = root/'docs/act4-sprite-moves/corrupted_rem.md'
    if sheet.exists():
        text = sheet.read_text(encoding='utf-8')
        a, b = '<!-- tables: written by corrupted_rem_contract.py -->', '<!-- end of tables -->'
        if a in text:
            sheet.write_text(text.split(a)[0]+a+'\n\n'+tables()+'\n'+b+text.split(b)[1],encoding='utf-8',newline='\n')
    library = Path('D:/GAME DEV/Combat Library')
    used = {t for table in MOVES.values() for m in table.values() for t in m['takes']}|{t for takes in STATES.values() for t in takes}
    print('takes that are not there:',[t for t in sorted(used) if not (library/(t+'.fbx')).exists()] or 'none')
    print('a blow after the end, or an odd length:',[k for t in MOVES.values() for k,m in t.items() if m['total']%2 or any(h[1]>=m['total'] for h in m['hits'])] or 'none')
    print(sum(len(t) for t in MOVES.values()),'moves,',len(STATES),'states')
    check(root)
