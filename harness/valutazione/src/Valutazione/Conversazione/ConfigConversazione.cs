// ConfigConversazione.cs
// In questo file descrivo e leggo config/conversazione.json: fasi del colloquio, stili del recruiter, livelli di
// difficoltà, segnali per l'avatar, frasi di passaggio, domande di riserva e parole usate dai controlli.
// Ho messo tutto in un file JSON versionato, come la griglia di valutazione, così chi lavora sulla conversazione cambia
// testi e regole senza toccare il codice C#.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace InterviewSimulator.Valutazione.Conversazione
{
    public class FaseColloquio
    {
        public string Nome { get; set; } = "";
        // Il tipo decide quali criteri della griglia si applicano alla risposta (motivazionale, su_di_se, tecnica).
        public string Tipo { get; set; } = "";
        public string Scopo { get; set; } = "";
    }

    public class StileRecruiter
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        public string Tono { get; set; } = "";
        public string Regole { get; set; } = "";
        public string Mai { get; set; } = "";
    }

    public class LivelloDifficolta
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        public int MaxParole { get; set; } = 45;
        public string Regole { get; set; } = "";
    }

    public class SegnaleAvatar
    {
        public string Id { get; set; } = "";
        public string Quando { get; set; } = "";
    }

    public class ControlliDomanda
    {
        public List<string> TemiVietati { get; set; } = new List<string>();
        public List<string> GiudiziVietati { get; set; } = new List<string>();
        public List<string> FuoriRuolo { get; set; } = new List<string>();
        public double SogliaRipetizione { get; set; } = 0.8;
    }

    public class ControlliRisposta
    {
        public int ParoleMinime { get; set; } = 4;
        public List<string> Offese { get; set; } = new List<string>();
        public List<string> Manipolazione { get; set; } = new List<string>();
    }

    public class ConfigConversazione
    {
        public string Versione { get; set; } = "";
        public string VersioneSchemaTurno { get; set; } = "1.0";
        public List<FaseColloquio> Fasi { get; set; } = new List<FaseColloquio>();
        public Dictionary<string, List<string>> Piani { get; set; } = new Dictionary<string, List<string>>();
        public List<StileRecruiter> Stili { get; set; } = new List<StileRecruiter>();
        public string StilePredefinito { get; set; } = "cordiale";
        public List<LivelloDifficolta> Difficolta { get; set; } = new List<LivelloDifficolta>();
        public string DifficoltaPredefinita { get; set; } = "intermedio";
        public List<SegnaleAvatar> SegnaliAvatar { get; set; } = new List<SegnaleAvatar>();
        public Dictionary<string, string> Transizioni { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> FrasiInput { get; set; } = new Dictionary<string, string>();
        public string Congedo { get; set; } = "";
        public Dictionary<string, string> Riserva { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, List<string>> Glossario { get; set; } = new Dictionary<string, List<string>>();
        public ControlliDomanda ControlliDomanda { get; set; } = new ControlliDomanda();
        public ControlliRisposta ControlliRisposta { get; set; } = new ControlliRisposta();

        public static ConfigConversazione Carica(string cartellaConfig)
        {
            var percorso = Path.Combine(cartellaConfig, "conversazione.json");
            if (!File.Exists(percorso)) throw new FileNotFoundException($"File di configurazione mancante: {percorso}", percorso);
            var c = JsonConvert.DeserializeObject<ConfigConversazione>(File.ReadAllText(percorso), CaricatoreConfig.Impostazioni)
                    ?? throw new InvalidDataException($"File di configurazione vuoto o non valido: {percorso}");
            c.Verifica();
            return c;
        }

        // Controllo subito che il file sia coerente: un piano che cita una fase inesistente romperebbe il colloquio a metà.
        public void Verifica()
        {
            foreach (var piano in Piani)
                foreach (var fase in piano.Value)
                {
                    if (Fasi.All(f => f.Nome != fase)) throw new InvalidDataException($"conversazione.json: il piano {piano.Key} cita la fase '{fase}' che non esiste.");
                    if (!Riserva.ContainsKey(fase)) throw new InvalidDataException($"conversazione.json: manca la domanda di riserva per la fase '{fase}'.");
                }
            if (Stili.All(s => s.Id != StilePredefinito)) throw new InvalidDataException("conversazione.json: lo stile predefinito non esiste.");
            if (Difficolta.All(d => d.Id != DifficoltaPredefinita)) throw new InvalidDataException("conversazione.json: la difficoltà predefinita non esiste.");
        }

        /// <summary>Le fasi da fare con 4, 5 o 6 domande (fuori intervallo uso il piano più vicino).</summary>
        public IReadOnlyList<FaseColloquio> Piano(int domande)
        {
            var n = domande < 4 ? 4 : domande > 6 ? 6 : domande;
            return Piani[n.ToString()].Select(nome => Fasi.First(f => f.Nome == nome)).ToList();
        }

        // Se arriva un id sconosciuto (per esempio da Unreal) non blocco il colloquio: uso quello predefinito.
        public StileRecruiter Stile(string? id) => Stili.FirstOrDefault(s => s.Id == id) ?? Stili.First(s => s.Id == StilePredefinito);
        public LivelloDifficolta Livello(string? id) => Difficolta.FirstOrDefault(d => d.Id == id) ?? Difficolta.First(d => d.Id == DifficoltaPredefinita);
        public bool SegnaleValido(string? id) => SegnaliAvatar.Any(s => s.Id == id);
    }
}
