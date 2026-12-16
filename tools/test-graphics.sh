#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
exec "$GODOT" --path game --fixed-fps 60 --log-file "$PROJECT_ROOT/work/logs/graphics-smoke-engine.log" -- --smoke-test
