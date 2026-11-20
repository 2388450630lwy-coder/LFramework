#!/bin/bash
set -euo pipefail

TOOLS_ROOT="$(cd "$(dirname "$0")" && pwd)"
EXPORTER="$TOOLS_ROOT/ProtocolExportTool"
dotnet "$EXPORTER/Fantasy.ProtocolExportTool.dll" export --silent --config "$EXPORTER/ExporterSettings.json"

perl -pi -e 's/[ \t]+(?=\r?$)//' \
    "$TOOLS_ROOT"/../Server/Entity/Generate/NetworkProtocol/*.cs \
    "$TOOLS_ROOT"/../client/Assets/Scripts/HotPatch/Network/Generate/NetworkProtocol/*.cs
echo "Protocol export completed."
