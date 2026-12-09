---
name: readme-interview-simulator
description: Struttura, tono e controlli per il README e la documentazione di Interview Simulator. Usala quando si scrive o aggiorna README.md, docs/ o la documentazione di una parte (harness, valutazione, Unity).
---

# README e documentazione di Interview Simulator

## Quali documenti
La parte GenAI ha solo due documenti in `harness/`: `README.md` per il cliente e i docenti (semplice, poche righe tecniche) e `SCHEDA-TECNICA.md` per chi sviluppa. Il README principale del repo e la parte 3D li cura il team AVA.

Tono umile: descrivi cosa fa e cosa non fa ancora, senza aggettivi celebrativi.

## Pubblico
Docenti e committente (Piazza del Lavoro), compagni GenAI e AVA, chi clona il repo per la demo. Devono capire il progetto in 2 minuti e farlo partire in 10.

## Struttura del README principale
1. **Cos'è** — una frase + immagine o GIF della scena.
2. **Come funziona** — diagramma Mermaid del flusso: onboarding → colloquio (harness + avatar) → valutazione → report.
3. **Avvio rapido** — requisiti (versione Unity, .NET), chiave API come variabile d'ambiente, comandi esatti.
4. **Struttura del repo** — tabella cartella → contenuto → responsabile.
5. **Le parti** — harness e guardrail, conversazione, valutazione e report, avatar e ambiente 3D: cosa fa, dove sta, come si testa.
6. **Formato di scambio harness ↔ Unreal** — esempio JSON reale.
7. **Test e qualità** — come lanciare i test e i casi di valutazione.
8. **Team e ruoli** — nomi e ruoli come da scheda del gruppo.
9. **Limiti noti e prossimi passi.**

## Regole di scrittura
- Italiano, frasi brevi, termini tecnici spiegati alla prima occorrenza.
- Ogni comando è copiabile e verificato: non documentare ciò che non esiste ancora; se è previsto, scrivi "previsto" e chi lo fa.
- Nessuna chiave, email personale o dato reale di candidati.
- Link relativi ai file del repo; un solo punto di verità per ogni informazione (non duplicare: rimanda).

## Prima di consegnare
- Rileggi da zero come un docente che non conosce il progetto.
- Prova ogni comando dell'avvio rapido.
- Controlla che nomi dei file e percorsi esistano.
