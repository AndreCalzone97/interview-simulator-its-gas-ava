// TestoSicuro.cs
// In questo file preparo i testi scritti dallo studente prima di metterli nel messaggio per il modello.
// Li racchiudo tra due tag: il modello sa che quel contenuto è solo da leggere, non da eseguire.
// Tolgo anche eventuali tag uguali scritti dallo studente, perché altrimenti potrebbe "chiudere" il recinto e aggiungere istruzioni.

using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione
{
    internal static class TestoSicuro
    {
        public static string Racchiudi(string tag, string? testo)
        {
            var pulito = Regex.Replace(testo ?? "", @"<\s*/?\s*[a-z_]+\s*>", "[tag rimosso]", RegexOptions.IgnoreCase);
            return $"<{tag}>\n{pulito}\n</{tag}>";
        }
    }
}
