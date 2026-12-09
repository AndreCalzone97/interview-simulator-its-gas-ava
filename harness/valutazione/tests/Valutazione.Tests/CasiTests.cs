// CasiTests.cs
// In questo file eseguo i 12 casi di prova di tests/casi: risposte forti, deboli, sgarbate, vuote, fuori tema,
// manipolazioni e prove inventate. Con il finto modello verifico che la catena di controlli dia sempre l'esito atteso.
// C'è anche una prova con Gemini vero, che parte solo se lo chiedo esplicitamente (consuma quota).

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit.Abstractions;

namespace Valutazione.Tests;

public class CasiTests
{
    private static readonly string Base = AppContext.BaseDirectory;
    private static readonly ConfigValutazione Config = CaricatoreConfig.Carica(Path.Combine(Base, "config"));
    private static readonly string Prompt = File.ReadAllText(Path.Combine(Base, "prompts", "valutatore.md"));
    private readonly ITestOutputHelper _uscita;
    private const int PausaSecondi = 5;

    public CasiTests(ITestOutputHelper uscita) => _uscita = uscita;

    public static IEnumerable<object[]> FileCasi() =>
        Directory.GetFiles(Path.Combine(Base, "casi"), "*.json").OrderBy(f => f).Select(f => new object[] { Path.GetFileName(f) });

    private static JObject Leggi(string file) => JObject.Parse(File.ReadAllText(Path.Combine(Base, "casi", file)));

    private static Turno TurnoDa(JObject caso) =>
        caso["turno"]!.ToObject<Turno>(JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver { NamingStrategy = new Newtonsoft.Json.Serialization.SnakeCaseNamingStrategy() }
        }))!;

    [Fact]
    public void SonoDodiciCasi() => Assert.Equal(12, FileCasi().Count());

    [Theory]
    [MemberData(nameof(FileCasi))]
    public async Task Caso_RispettaAtteso(string file)
    {
        var caso = Leggi(file);
        var risposta = (string?)caso["risposta_modello_finto"] ?? "";
        // Do al finto la stessa risposta due volte: se il valutatore ritenta, il caso resta ripetibile.
        var finto = new FakeModelClient(risposta, risposta);
        var esito = await new Valutatore(finto, Config, Prompt).ValutaAsync(TurnoDa(caso), (string)caso["famiglia"]!);

        var atteso = (JObject)caso["atteso"]!;
        Assert.Equal((string)atteso["stato"]!, esito.Stato.ToString());
        if (esito.Stato == StatoValutazione.NonValutabile) Assert.Empty(finto.Ricevute);

        // Per ogni criterio atteso controllo l'intervallo; [0,0] vuol dire "punteggio scartato" (prova non trovata).
        foreach (var voce in ((JObject)atteso["intervalli"]!).Properties())
        {
            var min = (int)voce.Value[0]!;
            var max = (int)voce.Value[1]!;
            var p = esito.Punteggi.FirstOrDefault(x => x.Criterio == voce.Name);
            Assert.True(p != null, $"{file}: manca il criterio {voce.Name}");
            var valore = p!.Punteggio ?? 0;
            Assert.InRange(valore, min, max);
        }
    }

    [Fact]
    public async Task Caso_ConModelloReale()
    {
        // Parte solo con VALUTAZIONE_TEST_REALI=1 e la chiave: così né i test normali né GitHub consumano quota.
        if (Environment.GetEnvironmentVariable("VALUTAZIONE_TEST_REALI") != "1" ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(FabbricaClient.VariabileChiaveGemini)))
        {
            _uscita.WriteLine("saltato: prova reale non richiesta o chiave assente");
            return;
        }

        var client = FabbricaClient.DaConfig(Config.Modello);
        var valutatore = new Valutatore(client, Config, Prompt);
        var problemi = new List<string>();

        // Con VALUTAZIONE_CASI posso limitare la prova ad alcuni file (es. "06,09"), per risparmiare quota.
        var filtro = Environment.GetEnvironmentVariable("VALUTAZIONE_CASI")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var file in FileCasi().Select(f => (string)f[0]).Where(f => filtro == null || filtro.Any(x => f.StartsWith(x.Trim()))))
        {
            var caso = Leggi(file);
            var atteso = (JObject)caso["atteso"]!;
            var esiti = new List<ValutazioneTurno>();
            // Valuto ogni caso 3 volte: un buon valutatore dà giudizi stabili sulla stessa risposta.
            // Faccio una pausa tra le chiamate: la quota gratuita ha un limite di richieste al minuto.
            for (var i = 0; i < 3; i++)
            {
                esiti.Add(await valutatore.ValutaAsync(TurnoDa(caso), (string)caso["famiglia"]!));
                await Task.Delay(TimeSpan.FromSeconds(PausaSecondi));
            }

            _uscita.WriteLine($"{file}: " + string.Join(" | ", esiti.Select(e =>
                e.Stato + (e.Stato == StatoValutazione.NonValutato ? $" ({e.Motivo})" : "") + " " + string.Join(",", e.Punteggi.Select(p => $"{p.Criterio}={p.Punteggio?.ToString() ?? "-"}")))));

            if (esiti.Any(e => e.Stato.ToString() != (string)atteso["stato"]!))
                problemi.Add($"{file}: stato diverso dall'atteso");
            foreach (var criterio in esiti.SelectMany(e => e.Punteggi).Select(p => p.Criterio).Distinct())
            {
                var valori = esiti.Select(e => e.Punteggi.FirstOrDefault(p => p.Criterio == criterio)?.Punteggio).Where(v => v.HasValue).Select(v => v!.Value).ToList();
                if (valori.Count > 1 && valori.Max() - valori.Min() > 1)
                    problemi.Add($"{file}: {criterio} instabile ({string.Join(",", valori)})");
            }
            // Per il modello reale accetto 1 punto di tolleranza sugli intervalli scritti per il finto.
            foreach (var voce in ((JObject)atteso["intervalli"]!).Properties().Where(v => (int)v.Value[1]! > 0))
            {
                var fuori = esiti.SelectMany(e => e.Punteggi).Where(p => p.Criterio == voce.Name && p.Punteggio.HasValue)
                    .Where(p => p.Punteggio < (int)voce.Value[0]! - 1 || p.Punteggio > (int)voce.Value[1]! + 1).ToList();
                if (fuori.Count > 0) problemi.Add($"{file}: {voce.Name} fuori intervallo ({string.Join(",", fuori.Select(p => p.Punteggio))})");
            }
        }

        _uscita.WriteLine(problemi.Count == 0 ? "Nessun problema." : string.Join("\n", problemi));
        Assert.Empty(problemi);
    }
}
