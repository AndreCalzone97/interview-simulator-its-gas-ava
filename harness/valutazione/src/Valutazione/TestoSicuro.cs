// TestoSicuro.cs
// In questo file preparo i testi scritti dallo studente prima di metterli nei messaggi al modello: li racchiudo tra due tag
// ("recinto") e sostituisco nel testo i simboli < e > con ‹ e ›: così lo studente non può "chiudere" il recinto e scrivere
// istruzioni fuori, ma il contenuto resta leggibile (List<string> diventa List‹string›, "x < 5" diventa "x ‹ 5").
// Prima della sostituzione tolgo i trucchi più comuni: caratteri invisibili, caratteri a larghezza piena (＜ ＞) ed entità
// HTML (&lt; &gt;), che altrimenti farebbero passare tag camuffati.

using System.Net;
using System.Text;

namespace InterviewSimulator.Valutazione
{
    public static class TestoSicuro
    {
        public static string Racchiudi(string tag, string? testo) => $"<{tag}>\n{Neutralizza(testo)}\n</{tag}>";

        /// <summary>Toglie caratteri invisibili e rende innocui i tag (anche camuffati), senza racchiudere. Lo uso anche sulle voci del CV.</summary>
        public static string Neutralizza(string? testo)
        {
            var s = PulisciInvisibili(testo ?? "");
            // FormKC trasforma i caratteri "di compatibilità" (es. ＜ a larghezza piena) nella forma normale (<).
            s = s.Normalize(NormalizationForm.FormKC);
            // Decodifico due volte: copre anche "&amp;lt;", che dopo un passaggio diventerebbe "&lt;".
            s = WebUtility.HtmlDecode(WebUtility.HtmlDecode(s));
            // Sostituisco ogni < e > invece di cercare i tag: copre anche nomi con lettere di altri alfabeti, senza togliere contenuto.
            return s.Replace('<', '\u2039').Replace('>', '\u203A');
        }

        /// <summary>Toglie i caratteri che non si vedono: spazi a larghezza zero, marcatori di direzione, caratteri "tag" Unicode.</summary>
        public static string PulisciInvisibili(string testo)
        {
            var sb = new StringBuilder(testo.Length);
            // Scorro i caratteri uno per uno perché i caratteri "tag" (U+E0000-E007F) sono coppie surrogate e vanno saltate insieme.
            for (var i = 0; i < testo.Length; i++)
            {
                var c = testo[i];
                if (char.IsHighSurrogate(c) && i + 1 < testo.Length)
                {
                    var punto = char.ConvertToUtf32(c, testo[i + 1]);
                    if (punto >= 0xE0000 && punto <= 0xE007F) { i++; continue; }
                    sb.Append(c).Append(testo[i + 1]);
                    i++;
                    continue;
                }
                if (char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) continue;
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
