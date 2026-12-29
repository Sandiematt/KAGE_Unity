"""Kage's move table. Each group lives in its own module.

Clip fields:
  source   FBX path under the kage_2 folder, without the extension. Or a splice: a list of (time, path, source
           frame), and frames are then times on it, 30 a second (Splice in render.py)
  frames   source frame per exposure (30 fps source). Repeat a number to hold it. 6 to 9 exposures
  blade    projected katana angle in degrees per exposure (0 points forward, 90 up). Omit for empty hands
  kind     slash, thrust, low, spin, kick, palm, burst or none
  strikes  exposures where a new stroke starts. Each strike is live for that exposure and the next
  cancel   first exposure the next move may interrupt
  fps      12 to 15
  loop     True for looping clips
  ground   foot, body or natural, or a number: mm between the deck and his lowest point, for a leap to which the game adds no height. One value or
           one per exposure
  head     level keeps the eyes on the opponent, free follows the source
  lifts    [(source frame, mm)] raise the chin where a shoulder hides the eye
  limb     (bone, fraction) or a list of them for unarmed contact points
  limbs    one of limb per exposure, for a clip whose blows land with different ones. 'foot' or 'knee': the one further forward
  blend    exposures that blend straight to the next pose instead of playing the source between them
  stand    front and back: how far each ankle is planted from the hips, mm. reach: 1 is a straight leg. flat: both
           soles level on the deck, toes forward. sway: mm the hips go forward over the planted feet (with calm 0, or the picture would follow
           them). Each number may be a list, one value per exposure
  point    bone: (degrees up from forward, weight) aims that limb in the picture plane. (None, weight) only
           turns it to face forward, which keeps a sole flat. Either number may be a list, one value per exposure
  bend     degrees to turn a limb in the picture plane, by bone. Positive lowers a forward limb, or bows
           the spine. One value, or one per exposure
  dies     source frame at which the glowing eye goes out (armour only)
  stance_yaw  how far the hips turn toward the camera, degrees. chest_yaw and head_yaw do the same. None keeps the
              source's turn. stance.py has the defaults. chest_yaw follows a stance_yaw given alone
  weapon_yaw  out-of-plane weapon heading in degrees toward the camera
  off_blade off_yaw  blade and weapon_yaw of the left hand's weapon. They follow the right one's by default
  carry off_carry    where the weapon is: 'hand', 'back' or 'none'. One value, or one per exposure. By default it is
              in the hand in a clip with blade, else on the back of a character with a sling, else put away
  blow     the weapon that lands the hit: main, off, or both for whichever reaches further
  heel_drop   lower both ankles by this many mm in the fall pose before measuring the boots
  saya     True wears the scabbard while the blade is drawn, for a draw or a sheathing
  moves    more game move IDs this clip would suit (contract.py)
  period   source frames in one cycle of a loop, when the last exposure is not on the cycle's last frame
  rate     drawings per second, in place of the character's. Never below 45 for a sub-boss
  calm     0 to 1: how much of the source's sway about its first pose is kept, for a quiet idle
  pendulum True plays a loop's frames out and back over the same drawings, so a breath out is the breath in reversed.
           The frames start at the lowest and are written in full, there and back
  stance   the stance an attack is made in, for a character with stance clips such as Idle@storm: it settles into that idle
  breathe  True has every held pose (a source frame repeated in frames) that is on show for long breathe: only a part of its creep is drawn, and
           played out and back over the same drawings, still at the clip's rate. A list of exposures does it for the holds they are in alone. Off by
           default. It saves memory (played.breath). Let the cloth come to rest before the hold: in it nothing moves but the breath
  settle   ease into the Idle stance over the last exposure. Attacks do unless it is False
  enter    ease out of the Idle stance over the first exposure. Attacks of a character with enter=True do unless it is False
  canvas   a wider picture for this clip alone, in cells, as the character's own
  yaw      degrees to turn the source about the vertical. One value, or one per exposure for a turn
  centre   True measures the hips from where they stand on the first exposure, so yaw turns him about himself. For a take
           recorded away from the origin (the Rokoko finishers). 'still' keeps the hips over one spot all through
"""
from moves_body import CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as UNARMED

CLIPS = {**BODY, **SWORD, **UNARMED}
