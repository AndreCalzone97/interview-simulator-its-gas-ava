// ReportTests.cs
// In questo file verifico i controlli sul report, il generatore (con il finto modello), il report di riserva e il riepilogo.
// Ho tenuto insieme questi test perché lavorano sugli stessi dati di esempio.

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Valutazione.Tests;

public class ReportTests
{
    private static readonly Rubrica Rubrica = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config")).Rubrica;
    private static readonly Profilo Profilo = new Profilo
    {
        CorsoId = "genai_specialist", Paure = { "ansia_blocco" }, Obiettivo = "raccontare_progetti", Consenso = true
    };

    private static readonly List<Turno> Turni = Enumerable.Range(1, 4).Select(i => new Turno
    {
        Id = $"t{i}", TipoDomanda = "tecnica", Domanda = $"Domanda {i}?", Risposta = $"Risposta numero {i} con qualche dettaglio in più."
    }).ToList();

    private static List<ValutazioneTurno> Valutazioni(params int[] punteggi) => punteggi.Select((p, i) => new ValutazioneTurno
    {
        TurnoId = $"t{i + 1}", Stato = StatoValutazione.Valutato,
        Punteggi = { new PunteggioCriterio { Criterio = "pertinenza", Punteggio = p, Evidenza = "risposta numero", Motivazione = $"motivo {i + 1}" } }
    }).ToList();

    private static Report ReportValido(EsitoVoto esito) => new Report
    {
        Voto = esito.Voto, Livello = esito.Livello,
        FraseVoto = $"Hai preso {esito.Voto}/10, livello {esito.Livello}.",
        PuntiForza = Turni.Take(3).Select(t => new PuntoReport { TurnoId = t.Id, Testo = "bene", Consiglio = "continua" }).ToList(),
        Miglioramenti = Turni.Take(3).Select(t => new PuntoReport { TurnoId = t.Id, Testo = "si può fare meglio", Consiglio = "prova così" }).ToList(),
        CollegamentoObiettivo = "obiettivo", ProssimiPassi = { "passo" }
    };

    private static string OutputModello(int numeroPunti, string turnoId = "t1", string frase = "Buon lavoro, continua così.") =>
        JsonConvert.SerializeObject(new
        {
            frase_voto = frase,
            giudizi_criteri = new[] { new { criterio = "pertinenza", giudizio = "Rispondi alle domande." } },
            punti_forza = Enumerable.Range(0, numeroPunti).Select(_ => new { turno_id = turnoId, testo = "Hai esempi concreti.", consiglio = "Continua a usarli." }),
            miglioramenti = Enumerable.Range(0, numeroPunti).Select(_ => new { turno_id = turnoId, testo = "Puoi essere più ordinato.", consiglio = "Parti dal punto principale." }),
            collegamento_obiettivo = "Hai raccontato bene i tuoi progetti.",
            prossimi_passi = new[] { "Prepara due esempi." },
            voto = 10
        });

    // --- Controlli ---

    [Fact]
    public void Controlli_ReportCorretto_NessunErrore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        Assert.Empty(ControlliReport.Verifica(ReportValido(esito), Turni, esito));
    }

    [Fact]
    public void Controlli_DuePuntiDiForza_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = ReportValido(esito); r.PuntiForza.RemoveAt(0);
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("punti di forza"));
    }

    [Fact]
    public void Controlli_TurnoInesistente_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = ReportValido(esito); r.Miglioramenti[0].TurnoId = "t99";
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("t99"));
    }

    [Fact]
    public void Controlli_VotoDiversoNelTesto_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica); // 7
        var r = ReportValido(esito); r.ProssimiPassi.Add("Con un 9/10 saresti al top.");
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("9/10"));
    }

    [Fact]
    public void Controlli_LivelloDiversoNellaFraseDelVoto_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(4, 4, 4), Rubrica); // pronto
        var r = ReportValido(esito); r.FraseVoto = "Sei quasi pronto per il colloquio.";
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("livello"));
    }

    [Fact]
    public void Controlli_TroppoLungo_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = ReportValido(esito); r.CollegamentoObiettivo = new string('a', 3100);
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("lungo"));
    }

    [Fact]
    public void Controlli_ReportParziale_BastaUnoEUno()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3), Rubrica);
        var r = ReportValido(esito);
        r.PuntiForza = r.PuntiForza.Take(1).ToList(); r.Miglioramenti = r.Miglioramenti.Take(1).ToList(); r.FraseVoto = "Colloquio breve.";
        Assert.Empty(ControlliReport.Verifica(r, Turni, esito));
    }

    // --- Generatore ---

    [Fact]
    public async Task Generatore_VotoELivelloDalCodiceNonDalModello()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var finto = new FakeModelClient(OutputModello(3));
        var r = await new GeneratoreReport(finto, "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);

        Assert.Equal(7, r.Voto);
        Assert.Equal("quasi pronto", r.Livello);
        Assert.False(r.DiRiserva);
        Assert.Contains("ansia_blocco", finto.Ricevute.Single().Messaggio);
    }

    [Fact]
    public async Task Generatore_PrimoFallisceSecondoOk()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var finto = new FakeModelClient(OutputModello(2), OutputModello(3));
        var r = await new GeneratoreReport(finto, "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);

        Assert.False(r.DiRiserva);
        Assert.Equal(2, finto.Ricevute.Count);
    }

    [Fact]
    public async Task Generatore_DueFallimenti_ReportDiRiservaValido()
    {
        var val = Valutazioni(4, 2, 3, 1);
        var esito = CalcolatoreVoto.Calcola(val, Rubrica);
        var finto = new FakeModelClient(OutputModello(1), OutputModello(3, "t99"));
        var r = await new GeneratoreReport(finto, "prompt").GeneraAsync(Profilo, Turni, val, esito, Rubrica);

        Assert.True(r.DiRiserva);
        Assert.Empty(ControlliReport.Verifica(r, Turni, esito));
        Assert.Equal("t1", r.PuntiForza[0].TurnoId);       // il punteggio più alto
        Assert.Equal("t4", r.Miglioramenti[0].TurnoId);    // il punteggio più basso
    }

    [Fact]
    public async Task Generatore_ZeroTurniValutati_ReportParzialeSenzaChiamate()
    {
        var esito = CalcolatoreVoto.Calcola(Array.Empty<ValutazioneTurno>(), Rubrica);
        var finto = new FakeModelClient();
        var r = await new GeneratoreReport(finto, "prompt").GeneraAsync(Profilo, Turni, new List<ValutazioneTurno>(), esito, Rubrica);

        Assert.True(r.Parziale);
        Assert.Null(r.Voto);
        Assert.Empty(finto.Ricevute);
    }

    // --- Riepilogo ---

    [Fact]
    public void Riepilogo_ContieneVotoEOgniTurno()
    {
        var val = Valutazioni(3, 3, 3);
        var esito = CalcolatoreVoto.Calcola(val, Rubrica);
        var testo = Riepilogo.ComeTesto(Turni.Take(3).ToList(), val, ReportValido(esito));

        Assert.Contains("Voto: 7/10 (quasi pronto)", testo);
        Assert.Equal(3, testo.Split("Domanda:").Length - 1);
        Assert.Contains("Commento: motivo 2", testo);
    }

    [Fact]
    public void Riepilogo_SenzaVoto_LoDice()
    {
        var esito = CalcolatoreVoto.Calcola(Array.Empty<ValutazioneTurno>(), Rubrica);
        var r = ReportRiserva.Costruisci(Turni, new List<ValutazioneTurno>(), esito, Rubrica);
        Assert.Contains("Colloquio troppo breve per un voto", Riepilogo.ComeTesto(Turni, new List<ValutazioneTurno>(), r));
    }

    // --- Sintesi (commento di una o due frasi) ---

    [Fact]
    public async Task Sintesi_LettaDalJsonDelModello()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var json = JObject.Parse(OutputModello(3));
        json["sintesi"] = "Colloquio sereno: racconti bene i progetti, lavora sugli esempi tecnici.";
        var r = await new GeneratoreReport(new FakeModelClient(json.ToString()), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.False(r.DiRiserva);
        Assert.Equal("Colloquio sereno: racconti bene i progetti, lavora sugli esempi tecnici.", r.Sintesi);
    }

    [Fact]
    public async Task Sintesi_SeIlModelloLaDimentica_LaScriveIlProgramma()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = await new GeneratoreReport(new FakeModelClient(OutputModello(3)), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.False(r.DiRiserva);
        Assert.False(string.IsNullOrWhiteSpace(r.Sintesi));
    }

    [Theory]
    [InlineData("Ciao Luca, il colloquio è andato da preparare, con una valutazione di 5/10: hai mostrato curiosità.")]
    [InlineData("Il tuo risultato è 6 su 10 e racconti bene i progetti.")]
    [InlineData("Sei quasi pronto: racconti bene i progetti.")]
    public async Task Sintesi_CheRipeteVotoOLivello_SostituitaDalProgramma(string sintesi)
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var json = JObject.Parse(OutputModello(3)); json["sintesi"] = sintesi;
        var r = await new GeneratoreReport(new FakeModelClient(json.ToString()), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.False(r.DiRiserva);
        Assert.NotEqual(sintesi, r.Sintesi);
        Assert.DoesNotContain("/10", r.Sintesi);
    }

    [Fact]
    public async Task Sintesi_SalutoIniziale_Tolto()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var json = JObject.Parse(OutputModello(3)); json["sintesi"] = "Ciao Luca, racconti bene i progetti e lavori con ordine.";
        var r = await new GeneratoreReport(new FakeModelClient(json.ToString()), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.Equal("Racconti bene i progetti e lavori con ordine.", r.Sintesi);
    }

    [Theory]
    [InlineData("maschile", 8, "Bravo")]
    [InlineData("femminile", 7, "Brava")]
    [InlineData("neutra", 7, "Ben fatto")]
    [InlineData("femminile", 4, "sicura")]
    public void Incoraggiamento_DiRiserva_NellaFormaGiusta(string forma, int voto, string atteso)
    {
        var esito = new EsitoVoto { Voto = voto, Livello = voto >= 8 ? "pronto" : voto >= 6 ? "quasi pronto" : "da preparare", RisposteValutate = 4 };
        var frase = ReportRiserva.Incoraggiamento(esito, forma);
        Assert.Contains(atteso, frase);
        Assert.DoesNotContain("pront", frase);
        Assert.InRange(frase.Length, 20, ControlliReport.LunghezzaMassimaIncoraggiamento);
    }

    [Fact]
    public async Task Incoraggiamento_DalModello_SeCitaIlVotoUsoQuelloDiRiserva()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var json = JObject.Parse(OutputModello(3));
        json["incoraggiamento"] = "Con un 7/10 sei sulla buona strada!";
        var r = await new GeneratoreReport(new FakeModelClient(json.ToString()), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.DoesNotContain("/10", r.Incoraggiamento);
        Assert.False(string.IsNullOrWhiteSpace(r.Incoraggiamento));
        json["incoraggiamento"] = "Brava, hai idee chiare: continua ad allenarti sugli esempi tecnici.";
        r = await new GeneratoreReport(new FakeModelClient(json.ToString()), "prompt").GeneraAsync(Profilo, Turni, Valutazioni(3, 3, 3), esito, Rubrica);
        Assert.Equal("Brava, hai idee chiare: continua ad allenarti sugli esempi tecnici.", r.Incoraggiamento);
    }

    [Fact]
    public void Sintesi_TroppoLunga_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = ReportValido(esito); r.Sintesi = new string('a', ControlliReport.LunghezzaMassimaSintesi + 1);
        Assert.Contains(ControlliReport.Verifica(r, Turni, esito), e => e.Contains("sintesi"));
    }

    [Fact]
    public void Sintesi_ConVotoInCifre_Errore()
    {
        var esito = CalcolatoreVoto.Calcola(Valutazioni(3, 3, 3), Rubrica);
        var r = ReportValido(esito); r.Sintesi = "Un colloquio da 9/10.";
        Assert.NotEmpty(ControlliReport.Verifica(r, Turni, esito));
    }

    [Fact]
    public void Sintesi_DiRiserva_BreveSenzaVotoEPassaIControlli()
    {
        var val = Valutazioni(4, 2, 3, 1);
        var esito = CalcolatoreVoto.Calcola(val, Rubrica);
        var r = ReportRiserva.Costruisci(Turni, val, esito, Rubrica);
        Assert.InRange(r.Sintesi.Length, 20, ControlliReport.LunghezzaMassimaSintesi);
        Assert.DoesNotContain("/10", r.Sintesi);
        Assert.Empty(ControlliReport.Verifica(r, Turni, esito));
        Assert.Contains("In sintesi: " + r.Sintesi, Riepilogo.ComeTesto(Turni, val, r));
    }
}
