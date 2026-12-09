// GeminiModelClient.cs
// In questo file collego il simulatore a Gemini, il modello AI che valuta le risposte e scrive il report.
// Uso l'indirizzo "compatibile OpenAI" di Gemini perché ha un formato semplice e diffuso: se un giorno
// cambiamo fornitore, cambia solo questo file. La chiave arriva da fuori (variabile d'ambiente) e non la scrivo mai nei log.

using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione.Modello
{
    public class GeminiModelClient : IModelClient
    {
        public const string IndirizzoPredefinito = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";

        private readonly HttpClient _http;
        private readonly string _chiave;
        private readonly string _indirizzo;
        private readonly TimeSpan _timeout;

        public string NomeModello { get; }

        // Ricevo l'HttpClient da fuori: così ne uso uno solo per tutto il programma e nei test posso passarne uno finto.
        public GeminiModelClient(HttpClient http, string modello, string chiave, int timeoutSecondi = 60, string? indirizzo = null)
            : this(http, modello, chiave, TimeSpan.FromSeconds(timeoutSecondi), indirizzo) { }

        // Questa versione accetta un TimeSpan: mi serve nei test per provare un tempo scaduto di pochi millisecondi.
        public GeminiModelClient(HttpClient http, string modello, string chiave, TimeSpan timeout, string? indirizzo = null)
        {
            if (string.IsNullOrWhiteSpace(chiave)) throw new ArgumentException("Chiave API mancante.", nameof(chiave));
            _http = http;
            NomeModello = modello;
            _chiave = chiave.Trim();
            _indirizzo = indirizzo ?? IndirizzoPredefinito;
            _timeout = timeout;
        }

        public async Task<string> InviaAsync(RichiestaModello richiesta, CancellationToken ct = default)
        {
            // Chiedo "json_object" perché valutatore e report si aspettano JSON; la temperatura bassa rende i giudizi più stabili.
            var corpo = new JObject
            {
                ["model"] = NomeModello,
                ["messages"] = new JArray
                {
                    new JObject { ["role"] = "system", ["content"] = richiesta.Sistema },
                    new JObject { ["role"] = "user", ["content"] = richiesta.Messaggio }
                },
                ["max_tokens"] = richiesta.MaxToken,
                ["temperature"] = 0.2,
                ["response_format"] = new JObject { ["type"] = "json_object" }
            };

            using var messaggio = new HttpRequestMessage(HttpMethod.Post, _indirizzo)
            {
                Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json")
            };
            try
            {
                messaggio.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _chiave);
            }
            catch (Exception)
            {
                // Non allego l'errore originale: su alcune piattaforme il suo messaggio contiene il valore della chiave.
                throw new ModelloNonDisponibileException(NomeModello, 401, "chiave in un formato non valido");
            }

            // Uso un timeout mio, collegato a quello di chi chiama: se scade il mio è "modello non disponibile",
            // se invece annulla chi chiama (es. lo studente chiude la schermata) lascio passare l'annullamento.
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(_timeout);

            HttpResponseMessage risposta;
            try
            {
                risposta = await _http.SendAsync(messaggio, limite.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new ModelloNonDisponibileException(NomeModello, 0, "tempo scaduto");
            }
            catch (HttpRequestException e)
            {
                throw new ModelloNonDisponibileException(NomeModello, 0, "errore di rete", e);
            }

            using (risposta)
            {
                var testo = await risposta.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!risposta.IsSuccessStatusCode)
                    throw new ModelloNonDisponibileException(NomeModello, (int)risposta.StatusCode, Motivo((int)risposta.StatusCode));

                // Leggo solo choices[0].message.content; se la forma è diversa lo tratto come modello non disponibile.
                try
                {
                    var json = JObject.Parse(testo);
                    // Se il modello si è fermato per limite di lunghezza il JSON è a metà: non lo uso
                    // (un JSON tagliato potrebbe far leggere al programma un testo sbagliato). Chi chiama riproverà.
                    if ((string?)json.SelectToken("choices[0].finish_reason") == "length")
                        throw new System.IO.InvalidDataException("Risposta del modello troncata per lunghezza.");
                    var contenuto = json.SelectToken("choices[0].message.content");
                    if (contenuto?.Type == JTokenType.String) return (string)contenuto!;
                }
                catch (JsonException) { }
                throw new ModelloNonDisponibileException(NomeModello, (int)risposta.StatusCode, "risposta in un formato inatteso");
            }
        }

        // Traduco i codici più comuni in parole semplici per il registro e per chi sviluppa.
        private static string Motivo(int codice) => codice switch
        {
            400 => "richiesta non accettata",
            401 or 403 => "chiave non valida o senza permessi",
            404 => "modello inesistente",
            429 => "quota o limite di richieste raggiunto",
            _ when codice >= 500 => "servizio temporaneamente non disponibile",
            _ => "errore del servizio"
        };
    }
}
