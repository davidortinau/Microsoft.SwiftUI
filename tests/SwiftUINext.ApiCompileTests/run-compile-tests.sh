#!/usr/bin/env bash
# G4/G5 API compile tests. Positive cases must compile; each CompileFail case must be rejected
# with the compiler or analyzer ID in its "// EXPECT:" line (CS-REJECT means any CS error).
# NEXTnnnn IDs come from Microsoft.SwiftUI.Next.Analyzers (shipped in the package).
set -u
cd "$(dirname "$0")"
pass=0; fail=0
build() { dotnet build -c Debug -nologo -v q "$@" 2>&1; }

out=$(build); code=$?
if [ $code -eq 0 ]; then echo "PASS positive (exit 0)"; pass=$((pass+1)); else echo "FAIL positive (exit $code)"; echo "$out" | grep -E "error" | sort -u; fail=$((fail+1)); fi

for f in CompileFail/*.cs; do
  name=$(basename "$f" .cs)
  expect=$(sed -n 's|^// EXPECT: *||p' "$f" | head -1)
  out=$(build -p:CompileFailCase="$name"); code=$?
  ids=$(echo "$out" | grep -oE "error (CS|NEXT)[0-9]+" | sed 's/error //' | sort -u | tr '\n' ' ')
  if [ $code -eq 0 ]; then
    echo "FAIL $name: expected $expect, actual: compiled (exit 0)"; fail=$((fail+1))
  elif [ "$expect" = "CS-REJECT" ] && echo " $ids" | grep -q " CS" || echo " $ids" | grep -q " $expect "; then
    echo "PASS $name: expected $expect, actual $ids(exit $code)"; pass=$((pass+1))
  else
    echo "FAIL $name: expected $expect, actual $ids(exit $code)"; fail=$((fail+1))
  fi
done
echo "RESULT pass=$pass fail=$fail"
[ $fail -eq 0 ]
