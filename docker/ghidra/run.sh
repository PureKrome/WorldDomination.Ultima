#!/bin/bash
# Import, analyse and export each executable named on the command line.
set -euo pipefail

mkdir -p /tmp/proj /out
for exe in "$@"; do
  echo "=== $exe"
  "$GHIDRA_HOME/support/analyzeHeadless" /tmp/proj u1 \
    -import "/game/$exe" \
    -overwrite \
    -scriptPath /scripts \
    -preScript ApplySymbols.java /symbols \
    -postScript FindFunctions.java \
    -postScript KeepFunctions.java /symbols \
    -postScript ExportAll.java /out \
    -deleteProject \
    2>&1 | grep -E 'FindFunctions|KeepFunctions|Applied|ERROR|Exception' || true
  test -f "/out/$exe/functions.csv" || { echo "Export failed for $exe"; exit 1; }
done
echo "Done. Output in /out"
