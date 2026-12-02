// EstrattoreJsonTests.cs
// In questo file verifico che il JSON venga recuperato anche quando il modello aggiunge testo o blocchi di codice.

using InterviewSimulator.Valutazione;

namespace Valutazione.Tests;

public class EstrattoreJsonTests
{
    [Fact]
    public void OggettoPuro() =>
        Assert.Equal(1, (int)EstrattoreJson.PrimoOggetto("{\"a\":1}")!["a"]!);

    [Fact]
    public void DentroBloccoDiCodice() =>
        Assert.Equal(2, (int)EstrattoreJson.PrimoOggetto("```json\n{\"a\":2}\n```")!["a"]!);

    [Fact]
    public void ConTestoPrimaEDopo() =>
        Assert.Equal("x}", (string)EstrattoreJson.PrimoOggetto("Ecco: {\"a\":\"x}\"} spero vada bene")!["a"]!);

    [Theory]
    [InlineData("nessun json qui")]
    [InlineData("")]
    [InlineData("{ rotto")]
    public void SenzaJsonValido_Null(string testo) =>
        Assert.Null(EstrattoreJson.PrimoOggetto(testo));
}
