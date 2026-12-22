"""Kage's move table. Each group lives in its own module.

Clip fields:
  source   FBX path under the kage_2 folder, without the extension
  frames   source frame per exposure (30 fps source). Repeat a number to hold it. 6 to 9 exposures
  blade    projected katana angle in degrees per exposure (0 points forward, 90 up). Omit for empty hands
  kind     slash, thrust, low, spin, kick, palm, burst or none
  strikes  exposures where a new stroke starts. Each strike is live for that exposure and the next
  cancel   first exposure the next move may interrupt
  fps      12 to 15
  loop     True for looping clips
  ground   foot, body or natural. One value or one per exposure
  head     level keeps the eyes on the opponent, free follows the source
  lifts    [(source frame, mm)] raise the chin where a shoulder hides the eye
  limb     (bone, fraction) or a list of them for unarmed contact points
  blend    exposures that blend straight to the next pose instead of playing the source between them
  stand    front and back: how far each ankle is planted from the hips, mm. reach: 1 is a straight leg. flat: both
           soles level on the deck, toes forward
  point    bone: (degrees up from forward, weight) aims that limb in the picture plane. (None, weight) only
           turns it to face forward, which keeps a sole flat
  bend     degrees to turn a limb in the picture plane, by bone. Positive lowers a forward limb, or bows
           the spine. One value, or one per exposure
  dies     source frame at which the glowing eye goes out (armour only)
  stance_yaw  target pelvis and chest opening in degrees toward the camera, None keeps source rotation
  head_yaw    optional independent head target in degrees, defaults to stance_yaw
  weapon_yaw  out-of-plane weapon heading in degrees toward the camera
  heel_drop   lower both ankles by this many mm in the fall pose before measuring the boots
  moves    more game move IDs this clip would suit (contract.py)
  period   source frames in one cycle of a loop, when the last exposure is not on the cycle's last frame
  rate     drawings per second, in place of the character's
  settle   ease into the Idle stance over the last exposure. Attacks do unless it is False
  yaw      degrees to turn the source about the vertical. One value, or one per exposure for a turn
"""
from moves_body import CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as UNARMED

CLIPS = {**BODY, **SWORD, **UNARMED}
