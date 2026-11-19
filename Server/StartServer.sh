#!/bin/bash
set -euo pipefail

SERVER_ROOT="$(cd "$(dirname "$0")" && pwd)"
SERVER_OUTPUT="$SERVER_ROOT/Main/bin/Debug/net10.0"

if /usr/sbin/lsof -nP -iTCP:20000 -sTCP:LISTEN >/dev/null 2>&1; then
    echo "[StartServer] 端口 20000 已被占用，请先停止已有的 Gate 服务器。" >&2
    exit 1
fi

DOTNET_COMMAND="$(command -v dotnet || true)"
if [ -z "$DOTNET_COMMAND" ] && [ -x /usr/local/share/dotnet/dotnet ]; then
    DOTNET_COMMAND=/usr/local/share/dotnet/dotnet
fi
if [ -z "$DOTNET_COMMAND" ]; then
    echo "[StartServer] 未找到 dotnet，请先安装 .NET 10 SDK。" >&2
    exit 1
fi

echo "[StartServer] 正在编译 Server.sln ..."
# 使用本机 SDK，避免仓库固定 SDK 补丁版本与 Mac 已安装版本不同而无法构建。
(cd "${TMPDIR:-/tmp}" && "$DOTNET_COMMAND" build "$SERVER_ROOT/Server.sln" -c Debug -p:RestoreLockedMode=true)

if /usr/sbin/lsof -nP -iTCP:20000 -sTCP:LISTEN >/dev/null 2>&1; then
    echo "[StartServer] 端口 20000 已被占用，取消启动。" >&2
    exit 1
fi

echo "[StartServer] 启动 Fantasy Gate（TCP :20000，--m Develop）"
cd "$SERVER_OUTPUT"
exec ./Main --m Develop
