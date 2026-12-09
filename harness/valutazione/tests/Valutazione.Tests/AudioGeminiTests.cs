// AudioGeminiTests.cs
// In questo file verifico trascrizione e voce di Gemini senza internet: un gestore HTTP finto controlla cosa invio
// (audio, termini tecnici, chiave nell'intestazione giusta) e restituisce risposte preparate.

using System.Net;
using System.Net.Http;
using System.Text;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;

namespace Valutazione.Tests;

public class AudioGeminiTests
{
    private class Gestore : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string, HttpResponseMessage> _f;
        public List<(HttpRequestMessage R, string Corpo)> Viste { get; } = new();
        public Gestore(Func<HttpRequestMessage, string, HttpResponseMessage> f) => _f = f;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var c = r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct);
            Viste.Add((r, c));
            return _f(r, c);
        }
    }

    private static HttpResponseMessage Json(string s, HttpStatusCode c = HttpStatusCode.OK) => new(c) { Content = new StringContent(s) };
    private static byte[] Wav() => VoceGemini.ComeWav(new byte[3200], 16000);

    [Fact]
    public async Task Trascrittore_InviaAudioETerminiELeggeIlTesto()
    {
        var g = new Gestore((_, _) => Json("{\"choices\":[{\"message\":{\"content\":\" Ho fatto il deploy sul cloud. \"}}]}"));
        var t = new TrascrittoreGemini(new HttpClient(g), "k", new[] { "m1" });

        var testo = await t.TrascriviAsync(Wav(), new[] { "Docker", "RAG" });

        Assert.Equal("Ho fatto il deploy sul cloud.", testo);
        var corpo = JObject.Parse(g.Viste.Single().Corpo);
        Assert.Equal("input_audio", (string?)corpo["messages"]![1]!["content"]![0]!["type"]);
        Assert.Equal("wav", (string?)corpo["messages"]![1]!["content"]![0]!["input_audio"]!["format"]);
        Assert.Contains("Docker", (string?)corpo["messages"]![0]!["content"]);
        Assert.Equal("Bearer", g.Viste[0].R.Headers.Authorization!.Scheme);
    }

    [Fact]
    public async Task Trascrittore_PrimoModelloGiu_UsaIlSecondo()
    {
        var g = new Gestore((_, c) => JObject.Parse(c)["model"]!.ToString() == "m1" ? Json("{}", HttpStatusCode.TooManyRequests) : Json("{\"choices\":[{\"message\":{\"content\":\"ok\"}}]}"));
        var t = new TrascrittoreGemini(new HttpClient(g), "k", new[] { "m1", "m2" });
        Assert.Equal("ok", await t.TrascriviAsync(Wav()));
        Assert.Equal("m2", t.UltimoModello);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Trascrittore_AudioNonValido_NullSenzaChiamate(int caso)
    {
        var g = new Gestore((_, _) => Json("{}"));
        var dati = caso == 0 ? Encoding.ASCII.GetBytes(new string('x', 100)) : new byte[TrascrittoreGemini.MaxByteAudio + 1];
        Assert.Null(await new TrascrittoreGemini(new HttpClient(g), "k", new[] { "m" }).TrascriviAsync(dati));
        Assert.Empty(g.Viste);
    }

    [Fact]
    public async Task Trascrittore_ChiaveRifiutata_NonProvaAltri()
    {
        var g = new Gestore((_, _) => Json("{}", HttpStatusCode.Unauthorized));
        Assert.Null(await new TrascrittoreGemini(new HttpClient(g), "k", new[] { "m1", "m2" }).TrascriviAsync(Wav()));
        Assert.Single(g.Viste);
    }

    [Fact]
    public async Task Voce_ChiaveNellIntestazioneNativaERispostaInWav()
    {
        var pcm = Pcm((Tono, 300));
        var g = new Gestore((_, _) => Json(new JObject { ["candidates"] = new JArray { new JObject { ["content"] = new JObject { ["parts"] = new JArray {
            new JObject { ["inlineData"] = new JObject { ["mimeType"] = "audio/L16;codec=pcm;rate=24000", ["data"] = Convert.ToBase64String(pcm) } } } } } } }.ToString()));
        var v = new VoceGemini(new HttpClient(g), "chiave", new[] { "tts1" });

        var wav = await v.LeggiAsync("Raccontami un progetto di machine learning.");

        Assert.NotNull(wav);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav!, 0, 4));
        Assert.InRange(wav!.Length, 44 + 2 * 24000 * 300 / 1000, 44 + pcm.Length + 2 * 24000 * 12 / 100);
        Assert.Equal(24000, BitConverter.ToInt32(wav, 24));
        var r = g.Viste.Single().R;
        Assert.EndsWith("/tts1:generateContent", r.RequestUri!.ToString());
        Assert.Equal("chiave", r.Headers.GetValues("x-goog-api-key").Single());
        Assert.Null(r.Headers.Authorization);
        Assert.Equal("AUDIO", (string?)JObject.Parse(g.Viste[0].Corpo)["generationConfig"]!["responseModalities"]![0]);
        // Alla voce arriva solo la domanda: un'istruzione di stile verrebbe letta ad alta voce.
        Assert.Equal("Raccontami un progetto di machine learning.", (string?)JObject.Parse(g.Viste[0].Corpo).SelectToken("contents[0].parts[0].text"));
    }

    // --- Pulizia dell'audio ---
    // Costruisco audio finto a 24 kHz: "voce" = onda forte, "rumore" = onda debole ma sopra la soglia, silenzio = zeri.
    private const int F = 24000;
    private const short Tono = 8000, Rumore = 1500, Silenzio = 0;

    private static byte[] Pcm(params (short Ampiezza, int Ms)[] pezzi)
    {
        var campioni = new List<short>();
        foreach (var (amp, ms) in pezzi)
            for (int i = 0; i < F * ms / 1000; i++) campioni.Add((short)(amp * Math.Sin(i * 2 * Math.PI * 220 / F)));
        var b = new byte[campioni.Count * 2];
        Buffer.BlockCopy(campioni.ToArray(), 0, b, 0, b.Length);
        return b;
    }
    private static short[] Campioni(byte[] b) { var c = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, c, 0, b.Length); return c; }
    private static double Ms(byte[] b) => b.Length / 2 * 1000.0 / F;

    [Fact]
    public void Pulisci_RumoreBreveDopoUnaPausa_Tolto()
    {
        var pulito = VoceGemini.PulisciPcm(Pcm((Tono, 1000), (Silenzio, 400), (Rumore, 120), (Silenzio, 300)), F);
        Assert.InRange(Ms(pulito), 1000, 1320); // la voce più 150 ms di coda e 120 ms di silenzio, senza il rumore
    }

    [Fact]
    public void Pulisci_UltimaParolaDopoUnaPausaBreve_Tenuta()
    {
        // Una pausa normale tra due parole (150 ms) non deve far tagliare l'ultima parola.
        var pulito = VoceGemini.PulisciPcm(Pcm((Tono, 800), (Silenzio, 150), (Tono, 200), (Silenzio, 500)), F);
        Assert.InRange(Ms(pulito), 1150, 1470);
    }

    [Fact]
    public void Pulisci_UltimaFraseLunga_Tenuta()
    {
        var pulito = VoceGemini.PulisciPcm(Pcm((Tono, 800), (Silenzio, 400), (Tono, 700)), F);
        Assert.InRange(Ms(pulito), 1850, 2020);
    }

    [Fact]
    public void Pulisci_FruscioLungoAttaccatoAllaVoce_Tolto()
    {
        // Un fruscio debole ma sopra la soglia fissa, lungo quasi un secondo e senza pausa: lo riconosco perché è
        // molto più debole della voce (sotto il 15% del volume tipico).
        var pulito = VoceGemini.PulisciPcm(Pcm((Tono, 1000), (700, 900)), F);
        Assert.InRange(Ms(pulito), 1000, 1320);
    }

    [Fact]
    public void Pulisci_ScaricaForteDopoLaVoce_Tolta()
    {
        // Rumore "bianco" forte quanto la voce, attaccato alla fine: lo riconosco perché cambia segno di continuo.
        var rnd = new Random(1);
        var voce = Pcm((Tono, 1000));
        var rumore = new short[F / 2];
        for (int i = 0; i < rumore.Length; i++) rumore[i] = (short)rnd.Next(-7000, 7000);
        var b = new byte[rumore.Length * 2]; Buffer.BlockCopy(rumore, 0, b, 0, b.Length);
        var pulito = VoceGemini.PulisciPcm(voce.Concat(b).ToArray(), F);
        Assert.InRange(Ms(pulito), 1000, 1320);
    }

    [Fact]
    public async Task Voce_TroppeRichieste_AspettaERiprovaLoStessoModello()
    {
        int n = 0;
        var pcm = Pcm((Tono, 300));
        var g = new Gestore((_, _) => ++n == 1
            ? new HttpResponseMessage((System.Net.HttpStatusCode)429) { Headers = { RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(10)) } }
            : Json(new JObject { ["candidates"] = new JArray { new JObject { ["content"] = new JObject { ["parts"] = new JArray {
                new JObject { ["inlineData"] = new JObject { ["mimeType"] = "audio/L16;rate=24000", ["data"] = Convert.ToBase64String(pcm) } } } } } } }.ToString()));
        var wav = await new VoceGemini(new HttpClient(g), "k", new[] { "tts1", "tts2" }).LeggiAsync("Domanda?");
        Assert.NotNull(wav);
        Assert.All(g.Viste, v => Assert.EndsWith("/tts1:generateContent", v.R.RequestUri!.ToString()));
    }

    [Fact]
    public void Voce_DiBaseMaschile_Charon()
    {
        var g = new Gestore((_, _) => Json("{\"candidates\":[]}"));
        _ = new VoceGemini(new HttpClient(g), "k", new[] { "a" }).LeggiAsync("Ciao?").Result;
        Assert.Equal("Charon", (string?)JObject.Parse(g.Viste[0].Corpo).SelectToken("generationConfig.speechConfig.voiceConfig.prebuiltVoiceConfig.voiceName"));
    }

    [Fact]
    public void Pulisci_SfumaInizioEFine_NienteClic()
    {
        var c = Campioni(VoceGemini.PulisciPcm(Pcm((Tono, 500)), F));
        Assert.Equal(0, c[0]);
        Assert.Equal(0, c[^1]);
        Assert.Contains(c, x => Math.Abs((int)x) > 7000); // in mezzo il volume resta quello originale
    }

    [Fact]
    public void Pulisci_SoloSilenzioOByteDispari_NonSiRompe()
    {
        Assert.Empty(VoceGemini.PulisciPcm(new byte[4800], F));
        Assert.Empty(VoceGemini.PulisciPcm(Array.Empty<byte>(), F));
        var dispari = Pcm((Tono, 300)).Concat(new byte[] { 7 }).ToArray();
        Assert.Equal(0, VoceGemini.PulisciPcm(dispari, F).Length % 2);
    }

    [Fact]
    public async Task Voce_ErroriOVuoto_Null()
    {
        var g = new Gestore((_, _) => Json("{\"candidates\":[]}"));
        var v = new VoceGemini(new HttpClient(g), "k", new[] { "a", "b" });
        Assert.Null(await v.LeggiAsync("ciao"));
        Assert.Equal(2, g.Viste.Count);
        Assert.Null(await v.LeggiAsync("  "));
    }

    [Theory]
    [InlineData("audio/L16;codec=pcm;rate=16000", 16000)]
    [InlineData("audio/L16", 24000)]
    [InlineData(null, 24000)]
    public void Voce_FrequenzaDalTipo(string? mime, int attesa) => Assert.Equal(attesa, VoceGemini.FrequenzaDa(mime));

    [Fact]
    public void Config_ModelliVoce()
    {
        var c = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config"));
        Assert.NotEmpty(c.Modello.ModelliVoce);
        Assert.Equal("Charon", c.Modello.Voce);
    }
}
