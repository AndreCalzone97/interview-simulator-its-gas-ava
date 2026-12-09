// Config.cs
// In questo file descrivo la forma dei dati di configurazione: corsi, criteri di valutazione e modello AI.
// Ho scelto classi semplici (non "record") perché Unity le gestisce senza componenti aggiuntivi.
// I valori veri non stanno qui ma nei file JSON della cartella config/, così si possono cambiare senza toccare il codice.

using System.Collections.Generic;
using System.Linq;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>Un corso ITS e la posizione di lavoro che il colloquio simula.</summary>
    public class Corso
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        // Uso la "famiglia" per raggruppare corsi simili: mi serve per scegliere le domande e i descrittori tecnici giusti.
        public string Famiglia { get; set; } = "";
        public string Posizione { get; set; } = "";
    }

    /// <summary>Un criterio di valutazione con i descrittori dei livelli da 1 a 4.</summary>
    public class Criterio
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        // Indico a quali tipi di domanda si applica il criterio: "tutte" oppure un tipo preciso (es. "tecnica").
        public List<string> SiApplicaA { get; set; } = new List<string>();
        public double Peso { get; set; } = 1.0;
        // Uso un dizionario livello -> testo perché ogni livello (1-4) ha la sua descrizione.
        public Dictionary<int, string> Descrittori { get; set; } = new Dictionary<int, string>();
        // Solo per il criterio tecnico: descrizioni diverse per ogni famiglia di corsi.
        public Dictionary<string, Dictionary<int, string>> DescrittoriPerFamiglia { get; set; } = new Dictionary<string, Dictionary<int, string>>();
    }

    /// <summary>La griglia di valutazione versionata.</summary>
    public class Rubrica
    {
        // Tengo la versione perché ogni voto nel registro di controllo deve dire con quale griglia è stato dato.
        public string Versione { get; set; } = "";
        public string Metro { get; set; } = "";
        public List<Criterio> Criteri { get; set; } = new List<Criterio>();

        /// <summary>Criteri che valgono per un tipo di domanda ("motivazionale", "su_di_se", "tecnica"), nell'ordine della griglia.</summary>
        // Uso un filtro (Where) invece di un ciclo scritto a mano: è più breve e mantiene l'ordine della griglia.
        public IEnumerable<Criterio> ApplicabiliA(string tipoDomanda) =>
            Criteri.Where(c => c.SiApplicaA.Contains("tutte") || c.SiApplicaA.Contains(tipoDomanda));
    }

    /// <summary>Quale modello AI usare, con quelli di riserva.</summary>
    public class ConfigModello
    {
        public string Provider { get; set; } = "";
        // Tengo una lista di modelli in ordine: se il primo è occupato, il programma passa al successivo.
        public List<string> Modelli { get; set; } = new List<string>();
        public int MaxToken { get; set; } = 2048;
        public int TimeoutSecondi { get; set; } = 60;
        // Modelli e voce per leggere le domande ad alta voce (facoltativi: senza, la pagina usa la voce del browser).
        public List<string> ModelliVoce { get; set; } = new List<string>();
        public string Voce { get; set; } = "Charon"; // voce maschile, coerente con il recruiter disegnato
    }

    /// <summary>Una scelta proposta nella configurazione iniziale (id stabile + testo da mostrare).</summary>
    public class Opzione
    {
        public string Id { get; set; } = "";
        public string Etichetta { get; set; } = "";
    }

    /// <summary>Le opzioni della configurazione iniziale: i punti di forza, comuni e per famiglia di corso.</summary>
    public class OpzioniProfilo
    {
        public string Versione { get; set; } = "";
        public int MaxPuntiForza { get; set; } = 3;
        public List<Opzione> PuntiForzaComuni { get; set; } = new List<Opzione>();
        public Dictionary<string, List<Opzione>> PuntiForzaPerFamiglia { get; set; } = new Dictionary<string, List<Opzione>>();

        /// <summary>I punti di forza proposti a chi frequenta un corso di questa famiglia: prima quelli del corso, poi i comuni.</summary>
        // Uso Concat per unire le due liste senza copiarle a mano: prima le opzioni del mestiere, che sono le più utili.
        public IEnumerable<Opzione> PuntiForzaPer(string famiglia) =>
            (PuntiForzaPerFamiglia.TryGetValue(famiglia, out var propri) ? propri : new List<Opzione>()).Concat(PuntiForzaComuni);
    }

    /// <summary>Tutta la configurazione letta dalla cartella config/.</summary>
    public class ConfigValutazione
    {
        public List<Corso> Corsi { get; set; } = new List<Corso>();
        public Rubrica Rubrica { get; set; } = new Rubrica();
        public ConfigModello Modello { get; set; } = new ConfigModello();
        public OpzioniProfilo Opzioni { get; set; } = new OpzioniProfilo();
    }
}
