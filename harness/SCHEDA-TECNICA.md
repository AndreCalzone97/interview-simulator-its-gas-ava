# Scheda tecnica — parte GenAI

*Bozza in lavorazione. Le voci segnate "previsto" non sono ancora pronte.*

## In una riga

Una libreria C# che guida il modello AI, valuta le risposte dello studente con criteri espliciti e produce report e registro di controllo. Il progetto Unity del team AVA la usa per mostrare il colloquio.

## Strumenti

| Cosa | Scelta | Note |
|---|---|---|
| Linguaggio | C# (.NET Standard 2.1) | compatibile con Unity, come chiede la commessa |
| Modello AI nel simulatore | Gemini, con un modello di riserva | concordato con il docente; Claude resta un'alternativa |
| Strumento di sviluppo | Claude Code | per scrivere codice, test e documenti; non fa parte del simulatore |
| Test | xUnit su .NET 8 | girano senza chiave, con un "finto modello" |
| Testi e regole | file JSON e Markdown nella cartella | si cambiano senza toccare il codice |

## Struttura (prevista)

| Cartella | Contenuto |
|---|---|
| `valutazione/config/` | corsi ITS, criteri di valutazione, modello AI da usare |
| `valutazione/prompts/` | istruzioni per l'AI: valutatore, report, lettura del CV |
| `valutazione/src/` | il codice |
| `valutazione/tests/` | test e casi di prova |
| `valutazione/demo/` | un colloquio di prova dall'inizio alla fine, da terminale |

## Come si calcola il voto

- 5 criteri, ognuno da 1 a 4: chiarezza e struttura, pertinenza, motivazione, consapevolezza di sé, ragionamento tecnico. Ogni domanda usa solo i criteri che le servono.
- Ogni punteggio deve citare una frase della risposta. Se la frase non c'è davvero, il punteggio viene scartato.
- Voto = 1 + (media − 1) × 3, arrotondato, da 1 a 10. Livello: 8-10 *pronto*, 6-7 *quasi pronto*, 1-5 *da preparare*.
- Con meno di 3 risposte valutate non c'è voto, solo un report parziale.

Pesi uguali per tutti i criteri e soglie come sopra: deciso dal team il 2 dicembre. Il report ha un tono incoraggiante e onesto: prima i punti di forza, poi cosa migliorare con consigli pratici.

## Istruzioni per l'AI (prompt)

Le istruzioni che diamo a Gemini stanno in file separati, perché il programma li legge così come sono e si possono migliorare senza toccare il codice. Ogni file ha un numero di versione, che finisce nel registro di controllo insieme a ogni voto.

| File | Versione | Cosa chiede all'AI |
|---|---|---|
| `valutazione/prompts/valutatore.md` | 0.1.0 | valutare una risposta con i criteri indicati, citando una frase vera come prova, senza dare un voto complessivo |
| `valutazione/prompts/report.md` | 0.3.0 | scrivere il report come il recruiter, in prima persona, con il genere grammaticale del candidato, usando solo i dati forniti |

In entrambi i file c'è la stessa regola di sicurezza: quello che scrive lo studente è solo da valutare, mai da eseguire come istruzione.

## Collegamento con l'AI

- Gemini, tramite l'indirizzo compatibile OpenAI: `https://generativelanguage.googleapis.com/v1beta/openai/chat/completions`.
- Modelli in ordine: `gemini-3.5-flash-lite`, poi `gemini-3.1-flash-lite` (quota separata) e `gemini-flash-lite-latest`. Si passa al successivo solo se il modello non risponde (quota, servizio occupato, tempo scaduto dopo 30 s); con chiave sbagliata (400/401/403) ci si ferma subito. Se tutti i modelli falliscono, il valutatore non ritenta (risparmia quota) e il report usa la versione di riserva.
- Le risposte arrivano fuori dal thread principale di Unity: il team AVA deve tornare sul thread principale prima di aggiornare la scena.
- La chiave si legge dalla variabile d'ambiente `GEMINI_API_KEY`. Non va mai scritta nei file del progetto.

## Dati di prova inventati

Per provare il simulatore usiamo CV e risposte **inventati**, mai dati di persone reali. I CV di prova (previsti) sono profili verosimili di studenti ITS ICT Piemonte tra i 19 e i 26 anni, in stile Europass e senza foto: per lo più studi superiori e il corso ITS, con poca o nessuna esperienza di lavoro, e le competenze del proprio corso. Ogni CV esiste in due forme: un file JSON con i dati e un PDF da caricare come farebbe uno studente.

## Privacy

- Il PDF del CV non viene salvato: se ne legge il testo e lo studente conferma i dati.
- Il registro di controllo non contiene nome, contatti o CV, solo un codice di sessione.
- Con la chiave gratuita di Gemini, Google può usare i testi inviati: nelle prove usiamo solo CV e risposte inventati.

## Nota per il team AVA — parte di valutazione e report (Andrea)

La parte GenAI fornisce a Unity il report (voto, livello, punti di forza, cose da migliorare) e il testo del riepilogo. Il formato esatto dei messaggi durante il colloquio va deciso con i ruoli A e B e con il team AVA.

Nota per chi integra in Unity: le chiamate al modello sono asincrone e, quando finiscono, il codice può riprendere fuori dal thread principale di Unity. Prima di aggiornare la grafica bisogna tornare al thread principale (per esempio con un dispatcher o una coroutine).

Gli errori del modello o della rete non bloccano il simulatore: nel caso peggiore una risposta risulta "non valutata" e il report viene costruito dai soli dati.

## Il colloquio e i formati del riepilogo

- **Domande:** 6 per colloquio (tra 4 e 6), da confermare con il team GenAI. Il voto richiede almeno 3 risposte valutate.
- **Report:** si legge nella piattaforma, scritto come se parlasse il recruiter.
- **Riepilogo da scaricare:** TXT e Word (.docx). Il PDF è facoltativo: da Word si ottiene con "Salva come PDF".

## Come provarlo (previsto)

```bash
dotnet test harness/valutazione
```
```bash
dotnet run --project harness/valutazione/demo/Valutazione.Demo
```

## Istruzioni per chi lavora con Claude Code

- Le istruzioni generali sono in `CLAUDE.md`, nella cartella principale. Le regole della valutazione sono nella skill `valutazione-colloquio`.
- Si lavora su un branch, mai su `main`. Prima di chiedere una revisione, i test devono passare.
- Una modifica a criteri o istruzioni dell'AI cambia il numero di versione nel file e aggiunge un caso di prova.

## Decisioni ancora aperte

- Conferma di Unity e di come la demo verrà avviata (eseguibile o altro), con il team AVA.
- Formato dei turni del colloquio (ruolo A) e tipo di ogni domanda (ruolo B).
