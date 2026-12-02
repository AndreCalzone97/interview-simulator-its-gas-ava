using System.Collections.Generic;
using System.IO;
using InterviewSimulator.Valutazione.Modelli;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace InterviewSimulator.Valutazione
{
    /// <summary>Legge corsi.json, rubrica.json e modello.json da una cartella.</summary>
    public static class CaricatoreConfig
    {
        internal static readonly JsonSerializerSettings Impostazioni = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        private class FileCorsi
        {
            public List<Corso> Corsi { get; set; } = new List<Corso>();
        }

        public static ConfigValutazione Carica(string cartellaConfig)
        {
            if (!Directory.Exists(cartellaConfig))
                throw new DirectoryNotFoundException($"Cartella di configurazione non trovata: {cartellaConfig}");

            return new ConfigValutazione
            {
                Corsi = Leggi<FileCorsi>(cartellaConfig, "corsi.json").Corsi,
                Rubrica = Leggi<Rubrica>(cartellaConfig, "rubrica.json"),
                Modello = Leggi<ConfigModello>(cartellaConfig, "modello.json")
            };
        }

        private static T Leggi<T>(string cartella, string nomeFile)
        {
            var percorso = Path.Combine(cartella, nomeFile);
            if (!File.Exists(percorso))
                throw new FileNotFoundException($"File di configurazione mancante: {percorso}", percorso);
            return JsonConvert.DeserializeObject<T>(File.ReadAllText(percorso), Impostazioni)
                   ?? throw new InvalidDataException($"File di configurazione vuoto o non valido: {percorso}");
        }
    }
}
