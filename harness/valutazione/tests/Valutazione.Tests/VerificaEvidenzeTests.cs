using InterviewSimulator.Valutazione;

namespace Valutazione.Tests;

public class VerificaEvidenzeTests
{
    [Fact]
    public void SpaziEMaiuscoleDiversi_Presente() =>
        Assert.True(VerificaEvidenze.PresenteIn("ho guidato il team", "Nel progetto ho   guidato il TEAM di tre persone"));

    [Fact]
    public void ApostrofoTipografico_Presente() =>
        Assert.True(VerificaEvidenze.PresenteIn("l’ho fatto da solo", "Sì, l'ho fatto da solo in due settimane."));

    [Theory]
    [InlineData("“ciao”")]
    [InlineData("«ciao»")]
    [InlineData("\"ciao\"")]
    public void VirgoletteDiverse_Equivalenti(string evidenza) =>
        Assert.True(VerificaEvidenze.PresenteIn(evidenza, "Ho detto \"ciao\" al cliente."));

    [Fact]
    public void PunteggiaturaAiBordi_Ignorata() =>
        Assert.True(VerificaEvidenze.PresenteIn("...ho usato Python.", "Per l'analisi ho usato Python, poi Excel."));

    [Fact]
    public void EvidenzaInventata_NonPresente() =>
        Assert.False(VerificaEvidenze.PresenteIn("ho guidato un team di dieci persone", "Ho lavorato da solo al progetto."));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ok")]
    public void EvidenzaVuotaOTroppoCorta_NonPresente(string evidenza) =>
        Assert.False(VerificaEvidenze.PresenteIn(evidenza, "ok, ho capito la domanda"));

    [Fact]
    public void AccentiNonRimossi() =>
        Assert.False(VerificaEvidenze.PresenteIn("perche mi piace", "L'ho scelto perché mi piace programmare."));

    [Fact]
    public void Normalizza_UnificaSpaziApostrofiEMinuscole() =>
        Assert.Equal("l'ho fatto bene", VerificaEvidenze.Normalizza("  L’ho   FATTO bene. "));
}
