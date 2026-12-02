# Interview Simulator — parte GenAI

*Bozza in lavorazione (ITS ICT Piemonte, gruppo 8). Oggi descrive soprattutto la parte di valutazione, profilo iniziale e report; le altre parti GenAI si aggiungono quando sono pronte.*
*La parte 3D e Unity ha un proprio documento, curato dal team AR/VR e 3D Artist.*

## Cos'è

Interview Simulator è un simulatore di colloquio di lavoro per gli studenti dell'ITS. Lo studente entra in un ufficio virtuale e risponde alle domande di un recruiter 3D. Alla fine riceve un feedback scritto che lo aiuta a prepararsi ai colloqui veri.

Questa cartella contiene la parte **GenAI**: il "cervello" che guida il recruiter e valuta il colloquio.

## Cosa fa la parte GenAI

1. **Prepara il colloquio.** Prima di iniziare, lo studente indica il corso che frequenta, carica il CV se vuole e dice cosa lo preoccupa e cosa vuole migliorare. Il profilo viene salvato (per esempio `cv-luca-b-genai-specialist.json`): la volta dopo lo studente lo sceglie da un elenco e inizia subito un nuovo colloquio, senza rifare la configurazione.
2. **Guida la conversazione.** Il recruiter segue le fasi di un colloquio vero (accoglienza, domande motivazionali e tecniche, approfondimenti, chiusura) e adatta le domande al profilo dello studente.
3. **Tiene l'AI sotto controllo.** Regole e verifiche evitano risposte fuori ruolo, troppo lunghe o inopportune, e proteggono i dati personali.
4. **Valuta e restituisce un feedback.** Ogni risposta viene valutata con criteri chiari, pensati per chi è al primo colloquio: obiettivi ma non troppo severi. Lo studente riceve un voto da 1 a 10, i suoi punti di forza, i passi per migliorare e un riepilogo da scaricare.

## Come funziona, in breve

```mermaid
flowchart LR
  A[Profilo dello studente] --> B[Colloquio con il recruiter 3D]
  B --> C[Valutazione delle risposte]
  C --> D[Report e riepilogo]
```

## Cosa vede lo studente alla fine

- Un **voto da 1 a 10** e un livello: *pronto*, *quasi pronto* o *da preparare*.
- Almeno **3 punti di forza**, per sapere su cosa può contare, e **3 passi per migliorare**, con consigli pratici. Ognuno è legato a una sua risposta.
- Un collegamento con l'obiettivo e le preoccupazioni che aveva indicato all'inizio.
- Un **riepilogo** di domande e risposte, da scaricare.

Il voto lo calcola il programma a partire dai criteri, non lo "inventa" l'AI. Ogni giudizio deve citare una frase detta davvero dallo studente.

## Dati usati per le prove

Per le prove usiamo solo dati inventati: CV verosimili di studenti ITS e risposte d'esempio. Nessun dato personale o sensibile di persone reali è stato usato.

## A che punto siamo

Il progetto è **in sviluppo**. L'avanzamento aggiornato è nella lista attività del team. Questo documento descrive quello che stiamo costruendo; dove una parte non è ancora pronta lo scriviamo chiaramente.

## Chi cura questa parte

Andrea Calzone, Team Leader del gruppo GenAI Specialist: valutazione e punteggio, profilo iniziale, report, controlli su questa parte, documentazione e revisione finale del lavoro GenAI.

## Limiti noti

- Il feedback è un aiuto per esercitarsi, non un giudizio sulla persona né una garanzia sul colloquio vero.
- L'AI può sbagliare: per questo ogni giudizio è legato alle parole dello studente e controllato dal programma.

Per i dettagli tecnici: [SCHEDA-TECNICA.md](SCHEDA-TECNICA.md).
