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
        /// <summary>Da 1 a 4; null se scartato (per esempio evidenza non trovata).</summary>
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
        public int? Voto { get; set; }
        public string? Livello { get; set; }
        public double? Media { get; set; }
        public int RisposteValutate { get; set; }
        public bool Parziale { get; set; }
    }
}
