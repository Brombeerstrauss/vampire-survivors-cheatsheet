#!/usr/bin/env bash
# Runs every harness test and compares its output with expected/<test>.txt. A difference means
# the plugin's logic behaves differently: if that is intended, update the file
# (dotnet run -- <test> > expected/<test>.txt) and commit it with the change.
#   bash mod/harness/check.sh       (after: node scripts/export-mod-data.mjs mod/harness/cheatsheet-data.json)
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"
dotnet build -v q -nologo
failed=0
for test in minimap grading stagemap update menukey; do
  if diff -u "expected/$test.txt" <(dotnet run --no-build -- "$test" 2>&1); then
    echo "ok       $test"
  else
    echo "CHANGED  $test (see the diff above)"
    failed=1
  fi
done
exit "$failed"
