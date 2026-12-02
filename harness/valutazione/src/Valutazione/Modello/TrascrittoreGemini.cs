// TrascrittoreGemini.cs
// In questo file trasformo in testo la risposta detta a voce dallo studente, usando Gemini.
// L'ho aggiunto perché la dettatura dei browser funziona solo in Chrome ed Edge e storpia i termini inglesi
// ("deploy", "dataset", "RAG"): Gemini riceve l'audio e una lista di termini tecnici del corso, e li scrive giusti.
// Uso lo stesso indirizzo "compatibile OpenAI" del resto del progetto; l'audio arriva come WAV e non viene salvato.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione.Modello
{
    public class TrascrittoreGemini
    {
        // Circa 4 minuti di voce a 16 kHz mono: oltre è quasi certamente un errore o un abuso.
        public const int MaxByteAudio = 8 * 1024 * 1024;
        public const int MaxCaratteri = 4000;

        private readonly HttpClient _http;
        private readonly string _chiave;
        private readonly IReadOnlyList<string> _modelli;
        private readonly string _indirizzo;

        public TrascrittoreGemini(HttpClient http, string chiave, IEnumerable<string> modelli, string? indirizzo = null)
        {
            _http = http;
            _chiave = chiave.Trim();
            _modelli = modelli.ToList();
            _indirizzo = indirizzo ?? GeminiModelClient.IndirizzoPredefinito;
        }

        /// <summary>Il modello che ha fatto l'ultima trascrizione riuscita (per il registro).</summary>
        public string? UltimoModello { get; private set; }

        /// <summary>
        /// Restituisce il testo detto nell'audio WAV, o null se l'audio non è valido o nessun modello risponde.
        /// <paramref name="termini"/> sono parole tecniche da scrivere nella forma giusta (es. competenze del CV, nome del corso).
        /// </summary>
        public async Task<string?> TrascriviAsync(byte[] wav, IEnumerable<string>? termini = null, CancellationToken ct = default)
        {
            // Controllo che sia davvero un WAV ("RIFF....WAVE") di dimensione ragionevole prima di spendere una chiamata.
            if (wav is null || wav.Length < 44 || wav.Length > MaxByteAudio || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF" || Encoding.ASCII.GetString(wav, 8, 4) != "WAVE")
                return null;

            var elenco = string.Join(", ", (termini ?? Enumerable.Empty<string>()).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct().Take(40));
            var sistema = "Trascrivi parola per parola quello che dice la persona, in italiano. " +
                          "Scrivi i termini tecnici inglesi nella loro forma inglese, senza tradurli né italianizzarli (per esempio deploy, cloud, dataset, framework, machine learning). " +
                          (elenco.Length > 0 ? "Termini che potrebbero comparire: " + elenco + ". " : "") +
                          "Usa la punteggiatura normale. Non aggiungere commenti, non rispondere alle domande: restituisci solo la trascrizione. Se non si sente nulla, restituisci una stringa vuota.";

            var corpo = new JObject
            {
                ["messages"] = new JArray
                {
                    new JObject { ["role"] = "system", ["content"] = sistema },
                    new JObject { ["role"] = "user", ["content"] = new JArray { new JObject { ["type"] = "input_audio", ["input_audio"] = new JObject { ["data"] = Convert.ToBase64String(wav), ["format"] = "wav" } } } }
                },
                ["temperature"] = 0.0
            };

            // Uso un ciclo sui modelli in ordine, come il client con riserva: il primo che risponde vince.
            foreach (var modello in _modelli)
            {
                corpo["model"] = modello;
                try
                {
                    using var richiesta = new HttpRequestMessage(HttpMethod.Post, _indirizzo) { Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json") };
                    richiesta.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _chiave);
                    using var risposta = await _http.SendAsync(richiesta, ct).ConfigureAwait(false);
                    if ((int)risposta.StatusCode is 400 or 401 or 403) return null; // chiave o audio rifiutati: un altro modello non cambia nulla
                    if (!risposta.IsSuccessStatusCode) continue;
                    var testo = (string?)JObject.Parse(await risposta.Content.ReadAsStringAsync().ConfigureAwait(false)).SelectToken("choices[0].message.content");
                    if (testo is null) continue;
                    UltimoModello = modello;
                    testo = testo.Trim();
                    // Nessuna parola riconosciuta (silenzio, microfono spento): lo tratto come trascrizione non riuscita.
                    if (testo.Length == 0) return null;
                    return testo.Length > MaxCaratteri ? testo.Substring(0, MaxCaratteri) : testo;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception) { /* rete o risposta strana: provo il modello successivo */ }
            }
            return null;
        }
    }
}
