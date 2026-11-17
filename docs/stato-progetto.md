# Interview Simulator — stato del progetto

Aggiornamento del 17 novembre 2026. Questo documento riporta il lavoro noto al team e va aggiornato con l'avanzamento effettivo.

## Lavoro svolto

- Creato il repository condiviso; Andrea riferisce di averlo condiviso con i membri del team.
- Esaminati la commessa e il backlog Team8 0.1; le attività iniziali AVA sono state riportate su Jira secondo le assegnazioni indicate nel backlog.
- Avviata la ripartizione delle attività GenAI su Jira. Andrea è team leader; Luca e Alessandro sono coder.
- Confermato Unreal Engine con il team AVA. È prevista una prima versione low poly con stanza, personaggio e animazioni.
- Preparata una proposta iniziale di documentazione della harness nella pull request #1, ancora in bozza.
- Avviato il confronto GAS–AVA su reazioni e animazioni dell'avatar.

## Stato delle attività di Andrea

Al momento dell'aggiornamento, Jira riporta **in corso**:

- [KAN-4](https://interview-simulator.atlassian.net/browse/KAN-4): repository e workflow Git. Convenzioni, template PR e gestione dei conflitti restano da definire e documentare.
- [KAN-8](https://interview-simulator.atlassian.net/browse/KAN-8): backlog e roadmap. Priorità, stime e roadmap vanno ancora raffinate con il team.
- [KAN-23](https://interview-simulator.atlassian.net/browse/KAN-23): confronto con AVA su emozioni e gesti. I comportamenti non sono ancora stati validati.
- [KAN-46](https://interview-simulator.atlassian.net/browse/KAN-46): documentazione della harness. La proposta è nella [PR #1](https://github.com/AndreCalzone97/interview-simulator-its-gas-ava/pull/1) e va completata e rivista.

Nessuna delle attività assegnate ad Andrea risulta completata su Jira alla data di questo aggiornamento.

## Da chiarire e realizzare

- Definire con AVA come scambiare dati fra GenAI e Unreal e collegare le reazioni dell'avatar alle animazioni. AVA non ha ancora realizzato un prototipo, secondo l'ultimo confronto.
- Definire il modello o servizio AI integrato nel simulatore; gli strumenti usati dai singoli per lavorare sono a loro discrezione.
- Assegnare su Jira le attività previste per Luca quando il suo account sarà selezionabile.
- Aggiornare i riferimenti tecnici a Unity/C# nelle issue interessate dopo aver concordato l'integrazione Unreal.
- Rivedere la documentazione nella pull request con il team prima del merge.

La scelta di proteggere `main` è stata comunicata da Andrea; la configurazione effettiva non è stata verificata dal connettore GitHub.
