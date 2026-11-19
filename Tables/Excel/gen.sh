#!/bin/bash
set -e
WORKSPACE="$(cd "$(dirname "$0")" && pwd)"
LUBAN_DLL="$WORKSPACE/../Tools/Luban/Luban.dll"
OUTPUT_CODE="$WORKSPACE/../../client/Assets/Scripts/HotPatch/Tables"
OUTPUT_DATA="$WORKSPACE/../../client/Assets/GameRes/Table"

if [ ! -f "$LUBAN_DLL" ]; then
  echo "[ERROR] Luban.dll not found: $LUBAN_DLL"
  exit 1
fi

dotnet "$LUBAN_DLL" \
  -t client \
  -c cs-simple-json \
  -d json \
  --conf "$WORKSPACE/luban.conf" \
  --validationFailAsError \
  -x outputCodeDir="$OUTPUT_CODE" \
  -x outputDataDir="$OUTPUT_DATA"

dotnet "$LUBAN_DLL" -t server -c cs-dotnet-json -d json --conf "$WORKSPACE/luban.conf" --validationFailAsError -x outputCodeDir="$WORKSPACE/../../Server/Entity/Generate/Tables" -x outputDataDir="$WORKSPACE/../../Server/Config/Tables"

dotnet run --file "$WORKSPACE/tools/ValidateBasicTables.cs" -- "$OUTPUT_DATA"
dotnet run --file "$WORKSPACE/tools/GenerateErrorCodes.cs" -- "$WORKSPACE/../.."
dotnet run --file "$WORKSPACE/tools/SyncExcelDropdowns.cs" -- "$WORKSPACE/Data"
