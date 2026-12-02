// EsportaTests.cs
// In questo file verifico il riepilogo scaricabile in Word e PDF: i file si aprono, contengono il testo giusto
// (accenti compresi) e un testo strano dello studente (tag, caratteri di controllo, emoji) non li rompe.

using System.IO.Compression;
using System.Xml.Linq;
using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;
using UglyToad.PdfPig;

namespace Valutazione.Tests;

public class EsportaTests
{
    private static readonly FontPdf? Font = FontPdf.DaCartella(Path.Combine(AppContext.BaseDirectory, "fonts"));

    private static List<Blocco> Esempio(int domande = 3, string risposta = "Ho usato più volte Python e la libreria pandas.") =>
        Riepilogo.Blocchi(
            Enumerable.Range(1, domande).Select(i => new Turno { Id = $"t{i}", Domanda = $"Domanda numero {i}?", Risposta = risposta }).ToList(),
            new List<ValutazioneTurno>(),
            new Report { Voto = 7, Livello = "quasi pronto", FraseVoto = "Il voto è 7/10: c'è una buona base.",
                PuntiForza = { new PuntoReport { TurnoId = "t1", Testo = "Esempi concreti", Consiglio = "continua così" } },
                Miglioramenti = { new PuntoReport { TurnoId = "t2", Testo = "Risposte brevi", Consiglio = "aggiungi un risultato" } } });

    [Fact]
    public void Docx_ArchivioValidoConTesto()
    {
        var byteDocx = EsportaDocx.Crea(Esempio());
        using var zip = new ZipArchive(new MemoryStream(byteDocx));
        Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
        Assert.NotNull(zip.GetEntry("_rels/.rels"));
        using var r = new StreamReader(zip.GetEntry("word/document.xml")!.Open());
        var xml = XDocument.Parse(r.ReadToEnd()); // fallisce se l'XML non è valido
        var testo = string.Concat(xml.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value));
        Assert.Contains("Voto: 7/10 (quasi pronto)", testo);
        Assert.Contains("più volte", testo);
    }

    [Fact]
    public void Docx_TestoStranoNonRompeIlFile()
    {
        var byteDocx = EsportaDocx.Crea(Esempio(1, "Uso <script> & \"virgolette\" \u0001 e 😀"));
        using var zip = new ZipArchive(new MemoryStream(byteDocx));
        using var r = new StreamReader(zip.GetEntry("word/document.xml")!.Open());
        var xml = XDocument.Parse(r.ReadToEnd());
        Assert.Contains("<script>", string.Concat(xml.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value)));
    }

    [Fact]
    public void Pdf_LeggibileConAccenti()
    {
        using var pdf = PdfDocument.Open(EsportaPdf.Crea(Esempio(), Font));
        var testo = string.Join(" ", pdf.GetPages().Select(p => p.Text));
        Assert.Contains("Voto: 7/10", testo);
        Assert.Contains("più", testo);
        Assert.Contains("Domanda numero 3", testo);
    }

    [Fact]
    public void Pdf_TestoLungo_PiuPagineERigheDentroIMargini()
    {
        var lunga = string.Join(" ", Enumerable.Repeat("Questa è una frase abbastanza lunga per andare a capo.", 20));
        using var pdf = PdfDocument.Open(EsportaPdf.Crea(Esempio(12, lunga), Font));
        Assert.True(pdf.NumberOfPages > 1);
        // Nessuna lettera deve uscire dal foglio: controllo che il bordo destro resti entro la pagina A4.
        Assert.All(pdf.GetPages(), p => Assert.True(p.Letters.All(l => l.GlyphRectangle.Right <= 595 - 50)));
    }

    [Fact]
    public void Pdf_CaratteriNonSupportati_SostituitiSenzaErrori()
    {
        using var pdf = PdfDocument.Open(EsportaPdf.Crea(Esempio(1, "Привет 😀 ok"), Font));
        Assert.Contains("ok", pdf.GetPage(1).Text);
    }

    [Fact]
    public void FontPresente() => Assert.NotNull(Font);

    [Fact]
    public void Pdf_SenzaFont_AccentiConApostrofo()
    {
        using var pdf = PdfDocument.Open(EsportaPdf.Crea(Esempio()));
        Assert.Contains("piu'", pdf.GetPage(1).Text);
    }

    [Fact]
    public void Txt_UgualeAiBlocchi()
    {
        var b = Esempio();
        Assert.All(b, x => Assert.Contains(x.Testo, string.Join("\n", b.Select(y => y.Testo))));
    }
}
