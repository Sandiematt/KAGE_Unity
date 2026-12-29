#!/bin/bash
# blend.sh draft|full|tween Clip...   pictures of the working copy, in this folder
cd "D:/GAME DEV/KAGE/kage_unity/Tools/kage_combat"; S="D:/GAME DEV/KAGE/kage_unity/output/akari/design-proof/skirt"
m=$1; shift; [ $m = full ] && m= || m=--$m
KAGE_OUT="$S" "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P "$S/preload.py" -P render.py -- --character Akari $m "$@" 2>&1 | grep -E -A14 "Error|Traceback"
