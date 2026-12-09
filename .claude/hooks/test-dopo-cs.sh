#!/usr/bin/env bash
# Hook PostToolUse (Edit|Write): dopo una modifica a un file .cs in harness/valutazione eseguo i test
# e riporto solo la riga di riepilogo, così vedo subito se ho rotto qualcosa senza riempire la chat.
f=$(jq -r '.tool_input.file_path // .tool_response.filePath // ""')
[[ "$f" == *harness/valutazione/*.cs ]] || exit 0
root="$(git -C "$(dirname "$f")" rev-parse --show-toplevel 2>/dev/null)" || exit 0
out=$(cd "$root/harness/valutazione" && dotnet test --nologo -v q 2>&1)
riga=$(grep -E 'Passed!|Failed!|error CS|Superato|Non superato' <<<"$out" | head -3 | tr '\n' ' ')
[ -z "$riga" ] && riga="test: nessun riepilogo trovato"
jq -n --arg m "Test dopo modifica .cs: $riga" '{systemMessage:$m, hookSpecificOutput:{hookEventName:"PostToolUse",additionalContext:$m}}'
exit 0
