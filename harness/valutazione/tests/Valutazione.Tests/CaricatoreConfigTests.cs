// CaricatoreConfigTests.cs
// In questo file verifico che i file di configurazione vengano letti bene: 12 corsi, 5 criteri con 4 livelli,
// un "passo utile" nei livelli bassi e il modello Gemini con quello di riserva.

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;

namespace Valutazione.Tests;

public class CaricatoreConfigTests
{
    private static readonly string CartellaConfig = Path.Combine(AppContext.BaseDirectory, "config");

    [Fact]
    public void Carica_LeggeDodiciCorsiInQuattroFamiglie()
    {
        var config = CaricatoreConfig.Carica(CartellaConfig);

        Assert.Equal(12, config.Corsi.Count);
        Assert.Equal(
            new[] { "cloud_cyber", "dati_ai", "digitale_3d", "sviluppo" },
            config.Corsi.Select(c => c.Famiglia).Distinct().OrderBy(f => f).ToArray());
        Assert.All(config.Corsi, c => Assert.False(string.IsNullOrWhiteSpace(c.Posizione)));
    }

    [Fact]
    public void Carica_RubricaHaCinqueCriteriConPesoUno()
    {
        var rubrica = CaricatoreConfig.Carica(CartellaConfig).Rubrica;

        Assert.Equal("0.2.0", rubrica.Versione);
        Assert.Equal(5, rubrica.Criteri.Count);
        Assert.All(rubrica.Criteri, c => Assert.Equal(1.0, c.Peso));
        Assert.All(rubrica.Criteri, c => Assert.Equal(new[] { 1, 2, 3, 4 }, c.Descrittori.Keys.OrderBy(k => k).ToArray()));
    }

    // Caso aggiunto il 3 dicembre 2026: i voti reali restavano spesso sotto il 6 e la voce trascritta
    // rischiava di pesare. Controllo che griglia e prompt dicano entrambi che la forma parlata non conta.
    [Fact]
    public void Taratura_MetroEPromptNonPenalizzanoLaRispostaParlata()
    {
        var metro = CaricatoreConfig.Carica(CartellaConfig).Rubrica.Metro;
        var prompt = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "prompts", "valutatore.md"));

        Assert.Contains("pronuncia", metro);
        Assert.Contains("almeno un elemento concreto", metro);
        Assert.Contains("trascritta", prompt);
        Assert.Contains("scegli quello più alto", prompt);
    }

    [Fact]
    public void Carica_RagionamentoTecnicoHaDescrittoriPerOgniFamiglia()
    {
        var tecnico = CaricatoreConfig.Carica(CartellaConfig).Rubrica.Criteri.Single(c => c.Id == "ragionamento_tecnico");

        Assert.Equal(new[] { "cloud_cyber", "dati_ai", "digitale_3d", "sviluppo" }, tecnico.DescrittoriPerFamiglia.Keys.OrderBy(k => k).ToArray());
        Assert.All(tecnico.DescrittoriPerFamiglia.Values, livelli => Assert.Equal(new[] { 1, 2, 3, 4 }, livelli.Keys.OrderBy(k => k).ToArray()));
    }

    [Fact]
    public void Carica_LivelliBassiHannoUnPassoUtile()
    {
        var rubrica = CaricatoreConfig.Carica(CartellaConfig).Rubrica;
        var bassi = rubrica.Criteri.SelectMany(c => new[] { c.Descrittori[1], c.Descrittori[2] }
            .Concat(c.DescrittoriPerFamiglia.Values.SelectMany(f => new[] { f[1], f[2] })));

        Assert.All(bassi, testo => Assert.Contains("Passo utile:", testo));
    }

    [Theory]
    [InlineData("tecnica", new[] { "chiarezza_struttura", "pertinenza", "ragionamento_tecnico" })]
    [InlineData("motivazionale", new[] { "chiarezza_struttura", "pertinenza", "motivazione_interesse" })]
    [InlineData("su_di_se", new[] { "chiarezza_struttura", "pertinenza", "consapevolezza_se" })]
    public void ApplicabiliA_RestituisceICriteriGiusti(string tipoDomanda, string[] attesi)
    {
        var rubrica = CaricatoreConfig.Carica(CartellaConfig).Rubrica;

        Assert.Equal(attesi, rubrica.ApplicabiliA(tipoDomanda).Select(c => c.Id).ToArray());
    }

    [Fact]
    public void Carica_ModelloGeminiConRiserva()
    {
        var modello = CaricatoreConfig.Carica(CartellaConfig).Modello;

        Assert.Equal("gemini", modello.Provider);
        Assert.Equal(new[] { "gemini-3.5-flash-lite", "gemini-3.1-flash-lite", "gemini-flash-lite-latest" }, modello.Modelli.ToArray());
        Assert.Equal(30, modello.TimeoutSecondi);
    }

    [Fact]
    public void Carica_CartellaMancante_LanciaEccezioneConPercorso()
    {
        var ex = Assert.Throws<DirectoryNotFoundException>(() => CaricatoreConfig.Carica("/non/esiste"));
        Assert.Contains("/non/esiste", ex.Message);
    }
}
