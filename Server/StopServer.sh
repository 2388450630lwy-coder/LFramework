#!/bin/bash
set -euo pipefail

SERVER_ROOT="$(cd "$(dirname "$0")" && pwd)"
SERVER_EXECUTABLE="$SERVER_ROOT/Main/bin/Debug/net10.0/Main"

if [ ! -x "$SERVER_EXECUTABLE" ]; then
    echo "[StopServer] 未找到服务器程序，请先编译或运行 StartServer.sh。" >&2
    exit 1
fi

cd "$(dirname "$SERVER_EXECUTABLE")"
exec "$SERVER_EXECUTABLE" --stop
