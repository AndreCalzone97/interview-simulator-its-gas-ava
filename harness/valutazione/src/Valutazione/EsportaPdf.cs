// EsportaPdf.cs
// In questo file creo il riepilogo in PDF con PdfPig, la stessa libreria che uso per leggere i CV: così non aggiungo
// altre dipendenze. Vado a capo da solo, misurando la larghezza delle parole, perché PdfPig scrive il testo ma non
// impagina i paragrafi. Per gli accenti italiani serve un font vero (Carlito, cartella fonts/): il font standard di
// PdfPig non ha "à è ì ò ù". Se il font non c'è, uso Helvetica e scrivo gli accenti con l'apostrofo ("piu'").

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace InterviewSimulator.Valutazione
{
    /// <summary>I tre file del font (normale, grassetto, corsivo) da incorporare nel PDF.</summary>
    public class FontPdf
    {
        public byte[] Normale { get; set; } = new byte[0];
        public byte[] Grassetto { get; set; } = new byte[0];
        public byte[] Corsivo { get; set; } = new byte[0];

        /// <summary>Legge Carlito dalla cartella indicata; restituisce null se mancano i file (si userà Helvetica).</summary>
        public static FontPdf? DaCartella(string cartella)
        {
            string P(string nome) => Path.Combine(cartella, nome);
            if (!File.Exists(P("Carlito-Regular.ttf")) || !File.Exists(P("Carlito-Bold.ttf")) || !File.Exists(P("Carlito-Italic.ttf"))) return null;
            return new FontPdf { Normale = File.ReadAllBytes(P("Carlito-Regular.ttf")), Grassetto = File.ReadAllBytes(P("Carlito-Bold.ttf")), Corsivo = File.ReadAllBytes(P("Carlito-Italic.ttf")) };
        }
    }

    public static class EsportaPdf
    {
        private const double Margine = 56;          // circa 2 cm
        private const double LarghezzaPagina = 595; // A4 in punti
        private const double AltezzaPagina = 842;

        public static byte[] Crea(IReadOnlyList<Blocco> blocchi, FontPdf? font = null)
        {
            var builder = new PdfDocumentBuilder();
            // Con il font vero incorporo i tre file; senza, uso i font standard che ogni lettore PDF conosce già.
            var conFont = font != null;
            var normale = conFont ? builder.AddTrueTypeFont(font!.Normale) : builder.AddStandard14Font(Standard14Font.Helvetica);
            var grassetto = conFont ? builder.AddTrueTypeFont(font!.Grassetto) : builder.AddStandard14Font(Standard14Font.HelveticaBold);
            var corsivo = conFont ? builder.AddTrueTypeFont(font!.Corsivo) : builder.AddStandard14Font(Standard14Font.HelveticaOblique);

            var pagina = builder.AddPage(PageSize.A4);
            var y = AltezzaPagina - Margine;

            // Per ogni blocco scelgo font, dimensione e rientro, poi scrivo le righe; se la pagina è piena ne apro una nuova.
            foreach (var b in blocchi)
            {
                var (fontBlocco, dimensione, rientro, spazioPrima) = b.Tipo switch
                {
                    TipoBlocco.Titolo => (grassetto, 16.0, 0.0, 0.0),
                    TipoBlocco.Voto => (grassetto, 13.0, 0.0, 10.0),
                    TipoBlocco.Sezione => (grassetto, 13.0, 0.0, 14.0),
                    TipoBlocco.Domanda => (grassetto, 10.5, 0.0, 10.0),
                    TipoBlocco.Punto => (normale, 10.5, 14.0, 3.0),
                    TipoBlocco.Risposta => (normale, 10.5, 14.0, 2.0),
                    TipoBlocco.Commento => (corsivo, 10.5, 14.0, 2.0),
                    _ => (normale, 10.5, 0.0, 6.0)
                };
                var testo = (b.Tipo == TipoBlocco.Punto ? "- " : "") + SoloCaratteriSupportati(b.Testo, conFont);
                var larghezza = LarghezzaPagina - 2 * Margine - rientro;
                y -= spazioPrima;
                foreach (var riga in VaiACapo(pagina, testo, fontBlocco, dimensione, larghezza))
                {
                    if (y - dimensione < Margine)
                    {
                        pagina = builder.AddPage(PageSize.A4);
                        y = AltezzaPagina - Margine;
                    }
                    y -= dimensione * 1.35;
                    pagina.AddText(riga, dimensione, new PdfPoint(Margine + rientro, y), fontBlocco);
                }
            }
            return builder.Build();
        }

        // Divido il testo in righe che stanno nella larghezza: aggiungo parole finché la riga misurata non è troppo lunga.
        private static IEnumerable<string> VaiACapo(PdfPageBuilder pagina, string testo, PdfDocumentBuilder.AddedFont font, double dimensione, double larghezza)
        {
            var riga = new StringBuilder();
            foreach (var parola in testo.Split(' ').Where(p => p.Length > 0))
            {
                var prova = riga.Length == 0 ? parola : riga + " " + parola;
                if (riga.Length > 0 && Larghezza(pagina, prova, font, dimensione) > larghezza)
                {
                    yield return riga.ToString();
                    riga.Clear().Append(parola);
                }
                else
                {
                    riga.Clear().Append(prova);
                }
            }
            if (riga.Length > 0) yield return riga.ToString();
        }

        private static double Larghezza(PdfPageBuilder pagina, string testo, PdfDocumentBuilder.AddedFont font, double dimensione)
        {
            var lettere = pagina.MeasureText(testo, dimensione, new PdfPoint(0, 0), font);
            return lettere.Count == 0 ? 0 : lettere.Max(l => l.GlyphRectangle.Right) - lettere.Min(l => l.GlyphRectangle.Left);
        }

        // Tengo solo i caratteri che il font sa disegnare, altrimenti PdfPig si ferma con un errore.
        // Con Carlito: alfabeto latino, accenti e qualche segno tipografico; il resto (emoji, cirillico...) diventa "?".
        // Con Helvetica standard: solo ASCII, e le vocali accentate diventano vocale + apostrofo, come si scriveva a macchina.
        private static string SoloCaratteriSupportati(string testo, bool conFont)
        {
            const string extra = "\u2019\u2018\u201C\u201D\u2013\u2014\u2026\u20AC\u2022";
            const string accentate = "\u00E0\u00E8\u00E9\u00EC\u00F2\u00F9\u00C0\u00C8\u00C9\u00CC\u00D2\u00D9";
            const string semplici = "aeeiouAEEIOU";
            var sb = new StringBuilder(testo.Length);
            // Scorro i caratteri uno per uno e decido per ciascuno: tenerlo, convertirlo o sostituirlo con "?".
            foreach (var c in testo.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' '))
            {
                if (c >= ' ' && c <= '~') sb.Append(c);
                else if (conFont && (c >= '\u00A0' && c <= '\u017F' || extra.IndexOf(c) >= 0)) sb.Append(c);
                else if (!conFont && accentate.IndexOf(c) >= 0) sb.Append(semplici[accentate.IndexOf(c)]).Append('\'');
                else if (!conFont && (c == '\u2019' || c == '\u2018')) sb.Append('\'');
                else if (!conFont && (c == '\u201C' || c == '\u201D')) sb.Append('"');
                else if (!conFont && (c == '\u2013' || c == '\u2014')) sb.Append('-');
                else sb.Append('?');
            }
            return sb.ToString();
        }
    }
}
