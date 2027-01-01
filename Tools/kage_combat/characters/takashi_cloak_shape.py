"""The shape of Takashi's cloak in numbers, for the model (takashi_cloak.py, in Blender) and for what is printed on it (takashi_cloak_cloth.py, outside it)."""

PX, HIPS, DECK = .0964, 620, 988        # the owner's picture of phase I: mm to a pixel, where his hips and the deck are in it
CLOTH, CAPELET = .88, .90               # the drawing of the cloth: where the hem of the cloak is on it, and where the capelet begins below that
WAIST = .22                             # how far down the cloth it leaves his trunk and hangs in cords
# Each cord from his right front edge round his back to the left one: how far round the cloth it lies, mm it lies nearer (-) or further than his hips, and its way down in the picture.
STREAMS = [
    (.000,-11,(378,455),(345,560),(315,670),(295,748)), (.070,-13,(368,445),(320,560),(265,660),(222,745)), (.135,-13,(360,435),(290,560),(203,670),(143,764)),
    (.200,-12,(350,432),(258,556),(123,682),(62,806)), (.235,-7,(355,425),(285,540),(190,645),(128,742)), (.270,-7,(358,420),(280,530),(145,612),(75,705)),
    (.300,-3,(365,412),(287,520),(140,584),(30,665)), (.325,2,(372,430),(295,550),(160,620),(47,712)), (.345,6,(385,445),(310,575),(185,680),(92,776)),
    (.370,9,(400,460),(325,600),(195,712),(72,813)), (.400,12,(415,475),(345,620),(225,745),(104,851)), (.440,14,(430,480),(365,620),(260,765),(152,864)),
    (.500,16,(445,480),(385,620),(300,780),(240,922)), (.525,14,(455,480),(400,620),(325,770),(266,880)), (.570,16,(475,480),(430,620),(375,770),(330,893)),
    (.620,14,(495,480),(455,620),(420,770),(392,880)), (.700,16,(520,480),(500,620),(490,770),(488,921)), (.750,14,(545,480),(530,620),(515,770),(506,876)),
    (.820,16,(575,480),(580,620),(592,770),(600,886)), (.920,15,(600,480),(630,620),(665,770),(694,893)), (1.00,14,(615,470),(640,620),(672,760),(690,862))]
BEHIND_HIM = 6.3        # the cords up to here, in the wind, are on our side of him
