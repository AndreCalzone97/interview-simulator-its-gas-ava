// Valutazioni.cs
// In questo file descrivo i dati che passano tra le parti della valutazione:
// il turno del colloquio, il giudizio su ogni criterio e l'esito finale.
// Li tengo in un file separato perché li usano il valutatore, il calcolo del voto, il report e il registro di controllo.

using System.Collections.Generic;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>Un turno del colloquio: la domanda del recruiter e la risposta dello studente.</summary>
    public class Turno
    {
        public string Id { get; set; } = "";
        public string Fase { get; set; } = "";
        /// <summary>"motivazionale", "su_di_se" o "tecnica": decide quali criteri si applicano.</summary>
        public string TipoDomanda { get; set; } = "";
        public string Domanda { get; set; } = "";
        public string Risposta { get; set; } = "";
    }

    // Uso un elenco di stati (enum) invece di un testo libero: così non posso sbagliare a scriverli e il compilatore mi aiuta.
    public enum StatoValutazione
    {
        /// <summary>Valutato dal modello, con almeno un punteggio da controllare.</summary>
        Valutato,
        /// <summary>Non si può valutare (risposta vuota o troppo breve): non si chiama il modello.</summary>
        NonValutabile,
        /// <summary>Il modello non ha dato un risultato valido dopo il nuovo tentativo.</summary>
        NonValutato
    }

    /// <summary>Il giudizio su un criterio: punteggio, frase citata dalla risposta e motivo.</summary>
    public class PunteggioCriterio
    {
        public string Criterio { get; set; } = "";
        // Uso un numero "che può mancare" (int?) perché un punteggio scartato deve restare visibile, ma senza valore.
        public int? Punteggio { get; set; }
        public string? Evidenza { get; set; }
        public string Motivazione { get; set; } = "";
        public bool NonValutabile { get; set; }
    }

    /// <summary>La valutazione di un turno.</summary>
    public class ValutazioneTurno
    {
        public string TurnoId { get; set; } = "";
        public StatoValutazione Stato { get; set; }
        public List<PunteggioCriterio> Punteggi { get; set; } = new List<PunteggioCriterio>();
        public string? Motivo { get; set; }
    }

    /// <summary>Il risultato finale calcolato dal codice.</summary>
    public class EsitoVoto
    {
        // Voto e livello possono mancare: succede quando ci sono meno di 3 risposte valutate (report parziale).
        public int? Voto { get; set; }
        public string? Livello { get; set; }
        public double? Media { get; set; }
        public int RisposteValutate { get; set; }
        public bool Parziale { get; set; }
    }
}
