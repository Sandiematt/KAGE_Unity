"""How long the game shows each exposure of Soma: the moves and their live frames, the slowest they are played, and the steps in metres a frame. The same as an entry of
played.json, which KageEditor.SpriteTimingExport writes in Unity. This one was measured from the same code outside it (SAN-346)."""
TIMING = dict(speed=1.0, walk=.0312, run=.1104, speeds={
    'soma.shorterWord':1.16, 'soma.stepAndSky':1.16, 'soma.underTheEaves':1.16, 'soma.reedAndRoot':1.16, 'soma.throughAndBack':1.16,
    'soma.doorAndWall':1.16, 'soma.twoShores':1.16, 'soma.downTheStair':1.16, 'soma.swallow':1.16, 'soma.crossed':1.16, 'soma.shortAnswer':1.16,
    'soma.bothDoors':1.16, 'soma.noRoom':1.16, 'soma.crossedAnswer':1.16, 'soma.emptyScabbard':1.16, 'soma.lastStair':1.16, 'soma.lastLook':1.16,
    'soma.last.above':1.16, 'soma.last.near':1.16, 'soma.last.far':1.16, 'soma.lastSpent':1.16}, moves={
    'GetUp':[30,[]], 'backflip':[34,[]], 'soma.fallingSleeve':[82,[[26,31]]], 'soma.lowWater':[86,[[28,34]]], 'soma.birdOverTheStair':[78,[[21,27]]],
    'soma.plumbLine':[96,[[32,38]]], 'soma.reed':[84,[[27,32]]], 'soma.threshold':[80,[[24,29]]], 'soma.stepNotTaken':[88,[[30,35]]],
    'soma.heldBreath':[150,[[70,76]]], 'soma.nothing':[40,[]], 'soma.eyesShut':[72,[]], 'soma.turnedAway':[62,[[20,25]]],
    'soma.stairKnee':[60,[[19,23]]], 'soma.makeRoom':[58,[[18,25]]], 'soma.eyesOpen':[70,[[16,21]]], 'soma.shorterWord':[108,[[20,24],[54,60]]],
    'soma.stepAndSky':[106,[[25,31],[53,59]]], 'soma.underTheEaves':[72,[[20,26]]], 'soma.reedAndRoot':[104,[[24,29],[50,55]]],
    'soma.throughAndBack':[110,[[26,31],[56,62]]], 'soma.doorAndWall':[112,[[28,33],[60,65]]], 'soma.twoShores':[98,[[30,34],[36,41]]],
    'soma.downTheStair':[118,[[34,39],[66,71]]], 'soma.swallow':[142,[[34,40],[70,78]]], 'soma.crossed':[60,[]],
    'soma.shortAnswer':[82,[[19,23],[42,47]]], 'soma.bothDoors':[78,[[24,30]]], 'soma.noRoom':[60,[[19,25]]], 'soma.crossedAnswer':[64,[[19,24]]],
    'soma.emptyScabbard':[132,[]], 'soma.lastStair':[96,[[62,68]]], 'soma.lastLook':[28,[]], 'soma.last.above':[96,[[34,40]]],
    'soma.last.near':[96,[[34,40]]], 'soma.last.far':[96,[[34,40]]], 'soma.lastSpent':[150,[]]})
