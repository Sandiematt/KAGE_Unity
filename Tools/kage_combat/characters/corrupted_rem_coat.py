"""The coat of Corrupted Rem below the belt, the slate robe in its opening, and the belt with its knot and two flat ends.

Every panel is a print out of the owner's picture on a net (corrupted_rem_net.py) that hangs on a simulated chain from his belt. Each has two painted shapes: as it hangs back and down beside him (side
view) and as it streams out behind him (wide stance). The wind says which: at .3 a panel is led along the line it has in the one picture, from .62 on along that in the other, at 1.3 it flies level, and
without any it hangs. Its breadth goes over from one to the other without a step; its paint and its torn end are always those of one picture, whole. corrupted_rem_prints.py makes the sheet out of this.
"""
from math import cos, radians, sin
import numpy as np
from characters.corrupted_rem_flat import JOINTS, Fixed, dense, frames, lerp, place, rot
from characters.corrupted_rem_legs import OnDeck, mirrored
from characters.corrupted_rem_net import Net, ribs

BACK = dict(picture='side', tones=('ink', 'coat', 'violet'), torn=True,
    outline=[(209,446),(188,447),(184,452),(177,472),(159,497),(157,520),(147,555),(122,602),(100,614),(78,624),(55,643),(36,668),(48,672),(64,651),(82,641),(100,631),(128,626),(146,630),(160,604),(184,560),(200,520),(213,470)],
    under=[([(188,449),(184,432),(222,432),(216,480),(205,520),(190,560),(200,500),(210,470)],'ink')],
    line=[(200,440),(186,490),(170,540),(150,585),(118,615),(80,635),(44,664)])
BACK_BLOWN = dict(picture='wide', tones=('ink', 'violet'), torn=True,
    outline=[(1066,580),(1050,577),(1020,565),(993,555),(965,572),(948,585),(940,590),(905,585),(886,587),(862,600),(860,608),(882,603),(880,612),(890,610),(905,604),(925,592),(950,594),(985,598),(1012,598),(1040,590)],
    under=[([(1060,582),(1100,540),(1180,540),(1120,590),(1060,606),(1010,612),(1012,597),(1040,589)],'ink'), ([(925,591),(950,593),(985,597),(1012,597),(1010,611),(960,606),(925,602)],'violet')],
    line=[(1140,546),(1104,560),(1060,582),(1020,582),(985,580),(945,588),(900,596),(862,606)])
REAR = dict(picture='side', tones=('ink', 'coat'), torn=True,
    outline=[(100,630),(84,638),(66,653),(56,680),(26,715),(8,765),(20,772),(52,738),(64,724),(78,726),(97,712),(122,672),(146,640),(165,603),(146,629),(128,624)],
    under=[([(184,438),(236,438),(220,540),(178,622),(140,690),(97,714),(122,672),(146,640),(100,630),(130,600),(158,540)],'ink')],
    over=[([(168,590),(186,540),(200,470),(212,462),(206,520),(184,584),(150,646),(142,636)],'coat')],
    line=[(208,440),(196,500),(170,560),(130,620),(90,680),(50,730),(16,764)])
REAR_BLOWN = dict(picture='wide', tones=('ink', 'coat', 'violet'), torn=True,
    outline=[(1066,580),(1040,589.5),(1012,597),(985,598),(950,594),(925,592),(905,597),(902,605),(890,611),(876,612),(860,620),(820,640),(820,680),(850,708),(864,700),(884,682),(898,668),(896,684),(908,682),(930,672),(946,680),(947,665),(968,649),(1002,622),(1058,584)],
    under=[([(1056,586),(1090,545),(1180,545),(1150,640),(1100,690),(1050,702),(1012,696),(985,674),(966,651),(1002,622)],'ink')],
    over=[([(1020,604),(1060,590),(1100,560),(1150,548),(1120,580),(1080,606),(1040,622)],'coat')],
    line=[(1138,546),(1098,570),(1052,592),(1000,612),(950,620),(902,632),(866,654),(842,680)])
SIDE = dict(picture='side', tones=('ink', 'coat', 'violet'), torn=True,
    outline=[(207,444),(243,438),(250,500),(255,530),(240,590),(231,630),(222,652),(219,664),(212,685),(204,687),(190,693),(183,703),(165,702),(150,714),(137,730),(135,745),(121,775),(113,824),(98,828),(60,874),(28,864),(32,800),(46,772),(56,748),(71,735),(97,712),(122,672),(146,640),(170,605),(190,555),(203,510),(207,470)],
    under=[([(210,440),(203,470),(199,510),(186,553),(166,602),(142,637),(118,669),(95,710),(112,706),(150,660),(200,580),(222,500)],'ink')],
    over=[([(229,466),(240,460),(287,500),(287,530),(262,522),(250,509),(234,492)],'ink'), ([(207,446),(207,432),(246,430),(246,470),(228,458)],'ink'), ([(222,462),(229,455),(244,470),(240,520),(232,560),(222,575),(215,520),(226,487)],'coat'), ([(246,520),(242,470),(246,462),(264,500),(262,530)],'ink')],
    line=[(226,440),(222,500),(206,560),(182,620),(150,680),(112,738),(76,790),(44,850)])
SIDE_BLOWN = dict(picture='wide', tones=('ink', 'coat', 'violet'), torn=True,
    outline=[(1104,546),(1100,553),(1074,554),(1060,580),(1040,593),(1002,622),(966,648),(942,668),(928,682),(918,690),(880,708),(845,745),(843,765),(857,765),(866,761),(884,766),(900,760),(930,752),(946,735),(947,726),(958,732),(980,710),(996,692),(1014,674),(1042,660),(1052,634),(1063,622),(1086,618),(1128,616),(1150,602),(1166,580),(1180,548)],
    under=[([(1104,534),(1184,534),(1180,552),(1100,554)],'ink')],
    over=[([(1034,645),(1046,629),(1062,632),(1044,662)],'ink')],
    line=[(1142,546),(1116,574),(1082,600),(1042,624),(1002,648),(962,680),(922,712),(868,752)])
INNER = dict(picture='wide', tones=('ink', 'violetdim'), torn=True,
    outline=[(1231,735),(1226,750),(1208,775),(1186,800),(1172,794),(1150,808),(1120,828),(1114,822),(1132,800),(1138,786),(1126,786),(1118,788),(1120,780),(1140,771),(1185,746)],
    under=[([(1120,786),(1140,771),(1185,745),(1231,735),(1222,690),(1190,654),(1150,654),(1142,690),(1130,730)],'violetdim')],
    over=[([(1122,790),(1142,777),(1186,753),(1228,741),(1218,692),(1188,658),(1152,658),(1146,690),(1130,730)],'violetdim')],
    line=[(1160,560),(1168,640),(1176,700),(1170,755),(1150,790),(1122,820)])
ROBE = dict(picture='side', tones=('ink', 'slate'),
    outline=[(252,505),(262,520),(276,545),(300,560),(312,575),(314,600),(315,636),(299,643),(296,610),(278,606),(254,604),(236,640),(223,657),(219,654),(232,612),(250,540)],
    under=[([(244,440),(304,440),(312,560),(312,600),(252,604),(248,520)],'ink')],
    over=[([(253,530),(266,544),(272,490),(268,446),(258,446),(256,490)],'slate'), ([(276,604),(302,604),(302,560),(277,552)],'ink'), ([(271,555),(277,580),(284,500),(282,452),(276,452),(272,500)],'slate'), ([(300,580),(306,600),(300,500),(294,452),(290,452),(294,520)],'slate')],
    line=[(262,440),(266,530),(266,650)])
ROBE_BLOWN = dict(picture='wide', tones=('ink', 'slate'),
    outline=[(1182,547),(1196,547),(1192,600),(1190,658),(1172,656),(1146,660),(1122,682),(1104,661),(1085,649),(1062,641),(1045,639),(1029,643),(1043,631),(1063,622),(1086,618),(1128,616),(1150,602),(1166,580),(1178,549)],
    under=[([(1176,552),(1180,532),(1236,532),(1232,640),(1190,659),(1192,600)],'ink')],
    over=[([(1182,612),(1188,656),(1210,658),(1214,600),(1206,545),(1196,545),(1192,590)],'ink')],
    line=[(1186,546),(1172,590),(1146,636),(1121,682)])
END_LONG = dict(picture='side', tones=('ink', 'tail'),
    outline=[(279,553),(284,553),(293,562),(298,567),(300,600),(303,676),(289,674),(275,677),(276,600)],
    under=[([(281,440),(292,440),(298,568),(278,560)],'tail')],
    line=[(286,440),(287,500),(288,560),(289,620),(289,676)])
END_LONG_BLOWN = dict(picture='wide', tones=('ink', 'tail'),
    outline=[(1190,543),(1196,536),(1203,536),(1204,560),(1204,620),(1206,660),(1210,725),(1198,728),(1184,736),(1188,690),(1192,640),(1192,622),(1182,614),(1186,580)],
    line=[(1200,536),(1194,580),(1192,620),(1196,664),(1197,734)])
END_SHORT = dict(picture='wide', tones=('ink', 'tail'),
    outline=[(1203,556),(1209,552),(1219,590),(1224,630),(1229,692),(1216,686),(1206,684),(1205,640),(1203,590)],
    under=[([(1201,536),(1213,536),(1214,575),(1203,575)],'tail')],
    line=[(1207,540),(1207,580),(1212,630),(1217,688)])
BELT = dict(picture='wide', tones=('ink', 'sash'),
    outline=[(1104,541),(1118,527),(1146,522),(1160,523),(1210,527),(1238,533),(1234,543),(1236,552),(1210,549),(1150,548),(1112,550)],
    over=[([(1186,527),(1224,530),(1224,540),(1186,536.5)],'sash'),([(1186,539.5),(1222,542.5),(1222,547),(1186,544)],'sash')],
    at=(1172,540))
KNOT = dict(picture='wide', tones=('ink', 'tail'),
    outline=[(1188,546),(1194,536),(1198,529),(1210,528),(1217,533),(1219,542),(1212,548),(1204,549),(1203,546),(1194,552)],
    at=(1203,540))

# From behind: the two tails, violet along the slit and along the hem.
TAIL_LEFT = dict(picture='back', tones=('ink','coat','violet'), torn=True,
    outline=[(626,436),(673,436),(674,500),(668,560),(661,612),(658,660),(658,698),(654,700),(648,692),(640,685),(636,689),(630,682),(625,676),(612,686),(602,692),(597,697),(596,690),(602,676),(601,668),(590,682),(580,684),(574,690),(566,698),(560,710),(552,730),(546,728),(540,716),(528,716),(528,700),(545,680),(560,660),(549,664),(552,650),(566,612),(584,570),(592,545),(600,508),(604,490),(613,468),(612,448)],
    under=[([(626,438),(626,424),(676,424),(674,500),(660,470)],'ink')],
    line=[(650,428),(641,500),(626,570),(606,630),(586,680),(558,722)])
TAIL_RIGHT = dict(picture='back', tones=('ink','coat','violet'), torn=True,
    outline=[(672,436),(726,436),(737,448),(736,466),(746,494),(754,530),(763,575),(771,608),(775,640),(788,664),(797,690),(806,715),(812,740),(806,748),(796,740),(786,726),(776,712),(768,712),(760,700),(748,686),(738,678),(728,684),(722,668),(716,660),(704,648),(694,643),(687,646),(684,600),(680,560),(674,515)],
    under=[([(670,438),(670,424),(726,424),(726,438)],'ink')],
    line=[(700,428),(708,500),(720,570),(736,630),(758,680),(800,738)])

# Square to us: the two front panels, cut away to both sides.
SKIRT_RIGHT = dict(picture='front', tones=('ink','coat','violet'), torn=True,
    outline=[(418,596),(484,596),(476,640),(440,720),(397,836),(372,895),(342,960),(322,1014),(315,1004),(312,992),(305,997),(298,986),(288,1000),(278,1010),(262,1024),(250,1042),(238,1034),(225,1052),(210,1077),(195,1092),(178,1088),(180,1040),(200,1000),(236,950),(286,880),(320,830),(348,770),(383,685),(403,628),(406,612)],
    under=[([(408,612),(416,580),(500,580),(484,640),(440,660)],'ink')],
    line=[(456,588),(436,680),(396,780),(344,870),(288,950),(206,1070)])
SKIRT_LEFT = mirrored(SKIRT_RIGHT,1026)

# Paints of this sheet alone.
TONES = dict(sash=(140,122,143),tail=(192,168,176),violetdim=(119,76,127))
LINKS, LONG = 8, 52.
STEPS = tuple(6.*i for i in range(LINKS+1))

# The panels: how each is painted in his stance and blown, its number (each has a wave of its own), the angle it hangs at without wind and the one it streams at in a storm (180 straight back, 270 down),
# and how much it waves, calm and in the wind.
PANELS = {
    'inner':      (INNER, INNER, 6, 268., 206., (1.5,7.)),
    'coat rear':  (REAR, REAR_BLOWN, 1, 262., 190., (2.,8.)),
    'coat back':  (BACK, BACK_BLOWN, 2, 262., 183., (2.,8.)),
    'robe side':  (ROBE, ROBE_BLOWN, 4, 268., 232., (1.,3.)),
    'coat side':  (SIDE, SIDE_BLOWN, 3, 266., 196., (2.,8.)),
    'long end':   (END_LONG, END_LONG_BLOWN, 5, 270., 226., (1.5,7.)),
    'short end':  (END_SHORT, END_SHORT, 7, 272., 218., (1.5,8.)),
    'skirt right':(SKIRT_RIGHT, SKIRT_RIGHT, 10, 262., 196., (1.5,6.)),
    'skirt left': (SKIRT_LEFT, SKIRT_LEFT, 11, 278., 204., (1.5,6.)),
    'tail left':  (TAIL_LEFT, TAIL_LEFT, 8, 262., 186., (2.,8.)),
    'tail right': (TAIL_RIGHT, TAIL_RIGHT, 9, 268., 192., (2.,8.)),
}
# Blown, it flies behind the tail it lay on.
OVER = {'coat back':'coat behind'}
# What is seen of it from behind, and only from there, with the place each takes.
BEHIND = {'tail left':'coat back','tail right':'coat side'}
# And what is seen only when he stands square to us.
SQUARE = {'skirt right':'coat side','skirt left':'coat back'}
AHEAD = ('coat side','coat back','robe side','long end','short end','knot')
PRINTS = {f'{part}|{way}':key for part,(calm,blown,*_) in PANELS.items() for way,key in (('calm',calm),('blown',blown)) if way=='calm' or key is not calm}
STAMPS = {'belt':BELT, 'knot':KNOT}


def line_of(key):
    return dense([place(key['picture'],*p) for p in key['line']],LINKS+1)


def painted(key):
    line = line_of(key)
    return line, frames(dense([place(key['picture'],*p) for p in key['line']]))[0][np.linspace(0,159,LINKS+1).round().astype(int)], STEPS, LONG


def angles(line):
    d = np.diff(line,axis=0)
    return np.degrees(np.unwrap(np.arctan2(d[:,1],d[:,0])))%360


def told(key):
    line = line_of(key)
    return dict(angles=angles(line),long=np.hypot(*np.diff(line,axis=0).T),root=line[0]-JOINTS[key['picture']]['belt'])


TOLD = {part:(told(calm),told(blown)) for part,(calm,blown,*_) in PANELS.items()}
KNOT_CALM = 3.5            # mm the knot is further ahead in the side view than in the wide stance
TOLD['short end'][0]['root'] = TOLD['short end'][0]['root']+(KNOT_CALM,0)
for tail,way in (('tail left',203),('tail right',212),('skirt right',212),('skirt left',236)):            # painted hanging still: the wind takes them both the same way
    a = TOLD[tail][0]['angles']
    TOLD[tail] = (TOLD[tail][0],dict(TOLD[tail][0],angles=way+.5*(a-a.mean())))
BEND = 27.                  # degrees from one link to the next, at most
STREAMS = .3, .62           # the winds of the two pictures


def eased(way, led, free=1.):
    """The ways of a chain's links, without the folds it is pushed into when he drops faster than it: cloth bends, it does not crumple into a zigzag, and near the belt it does not stand up against the way
    it is led."""
    off = (way-led+180)%360-180
    far = (30+60*np.linspace(0,1,len(way)))*free
    way = led+np.clip(off,-far,far)
    for _ in range(2):
        way = np.concatenate([way[:1],way[:-2]*.25+way[1:-1]*.5+way[2:]*.25,(way[-2:-1]+way[-1:])/2])
    for i in range(1,len(way)):
        way[i] = way[i-1]+min(BEND,max(-BEND,way[i]-way[i-1]))
    return way


class Coat:
    def coat_parts(self):
        T, A = self.T, self.A
        facing = self.facing()
        front = min(1,max(0,(abs(A.get('hips_yaw',0))-44)/8))          # his belly toward us: the knot comes from the edge of him to the middle
        part_of = lambda v: min(1,max(0,v))
        blown, painted_ = (part_of((w-STREAMS[0])/(STREAMS[1]-STREAMS[0])) for w in (self.wind,self.paint_wind()))
        yaw = (A.get('hips_yaw',0)+180)%360-180
        raised, other = self.bends('Right')[-1], self.bends('Left')[-1]
        # Which drawing of each: none changes before it is clearly the other one's turn.
        behind = part_of(min((-yaw-28)/34,(yaw+172)/34))
        upright = part_of((45-max(abs(raised),abs(other)))/30)*(self.view()=='front')
        back = self.wear('coat from',{'back':behind,'side':1-behind})=='back'
        square = self.wear('coat square',{'yes':upright,'no':1-upright})=='yes'
        paint_ = self.wear('coat',{'blown':painted_,'calm':1-painted_},.6)=='blown'
        ends = self.wear('belt ends',{'blown':front,'calm':1-front})=='blown'
        for part in PANELS:
            turned, mix, paint = 0., blown, paint_
            shown = part!='inner' or self.runs() or self.more('inner tail',abs(raised-other),30,9)          # the far tail shows only between his legs
            away = [*(AHEAD if back else BEHIND),*(('coat side','coat back') if square else SQUARE)]
            shown = shown and part not in away
            if part=='robe side':
                turned = 26*np.tanh(max(0,raised-8)/40)          # it hangs down over the thigh, and is no flag beyond it
            elif 'end' in part:
                mix, paint = front, ends
            self.panel(part,mix,turned,facing,shown,paint)
        self.lay('belt','belt',Fixed(JOINTS['wide']['belt'],T['belt']+rot((lerp(.9,0,front)*facing,0),T['hips_turn']),T['hips_turn'],facing,lerp(.93,1,front)))
        if not back:
            self.lay('knot','knot',Fixed(JOINTS['wide']['belt'],T['belt']+rot((lerp(KNOT_CALM,0,front)*facing,0),T['hips_turn']),T['hips_turn'],facing))

    def paint_wind(self):
        """The wind that says which of its two pictures a panel shows. In a loop it is the mean one: else the paint would change to and fro with every breath of it."""
        winds = self.clip.get('wind')
        return float(np.mean(winds)) if self.clip.get('loop') and isinstance(winds,(list,tuple)) and not any(isinstance(w,str) for w in winds) else self.wind

    def led(self, calm, blown, mix, hang, stream, still=False):
        """The way a panel is led at the wind of now, link by link."""
        s, w = np.linspace(0,1,LINKS), self.wind
        a = lerp(calm,blown,mix)
        # Blown from behind it is a sail: it falls from the belt, fills, and its end hangs again.
        keys = [(-1.2,np.interp(s,(0,.35,.7,1),(284,322,347,334))+.25*(hang-266)),(-.35,np.interp(s,(0,.5,1),(280,300,304))),(0.,calm if still else hang+.35*(calm-calm.mean())),(STREAMS[0],a),(STREAMS[1],a),(1.3,stream+.4*(blown-blown.mean()))]
        if w<0:
            w *= min(1,(270-stream)/80)          # what hardly streams behind him is hardly blown ahead of him
        for (w0,a0),(w1,a1) in zip(keys,keys[1:]):
            if w<=w1:
                break
        return a0+(a1-a0)*min(1,max(0,(w-w0)/(w1-w0)))

    def panel(self, part, mix, turned, facing, shown, paint):
        calm, blown, k, hang, stream, wave = PANELS[part]
        a, b = TOLD[part]
        s = np.linspace(0,1,LINKS)
        way = self.led(a['angles'],b['angles'],mix,hang,stream,part in BEHIND or part in SQUARE)+turned+self.T['hips_turn']*(1-s)*.8*facing
        way = way+(wave[0]+wave[1]*max(0,abs(self.wind)-.3))*s*np.sin(self.beat(.21)+1.9*k-3.6*s)
        root = self.T['belt']+rot(lerp(a['root'],b['root'],mix)*(facing,1),self.T['hips_turn'])
        if turned:
            way = np.minimum(way,352)          # over a thigh, but not up into the air
        told = self.walked(root,way,a['long'],facing)
        path = self.hang(part,told,.34,.70)
        if self.clip.get('loop') and 'period' in self.clip:          # step after step his hips go up and down under it, and it would beat with them
            path = [p+(np.asarray(q)-p)*.4 for p,q in zip(told,path)]
        if not shown:
            return
        # The chain keeps its length; the cloth is as long as it is painted at this wind.
        d = np.diff(np.array(path),axis=0)
        path = self.walked(root,eased(np.degrees(np.arctan2(d[:,1],d[:,0]*facing)),way,.45 if part=='robe side' else 1.),lerp(a['long'],b['long'],mix),facing)
        over = paint and blown is not calm
        print_ = f"{part}|{'blown' if over else 'calm'}"
        wide = lerp(*(np.array(self.parts_of[f'{part}|{w}']['reach']) for w in (('calm','blown') if blown is not calm else ('calm','calm'))),mix)
        line = np.array(path)
        back, front = ribs(line,frames(line)[0],wide,facing)
        if part=='coat side':          # at the belt it stays within the belt, however he is bent over
            ahead = rot((facing,0),self.T['hips_turn'])
            for edge in front[:4]:
                edge -= ahead*max(0,(edge-self.T['belt'])@ahead-6)
        self.lay((OVER.get(part,part) if over else {**BEHIND,**SQUARE}.get(part,part))+'|'+print_,print_,OnDeck(Net(STEPS,back,front)))

    def walked(self, root, way, long, facing):
        """The places of a chain that goes these ways from its root. What would go into the deck lies on it."""
        out = [np.asarray(root,float)]
        for a,l in zip(way,long):
            d = np.array((cos(radians(a))*facing,sin(radians(a))))*l
            if out[-1][1]+d[1]<1.2:
                down = max(-l,min(0,1.2-out[-1][1]))
                d = np.array(((1 if d[0]*facing>.3*l else -1)*facing*(l*l-down*down)**.5,down))
            out.append(out[-1]+d)
        return out
