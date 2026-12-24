#!/bin/sh
# Schnelle Übersetzungsprüfung des Unity-Codes ohne Unity-Bau (setzt einen früheren Bau voraus).
set -e
cd "$(dirname "$0")/../unity"
rsp=$(ls Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp | head -1)
out="$(mktemp -d)"
grep -E '^[-/](r|reference|d|define|nostdlib|langversion|unsafe|nowarn)' "$rsp" | grep -v 'Errlings\.Sim' > "$out/a.rsp"
find Assets/Errlings -name '*.cs' ! -path '*/Editor/*' | sed 's/.*/"&"/' >> "$out/a.rsp"
MSYS2_ARG_CONV_EXCL='*' ../../werkzeuge/roslyn/tasks/net472/csc.exe -noconfig -nologo -target:library "-out:$(cygpath -w "$out")\\p.dll" "@$(cygpath -w "$out/a.rsp")" | grep -v 'warning' || true
rm -rf "$out"
