"""The coat of Corrupted Rem below the belt, and the belt with its ends. CHRIST'S from 2027-01-02 on.
HOW FAR: the side view (Idle) is traced and right: five torn panels, the slate robe and one belt end. STILL OPEN: the patterns of the wide stance (the coat flying back, the violet piece between
his legs, both belt ends and the knot), of the back and the front; which of them shows when (the wind, how far his hips are turned, how far his legs stand apart); cloth over a raised thigh.

Each panel hangs on a chain (self.loose) from a place on his belt: along the line it was painted along at the wind of his stance (.3), down without any, out behind him in a storm.
"""
from characters.corrupted_rem_flat import rot

PATTERNS = [
    dict(name='coat far', picture='side', tones=('ink', 'coat'), torn=True,
         outline=[(309,552),(320,590),(332,640),(343,684),(336,678),(326,660),(321,648),(326,690),(332,700),(337,724),(331,714),(327,718),(321,737),(317,700),(313,640)],
         under=[([(296,445),(312,552),(318,700),(300,600)],'ink'),
               ([(321,650),(322,735),(314,690),(314,620)],'ink')],
         line=[(296,440),(310,540),(320,630),(330,722)]),
    dict(name='coat rear', picture='side', tones=('ink', 'coat'), torn=True,
         outline=[(100,630),(80,640),(66,655),(58,680),(28,715),(10,765),(20,770),(52,738),(64,724),(78,726),(97,712),(122,672),(146,640),(165,603),(146,629),(128,624)],
         under=[([(188,452),(230,452),(215,560),(175,640),(146,640),(128,624),(100,630),(150,560)],'ink')],
         line=[(208,440),(196,500),(170,560),(130,620),(90,680),(50,730),(16,764)]),
    dict(name='coat back', picture='side', tones=('ink', 'coat', 'violet', 'violetdeep'), torn=True,
         outline=[(207,446),(188,447),(184,456),(179,472),(161,497),(158,520),(149,555),(124,602),(100,616),(78,626),(57,643),(38,668),(48,670),(66,651),(84,640),(100,631),(128,626),(146,631),(168,600),(191,555),(204,510),(208,470)],
         under=[([(188,449),(184,436),(215,432),(210,470)],'ink')],
         line=[(200,440),(186,490),(170,540),(150,585),(118,615),(80,635),(44,664)]),
    dict(name='coat side', picture='side', tones=('ink', 'coat', 'violet', 'violetdeep'), torn=True,
         outline=[(207,444),(243,438),(250,500),(255,530),(240,590),(231,630),(222,652),(219,664),(211,685),(204,687),(190,693),(183,703),(165,702),(150,714),(136,732),(134,745),(120,775),(112,824),(100,826),(60,872),(30,862),(34,800),(48,772),(58,748),(72,735),(97,712),(122,672),(146,640),(170,605),(190,555),(203,510),(207,470)],
         over=[([(220,480),(225,473.8),(277.5,510),(277.5,530),(250,522.5),(240,513.8),(223.8,499.5)],'ink'),
               ([(207,446),(207,432),(246,430),(246,470)],'ink'),
               ([(226.2,500),(241.2,513),(235,555),(220,575),(207.5,560)],'coat'),
               ([(222,470),(232,468),(262,496),(262,514),(240,500),(222,488)],'ink')],
         line=[(226,440),(222,500),(206,560),(182,620),(150,680),(112,738),(76,790),(44,850)]),
    dict(name='robe side', picture='side', tones=('ink', 'slate'),
         outline=[(250,500),(262,520),(300,535),(312,560),(314,600),(315,636),(299,643),(296,610),(278,606),(254,604),(236,640),(223,657),(220,650),(234,612),(250,550)],
         over=[([(240,440),(300,440),(312,560),(297,575),(276,560),(262,540),(247,520)],'ink'),
               ([(277,553),(300,560),(302,606),(277,606)],'ink')],
         line=[(262,440),(266,530),(266,650)]),
    dict(name='belt end', picture='side', tones=('ink', 'linen'),
         outline=[(277,553),(283,553),(293,562),(298,566),(300,600),(302,674),(289,672),(275,675),(276,600)],
         under=[([(280,440),(292,440),(298,566),(277,560)],'linen')],
         line=[(286,440),(287,500),(288,560),(289,620),(289,674)]),
]


# part, a number of its own for its wave, the angle it hangs at without wind, the angle it streams at in a storm (180 straight back, 270 straight down), how much it waves calm and in the wind
HANGS = [('coat far',0,272.,215.,(2.,8.)), ('coat rear',1,262.,190.,(2.,8.)), ('coat back',2,262.,184.,(2.,8.)), ('robe side',4,270.,240.,(1.2,5.)), ('belt end',5,270.,236.,(1.2,5.)), ('coat side',3,266.,196.,(2.,8.))]


class Coat:
    def coat_parts(self):
        P, T = self.P, self.T
        for part,k,hang,stream,wave in HANGS:
            self.loose(part,T['belt']+rot(self.line_of(part)[0]-P['belt'],T['hips_turn']),T['hips_turn'],k,hang=hang,stream=stream,wave=wave)
