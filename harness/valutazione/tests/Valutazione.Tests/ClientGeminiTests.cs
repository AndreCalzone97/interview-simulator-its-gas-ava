// ClientGeminiTests.cs
// In questo file verifico il collegamento a Gemini senza chiamare internet: uso un finto "gestore HTTP"
// che registra la richiesta e restituisce risposte preparate. Controllo formato, errori, modelli di riserva
// e che la chiave non finisca mai nei messaggi di errore.

using System.Net;
using System.Net.Http;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;

namespace Valutazione.Tests;

public class ClientGeminiTests
{
    private const string ChiaveFinta = "chiave-finta-di-test";

    // Un gestore HTTP finto: per ogni chiamata usa la funzione data e salva le richieste viste.
    private class GestoreFinto : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string, HttpResponseMessage> _risposta;
        public List<(HttpRequestMessage Richiesta, string Corpo)> Viste { get; } = new();
        public GestoreFinto(Func<HttpRequestMessage, string, HttpResponseMessage> risposta) => _risposta = risposta;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var corpo = r.Content == null ? "" : await r.Content.ReadAsStringAsync(ct);
            Viste.Add((r, corpo));
            return _risposta(r, corpo);
        }
    }

    private static HttpResponseMessage Ok(string contenuto) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(new JObject { ["choices"] = new JArray { new JObject { ["message"] = new JObject { ["content"] = contenuto } } } }.ToString())
    };

    private static HttpResponseMessage Errore(HttpStatusCode codice) => new(codice) { Content = new StringContent("{\"error\":\"x\"}") };

    private static RichiestaModello Richiesta() => new() { Sistema = "sistema", Messaggio = "messaggio", MaxToken = 300 };

    [Fact]
    public async Task Gemini_InviaFormatoCorrettoELeggeIlContenuto()
    {
        var gestore = new GestoreFinto((_, _) => Ok("{\"ok\":true}"));
        var client = new GeminiModelClient(new HttpClient(gestore), "gemini-prova", ChiaveFinta);

        var testo = await client.InviaAsync(Richiesta());

        Assert.Equal("{\"ok\":true}", testo);
        var (r, corpo) = Assert.Single(gestore.Viste);
        Assert.Equal(GeminiModelClient.IndirizzoPredefinito, r.RequestUri!.ToString());
        Assert.Equal("Bearer", r.Headers.Authorization!.Scheme);
        var json = JObject.Parse(corpo);
        Assert.Equal("gemini-prova", (string?)json["model"]);
        Assert.Equal("json_object", (string?)json["response_format"]!["type"]);
        Assert.Equal(300, (int?)json["max_tokens"]);
        Assert.Equal("system", (string?)json["messages"]![0]!["role"]);
        Assert.Equal("messaggio", (string?)json["messages"]![1]!["content"]);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 429)]
    [InlineData(HttpStatusCode.NotFound, 404)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 503)]
    [InlineData(HttpStatusCode.Unauthorized, 401)]
    public async Task Gemini_ErroreHttp_ModelloNonDisponibileSenzaChiaveNelMessaggio(HttpStatusCode codice, int atteso)
    {
        var client = new GeminiModelClient(new HttpClient(new GestoreFinto((_, _) => Errore(codice))), "m", ChiaveFinta);
        var e = await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.Equal(atteso, e.CodiceHttp);
        Assert.DoesNotContain(ChiaveFinta, e.ToString());
    }

    [Theory]
    [InlineData("non è json")]
    [InlineData("{\"choices\":[]}")]
    [InlineData("{\"choices\":[{\"message\":{\"content\":{\"a\":1}}}]}")]
    public async Task Gemini_RispostaStrana_ModelloNonDisponibile(string corpo)
    {
        var client = new GeminiModelClient(new HttpClient(new GestoreFinto((_, _) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(corpo) })), "m", ChiaveFinta);
        await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
    }

    [Fact]
    public async Task Gemini_ErroreDiRete_ModelloNonDisponibile()
    {
        var client = new GeminiModelClient(new HttpClient(new GestoreFinto((_, _) => throw new HttpRequestException("giù"))), "m", ChiaveFinta);
        var e = await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.Equal(0, e.CodiceHttp);
    }

    [Fact]
    public async Task Gemini_AnnullamentoDiChiChiama_NonDiventaModelloNonDisponibile()
    {
        var client = new GeminiModelClient(new HttpClient(new GestoreFinto((_, _) => Ok("x"))), "m", ChiaveFinta);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.InviaAsync(Richiesta(), cts.Token));
    }

    [Fact]
    public async Task Gemini_TempoScaduto_ModelloNonDisponibileCodiceZero()
    {
        var gestore = new GestoreLento();
        var client = new GeminiModelClient(new HttpClient(gestore), "m", ChiaveFinta, TimeSpan.FromMilliseconds(50));
        var e = await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.Equal(0, e.CodiceHttp);
        Assert.Contains("tempo scaduto", e.Message);
    }

    // Un gestore che non risponde mai: aspetta finché la richiesta viene annullata.
    private class GestoreLento : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task Gemini_ChiaveConACapo_FunzionaComunque()
    {
        var gestore = new GestoreFinto((_, _) => Ok("{}"));
        await new GeminiModelClient(new HttpClient(gestore), "m", ChiaveFinta + "\n").InviaAsync(Richiesta());
        Assert.Equal(ChiaveFinta, gestore.Viste[0].Richiesta.Headers.Authorization!.Parameter);
    }

    // --- Valutatore e report con modello non disponibile: niente secondo tentativo ---

    [Fact]
    public async Task Valutatore_QuotaFinita_UnaSolaChiamataPerModello()
    {
        var gestore = new GestoreFinto((_, _) => Errore(HttpStatusCode.TooManyRequests));
        var http = new HttpClient(gestore);
        var client = new ClientConRiserva(new[] { new GeminiModelClient(http, "a", ChiaveFinta), new GeminiModelClient(http, "b", ChiaveFinta) });
        var config = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config"));
        var turno = new Turno { Id = "t1", TipoDomanda = "tecnica", Domanda = "d", Risposta = "Nel progetto ho diviso i dati in addestramento e test con cura." };

        var esito = await new Valutatore(client, config, "p").ValutaAsync(turno, "dati_ai");

        Assert.Equal(StatoValutazione.NonValutato, esito.Stato);
        Assert.Equal(2, gestore.Viste.Count);
        Assert.Contains("429", esito.Motivo);
    }

    [Fact]
    public async Task Riserva_Errore400_NonProvaGliAltri()
    {
        var gestore = new GestoreFinto((_, _) => Errore(HttpStatusCode.BadRequest));
        var http = new HttpClient(gestore);
        var client = new ClientConRiserva(new[] { new GeminiModelClient(http, "a", ChiaveFinta), new GeminiModelClient(http, "b", ChiaveFinta) });
        await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.Single(gestore.Viste);
    }

    // --- Riserva ---

    [Fact]
    public async Task Riserva_PrimoInQuota_UsaIlSecondoEAggiornaIlNome()
    {
        var gestore = new GestoreFinto((_, corpo) =>
            JObject.Parse(corpo)["model"]!.ToString() == "primo" ? Errore(HttpStatusCode.TooManyRequests) : Ok("{}"));
        var http = new HttpClient(gestore);
        var client = new ClientConRiserva(new[] { new GeminiModelClient(http, "primo", ChiaveFinta), new GeminiModelClient(http, "secondo", ChiaveFinta) });

        Assert.Equal("{}", await client.InviaAsync(Richiesta()));
        Assert.Equal("secondo", client.NomeModello);
        Assert.Equal(2, gestore.Viste.Count);
    }

    [Fact]
    public async Task Riserva_ChiaveSbagliata_NonProvaGliAltri()
    {
        var gestore = new GestoreFinto((_, _) => Errore(HttpStatusCode.Unauthorized));
        var http = new HttpClient(gestore);
        var client = new ClientConRiserva(new[] { new GeminiModelClient(http, "a", ChiaveFinta), new GeminiModelClient(http, "b", ChiaveFinta) });

        var e = await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.True(e.NonRecuperabile);
        Assert.Single(gestore.Viste);
    }

    [Fact]
    public async Task Riserva_TuttiGiu_UltimoErrore()
    {
        var http = new HttpClient(new GestoreFinto((_, _) => Errore(HttpStatusCode.ServiceUnavailable)));
        var client = new ClientConRiserva(new[] { new GeminiModelClient(http, "a", ChiaveFinta), new GeminiModelClient(http, "b", ChiaveFinta) });
        var e = await Assert.ThrowsAsync<ModelloNonDisponibileException>(() => client.InviaAsync(Richiesta()));
        Assert.Equal("b", e.Modello);
    }

    // --- Fabbrica ---

    private static ConfigModello Config() => new() { Provider = "gemini", Modelli = { "m1", "m2" }, TimeoutSecondi = 5 };

    [Fact]
    public void Fabbrica_SenzaChiave_ErroreChiaro()
    {
        var e = Assert.Throws<InvalidOperationException>(() => FabbricaClient.DaConfig(Config(), _ => null));
        Assert.Contains("GEMINI_API_KEY", e.Message);
    }

    [Fact]
    public void Fabbrica_ProviderSconosciuto_NonSupportato() =>
        Assert.Throws<NotSupportedException>(() => FabbricaClient.DaConfig(new ConfigModello { Provider = "altro", Modelli = { "x" } }, _ => ChiaveFinta));

    [Fact]
    public async Task Fabbrica_ConChiave_UsaIModelliInOrdine()
    {
        var gestore = new GestoreFinto((_, _) => Ok("{}"));
        var client = FabbricaClient.DaConfig(Config(), n => n == "GEMINI_API_KEY" ? ChiaveFinta : null, new HttpClient(gestore));
        await client.InviaAsync(Richiesta());
        Assert.Equal("m1", client.NomeModello);
        Assert.Equal("m1", (string?)JObject.Parse(gestore.Viste[0].Corpo)["model"]);
    }

    [Fact]
    public void Fabbrica_ConfigVera_UsaGemini()
    {
        var config = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config"));
        var client = FabbricaClient.DaConfig(config.Modello, _ => ChiaveFinta);
        Assert.Equal(config.Modello.Modelli[0], client.NomeModello);
    }
}
