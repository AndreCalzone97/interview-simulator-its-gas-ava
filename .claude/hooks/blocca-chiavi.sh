#!/usr/bin/env bash
# Hook PreToolUse (Edit|Write): blocca file .env e testi che sembrano chiavi API.
# Lo uso perché le chiavi devono stare solo in variabili d'ambiente o secret store, mai nel repo.
input=$(cat)
f=$(jq -r '.tool_input.file_path // ""' <<<"$input")
testo=$(jq -r '(.tool_input.content // "") + "\n" + (.tool_input.new_string // "")' <<<"$input")
nega() {
  jq -n --arg r "$1" '{hookSpecificOutput:{hookEventName:"PreToolUse",permissionDecision:"deny",permissionDecisionReason:$r}}'
  exit 0
}
case "$(basename "$f")" in
  .env|.env.*) nega "Bloccato: i file .env non vanno scritti da Claude (chiavi solo nel secret store).";;
esac
if grep -Eq 'AIza[0-9A-Za-z_-]{30,}|sk-[A-Za-z0-9_-]{20,}' <<<"$testo"; then
  nega "Bloccato: il testo contiene qualcosa che sembra una chiave API (AIza…/sk-…). Usa una variabile d'ambiente."
fi
exit 0
