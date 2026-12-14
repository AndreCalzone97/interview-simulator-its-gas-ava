# Interview Simulator — istruzioni per Claude Code

Simulatore di colloquio per studenti ITS ICT Piemonte: un recruiter 3D (team AVA, Unreal Engine; il collegamento con la parte GenAI passa da richieste HTTP al simulatore web) conduce il colloquio; il team GenAI costruisce la "harness" che guida il modello AI, valuta le risposte e produce il report. Commessa: Piazza del Lavoro. Fine lavori: martedì 8 dicembre 2026. Presentazione al cliente: mercoledì 16 dicembre 2026, pomeriggio. Lavoro GAS chiuso il 14 dicembre.

## Come comunicare (vale sempre)
- Italiano, **linguaggio semplice** (skill `plain`) e **breve** (skill `ponytail`): prima cosa è stato fatto e perché, poi i dettagli. Niente gergo non necessario; se serve un termine tecnico, spiegalo in poche parole.
- Tono da collega, **umile**: niente "perfetto", "impeccabile", "ho risolto tutto". Di' cosa hai fatto, cosa hai verificato e cosa no. Vale anche per i documenti del progetto.
- **Ogni file citato**: nome, cartella, branch, a cosa serve in una frase. Per i file importanti mandalo anche come scheda (SendUserFile) e di' come scaricarlo.
- Per ogni passaggio di lavoro: cosa ho fatto → a cosa serve → cosa resta.
- Domande a scelta multipla quando c'è da decidere; domande aperte solo se richieste.
- **Messaggi lunghi o dettati:** prima di agire, riassumi in "Ho capito così" (massimo 6 punti, come fa la skill `promptify`), poi procedi.
- **Stato del lavoro:** alla fine di ogni passo, 2-3 righe su a che punto siamo. La dashboard solo se richiesta.
- `caveman` solo se lo chiede Andrea: rende i testi più secchi di quanto voglia `plain`.

## Chi è Andrea nel progetto
Team Leader del gruppo GenAI Specialist (GAS) e responsabile del Ruolo C: valutazione e metriche, configurazione iniziale del profilo, controlli ("mini harness") solo di questa parte, documentazione GenAI e revisione finale del lavoro GAS. Harness e guardrail generali e conversazione sono di altri membri del gruppo.

## Dashboard del Ruolo C
"Dashboard", "pipeline" o "come siamo messi" = aggiorna e mostra la dashboard del Ruolo C (artifact "Pipeline Ruolo C") e `TASKS.md`.

## Documentazione GenAI
Solo due documenti, in `harness/`: `README.md` (semplice, lo legge anche il cliente) e `SCHEDA-TECNICA.md` (dettagli tecnici e istruzioni per chi sviluppa). Niente altri documenti nuovi senza chiedere. Il team AVA ha la sua documentazione.

## Regole di lavoro
- Mai commit su `main`; un branch per lavoro, PR revisionate dal team.
- Chiavi API solo in variabili d'ambiente o secret store, mai nel repo. Nessun dato personale reale: CV e risposte di prova sono inventati.
- **Chi fa cosa:** Gemini è il modello AI *dentro* il simulatore (valuta, scrive il report, legge il CV; `GEMINI_API_KEY`). Claude Code è lo strumento con cui sviluppiamo (codice, architettura, documenti); nel simulatore Claude resta solo un'alternativa opzionale.
- Prima di dire "fatto": test eseguiti e risultato mostrato.
- **Commenti nei file C#:** ogni file e ogni sezione principale hanno un commento in prima persona, tono accademico ma semplice e breve: cosa fa la parte e perché ho scelto quella funzione, chiamata o ciclo (es. "Uso un ciclo qui perché…"). Niente commenti su ogni riga ovvia.
- Regole della valutazione: skill `valutazione-colloquio`. Documentazione: skill `readme-interview-simulator`.
