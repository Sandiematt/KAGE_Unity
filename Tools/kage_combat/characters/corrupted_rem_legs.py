"""The legs of Corrupted Rem: full trousers gathered over the shin, the wrapped shins, the sandals. CHRIST'S from 2027-01-02 on.
HOW FAR: both legs of the side view (Idle) are traced and right, and go round the knee. STILL OPEN: the legs of the wide stance (the far thigh level and the shin upright under it, the near leg
stretched out behind, the near sandal that points at us), and which pattern shows when (how far the thigh is from upright, how far the knee is bent, self.clip's toes).

A leg is one line from the hip round the knee to the calf, where the trousers are gathered; the shin is a line from the knee to the ankle; the sandal turns about the ankle.
"""
from characters.corrupted_rem_flat import Along, Fixed, lerp, limb

PATTERNS = [
    dict(name='leg far side', picture='side', tones=('ink', 'cloth', 'coat'),
         outline=[(271,613),(278,672),(300,672),(300,645),(314,638),(318,700),(322,735),(327,761),(305,790),(304,807),(293,812),(248,813),(229,806),(232,792),(250,765),(271,742)],
         under=[([(244,545),(312,552),(316,640),(318,700),(271,742),(262,640)],'ink')],
         over=[([(292,560),(310,566),(312,660),(300,668)],'coat')]),
    dict(name='leg near side', picture='side', tones=('ink', 'cloth'),
         outline=[(136,731),(150,712),(183,702),(211,684),(222,655),(240,628),(256,606),(270,613),(271,742),(262,755),(240,780),(231,790),(222,796),(219,809),(197,813),(146,813),(136,800),(141,789),(126,763),(136,748)],
         under=[([(136,740),(150,690),(170,620),(186,545),(250,530),(272,560),(271,640),(230,700)],'ink')],
         over=[([(196,560),(226,552),(214,640),(184,690),(172,690)],'cloth'),
               ([(238,552),(258,556),(246,624),(226,646)],'cloth')]),
    dict(name='shin far side', picture='side', tones=('ink', 'wrap'),
         outline=[(247,806),(294,806),(293,825),(290,850),(292,882),(260,888),(257,866),(255,850),(251,835),(247,826)],
         under=[([(247,812),(252,780),(290,780),(294,812)],'wrap'),
               ([(259,880),(292,876),(292,900),(260,900)],'wrap')]),
    dict(name='shin near side', picture='side', tones=('ink', 'wrap'),
         outline=[(144,806),(198,808),(193,824),(186,838),(179,856),(173,872),(169,888),(135,886),(140,866),(139,850),(143,835)],
         under=[([(144,812),(150,780),(190,780),(198,810)],'wrap'),
               ([(137,880),(170,880),(168,900),(136,900)],'wrap')]),
    dict(name='foot far side', picture='side', tones=('ink', 'coat', 'linen', 'linendeep'),
         outline=[(255,884),(292,878),(297,888),(310,896),(330,914),(350,920),(361,930),(365,938),(360,944),(300,943),(247,942),(246,932),(250,928),(252,908),(258,904)]),
    dict(name='foot near side', picture='side', tones=('ink', 'coat', 'linen', 'linendeep'),
         outline=[(130,880),(150,882),(169,884),(170,898),(175,905),(182,920),(188,921),(203,930),(210,940),(206,948),(150,947),(112,944),(112,936),(119,934),(119,920),(124,911),(130,900)]),
]


class Legs:
    def leg_parts(self):
        P, T = self.P, self.T
        for side,name in (('Left','far side'),('Right','near side')):
            hip, knee, ankle = side+'hip', side+'knee', side+'ankle'
            self.lay('shin '+name,'shin '+name,Along(*([K[knee],lerp(K[knee],K[ankle],.5),K[ankle],lerp(K[knee],K[ankle],1.2)] for K in (P,T))))
            self.lay('foot '+name,'foot '+name,Fixed(P[ankle],T[ankle],T[side+'foot_turn']))
            self.lay('leg '+name,'leg '+name,Along(*(limb(K[hip],K[knee],lerp(K[knee],K[ankle],.47)) for K in (P,T))))
