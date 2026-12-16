#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
dotnet test tests/NightmareRooms.Core.Tests/NightmareRooms.Core.Tests.csproj --no-restore --logger 'console;verbosity=normal' -p:UseSharedCompilation=false
"$GODOT" --headless --path game --fixed-fps 60 --log-file "$PROJECT_ROOT/work/logs/smoke-engine.log" -- --smoke-test
