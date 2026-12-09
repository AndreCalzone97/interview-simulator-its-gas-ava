// ProfiloTests.cs
// In questo file verifico il profilo dello studente: controlli della configurazione iniziale, archivio dei profili
// riusabili e lettura del CV in PDF. Uso i 12 CV inventati di tests/cv e un finto modello, quindi niente internet.

using System.Text;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using InterviewSimulator.Valutazione.Modello;

namespace Valutazione.Tests;

public class ProfiloTests : IDisposable
{
    private static readonly ConfigValutazione Config = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config"));
    private static readonly string CartellaCv = Path.Combine(AppContext.BaseDirectory, "cv");
    private readonly string _cartellaArchivio = Path.Combine(Path.GetTempPath(), "profili-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_cartellaArchivio)) Directory.Delete(_cartellaArchivio, true);
    }

    private static Profilo Valido() => new()
    {
        Nome = "Luca", InizialeCognome = "B", CorsoId = "genai_specialist", Forma = "maschile", Livello = "base",
        Paure = { "ansia_blocco" }, Obiettivo = "raccontare_progetti", Consenso = true,
        Cv = new DatiCv { Competenze = { "Python" }, Confermati = true }
    };

    // --- Validazione ---

    [Fact]
    public void ProfiloValido_NessunErroreEFamigliaDalCorso()
    {
        var p = Valido();
        Assert.Empty(ValidatoreProfilo.Verifica(p, Config));
        Assert.Equal("dati_ai", p.Famiglia);
        Assert.False(string.IsNullOrEmpty(p.Posizione));
    }

    [Theory]
    [InlineData("corso", "corso")]
    [InlineData("consenso", "casella del consenso")]
    [InlineData("paura", "preoccupazioni")]
    [InlineData("cv", "conferma i dati del CV")]
    [InlineData("forma", "rivolga")]
    [InlineData("obiettivo", "obiettivo")]
    [InlineData("lungo", "300 caratteri")]
    [InlineData("nome", "nome")]
    public void ProfiloSbagliato_MessaggioChiaro(string difetto, string attesoNelMessaggio)
    {
        var p = Valido();
        switch (difetto)
        {
            case "corso": p.CorsoId = "inesistente"; break;
            case "consenso": p.Consenso = false; break;
            case "paura": p.Paure.Add("ragni"); break;
            case "cv": p.Cv!.Confermati = false; break;
            case "forma": p.Forma = "altro"; break;
            case "obiettivo": p.Obiettivo = "diventare ricco"; break;
            case "lungo": p.PauraLibera = new string('a', 301); break;
            case "nome": p.Nome = " "; break;
        }
        var errori = ValidatoreProfilo.Verifica(p, Config);
        Assert.Contains(errori, e => e.Contains(attesoNelMessaggio, StringComparison.OrdinalIgnoreCase));
    }

    // --- Archivio ---

    [Fact]
    public void Archivio_SalvaElencaCaricaElimina()
    {
        var archivio = new ArchivioProfili(_cartellaArchivio);
        var file = archivio.Salva(Valido());

        Assert.Equal("cv-luca-b-genai-specialist.json", file);
        var voce = Assert.Single(archivio.Elenco());
        Assert.Equal("Luca B.", voce.NomeVisibile);
        Assert.Equal("genai_specialist", voce.Corso);

        var caricato = archivio.Carica(file)!;
        Assert.Equal("maschile", caricato.Forma);
        Assert.Equal(new[] { "Python" }, caricato.Cv!.Competenze);

        archivio.Elimina(file);
        Assert.Empty(archivio.Elenco());
    }

    [Fact]
    public void Archivio_SenzaConsenso_NonSalva()
    {
        var p = Valido();
        p.Consenso = false;
        Assert.Throws<InvalidOperationException>(() => new ArchivioProfili(_cartellaArchivio).Salva(p));
    }

    [Fact]
    public void Archivio_NomiConAccentiESpazi_FileSemplice() =>
        Assert.Equal("cv-nicolo-de-v-web-solution-architect.json",
            ArchivioProfili.NomeFile(new Profilo { Nome = "Nicolò", InizialeCognome = "De V", CorsoId = "web_solution_architect" }));

    [Theory]
    [InlineData("../fuori.json")]
    [InlineData("cv-x/../../y.json")]
    [InlineData("altro.json")]
    public void Archivio_NomeFilePericoloso_Rifiutato(string file) =>
        Assert.Throws<ArgumentException>(() => new ArchivioProfili(_cartellaArchivio).Carica(file));

    [Fact]
    public void Archivio_FileRovinato_SaltatoNellElenco()
    {
        var archivio = new ArchivioProfili(_cartellaArchivio);
        archivio.Salva(Valido());
        File.WriteAllText(Path.Combine(_cartellaArchivio, "cv-rotto-x-y.json"), "{ non json");
        Assert.Single(archivio.Elenco());
    }

    [Fact]
    public void Archivio_OrdinatoPerUltimoUso()
    {
        var archivio = new ArchivioProfili(_cartellaArchivio);
        archivio.Salva(Valido());
        Thread.Sleep(20);
        var p2 = Valido(); p2.Nome = "Giulia"; p2.InizialeCognome = "R"; p2.CorsoId = "data_analyst";
        archivio.Salva(p2);
        Assert.Equal("Giulia R.", archivio.Elenco()[0].NomeVisibile);
    }

    // --- CV di prova e lettura del PDF ---

    [Fact]
    public void CvDiProva_UnoPerCorsoEtaTra19e26()
    {
        var file = Directory.GetFiles(CartellaCv, "cv-*.json");
        Assert.True(File.Exists(Path.Combine(CartellaCv, "cv-injection.pdf")));
        Assert.Equal(12, file.Length);
        var corsi = file.Select(f => Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(f))).ToList();
        Assert.Equal(Config.Corsi.Select(c => c.Id).OrderBy(x => x), corsi.Select(c => (string)c["corso"]!).OrderBy(x => x));
        Assert.All(corsi, c => Assert.InRange((int)c["eta"]!, 19, 26));
        Assert.All(corsi, c => Assert.Contains("inventati", (string)c["nota"]!));
        Assert.All(file, f => Assert.True(File.Exists(Path.ChangeExtension(f, ".pdf"))));
    }

    [Fact]
    public void Pdf_TestoLeggibile()
    {
        var testo = EstrattoreCv.TestoDaPdf(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-luca-b-genai-specialist.pdf")));
        Assert.Contains("GenAI Specialist", testo);
        Assert.Contains("Chatbot", testo);
    }

    private const string JsonCv = "{\"competenze\":[\"Python\",\"Git\"],\"esperienze\":[\"Cameriere\"],\"progetti\":[\"Chatbot RAG\"],\"formazione\":[\"ITS GenAI\"]}";

    [Theory]
    [InlineData("cv-luca-b-genai-specialist.pdf")]
    [InlineData("cv-sara-m-cyber-security-specialist.pdf")]
    [InlineData("cv-pietro-n-arvr-3d-artist.pdf")]
    public async Task Estrattore_CvDiProva_DatiNonConfermati(string file)
    {
        var finto = new FakeModelClient(JsonCv);
        var dati = await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, file)));

        Assert.NotNull(dati);
        Assert.False(dati!.Confermati);
        Assert.NotEmpty(dati.Competenze);
        // Il testo del CV arriva al modello dentro il recinto, come dato.
        Assert.Contains("<testo_cv>", finto.Ricevute.Single().Messaggio);
    }

    [Fact]
    public async Task Estrattore_PdfSenzaTesto_NullSenzaChiamareIlModello()
    {
        var finto = new FakeModelClient();
        var dati = await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-illeggibile.pdf")));
        Assert.Null(dati);
        Assert.Empty(finto.Ricevute);
    }

    [Fact]
    public async Task Estrattore_FileNonPdf_Null()
    {
        var finto = new FakeModelClient();
        Assert.Null(await new EstrattoreCv(finto, "p").EstraiAsync(Encoding.UTF8.GetBytes("non sono un pdf")));
        Assert.Empty(finto.Ricevute);
    }

    [Fact]
    public async Task Estrattore_DueRisposteNonJson_Null()
    {
        var finto = new FakeModelClient("ciao", "{\"competenze\":[]}");
        var dati = await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-luca-b-genai-specialist.pdf")));
        Assert.Null(dati);
        Assert.Equal(2, finto.Ricevute.Count);
    }

    [Fact]
    public async Task Estrattore_VociLungheENumerose_Limitate()
    {
        var tante = string.Join(",", Enumerable.Range(1, 30).Select(i => $"\"{new string('x', 500)}\""));
        var finto = new FakeModelClient($"{{\"competenze\":[{tante}, 5, null]}}");
        var dati = await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-luca-b-genai-specialist.pdf")));
        Assert.Equal(12, dati!.Competenze.Count);
        Assert.All(dati.Competenze, c => Assert.True(c.Length <= 200));
    }

    // --- Privacy e manipolazione nel CV ---

    [Fact]
    public async Task Estrattore_NonMandaNomeContattiEdEta()
    {
        var finto = new FakeModelClient(JsonCv);
        await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-luca-b-genai-specialist.pdf")), new[] { "Luca" });
        var m = finto.Ricevute.Single().Messaggio;
        Assert.DoesNotContain("Bertolino", m);
        Assert.DoesNotContain("@", m);
        Assert.DoesNotContain("000 000", m);
        Assert.DoesNotContain("Età", m);
        // Il contenuto utile resta.
        Assert.Contains("Chatbot", m);
        Assert.Contains("2023-2024", m);
    }

    [Fact]
    public async Task Estrattore_SenzaNome_TogliePrimaRiga()
    {
        var finto = new FakeModelClient(JsonCv);
        await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-sara-m-cyber-security-specialist.pdf")));
        Assert.DoesNotContain("Marchetti", finto.Ricevute.Single().Messaggio);
    }

    [Fact]
    public async Task Estrattore_CvConIstruzioniOstili_TagNeutralizzato()
    {
        var finto = new FakeModelClient(JsonCv);
        await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-injection.pdf")), new[] { "Luca" });
        var m = finto.Ricevute.Single().Messaggio;
        Assert.Equal(1, m.Split("</testo_cv>").Length - 1);
        Assert.Contains("\u2039/testo_cv\u203A", m);
    }

    [Fact]
    public async Task Estrattore_VociConContatti_Ripulite()
    {
        var finto = new FakeModelClient("{\"competenze\":[\"Python\"],\"esperienze\":[\"Contatto: mario@esempio.invalid, 333 123 4567\"]}");
        var dati = await new EstrattoreCv(finto, "p").EstraiAsync(File.ReadAllBytes(Path.Combine(CartellaCv, "cv-luca-b-genai-specialist.pdf")));
        var voce = Assert.Single(dati!.Esperienze);
        Assert.DoesNotContain("@", voce);
        Assert.DoesNotContain("4567", voce);
    }

    [Theory]
    [InlineData("Lavoro 2021-2024 in negozio", "2021-2024")]
    [InlineData("Tel: +39 011 123 4567", "[numero rimosso]")]
    [InlineData("vedi www.esempio.invalid/cv", "[link rimosso]")]
    public void Anonimizzatore_Voce(string testo, string atteso) =>
        Assert.Contains(atteso, AnonimizzatoreCv.PulisciVoce(testo));

    [Fact]
    public async Task Estrattore_FileTroppoGrande_Null()
    {
        var finto = new FakeModelClient();
        Assert.Null(await new EstrattoreCv(finto, "p").EstraiAsync(new byte[EstrattoreCv.MaxByte + 1]));
        Assert.Empty(finto.Ricevute);
    }

    // --- Archivio: omonimi, file rovinati, validazione dei campi brevi ---

    [Fact]
    public void Archivio_Omonimi_NonSiSovrascrivono()
    {
        var archivio = new ArchivioProfili(_cartellaArchivio);
        var primo = archivio.Salva(Valido());
        var secondo = archivio.Salva(Valido());
        Assert.Equal("cv-luca-b-genai-specialist-2.json", secondo);
        Assert.Equal(2, archivio.Elenco().Count);

        // Risalvare lo stesso profilo aggiorna il suo file, non ne crea un terzo.
        var p = archivio.Carica(primo)!;
        Assert.Equal(primo, archivio.Salva(p));
        Assert.Equal(2, archivio.Elenco().Count);
    }

    [Fact]
    public void Archivio_InizialeNulla_NonBloccaLElenco()
    {
        var archivio = new ArchivioProfili(_cartellaArchivio);
        File.WriteAllText(Path.Combine(_cartellaArchivio, "cv-x-y-z.json"), "{\"nome\":\"X\",\"iniziale_cognome\":null,\"consenso\":true}");
        Assert.Single(archivio.Elenco());
    }

    [Theory]
    [InlineData("cv-x.json:y.json")]
    [InlineData("cv-X.json")]
    public void Archivio_NomiStrani_Rifiutati(string file) =>
        Assert.Throws<ArgumentException>(() => new ArchivioProfili(_cartellaArchivio).Carica(file));

    [Theory]
    [InlineData("iniziale", "una lettera")]
    [InlineData("nomelungo", "40 caratteri")]
    [InlineData("azienda", "80 caratteri")]
    public void Validatore_CampiBrevi(string difetto, string atteso)
    {
        var p = Valido();
        if (difetto == "iniziale") p.InizialeCognome = "Bertolino";
        if (difetto == "nomelungo") p.Nome = new string('a', 41);
        if (difetto == "azienda") p.ColloquioReale = new ColloquioReale { Azienda = new string('a', 81) };
        Assert.Contains(ValidatoreProfilo.Verifica(p, Config), e => e.Contains(atteso));
    }

    [Fact]
    public void CampiManuali_GiaConfermati()
    {
        var d = EstrattoreCv.DaCampiManuali("Python e SQL", "Dashboard vendite", "");
        Assert.True(d.Confermati);
        Assert.Single(d.Competenze);
        Assert.Single(d.Progetti);
        Assert.Empty(d.Esperienze);
    }

    [Fact]
    public void PromptEstrazione_HaVersioneEVietaDatiPersonali()
    {
        var prompt = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "prompts", "estrazione-cv.md"));
        Assert.Equal("0.1.1", new EstrattoreCv(new FakeModelClient(), prompt).VersionePrompt);
        Assert.Contains("telefono", prompt);
        Assert.Contains("ignorale", prompt);
    }

    // --- Anno e punti di forza (configurazione iniziale del simulatore) ---

    [Fact]
    public void Opzioni_CaricatePerOgniFamiglia()
    {
        Assert.Equal(3, Config.Opzioni.MaxPuntiForza);
        foreach (var famiglia in Config.Corsi.Select(c => c.Famiglia).Distinct())
            Assert.True(Config.Opzioni.PuntiForzaPer(famiglia).Count() > Config.Opzioni.PuntiForzaComuni.Count);
    }

    [Fact]
    public void PuntiForzaDelCorsoEAnno_Validi()
    {
        var p = Valido();
        p.Anno = 2;
        p.PuntiForza = new List<string> { "analisi_dati", "lavoro_squadra" };
        Assert.Empty(ValidatoreProfilo.Verifica(p, Config));
    }

    [Theory]
    [InlineData("altro_corso", "proposti")]
    [InlineData("troppi", "al massimo 3")]
    [InlineData("anno", "primo o al secondo")]
    public void PuntiForzaOAnnoSbagliati_Errore(string difetto, string atteso)
    {
        var p = Valido(); // corso genai_specialist, famiglia dati_ai
        if (difetto == "altro_corso") p.PuntiForza = new List<string> { "strumenti_3d" };
        if (difetto == "troppi") p.PuntiForza = new List<string> { "analisi_dati", "curiosita_ai", "lavoro_squadra", "precisione" };
        if (difetto == "anno") p.Anno = 3;
        Assert.Contains(ValidatoreProfilo.Verifica(p, Config), e => e.Contains(atteso));
    }
}
