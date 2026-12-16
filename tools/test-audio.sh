#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
exec "$GODOT" --path game --resolution 1280x720 --log-file "$PROJECT_ROOT/work/logs/audio-engine.log" -- --audio-test
