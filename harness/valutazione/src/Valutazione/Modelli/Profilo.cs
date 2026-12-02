// Profilo.cs
// In questo file descrivo il profilo dello studente raccolto nella configurazione iniziale: corso, forma grammaticale,
// dati del CV (confermati da lui), paure e obiettivo. Il profilo si salva e si riusa nei colloqui successivi.
// Ho tenuto nome e iniziale del cognome solo per il nome del file e per l'elenco dei profili: i messaggi al modello AI non li
// contengono, e dal testo del CV li tolgo prima dell'invio (vedi AnonimizzatoreCv).

using System;
using System.Collections.Generic;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>I dati letti dal CV (o scritti a mano), che lo studente controlla e conferma prima del colloquio.</summary>
    public class DatiCv
    {
        public List<string> Competenze { get; set; } = new List<string>();
        public List<string> Esperienze { get; set; } = new List<string>();
        public List<string> Progetti { get; set; } = new List<string>();
        public List<string> Formazione { get; set; } = new List<string>();
        // Diventa vero solo quando lo studente ha controllato i dati: l'AI può sbagliare a leggere un CV.
        public bool Confermati { get; set; }
    }

    /// <summary>Un colloquio vero a cui lo studente si sta preparando (facoltativo).</summary>
    public class ColloquioReale
    {
        public string? Azienda { get; set; }
        public string? Ruolo { get; set; }
    }

    /// <summary>Il profilo dello studente raccolto nella configurazione iniziale.</summary>
    public class Profilo
    {
        // Uso liste fisse per paure e obiettivi: così le schermate mostrano scelte chiare e il report sa come interpretarle.
        public static readonly IReadOnlyList<string> PaureStandard = new[] { "ansia_blocco", "domande_tecniche", "parlare_di_se", "domande_scomode" };
        public static readonly IReadOnlyList<string> ObiettiviStandard = new[] { "gestire_ansia", "raccontare_progetti", "colloquio_reale" };
        public static readonly IReadOnlyList<string> FormeValide = new[] { "maschile", "femminile", "neutra" };
        public static readonly IReadOnlyList<string> LivelliValidi = new[] { "base", "intermedio", "avanzato" };

        // Codice casuale del profilo: distingue due studenti con stesso nome, iniziale e corso.
        public string Id { get; set; } = "";
        // Solo per l'archivio dei profili (nome del file ed elenco): non entrano nei messaggi al modello.
        public string Nome { get; set; } = "";
        public string InizialeCognome { get; set; } = "";

        public string CorsoId { get; set; } = "";
        public string Famiglia { get; set; } = "";
        public string Posizione { get; set; } = "";
        public string Livello { get; set; } = "base";
        // Anno di corso all'ITS (1 o 2); facoltativo: serve al recruiter per calibrare le domande.
        public int? Anno { get; set; }
        // Punti di forza scelti dallo studente tra le opzioni del suo corso (id di config/opzioni-profilo.json).
        public List<string> PuntiForza { get; set; } = new List<string>();
        // La forma grammaticale ("maschile", "femminile" o "neutra") la sceglie lo studente: il report la usa per rivolgersi a lui o a lei.
        public string Forma { get; set; } = "neutra";
        public DatiCv? Cv { get; set; }
        // Le paure e l'obiettivo servono al report: così il feedback parla di ciò che interessa davvero allo studente.
        public List<string> Paure { get; set; } = new List<string>();
        public string? PauraLibera { get; set; }
        public string? Obiettivo { get; set; }
        public string? ObiettivoLibero { get; set; }
        public ColloquioReale? ColloquioReale { get; set; }
        public bool Consenso { get; set; }
        // Aggiorno questa data a ogni salvataggio: l'elenco mostra per primi i profili usati di recente.
        public DateTime UltimoUso { get; set; }
    }
}
