#!/bin/bash
# round.sh [bake]   trace again if asked, then Idle at full size beside the painting, all from the working copy
cd "D:/GAME DEV/KAGE/kage_unity/output/akari/design-proof/skirt"
if [ "$1" = bake ]; then
  cp work_skirt.py _w/before_bake.py
  python3 - <<'P'
import re
s=open('work_skirt.py').read(); open('work_skirt.py','w',newline='\n').write(re.sub(r'# <traced>.*?# </traced>','# <traced>\nTRACED, BANDS, BOW, BLOSSOMS = {}, {}, {}, ()\n# </traced>',s,flags=re.S))
P
  o=$(bash run.sh bake Look); echo "$o"
  grep -q "'Skirt': (" work_skirt.py || { cp _w/before_bake.py work_skirt.py; echo FAILED; exit 1; }
fi
rm -f Look_00.png; bash blend.sh full Look; [ -f Look_00.png ] && (cd ..; py skirt_compare.py)
