// RegistroAuditTests.cs
// In questo file verifico il registro di controllo: una riga per ogni valutazione, con le versioni usate,
// e nessun dato personale (né la risposta dello studente, né nome, contatti o CV).

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json.Linq;

namespace Valutazione.Tests;

public class RegistroAuditTests
{
    private static VoceAudit Voce(string turno) => new VoceAudit
    {
        SessioneId = "s-123", TurnoId = turno, VersioneRubrica = "0.1.1", VersionePrompt = "0.1.0", Modello = "gemini-3.5-flash-lite",
        Stato = "Valutato",
        Punteggi = { new PunteggioCriterio { Criterio = "pertinenza", Punteggio = 3, Evidenza = "ho diviso i dati", Motivazione = "chiara" } },
        EsitoControlli = { "ok" },
        TimestampUtc = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void DueVoci_DueRigheJsonValide()
    {
        var sw = new StringWriter();
        var registro = new RegistroAudit(sw);
        registro.Scrivi(Voce("t1"));
        registro.Scrivi(Voce("t2"));

        var righe = sw.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, righe.Length);
        var prima = JObject.Parse(righe[0]);
        Assert.Equal("t1", (string?)prima["turno_id"]);
        Assert.Equal("0.1.1", (string?)prima["versione_rubrica"]);
        Assert.Equal("gemini-3.5-flash-lite", (string?)prima["modello"]);
        Assert.Equal(3, (int?)prima["punteggi"]![0]!["punteggio"]);
    }

    [Fact]
    public void NessunDatoPersonaleOTestoDellaRisposta()
    {
        var sw = new StringWriter();
        new RegistroAudit(sw).Scrivi(Voce("t1"));
        var chiavi = JObject.Parse(sw.ToString()).Descendants().OfType<JProperty>().Select(p => p.Name).ToList();

        Assert.DoesNotContain(chiavi, k => k is "risposta" or "nome" or "email" or "telefono" or "cv");
    }

    // La sessione scrive una riga per turno più una per il report, e toglie nome e contatti dalle prove.
    [Fact]
    public async Task Sessione_RegistroSenzaNomeEContattiConRigaReport()
    {
        var config = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config"));
        var risposta = "Mi chiamo Luca e per i dati scrivetemi a luca@esempio.invalid, uso Python per pulire i dataset ogni giorno.";
        var turni = Enumerable.Range(1, 3).Select(i => new Turno { Id = $"t{i}", TipoDomanda = "tecnica", Domanda = "Come lavori con i dati?", Risposta = risposta })
            .Append(new Turno { Id = "t4", TipoDomanda = "tecnica", Domanda = "Altro?", Risposta = "no" }).ToList();
        var valutazione = "{\"criteri\":[{\"criterio\":\"pertinenza\",\"punteggio\":2,\"evidenza\":\"Mi chiamo Luca e per i dati scrivetemi a luca@esempio.invalid\",\"motivazione\":\"m\"}]}";
        var finto = new FakeModelClient(valutazione, valutazione, valutazione, "{}", "{}");
        var sw = new StringWriter();
        var sessione = new SessioneValutazione(finto, config, "p", "p", new RegistroAudit(sw));

        await sessione.ConcludiAsync(new Profilo { Nome = "Luca", CorsoId = "genai_specialist", Famiglia = "dati_ai" }, turni);

        var righe = sw.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(5, righe.Length);
        Assert.Equal("report", (string?)JObject.Parse(righe[4])["turno_id"]);
        Assert.Equal("nessuno", (string?)JObject.Parse(righe[3])["modello"]); // t4 troppo breve: nessuna chiamata
        Assert.DoesNotContain("Luca", sw.ToString());
        Assert.DoesNotContain("@", sw.ToString());
    }
}
