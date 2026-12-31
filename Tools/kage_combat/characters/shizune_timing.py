"""How long the game shows each exposure of Shizune: her moves and their live frames, the slowest she plays them, and her steps in metres a frame. The same as an entry of
played.json, which KageEditor.SpriteTimingExport writes in Unity. This one was measured from the same code outside it (SAN-343)."""
TIMING = dict(speed=1.06, walk=.0351, run=.1242, speeds={
    'shizune.crossOut':1.18, 'shizune.underline':1.18, 'shizune.skyward':1.18, 'shizune.unbrokenLine':1.18, 'shizune.openingQuestion':1.18,
    'shizune.runningHand':1.18, 'shizune.twoLeaves':1.18, 'shizune.overTheClass':1.18, 'shizune.fullStop':1.18, 'shizune.margin':1.18,
    'shizune.dogEar':1.18, 'shizune.dismissed':1.18, 'shizune.lastExamination':1.18, 'shizune.bow':1.18, 'shizune.question.high':1.18,
    'shizune.question.low':1.18, 'shizune.question.fall':1.18, 'shizune.lastExamination.close':1.18, 'shizune.passed':1.18}, moves={
    'GetUp':[30,[]], 'backflip':[34,[]], 'shizune.measure':[56,[[20,25]]], 'shizune.hem':[62,[[23,28]]], 'shizune.eyesUp':[58,[[19,25]]],
    'shizune.crossOut':[98,[[21,26],[54,60]]], 'shizune.underline':[66,[[22,27]]], 'shizune.skyward':[60,[[19,26]]], 'shizune.ruledLine':[62,[[22,27]]],
    'shizune.fallingLeaf':[74,[[27,33]]], 'shizune.onceMore':[84,[[20,24],[45,50]]], 'shizune.turnThePage':[68,[[23,28]]],
    'shizune.wholeCircle':[106,[[46,54]]], 'shizune.correction':[62,[]], 'shizune.noted':[30,[]], 'shizune.footnote':[76,[[19,23],[41,46]]],
    'shizune.sleeve':[64,[[20,24]]], 'shizune.yourDistance':[58,[[19,25]]], 'shizune.correction.answer':[84,[[36,42]]],
    'shizune.unbrokenLine':[158,[[24,29],[78,84],[112,118]]], 'shizune.openingQuestion':[84,[[42,47]]],
    'shizune.runningHand':[130,[[21,25],[39,43],[82,88]]], 'shizune.twoLeaves':[106,[[25,30],[54,59]]], 'shizune.overTheClass':[102,[[58,64]]],
    'shizune.fullStop':[116,[[52,58]]], 'shizune.margin':[78,[[19,23],[42,47]]], 'shizune.dogEar':[66,[[21,26]]], 'shizune.dismissed':[60,[[18,27]]],
    'shizune.lastExamination':[54,[]], 'shizune.bow':[118,[]], 'shizune.question.high':[66,[[30,35]]], 'shizune.question.low':[66,[[30,35]]],
    'shizune.question.fall':[72,[[32,38]]], 'shizune.lastExamination.close':[50,[]], 'shizune.passed':[126,[]]})
