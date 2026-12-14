# Attività — gruppo GenAI (Andrea)

Valutazione delle risposte, punteggio, profilo iniziale, report e documentazione GenAI.
Design: `docs/lavoro/design-ruolo-c.md` · Piano dei ruoli: `docs/lavoro/prompt-ruoli-genai.md`
Branch di chiusura: `chore/chiusura-progetto-gas` (il Ruolo C è già su `main` dal 9 dicembre)

## Ruolo C
- [x] 0. Cartella base del codice (`harness/valutazione/`) e questa lista
- [x] 1. Corsi ITS e regole del voto (file di configurazione)
- [x] 2. Calcolo del voto 1-10 e del livello
- [x] 3. Controllo delle prove (ogni giudizio cita una frase vera)
- [x] 4. Valutatore delle risposte
- [x] 5. Report finale e riepilogo scaricabile
- [x] 6. Registro di controllo (audit)
- [x] 7. Profilo studente e CV di prova
- [x] 8. 12 casi di prova
- [x] 9. Collegamento a Gemini (con modelli di riserva)
- [x] 10. Prova completa da terminale
- [x] 11. Controllo automatico su GitHub
- [x] 12. Schermate Unity: inizio e report (non servono con Unreal, restano come esempio)
- [x] 13. README e scheda tecnica aggiornati, PR unita a `main` (9 dicembre)

- [x] Simulatore web da provare sul PC: preparazione, colloquio scritto o a voce, risultato

## Ruoli A e B (completati da Andrea il 14 dicembre)
- [x] Fasi del colloquio, 3 stili di recruiter, 3 livelli di difficoltà (`config/conversazione.json`)
- [x] Istruzioni per l'AI del recruiter, versione 1.0.0 (`prompts/recruiter.md`)
- [x] Formato del turno per Unreal, v1.0 (`config/turno-recruiter.schema.json`)
- [x] Controlli sulle domande dell'AI e sulle risposte; nuovo tentativo, poi domanda di riserva
- [x] Segnali per l'avatar e registro di controllo per ogni turno
- [x] 40 prove e 5 candidati simulati; prova vera con Gemini

## Chiusura del progetto
- [x] Guida per collegare Unreal (nella scheda tecnica)
- [x] Slide della presentazione (.pptx, 13 slide, consegnate ad Andrea)
- [x] Pacchetto Windows ricostruito dall'ultima versione (GitHub Actions, 14 dicembre)
- [ ] PR `chore/chiusura-progetto-gas` → `main`, approvata dal team
- [ ] Prova finale sulla macchina virtuale (lista nella scheda tecnica)

## Come Team Leader GAS
- [x] Revisione finale del lavoro GenAI (i ruoli A e B sono stati completati in questo branch)

## Cosa serve dagli altri
- Team AVA: personaggio del recruiter in Unreal, chiamate HTTP al simulatore (guida nella scheda tecnica), animazioni per i segnali. Al 10 dicembre c'è l'ufficio in Unreal Engine 5.8.
