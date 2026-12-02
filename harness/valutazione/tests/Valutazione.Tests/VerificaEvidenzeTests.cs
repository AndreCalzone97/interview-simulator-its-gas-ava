// VerificaEvidenzeTests.cs
// In questo file verifico che una prova venga accettata solo se è fatta di parole intere dette davvero dallo studente,
// anche quando apostrofi, virgolette o accenti sono scritti in modi diversi.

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
    [InlineData("detto “ciao” al cliente")]
    [InlineData("detto «ciao» al cliente")]
    [InlineData("detto \"ciao\" al cliente")]
    [InlineData("detto ‹ciao› al cliente")]
    public void VirgoletteDiverse_Equivalenti(string evidenza) =>
        Assert.True(VerificaEvidenze.PresenteIn(evidenza, "Ho detto \"ciao\" al cliente."));

    [Fact]
    public void PezzoDiParola_NonPresente() =>
        Assert.False(VerificaEvidenze.PresenteIn("con il team", "Lavoro con il teammate migliore."));

    [Fact]
    public void ParolaSingolaCorta_NonBasta() =>
        Assert.False(VerificaEvidenze.PresenteIn("ora", "Ho lavorato da solo, ora lavoro in gruppo."));

    [Fact]
    public void ParolaSingolaLunga_NonBasta() =>
        // Dal passo 8b chiedo almeno 2 parole e 8 caratteri: una parola sola dimostra troppo poco.
        Assert.False(VerificaEvidenze.PresenteIn("Kubernetes", "Ho usato Kubernetes al corso."));

    [Fact]
    public void AccentoScrittoInDueModi_Presente() =>
        Assert.True(VerificaEvidenze.PresenteIn("perche\u0301 mi piace", "L'ho scelto perch\u00e9 mi piace."));

    [Fact]
    public void ApostrofoModificatore_Presente() =>
        Assert.True(VerificaEvidenze.PresenteIn("lʼho fatto da solo", "Sì, l'ho fatto da solo."));

    [Fact]
    public void PuntiniDiSospensione_Equivalenti() =>
        Assert.True(VerificaEvidenze.PresenteIn("allora… ho provato", "Allora... ho provato di nuovo."));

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
    [InlineData("ora")]
    public void EvidenzaVuotaOTroppoCorta_NonPresente(string evidenza) =>
        Assert.False(VerificaEvidenze.PresenteIn(evidenza, "ok, ho capito la domanda"));

    [Fact]
    public void AccentiNonRimossi() =>
        Assert.False(VerificaEvidenze.PresenteIn("perche mi piace", "L'ho scelto perché mi piace programmare."));

    [Fact]
    public void Normalizza_UnificaSpaziApostrofiEMinuscole() =>
        Assert.Equal("l'ho fatto bene", VerificaEvidenze.Normalizza("  L’ho   FATTO bene. "));
}
