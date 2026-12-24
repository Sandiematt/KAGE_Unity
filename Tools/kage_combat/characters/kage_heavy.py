"""What Kage's heavy two-handed weapons share: Onikiri, Iwakudaki and the tachi (SAN-197). Not a fighter.

His own approved poses for the falls, the get-up, the kunai and the kicks that keep the weapon up, with another weapon in his hands.
"""
from characters.kage import CHARACTER as KAGE
from moves_body import CLIPS as BODY
from moves_unarmed import CLIPS as UNARMED

# Kage's own None would keep each source's turn. These packs need turning into his stance (stance.py).
BASE = {k:v for k,v in KAGE.items() if k!='stance'}

AXE = 'Pro Melee Axe Pack/standing '
AXES = 'Pro Melee Axe Pack/'
GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '

# Sprites of his own set that show no weapon in his hands.
# The knockout finishers are drawn with empty hands, as the throw is: he has no blade cut with this weapon (FinisherDirector).
BORROWS = {'Throw': ['throw'], 'Grab': ['throwWhiff'], 'Roll': ['roll'],
           'FinisherLegCombo': [], 'FinisherSpinKick': [], 'FinisherKnockoutBlow': [], 'FinisherPunchBarrage': []}


def arms(carry, weights):
    """The arms of the carry, a share of the way at each exposure: 1 holds the weapon as Idle does, 0 leaves them to the source."""
    return {bone:([angle]*len(weights),[round(w*full,3) for w in weights]) for bone,(angle,full) in carry.items()}


def one_hand(count, back=1):
    """hands for a clip in which the left hand lets go of the haft after the first exposure. It is on it again for the last ones, back of them."""
    return ['both']+['right']*(count-1-back)+['both']*back


def techniques(heel, back, turn, **more):
    """The three kicks of his own that every weapon has (KageArts.cs): the Compass Heel, the Returning Heel and the Turning Side Kick, with this weapon
    riding along in his right hand. The blade's angle at each of their 13, 13 and 11 exposures, and any more fields: one value for all three, or a list of three.
    His head goes round with his body.
    """
    clips = {}
    for i,(key,move,blade) in enumerate((('CompassHeel','compassHeel',heel),('ReturningHeel','returningHeel',back),('TurningSideKick','turningKick',turn))):
        own = {k:v[i] if isinstance(v,(list,tuple)) else v for k,v in more.items()}
        clip = approved(key,blade,own.pop('point',None),**{'head_yaw':None,'hands':one_hand(len(blade),2),'moves':['kage.'+move],**own})
        clips[key] = {k:v for k,v in clip.items() if k!='hands' or v}
    return clips


def approved(key, blade, point=None, **more):
    """One of his approved clips with this weapon in it: the same source and poses, but for the arms that carry it."""
    clip = {k:v for k,v in {**BODY,**UNARMED}[key].items() if k not in ('blade','moves')}
    clip['point'] = {**clip.get('point',{}),**(point or {})}
    clip = {**clip,'blade':blade,**more}
    # A held pose is one drawing, so whatever is listed for it must be one value.
    def held(values):
        if not isinstance(values,list):
            return values
        values = list(values)
        for i in range(len(values)-2,-1,-1):
            if clip['frames'][i]==clip['frames'][i+1]:
                values[i] = values[i+1]
        return values
    clip['point'] = {bone:(held(aim),held(weight)) for bone,(aim,weight) in clip['point'].items()}
    return {**clip,**{k:held(clip[k]) for k in ('blade','off_blade','hands') if k in clip}}
