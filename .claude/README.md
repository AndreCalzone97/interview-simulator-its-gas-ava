# Strumenti Claude Code del progetto

Cartella caricata automaticamente da Claude Code per chi clona il repo. Sono istruzioni per l'assistente, non codice dell'applicazione.

| Percorso | Tipo | Origine | Uso |
|---|---|---|---|
| `skills/valutazione-colloquio/` | skill | team (Ruolo C) | regole fisse di griglia, voto, report e audit |
| `skills/readme-interview-simulator/` | skill | team (Ruolo C) | struttura e tono della documentazione |
| `skills/promptify/` | skill | [intellectronica/agent-skills](https://www.skills.sh/intellectronica/agent-skills/promptify), CC0 | trasforma una richiesta lunga o dettata in un elenco chiaro di cose da fare |
| `skills/plain/` | skill | [shihyuho/skills](https://www.skills.sh/shihyuho/skills/plain), MIT | riscrive i testi in linguaggio semplice (`/plain`) |
| `agents/revisore-valutazione.md` | subagente | team (Ruolo C) | verifica regole ed esegue `dotnet test` dopo modifiche alla valutazione |
| `agents/revisore-ux.md` | subagente | team (Ruolo C) | revisione UX/UI di onboarding e report |
| `agents/redattore-docs.md` | subagente | team (Ruolo C) | scrive e aggiorna README e docs dallo stato reale del repo |

Note:
- I subagenti non si chiamano tra loro: li coordina la sessione principale, anche in parallelo (es. revisore-valutazione + revisore-ux sulla stessa PR).
- La skill di revisione grafica Impeccable non è più nel repo (circa 2 MB): chi la vuole la installa sul proprio PC con `npx -y skills add pbakaus/impeccable --skill impeccable --agent claude-code`.
