// EstrattoreCv.cs
// In questo file leggo il CV in PDF e ne ricavo competenze, esperienze, progetti e formazione.
// Leggo il testo in memoria con PdfPig (funziona anche in Unity) e lo mando al modello come testo: il PDF non viene
// mai copiato né salvato. Il risultato parte sempre "non confermato": lo studente deve controllarlo prima del colloquio.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace InterviewSimulator.Valutazione
{
    public class EstrattoreCv
    {
        // Limiti pensati per un CV di 1-2 pagine: oltre, taglio per non consumare troppa quota del modello.
        public const int MaxCaratteriTesto = 12000;
        public const int MaxByte = 5 * 1024 * 1024;
        private const int MinCaratteriTesto = 40;
        private const int MaxVoci = 12;
        private const int MaxLunghezzaVoce = 200;

        private readonly IModelClient _client;
        private readonly string _promptSistema;

        public EstrattoreCv(IModelClient client, string promptSistema)
        {
            _client = client;
            _promptSistema = promptSistema;
        }

        public string VersionePrompt => Versioni.Da(_promptSistema);

        /// <summary>Legge il testo del PDF e chiede al modello di estrarre i dati. Restituisce null se il CV non è leggibile.</summary>
        /// <param name="nomi">Nome (ed eventualmente cognome) dello studente: tolgo dal testo le righe che li contengono.</param>
        public async Task<DatiCv?> EstraiAsync(byte[] pdf, IEnumerable<string>? nomi = null, CancellationToken ct = default)
        {
            var testo = TestoDaPdf(pdf);
            // Tolgo i dati personali prima di tutto: al modello arrivano solo competenze, esperienze, progetti e formazione.
            if (testo != null) testo = AnonimizzatoreCv.Pulisci(testo, nomi);
            // Un PDF fatto solo di immagini (es. una scansione) non ha testo: non chiamo il modello e propongo i campi manuali.
            if (testo is null || testo.Length < MinCaratteriTesto) return null;
            if (testo.Length > MaxCaratteriTesto) testo = testo.Substring(0, MaxCaratteriTesto);

            var messaggio = "Estrai i dati da questo CV. Rispondi solo con il JSON richiesto.\n" + TestoSicuro.Racchiudi("testo_cv", testo);
            for (var tentativo = 1; tentativo <= 2; tentativo++)
            {
                try
                {
                    var risposta = await _client.InviaAsync(new RichiestaModello { Sistema = _promptSistema, Messaggio = messaggio, MaxToken = 1024 }, ct).ConfigureAwait(false);
                    var dati = DaJson(EstrattoreJson.PrimoOggetto(risposta));
                    if (dati != null) return dati;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (ModelloNonDisponibileException) { break; }
                catch (Exception) { /* risposta strana: riprovo una volta */ }
            }
            return null;
        }

        /// <summary>Quando il CV non c'è o non si legge, lo studente scrive tre righe a mano.</summary>
        public static DatiCv DaCampiManuali(string competenze, string progetto, string esperienza) => new DatiCv
        {
            Competenze = Voci(competenze),
            Progetti = Voci(progetto),
            Esperienze = Voci(esperienza),
            // Li ha scritti lo studente: non c'è niente da far controllare.
            Confermati = true
        };

        // Leggo pagina per pagina e unisco le parole; se il file non è un PDF valido restituisco null invece di bloccare tutto.
        public static string? TestoDaPdf(byte[] pdf)
        {
            // Un CV vero pesa poche centinaia di KB: rifiuto i file enormi prima di aprirli.
            if (pdf is null || pdf.Length == 0 || pdf.Length > MaxByte) return null;
            try
            {
                using var documento = PdfDocument.Open(pdf);
                var sb = new StringBuilder();
                // Uso l'estrattore "in ordine di lettura" perché mantiene gli a capo: mi servono per togliere le righe personali.
                // Mi fermo appena ho abbastanza testo, così un PDF di cento pagine non rallenta il programma.
                foreach (var pagina in documento.GetPages())
                {
                    sb.AppendLine(ContentOrderTextExtractor.GetText(pagina));
                    if (sb.Length > MaxCaratteriTesto) break;
                }
                return sb.ToString().Trim();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static DatiCv? DaJson(JObject? json)
        {
            if (json is null) return null;
            var dati = new DatiCv
            {
                Competenze = Lista(json["competenze"]),
                Esperienze = Lista(json["esperienze"]),
                Progetti = Lista(json["progetti"]),
                Formazione = Lista(json["formazione"]),
                Confermati = false
            };
            // Se il modello non ha trovato nulla considero l'estrazione fallita.
            return dati.Competenze.Count + dati.Esperienze.Count + dati.Progetti.Count + dati.Formazione.Count == 0 ? null : dati;
        }

        // Tengo solo stringhe non vuote, tagliate e in numero limitato: il modello potrebbe restituire elenchi lunghissimi.
        private static List<string> Lista(JToken? t) =>
            t is JArray a
                ? a.Select(LetturaJson.Testo).Where(x => !string.IsNullOrWhiteSpace(x))
                   // Ripulisco anche le voci restituite: se il modello copia un'email o un telefono, non finisce nel profilo.
                   .Select(x => Taglia(AnonimizzatoreCv.PulisciVoce(TestoSicuro.Neutralizza(x!)))).Where(x => x.Length > 0).Take(MaxVoci).ToList()
                : new List<string>();

        private static List<string> Voci(string testo) =>
            string.IsNullOrWhiteSpace(testo) ? new List<string>() : new List<string> { Taglia(TestoSicuro.Neutralizza(testo).Trim()) };

        private static string Taglia(string s) => s.Length <= MaxLunghezzaVoce ? s : s.Substring(0, MaxLunghezzaVoce);
    }
}
