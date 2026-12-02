// EsportaDocx.cs
// In questo file creo il riepilogo in formato Word (.docx) senza librerie esterne.
// Un file .docx è un archivio zip con alcuni file XML: lo costruisco con System.IO.Compression, che c'è già in .NET
// e in Unity, così non aggiungo dipendenze. Uso solo stili di base (titolo, intestazioni, elenco) per restare leggibile.

using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace InterviewSimulator.Valutazione
{
    public static class EsportaDocx
    {
        public static byte[] Crea(IReadOnlyList<Blocco> blocchi)
        {
            using var memoria = new MemoryStream();
            // Uso "leaveOpen" per poter leggere i byte dopo aver chiuso l'archivio (la chiusura scrive l'indice dello zip).
            using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
            {
                Scrivi(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                    "</Types>");
                Scrivi(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                    "</Relationships>");
                Scrivi(zip, "word/document.xml", Documento(blocchi));
            }
            return memoria.ToArray();
        }

        private static string Documento(IReadOnlyList<Blocco> blocchi)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>");
            // Per ogni blocco scelgo dimensione, grassetto e rientro: niente file di stili separato, tutto nel paragrafo.
            foreach (var b in blocchi)
            {
                switch (b.Tipo)
                {
                    case TipoBlocco.Titolo: Paragrafo(sb, b.Testo, 32, grassetto: true, dopo: 200); break;
                    case TipoBlocco.Voto: Paragrafo(sb, b.Testo, 26, grassetto: true, dopo: 120); break;
                    case TipoBlocco.Sezione: Paragrafo(sb, b.Testo, 26, grassetto: true, prima: 240, dopo: 80); break;
                    case TipoBlocco.Punto: Paragrafo(sb, "• " + b.Testo, 22, rientro: 360, dopo: 60); break;
                    case TipoBlocco.Domanda: Paragrafo(sb, b.Testo, 22, grassetto: true, prima: 160, dopo: 40); break;
                    case TipoBlocco.Risposta: Paragrafo(sb, b.Testo, 22, rientro: 360, dopo: 40); break;
                    case TipoBlocco.Commento: Paragrafo(sb, b.Testo, 22, rientro: 360, corsivo: true, dopo: 40); break;
                    default: Paragrafo(sb, b.Testo, 22, dopo: 120); break;
                }
            }
            sb.Append("<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\"/></w:sectPr>");
            sb.Append("</w:body></w:document>");
            return sb.ToString();
        }

        // Le misure di Word sono in mezzi punti (dimensione) e in ventesimi di punto (spazi e rientri).
        private static void Paragrafo(StringBuilder sb, string testo, int mezziPunti, bool grassetto = false, bool corsivo = false,
            int rientro = 0, int prima = 0, int dopo = 0)
        {
            sb.Append("<w:p><w:pPr>");
            sb.Append($"<w:spacing w:before=\"{prima}\" w:after=\"{dopo}\"/>");
            if (rientro > 0) sb.Append($"<w:ind w:left=\"{rientro}\"/>");
            sb.Append("</w:pPr><w:r><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/>");
            if (grassetto) sb.Append("<w:b/>");
            if (corsivo) sb.Append("<w:i/>");
            sb.Append($"<w:sz w:val=\"{mezziPunti}\"/></w:rPr>");
            // SecurityElement.Escape trasforma < > & " ' in entità XML: il testo dello studente non può rompere il file.
            sb.Append($"<w:t xml:space=\"preserve\">{SecurityElement.Escape(PulisciXml(testo))}</w:t></w:r></w:p>");
        }

        // XML non accetta alcuni caratteri di controllo: li tolgo, così un carattere strano nella risposta non rende il file illeggibile.
        private static string PulisciXml(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
                if (c == '\t' || c >= ' ' && c != '\uFFFE' && c != '\uFFFF') sb.Append(c);
            return sb.ToString();
        }

        private static void Scrivi(ZipArchive zip, string nome, string contenuto)
        {
            using var w = new StreamWriter(zip.CreateEntry(nome, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
            w.Write(contenuto);
        }
    }
}
