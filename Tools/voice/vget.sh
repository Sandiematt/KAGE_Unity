#!/bin/sh
# vget.sh N URL 'DURS_JSON'  : download pack N (the sandbox pack's preview url), split it into raw/, lay out the next batch
P="/c/Users/sande/AppData/Local/Temp/claude/f8b07b415375f86b/0f203d86-748e-4526-b9de-590c7c57ec78/scratchpad/voice/packs"
mkdir -p "$P"
curl -s -o "$P/pack$1.mp3" "$2" || exit 1
printf '%s' "$3" > "$P/durs$1.json"
cd "$(dirname "$0")"
python vtrack.py unpack "$P/pack$1.mp3" "$P/durs$1.json" && python vtrack.py batch > /dev/null && python vtrack.py status && cat vbatch.json
