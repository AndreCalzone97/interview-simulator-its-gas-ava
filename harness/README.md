# Harness GenAI — proposta iniziale

La harness gestisce il flusso del colloquio tra il simulatore Unreal Engine e il modello GenAI. Questa proposta è da completare con il team GAS e AVA.

## Componenti proposti

- **Configurazione**: versione, impostazioni e profili del recruiter.
- **Prompt**: istruzioni per le fasi del colloquio e per il feedback finale.
- **Contesto**: posizione, dati consentiti del candidato e storico della conversazione.
- **Orchestrazione**: fasi del colloquio e transizioni fra una risposta e la successiva.
- **Integrazione modello**: invio delle richieste e gestione degli errori, senza fissare un provider.
- **Contratto con AVA**: modalità e formato di comunicazione tra AI e avatar da definire con il team AVA.
- **Guardrail e privacy**: limiti di comportamento e gestione dei dati.
- **Valutazione**: casi di esempio, criteri e risultati delle verifiche.

## Decisioni e punti aperti

- **Motore:** Unreal Engine, confermato dal team.
- **Strumenti AI di lavoro:** scelti dai membri a propria discrezione. Il modello o servizio AI integrato nel simulatore e le relative API restano da definire.
- **Ruoli:** Andrea coordina il team GenAI; Luca e Alessandro sono coder. Le assegnazioni operative sono su Jira; le attività previste per Luca risultano ancora non assegnate in attesa del suo accesso.
- **Colloquio e feedback:** il team GAS concorda nel complesso con il backlog; i dettagli sono ancora da verificare.
- **Integrazione:** Andrea chiederà ad AVA come l'AI comunicherà con l'avatar. Formato dei dati e responsabilità tecniche sono da concordare.

Non inserire chiavi API o dati personali reali nel repository.
