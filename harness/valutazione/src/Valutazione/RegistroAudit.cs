// RegistroAudit.cs
// In questo file scrivo il registro di controllo: per ogni risposta valutata salvo una riga con chi ha dato il giudizio
// (modello), con quali regole (versione della griglia e del prompt), i punteggi, le prove e l'esito dei controlli.
// Serve a verificare dopo come è stato dato ogni voto. Non salvo la risposta completa: basta un codice di sessione.
// Le prove sono brevi frasi della risposta; SessioneValutazione ne toglie nome, email, telefoni e link prima di scriverle.

using System;
using System.Collections.Generic;
using System.IO;
using InterviewSimulator.Valutazione.Modelli;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace InterviewSimulator.Valutazione
{
    /// <summary>Una riga del registro di controllo.</summary>
    public class VoceAudit
    {
        // Un codice casuale per la sessione, non il nome dello studente.
        public string SessioneId { get; set; } = "";
        public string TurnoId { get; set; } = "";
        public string VersioneRubrica { get; set; } = "";
        public string VersionePrompt { get; set; } = "";
        public string Modello { get; set; } = "";
        public string Stato { get; set; } = "";
        public List<PunteggioCriterio> Punteggi { get; set; } = new List<PunteggioCriterio>();
        public List<string> EsitoControlli { get; set; } = new List<string>();
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }

    public class RegistroAudit
    {
        private readonly TextWriter _destinazione;

        // Scrivo una riga JSON per voce (formato "JSON Lines"): si legge facilmente e si può aggiungere una riga alla volta.
        private static readonly JsonSerializerSettings Impostazioni = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Ignore
        };

        // Ricevo un TextWriter invece di un percorso: così posso scrivere su file nel programma e in memoria nei test.
        public RegistroAudit(TextWriter destinazione) => _destinazione = destinazione;

        public void Scrivi(VoceAudit voce)
        {
            _destinazione.Write(JsonConvert.SerializeObject(voce, Impostazioni));
            _destinazione.Write('\n');
            _destinazione.Flush();
        }
    }
}
