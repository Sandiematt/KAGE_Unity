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
  smooth    the clips that use rate, or None for all of them: everybody's default. The others are stepped
  snap      True draws nothing between a windup, its strike and the exposure after, at any rate. Nobody asks for it any more
  creep     True lets a held pose drift a little instead of standing still (creeping in render.py). Every foe's default
  leaps     with enter: the attacks in the air, which flow out of the top of his Jump instead
  enter     True has his attacks flow out of his Idle stance over their first exposure, as settle has them flow back into it. Kage's
  game      id of the game character he is drawn after. His clips must then keep contract.py
  sub_boss  True for Kuroe, Garan, Hisame and Shiden: his set needs a Kneel
  plays     whose entry of played_kage.json times his drawings: 'Kage' for the katanas drawn apart from his plain one. His own id by default
  played    his own entry of played.json, for a fighter the exporter does not write one for: young Kage and young Rem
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

# What every foe has unless he says otherwise. He moves at Kage's 45 drawings a second in every clip, a held pose creeps, and a blow flows out of
# his stance and back into it. (Until 2026-12-24 the foes of the roads were stepped: one drawing an exposure, and nothing drawn across a strike.)
FOE = dict(rate=45, smooth=None, snap=False, creep=True, enter=True, canvas=1, sub_boss=False,
           dress=('wardrobe','ArmorCostume'), front=.56, portrait=(.06,-.002,.004), offhand=None)


def breath(first, last, exposures=32):
    """The frames of a standing idle: from source frame first to last and back in one slow breath, eased as breathing is.

    With pendulum, calm and fps 12 that is 2.7 seconds. An idle is on show before every fight, so it may only breathe.
    """
    times = [round(first+(last-first)*(1-cos(tau*k/exposures))/2,2) for k in range(exposures)]
    return [int(t) if t==int(t) else t for t in times]


def level(idle, clip):
    """A sweep that goes round him at the height of his hands: the exposures with the weapon behind him (90 to 270 degrees) hold it there by weapon_yaw
    180 instead. Between 172 degrees and 4 the renderer would take it over his head. It starts from the carry of his idle, blade degrees idle."""
    clip = dict(clip)
    behind = [90<b<270 for b in clip['blade']]
    clip['blade'] = [180-b if back else b for b,back in zip(clip['blade'],behind)]
    clip['weapon_yaw'] = [180*back for back in behind]
    clip['blade'][0], clip['weapon_yaw'][0] = idle, 0
    same = [i for i,f in enumerate(clip['frames']) if f==clip['frames'][0]][1:]
    assert not same, 'the first exposure needs a source frame of its own: it is his idle carry'
    return clip


def load(name):
    """The CHARACTER of 'OrderIronclad' lives in order_ironclad.py, and his own models in order_ironclad_parts.py.

    The models need Blender, so the packer never imports them. kit only names their module.
    """
    module = re.sub(r'(?<!^)(?=[A-Z])','_',name).lower()
    own = importlib.import_module('characters.'+module).CHARACTER
    # Kage's sets say for themselves whether a held pose creeps and an attack flows in.
    foe = {k:v for k,v in FOE.items() if not (name.startswith('Kage') and k in ('creep','enter'))}
    who = {**foe, **own}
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
