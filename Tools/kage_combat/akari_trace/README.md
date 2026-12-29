# How Akari's skirt was traced

The patterns between the marks `<traced>` in `characters/akari_skirt.py` are not typed by hand. `shapes.py` holds the shapes of the owner's painting in its pixels
(mirrored, so that she faces right), and `bake.py` finds for each point the place on the cloth that the camera sees there in Idle.

They have to be traced again after a change to her stance in Idle, her body, or `BELL` and `LAYERS` of the skirt:

1. Copy these files to `output/akari/design-proof/skirt` (`skirt_compare.py` one folder up) and `characters/akari_skirt.py` there as `work_skirt.py`. The scripts have that place written into them.
2. `bash round.sh bake` traces, draws Idle and lays it beside the painting. It takes about 25 seconds.
3. `bash publish.sh` copies the result back to `characters/akari_skirt.py`.

The painting is `output/akari/sprite-study/Akari-Crimson-Blossom.png`. That folder is not in git.
