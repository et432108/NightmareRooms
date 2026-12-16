#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
exec "$GODOT" --path game
