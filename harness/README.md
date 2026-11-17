# Harness GenAI — proposta iniziale

La harness gestisce il flusso del colloquio tra il simulatore e il modello GenAI. Questa è una proposta da concordare con GAS e AVA, prima di scegliere implementazione e tecnologie.

## Componenti proposti

- **Configurazione**: versione, impostazioni e profili del recruiter.
- **Prompt**: istruzioni per le fasi del colloquio e per il feedback finale.
- **Contesto**: posizione, dati consentiti del candidato e storico della conversazione.
- **Orchestrazione**: fasi del colloquio e transizioni fra una risposta e la successiva.
- **Integrazione modello**: invio delle richieste e gestione degli errori, senza fissare un provider.
- **Contratto con AVA**: formato condiviso per testo, emozione e gestualità dell'avatar.
- **Guardrail e privacy**: limiti di comportamento e gestione dei dati.
- **Valutazione**: casi di esempio, criteri e risultati delle verifiche.

## Da concordare

1. Motore VR e linguaggio di integrazione con AVA.
2. Modello e modalità di accesso alle API.
3. Formato dei dati scambiati e responsabilità tra GAS e AVA.
4. Organizzazione delle cartelle e criteri di accettazione con Luca e Alessandro.

Non inserire chiavi API o dati personali reali nel repository.
