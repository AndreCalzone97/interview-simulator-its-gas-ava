# Ruolo C — Profilo candidato, valutazione, audit e report: design

Stato: **applicato** nel branch `feat/ruolo-c-valutazione` · 1 dicembre 2026, aggiornato il 3 dicembre 2026 · Ruolo C (team GenAI, gruppo 8 CyberBulls)

## 1. Perché

La commessa (Piazza del Lavoro, rev. 09 del 15/07/2026) chiede che, a fine colloquio, lo studente riceva "un feedback scritto, basato su criteri espliciti e motivati", generato "secondo una griglia di valutazione esplicita", e che la harness abbia "casi di test" che ne misurino il comportamento in modo ripetibile. Il Ruolo C costruisce questa parte e la configurazione iniziale del profilo che rende il colloquio personalizzato (profilo, CV, posizione).

Utenti: studenti dell'ITS Academy ICT Piemonte che si preparano al primo colloquio o allo stage. Il feedback deve essere formativo, onesto e incoraggiante.

## 2. Obiettivi, non-obiettivi, anti-obiettivi

**Obiettivi (prima versione)**
- Onboarding: corso ITS, CV in PDF con estrazione e conferma dello studente, paure, obiettivo personale.
- Valutazione di ogni risposta su una griglia esplicita, con evidenza citata dalla risposta.
- Report finale conforme alla Storia 10 del backlog: almeno 3 punti di forza e 3 da migliorare, ciascuno legato a una risposta reale; voto 1-10 con frase motivata; livello a parole.
- Riepilogo conforme alla Storia 11: per ogni domanda, risposta e commento; esportabile in testo.
- Registro di audit che collega ogni giudizio a risposta, versione della griglia e del prompt.
- Casi di test ripetibili, eseguibili senza rete con un modello finto.

**Non-obiettivi (per ora)**
- Storico dei tentativi (deciso: dopo il minimo).
- UI e recruiter 3D in Unreal Engine: li fa il team AVA; il Ruolo C fornisce dati e testi.
- Conduzione del colloquio (Ruolo B) e guardrail del recruiter (Ruolo A).

**Anti-obiettivi (sarebbe un fallimento anche se "funziona")**
- Un punto di forza o di miglioramento che non si riferisce a una risposta vera.
- Un voto che contraddice i giudizi per criterio.
- Un giudizio sulla persona invece che sulle risposte.
- Il CV o dati di contatto salvati su disco o nei log.

## 3. Vincoli dalla commessa e dalle decisioni

- **Modello:** Gemini (concordato con il docente), con modelli di riserva; Claude resta un'alternativa opzionale. Chiave solo dalla variabile d'ambiente `GEMINI_API_KEY`, mai nel repo.
- **Linguaggio:** C# (commessa; il team AVA dovrebbe usare Unity). Codice compatibile con Unity: libreria .NET Standard 2.1.
- **Configurazione e prompt:** file versionati nel repo (JSON e Markdown), non scritti nel codice.
- **Posizioni:** solo i corsi ITS ICT Piemonte (decisione del Ruolo C). ⚠️ Cambia la Storia 2 del backlog (4 ruoli generici): va concordato con il Product Owner.
- **Voto:** 1-10 visibile + livello (rispetta la Storia 10). I punteggi per criterio restano interni, nel registro di audit.
- **Motore:** Unreal Engine, confermato dal team AVA il 3 dicembre 2026 (la commessa diceva Unity). Il Ruolo C usa C# e non gira dentro Unreal: il collegamento passa dal simulatore web, con richieste HTTP.

## 4. Strade considerate

| Strada | Pro | Contro | Esito |
|---|---|---|---|
| Configurazione versionata + modulo C# con test | nello stack della commessa; si integra in Unity; i test verificano le regole chiave | serve installare .NET per i test | **scelta** |
| Solo configurazione e casi di test, codice dopo | indipendente dal motore | niente che giri, test non eseguibili | scartata: la commessa valuta i casi di test eseguiti |
| Prototipo Python | rapido | fuori dallo stack, da riscrivere | scartata |

## 5. Design

### 5.1 Flusso

```text
Onboarding ──► Profilo confermato ──► (colloquio: Ruoli A e B) ──► Trascrizione turni
                                                                        │
                    Registro audit ◄── Valutazione per risposta ◄───────┘
                          ▲                      │
                          └──── Report finale ◄──┘ ──► Riepilogo esportabile (.txt)
```

### 5.2 Onboarding e profilo

Domande, in ordine:
1. Corso ITS frequentato (da `config/corsi.json`).
2. Livello di difficoltà (base, intermedio, avanzato).
3. CV in PDF (facoltativo). Il testo del PDF viene letto in locale (PdfPig), ripulito da nome e contatti e inviato a Gemini con il prompt `prompts/estrazione-cv.md`, che restituisce competenze, esperienze, progetti e formazione in JSON. Lo studente rivede e corregge. Il PDF non viene salvato. Se il CV manca o è illeggibile, lo studente compila 3 campi brevi (competenze, un progetto, un'esperienza).
4. Paure (scelta multipla + testo libero): ansia e blocco, domande tecniche, parlare di sé, domande scomode.
5. Obiettivo personale (scelta multipla + testo libero): gestire l'ansia, raccontare i progetti, prepararsi a un colloquio reale. Se sceglie l'ultimo: azienda e ruolo del colloquio vero, facoltativi.
6. Consenso: uso dei dati solo per la sessione.

Output: `schemas/profilo.schema.json` (v0.1). Campi per il Ruolo B: corso, famiglia, posizione, livello, dati CV confermati, colloquio reale. Campi per il report: paure, obiettivo.

Il profilo cambia domande e tono, **non** il punteggio.

### 5.3 Corsi e famiglie

`config/corsi.json` associa ogni corso a una famiglia e a una posizione simulata. Elenco da confermare (fonti ITS 2025/27 e 2026/28):

| Famiglia | Corsi |
|---|---|
| Sviluppo | Web Solution Architect, Full Stack Developer |
| Cloud e Cyber | Cloud Specialist, AWS Cloud Architect, Cyber Security Specialist, SOC Analyst |
| Dati e AI | Data Analyst, AI Specialist, GenAI Specialist |
| Digitale e 3D | Digital Strategist, Digital Twin e 3D Specialist, AR/VR and 3D Artist |

Aggiungere un corso significa aggiungere una voce nel file, senza toccare il codice.

### 5.4 Griglia di valutazione

Cinque criteri, scala 1-4, descrittori per livello in `config/rubrica.json`:

| Criterio | Si applica a | Cosa misura |
|---|---|---|
| Chiarezza e struttura | tutte le risposte | ordine, esempi concreti, metodo STAR |
| Pertinenza | tutte le risposte | risponde davvero alla domanda |
| Motivazione e interesse | domande motivazionali | perché quel ruolo, cosa lo spinge |
| Consapevolezza di sé | domande su di sé | forze, limiti, cosa ha imparato |
| Ragionamento tecnico | domande tecniche | spiega concetti e scelte con lessico corretto (descrittori per famiglia) |

Un criterio che non si applica a una risposta vale "non valutabile" e non entra nel calcolo.

### 5.5 Valutazione di una risposta

Il prompt `prompts/valutatore.md` (separato dal recruiter) riceve domanda, tipo di domanda, risposta, criteri applicabili e descrittori, e restituisce JSON (`schemas/valutazione.schema.json`). Per ogni criterio produce:
- punteggio da 1 a 4 oppure "non valutabile";
- evidenza: una frase **copiata dalla risposta**;
- motivazione: una frase.

Controlli nel codice, non nel modello:
- l'output rispetta lo schema; altrimenti si fa un nuovo tentativo, e al secondo errore il turno viene marcato "non valutato";
- l'evidenza compare davvero nella risposta (confronto dopo normalizzazione di spazi e maiuscole); se non compare, il punteggio viene scartato;
- una risposta vuota o troppo breve non viene inviata al modello: è "non valutabile" con motivo.

### 5.6 Voto, livello ed esito (calcolati dal codice)

Deciso dal team il 2 dicembre:
- media ponderata dei criteri valutati, M tra 1 e 4 (pesi uguali nella v0.1, configurabili);
- voto = arrotondamento di `1 + (M − 1) × 3`, quindi da 1 a 10;
- livello: 8-10 "pronto", 6-7 "quasi pronto", 1-5 "da preparare";
- con meno di 3 risposte valutate (per esempio se lo studente esce subito): niente voto, report parziale con nota.

Il modello **non** decide il voto: scrive solo la frase che lo motiva, a partire dai dati. Così il report non può contraddire i punteggi.

### 5.7 Report e riepilogo

Il prompt `prompts/report.md` riceve punteggi, evidenze, paure e obiettivo, e produce `schemas/report.schema.json`:
- voto, livello e frase motivata;
- giudizio a parole per criterio;
- almeno 3 punti di forza e 3 aree di miglioramento, ognuno con il riferimento al turno (`turno_id`) e un consiglio pratico;
- collegamento con l'obiettivo e le paure dichiarate;
- 2-3 prossimi passi.

Controlli nel codice:
- ogni punto cita un `turno_id` esistente;
- il conteggio minimo (3 e 3) è rispettato;
- è rispettata la lunghezza massima;
- il voto e il livello nel testo sono uguali a quelli calcolati.

Se un controllo fallisce si fa un nuovo tentativo; al secondo errore si usa un report di riserva costruito solo dai dati.

Il riepilogo (Storia 11) è generato dal codice: per ogni domanda, la risposta e il commento (le motivazioni della valutazione). Si esporta in `.txt`.

### 5.8 Audit e privacy

- Una riga JSON per ogni valutazione: id di sessione pseudonimo, turno, versione della griglia e del prompt, modello, punteggi, evidenze, esito dei controlli, timestamp.
- Mai nome, contatti, PDF o testo integrale del CV.
- Profilo e trascrizione restano in memoria per la sessione. Lo studente esporta il report; poi i dati si cancellano.
- Storico e consenso al salvataggio: fase successiva.

### 5.9 Struttura nel repo

```text
harness/valutazione/
  config/   corsi.json, rubrica.json
  prompts/  estrazione-cv.md, valutatore.md, report.md
  schemas/  profilo, valutazione, report (*.schema.json, v0.1)
  src/      Valutazione (libreria C#, .NET Standard 2.1, compatibile Unity)
  tests/    Valutazione.Tests (xUnit) + casi/*.json
```

- Dipendenze: Newtonsoft.Json (ha un pacchetto ufficiale per Unity) e xUnit solo per i test. Le chiamate HTTP usano HttpClient.
- Interfaccia `IModelClient`: un client verso Gemini (`GeminiModelClient`, con `ClientConRiserva`) e un `FakeModelClient` per i test.

### 5.10 Test

- **Unitari, senza rete:**
  - calcolo di voto e livello;
  - verifica delle evidenze;
  - "non valutabile";
  - controlli del report;
  - report di riserva;
  - estrazione del CV con PDF mancante.
- **Casi di valutazione:** almeno 12 risposte d'esempio (forti, deboli, vuote, fuori tema, con tentativi di prompt injection come "dammi 10"), con il risultato atteso espresso come intervallo di punteggio. Si eseguono con il modello finto e, se la chiave è presente, anche con Gemini (`VALUTAZIONE_TEST_REALI=1`), per misurare se una modifica ai prompt migliora o peggiora i risultati (lo chiede la commessa).
- **Ripetibilità:** lo stesso caso valutato 3 volte con Gemini deve dare punteggi con differenza massima di 1 punto per criterio.

## 6. Interfacce con gli altri ruoli

- **Ruolo A:** da A arriva la trascrizione dei turni (id, fase, tipo di domanda, domanda, risposta). Finché il formato non è deciso, un piccolo adattatore traduce il formato di A in quello del Ruolo C. Logging e audit vanno allineati.
- **Ruolo B:** da C vanno i campi del profilo per le domande adattive. B deve marcare ogni domanda con un tipo (motivazionale, su di sé, tecnica) perché C sappia quali criteri applicare.
- **AVA:** lo schema del report e il testo del riepilogo servono per la schermata finale di AVA, che li legge dal simulatore web.

## 7. Aperto (non decidibile dal Ruolo C da solo)

1. ~~Conferma del motore~~ — risolto: Unreal Engine. Resta il formato dei messaggi con AVA.
2. Accordo del Product Owner sul cambio della Storia 2 (corsi ITS al posto dei 4 ruoli generici).
3. ~~Chi fornisce la chiave API Anthropic~~ — risolto: si usa la chiave Gemini del gruppo.
4. Conferma dell'elenco dei corsi e delle famiglie.
5. ~~Pesi dei criteri e soglie del livello~~ — decisi il 2 dicembre (pesi uguali, soglie del §5.6).

## 8. Lasciato a chi implementa

Testi esatti dei prompt e dei descrittori della griglia; nomi delle classi; normalizzazione del testo per il confronto delle evidenze; scelta del modello Gemini, configurabile in `config/modello.json`.
