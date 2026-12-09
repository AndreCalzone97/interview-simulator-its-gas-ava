// Report.cs
// In questo file descrivo il report finale: voto, livello, punti di forza e passi per migliorare, ognuno legato a una risposta.
// Il profilo dello studente sta in Profilo.cs.

using System.Collections.Generic;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>Un punto del report legato a una risposta precisa.</summary>
    public class PuntoReport
    {
        // Ogni punto cita il turno: così lo studente sa a quale sua risposta si riferisce.
        public string TurnoId { get; set; } = "";
        public string Testo { get; set; } = "";
        public string Consiglio { get; set; } = "";
    }

    /// <summary>Il giudizio a parole su un criterio (il numero resta nel registro di controllo).</summary>
    public class GiudizioCriterio
    {
        public string Criterio { get; set; } = "";
        public string Giudizio { get; set; } = "";
    }

    /// <summary>Il report finale per lo studente.</summary>
    public class Report
    {
        public int? Voto { get; set; }
        public string? Livello { get; set; }
        public string FraseVoto { get; set; } = "";
        // Un commento complessivo di una o due frasi su com'è andato il colloquio: la prima cosa che lo studente legge.
        public string Sintesi { get; set; } = "";
        // L'ultima frase del report: un incoraggiamento sincero e costruttivo, né severo né troppo generoso.
        public string Incoraggiamento { get; set; } = "";
        public List<GiudizioCriterio> GiudiziCriteri { get; set; } = new List<GiudizioCriterio>();
        public List<PuntoReport> PuntiForza { get; set; } = new List<PuntoReport>();
        public List<PuntoReport> Miglioramenti { get; set; } = new List<PuntoReport>();
        public string CollegamentoObiettivo { get; set; } = "";
        public List<string> ProssimiPassi { get; set; } = new List<string>();
        // "Parziale" se le risposte valutate erano troppo poche per un voto; "DiRiserva" se l'ho costruito senza il modello.
        public bool Parziale { get; set; }
        public bool DiRiserva { get; set; }
    }
}
