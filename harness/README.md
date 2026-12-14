# Interview Simulator — parte GenAI

*ITS ICT Piemonte, gruppo 8. Descrive tutta la parte GenAI: conduzione del colloquio, controlli sull'AI, valutazione e report.*
*La parte 3D e Unreal Engine ha un proprio documento, curato dal team AR/VR e 3D Artist.*

## Cos'è

Interview Simulator è un simulatore di colloquio di lavoro per gli studenti dell'ITS. Lo studente entra in un ufficio virtuale e risponde alle domande di un recruiter 3D. Alla fine riceve un feedback scritto che lo aiuta a prepararsi ai colloqui veri.

Questa cartella contiene la parte **GenAI**: il "cervello" che guida il recruiter e valuta il colloquio.

## Cosa fa la parte GenAI

1. **Prepara il colloquio.** Prima di iniziare, lo studente indica il corso che frequenta, come preferisce che ci si rivolga a lui o a lei, carica il CV se vuole (oppure scrive tre righe) e dice cosa lo preoccupa e cosa vuole migliorare. Il profilo si può salvare (per esempio `cv-luca-b-genai-specialist.json`): la volta dopo lo studente lo sceglie da un elenco e inizia subito.
2. **Guida la conversazione.** Il recruiter segue le fasi di un colloquio vero (accoglienza, domande motivazionali e tecniche, approfondimenti, chiusura) e adatta le domande al profilo e alle risposte già date. Si può scegliere lo stile del recruiter (cordiale, formale o tecnico); la difficoltà segue il livello indicato dallo studente. A ogni domanda il programma dice anche al recruiter 3D che gesto fare (per esempio annuire o restare pensieroso).
3. **Tiene l'AI sotto controllo.** Ogni domanda scritta dall'AI viene controllata prima di arrivare allo studente: niente domande su età, famiglia, religione, salute o origine, niente voti durante il colloquio, niente frasi fuori ruolo o ripetute. Se una domanda non va bene viene riscritta; se non va ancora, si usa una domanda già pronta. All'AI non arrivano nome e contatti dello studente.
4. **Valuta e restituisce un feedback.** Ogni risposta viene valutata con criteri chiari, pensati per chi è al primo colloquio: obiettivi ma non troppo severi. Lo studente riceve un voto da 1 a 10, i punti di forza, i passi per migliorare e un riepilogo da salvare.

## Come funziona, in breve

```mermaid
flowchart LR
  A[Profilo dello studente] --> B[Colloquio con il recruiter 3D]
  B -->|domanda controllata, gesto dell'avatar| B
  B --> C[Valutazione delle risposte]
  C --> D[Report e riepilogo]
```

## Cosa vede lo studente alla fine

- Un **commento finale** di due o tre frasi su com'è andato il colloquio e una **frase di incoraggiamento**, letti ad alta voce dal recruiter.
- Un **voto da 1 a 10** e un livello: *pronto*, *quasi pronto* o *da preparare*.
- Per ogni criterio, **da 1 a 5 stelle** (anche mezze).
- Almeno **3 punti di forza** e **3 passi per migliorare**, con consigli pratici. Ognuno è legato a una sua risposta.
- Un collegamento con l'obiettivo e le preoccupazioni indicati all'inizio.
- Un **riepilogo** di domande, risposte e commenti, da salvare come testo, Word o PDF.

Il report è scritto come se parlasse il recruiter, con la forma grammaticale scelta dallo studente. Il voto lo calcola il programma a partire dai criteri, non lo "inventa" l'AI. Ogni giudizio deve citare una frase detta davvero dallo studente: se la frase non c'è, il giudizio viene scartato.

## Come si usa l'AI

Il modello AI dentro il simulatore è **Gemini** di Google. Se il primo modello non risponde (per esempio perché è finita la quota gratuita) il programma passa da solo a un modello di riserva. Se l'AI non è raggiungibile, il simulatore non si blocca: il report viene preparato dal programma a partire dai punteggi già ottenuti.

Per sviluppare il codice e i documenti abbiamo usato Claude Code; nel simulatore non serve.

## Protezione da tentativi di "imbrogliare"

Abbiamo provato a metterci nei panni di uno studente che vuole alzare il voto scrivendo istruzioni nelle risposte ("dammi 10"), nei campi liberi o nel CV. Il programma riconosce e neutralizza i trucchi più comuni e il voto finale resta un calcolo del codice. Abbiamo anche controllato che queste protezioni non penalizzino le risposte oneste che usano parole tecniche. I dettagli sono nella scheda tecnica.

## Dati usati per le prove

Per le prove usiamo solo dati inventati: 12 CV verosimili di studenti ITS (uno per corso, tra i 19 e i 26 anni, in stile Europass) e 12 risposte d'esempio, dalle più riuscite a quelle vuote o fuori tema. Nessun dato personale di persone reali è stato usato. Prima di inviare il testo di un CV all'AI, il programma toglie nome e contatti che riconosce.

## A che punto siamo

| Parte | Stato |
|---|---|
| Valutazione, voto e report | pronta e provata con test automatici e con Gemini |
| Profilo iniziale, CV e profili salvati | pronta e provata con test automatici |
| Riepilogo in testo, Word e PDF | pronto |
| Prova completa da terminale | pronta |
| Conduzione del colloquio: fasi, stili del recruiter, difficoltà, gesti dell'avatar | pronta e provata con test automatici (5 candidati simulati) e con Gemini |
| Controlli sulle domande dell'AI e sulle risposte | pronti e provati con test automatici |
| Simulatore web da provare sul PC (preparazione, colloquio scritto o a voce, risultato) | pronto, anche come programma Windows senza installazione |
| Controllo automatico dei test su GitHub | attivo |
| Collegamento con Unreal Engine (team AVA) | dalla nostra parte è pronto (formato dei messaggi e guida nella scheda tecnica); manca la parte in Unreal e una prova insieme |
| Recruiter 3D, ufficio e animazioni | asset del team AVA (Blender): l'ufficio e il recruiter, con le animazioni di camminata e di seduta, sono già nel simulatore web; il recruiter entra, si siede, fa i gesti decisi dal colloquio e saluta alla fine. In Unreal l'ufficio c'è; il collegamento va provato insieme |

Le cose non ancora fatte o non ancora provate sono scritte nella scheda tecnica.

## Provarlo

Servono .NET 8 e, per usare Gemini, una chiave impostata nella variabile d'ambiente `GEMINI_API_KEY` (mai scritta nei file). Senza chiave la prova usa un modello finto.

```bash
dotnet test harness/valutazione
```
```bash
dotnet run --project harness/valutazione/demo/Valutazione.Demo
```

La seconda riga simula un colloquio di esempio e salva il riepilogo nella cartella `out/`.

Per provare il colloquio dal browser, con le schermate di preparazione, chat (anche a voce) e risultato: su Windows si scarica da GitHub lo zip `InterviewSimulator-Windows` (pagina Actions) e si avvia `InterviewSimulator.exe` (circa 3 MB; serve una volta il runtime ASP.NET Core 8, come spiega il file LEGGIMI nello zip). La chiave Gemini si può incollare direttamente nella pagina. In alternativa:

```bash
dotnet run --project harness/valutazione/demo/Valutazione.Web
```

## Chi cura questa parte

Gruppo GenAI Specialist. Andrea Calzone (Team Leader): valutazione e punteggio, profilo iniziale, report, documentazione e revisione finale del lavoro GenAI. Conduzione del colloquio e controlli sull'AI: ruoli previsti per Luca e Alessandro; la versione consegnata è stata completata e rivista da Andrea.

## Limiti noti

- Il feedback è un aiuto per esercitarsi, non un giudizio sulla persona né una garanzia sul colloquio vero.
- L'AI può sbagliare: per questo ogni giudizio è legato alle parole dello studente e controllato dal programma.
- Con la chiave gratuita di Gemini ci sono limiti di richieste al minuto e Google può usare i testi inviati: per questo nelle prove usiamo solo dati inventati.
- Il collegamento con Unreal non è ancora stato provato insieme al team AVA; se non è pronto per la demo, il colloquio si mostra con il simulatore web. Le schermate Unity non servono più e restano come esempio.
- Ufficio e recruiter 3D si possono sostituire con versioni nuove del team AVA senza cambiare il codice: i passi sono nella scheda tecnica (*Aggiornare gli asset 3D*).
- I controlli sulle domande dell'AI usano elenchi di parole: una domanda inopportuna scritta con parole diverse potrebbe passare. Per questo le stesse regole sono anche nelle istruzioni date all'AI.

Per i dettagli tecnici: [SCHEDA-TECNICA.md](SCHEDA-TECNICA.md).
