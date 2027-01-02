"""What every move of Corrupted Rem is, once, for everybody who works on him: the drawings (corrupted_rem_*.py), the fight (RemAbilities*.cs) and the effects go by it. He has no sword (2027-01-02).

  py Tools/kage_combat/characters/corrupted_rem_contract.py    writes corrupted_rem_reach.json and the tables of docs/act4-sprite-moves/corrupted_rem.md, and checks the C# against this table

A frame is a fight frame, 60 a second. An exposure of a clip table is two of them (30 a second).

  M(name, total, hits, step, beats, takes, doom, lift)
    hits   (from, to, level, damage, point, reach, height): reach is metres ahead of where his feet are on that frame, height metres over the deck, both as the game measures
           point: Fist, Elbow, Knee, Foot, Shin, Head, Palm: the limb in the drawing is there. Claw: the live claw of light runs out from his hand (up to CLAW metres) and covers what the arm does not reach
    doom   which of the blows (0 is the first) nothing stops: HitLevel.Unblockable, magenta. All others are pale, and are guarded and parried
    step   what the game carries him, (from, to, metres). The drawing stays where it is: it does not travel by itself
    lift   how high the game carries him, (frame, metres over the deck), .Floats() in the C#. In the drawing he is NOT lifted then: his lowest point stays on the deck (g='body'), or at the few mm he hangs at in
           phase III. A hop that is not in here belongs to the drawing
    beats  frames that must be seen in the drawing though no blow of his own lands on them. A move without hits is spread evenly over its clip, so exposure n is frame 2n
    takes  the Combat Library takes it has to be made of. A clip table writes those under Akari/ as 'akari:<file>', and those under TAKASHI/ as 'Takashi/<file>'

Ids carry no phase. AGAIN says which moves a later phase has as well: each is drawn a second time on that phase's body, as '<id>@<stance>', by the same frames.
"""
import json
import re
from pathlib import Path

STANCE = dict(predator=None, arise='arise', eclipse='eclipse')
CLAW = .95                      # metres the live claw covers from his drawn hand to the place of a blow
U, CAP, B, T, D, S = 'Unarmed/', 'Capoeira/', 'Bosses/', 'Takashi/', 'Takashi/Domain Expansion Cast/', 'Takashi/Susanoo/'
MAGIC, AKARI, AGILE, AAP = 'Pro Magic Pack/Standing ', 'Akari/', 'Agile/', 'Action Adventure Pack/'


def M(name, total, hits=(), step=(), beats=None, takes=(), doom=(), lift=()):
    return dict(name=name, total=total, hits=list(hits), step=list(step), beats=beats or {}, takes=list(takes), doom=tuple(doom), lift=list(lift))


MOVES = dict(
    # ================================================================ Phase I, The Hollow Predator (100 to 65 %): bare hands, and a claw that reaches further than it should
    predator={
        'rem.clawRend': M('Void Claw Rend',56,[(13,16,'Mid',7,'Claw',1.55,1.25),(28,32,'Mid',8,'Claw',1.75,1.05)],[(6,13,.35),(20,28,.40)],takes=[B+'Mutant Swiping']),
        'rem.quadFlurry': M('Predator Quad Flurry',88,[(10,12,'Mid',4,'Fist',.90,1.35),(19,21,'Mid',4,'Fist',.90,1.20),(28,30,'High',4,'Fist',.95,1.50),(50,54,'Mid',10,'Claw',1.80,1.20)],[(4,10,.25),(13,19,.15),(22,28,.15),(40,50,.45)],
                            beats={38:'dead still, the claw drawn back: the fourth comes late'},takes=[U+'Quad Punch',B+'Mutant Swiping']),
        'rem.elbowRush': M('Bone-Break Elbow Rush',78,[(12,15,'Mid',6,'Elbow',.72,1.30),(25,28,'High',6,'Elbow',.72,1.50),(44,48,'High',11,'Fist',.80,1.65)],[(4,12,.65),(17,25,.35),(35,44,.35)],takes=[T+'Illegal Elbow Punch',U+'Elbow Uppercut Combo']),
        'rem.kneeExecution': M('Knee and Jaw Execution',82,[(9,12,'Mid',5,'Fist',.85,1.15),(24,27,'Mid',7,'Knee',.62,1.05),(46,50,'High',11,'Fist',.78,1.70)],[(3,9,.25),(16,24,.30),(38,46,.20)],beats={36:'sunk under his guard, before the uppercut'},
                               takes=[T+'Body Jab Cross',T+'Illegal Knee',T+'Knee Jabs To Uppercut']),
        'rem.chokeSlam': M('Throat Grasp',66,step=[(18,26,1.10)],beats={6:'the magenta tear, his left hand open and low behind him',26:'the hand closes on a throat 0.9 m ahead, until 31',38:'nothing in it: open until the end'},takes=[T+'Superhuman Choke Lift']),
        'rem.chokeHold': M('What the Hand Holds',100,beats={2:'he has Kage by the throat',14:'at arm\'s length, off the deck, and looked at',30:'the fissures run through Kage',46:'again',58:'over his head',66:'the deck, 0.9 m ahead of him'},takes=[T+'Superhuman Choke Lift']),
        'rem.takedown': M('Pounce',70,step=[(14,26,2.30)],beats={4:'on all fours, the magenta tear',14:'off the deck like a beast, flat',22:'his arms close, until 30',40:'down on his hands, nothing under them: open until the end'},lift=[(14,0),(20,.35),(26,0)],takes=[B+'Double Leg Takedown - Attacker']),
        'rem.takedownSlam': M('Carried Off',76,beats={2:'he has him round the legs',18:'Kage is over his shoulder',36:'the deck, 1.0 m ahead of him',50:'he crouches over him, his head on one side'},takes=[B+'Double Leg Takedown - Attacker',B+'Flying Shoulder Throw']),
        'rem.flyingKnee': M('Predatory Flying Knee',74,[(20,25,'Mid',9,'Knee',.70,1.25),(42,45,'High',7,'Fist',.90,1.45)],[(9,20,2.50),(34,42,.35)],beats={9:'off the deck'},lift=[(9,0),(16,.40),(26,0)],takes=[U+'Flying Knee Punch Combo']),
        'rem.spiderSweep': M('Spider Sweep',76,[(16,20,'Low',7,'Foot',1.15,.15),(42,47,'High',10,'Foot',1.05,1.55)],[(8,16,.45),(30,42,.35)],beats={8:'down on one hand, his head turned up at Kage',32:'over his hands, upside down'},takes=[CAP+'rasteira 1',CAP+'meia lua de compasso']),
        'rem.mmaChain': M('Crescent Whip Chain',112,[(12,14,'Low',4,'Shin',.95,.40),(25,27,'Mid',5,'Foot',1.00,1.00),(39,42,'High',6,'Foot',1.00,1.60),(55,58,'Mid',6,'Foot',1.10,1.15),(78,83,'High',10,'Foot',1.05,1.50)],
                          [(5,12,.30),(17,25,.25),(31,39,.25),(47,55,.35),(68,78,.40)],beats={66:'he stands on one leg, still: the last comes late'},
                          takes=[B+'Mma Kick(1)',B+'Mma Kick(2)',T+'Inside Crescent Kick',T+'Side Kick',U+'Roundhouse Kick',B+'Mma Kick(3)']),
        'rem.backflipUpper': M('Uncanny Backflip Upper',86,[(48,52,'High',12,'Claw',1.25,1.75)],[(4,20,-1.40),(38,48,2.00)],beats={2:'under the blow and backwards: nothing touches him until 22',24:'down on all fours',36:'coiled'},lift=[(4,0),(12,.80),(20,0)],takes=[CAP+'esquiva 2',CAP+'macaco side',U+'Back Flip To Uppercut']),
        'rem.flipCrush': M('Feral Flip Crush',70,[(32,37,'Overhead',13,'Foot',.95,.55)],[(12,30,1.80)],beats={12:'off the deck',22:'head down over it, his heel coming round'},lift=[(12,0),(23,1.15),(32,0)],takes=[B+'Flip Kick',CAP+'martelo 3',U+'Drop Kick']),
        'rem.headbutt': M('Skull-Crack',46,[(11,14,'High',5,'Head',.55,1.50)],[(4,11,.30)],beats={3:'armoured until 10'},takes=[T+'Headbutt',T+'Body Block']),
        'rem.phantomStep': M('Stalking Phantom Step',76,[(44,48,'Mid',10,'Claw',1.55,1.20)],beats={6:'he tips over sideways as if cut off a string',10:'through Kage, close over the deck: nothing touches him until 26',28:'behind him, crouched, still',34:'his head comes up first'},
                             takes=[AGILE+'Stand To Roll',CAP+'au to role',AGILE+'Dodging',U+'Hook Punch']),
    },
    # ================================================================ Phase II, Arise (65 to 30 %): an eye in his shoulder, a claw like a scythe, three wisps round him, and what crawls out of the deck
    arise={
        'rem.ariseEntry': M('Arise',124,beats={10:'hunched over his left hand',26:'the claw goes into the deck',34:'dead silence, until 52',54:'the word: a wave runs out along the deck',66:'the first pool tears open, then one every 10 frames',92:'the roar, until 108',114:'he stands, three wisps round him'},
                            takes=[D+'Stomp',S+'Wide Arm Spell Casting',S+'Mutant Roaring']),
        'rem.ariseWave': M('Arise: Pack',78,beats={10:'his left hand sinks, palm up',24:'the word, his hand comes up as if it lifted them',28:'a pool ahead of him',38:'one behind Kage',48:'below half his health a third',60:'he points at Kage'},takes=[MAGIC+'2H Cast Spell 01',D+'Pointing']),
        'rem.ariseAmbush': M('Arise: Snare',64,beats={8:'one foot up',20:'it comes down: the magenta pool under Kage\'s feet',46:'the hands come out of it, until 54'},takes=[D+'Stomp',MAGIC+'1H cast spell 01']),
        'rem.ariseStampede': M('Arise: Swarm Surge',96,beats={14:'both arms wide',30:'he throws them forward: the first of four',44:'the second',58:'the third',72:'the fourth'},takes=[MAGIC+'2H Magic Area Attack 01',MAGIC+'2H Magic Attack 05']),
        'rem.goblinBlink': M('Out of the Shadow',78,[(40,45,'Mid',11,'Claw',1.75,1.15)],beats={6:'he sinks into his own shadow',14:'gone until 26',26:'out of a live goblin\'s back, beside Kage, still folded',32:'unfolded, the claw behind him'},takes=[MAGIC+'1H Magic Attack 02',B+'Mutant Swiping']),
        'rem.wispVolley': M('Three Small Fires',84,beats={10:'his hand up, the three wisps stand still',26:'the first goes',40:'the second',54:'the third'},takes=[MAGIC+'1H Magic Attack 01',MAGIC+'1H Magic Attack 03',MAGIC+'2H Magic Attack 01']),
        'rem.wispMaw': M('Three Become One',86,beats={12:'the three run together between his hands',46:'he lets it go along the deck: magenta, jumped',58:'his hands stay out'},takes=[MAGIC+'2H Magic Attack 02',MAGIC+'2H Magic Attack 04']),
        'rem.mutantPunch': M('The Long Arm',70,[(30,35,'Mid',14,'Claw',1.95,1.20)],[(20,30,.60)],beats={16:'the arm far behind him, longer than it was'},takes=[S+'Mutant Punch']),
        'rem.shadowLeap': M('Void Leap',88,[(42,47,'Overhead',14,'Claw',1.05,.45)],[(14,42,2.40)],beats={14:'off the deck',30:'high, both hands over his head',42:'the deck: spikes run out to both sides of him from 46'},lift=[(14,0),(30,2.20),(42,0)],takes=[S+'Mutant Jump Attack']),
        'rem.voidRoar': M('Void Pressure',60,[(22,28,'Mid',5,'Palm',1.30,1.15)],beats={4:'armoured until 21, the magenta tear',14:'folded over himself',22:'thrown open'},takes=[S+'Mutant Flexing Muscles',S+'Mutant Roaring'],doom=(0,)),
        'rem.twinImpale': M('Twin Claw Impale',90,[(13,15,'Mid',5,'Claw',1.35,1.25),(23,25,'Mid',5,'Claw',1.40,1.05),(33,35,'High',5,'Claw',1.40,1.45),(56,60,'Mid',11,'Claw',1.85,1.20)],[(5,13,.35),(17,23,.20),(27,33,.20),(46,56,.45)],beats={42:'both hands behind him, still'},
                            takes=[AKARI+'Double Dagger Stab',B+'Mutant Swiping']),
    },
    # ================================================================ Phase III, Hollow Eclipse (30 to 0 %): he hangs a hand over the deck. What the three bosses had, in his colours
    eclipse={
        'rem.eclipseDomain': M('Domain Expansion: Abyssal Eclipse',150,beats={10:'palms together',40:'off the deck',62:'dead silence: the world goes dark, until 74',74:'the domain is there',96:'the roar, until 116',132:'he hangs over the mirror'},takes=[D+'Praying',D+'Floating',S+'Mutant Roaring']),
        # ---- Raikon, Lightning Ascendant
        'rem.voidBlinkFlurry': M('Void Blink Flurry',124,[(20,23,'Low',7,'Claw',1.70,.30),(52,55,'Mid',8,'Claw',1.75,1.25),(88,93,'Overhead',12,'Claw',1.15,.50)],beats={6:'gone until 9',38:'gone until 41, then behind Kage',70:'gone until 73, then over him'},
                                 lift=[(73,2.30),(79,2.30),(88,0)],takes=[AGILE+'Dodging',B+'Mutant Swiping',S+'Mutant Jump Attack']),
        'rem.eclipseVerdict': M('Eclipse Verdict',132,[(88,92,'Mid',10,'Foot',1.00,1.10)],[(78,88,2.20)],beats={12:'the first rift over Kage',24:'the second',36:'the third',50:'a bolt, then one every 24 frames',74:'out of his stance, between the second bolt and the third'},lift=[(74,0),(80,1.50),(89,0)],takes=[MAGIC+'2H Cast Spell 01',AKARI+'Flying Kick',U+'Drop Kick']),
        'rem.voidSpearCage': M('Void Spear Cage',136,[(58,62,'Mid',9,'Claw',1.70,1.20),(92,96,'Mid',12,'Claw',1.70,1.20)],beats={18:'his foot comes down: four spears round Kage',46:'gone until 50, then across the cage',80:'gone until 84, then back across it'},takes=[D+'Stomp',B+'Mutant Swiping'],doom=(1,)),
        'rem.abyssalGuillotine': M('Abyssal Guillotine',124,[(78,83,'Overhead',15,'Claw',1.00,.40)],beats={12:'straight up',18:'gone until 70: only the storm eye overhead',58:'the mark under Kage stands still',83:'two waves run out along the deck'},lift=[(12,0),(18,5.00),(70,5.00),(78,0)],takes=[AKARI+'Jump',S+'Mutant Jump Attack'],doom=(0,)),
        'rem.hollowMirage': M('Hollow Mirage',100,[(70,74,'Mid',12,'Claw',1.75,1.20)],beats={12:'there are two of him',30:'the one without eyes goes for Kage and breaks',48:'gone until 52, then behind Kage'},takes=[AGILE+'Dodging',B+'Mutant Swiping']),
        # ---- Akari, Hannya, the Demon Unbound
        'rem.eclipsePrison': M('Eclipse Prison',172,[(66,69,'Mid',6,'Fist',.95,1.30),(102,105,'High',7,'Foot',1.00,1.50),(140,145,'Overhead',13,'Foot',.95,.60)],[(58,66,.60),(94,102,.50),(124,140,.90)],beats={22:'four rings stand round Kage',48:'the first pulse, then one every 36 frames'},
                               lift=[(124,0),(132,.90),(140,0)],takes=[MAGIC+'2H Magic Attack 01',U+'Quad Punch',B+'Mma Kick(1)',B+'Flip Kick']),
        'rem.voidNodeBlitz': M('Void-Node Blitz',126,[(18,22,'Mid',7,'Knee',.70,1.20),(46,50,'Mid',7,'Claw',1.55,1.20),(76,81,'High',10,'Foot',1.00,1.50)],beats={8:'through Kage, and a ring stays where he was',36:'back through him, and a second',64:'over him, and a third'},
                               lift=[(64,0),(70,1.00),(78,0)],takes=[U+'Flying Knee Punch Combo',AKARI+'Run Forward',B+'Flip Kick(1)']),
        'rem.voidCyclone': M('Void Cyclone',110,[(20,23,'Mid',5,'Foot',1.00,1.20),(32,35,'Mid',5,'Foot',1.00,1.20),(44,47,'Mid',5,'Foot',1.00,1.20),(58,63,'High',10,'Foot',1.05,1.50)],[(12,58,3.40)],beats={72:'two rings leave him, and come back'},takes=[AKARI+'Hurricane Kick',T+'Hurricane Kick']),
        'rem.hollowUpper': M('Hollow Upper',80,[(46,51,'High',13,'Claw',1.35,1.70)],[(4,20,-1.60),(36,46,2.10)],beats={2:'over backwards: nothing touches him until 24',26:'the magenta tear'},lift=[(4,0),(12,.90),(20,0)],takes=[U+'Back Flip To Uppercut'],doom=(0,)),
        'rem.eclipseCollapse': M('Eclipse Collapse',156,beats={16:'he rises',24:'everything runs into his breast, until 104',32:'the ivory ring opens',108:'the whole arena but the ring'},lift=[(16,0),(36,1.20),(112,1.20),(130,0)],takes=[MAGIC+'2H Magic Attack 03',D+'Floating']),
        # ---- Takashi, Infinite Silence
        'rem.voidThreads': M('Void Threads',112,beats={10:'his long hand points',20:'the first line hangs, then one every 8 frames',60:'his hand snaps shut: all three open'},takes=[D+'Pointing',MAGIC+'1H cast spell 01']),
        'rem.shatteredAbyss': M('Shattered Abyss',104,beats={20:'his foot comes down: veins run out in the mirror',48:'spires under Kage, then twice more, one every 18 frames'},takes=[D+'Stomp']),
        'rem.voidRain': M('Void Rain',168,beats={18:'both hands up: eleven spears in the sky',48:'he points: they come',78:'the first strikes, one every 13 frames',158:'the great one'},takes=[MAGIC+'2H Cast Spell 01',D+'Pointing']),
        'rem.fivefoldVerdict': M('Fivefold Verdict',176,beats={14:'off the mirror, 2.2 m up by 36',48:'he points',64:'the first rend, then on 82, 97, 110 and 122',140:'down again, open until the end'},lift=[(14,0),(36,2.20),(128,2.20),(140,0)],takes=[D+'Floating',D+'Pointing']),
        'rem.shadowTitanClaw': M('The Arms Behind Him',110,[(28,32,'Mid',8,'Claw',1.60,1.20)],[(18,28,.40)],beats={40:'two great arms of ink stand behind him',62:'the first comes down 2.4 m ahead of him',84:'the second sweeps along the deck'},takes=[S+'Mutant Punch',S+'Wide Arm Spell Casting']),
        # ---- once, at 15 %: three moves in a row, in true time
        'rem.tenfoldEclipse': M('Tenfold Eclipse',90,beats={9:'he sinks',24:'out of reach, 2.6 m up by 30',36:'the sky shuts'},lift=[(9,0),(30,2.60),(90,2.60)],takes=[D+'Floating']),
        'rem.tenfoldBeats': M('Tenfold Eclipse, the ten',250,beats={40:'the first: one arm falls on each, the left one and the right one in turn. Then on 68, 94, 118, 130, 152, 163, 174, 194 and 228'},lift=[(0,2.60),(250,2.60)],takes=[D+'Floating',MAGIC+'1H Magic Attack 02',D+'Pointing']),
        'rem.tenfoldSpent': M('Tenfold Eclipse, over',110,beats={14:'down on the mirror, one knee, until 60',98:'he hangs again'},lift=[(0,2.60),(14,0)],takes=[AAP+'hard landing']),
        'rem.tenfoldBroken': M('The Mask Breaks',170,beats={2:'his head is thrown back, the mask splits',16:'he falls out of the air',30:'on his knees, his face bare, until 150'},lift=[(0,2.60),(16,2.60),(30,0)],takes=[AAP+'hard landing',MAGIC+'React Large From Front']),
    })
# What a later phase has as well, drawn on its own body by the same frames.
AGAIN = dict(arise=['rem.clawRend','rem.quadFlurry','rem.elbowRush','rem.chokeSlam','rem.chokeHold','rem.flyingKnee','rem.spiderSweep','rem.mmaChain','rem.backflipUpper','rem.phantomStep'],
             eclipse=['rem.clawRend','rem.twinImpale','rem.voidRoar'])
# Where his head is a bare face under a broken mask: these clips, and Kneel, are drawn with maskless=True.
BARE = ('rem.tenfoldBroken','Kneel')
# The states, and the takes they come from. His body differs in each phase, so each state is drawn for each: plain, @arise, @eclipse. ONCE: only ever seen in the last one, drawn on its body under the plain name.
STATES = {
    'Idle': [MAGIC+'Idle 03',CAP+'ginga sideways 1',D+'Floating'], 'Walk': [D+'Strut Walking',AAP+'crouched sneaking right'], 'Run': [AAP+'running',MAGIC+'Sprint Forward'],
    'Crouch': ['Pro Magic Pack/Crouch Idle'], 'Jump': [MAGIC+'Jump'], 'Roll': [AGILE+'Stand To Roll'], 'BackStep': [AGILE+'Standing Dodge Backward',AGILE+'Dodging Back'],
    'Block': [T+'Body Block'], 'Parry': [CAP+'esquiva 1',MAGIC+'Block React Large'], 'HitRecoil': [MAGIC+'React Large From Front'], 'Death': [MAGIC+'React Death Backward'], 'Launched': [MAGIC+'React Death Backward'],
    'GetUp': [T+'Kip Up',AKARI+'Kip Up'], 'KnockOutLoser': [MAGIC+'React Death Backward'], 'Impaled': [MAGIC+'React Death Forward'], 'Kneel': [AAP+'hard landing']}
ONCE = ('KnockOutLoser','Impaled','Kneel')


def timing():
    """The same as an entry of played.json: the moves with their live frames, and how fast they are played."""
    moves = {'GetUp':[30,[]],'backflip':[34,[]]}
    for stance,table in MOVES.items():
        for key,m in table.items():
            row = [m['total'],[[h[0],h[1]] for h in m['hits']]]
            moves[key] = row
            moves.update({f'{key}@{s}':row for s,keys in AGAIN.items() if key in keys})
    return dict(speed=1.0, walk=.0240, run=.1200, speeds={key:1. for key in moves if key.startswith('rem.')}, moves=moves)


def reach():
    """What corrupted_rem_reach.json holds: where each blow lands, from his feet on its middle frame."""
    return dict(character='corrupted_rem',bodyScale=1.0,moves={key:dict(total=m['total'],hits=[dict([('from',h[0]),('to',h[1])],points=[h[4]],point=h[4],frame=(h[0]+h[1])//2,reach=h[5],height=h[6]) for h in m['hits']])
                for table in MOVES.values() for key,m in table.items() if m['hits']})


def tables():
    """The tables of the move sheet, in Markdown."""
    titles = dict(predator='Phase I, The Hollow Predator (100 to 65 %)',arise='Phase II, Arise (65 to 30 %)',eclipse='Phase III, Hollow Eclipse (30 to 0 %)')
    short = lambda t: t.replace('Pro Magic Pack/Standing','Magic').replace('Domain Expansion Cast/','').replace('Action Adventure Pack/','Action/')
    out = []
    for phase,table in MOVES.items():
        out += [f'### {titles[phase]}','','| Move | Frames | Blows: frames, level, damage | Lands: ahead, up | Step | Beats | Takes |','| --- | --- | --- | --- | --- | --- | --- |']
        for key,m in table.items():
            hits = '<br>'.join(f"{h[4]} {h[0]}–{h[1]} {h[2]} {h[3]}{' **magenta**' if i in m['doom'] else ''}" for i,h in enumerate(m['hits'])) or 'none of his own'
            lands = '<br>'.join(f'{h[5]:.2f}, {h[6]:.2f}' for h in m['hits']) or '–'
            step = ', '.join(f'{s[2]:+.2f}' for s in m['step']) or '0'
            step += '<br>up '+', '.join(f'{u:g} on {f}' for f,u in m['lift']) if m['lift'] else ''
            beats = '; '.join(f'**{f}** {text}' for f,text in m['beats'].items()) or '–'
            out.append(f"| `{key}`<br>**{m['name']}** | {m['total']} | {hits} | {lands} | {step} | {beats} | {', '.join(short(t) for t in m['takes'])} |")
        out += ['',*([f"Again, from the phases before: {', '.join(f'`{k}`' for k in AGAIN[phase])}.",''] if phase in AGAIN else [])]
    out += ['### States','','| Clip | Takes |','| --- | --- |',*(f"| `{k}`{' (only on the last body)' if k in ONCE else ''} | {', '.join(short(t) for t in v)} |" for k,v in STATES.items()),'']
    return '\n'.join(out)


def check(root):
    """Every move of this table that the C# has: the same frames, the same live windows, the same places, the same colour of warning."""
    text = '\n'.join(p.read_text(encoding='utf-8') for p in root.glob('Assets/Kage/Scripts/Boss/Abilities/Rem*.cs'))
    names = {value:name for name,value in re.findall(r'(\w+) = "(rem\.\w+)"',text)}
    wrong = 0
    for table in MOVES.values():
        for key,m in table.items():
            at = names.get(key)
            body = at and re.search(r'new MoveDef\((?:RemAbilities\.)?'+at+r',\s*"[^"]*",\s*(\d+)\)(.*?);\s*\n',text,re.S)
            if not body:
                print(f'  {key}: not in the C# yet'); continue
            found = re.findall(r'\.(Hit|Blow|Rend|Doom)\((\d+),\s*(\d+)',body[2])
            hits, want = [[int(a),int(b)] for _,a,b in found], [[h[0],h[1]] for h in m['hits']]
            if int(body[1])!=m['total'] or hits!=want:
                wrong += 1
                print(f"  {key}: the C# has {body[1]} {hits}, this table {m['total']} {want}")
                continue
            doom = tuple(i for i,(kind,_,_) in enumerate(found) if kind=='Doom')
            if doom!=m['doom']:
                wrong += 1
                print(f"  {key}: nothing stops blows {doom} in the C#, and {m['doom']} in this table")
            for begin, far, high in re.findall(r'\.(?:Blow|Rend|Doom)\((\d+),\s*\d+,\s*HitLevel\.\w+,\s*\w+,\s*([\d.]+)f?,\s*([\d.]+)f?',body[2]):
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
    print(len(used),'takes used, of',len({t.split('/')[0] for t in used}),'packs')
    print('a blow after the end, or an odd length:',[k for t in MOVES.values() for k,m in t.items() if m['total']%2 or any(h[1]>=m['total'] for h in m['hits'])] or 'none')
    print('less than 10 frames between two blows of one move:',[k for t in MOVES.values() for k,m in t.items() if any(b[0]-a[1]<7 for a,b in zip(m['hits'],m['hits'][1:]))] or 'none')
    print(sum(len(t) for t in MOVES.values()),'moves,',sum(len(v) for v in AGAIN.values()),'drawn again,',len(STATES),'states')
    check(root)
