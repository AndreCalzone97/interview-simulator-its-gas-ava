#!/usr/bin/env bash
# Hook PostToolUse (Write): avvisa se un file .cs non inizia con un commento //.
# Lo uso per ricordare la regola del progetto: ogni file C# ha un'intestazione in prima persona.
f=$(jq -r '.tool_input.file_path // ""')
[[ "$f" == *.cs && -f "$f" ]] || exit 0
prima=$(grep -m1 -v '^\s*$' "$f" | sed 's/^\xEF\xBB\xBF//')
if [[ ! "$prima" =~ ^[[:space:]]*// ]]; then
  m="Attenzione: $(basename "$f") non inizia con un commento //. Aggiungi l'intestazione in prima persona (regola CLAUDE.md)."
  jq -n --arg m "$m" '{systemMessage:$m, hookSpecificOutput:{hookEventName:"PostToolUse",additionalContext:$m}}'
fi
exit 0
