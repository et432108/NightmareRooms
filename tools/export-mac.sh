#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
python3 - <<'PY'
from pathlib import Path
import re
p=Path('game/export_presets.cfg')
s=p.read_text()
template=Path('work/export-templates/macos.zip').resolve()
if not template.exists():raise SystemExit('Run ./tools/setup-packages.py --export first.')
s=re.sub(r'custom_template/(debug|release)="[^"]*"',lambda m:f'custom_template/{m[1]}="{template}"',s)
p.write_text(s)
PY
"$GODOT" --headless --path game --export-release macOS "$PROJECT_ROOT/outputs/Nightmare Rooms.app"
# Godot may return success with .NET export errors: verify the managed assembly is present.
if ! test -f "$PROJECT_ROOT/outputs/Nightmare Rooms.app/Contents/Resources/data_NightmareRooms.Game_macos_arm64/NightmareRooms.Game.dll"; then
  echo "Export requires inspection: managed assembly missing from expected bundle location."
  exit 1
fi
