#!/bin/bash
# the working copy becomes the skirt everybody uses, once it has drawn a picture
cd "D:/GAME DEV/KAGE/kage_unity/output/akari/design-proof/skirt"
rm -f Look_00.png; bash blend.sh draft Look; [ -f Look_00.png ] && cp work_skirt.py "D:/GAME DEV/KAGE/kage_unity/Tools/kage_combat/characters/akari_skirt.py" && echo published
