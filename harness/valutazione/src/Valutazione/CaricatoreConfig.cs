// CaricatoreConfig.cs
// In questo file leggo i tre file di configurazione (corsi, griglia, modello) e li trasformo in oggetti C#.
// Ho separato la lettura dal resto del programma così, se cambia la cartella o il formato, devo modificare un solo punto.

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
        // Uso Newtonsoft.Json perché funziona anche dentro Unity.
        // La strategia "snake_case" mi permette di scrivere nei JSON nomi come "si_applica_a" e di leggerli in "SiApplicaA".
        internal static readonly JsonSerializerSettings Impostazioni = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        // Classe di appoggio: corsi.json contiene un oggetto con dentro la lista "corsi".
        private class FileCorsi
        {
            public List<Corso> Corsi { get; set; } = new List<Corso>();
        }

        public static ConfigValutazione Carica(string cartellaConfig)
        {
            // Controllo subito la cartella: preferisco un errore chiaro con il percorso piuttosto che un errore vago più avanti.
            if (!Directory.Exists(cartellaConfig))
                throw new DirectoryNotFoundException($"Cartella di configurazione non trovata: {cartellaConfig}");

            return new ConfigValutazione
            {
                Corsi = Leggi<FileCorsi>(cartellaConfig, "corsi.json").Corsi,
                Rubrica = Leggi<Rubrica>(cartellaConfig, "rubrica.json"),
                Modello = Leggi<ConfigModello>(cartellaConfig, "modello.json"),
                // Le opzioni del profilo sono facoltative: senza il file la configurazione iniziale propone solo le scelte fisse.
                Opzioni = File.Exists(Path.Combine(cartellaConfig, "opzioni-profilo.json"))
                    ? Leggi<OpzioniProfilo>(cartellaConfig, "opzioni-profilo.json")
                    : new OpzioniProfilo()
            };
        }

        // Uso un metodo generico (<T>) per non ripetere tre volte lo stesso codice di lettura.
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
