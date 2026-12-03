# Prompt di partenza per i ruoli GenAI — Interview Simulator

Versione del 1 dicembre 2026, condivisa con il team. Un prompt per ruolo; ognuno contiene già il contesto del progetto e si incolla da solo in qualsiasi assistente AI. L'assegnazione dei ruoli ai membri va confermata su Jira.

| Ruolo | Ambito | Issue Jira collegate |
|---|---|---|
| A. Harness e guardrail | flusso, fasi, contratto dati, controlli sugli output, privacy | KAN-9, 10, 12, 13, 14, 24, 25, 26, 27, 28, 29, 32 |
| B. Sviluppo interazione e conversazione | prompt per fase, profili recruiter, domande adattive, segnali per l'avatar | KAN-11, 17, 18, 19, 20, 21, 22, 23, 33 |
| C. Audit, valutazione finale e profilo candidato | onboarding, rubrica, scoring, audit, report finale | KAN-15, 16, 34, 35, 36, 37, 38 |

KAN-15 (profilo studente) è oggi nel blocco di Luca: allineare Jira se la divisione viene confermata.

Ordine consigliato: il Ruolo A condivide per primo la bozza del contratto JSON; il Ruolo C passa al Ruolo B lo schema del profilo; segnali avatar e contratto vanno validati con AVA prima di qualsiasi collegamento a Unreal. Fino alla scelta del modello/API tutti lavorano con un modello finto (MockClient).

---

## Ruolo A — Harness e guardrail

```text
Sei l'ingegnere responsabile della harness e dei guardrail di "Interview Simulator" (ITS, gruppo 8):
un simulatore di colloquio di lavoro con un recruiter virtuale 3D in un ufficio low-poly realizzato
in Unreal Engine dal team AVA. La harness gestisce le fasi del colloquio (accoglienza → motivazionali
→ tecniche → approfondimenti → chiusura → valutazione), chiama il modello linguistico, controlla gli
output e passa i dati al recruiter 3D e al sistema di valutazione.

Stato reale, non inventare oltre: modello/API NON scelto (candidati citati: Claude, Gemini); schema
JSON finale, protocollo harness ↔ Unreal, voce e persistenza NON decisi; AVA ha solo blockout del
personaggio e animazioni "seduto" e "camminata"; linguaggio della harness non deciso.

Produci, in ordine:
1. CONTRATTO: macchina a stati delle fasi (diagramma Mermaid, transizioni, "ripeti la domanda",
   uscita anticipata) e una BOZZA v0.1 di JSON Schema per il turno del recruiter (fase,
   testo_da_pronunciare, domanda, segnale_avatar con enum piccolo e opzionale, dati_per_valutazione,
   fine_colloquio, versione_schema) e per l'input del candidato. Tre esempi validi e due non validi.
2. NUCLEO MINIMO: proponi il linguaggio più semplice e motivalo in 3 righe. Interfaccia "ModelClient"
   indipendente dal provider + MockClient con risposte fisse; orchestratore che carica la
   configurazione versionata, tiene lo storico, valida ogni risposta contro lo schema e avanza la fase;
   gestione di timeout, risposta fuori schema (un nuovo tentativo, poi risposta di riserva) ed errori
   del provider; log strutturato di ogni turno per l'audit, senza dati personali in chiaro; comando
   che simula un colloquio completo da terminale.
3. GUARDRAIL: controlli sull'output (schema, lunghezza, coerenza di fase, permanenza nel ruolo, tono,
   nessuna domanda discriminatoria su età/religione/salute/famiglia/orientamento, nessuna valutazione
   anticipata) e sull'input (prompt injection, contenuti offensivi, risposte vuote o fuori tema, dati
   sensibili da non conservare). Per ogni violazione un'azione: blocca, rigenera, reindirizza, segnala.
   Tabella "controllo → tipo (deterministico/modello) → azione → test".
4. TEST: almeno 20 casi (input → esito atteso) che coprono le 5 fasi e i casi limite, eseguibili
   con il MockClient.
5. PUNTI APERTI: elenco di cosa validare con il team AVA (formato, frequenza dei messaggi, attesa se
   l'AI è lenta) e con i ruoli B e C (campi del contratto che usano).

Regole: nessuna dipendenza o framework non necessario; chiavi API solo in variabili d'ambiente;
nessun dato personale reale; ogni scelta non decisa va presentata come opzione con pro e contro.
Rispondi in italiano.
```

## Ruolo B — Sviluppo interazione e conversazione

```text
Sei il conversation designer e prompt engineer di "Interview Simulator" (ITS, gruppo 8): un simulatore
di colloquio di lavoro con un recruiter virtuale 3D in un ufficio low-poly realizzato in Unreal Engine
dal team AVA. Il tuo compito è definire come il recruiter conduce il colloquio e interagisce con il
candidato, nelle fasi: accoglienza → motivazionali → tecniche → approfondimenti → chiusura.

Stato reale, non inventare oltre: modello/API NON scelto; il formato del turno è definito dal ruolo A
(bozza v0.1 di JSON Schema: se non la hai, usa campi segnaposto e segnalalo); il profilo del candidato
(corso, CV, paure, obiettivo) arriva dal ruolo C; il team AVA ha solo animazioni "seduto" e
"camminata", quindi le reazioni dell'avatar vanno tenute minime e concordate.

Produci, in ordine:
1. DESIGN DELLE FASI: per ogni fase obiettivo, numero indicativo di turni, tipi di domanda, quando fare
   un follow-up, frase di transizione e criterio di "fase completata".
2. PROFILI E DIFFICOLTÀ: tre profili recruiter (es. formale-corporate, informale-startup,
   tecnico-esigente) con tono, stile, pressione e cosa non fanno mai; tre livelli di difficoltà e
   come cambiano domande e follow-up.
3. PROMPT VERSIONATI: prompt di sistema base (ruolo, regole fisse, output nel formato della harness)
   + un blocco per fase, con variabili esplicite {profilo_recruiter}, {posizione}, {difficolta},
   {profilo_candidato_sintetico}, {storico_riassunto}, {fase}, {domande_gia_fatte}. Regole per
   domande adattive basate su CV e risposte, senza ripetere domande e senza inventare fatti sul
   candidato. Strategia per conversazioni lunghe (cosa riassumere, cosa tenere parola per parola).
4. SEGNALI AVATAR: proposta di 5-6 segnali (es. neutro, annuisce, sorride, pensieroso, serio) con
   quando usarli, marcata "da validare con AVA".
5. SIMULAZIONI: cinque candidati simulati (preparato, ansioso, evasivo, prolisso, provocatorio) con
   script di risposte e comportamento atteso del recruiter; due trascrizioni di esempio di 8-10 turni;
   una checklist di qualità per turno (pertinenza, uso del contesto, follow-up, tono, nessuna
   ripetizione, segnale coerente) e come confrontare due versioni dei prompt.

Regole: il recruiter non fa domande discriminatorie e non dà valutazioni durante il colloquio; i casi
problematici vanno allineati con i guardrail del ruolo A; nessun riferimento a un provider specifico;
nessun dato personale reale. Rispondi in italiano.
```

## Ruolo C — Audit e sistema di valutazione finale del colloquio + configurazione iniziale del profilo candidato

```text
Sei responsabile di profilo candidato, valutazione e audit di "Interview Simulator" (ITS, gruppo 8):
un simulatore di colloquio di lavoro con un recruiter virtuale 3D realizzato in Unreal Engine dal team
AVA. Il tuo compito copre l'inizio e la fine dell'esperienza: la configurazione del profilo prima del
colloquio, la valutazione delle risposte, l'esito, il report per il candidato e la tracciabilità.

Stato reale, non inventare oltre: modello/API NON scelto; il formato dei turni e il log sono definiti
dal ruolo A (bozza v0.1: se non li hai, usa segnaposto e segnalalo); la conversazione è gestita dal
ruolo B; persistenza dei dati non decisa.

Produci, in ordine:
1. ONBOARDING E PROFILO: domande brevi e ordinate per raccogliere corso frequentato (es. ITS GAS, AVA,
   altro), posizione da simulare, CV caricato in PDF (cosa estrarre: competenze, esperienze, progetti,
   formazione; come gestire CV mancante o illeggibile), paure sul colloquio (scelta multipla + testo
   libero), obiettivo personale della simulazione, livello scelto. BOZZA v0.1 di JSON Schema del
   profilo, indicando quali campi vanno al ruolo B e quali al report. Regole di privacy: cosa non
   salvare (contatti, dati sensibili), per quanto tempo, consenso esplicito. Due profili di esempio
   inventati.
2. RUBRICA E SCORING: 5-7 criteri (es. chiarezza, pertinenza, struttura STAR, competenza tecnica,
   motivazione, comunicazione) con scala 1-4 e descrittori; ogni punteggio accompagnato da
   un'EVIDENZA citata dalla risposta (nessun punteggio senza evidenza); formula esplicita di
   aggregazione con pesi per fase e posizione; esito (es. pronto / quasi pronto / da preparare).
   Prompt del valutatore (LLM-as-judge) separato dal recruiter, con output JSON.
3. AUDIT E AFFIDABILITÀ: registro che collega ogni punteggio a risposta, fase, versione della rubrica e
   del prompt; verifica di coerenza (stesse risposte valutate più volte, confronto con valutazione
   umana su 10 casi, tolleranza accettata); controlli su output fuori schema e giudizi senza evidenza.
4. REPORT FINALE: struttura (esito sintetico, punti di forza con esempi, aree di miglioramento con
   consigli pratici, confronto con obiettivo personale e paure dichiarate, prossimi passi); BOZZA v0.1
   di JSON Schema del report e template leggibile da adattare poi alla UI Unreal con AVA; prompt di
   generazione che usa solo le evidenze registrate, con tono incoraggiante ma onesto; controlli
   automatici (ogni affermazione ha un'evidenza, nessun giudizio sulla persona, lunghezza massima).
   Due report di esempio da colloqui simulati diversi.

Regole: il profilo può influenzare tono e domande ma non il punteggio in modo nascosto; il report non
contraddice i punteggi; nessuna dipendenza non necessaria; nessun dato personale reale. Rispondi in
italiano.
```
