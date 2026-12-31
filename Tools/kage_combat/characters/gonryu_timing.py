"""How long the game shows each exposure of Gonryu: his moves and their live frames, the slowest he plays them, and his steps in metres a frame. The same as an entry of
played.json, which KageEditor.SpriteTimingExport writes in Unity. This one was measured from the same code outside it (SAN-342)."""
TIMING = dict(speed=.98, walk=.03077, run=.10887, speeds={
    'gonryu.hinge':1.12, 'gonryu.hingeBack':1.12, 'gonryu.tornOut':1.12, 'gonryu.ram':1.12, 'gonryu.splitPost':1.12, 'gonryu.floor':1.12,
    'gonryu.noGateLeft':1.12, 'gonryu.leap':1.12, 'gonryu.openHand':1.12, 'gonryu.bothLeaves':1.12, 'gonryu.yoke':1.12, 'gonryu.getOut':1.12,
    'gonryu.gateFalls':1.12, 'gonryu.broken':1.12}, moves={
    'GetUp':[30,[]], 'backflip':[34,[]], 'gonryu.keepOff':[66,[[24,29]]], 'gonryu.step':[64,[[24,30]]], 'gonryu.over':[60,[[20,26]]],
    'gonryu.hinge':[80,[[22,27]]], 'gonryu.hingeBack':[76,[[24,29]]], 'gonryu.tornOut':[74,[[20,27]]], 'gonryu.tollBar':[106,[[38,44]]],
    'gonryu.shoulder':[98,[[40,62]]], 'gonryu.barred':[74,[]], 'gonryu.head':[70,[[26,32]]], 'gonryu.watch':[90,[[30,35],[50,55]]],
    'gonryu.whoGoes':[84,[[20,25],[46,52]]], 'gonryu.doorstep':[80,[[18,22],[44,49]]], 'gonryu.bolted':[76,[[17,21],[38,44]]],
    'gonryu.shutOut':[62,[[18,24]]], 'gonryu.timber':[72,[[22,28]]], 'gonryu.ram':[106,[[34,64]]], 'gonryu.splitPost':[94,[[30,36]]],
    'gonryu.floor':[80,[[26,33]]], 'gonryu.noGateLeft':[128,[[28,33],[56,61]]], 'gonryu.leap':[100,[[44,50]]], 'gonryu.openHand':[72,[[20,25]]],
    'gonryu.bothLeaves':[78,[[19,23],[44,50]]], 'gonryu.yoke':[74,[[17,21],[34,39]]], 'gonryu.getOut':[64,[[16,22]]],
    'gonryu.gateFalls':[240,[[48,54],[78,84],[124,132]]], 'gonryu.broken':[114,[]]})
