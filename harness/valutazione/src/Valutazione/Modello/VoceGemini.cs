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

        public VoceGemini(HttpClient http, string chiave, IEnumerable<string> modelli, string voce = "Charon", string? indirizzoBase = null)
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

            // Mando solo il testo della domanda. Prima aggiungevo un'indicazione di stile ("leggi con tono cordiale…"),
            // ma il modello a volte la leggeva ad alta voce: la lingua la riconosce da solo. Uso una voce maschile ("Charon", tono informativo) perché il recruiter disegnato è un uomo.
            var corpo = new JObject
            {
                ["contents"] = new JArray { new JObject { ["parts"] = new JArray { new JObject { ["text"] = testo.Trim() } } } },
                ["generationConfig"] = new JObject
                {
                    ["responseModalities"] = new JArray { "AUDIO" },
                    ["speechConfig"] = new JObject { ["voiceConfig"] = new JObject { ["prebuiltVoiceConfig"] = new JObject { ["voiceName"] = _voce } } }
                }
            };

            bool riprovato = false;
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
                    // Troppe richieste al minuto: aspetto un poco e riprovo una volta sola con lo stesso modello,
                    // così la domanda viene letta con la stessa voce invece di passare a quella del browser.
                    if ((int)risposta.StatusCode == 429 && !riprovato)
                    {
                        riprovato = true;
                        var attesa = risposta.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(3);
                        await Task.Delay(attesa > AttesaMassima ? AttesaMassima : attesa, ct).ConfigureAwait(false);
                        using var secondo = new HttpRequestMessage(HttpMethod.Post, _base + modello + ":generateContent")
                        { Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json") };
                        secondo.Headers.Add("x-goog-api-key", _chiave);
                        using var r2 = await _http.SendAsync(secondo, ct).ConfigureAwait(false);
                        if (r2.IsSuccessStatusCode && await DaRisposta(r2).ConfigureAwait(false) is byte[] wav2) return wav2;
                        continue;
                    }
                    if (!risposta.IsSuccessStatusCode) continue;
                    if (await DaRisposta(risposta).ConfigureAwait(false) is byte[] wav) return wav;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception) { /* provo il modello successivo */ }
            }
            return null;
        }

        public static readonly TimeSpan AttesaMassima = TimeSpan.FromSeconds(6);

        // Dalla risposta di Gemini prendo l'audio PCM, lo pulisco e lo avvolgo in WAV; null se manca o è solo silenzio.
        private static async Task<byte[]?> DaRisposta(HttpResponseMessage risposta)
        {
            var dati = JObject.Parse(await risposta.Content.ReadAsStringAsync().ConfigureAwait(false)).SelectToken("candidates[0].content.parts[0].inlineData");
            var base64 = (string?)dati?["data"];
            if (string.IsNullOrEmpty(base64)) return null;
            var frequenza = FrequenzaDa((string?)dati!["mimeType"]);
            var pulito = PulisciPcm(Convert.FromBase64String(base64!), frequenza);
            return pulito.Length == 0 ? null : ComeWav(pulito, frequenza);
        }

        // Il tipo è del tipo "audio/L16;codec=pcm;rate=24000": leggo la frequenza, di base 24000 Hz.
        public static int FrequenzaDa(string? mime)
        {
            var m = Regex.Match(mime ?? "", @"rate=(\d+)");
            return m.Success && int.TryParse(m.Groups[1].Value, out var r) && r is > 4000 and < 200000 ? r : 24000;
        }

        /// <summary>
        /// Pulisce l'audio prima di mandarlo alla pagina: toglie il silenzio finale e un eventuale breve rumore
        /// che arriva dopo una pausa (il "fruscio" sentito alla fine delle domande), poi sfuma inizio e fine
        /// per evitare il "clic" quando l'audio parte o si ferma.
        /// </summary>
        public static byte[] PulisciPcm(byte[] pcm, int frequenza)
        {
            // Lavoro su campioni a 16 bit: se il numero di byte è dispari, l'ultimo byte è un avanzo e lo scarto.
            int n = pcm.Length / 2;
            if (n == 0) return Array.Empty<byte>();
            var c = new short[n];
            Buffer.BlockCopy(pcm, 0, c, 0, n * 2);

            // Misuro il volume a finestre di 10 ms: un singolo campione è troppo "nervoso" per decidere cosa è voce.
            int finestra = Math.Max(1, frequenza / 100);
            int finestre = (n + finestra - 1) / finestra;
            // Per ogni finestra misuro anche quante volte l'onda passa per lo zero: la voce (vocali) ci passa poche volte,
            // un fruscio o una scarica moltissime. È il modo più semplice per distinguere "voce" da "rumore" senza librerie.
            var volume = new double[finestre];
            var incroci = new double[finestre];
            for (int f = 0; f < finestre; f++)
            {
                double somma = 0; int zeri = 0, da = f * finestra, a = Math.Min(n, da + finestra);
                for (int i = da; i < a; i++)
                {
                    somma += (double)c[i] * c[i];
                    if (i > da && (c[i] >= 0) != (c[i - 1] >= 0)) zeri++;
                }
                volume[f] = Math.Sqrt(somma / (a - da));
                incroci[f] = (double)zeri / Math.Max(1, a - da - 1);
            }
            // La soglia dipende anche dal volume tipico della voce: un fruscio può superare la soglia fissa,
            // ma resta molto più debole della voce. Uso il 15% del volume mediano delle finestre "sonore".
            var sonore = volume.Where(v => v > SogliaVoce).OrderBy(v => v).ToList();
            double soglia = sonore.Count == 0 ? SogliaVoce : Math.Max(SogliaVoce, 0.15 * sonore[sonore.Count / 2]);
            var forte = volume.Select((v, f) => v > soglia && incroci[f] < IncrociRumore).ToArray();

            // Scorro le finestre dalla fine: tolgo il silenzio finale e, se trovo un pezzo breve (meno di 0,6 s)
            // separato dal resto da una pausa di almeno 0,25 s, lo considero rumore e tolgo anche quello.
            int fine = finestre;
            for (int giro = 0; giro < 3; giro++)
            {
                while (fine > 0 && !forte[fine - 1]) fine--;
                int inizioPezzo = fine;
                while (inizioPezzo > 0 && forte[inizioPezzo - 1]) inizioPezzo--;
                int pausa = 0;
                while (inizioPezzo - pausa > 0 && !forte[inizioPezzo - pausa - 1]) pausa++;
                bool pezzoBreve = fine - inizioPezzo < 60, pausaLunga = pausa >= 25, restaVoce = inizioPezzo - pausa > 0;
                if (pezzoBreve && pausaLunga && restaVoce) fine = inizioPezzo; else break;
            }
            if (fine == 0) return Array.Empty<byte>();

            // Lascio 150 ms di coda dopo l'ultima voce: senza, l'ultima sillaba suona tagliata.
            int campioni = Math.Min(n, fine * finestra + frequenza * 15 / 100);
            int sfumaInizio = Math.Min(campioni, frequenza / 100), sfumaFine = Math.Min(campioni, frequenza * 6 / 100);
            for (int i = 0; i < sfumaInizio; i++) c[i] = (short)(c[i] * i / sfumaInizio);
            for (int i = 0; i < sfumaFine; i++) { int k = campioni - 1 - i; c[k] = (short)(c[k] * i / sfumaFine); }

            // Aggiungo 120 ms di silenzio vero in coda: alcuni browser fanno un piccolo "clic" se l'audio finisce di colpo.
            int coda = frequenza * 12 / 100;
            var esito = new byte[(campioni + coda) * 2];
            Buffer.BlockCopy(c, 0, esito, 0, campioni * 2);
            return esito;
        }

        // Oltre questa frequenza di passaggi per lo zero (sul totale dei campioni) una finestra è rumore e non voce.
        private const double IncrociRumore = 0.3;

        // Sotto questo volume medio (su 32767) una finestra la considero silenzio: circa -44 dB, sopra il fruscio di fondo.
        private const double SogliaVoce = 200;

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
