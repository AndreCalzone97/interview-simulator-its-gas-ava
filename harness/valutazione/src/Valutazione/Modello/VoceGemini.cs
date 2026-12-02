// VoceGemini.cs
// In questo file faccio leggere le domande del recruiter da una voce di Gemini, più naturale di quella del browser
// e capace di pronunciare all'inglese i termini tecnici dentro una frase italiana.
// La voce di Gemini usa l'indirizzo "nativo" (non quello compatibile OpenAI): restituisce audio PCM grezzo, che io
// avvolgo in un file WAV così ogni browser lo riproduce. Se qualcosa va storto restituisco null e la pagina usa la voce del browser.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione.Modello
{
    public class VoceGemini
    {
        public const string IndirizzoBase = "https://generativelanguage.googleapis.com/v1beta/models/";
        public const int MaxCaratteri = 600;

        private readonly HttpClient _http;
        private readonly string _chiave;
        private readonly IReadOnlyList<string> _modelli;
        private readonly string _voce;
        private readonly string _base;

        public VoceGemini(HttpClient http, string chiave, IEnumerable<string> modelli, string voce = "Kore", string? indirizzoBase = null)
        {
            _http = http;
            _chiave = chiave.Trim();
            _modelli = modelli.ToList();
            _voce = voce;
            _base = indirizzoBase ?? IndirizzoBase;
        }

        /// <summary>Restituisce un file WAV con la frase letta, oppure null (la pagina userà la voce del browser).</summary>
        public async Task<byte[]?> LeggiAsync(string testo, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(testo)) return null;
            if (testo.Length > MaxCaratteri) testo = testo.Substring(0, MaxCaratteri);

            // Do alla voce un'indicazione di stile: italiano, tono calmo da recruiter, termini inglesi pronunciati all'inglese.
            var corpo = new JObject
            {
                ["contents"] = new JArray { new JObject { ["parts"] = new JArray { new JObject { ["text"] =
                    "Leggi in italiano, con tono cordiale e calmo da recruiter, pronunciando all'inglese le parole inglesi: " + testo } } } },
                ["generationConfig"] = new JObject
                {
                    ["responseModalities"] = new JArray { "AUDIO" },
                    ["speechConfig"] = new JObject { ["voiceConfig"] = new JObject { ["prebuiltVoiceConfig"] = new JObject { ["voiceName"] = _voce } } }
                }
            };

            foreach (var modello in _modelli)
            {
                try
                {
                    using var richiesta = new HttpRequestMessage(HttpMethod.Post, _base + modello + ":generateContent")
                    {
                        Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json")
                    };
                    // L'indirizzo nativo vuole la chiave in questa intestazione, non come "Bearer".
                    richiesta.Headers.Add("x-goog-api-key", _chiave);
                    using var risposta = await _http.SendAsync(richiesta, ct).ConfigureAwait(false);
                    if ((int)risposta.StatusCode is 401 or 403) return null;
                    if (!risposta.IsSuccessStatusCode) continue;
                    var dati = JObject.Parse(await risposta.Content.ReadAsStringAsync().ConfigureAwait(false)).SelectToken("candidates[0].content.parts[0].inlineData");
                    var base64 = (string?)dati?["data"];
                    if (string.IsNullOrEmpty(base64)) continue;
                    return ComeWav(Convert.FromBase64String(base64!), FrequenzaDa((string?)dati!["mimeType"]));
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception) { /* provo il modello successivo */ }
            }
            return null;
        }

        // Il tipo è del tipo "audio/L16;codec=pcm;rate=24000": leggo la frequenza, di base 24000 Hz.
        public static int FrequenzaDa(string? mime)
        {
            var m = Regex.Match(mime ?? "", @"rate=(\d+)");
            return m.Success && int.TryParse(m.Groups[1].Value, out var r) && r is > 4000 and < 200000 ? r : 24000;
        }

        /// <summary>Avvolge audio PCM a 16 bit mono nell'intestazione WAV standard (44 byte).</summary>
        public static byte[] ComeWav(byte[] pcm, int frequenza)
        {
            using var ms = new MemoryStream(44 + pcm.Length);
            using var w = new BinaryWriter(ms);
            // Scrivo i campi nell'ordine del formato RIFF/WAVE: è un formato fisso, non serve una libreria.
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + pcm.Length); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(frequenza); w.Write(frequenza * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm);
            w.Flush();
            return ms.ToArray();
        }
    }
}
