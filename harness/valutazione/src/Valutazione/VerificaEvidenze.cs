using System.Text;
using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione
{
    /// <summary>
    /// Controlla che la frase citata come prova compaia davvero nella risposta dello studente.
    /// Ignora maiuscole, spazi doppi, apostrofi e virgolette tipografiche e la punteggiatura ai bordi; non toglie gli accenti.
    /// </summary>
    public static class VerificaEvidenze
    {
        private const int LunghezzaMinima = 3;
        private static readonly Regex Spazi = new Regex(@"\s+", RegexOptions.Compiled);

        public static string Normalizza(string testo)
        {
            var sb = new StringBuilder(testo.Length);
            foreach (var c in testo)
            {
                switch (c)
                {
                    case '’': case '‘': case '`': case '´': sb.Append('\''); break;
                    case '“': case '”': case '«': case '»': case '„': sb.Append('"'); break;
                    default: sb.Append(char.ToLowerInvariant(c)); break;
                }
            }
            var unico = Spazi.Replace(sb.ToString(), " ").Trim();
            return unico.Trim('.', ',', ';', ':', '!', '?', '"', '\'', ' ', '…', '-', '(', ')');
        }

        public static bool PresenteIn(string? evidenza, string risposta)
        {
            if (string.IsNullOrWhiteSpace(evidenza)) return false;
            var e = Normalizza(evidenza!);
            if (e.Length < LunghezzaMinima) return false;
            return Normalizza(risposta).Contains(e);
        }
    }
}
