// Report.cs
// In questo file descrivo il profilo dello studente (la parte che serve al report) e il report finale.
// Il profilo verrà completato al passo 7 con CV e salvataggio; qui tengo solo i campi che il report usa già.

using System.Collections.Generic;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>Il profilo dello studente raccolto nella configurazione iniziale.</summary>
    public class Profilo
    {
        public string CorsoId { get; set; } = "";
        public string Famiglia { get; set; } = "";
        public string Posizione { get; set; } = "";
        public string Livello { get; set; } = "base";
        // La forma grammaticale ("maschile", "femminile" o "neutra") la sceglie lo studente: il report la usa per rivolgersi a lui o a lei.
        public string Forma { get; set; } = "neutra";
        // Le paure e l'obiettivo servono al report: così il feedback parla di ciò che interessa davvero allo studente.
        public List<string> Paure { get; set; } = new List<string>();
        public string? PauraLibera { get; set; }
        public string? Obiettivo { get; set; }
        public string? ObiettivoLibero { get; set; }
        public bool Consenso { get; set; }
    }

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
