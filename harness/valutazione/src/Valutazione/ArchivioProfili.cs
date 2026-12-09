// ArchivioProfili.cs
// In questo file salvo i profili degli studenti in una cartella, uno per file (es. cv-luca-b-genai-specialist.json).
// Così la volta dopo lo studente sceglie il suo profilo dall'elenco e inizia subito, senza rifare la configurazione.
// Salvo solo i dati confermati del profilo: mai il PDF del CV né il suo testo completo.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using InterviewSimulator.Valutazione.Modelli;
using Newtonsoft.Json;

namespace InterviewSimulator.Valutazione
{
    /// <summary>Una riga dell'elenco dei profili salvati.</summary>
    public class VoceArchivio
    {
        public string File { get; set; } = "";
        public string NomeVisibile { get; set; } = "";
        public string Corso { get; set; } = "";
        public DateTime UltimoUso { get; set; }
    }

    public class ArchivioProfili
    {
        private readonly string _cartella;
        // Gli stessi caratteri che produce NomeFile: niente cartelle, punti doppi o ":" (che su Windows apre flussi nascosti).
        private static readonly Regex NomeValido = new Regex(@"^cv-[a-z0-9-]+\.json$");

        public ArchivioProfili(string cartella)
        {
            _cartella = cartella;
            Directory.CreateDirectory(cartella);
        }

        /// <summary>Salva (o aggiorna) il profilo e restituisce il nome del file.</summary>
        public string Salva(Profilo p)
        {
            // Senza consenso non conservo nulla: è la regola sulla privacy decisa con il team.
            if (!p.Consenso) throw new InvalidOperationException("Profilo senza consenso: non lo salvo.");
            // Ogni profilo ha un codice interno: se esiste già un file con lo stesso nome ma di un altro studente
            // (due "Luca B." dello stesso corso), non lo sovrascrivo e aggiungo un numero (-2, -3, ...).
            if (string.IsNullOrEmpty(p.Id)) p.Id = Guid.NewGuid().ToString("N");
            var baseNome = NomeFile(p);
            var file = baseNome;
            // Uso un ciclo con contatore: provo -2, -3, ... finché trovo un nome libero o il file è dello stesso profilo.
            for (var n = 2; ; n++)
            {
                var esistente = Leggi(Path.Combine(_cartella, file));
                if (esistente is null || esistente.Id == p.Id) break;
                file = baseNome.Substring(0, baseNome.Length - ".json".Length) + "-" + n + ".json";
            }
            p.UltimoUso = DateTime.UtcNow;
            File.WriteAllText(Path.Combine(_cartella, file), JsonConvert.SerializeObject(p, Formatting.Indented, CaricatoreConfig.Impostazioni), Encoding.UTF8);
            return file;
        }

        /// <summary>I profili salvati, dal più recente. I file illeggibili vengono saltati, non bloccano l'elenco.</summary>
        public IReadOnlyList<VoceArchivio> Elenco()
        {
            var voci = new List<VoceArchivio>();
            // Uso un ciclo con try/catch per file: un solo file rovinato non deve nascondere tutti gli altri.
            foreach (var percorso in Directory.GetFiles(_cartella, "cv-*.json"))
            {
                var p = Leggi(percorso);
                if (p is null) continue;
                voci.Add(new VoceArchivio
                {
                    File = Path.GetFileName(percorso),
                    NomeVisibile = $"{p.Nome} {(p.InizialeCognome ?? "").ToUpperInvariant()}.",
                    Corso = p.CorsoId,
                    UltimoUso = p.UltimoUso
                });
            }
            return voci.OrderByDescending(v => v.UltimoUso).ToList();
        }

        public Profilo? Carica(string file) => Leggi(PercorsoSicuro(file));

        public void Elimina(string file)
        {
            var percorso = PercorsoSicuro(file);
            if (File.Exists(percorso)) File.Delete(percorso);
        }

        /// <summary>cv-nome-iniziale-corso.json, tutto in minuscolo, senza accenti né spazi.</summary>
        public static string NomeFile(Profilo p) =>
            $"cv-{Pulisci(p.Nome)}-{Pulisci(p.InizialeCognome)}-{Pulisci(p.CorsoId)}.json";

        // Accetto solo nomi di file semplici: un nome come "../altro.json" non deve uscire dalla cartella dei profili.
        private string PercorsoSicuro(string file)
        {
            if (file is null || !NomeValido.IsMatch(file))
                throw new ArgumentException("Nome di file del profilo non valido.", nameof(file));
            return Path.Combine(_cartella, file);
        }

        private static Profilo? Leggi(string percorso)
        {
            try
            {
                return File.Exists(percorso)
                    ? JsonConvert.DeserializeObject<Profilo>(File.ReadAllText(percorso), CaricatoreConfig.Impostazioni)
                    : null;
            }
            catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
            {
                // File rovinato o non leggibile: lo salto, non deve bloccare l'elenco.
                return null;
            }
        }

        // Tolgo gli accenti (è -> e) e tengo solo lettere e cifre, con i trattini al posto del resto.
        private static string Pulisci(string testo)
        {
            var sb = new StringBuilder();
            foreach (var c in (testo ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant())
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' ? c : '-');
            }
            var risultato = string.Join("-", sb.ToString().Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries));
            return risultato.Length == 0 ? "x" : risultato;
        }
    }
}
