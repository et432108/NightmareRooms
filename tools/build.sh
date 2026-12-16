#!/bin/sh
set -eu
. "$(dirname "$0")/env.sh"
dotnet build NightmareRooms.sln -p:UseSharedCompilation=false "$@"
