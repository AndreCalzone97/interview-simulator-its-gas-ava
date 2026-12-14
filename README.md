# interview-simulator-its-gas-ava
Progetto Interview Simulator - Team GAS e AVA, ITS Laboratorio Integrato

Un simulatore di colloquio per gli studenti ITS ICT Piemonte: un recruiter 3D (team AVA) conduce il colloquio, l'AI (team GenAI Specialist) fa le domande, valuta le risposte e prepara un report con voto e consigli.

## Dove trovare le cose

| Cartella | Cosa contiene |
|---|---|
| `harness/` | parte GenAI: conduzione del colloquio, controlli sull'AI, valutazione, voto, report, simulatore web (anche punto di collegamento per Unreal). Si parte da `harness/README.md` (spiegazione semplice) e `harness/SCHEDA-TECNICA.md` (dettagli per chi sviluppa) |
| `docs/lavoro/` | design della valutazione e piano dei ruoli GenAI |
| `*.blend`, `*.obj` | primi modelli 3D del team AVA (ufficio, posa seduta, camminata); il progetto Unreal è nella cartella condivisa del team AVA |
| `TASKS.md` | attività del gruppo GenAI e cosa serve dagli altri |

Chiavi e dati personali non stanno nel repository: la chiave di Gemini si imposta nella variabile d'ambiente `GEMINI_API_KEY`, e CV e risposte di prova sono inventati.
