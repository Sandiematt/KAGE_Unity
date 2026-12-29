#!/bin/bash
# run.sh kind clips...     the probe without pictures
cd "D:/GAME DEV/KAGE/kage_unity/Tools/kage_combat"; S="D:/GAME DEV/KAGE/kage_unity/output/akari/design-proof/skirt"
export PROBE=$1 KAGE_OUT="$S/_probe"; shift
"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P "$S/probe.py" -P render.py -- --character Akari --tween "$@" 2>&1 | grep -E -A14 "DBG|Error|Traceback" | grep -v "^SHOT\|^--\|Saved\|Time\|FBX\|Blender\|^$"
