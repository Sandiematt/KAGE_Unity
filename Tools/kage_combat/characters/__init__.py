"""One module per fighter. CHARACTER in each holds everything the pipeline needs to know about them.

  id        name on the command line and in file names
  size      drawn size against Kage's first version. The cell is always 5.12 world units, so a bigger
            size draws a bigger fighter. The ink keeps one width on screen for everyone
  stance_yaw  target degrees toward camera for Idle, Walk, Run and Block (28 by default).
              Clip overrides accept a number, one value per exposure, or None for source motion.
  rate      drawings per second between exposures, or None for stepped timing: one drawing per exposure
  smooth    the clips that use rate. The others are stepped. All of them by default
  snap      True draws nothing between a windup, its strike and the exposure after, at any rate
  game      id of the game character he is drawn after. His clips must then keep contract.py
  out       render folder under Temp
  dest      Unity folder of the sheets, under Assets/Kage/Art/Sprites
  manifest  JSON the game reads, in dest
  clips     the move table (fields in moves.py). Must hold Idle, the pose that attacks settle into
  dress     module and class of the costume
  weapon    'katana', or a dict with model, hilt and tip in millimetres
  portrait  (width, sideways, up from the eye) of the close-up taken on the first Idle drawing, metres
  front     how far in front of the hips a strike must land, 0 to 1 across the cell
Armoured fighters add paint, head, trunk, limbs and armour. wardrobe.py explains those.
"""
import importlib
import re


def load(name):
    """The CHARACTER of 'OrderIronclad' lives in order_ironclad.py."""
    module = re.sub(r'(?<!^)(?=[A-Z])','_',name).lower()
    return importlib.import_module('characters.'+module).CHARACTER


def pick(args):
    """Take --character NAME out of a command line. Kage is the default."""
    if '--character' not in args:
        return load('Kage')
    at = args.index('--character')
    name = args[at+1]
    del args[at:at+2]
    return load(name)
