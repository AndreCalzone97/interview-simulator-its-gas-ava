using System.Collections.Generic;
using System.Linq;

namespace InterviewSimulator.Valutazione.Modelli
{
    /// <summary>Un corso ITS e la posizione di lavoro che il colloquio simula.</summary>
    public class Corso
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        public string Famiglia { get; set; } = "";
        public string Posizione { get; set; } = "";
    }

    /// <summary>Un criterio di valutazione con i descrittori dei livelli da 1 a 4.</summary>
    public class Criterio
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        public List<string> SiApplicaA { get; set; } = new List<string>();
        public double Peso { get; set; } = 1.0;
        public Dictionary<int, string> Descrittori { get; set; } = new Dictionary<int, string>();
        public Dictionary<string, Dictionary<int, string>> DescrittoriPerFamiglia { get; set; } = new Dictionary<string, Dictionary<int, string>>();
    }

    /// <summary>La griglia di valutazione versionata.</summary>
    public class Rubrica
    {
        public string Versione { get; set; } = "";
        public string Metro { get; set; } = "";
        public List<Criterio> Criteri { get; set; } = new List<Criterio>();

        /// <summary>Criteri che valgono per un tipo di domanda ("motivazionale", "su_di_se", "tecnica"), nell'ordine della griglia.</summary>
        public IEnumerable<Criterio> ApplicabiliA(string tipoDomanda) =>
            Criteri.Where(c => c.SiApplicaA.Contains("tutte") || c.SiApplicaA.Contains(tipoDomanda));
    }

    /// <summary>Quale modello AI usare, con quelli di riserva.</summary>
    public class ConfigModello
    {
        public string Provider { get; set; } = "";
        public List<string> Modelli { get; set; } = new List<string>();
        public int MaxToken { get; set; } = 2048;
        public int TimeoutSecondi { get; set; } = 60;
    }

    /// <summary>Tutta la configurazione letta dalla cartella config/.</summary>
    public class ConfigValutazione
    {
        public List<Corso> Corsi { get; set; } = new List<Corso>();
        public Rubrica Rubrica { get; set; } = new Rubrica();
        public ConfigModello Modello { get; set; } = new ConfigModello();
    }
}
