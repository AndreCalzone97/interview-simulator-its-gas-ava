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
        var pcm = new byte[4800];
        var g = new Gestore((_, _) => Json(new JObject { ["candidates"] = new JArray { new JObject { ["content"] = new JObject { ["parts"] = new JArray {
            new JObject { ["inlineData"] = new JObject { ["mimeType"] = "audio/L16;codec=pcm;rate=24000", ["data"] = Convert.ToBase64String(pcm) } } } } } } }.ToString()));
        var v = new VoceGemini(new HttpClient(g), "chiave", new[] { "tts1" });

        var wav = await v.LeggiAsync("Raccontami un progetto di machine learning.");

        Assert.NotNull(wav);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav!, 0, 4));
        Assert.Equal(44 + pcm.Length, wav!.Length);
        Assert.Equal(24000, BitConverter.ToInt32(wav, 24));
        var r = g.Viste.Single().R;
        Assert.EndsWith("/tts1:generateContent", r.RequestUri!.ToString());
        Assert.Equal("chiave", r.Headers.GetValues("x-goog-api-key").Single());
        Assert.Null(r.Headers.Authorization);
        Assert.Equal("AUDIO", (string?)JObject.Parse(g.Viste[0].Corpo)["generationConfig"]!["responseModalities"]![0]);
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
        Assert.Equal("Kore", c.Modello.Voce);
    }
}
