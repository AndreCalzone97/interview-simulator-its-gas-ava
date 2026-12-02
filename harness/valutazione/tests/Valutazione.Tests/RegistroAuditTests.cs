// RegistroAuditTests.cs
// In questo file verifico il registro di controllo: una riga per ogni valutazione, con le versioni usate,
// e nessun dato personale (né la risposta dello studente, né nome, contatti o CV).

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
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
}
