"""How long the game shows each exposure of Moro: his moves and their live frames, the slowest he plays them, and his steps in metres a frame. The same as an entry of
played.json, which KageEditor.SpriteTimingExport writes in Unity. This one was measured from the same code outside it (SAN-344)."""
TIMING = dict(speed=1.02, walk=.03033, run=.10733, speeds={
    'moro.backlash':1.15, 'moro.betweenHands':1.15, 'moro.bothWays':1.15, 'moro.breaker':1.15, 'moro.crossover':1.15, 'moro.everythingOn':1.15, 'moro.grounded.circuit':1.15,
    'moro.highLow':1.15, 'moro.overTheHump':1.15, 'moro.overheadLine':1.15, 'moro.reelIn':1.15, 'moro.shortCircuit':1.15, 'moro.surge':1.15,
    'moro.twoCircuits':1.15, 'moro.unwinds':1.15}, moves={
    'GetUp':[30,[]], 'backflip':[34,[]], 'moro.backlash':[90,[[30,36]]], 'moro.betweenHands':[82,[[20,24],[46,52]]], 'moro.bothWays':[78,[[23,28]]],
    'moro.breaker':[72,[[19,24]]], 'moro.callItIn':[64,[[20,26]]], 'moro.crossover':[84,[[24,30]]], 'moro.deadWeight':[84,[[34,40]]],
    'moro.everythingOn':[170,[[50,55],[84,90],[130,138]]], 'moro.grounded':[120,[]], 'moro.grounded.circuit':[120,[]], 'moro.highLow':[98,[[22,26],[50,55]]],
    'moro.layTheLine':[78,[[26,31]]], 'moro.longSpan':[112,[[44,50]]], 'moro.openValve':[86,[[30,40]]], 'moro.overTheHump':[86,[[28,33]]],
    'moro.overheadLine':[66,[[20,27]]], 'moro.pipeElbow':[78,[[19,23],[43,48]]], 'moro.porcelain':[74,[[18,22],[42,46]]],
    'moro.reelIn':[96,[[38,46]]], 'moro.shortCircuit':[128,[[40,44],[62,74]]], 'moro.slack':[76,[[28,33]]], 'moro.slack.haul':[54,[]],
    'moro.slackWire':[62,[[24,29]]], 'moro.standClear':[62,[[19,25]]], 'moro.surge':[70,[[20,26]]], 'moro.tap':[60,[[22,26]]],
    'moro.tripWire':[66,[[26,31]]], 'moro.twoCircuits':[92,[[30,34]]], 'moro.unwinds':[126,[]]})
