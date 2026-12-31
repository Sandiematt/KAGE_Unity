"""How long the game shows each exposure of Nagi: the moves and their live frames, the slowest they are played, and the steps in metres a frame. The same as an entry of
played.json, which KageEditor.SpriteTimingExport writes in Unity. This one was measured from the same code outside it (SAN-345)."""
TIMING = dict(speed=1.06, walk=.03142, run=.11117, speeds={
    'nagi.slackWater':1.18, 'nagi.undertow':1.18, 'nagi.updraught':1.18, 'nagi.deadCalm':1.18, 'nagi.plummet':1.18, 'nagi.longBreath':1.18,
    'nagi.whereYouStood':1.18, 'nagi.unheardLow':1.18, 'nagi.unheard':1.18, 'nagi.listen':1.18, 'nagi.tongue':1.18, 'nagi.lowTide':1.18,
    'nagi.beStill':1.18, 'nagi.listen.up':1.18, 'nagi.found':1.18, 'nagi.lost':1.18, 'nagi.vow':1.18, 'nagi.oneNote':1.18, 'nagi.oneNote.low':1.18,
    'nagi.oneNote.mid':1.18, 'nagi.oneNote.high':1.18, 'nagi.oneNote.note':1.18, 'nagi.silenced':1.18}, moves={
    'GetUp':[30,[]], 'backflip':[34,[]], 'nagi.weight':[72,[[24,29]]], 'nagi.threshold':[74,[[26,31]]], 'nagi.swallow':[60,[[20,26]]],
    'nagi.tollLow':[78,[]], 'nagi.toll':[76,[]], 'nagi.tollHigh':[76,[]], 'nagi.twoTolls':[122,[]], 'nagi.nightfall':[92,[[34,39]]],
    'nagi.eveningBell':[190,[[44,52]]], 'nagi.coldRim':[78,[[20,24],[44,48]]], 'nagi.byTheEar':[70,[[22,26]]], 'nagi.makeRoom':[64,[[20,26]]],
    'nagi.answer':[48,[]], 'nagi.slackWater':[106,[[24,28],[54,59]]], 'nagi.undertow':[80,[[26,33]]], 'nagi.updraught':[62,[[22,28]]],
    'nagi.deadCalm':[118,[[46,54]]], 'nagi.plummet':[84,[[30,35]]], 'nagi.longBreath':[132,[[22,26],[46,50],[86,91]]],
    'nagi.whereYouStood':[76,[[32,37]]], 'nagi.unheardLow':[72,[]], 'nagi.unheard':[72,[]], 'nagi.listen':[70,[]], 'nagi.tongue':[74,[[22,25],[42,46]]],
    'nagi.lowTide':[72,[[22,26],[43,47]]], 'nagi.beStill':[66,[[22,28]]], 'nagi.listen.up':[12,[]], 'nagi.found':[16,[]], 'nagi.lost':[24,[]],
    'nagi.vow':[120,[]], 'nagi.oneNote':[60,[]], 'nagi.oneNote.low':[50,[]], 'nagi.oneNote.mid':[50,[]], 'nagi.oneNote.high':[50,[]],
    'nagi.oneNote.note':[125,[]], 'nagi.silenced':[130,[]]})
