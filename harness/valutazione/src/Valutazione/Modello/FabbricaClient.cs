// FabbricaClient.cs
// In questo file costruisco il client giusto a partire da config/modello.json e dalla variabile d'ambiente con la chiave.
// Tengo qui la scelta del fornitore così il resto del programma (valutatore, report, Unity) non deve sapere quale modello usa.

using System;
using System.Linq;
using System.Net.Http;
using InterviewSimulator.Valutazione.Modelli;

namespace InterviewSimulator.Valutazione.Modello
{
    public static class FabbricaClient
    {
        public const string VariabileChiaveGemini = "GEMINI_API_KEY";

        // Uso un solo HttpClient condiviso: crearne uno per richiesta esaurisce le connessioni.
        private static readonly Lazy<HttpClient> HttpCondiviso = new Lazy<HttpClient>(() => new HttpClient());

        /// <summary>
        /// Crea il client dal file di configurazione. La chiave si legge con <paramref name="leggiVariabile"/>
        /// (di base le variabili d'ambiente): nei test passo una funzione finta, così non tocco la chiave vera.
        /// </summary>
        public static IModelClient DaConfig(ConfigModello config, Func<string, string?>? leggiVariabile = null, HttpClient? http = null)
        {
            leggiVariabile ??= Environment.GetEnvironmentVariable;
            if (!string.Equals(config.Provider, "gemini", StringComparison.OrdinalIgnoreCase))
                throw new NotSupportedException($"Fornitore non supportato: '{config.Provider}'. Oggi è previsto solo 'gemini'.");
            if (config.Modelli.Count == 0)
                throw new InvalidOperationException("modello.json non contiene nessun modello.");

            // Tolgo spazi e "a capo" finali: capita spesso quando la chiave viene copiata, e renderebbe l'intestazione HTTP non valida.
            var chiave = leggiVariabile(VariabileChiaveGemini)?.Trim();
            if (string.IsNullOrWhiteSpace(chiave))
                throw new InvalidOperationException($"Manca la variabile d'ambiente {VariabileChiaveGemini}. Impostala prima di avviare (mai scriverla nel codice).");

            var condiviso = http ?? HttpCondiviso.Value;
            return new ClientConRiserva(config.Modelli.Select(m =>
                (IModelClient)new GeminiModelClient(condiviso, m, chiave!, config.TimeoutSecondi)));
        }
    }
}
