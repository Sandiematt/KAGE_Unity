"""One module per fighter. CHARACTER in each holds everything the pipeline needs to know about them.

A fighter is only his own files: characters/<snake_id>.py, and characters/<snake_id>_parts.py for models and costume
code of his own. Nobody edits a shared file to add one. FOE below fills in what he leaves out.

  id        name on the command line and in file names
  size      drawn size against Kage's first version. The cell is always 5.12 world units, so a bigger
            size draws a bigger fighter. The ink keeps one width on screen for everyone
  canvas    how much wider than a cell the picture is, for a giant or a long weapon. 1 by default. pack.py says
            when something touches the edge
  stance    leave it out for Kage's stance (stance.py). None keeps the source's own turn: only Kage does that
  rate      drawings per second between exposures, or None for stepped timing: one drawing per exposure
  smooth    the clips that use rate. The others are stepped. None for all of them, as for Kage and the sub-bosses
  snap      True draws nothing between a windup, its strike and the exposure after, at any rate. Not for a sub-boss
  creep     True lets a held pose drift a little instead of standing still (creeping in render.py). A sub-boss's default
  game      id of the game character he is drawn after. His clips must then keep contract.py
  sub_boss  True for Kuroe, Garan, Hisame and Shiden: his set needs a Kneel
  out       render folder under Temp
  dest      Unity folder of the sheets, under Assets/Kage/Art/Sprites
  manifest  JSON the game reads, in dest
  clips     the move table (fields in moves.py). Must hold Idle, the pose that attacks settle into
  dress     module and class of the costume
  weapon    'katana', None for bare hands, or a dict with model, hilt and tip in millimetres. More fields:
            hold  (nearest, furthest) mm from the right hand along the haft where the left hand may take it
            sling where it hangs when a clip's carry is 'back' (look.py)
  offhand   the same dict for a second weapon or a shield in the left hand
  portrait  (width, sideways, up from the eye) of the close-up taken on the first Idle drawing, metres
  front     how far in front of the hips a strike must land, 0 to 1 across the cell
Armoured fighters add paint, head, trunk, limbs and armour. wardrobe.py explains those.
"""
import importlib
import re
from math import cos, tau
from pathlib import Path

# What every foe has unless he says otherwise. His blows stay stepped, so each lands as a pose.
FOE = dict(rate=45, smooth=('Idle','Walk','Run','Death','Launched','GetUp','Kneel'), snap=True, canvas=1, sub_boss=False,
           dress=('wardrobe','ArmorCostume'), front=.56, portrait=(.06,-.002,.004), offhand=None)

# A sub-boss is on screen for a whole fight, a duel against Kage's 45 drawings a second: every clip of his moves at that rate too.
SUB_BOSS = dict(smooth=None, snap=False, creep=True)


def breath(first, last, exposures=32):
    """The frames of a standing idle: from source frame first to last and back in one slow breath, eased as breathing is.

    With pendulum, calm and fps 12 that is 2.7 seconds. An idle is on show before every fight, so it may only breathe.
    """
    times = [round(first+(last-first)*(1-cos(tau*k/exposures))/2,2) for k in range(exposures)]
    return [int(t) if t==int(t) else t for t in times]


def load(name):
    """The CHARACTER of 'OrderIronclad' lives in order_ironclad.py, and his own models in order_ironclad_parts.py.

    The models need Blender, so the packer never imports them. kit only names their module.
    """
    module = re.sub(r'(?<!^)(?=[A-Z])','_',name).lower()
    own = importlib.import_module('characters.'+module).CHARACTER
    who = {**FOE, **(SUB_BOSS if own.get('sub_boss') else {}), **own}
    kit = Path(__file__).with_name(module+'_parts.py').exists()
    return {**who, 'kit':'characters.'+module+'_parts' if kit else None}


def pick(args):
    """Take --character NAME out of a command line. Kage is the default."""
    if '--character' not in args:
        return load('Kage')
    at = args.index('--character')
    name = args[at+1]
    del args[at:at+2]
    return load(name)
